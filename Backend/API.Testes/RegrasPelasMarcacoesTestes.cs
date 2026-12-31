using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// As consultas que reconhecem a etapa de elaboração (ETP-22) e o setor de teste (ETP-23) pela marcação, com o
    /// cadastro renomeado ou sem marcação (M04). O que os casos de Testes/casos não alcançam: o Início, a tarefa do
    /// projeto e a visão Detalhada. Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class RegrasPelasMarcacoesTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

        // "nova": nunca iniciada. "teste": reservada, iniciada e elaborada por Ana, hoje com Beto na Aprovação.
        private static JsonObject Renomeada() => JsonNode.Parse("""
            { "etapas": { "elaboracao": { "nome": "Programação" }, "testesDev": { "nome": "Desenvolvimento de testes", "ordem": 1 } },
              "tarefas": {
                "nova": { "etapa": "elaboracao", "responsavel": "ana" },
                "outra": { "etapa": "testesDev", "responsavel": "caio" },
                "teste": { "etapa": "aprovacao", "responsavel": "beto", "historico": [
                  { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "I", "colaborador": "ana", "etapa": "elaboracao", "dataHora": "2026-11-02T10:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" } ] } } }
            """)!.AsObject();

        [Fact(DisplayName = "ETP-09, ETP-22 · M04-11 · com a Elaboração renomeada, a tarefa nunca iniciada é Reservada no Início e no projeto; a de outra etapa, não")]
        public async Task ReservadoNoInicioENoProjeto()
        {
            var cadastro = await MontarAsync(Renomeada());

            var faixas = (await LerAsync(cadastro, "/api/dashboard?periodo=mesAtual"))["tarefas"]!["porEtapa"]!.AsArray();
            Assert.Equal(["Desenvolvimento de testes False False", "Reservado True True", "Aprovação False False"],
                faixas.Select(f => $"{f!["etapa"]} {Sim(f, "reservado")} {Sim(f, "ehEtapaElaboracao")}"));
            Assert.Equal([false, true, false], faixas.Select(f => Sim(f!["itens"]![0]!, "ehEtapaElaboracao")));

            var projeto = $"/api/projetos/{cadastro.Projetos["projeto"]}";
            foreach (var lido in new[] { await LerAsync(cadastro, projeto),
                         (await LerAsync(cadastro, "/api/projetos")).AsArray().Single(p => p!["id"]!.GetValue<int>() == cadastro.Projetos["projeto"])! })
                Assert.Equal(["nova"], lido["tarefas"]!.AsArray().Where(t => Sim(t!, "ehEtapaElaboracao"))
                    .Select(t => cadastro.ChaveDaTarefa(t!["id"]!.GetValue<int>())));
        }

        [Fact(DisplayName = "ETP-21, COM-08 · M04-14 · com a Elaboração renomeada, o Kanban diz quem elaborou, e o Histórico, de quem era a reserva")]
        public async Task ElaboradoPorEHistorico()
        {
            var cadastro = await MontarAsync(Renomeada());

            var noKanban = (await LerAsync(cadastro, "/api/projetos/kanban")).AsArray()
                .Single(t => t!["id"]!.GetValue<int>() == cadastro.Tarefas["teste"])!;
            Assert.Equal("Ana", noKanban["elaboradoPorNome"]?.GetValue<string>());
            Assert.Equal(cadastro.Colaborador("ana").Id, noKanban["ultimoResponsavelElaboracaoId"]?.GetValue<int>());

            const string rota = "/api/projetos/tarefas/relatorio-historico";
            var completo = await LerAsync(cadastro, $"{rota}?historicoCompleto=true");
            Assert.Equal(["Atendimento False", "Reservado False", "Programação True", "Aprovação False"],
                Assert.Single(completo["itens"]!.AsArray())!["linhas"]!.AsArray().Select(l => $"{l!["etapaNome"]} {Sim(l, "ehEtapaElaboracao")}"));

            // As duas consultas da visão Detalhada: todos os eventos e só a última ocorrência por etapa.
            foreach (var consulta in new[] { rota, $"{rota}?tipo=E&ultimaOcorrencia=true" })
            {
                var entradas = (await LerAsync(cadastro, consulta))["registros"]!.AsArray().Where(r => r!["tipo"]!.GetValue<string>() == "E").ToList();
                var reservada = Assert.Single(entradas, r => Sim(r!, "ehEtapaElaboracao"))!;
                Assert.Equal(("Programação", false, "Ana"), (reservada["etapaNome"]!.GetValue<string>(),
                    Sim(reservada, "elaboracaoJaIniciadaNoEvento"), reservada["responsavelReservaNome"]!.GetValue<string>()));
            }
        }

        [Theory(DisplayName = "ETP-07, ETP-23 · M04-18 · sem setor marcado, ou sem ninguém ativo nele, o servidor recusa qualquer responsável no teste e aceita a tarefa sem ninguém")]
        [InlineData("""{ "setores": { "suporte": { "teste": false } } }""", true)]
        [InlineData("""{ "colaboradores": { "beto": { "ativo": false }, "bia": { "ativo": false } } }""", false)]
        public async Task SemNinguemNoSetorDeTeste(string trecho, bool semMarcacao)
        {
            var dado = JsonNode.Parse(trecho)!.AsObject();
            dado["tarefas"] = JsonNode.Parse("""{ "t1": { "etapa": "elaboracao", "responsavel": "ana" } }""");
            var cadastro = await MontarAsync(dado);
            var adm = ClientePara(cadastro, "adm");

            var doSetor = (await LerAsync(cadastro, "/api/colaboradores")).AsArray().Where(c => Sim(c!, "ehSetorTeste")).Select(c => c!["nome"]!.GetValue<string>());
            Assert.Equal(semMarcacao ? [] : ["Beto", "Bia"], doSetor.Order());

            async Task<(HttpStatusCode, string?)> Mover(int? responsavel)
            {
                var resposta = await adm.PutAsJsonAsync($"/api/projetos/tarefas/{cadastro.Tarefas["t1"]}/etapa",
                    new { etapaId = cadastro.Etapas["aprovacao"], colaboradorResponsavelId = responsavel }, Cancelamento);
                var corpo = await resposta.Content.ReadAsStringAsync(Cancelamento);
                return (resposta.StatusCode, corpo.Length == 0 ? null : JsonNode.Parse(corpo)!["erro"]?.GetValue<string>());
            }

            foreach (var quem in new[] { "beto", "ana" })
                Assert.Equal((HttpStatusCode.BadRequest, API.Regras.RegrasDeMover.TesteSoComSetorDeTeste), await Mover(cadastro.Colaborador(quem).Id));
            Assert.Equal((HttpStatusCode.NoContent, null), await Mover(null));
        }

        private static bool Sim(JsonNode de, string campo) => de[campo]!.GetValue<bool>();

        private async Task<JsonNode> LerAsync(CadastroMontado cadastro, string rota)
        {
            var resposta = await ClientePara(cadastro, "adm").GetAsync(rota, Cancelamento);
            var corpo = await resposta.Content.ReadAsStringAsync(Cancelamento);
            Assert.True(resposta.StatusCode == HttpStatusCode.OK, $"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!;
        }
    }
}
