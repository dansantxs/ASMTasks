using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using API.Testes.Infra;
using Microsoft.Data.SqlClient;

namespace API.Testes
{
    /// <summary>
    /// Marcações "Etapa de Elaboração" (ETP-22) e "Setor de Teste" (ETP-23): o script migration_M04.sql, rodado sobre a
    /// estrutura da 1.14.0, e o cadastro pela API. Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class MarcacoesDoCadastroTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private const string Etapas = "INSERT INTO Etapa (Nome, Ativo, Ordem, EhEtapaFinal, EhEtapaTeste) VALUES ";
        private const string Setores = "INSERT INTO Setor (Nome, Ativo) VALUES ";

        private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

        [Fact(DisplayName = "ETP-22, ETP-23 · M04-01 · o script marca a etapa Elaboração e o setor Suporte, e a versão anterior continua gravando")]
        public async Task ScriptMarca() => await Banco.ComBancoProprioAsync(async con =>
        {
            // A final e a de teste têm "elabora" ou "desenvolv" no nome e não são candidatas.
            await VoltarPara114Async(con, Etapas + "(N'Análise', 1, 1, 0, 0), (N'Elaboração', 1, 2, 0, 0), " +
                "(N'Teste do desenvolvimento', 1, 3, 0, 1), (N'Elaborado', 1, 4, 1, 0); " +
                Setores + "(N'Desenvolvimento', 1), (N'Suporte', 1);");

            var saida = await RodarScriptAsync(con);

            Assert.Equal("Elaboração | Suporte", await MarcadosAsync(con));
            Assert.DoesNotContain("AVISO", saida);
            Assert.Contains("Etapa de elaboracao;Elaboração", saida);
            Assert.Contains("Setor de teste;Suporte", saida);

            await ExecutarAsync(con, Etapas + "(N'Nova', 1, 5, 0, 0); " + Setores + "(N'Novo', 1);");
            Assert.Equal("Elaboração | Suporte", await MarcadosAsync(con));
        });

        [Fact(DisplayName = "ETP-22, ETP-23 · M04-02 · rodar o script de novo não muda a marcação trocada no cadastro")]
        public async Task ScriptDeNovo() => await Banco.ComBancoProprioAsync(async con =>
        {
            await VoltarPara114Async(con, Etapas + "(N'Análise', 1, 1, 0, 0), (N'Elaboração', 1, 2, 0, 0); " +
                Setores + "(N'Qualidade', 1), (N'Suporte', 1);");
            await RodarScriptAsync(con);
            await ExecutarAsync(con, "UPDATE Etapa SET EhEtapaElaboracao = IIF(Nome = N'Análise', 1, 0); " +
                "UPDATE Setor SET EhSetorTeste = IIF(Nome = N'Qualidade', 1, 0);");

            await RodarScriptAsync(con);

            Assert.Equal("Análise | Qualidade", await MarcadosAsync(con));
        });

        [Fact(DisplayName = "ETP-22, ETP-23 · M04-03 · com várias candidatas, o script marca a ativa mais usada e avisa quais eram")]
        public async Task ScriptComVarias() => await Banco.ComBancoProprioAsync(async con =>
        {
            // A inativa tem mais passagens que as ativas, e a troca de responsável (R) não conta como passagem.
            await VoltarPara114Async(con, Etapas + "(N'Desenvolvimento', 0, 1, 0, 0), (N'Reelaboração', 1, 2, 0, 0), (N'Elaboração', 1, 3, 0, 0); " +
                Setores + "(N'Suporte antigo', 0), (N'Suporte', 1);" + """
                ALTER TABLE ProjetoTarefaHistorico NOCHECK CONSTRAINT ALL;
                INSERT INTO ProjetoTarefaHistorico (TarefaId, Tipo, EtapaId, DataHoraAcao)
                SELECT 1, p.Tipo, e.Id, GETDATE() FROM Etapa e
                INNER JOIN (VALUES (N'Desenvolvimento', 'E'), (N'Desenvolvimento', 'E'), (N'Elaboração', 'E'),
                    (N'Reelaboração', 'R'), (N'Reelaboração', 'R')) p (Nome, Tipo) ON p.Nome = e.Nome;
                """);

            var saida = await RodarScriptAsync(con);

            Assert.Equal("Elaboração | Suporte", await MarcadosAsync(con));
            Assert.Contains("AVISO: mais de uma etapa candidata", saida);
            Assert.Contains("AVISO: mais de um setor candidato", saida);
            foreach (var candidata in new[] { "Desenvolvimento;", "Reelaboração;", "Suporte antigo;" })
                Assert.Contains(candidata, saida);
        });

