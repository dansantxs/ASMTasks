using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using API.Regras;
using API.Services;
using API.Testes.Infra;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace API.Testes
{
    /// <summary>
    /// A pausa automática no limite da sessão (ETP-24, M06) e no fim do expediente (ETP-25, M07). Cada execução da rotina parte só do banco, como a primeira
    /// depois de a API reiniciar. Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class PausaAutomaticaTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

        // Entrou às 08:00 de ontem, com sessão até as 20:00, e iniciou a tarefa às 17:00.
        private static readonly DateTime Ontem = DateTime.Today.AddDays(-1);
        private static readonly DateTime Inicio = Ontem.AddHours(17);
        private static readonly DateTime FimDaSessao = Ontem.AddHours(20);
        private static readonly DateTime HojeCedo = DateTime.Today.AddHours(7);

        // Nos testes da sessão, o expediente acaba depois dela.
        private static readonly TimeSpan DepoisDaSessao = new(23, 59, 0);
        private static readonly TimeSpan Expediente = new(18, 0, 0);

        private const string DuasTarefas = """
            { "tarefas": { "t1": { "etapa": "elaboracao", "responsavel": "ana" }, "t2": { "etapa": "analise", "responsavel": "caio" } } }
            """;

        [Fact(DisplayName = "ETP-24 · M06-01 · com a API fora do ar no limite, a primeira execução pausa com a hora do limite")]
        public async Task PausaComAHoraDoLimite()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(DepoisDaSessao);
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);

            Assert.Equal(1, await RodarRotinaAsync(HojeCedo));

            Assert.Equal([$"{FimDaSessao:dd HH:mm} Ana Elaboração {PausaAutomaticaProcessor.ObservacaoSessaoExpirada}"], await PausasAsync(cadastro, "t1"));
            Assert.Null(await InicioAsync(cadastro, "t1"));
            Assert.Equal(0, await RodarRotinaAsync(HojeCedo));
        }

        [Fact(DisplayName = "ETP-24 · M06-02 · antes do limite, ou já pausada, a tarefa não é tocada")]
        public async Task NaoTocaNasOutras()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(DepoisDaSessao);
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);
            await ExecutarAsync($"UPDATE Usuario SET SessaoExpiraEm = '{FimDaSessao:s}'"); // t2, de Caio, está pausada

            Assert.Equal(0, await RodarRotinaAsync(FimDaSessao.AddMinutes(-1)));
            Assert.Equal(1, await RodarRotinaAsync(FimDaSessao));
            Assert.Empty(await PausasAsync(cadastro, "t2"));
        }

        [Fact(DisplayName = "ETP-24 · M06-03 · o login pausa o que já venceu, com a hora do limite antigo, e só depois renova")]
        public async Task LoginDepoisDoLimite()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(DepoisDaSessao);
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);
            await AbrirCronometroAsync(cadastro, "t2", Inicio, FimDaSessao);

            await EntrarAsync(cadastro, "ana");

            Assert.StartsWith($"{FimDaSessao:dd HH:mm}", Assert.Single(await PausasAsync(cadastro, "t1")));
            Assert.Equal(DateTime.Now.AddHours(12), (await FimDaSessaoAsync(cadastro, "ana"))!.Value, TimeSpan.FromMinutes(1));
            // A de Caio fica para a rotina, com o limite dele.
            Assert.Empty(await PausasAsync(cadastro, "t2"));
            Assert.Equal(1, await RodarRotinaAsync(DateTime.Now));
        }

        [Fact(DisplayName = "ETP-24 · M06-04 · um novo login antes do limite renova, e sair não pausa nem muda o limite")]
        public async Task RenovarESair()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            var inicio = DateTime.Now.AddHours(-11);
            await FimDoExpedienteAsync(HoraDe(DateTime.Now.AddHours(12.5)));
            await AbrirCronometroAsync(cadastro, "t1", inicio, DateTime.Now.AddHours(1));

            await EntrarAsync(cadastro, "ana");
            var renovado = (await FimDaSessaoAsync(cadastro, "ana"))!.Value;
            Assert.Equal(DateTime.Now.AddHours(12), renovado, TimeSpan.FromMinutes(1));

            var sair = await ClientePara(cadastro, "ana").PostAsync("api/auth/logout", null, Cancelamento);
            Assert.Equal(HttpStatusCode.NoContent, sair.StatusCode);
            Assert.Equal(renovado, await FimDaSessaoAsync(cadastro, "ana"));

            Assert.Equal(0, await RodarRotinaAsync(renovado.AddMinutes(-1)));
            Assert.Equal(1, await RodarRotinaAsync(renovado.AddMinutes(1)));
            Assert.StartsWith($"{renovado:dd HH:mm}", Assert.Single(await PausasAsync(cadastro, "t1")));
        }

        [Theory(DisplayName = "ETP-24 · M06-05 · iniciada por um administrador sem sessão válida do responsável, a tarefa para 12h depois do início")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SemSessaoDoResponsavel(bool jaEntrou)
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(HoraDe(DateTime.Now.AddHours(12.5)));
            if (jaEntrou)
                await ExecutarAsync($"UPDATE Usuario SET SessaoExpiraEm = '{FimDaSessao:s}' WHERE Id = {cadastro.Colaborador("ana").UsuarioId}");

            var iniciar = await ClientePara(cadastro, "adm").PostAsync($"api/projetos/tarefas/{cadastro.Tarefas["t1"]}/iniciar", null, Cancelamento);
            Assert.True(iniciar.IsSuccessStatusCode, await iniciar.Content.ReadAsStringAsync(Cancelamento));
            var limite = (await InicioAsync(cadastro, "t1"))!.Value.AddHours(12);

            Assert.Equal(0, await RodarRotinaAsync(limite.AddMinutes(-1)));
            Assert.Equal(1, await RodarRotinaAsync(limite.AddMinutes(1)));
            Assert.StartsWith($"{limite:dd HH:mm} Ana", Assert.Single(await PausasAsync(cadastro, "t1")));
        }

        [Fact(DisplayName = "ETP-24 · M06-06 · se gravar a pausa falhar, o login segue sem renovar o limite, e a rotina tenta de novo")]
        public async Task FalhaAoGravar()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(DepoisDaSessao);
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);
            await AbrirCronometroAsync(cadastro, "t2", Inicio, FimDaSessao);

            // O banco recusa a pausa só da tarefa de Ana; a de Caio é pausada mesmo assim.
            await ExecutarAsync($"ALTER TABLE ProjetoTarefaHistorico WITH NOCHECK ADD CONSTRAINT CK_TesteM06 CHECK (TarefaId <> {cadastro.Tarefas["t1"]})");
            try
            {
                Assert.Equal(1, await RodarRotinaAsync(HojeCedo));
                await EntrarAsync(cadastro, "ana");
                Assert.Equal(Inicio, await InicioAsync(cadastro, "t1"));
                Assert.Equal(FimDaSessao, await FimDaSessaoAsync(cadastro, "ana"));
            }
            finally
            {
                await ExecutarAsync("ALTER TABLE ProjetoTarefaHistorico DROP CONSTRAINT CK_TesteM06");
            }

            Assert.Equal(1, await RodarRotinaAsync(HojeCedo));
            Assert.StartsWith($"{FimDaSessao:dd HH:mm}", Assert.Single(await PausasAsync(cadastro, "t1")));
        }

        [Theory(DisplayName = "ETP-25 · M07-01 · com a API fora do ar no fim do expediente, a tarefa é pausada com esse horário, em qualquer etapa")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task PausaNoFimDoExpediente(bool configurado)
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            if (configurado) await FimDoExpedienteAsync(Expediente); // sem configuração gravada, vale o padrão, 18:00
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);
            await AbrirCronometroAsync(cadastro, "t2", Inicio, FimDaSessao);

            Assert.Equal(0, await RodarRotinaAsync(Ontem.AddHours(17.9)));
            Assert.Equal(2, await RodarRotinaAsync(HojeCedo));

            Assert.Equal([$"{Ontem:dd} 18:00 Ana Elaboração {PausaAutomaticaProcessor.ObservacaoFimDoExpediente}"], await PausasAsync(cadastro, "t1"));
            Assert.Equal([$"{Ontem:dd} 18:00 Caio Análise {PausaAutomaticaProcessor.ObservacaoFimDoExpediente}"], await PausasAsync(cadastro, "t2"));
        }

        [Fact(DisplayName = "ETP-25 · M07-02 · iniciada depois do expediente, a tarefa segue até o limite da sessão")]
        public async Task IniciadaDepoisDoExpediente()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(Expediente);
            await AbrirCronometroAsync(cadastro, "t1", Ontem.AddHours(18.5), FimDaSessao);

            Assert.Equal(0, await RodarRotinaAsync(Ontem.AddHours(19.9)));
            Assert.Equal(1, await RodarRotinaAsync(HojeCedo));
            Assert.Equal([$"{FimDaSessao:dd HH:mm} Ana Elaboração {PausaAutomaticaProcessor.ObservacaoSessaoExpirada}"], await PausasAsync(cadastro, "t1"));
        }

        [Fact(DisplayName = "ETP-25 · M07-03 · o login depois do expediente pausa com o horário dele antes de renovar a sessão")]
        public async Task LoginDepoisDoExpediente()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(Expediente);
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);

            await EntrarAsync(cadastro, "ana");

            Assert.StartsWith($"{Ontem:dd} 18:00", Assert.Single(await PausasAsync(cadastro, "t1")));
        }

        [Fact(DisplayName = "ETP-25 · M07-05 · mudar para um horário que já passou pausa na hora de salvar, sem perder o tempo trabalhado")]
        public async Task MudarParaHorarioPassado()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            var agora = DateTime.Now;
            await FimDoExpedienteAsync(HoraDe(agora.AddHours(1)));
            await AbrirCronometroAsync(cadastro, "t1", agora.AddHours(-3), agora.AddHours(9));
            // A de Caio já tinha vencido pela sessão: fica com a hora do limite dela, e não a de salvar.
            await AbrirCronometroAsync(cadastro, "t2", agora.AddHours(-3), agora.AddHours(-2));

            // Recusada, a configuração não pausa ninguém.
            Assert.Equal(HttpStatusCode.BadRequest, (await SalvarFimAsync(cadastro, HoraDe(agora.AddHours(-1)), email: "invalido")).StatusCode);
            Assert.Empty(await PausasAsync(cadastro, "t1"));

            var resposta = await SalvarFimAsync(cadastro, HoraDe(agora.AddHours(-1)));
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync(Cancelamento));

            Assert.EndsWith(PausaAutomaticaProcessor.ObservacaoFimDoExpediente, Assert.Single(await PausasAsync(cadastro, "t1")));
            Assert.Equal(DateTime.Now, (await LerDataAsync($"SELECT DataHoraAcao FROM ProjetoTarefaHistorico WHERE Tipo = 'P' AND TarefaId = {cadastro.Tarefas["t1"]}"))!.Value, TimeSpan.FromMinutes(1));
            Assert.StartsWith($"{agora.AddHours(-2):dd HH:mm}", Assert.Single(await PausasAsync(cadastro, "t2")));
        }

        [Fact(DisplayName = "ETP-25 · M07-06 · mudar para um horário que ainda não passou vale no mesmo dia")]
        public async Task MudarParaHorarioFuturo()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            var agora = DateTime.Now;
            await FimDoExpedienteAsync(HoraDe(agora.AddHours(1)));
            await AbrirCronometroAsync(cadastro, "t1", agora.AddHours(-3), agora.AddHours(9));

            var resposta = await SalvarFimAsync(cadastro, HoraDe(agora.AddHours(3)));
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync(Cancelamento));

            Assert.Equal(0, await RodarRotinaAsync(agora.AddHours(2)));
            Assert.Equal(1, await RodarRotinaAsync(agora.AddHours(4)));
            Assert.StartsWith($"{agora.AddHours(3):dd HH:mm}", Assert.Single(await PausasAsync(cadastro, "t1")));
        }

        [Theory(DisplayName = "ETP-26 · M08-01 · a tarefa em andamento traz a hora e o motivo da próxima pausa, e a pausa sai nessa hora")]
        [InlineData(18, "expediente", "Pausada automaticamente: fim do expediente.")]
        [InlineData(22, "sessao", "Pausada automaticamente: sessão expirada.")]
        public async Task ProximaPausa(int fimDoExpediente, string motivo, string observacao)
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await FimDoExpedienteAsync(TimeSpan.FromHours(fimDoExpediente));
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);

            var tarefa = JsonNode.Parse(await ClientePara(cadastro, "ana").GetStringAsync("api/projetos/tarefas/minha-atual", Cancelamento))!;
            Assert.Equal(cadastro.Tarefas["t1"], tarefa["id"]!.GetValue<int>());
            Assert.Equal(motivo, tarefa["pausaAutomaticaMotivo"]!.GetValue<string>());
            Assert.Null(tarefa["sessaoExpiraEm"]);

            // O texto é o que a tela procura no histórico (avisoDePausa.js).
            await RodarRotinaAsync(HojeCedo);
            var pausa = tarefa["pausaAutomaticaEm"]!.GetValue<DateTime>();
            Assert.Equal([$"{pausa:dd HH:mm} Ana Elaboração {observacao}"], await PausasAsync(cadastro, "t1"));
        }

        [Fact(DisplayName = "ETP-24 · M06-08 · o script cria a coluna na estrutura anterior, pode rodar de novo, e a versão anterior continua gravando")]
        public async Task Script() => await Banco.ComBancoProprioAsync(async con =>
        {
            async Task RodarAsync(string sql)
            {
                await using var cmd = con.CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync(Cancelamento);
            }

            await RodarAsync("ALTER TABLE Usuario DROP COLUMN SessaoExpiraEm; ALTER TABLE Usuario NOCHECK CONSTRAINT ALL;");
            var script = await File.ReadAllTextAsync(MigracaoM06Testes.Arquivo, Cancelamento);
            await RodarAsync(script);
            await RodarAsync("""
                INSERT INTO Usuario (ColaboradorId, Login, SenhaHash, Ativo, NivelAcesso, DataCadastro) VALUES (1, 'a', 'b', 1, 1, GETDATE());
                UPDATE Usuario SET SessaoExpiraEm = '2026-12-31T20:00:00';
                """);
            await RodarAsync(script);

            await using var ler = con.CreateCommand();
            ler.CommandText = "SELECT SessaoExpiraEm FROM Usuario";
            Assert.Equal(new DateTime(2026, 12, 31, 20, 0, 0), await ler.ExecuteScalarAsync(Cancelamento));
        });

        /// <summary>A hora do dia, sem os segundos, como a tela grava. Nunca 00:00, que a configuração recusa.</summary>
        private static TimeSpan HoraDe(DateTime data)
        {
            var hora = new TimeSpan(data.Hour, data.Minute, 0);
            return hora == TimeSpan.Zero ? TimeSpan.FromMinutes(1) : hora;
        }

        private Task FimDoExpedienteAsync(TimeSpan fim) => ExecutarAsync($"""
            DELETE FROM ConfiguracaoSistema;
            INSERT INTO ConfiguracaoSistema (Id, HoraInicioAgenda, HoraFimAgenda) VALUES (1, '00:00', '{fim:hh\:mm}');
            """);

        private Task<HttpResponseMessage> SalvarFimAsync(CadastroMontado cadastro, TimeSpan fim, string? email = null) =>
            ClientePara(cadastro, "adm").PutAsJsonAsync("api/configuracoessistema",
                new { horaInicioAgenda = "00:00", horaFimAgenda = fim.ToString(@"hh\:mm"), email }, Cancelamento);

        private async Task<int> RodarRotinaAsync(DateTime agora)
        {
            await using var escopo = Banco.Api.Services.CreateAsyncScope();
            return await escopo.ServiceProvider.GetRequiredService<PausaAutomaticaProcessor>().ProcessarAsync(agora, Cancelamento);
        }

        private async Task EntrarAsync(CadastroMontado cadastro, string quem)
        {
            var resposta = await Banco.Api.CreateClient().PostAsJsonAsync("api/auth/login",
                new { login = cadastro.Colaborador(quem).Login, senha = MontadorDeCadastro.SenhaDeTeste }, Cancelamento);
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync(Cancelamento));
        }

        private Task AbrirCronometroAsync(CadastroMontado cadastro, string tarefa, DateTime inicio, DateTime fimDaSessao) => ExecutarAsync($"""
            UPDATE ProjetoTarefa SET DataHoraInicio = '{inicio:s}' WHERE Id = {cadastro.Tarefas[tarefa]};
            UPDATE u SET SessaoExpiraEm = '{fimDaSessao:s}' FROM Usuario u
            INNER JOIN ProjetoTarefa pt ON pt.ColaboradorResponsavelId = u.ColaboradorId WHERE pt.Id = {cadastro.Tarefas[tarefa]};
            """);

        private async Task<List<string>> PausasAsync(CadastroMontado cadastro, string tarefa)
        {
            await using var con = await Banco.AbrirConexaoAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = $"""
                SELECT DataHoraAcao, ColaboradorNome, EtapaNome, Observacao FROM ProjetoTarefaHistorico
                WHERE Tipo = 'P' AND TarefaId = {cadastro.Tarefas[tarefa]} ORDER BY Id
                """;
            var pausas = new List<string>();
            await using var leitor = await cmd.ExecuteReaderAsync(Cancelamento);
            while (await leitor.ReadAsync(Cancelamento))
                pausas.Add($"{leitor.GetDateTime(0):dd HH:mm} {leitor[1]} {leitor[2]} {leitor[3]}");
            return pausas;
        }

        private Task<DateTime?> InicioAsync(CadastroMontado cadastro, string tarefa) =>
            LerDataAsync($"SELECT DataHoraInicio FROM ProjetoTarefa WHERE Id = {cadastro.Tarefas[tarefa]}");

        private Task<DateTime?> FimDaSessaoAsync(CadastroMontado cadastro, string quem) =>
            LerDataAsync($"SELECT SessaoExpiraEm FROM Usuario WHERE Id = {cadastro.Colaborador(quem).UsuarioId}");

        private async Task<DateTime?> LerDataAsync(string sql)
        {
            await using var con = await Banco.AbrirConexaoAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            return await cmd.ExecuteScalarAsync(Cancelamento) as DateTime?;
        }

        private async Task ExecutarAsync(string sql)
        {
            await using var con = await Banco.AbrirConexaoAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(Cancelamento);
        }
    }

    /// <summary>ETP-25: a conta do fim do expediente. Sem banco.</summary>
    public class LimiteDaTarefaTestes
    {
        private static readonly TimeSpan Fim = new(18, 0, 0);

        [Theory(DisplayName = "ETP-25 · M07-04 · o limite é o primeiro fim de expediente depois do início, todos os dias, ou a sessão, o que vier antes")]
        [InlineData("2026-11-06T17:00", "2026-11-06T20:00", "2026-11-06T18:00", MotivoDoLimite.FimDoExpediente)] // sexta
        [InlineData("2026-11-07T17:00", "2026-11-07T20:00", "2026-11-07T18:00", MotivoDoLimite.FimDoExpediente)] // sábado
        [InlineData("2026-11-08T17:00", "2026-11-08T20:00", "2026-11-08T18:00", MotivoDoLimite.FimDoExpediente)] // domingo
        [InlineData("2026-11-06T10:00", "2026-11-06T16:00", "2026-11-06T16:00", MotivoDoLimite.SessaoExpirada)]
        [InlineData("2026-11-06T18:00", "2026-11-07T06:00", "2026-11-07T06:00", MotivoDoLimite.SessaoExpirada)]
        [InlineData("2026-11-06T19:00", "2026-11-07T19:00", "2026-11-07T18:00", MotivoDoLimite.FimDoExpediente)] // renovou a sessão
        [InlineData("2026-11-06T10:00", "2026-11-06T18:00", "2026-11-06T18:00", MotivoDoLimite.FimDoExpediente)]
        public void OQueVierPrimeiro(string inicio, string sessao, string limite, MotivoDoLimite motivo) =>
            Assert.Equal((DateTime.Parse(limite), motivo),
                LimiteDaTarefa.Da(DateTime.Parse(inicio), DateTime.Parse(sessao), TimeSpan.FromHours(12), Fim));
    }

    /// <summary>A conta do limite e o que o db.ps1 exige do script. Sem banco.</summary>
    public partial class MigracaoM06Testes
    {
        public static string Arquivo => Caminhos.NoRepositorio("Backend", "Database", "migration_M06.sql");

        [GeneratedRegex(@"[^\x00-\x7F]|""|\$\(|^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
        private static partial Regex QuebraNoDbPs1();

        [Fact(DisplayName = "M06-08 · o script cabe no db.ps1: sem GO, aspas duplas, variável do sqlcmd nem acento")]
        public void CabeNoDbPs1() => Assert.Empty(QuebraNoDbPs1().Matches(File.ReadAllText(Arquivo)).Select(m => m.Value));

        [Theory(DisplayName = "ETP-24 · M06-07 · o limite segue Jwt:ExpirationMinutes, 12h sem ela")]
        [InlineData("240", 4)]
        [InlineData(null, 12)]
        public void LimitePelaConfiguracao(string? minutos, int horas)
        {
            var configuracao = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:ExpirationMinutes"] = minutos }).Build();
            var duracao = LimiteDaTarefa.Duracao(configuracao);
            Assert.Equal(TimeSpan.FromHours(horas), duracao);

            var inicio = new DateTime(2026, 11, 3, 17, 0, 0);
            Assert.Equal(inicio.AddHours(3), LimiteDaTarefa.DaSessao(inicio, inicio.AddHours(3), duracao));
            Assert.Equal(inicio.AddHours(horas), LimiteDaTarefa.DaSessao(inicio, inicio.AddHours(-1), duracao));
            Assert.Equal(inicio.AddHours(horas), LimiteDaTarefa.DaSessao(inicio, null, duracao));
        }
    }
}
