using System.Net;
using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// ETP-09: só o início feito na elaboração tira a tarefa do Reservado, nas consultas que os casos de Testes/casos
    /// não alcançam: o Início, a tela de Projetos e o Histórico de Tarefas (M05). Precisam do Docker (ou de
    /// ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class ReservadoPeloInicioNaElaboracaoTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        // "soAnalise" foi iniciada só na Análise; "elaborando", na Análise e depois na Elaboração.
        private static JsonObject Dado()
        {
            const string naAnalise = """
                { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-03T09:00:00" },
                { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-03T09:00:00" },
                { "tipo": "I", "colaborador": "ana", "etapa": "analise", "dataHora": "2026-11-03T10:00:00" },
                { "tipo": "P", "colaborador": "ana", "etapa": "analise", "dataHora": "2026-11-03T11:00:00" },
                { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-03T12:00:00" },
                { "tipo": "E", "colaborador": "ana", "etapa": "elaboracao", "dataHora": "2026-11-03T12:00:00" }
                """;
            return JsonNode.Parse($$"""
                { "tarefas": {
                    "soAnalise": { "etapa": "elaboracao", "responsavel": "caio", "historico": [ {{naAnalise}} ] },
                    "elaborando": { "etapa": "elaboracao", "responsavel": "caio", "historico": [ {{naAnalise}},
                      { "tipo": "I", "colaborador": "caio", "etapa": "elaboracao", "dataHora": "2026-11-04T10:00:00" },
                      { "tipo": "P", "colaborador": "caio", "etapa": "elaboracao", "dataHora": "2026-11-04T11:00:00" } ] } } }
                """)!.AsObject();
        }

        [Fact(DisplayName = "ETP-09 · M05-02 · a tarefa iniciada só na Análise é Reservada no Início e em Projetos; a iniciada na Elaboração, não")]
        public async Task InicioEProjetos()
        {
            var cadastro = await MontarAsync(Dado());

            var faixas = (await LerAsync(cadastro, "/api/dashboard?periodo=mesAtual"))["tarefas"]!["porEtapa"]!.AsArray();
            Assert.Equal(["Reservado: soAnalise", "Elaboração: elaborando"], faixas.Select(f =>
                $"{f!["etapa"]}: {string.Join(" ", f["itens"]!.AsArray().Select(t => cadastro.ChaveDaTarefa(t!["id"]!.GetValue<int>())))}"));

            var id = cadastro.Projetos["projeto"];
            var naLista = (await LerAsync(cadastro, "/api/projetos")).AsArray().Single(p => p!["id"]!.GetValue<int>() == id)!;
            foreach (var projeto in new[] { await LerAsync(cadastro, $"/api/projetos/{id}"), naLista })
                Assert.Equal(["elaborando"], projeto["tarefas"]!.AsArray().Where(t => Sim(t!, "elaboracaoJaIniciada"))
                    .Select(t => cadastro.ChaveDaTarefa(t!["id"]!.GetValue<int>())));
        }

        [Fact(DisplayName = "ETP-09, COM-08 · M05-06 · no Histórico de Tarefas, a entrada na Elaboração é a reserva de Caio, mesmo com o início na Análise")]
        public async Task HistoricoDeTarefas()
        {
            var cadastro = await MontarAsync(Dado());
            const string rota = "/api/projetos/tarefas/relatorio-historico";

            // As duas consultas da visão Detalhada, e o filtro por colaborador, que segue de quem é a reserva.
            foreach (var consulta in new[] { "", "?tipo=E&ultimaOcorrencia=true", $"?tipo=E&colaboradorId={cadastro.Colaborador("caio").Id}" })
            {
                var reservas = (await LerAsync(cadastro, rota + consulta))["registros"]!.AsArray()
                    .Where(r => r!["tipo"]!.GetValue<string>() == "E" && Sim(r, "ehEtapaElaboracao") && !Sim(r, "elaboracaoJaIniciadaNoEvento")).ToList();
                Assert.Equal(["elaborando Caio", "soAnalise Caio"],
                    reservas.Select(r => $"{cadastro.ChaveDaTarefa(r!["tarefaId"]!.GetValue<int>())} {r["responsavelReservaNome"]}").Order(StringComparer.Ordinal));
            }

            var itens = (await LerAsync(cadastro, $"{rota}?historicoCompleto=true"))["itens"]!.AsArray();
            var linhas = itens.Single(i => i!["id"]!.GetValue<int>() == cadastro.Tarefas["elaborando"])!["linhas"]!.AsArray();
            Assert.Equal(["Análise Ana", "Reservado Caio", "Elaboração Caio"],
                linhas.Skip(1).Select(l => $"{l!["etapaNome"]} {l["colaboradorNome"]}"));
        }

        private static bool Sim(JsonNode de, string campo) => de[campo]!.GetValue<bool>();

        private async Task<JsonNode> LerAsync(CadastroMontado cadastro, string rota)
        {
            var resposta = await ClientePara(cadastro, "adm").GetAsync(rota, TestContext.Current.CancellationToken);
            var corpo = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(resposta.StatusCode == HttpStatusCode.OK, $"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!;
        }
    }
}