        [Fact(DisplayName = "ETP-22, ETP-23 · M04-04 · sem etapa nem setor com esses nomes, o script avisa e nada fica marcado")]
        public async Task ScriptSemCandidatas() => await Banco.ComBancoProprioAsync(async con =>
        {
            await VoltarPara114Async(con, Etapas + "(N'Programação', 1, 1, 0, 0); " + Setores + "(N'Qualidade', 1);");

            var saida = await RodarScriptAsync(con);

            Assert.Equal(" | ", await MarcadosAsync(con));
            Assert.Contains("AVISO: nenhuma etapa de elaboracao encontrada", saida);
            Assert.Contains("AVISO: nenhum setor de teste encontrado", saida);
        });

        [Fact(DisplayName = "ETP-22 · M04-05 · marcar outra etapa desmarca a anterior, ao alterar e ao criar; sem o campo, a marcação fica")]
        public async Task MarcarOutraEtapa()
        {
            var cadastro = await MontarAsync();
            var adm = ClientePara(cadastro, "adm");
            Assert.Equal("Elaboração", await EtapasMarcadasAsync(adm));

            await SalvarAsync(adm, $"api/etapas/{cadastro.Etapas["analise"]}", """{ "nome": "Análise", "ehEtapaElaboracao": true }""");
            Assert.Equal("Análise", await EtapasMarcadasAsync(adm));

            // A tela aberta desde antes do M04 não envia o campo.
            await SalvarAsync(adm, $"api/etapas/{cadastro.Etapas["analise"]}", """{ "nome": "Análise 2" }""");
            Assert.Equal("Análise 2", await EtapasMarcadasAsync(adm));

            await SalvarAsync(adm, "api/etapas", """{ "nome": "Nova", "ehEtapaElaboracao": true }""", criar: true);
            Assert.Equal("Nova", await EtapasMarcadasAsync(adm));
        }

        [Theory(DisplayName = "ETP-22 · M04-06 · a elaboração junto com a final ou a de teste é recusada, e nenhuma etapa muda")]
        [InlineData("ehEtapaFinal", "A etapa de elaboração não pode ser também a etapa final.")]
        [InlineData("ehEtapaTeste", "A etapa de elaboração não pode ser também a etapa de teste.")]
        public async Task RecusaMarcacoesJuntas(string outra, string motivo)
        {
            var cadastro = await MontarAsync();
            var adm = ClientePara(cadastro, "adm");
            var antes = await adm.GetStringAsync("api/etapas", Cancelamento);
            var pedido = JsonNode.Parse($$"""{ "nome": "Outra", "ehEtapaElaboracao": true, "{{outra}}": true }""");

            var criar = await adm.PostAsJsonAsync("api/etapas", pedido, Cancelamento);
            var alterar = await adm.PutAsJsonAsync($"api/etapas/{cadastro.Etapas["analise"]}", pedido, Cancelamento);

            foreach (var resposta in new[] { criar, alterar })
            {
                Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
                Assert.Equal(motivo, (await resposta.Content.ReadFromJsonAsync<JsonObject>(Cancelamento))!["erro"]!.GetValue<string>());
            }
            Assert.Equal(antes, await adm.GetStringAsync("api/etapas", Cancelamento));
        }

        [Fact(DisplayName = "ETP-23 · M04-07 · marcar outro setor desmarca o anterior, ao alterar e ao criar; sem o campo, a marcação fica")]
        public async Task MarcarOutroSetor()
        {
            var cadastro = await MontarAsync();
            var adm = ClientePara(cadastro, "adm");
            Assert.Equal("Suporte", await SetoresMarcadosAsync(adm));

            await SalvarAsync(adm, $"api/setores/{cadastro.Setores["desenvolvimento"]}", """{ "nome": "Desenvolvimento", "ehSetorTeste": true }""");
            Assert.Equal("Desenvolvimento", await SetoresMarcadosAsync(adm));

            await SalvarAsync(adm, $"api/setores/{cadastro.Setores["desenvolvimento"]}", """{ "nome": "Dev" }""");
            Assert.Equal("Dev", await SetoresMarcadosAsync(adm));

            await SalvarAsync(adm, "api/setores", """{ "nome": "Qualidade", "ehSetorTeste": true }""", criar: true);
            Assert.Equal("Qualidade", await SetoresMarcadosAsync(adm));
        }

        [Fact(DisplayName = "ETP-22, ETP-23 · M04-09 · a etapa e o setor abertos pelo id trazem a marcação")]
        public async Task MarcacaoNoDetalhe()
        {
            var cadastro = await MontarAsync();
            var adm = ClientePara(cadastro, "adm");

            async Task<bool> LerAsync(string caminho, string campo) =>
                (await adm.GetFromJsonAsync<JsonObject>(caminho, Cancelamento))![campo]!.GetValue<bool>();

            Assert.True(await LerAsync($"api/etapas/{cadastro.Etapas["elaboracao"]}", "ehEtapaElaboracao"));
            Assert.False(await LerAsync($"api/etapas/{cadastro.Etapas["analise"]}", "ehEtapaElaboracao"));
            Assert.True(await LerAsync($"api/setores/{cadastro.Setores["suporte"]}", "ehSetorTeste"));
            Assert.False(await LerAsync($"api/setores/{cadastro.Setores["desenvolvimento"]}", "ehSetorTeste"));
        }

