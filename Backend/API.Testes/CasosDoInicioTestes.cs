using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Casos de Testes/casos/inicio pela API (ADR 0002, item 7): o ranking de tarefas concluídas do Início (COM-22), o
    /// card "Concluídas no período" e o ranking de atendimentos, de GET api/dashboard. Precisam do Docker (ou de
    /// ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDoInicioTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        public static IEnumerable<TheoryDataRow<string>> CasosDoInicio() =>
            Casos.DoBackend("inicio", [ExecutorDoBackend.AbrirInicio]);

        [Theory]
        [MemberData(nameof(CasosDoInicio))]
        public async Task CasoDoInicio(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var cadastro = await MontarAsync(caso.Dado);
            Banco.Api.Relogio.Fixar(caso.Quando["hoje"]!.GetValue<string>());

            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            var diferencas = Conferencia.Diferencas(caso.Entao, obtido)
                .Concat(ExecutorDaComissao.CamposDesconhecidos(caso.Entao, obtido)).ToList();
            Assert.True(diferencas.Count == 0, $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        // O que os casos não cobrem do ranking pela API.

        /// <summary>Uma tarefa elaborada por <paramref name="quem"/> e concluída por ele no instante dado.</summary>
        private static JsonObject Concluida(string quem, string quando) => JsonNode.Parse($$"""
            { "etapa": "concluido", "responsavel": "{{quem}}", "dataCadastro": "2026-01-02T08:00:00", "historico": [
                { "tipo": "A", "colaborador": "{{quem}}", "dataHora": "2026-01-02T09:00:00" },
                { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-01-02T09:00:00" },
                { "tipo": "E", "colaborador": "{{quem}}", "etapa": "concluido", "dataHora": "{{quando}}" }] }
            """)!.AsObject();

        private async Task<(JsonObject Inicio, CadastroMontado Cadastro)> AbrirAsync(JsonObject dado, string por = "adm", string periodo = "mesAnterior")
        {
            var cadastro = await MontarAsync(dado);
            Banco.Api.Relogio.Fixar("2026-12-15");
            return (await ExecutorDoInicio.LerAsync(ClientePara(cadastro, por), $"periodo={periodo}", TestContext.Current.CancellationToken), cadastro);
        }

        private static JsonObject DadoCom(params (string Chave, JsonObject Tarefa)[] tarefas) =>
            new() { ["tarefas"] = new JsonObject(tarefas.Select(t => KeyValuePair.Create(t.Chave, (JsonNode?)t.Tarefa))) };

        [Fact(DisplayName = "COM-22 · M03-22 · homônimos com o mesmo total são duas linhas, cada uma com o seu id e as suas tarefas")]
        public async Task HomonimosEmpatados()
        {
            var dado = DadoCom(("t1", Concluida("ana", "2026-11-05T10:00:00")), ("t2", Concluida("ana2", "2026-11-05T10:00:00")),
                ("t3", Concluida("ana", "2026-11-06T10:00:00")), ("t4", Concluida("ana2", "2026-11-06T10:00:00")));
            dado["colaboradores"] = JsonNode.Parse("""{ "ana2": { "nome": "Ana", "setor": "suporte" } }""");

            var (inicio, cadastro) = await AbrirAsync(dado);

            Assert.Empty(Conferencia.Diferencas(JsonNode.Parse("""
                [ { "colaborador": "ana", "total": 2, "tarefas": ["t1", "t3"] }, { "colaborador": "ana2", "total": 2, "tarefas": ["t2", "t4"] } ]
                """), ExecutorDoInicio.Ranking(inicio, cadastro)));
        }

        [Fact(DisplayName = "COM-22 · M03-14 · a lista de cada pessoa para em 100 tarefas, e o total conta todas")]
        public async Task LimiteDaLista()
        {
            var (inicio, _) = await AbrirAsync(DadoCom(Enumerable.Range(1, 101)
                .Select(n => ($"t{n}", Concluida("ana", "2026-11-05T10:00:00"))).ToArray()));

            var linha = Assert.Single(inicio["colaboradores"]!["tarefasConcluidasPeriodo"]!.AsArray())!;
            Assert.Equal((101, 100), (linha["total"]!.GetValue<int>(), linha["itens"]!.AsArray().Count));
        }

        [Fact(DisplayName = "COM-22 · M03-24 · quem não é administrador não recebe o ranking")]
        public async Task SemRankingParaQuemNaoEAdministrador()
        {
            var (inicio, _) = await AbrirAsync(DadoCom(("t1", Concluida("ana", "2026-11-05T10:00:00"))), por: "ana");
            Assert.Null(inicio["colaboradores"]);
        }

        [Theory(DisplayName = "COM-03, COM-22 · M03-14 · o ranking segue a janela do período escolhido no Início")]
        [InlineData("mesAtual", "2026-12-01T00:00:00", true)]
        [InlineData("mesAtual", "2026-11-30T23:59:59.997", false)]
        [InlineData("mesAtual", "2026-12-31T23:59:59.997", true)]
        [InlineData("mesAtual", "2027-01-01T00:00:00", false)]
        [InlineData("mesAnterior", "2026-10-31T23:59:59.997", false)]
        [InlineData("mesAnterior", "2026-11-01T00:00:00", true)]
        [InlineData("mesAnterior", "2026-11-30T23:59:59.997", true)]
        [InlineData("mesAnterior", "2026-12-01T00:00:00", false)]
        [InlineData("ultimos30", "2026-12-16T00:00:00", false)]
        [InlineData("ultimos30", "2026-11-16T00:00:00", true)]
        [InlineData("ultimos30", "2026-11-15T23:59:59.997", false)]
        [InlineData("ultimos30", "2026-12-15T23:59:59.997", true)]
        public async Task JanelaDoPeriodo(string periodo, string concluidaEm, bool conta)
        {
            var (inicio, cadastro) = await AbrirAsync(DadoCom(("t1", Concluida("ana", concluidaEm))), periodo: periodo);
            Assert.Equal(conta ? 1 : 0, ExecutorDoInicio.Ranking(inicio, cadastro)!.Count);
        }

        [Fact(DisplayName = "COM-02, COM-22 · M03-14 · a reabertura depois do fim do período não tira a tarefa do ranking")]
        public async Task ReabertaDepoisDoPeriodo()
        {
            var tarefa = Concluida("ana", "2026-11-05T10:00:00");
            tarefa["etapa"] = "analise";
            tarefa["historico"]!.AsArray().Add(JsonNode.Parse(
                """{ "tipo": "E", "colaborador": "ana", "etapa": "analise", "dataHora": "2026-12-02T10:00:00" }"""));

            var (inicio, cadastro) = await AbrirAsync(DadoCom(("t1", tarefa)));

            Assert.Empty(Conferencia.Diferencas(JsonNode.Parse("""[ { "colaborador": "ana", "total": 1, "tarefas": ["t1"] } ]"""),
                ExecutorDoInicio.Ranking(inicio, cadastro)));
        }

        [Fact(DisplayName = "COM-02, COM-22 · M03-13 · sem etapa final, a tarefa sem movimento no período não conta")]
        public async Task SemEtapaFinalSoOMovimentoDoPeriodo()
        {
            var dado = DadoCom(("outubro", Concluida("ana", "2026-10-31T23:59:59.997")), ("novembro", Concluida("ana", "2026-11-05T10:00:00")));
            dado["etapas"] = JsonNode.Parse("""{ "concluido": { "final": false } }""");

            var (inicio, cadastro) = await AbrirAsync(dado);

            Assert.Empty(Conferencia.Diferencas(JsonNode.Parse("""[ { "colaborador": "ana", "total": 1, "tarefas": ["novembro"] } ]"""),
                ExecutorDoInicio.Ranking(inicio, cadastro)));
        }

        [Fact(DisplayName = "COM-05, COM-22 · M03-14 · a tarefa em que só o Atendimento teve responsável não conta para ninguém")]
        public async Task SoOAtendimentoTeveResponsavel()
        {
            var tarefa = JsonNode.Parse("""
                { "etapa": "concluido", "dataCadastro": "2026-11-02T08:00:00", "historico": [
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "A", "dataHora": "2026-11-03T09:00:00" }] }
                """)!.AsObject();

            var (inicio, cadastro) = await AbrirAsync(DadoCom(("t1", tarefa)));

            Assert.Empty(ExecutorDoInicio.Ranking(inicio, cadastro)!);
        }
    }
}
