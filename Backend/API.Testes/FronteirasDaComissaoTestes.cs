using System.Net;
using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// As bordas do período nas duas consultas de GET api/relatorios/comissao (tarefas e atendimentos) e o corte dos
    /// Históricos, que não muda (M03-11, M03-12, decisão P5 do M03). A função pura não faz o corte: só a API confere.
    /// A fração de segundo só existe nas tarefas (ProjetoTarefaHistorico é datetime); as datas do atendimento são
    /// datetime2(0), que arredonda, e por isso vão em segundos inteiros. Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class FronteirasDaComissaoTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private const string Novembro = "dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59";
        private const string Dezembro = "dataInicio=2026-12-01T00:00:00&dataFim=2026-12-31T23:59:59";

        /// <summary>Uma tarefa de Ana e um atendimento dela, cada um concluído no seu instante.</summary>
        private static string Par(string daTarefa, string doAtendimento) => $$"""
            { "tarefa": { "etapa": "concluido", "responsavel": "ana", "dataCadastro": "2020-01-01T08:00:00", "historico": [
                  { "tipo": "A", "colaborador": "ana", "dataHora": "2020-01-02T09:00:00" },
                  { "tipo": "E", "etapa": "elaboracao", "dataHora": "2020-01-02T09:00:00" },
                  { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "{{daTarefa}}" }] },
              "atendimento": { "colaboradores": ["ana"], "inicio": "2020-01-02T09:00:00", "status": "R", "concluidoPor": "ana",
                  "dataHoraConclusao": "{{doAtendimento}}", "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "{{doAtendimento}}" }] } }
            """;

        private Task<CadastroMontado> MontarParesAsync(params (string Sufixo, string DaTarefa, string DoAtendimento)[] pares)
        {
            var tarefas = new JsonObject();
            var atendimentos = new JsonObject();
            foreach (var (sufixo, daTarefa, doAtendimento) in pares)
            {
                var par = JsonNode.Parse(Par(daTarefa, doAtendimento))!;
                tarefas[$"t{sufixo}"] = par["tarefa"]!.DeepClone();
                atendimentos[$"a{sufixo}"] = par["atendimento"]!.DeepClone();
            }
            return MontarAsync(new JsonObject { ["tarefas"] = tarefas, ["atendimentos"] = atendimentos });
        }

        [Theory(DisplayName = "COM-02, COM-04 · M03-11 · o período inclui o primeiro instante e o último segundo inteiro, nas tarefas e nos atendimentos")]
        [InlineData("2026-10-31T23:59:59.500", "2026-10-31T23:59:59", false, false)]
        [InlineData("2026-11-01T00:00:00", "2026-11-01T00:00:00", true, false)]
        [InlineData("2026-11-30T23:59:59", "2026-11-30T23:59:59", true, false)]
        [InlineData("2026-11-30T23:59:59.500", "2026-11-30T23:59:59", true, false)]
        [InlineData("2026-11-30T23:59:59.997", "2026-11-30T23:59:59", true, false)]
        [InlineData("2026-12-01T00:00:00", "2026-12-01T00:00:00", false, true)]
        public async Task Bordas(string daTarefa, string doAtendimento, bool emNovembro, bool emDezembro)
        {
            var cadastro = await MontarParesAsync(("1", daTarefa, doAtendimento));
            string[] osDois = [$"atendimento {cadastro.Atendimentos["a1"]}", $"tarefa {cadastro.Tarefas["t1"]}"];

            Assert.Equal(emNovembro ? osDois : [], await ItensAsync(cadastro, Novembro));
            Assert.Equal(emDezembro ? osDois : [], await ItensAsync(cadastro, Dezembro));
        }

        [Fact(DisplayName = "COM-02 · M03-05 · data em branco é sem limite daquele lado, nas tarefas e nos atendimentos")]
        public async Task DataEmBranco()
        {
            var cadastro = await MontarParesAsync(("1", "2021-03-10T10:00:00", "2021-03-10T10:00:00"),
                ("2", "2026-11-10T10:00:00", "2026-11-10T10:00:00"), ("3", "2040-05-10T10:00:00", "2040-05-10T10:00:00"));
            string[] Esperados(params string[] sufixos) => sufixos
                .SelectMany(s => new[] { $"atendimento {cadastro.Atendimentos[$"a{s}"]}", $"tarefa {cadastro.Tarefas[$"t{s}"]}" })
                .Order().ToArray();

            Assert.Equal(Esperados("1", "2", "3"), await ItensAsync(cadastro, ""));
            Assert.Equal(Esperados("1", "2"), await ItensAsync(cadastro, "dataFim=2026-11-30T23:59:59"));
            Assert.Equal(Esperados("2", "3"), await ItensAsync(cadastro, "dataInicio=2026-11-01T00:00:00"));
        }

        [Fact(DisplayName = "COM-02 · M03-11 · os Históricos de Tarefas e de Atendimentos cortam no segundo exato que recebem, como antes")]
        public async Task HistoricosMantemOCorte()
        {
            var cadastro = await MontarParesAsync(("1", "2026-11-30T23:59:59", "2026-11-30T23:59:58"),
                ("2", "2026-11-30T23:59:59.500", "2026-11-30T23:59:59"));
            const string historicoDeTarefas = "/api/projetos/tarefas/relatorio-historico?dataInicio=2026-11-30T00:00:00&dataFim=2026-11-30T23:59:59";
            // No atendimento, sem fração, o corte aparece um segundo antes: o que vem depois do fim pedido fica de fora.
            const string historicoDeAtendimentos = "/api/atendimentos/historico-acoes?dataInicio=2026-11-30T00:00:00&dataFim=2026-11-30T23:59:58";

            var tarefas = await JsonAsync(cadastro, historicoDeTarefas);
            var atendimentos = await JsonAsync(cadastro, historicoDeAtendimentos);

            Assert.Equal([cadastro.Tarefas["t1"]],
                tarefas["registros"]!.AsArray().Select(r => r!["tarefaId"]!.GetValue<int>()).Distinct());
            Assert.Equal([cadastro.Atendimentos["a1"]],
                atendimentos.AsArray().Select(r => r!["atendimentoId"]!.GetValue<int>()));
        }

        /// <summary>"tipo id" de cada item de todas as seções, em ordem alfabética.</summary>
        private async Task<string[]> ItensAsync(CadastroMontado cadastro, string consulta)
        {
            var relatorio = await JsonAsync(cadastro, $"/api/relatorios/comissao?{consulta}");
            return relatorio["secoes"]!.AsArray()
                .SelectMany(s => s!["itens"]!.AsArray())
                .Select(i => $"{i!["tipo"]} {i["id"]}")
                .Order().ToArray();
        }

        private async Task<JsonNode> JsonAsync(CadastroMontado cadastro, string rota)
        {
            var resposta = await ClientePara(cadastro, "adm").GetAsync(rota, TestContext.Current.CancellationToken);
            var corpo = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(resposta.StatusCode == HttpStatusCode.OK, $"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!;
        }
    }
}
