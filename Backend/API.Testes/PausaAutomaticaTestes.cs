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
    /// ETP-24: a pausa automática no limite da sessão (M06). Cada execução da rotina parte só do banco, como a primeira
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

        private const string DuasTarefas = """
            { "tarefas": { "t1": { "etapa": "elaboracao", "responsavel": "ana" }, "t2": { "etapa": "analise", "responsavel": "caio" } } }
            """;

        [Fact(DisplayName = "ETP-24 · M06-01 · com a API fora do ar no limite, a primeira execução pausa com a hora do limite")]
        public async Task PausaComAHoraDoLimite()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
            await AbrirCronometroAsync(cadastro, "t1", Inicio, FimDaSessao);

            Assert.Equal(1, await RodarRotinaAsync(HojeCedo));

            Assert.Equal([$"{FimDaSessao:dd HH:mm} Ana Elaboração {SessaoExpiradaProcessor.ObservacaoPausaAutomatica}"], await PausasAsync(cadastro, "t1"));
            Assert.Null(await InicioAsync(cadastro, "t1"));
            Assert.Equal(0, await RodarRotinaAsync(HojeCedo));
        }

        [Fact(DisplayName = "ETP-24 · M06-02 · antes do limite, ou já pausada, a tarefa não é tocada")]
        public async Task NaoTocaNasOutras()
        {
            var cadastro = await MontarAsync(JsonNode.Parse(DuasTarefas)!.AsObject());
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

        private async Task<int> RodarRotinaAsync(DateTime agora)
        {
            await using var escopo = Banco.Api.Services.CreateAsyncScope();
            return await escopo.ServiceProvider.GetRequiredService<SessaoExpiradaProcessor>().ProcessarAsync(agora, Cancelamento);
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
            var duracao = LimiteDaSessao.Duracao(configuracao);
            Assert.Equal(TimeSpan.FromHours(horas), duracao);

            var inicio = new DateTime(2026, 11, 3, 17, 0, 0);
            Assert.Equal(inicio.AddHours(3), LimiteDaSessao.DaTarefa(inicio, inicio.AddHours(3), duracao));
            Assert.Equal(inicio.AddHours(horas), LimiteDaSessao.DaTarefa(inicio, inicio.AddHours(-1), duracao));
            Assert.Equal(inicio.AddHours(horas), LimiteDaSessao.DaTarefa(inicio, null, duracao));
        }
    }
}
