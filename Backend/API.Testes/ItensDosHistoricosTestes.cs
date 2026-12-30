using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using API.DTOs.Relatorios;
using API.Regras;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Os itens dos Históricos direto em ItensDosHistoricos, sem banco (ADR 0003, item 6): a saída guardada dos casos
    /// M01-103 e M01-104 e o que eles não alcançam. Pela API, em CasosDosHistoricosTestes.
    /// </summary>
    public class ItensDosHistoricosTestes
    {
        private static readonly string[] _acoes = [ExecutorDoBackend.MontarHistoricoTarefas, ExecutorDoBackend.MontarHistoricoAtendimentos];

        public static IEnumerable<TheoryDataRow<string>> CasosDosHistoricos() =>
            Casos.Carregar().Where(c => _acoes.Contains(c.Acao))
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        [Theory]
        [MemberData(nameof(CasosDosHistoricos))]
        public void SaidaGuardada(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            Assert.Empty(Diferencas(caso, ExecutorDosHistoricos.NaFuncaoPura(caso)));
        }

        /// <summary>Por igualdade: a saída guardada e a obtida, nos dois sentidos.</summary>
        public static IEnumerable<string> Diferencas(Caso caso, JsonObject obtido)
        {
            var esperada = ExecutorDosHistoricos.SaidaEsperada(caso);
            return Conferencia.Diferencas(esperada, obtido["saida"], "entao.saida")
                .Concat(Conferencia.Diferencas(obtido["saida"], esperada, "obtido"))
                .Concat(ExecutorDaComissao.CamposDesconhecidos(esperada, obtido["saida"], "entao.saida"));
        }

        private const string Entrada = """{ "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" }, { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" }""";

        [Fact(DisplayName = "COM-07 · M03-04 · o nome do cliente segue a configuração, na tarefa e no atendimento")]
        public void NomeDoCliente()
        {
            var dado = $$"""
                { "clientes": { "cliente": { "nome": "Razão Ltda", "nomeFantasia": "Fantasia" }, "outro": { "nome": "Só Razão" } },
                  "projetos": { "p2": { "cliente": "outro" } },
                  "tarefas": { "t1": { "historico": [{{Entrada}}] }, "t2": { "projeto": "p2", "historico": [{{Entrada}}] } },
                  "atendimentos": { "a1": { "inicio": "2026-11-10T09:00:00", "status": "R", "concluidoPor": "ana",
                      "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] } } }
                """;
            foreach (var (fantasia, nome) in new[] { (false, "Razão Ltda"), (true, "Fantasia") })
            {
                // t2: sem nome fantasia no cadastro, vale a razão social.
                Assert.Equal(new[] { nome, "Só Razão" }.Order(),
                    Montar(dado, ExecutorDoBackend.MontarHistoricoTarefas, fantasia: fantasia).Select(i => i.ClienteNome).Order());
                Assert.Equal(nome, Assert.Single(Montar(dado, ExecutorDoBackend.MontarHistoricoAtendimentos, fantasia: fantasia)).ClienteNome);
            }
        }

        [Theory(DisplayName = "COM-08 · M03-04 · a elaboração que ficou reservada ganha a linha Reservado; a volta à já iniciada, não")]
        [InlineData(2, "Atendimento, Reservado, Elaboração")]
        [InlineData(1, "Atendimento, Elaboração")]
        public void Reservado(int iniciadaDesde, string etapas)
        {
            var dado = $$"""{ "tarefas": { "t1": { "historico": [{{Entrada}}, { "tipo": "I", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" }] } } }""";
            var servidor = $$"""{ "tarefas": { "t1": { "elaboracaoIniciadaDesde": {{iniciadaDesde}} } } }""";

            var item = Assert.Single(Montar(dado, ExecutorDoBackend.MontarHistoricoTarefas, servidor));

            Assert.Equal(etapas, string.Join(", ", item.Linhas.Select(l => l.EtapaNome)));
        }

        [Fact(DisplayName = "COM-11 · M03-04 · no Histórico de Tarefas a volta ao Atendimento não é etapa de crédito, e a tarefa continua aparecendo")]
        public void VoltaAoAtendimento()
        {
            // t1: Análise com ana e volta ao Atendimento com caio; t2: só o Atendimento teve responsável.
            var itens = Montar("""
                { "tarefas": {
                    "t1": { "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-02T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": null, "dataHora": "2026-11-02T09:00:00" }] },
                    "t2": { "historico": [
                      { "tipo": "E", "etapa": "analise", "dataHora": "2026-10-01T09:00:00" },
                      { "tipo": "E", "etapa": null, "dataHora": "2026-10-02T09:00:00" },
                      { "tipo": "A", "colaborador": "caio", "dataHora": "2026-10-03T09:00:00" }] } } }
                """, ExecutorDoBackend.MontarHistoricoTarefas);

            Assert.Equal(2, itens.Count);
            var deduzida = Assert.Single(itens[0].Linhas, l => l.Observacao != null);
            Assert.Equal(("Elaboração", "Ana", "Sem passagem pela elaboração — creditado pela etapa Análise"),
                (deduzida.EtapaNome, deduzida.ColaboradorNome, deduzida.Observacao));
            Assert.Null(itens[1].DesenvolvedorId);
            Assert.Equal(["Adm", "Caio"], itens[1].Linhas.Select(l => l.ColaboradorNome));
            Assert.DoesNotContain(itens[1].Linhas, l => l.Observacao != null);
        }

        [Fact(DisplayName = "COM-09 · M03-04 · a linha de tempos do Histórico de Tarefas vem pronta do servidor, sem a parte que não existe")]
        public void Tempos()
        {
            var dado = $$"""
                { "tarefas": {
                    "t1": { "tempoExecucao": { "valor": 2, "unidade": "H" }, "tempoTeste": { "valor": 30, "unidade": "M" }, "historico": [{{Entrada}}] },
                    "t2": { "historico": [{{Entrada}}] } } }
                """;

            var itens = Montar(dado, ExecutorDoBackend.MontarHistoricoTarefas, """{ "tarefas": { "t1": { "minutosElaboracao": 135 }, "t2": {} } }""");

            // As duas entraram no mesmo instante: a ordem entre elas não é o assunto aqui.
            Assert.Equal(["Execução: 2h 15min (prev. 2h) · Teste: prev. 30min", null], itens.Select(i => i.Tempos).OrderByDescending(t => t));
        }

        [Fact(DisplayName = "COM-02 · M03-04 · sem eventos os dois Históricos vêm sem itens, mesmo com o cadastro vazio")]
        public void SemDados()
        {
            Assert.Empty(ItensDosHistoricos.DasTarefas([], [], usarNomeFantasia: false));
            Assert.Empty(ItensDosHistoricos.DosAtendimentos([], [], [], usarNomeFantasia: false));
        }

        [Theory(DisplayName = "COM-04 · M03-04 · o filtro de ação aceita agendamento, conclusão e reabertura; em branco são todas")]
        [InlineData(null, null)]
        [InlineData("  ", null)]
        [InlineData("A", 'A')]
        [InlineData("C", 'C')]
        [InlineData(" r ", 'R')]
        public void Acao(string? tipo, char? lida) => Assert.Equal(lida, AcaoDoAtendimento.Ler(tipo));

        [Theory(DisplayName = "COM-04 · M03-04 · outra ação é recusada com a mensagem do 400")]
        [InlineData("X")]
        [InlineData("CR")]
        public void AcaoRecusada(string tipo) =>
            Assert.Contains("O parametro 'tipo' deve ser", Assert.Throws<ValidationException>(() => AcaoDoAtendimento.Ler(tipo)).Message);

        private static List<ItemDoRelatorioResponse> Montar(string dado, string acao, string servidor = "{}", bool fantasia = false)
        {
            var caso = new Caso("historico", "historico/teste.json", new JsonObject
            {
                ["dado"] = JsonNode.Parse(dado), ["quando"] = new JsonObject { ["acao"] = acao }, ["entao"] = new JsonObject()
            });
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var dados = ExecutorDaComissao.Dados(efetivo, ExecutorDaComissao.CadastroSemBanco(efetivo),
                ExecutorDoBackend.RecortePorExtenso(caso, JsonNode.Parse(servidor)!.AsObject()), fantasia);
            return ExecutorDosHistoricos.Itens(dados, acao);
        }
    }
}
