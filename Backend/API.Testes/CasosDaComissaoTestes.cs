using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Casos de Testes/casos/comissao que o backend confere (ADR 0002, item 7): o relatório pronto de GET
    /// api/relatorios/comissao (M03-01) e, enquanto a tela o monta, o recorte que ela recebe (item 8): quais tarefas e eventos vêm pelo período (COM-02),
    /// se a elaboração já tinha sido iniciada em cada evento, os tempos realizados (COM-09) e as conclusões
    /// de atendimento do período (COM-04). O recorte é conferido por igualdade, declarado ou implícito:
    /// é a entrada do frontend, e uma tarefa a mais ou a menos mudaria o relatório. Um teste por caso, com
    /// o nome do caso (item 9). Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDaComissaoTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        public static IEnumerable<TheoryDataRow<string>> CasosDaComissao() =>
            Casos.DoBackend("comissao", ExecutorDoBackend.Acoes);

        [Theory]
        [MemberData(nameof(CasosDaComissao))]
        public async Task CasoDaComissao(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var camadas = Casos.Camadas();
            var cadastro = await MontarAsync(caso.Dado);

            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            var esperado = new JsonObject();
            foreach (var parte in Casos.PartesDaCamada(caso, camadas, Casos.Backend))
                esperado[parte] = caso.Entao[parte]?.DeepClone();
            // O recorte vale por extenso (o declarado com os implícitos), e nos dois sentidos: nada a mais.
            esperado["servidor"] = ExecutorDoBackend.RecorteEsperadoDaComissao(caso);

            var diferencas = Conferencia.Diferencas(esperado, obtido).ToList();
            diferencas.AddRange(ExecutorDaComissao.CamposDesconhecidos(esperado, obtido));
            diferencas.AddRange(Conferencia.Diferencas(obtido["servidor"], esperado["servidor"], "entao.servidor (veio a mais)"));
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        // O que os casos não cobrem de GET api/relatorios/comissao.

        [Fact(DisplayName = "COM-04, COM-12 · M03-01 · o agendamento vencido é concluído antes da leitura e já entra no relatório")]
        public async Task AgendamentoVencidoEntra()
        {
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "atendimentos": { "a1": { "colaboradores": ["bia"], "cadastradoPor": "caio", "status": "A",
                    "inicio": "2025-11-10T09:00:00", "fim": "2025-11-10T10:30:00" } } }
                """)!.AsObject());

            var relatorio = await LerAsync(cadastro, "dataInicio=2025-11-01T00:00:00&dataFim=2025-11-30T23:59:59");

            // Quem lançou é quem fica como tendo concluído, na hora de término marcada.
            var secao = Assert.Single(relatorio["secoes"]!.AsArray())!;
            Assert.Equal(cadastro.Colaborador("caio").Id, secao["colaboradorId"]!.GetValue<int>());
            var item = Assert.Single(secao["itens"]!.AsArray())!;
            Assert.Equal(cadastro.Atendimentos["a1"], item["id"]!.GetValue<int>());
            Assert.Equal("2025-11-10T10:30:00", item["linhas"]![1]!["dataHora"]!.GetValue<string>());
            Assert.Equal(90, relatorio["resumo"]!["total"]!["minutos"]!.GetValue<int>());
        }

        [Fact(DisplayName = "COM-02 · M03-01 · o filtro de cliente traz só as tarefas e os atendimentos dele")]
        public async Task FiltroDeCliente()
        {
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "clientes": { "alfa": { "nome": "Alfa Ltda" }, "beta": { "nome": "Beta Ltda" } },
                  "projetos": { "pAlfa": { "cliente": "alfa" }, "pBeta": { "cliente": "beta" } },
                  "tarefas": {
                    "ta": { "etapa": "concluido", "responsavel": "ana", "projeto": "pAlfa", "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-05T10:00:00" }] },
                    "tb": { "etapa": "concluido", "responsavel": "ana", "projeto": "pBeta", "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-05T10:00:00" }] } },
                  "atendimentos": {
                    "aa": { "cliente": "alfa", "colaboradores": ["ana"], "inicio": "2026-11-10T09:00:00", "status": "R", "concluidoPor": "ana",
                      "dataHoraConclusao": "2026-11-10T10:00:00", "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] },
                    "ab": { "cliente": "beta", "colaboradores": ["ana"], "inicio": "2026-11-10T09:00:00", "status": "R", "concluidoPor": "ana",
                      "dataHoraConclusao": "2026-11-10T10:00:00", "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] } } }
                """)!.AsObject());

            var relatorio = await LerAsync(cadastro,
                $"dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59&clienteId={cadastro.Clientes["beta"]}");

            var itens = Assert.Single(relatorio["secoes"]!.AsArray())!["itens"]!.AsArray();
            Assert.Equal([$"tarefa {cadastro.Tarefas["tb"]}", $"atendimento {cadastro.Atendimentos["ab"]}"],
                itens.Select(i => $"{i!["tipo"]} {i["id"]}"));
        }

        [Fact(DisplayName = "M03-01 · pela API, o parâmetro inválido responde 400 com { erro } em português")]
        public async Task ParametroInvalidoPelaApi()
        {
            var cadastro = await MontarAsync();
            var resposta = await ClientePara(cadastro, "adm").GetAsync("/api/relatorios/comissao?dataInicio=01/11/2026",
                TestContext.Current.CancellationToken);

            Assert.Equal(System.Net.HttpStatusCode.BadRequest, resposta.StatusCode);
            var corpo = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
            Assert.StartsWith("O parâmetro 'dataInicio' deve ser ", corpo["erro"]!.GetValue<string>());
        }

        private async Task<JsonObject> LerAsync(CadastroMontado cadastro, string consulta)
        {
            var resposta = await ClientePara(cadastro, "adm").GetAsync($"/api/relatorios/comissao?{consulta}", TestContext.Current.CancellationToken);
            var corpo = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(resposta.IsSuccessStatusCode, $"{(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!.AsObject();
        }
    }
}