        private static async Task SalvarAsync(HttpClient cliente, string caminho, string corpo, bool criar = false)
        {
            var pedido = JsonNode.Parse(corpo);
            var resposta = criar
                ? await cliente.PostAsJsonAsync(caminho, pedido, Cancelamento)
                : await cliente.PutAsJsonAsync(caminho, pedido, Cancelamento);
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync(Cancelamento));
        }

        private static Task<string> EtapasMarcadasAsync(HttpClient cliente) => MarcadosNaApiAsync(cliente, "api/etapas", "ehEtapaElaboracao");

        private static Task<string> SetoresMarcadosAsync(HttpClient cliente) => MarcadosNaApiAsync(cliente, "api/setores", "ehSetorTeste");

        private static async Task<string> MarcadosNaApiAsync(HttpClient cliente, string caminho, string campo) =>
            string.Join(" ", (await cliente.GetFromJsonAsync<JsonArray>(caminho, Cancelamento))!
                .Where(i => i![campo]!.GetValue<bool>()).Select(i => i!["nome"]!.GetValue<string>()));

        // Tira do banco novo o que o M04 criou: fica a estrutura da 1.14.0, com os dados do teste.
        private static Task VoltarPara114Async(SqlConnection con, string dados) => ExecutarAsync(con, """
            ALTER TABLE Etapa DROP CONSTRAINT DF_Etapa_EhEtapaElaboracao;
            ALTER TABLE Etapa DROP COLUMN EhEtapaElaboracao;
            ALTER TABLE Setor DROP CONSTRAINT DF_Setor_EhSetorTeste;
            ALTER TABLE Setor DROP COLUMN EhSetorTeste;
            """, dados);

        // Como o db.ps1 -File: o arquivo inteiro num lote só. Devolve o que o sqlcmd mostraria (avisos e linhas).
        private static async Task<string> RodarScriptAsync(SqlConnection con)
        {
            var saida = new List<string>();
            void Ouvir(object _, SqlInfoMessageEventArgs e) => saida.Add(e.Message);

            con.InfoMessage += Ouvir;
            try
            {
                await using var cmd = con.CreateCommand();
                cmd.CommandText = await File.ReadAllTextAsync(MigracaoM04Testes.Arquivo, Cancelamento);
                await using var leitor = await cmd.ExecuteReaderAsync(Cancelamento);
                do
                {
                    while (await leitor.ReadAsync(Cancelamento))
                        saida.Add(string.Join(";", Enumerable.Range(0, leitor.FieldCount).Select(leitor.GetValue)));
                } while (await leitor.NextResultAsync(Cancelamento));
            }
            finally
            {
                con.InfoMessage -= Ouvir;
            }
            return string.Join("\n", saida);
        }

        private static async Task<string> MarcadosAsync(SqlConnection con)
        {
            await using var cmd = con.CreateCommand();
            cmd.CommandText = """
                SELECT CONCAT((SELECT STRING_AGG(Nome, ' ') FROM Etapa WHERE EhEtapaElaboracao = 1), ' | ',
                              (SELECT STRING_AGG(Nome, ' ') FROM Setor WHERE EhSetorTeste = 1))
                """;
            return (string)(await cmd.ExecuteScalarAsync(Cancelamento))!;
        }

        private static async Task ExecutarAsync(SqlConnection con, params string[] lotes)
        {
            foreach (var lote in lotes)
            {
                await using var cmd = con.CreateCommand();
                cmd.CommandText = lote;
                await cmd.ExecuteNonQueryAsync(Cancelamento);
            }
        }
    }

    /// <summary>O que o db.ps1 exige do arquivo do script. Sem banco.</summary>
    public partial class MigracaoM04Testes
    {
        public static string Arquivo => Caminhos.NoRepositorio("Backend", "Database", "migration_M04.sql");

        [GeneratedRegex(@"[^\x00-\x7F]|""|\$\(|^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
        private static partial Regex QuebraNoDbPs1();

        [Fact(DisplayName = "M04-01 · o script cabe no db.ps1: sem GO, aspas duplas, variável do sqlcmd nem acento")]
        public void CabeNoDbPs1() => Assert.Empty(QuebraNoDbPs1().Matches(File.ReadAllText(Arquivo)).Select(m => m.Value));
    }
}
