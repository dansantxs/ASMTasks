using System.Net;
using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Infraestrutura dos testes de banco: o banco criado do schema.sql, a API em processo com o
    /// token de teste e a limpeza entre casos (M01-01, M01-04). Precisam do Docker (ou de
    /// ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class BancoDeTesteTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private static readonly JsonObject _tarefaDeAna = JsonNode.Parse("""
            { "tarefas": { "t1": { "etapa": "analise", "responsavel": "ana", "setor": "desenvolvimento" } } }
            """)!.AsObject();

        private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

        [Fact(DisplayName = "M01-01 · o banco de teste é criado do schema.sql, com nome próprio e sem dado pré-existente")]
        public async Task BancoCriadoDoSchema()
        {
            await using var con = await Banco.AbrirConexaoAsync();

            Assert.StartsWith(ConfiguracaoDeTeste.PrefixoDoBanco, await EscalarAsync<string>(con, "SELECT DB_NAME()"));

            var tabelasDoSchema = EsquemaDoBanco.Tabelas(EsquemaDoBanco.LerLotes());
            var tabelasDoBanco = new List<string>();
            await using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sys.tables WHERE schema_id = SCHEMA_ID('dbo')";
                await using var leitor = await cmd.ExecuteReaderAsync(Cancelamento);
                while (await leitor.ReadAsync(Cancelamento)) tabelasDoBanco.Add(leitor.GetString(0));
            }
            Assert.All(tabelasDoSchema, tabela => Assert.Contains(tabela, tabelasDoBanco));

            foreach (var tabela in new[] { "Colaborador", "Etapa", "Projeto", "ProjetoTarefa", "ProjetoTarefaHistorico", "Atendimento" })
                Assert.Equal(0, await EscalarAsync<int>(con, $"SELECT COUNT(*) FROM [{tabela}]"));
        }

        [Fact(DisplayName = "M01-01 · a API sobe em processo no banco de teste e atende o token de teste")]
        public async Task ApiAtendeOTokenDeTeste()
        {
            var cadastro = await MontarAsync(_tarefaDeAna);

            var semToken = await Banco.Api.CreateClient().GetAsync("/api/projetos/kanban", Cancelamento);
            Assert.Equal(HttpStatusCode.Unauthorized, semToken.StatusCode);

            var resposta = await ClientePara(cadastro, "caio").GetAsync("/api/projetos/kanban", Cancelamento);
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

            var tarefas = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(Cancelamento))!.AsArray();
            var tarefa = Assert.Single(tarefas);
            Assert.Equal(cadastro.Tarefas["t1"], tarefa!["id"]!.GetValue<int>());
            Assert.Equal(cadastro.Etapas["analise"], tarefa["etapaId"]!.GetValue<int>());
            Assert.Equal(cadastro.Colaborador("ana").Id, tarefa["colaboradorResponsavelId"]!.GetValue<int>());
            Assert.Equal("Ana", tarefa["colaboradorResponsavelNome"]!.GetValue<string>());
        }

        [Fact(DisplayName = "M01-04 · os dados deixados por um caso são zerados antes do próximo")]
        public async Task DadosZeradosEntreCasos()
        {
            var primeiro = await MontarAsync(_tarefaDeAna);
            await Banco.ZerarAsync();

            await using (var con = await Banco.AbrirConexaoAsync())
            {
                foreach (var tabela in new[] { "Colaborador", "Usuario", "Etapa", "Projeto", "ProjetoTarefa" })
                    Assert.Equal(0, await EscalarAsync<int>(con, $"SELECT COUNT(*) FROM [{tabela}]"));
                // Os níveis de acesso que a API sincroniza ao subir ficam (Respawn os ignora).
                Assert.True(await EscalarAsync<int>(con, "SELECT COUNT(*) FROM NivelAcesso") >= 2);
            }

            var segundo = await MontarAsync(_tarefaDeAna);
            Assert.Equal(primeiro.Colaboradores.Keys, segundo.Colaboradores.Keys);
            Assert.Equal(primeiro.Etapas.Keys, segundo.Etapas.Keys);

            var tarefas = JsonNode.Parse(await ClientePara(segundo, "adm").GetStringAsync("/api/projetos/kanban", Cancelamento))!.AsArray();
            Assert.Single(tarefas);
        }

        private static async Task<T> EscalarAsync<T>(Microsoft.Data.SqlClient.SqlConnection con, string sql)
        {
            await using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            return (T)(await cmd.ExecuteScalarAsync(Cancelamento))!;
        }
    }
}
