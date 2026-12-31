using System.Net;
using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Os Históricos pela API (M03-04): os casos M01-103 e M01-104 contra a saída guardada, por igualdade, e o que eles
    /// não cobrem dos dois endpoints. Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDosHistoricosTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private const string Tarefas = "/api/projetos/tarefas/relatorio-historico";
        private const string Atendimentos = "/api/relatorios/historico-atendimentos";

        public static IEnumerable<TheoryDataRow<string>> CasosDosHistoricos() =>
            Casos.DoBackend("historico", ExecutorDoBackend.Acoes);

        [Theory]
        [MemberData(nameof(CasosDosHistoricos))]
        public async Task CasoDosHistoricos(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var cadastro = await MontarAsync(caso.Dado);
            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);
            Assert.Empty(ItensDosHistoricosTestes.Diferencas(caso, obtido));
        }

        [Fact(DisplayName = "COM-02 · M03-04 · o Histórico de Tarefas monta cada tarefa inteira até o fim do período, e só com o histórico completo")]
        public async Task TarefaInteira()
        {
            var cadastro = await MontarAsync(Casos.Ler("historico/M01-103.json").Dado);

            // t2 esteve em 07/11 na Elaboração; a Aprovação de 09/11 é depois do fim.
            var completo = await LerAsync(cadastro, $"{Tarefas}?historicoCompleto=true&dataInicio=2026-11-07T00:00:00&dataFim=2026-11-07T23:59:59");
            var item = Assert.Single(completo["itens"]!.AsArray())!;
            Assert.Equal(cadastro.Tarefas["t2"], item["id"]!.GetValue<int>());
            Assert.Equal(["Atendimento", "Análise", "Elaboração", "Aprovação"], item["linhas"]!.AsArray().Select(l => l!["etapaNome"]!.GetValue<string>()));
            Assert.Equal("2026-11-07T08:00:00", item["dataConclusao"]!.GetValue<string>());

            var soOsEventos = await LerAsync(cadastro, Tarefas);
            Assert.NotEmpty(soOsEventos["registros"]!.AsArray());
            Assert.Empty(soOsEventos["itens"]!.AsArray());
        }

        [Fact(DisplayName = "HIS-01 · M01-123 · a etapa do filtro é a de hoje, e a tarefa vem com os eventos do período em qualquer etapa")]
        public async Task EtapaAtual()
        {
            // As três passaram pela Elaboração em novembro; só t2 ainda está nela, e t3 voltou ao Atendimento.
            static string Tarefa(string etapa) => $$"""
                { "etapa": {{etapa}}, "responsavel": "ana", "dataCadastro": "2026-11-02T08:00:00", "historico": [
                    { "tipo": "E", "colaborador": "ana", "etapa": "analise", "dataHora": "2026-11-03T08:00:00" },
                    { "tipo": "E", "colaborador": "ana", "etapa": "elaboracao", "dataHora": "2026-11-04T08:00:00" }] }
                """;
            var cadastro = await MontarAsync(JsonNode.Parse($$"""
                { "tarefas": { "t1": {{Tarefa("\"aprovacao\"")}}, "t2": {{Tarefa("\"elaboracao\"")}}, "t3": {{Tarefa("null")}} } }
                """)!.AsObject());

            async Task<string> Ler(string etapa, string periodo)
            {
                var resposta = await LerAsync(cadastro, $"{Tarefas}?historicoCompleto=true&etapaId={cadastro.Etapas[etapa]}&{periodo}");
                var registros = resposta["registros"]!.AsArray();
                Assert.All(registros, r => Assert.True(r!["dentroDoFiltro"]!.GetValue<bool>()));
                var itens = resposta["itens"]!.AsArray().Select(i => cadastro.ChaveDaTarefa(i!["id"]!.GetValue<int>()));
                return $"{string.Join(" ", itens)}: {string.Join(" ", registros.Select(r => r!["etapaNome"]!.GetValue<string>()).Order())}";
            }

            const string novembro = "dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59";
            Assert.Equal("t2: Análise Elaboração", await Ler("elaboracao", novembro));
            Assert.Equal("t1: Análise Elaboração", await Ler("aprovacao", novembro));
            Assert.Equal(": ", await Ler("analise", novembro));
            // O período continua valendo: sem evento nele, a tarefa parada na etapa não aparece.
            Assert.Equal(": ", await Ler("elaboracao", "dataInicio=2026-12-01T00:00:00&dataFim=2026-12-31T23:59:59"));
        }

        [Fact(DisplayName = "COM-02, COM-04 · M03-04 · o Histórico de Atendimentos corta no segundo exato, e os filtros valem para os eventos e os itens")]
        public async Task FiltrosDosAtendimentos()
        {
            var cadastro = await MontarAsync(Casos.Ler("historico/M01-104.json").Dado);
            async Task<string> Ler(string consulta)
            {
                var resposta = await LerAsync(cadastro, $"{Atendimentos}?{consulta}");
                var itens = resposta["itens"]!.AsArray().Select(i => cadastro.ChaveDoAtendimento(i!["id"]!.GetValue<int>()));
                return $"{resposta["registros"]!.AsArray().Count} eventos, itens: {string.Join(" ", itens)}";
            }

            Assert.Equal("6 eventos, itens: a3 a1", await Ler(""));
            Assert.Equal("4 eventos, itens: a3 a1", await Ler("tipo=C"));
            Assert.Equal("2 eventos, itens: ", await Ler("tipo=R"));
            Assert.Equal("1 eventos, itens: a1", await Ler($"colaboradorId={cadastro.Colaborador("bia").Id}"));
            Assert.Equal("0 eventos, itens: ", await Ler($"clienteId={int.MaxValue}"));
            // a1 foi concluído em 04/11 às 10:40:00: entra com o fim nesse segundo e não com o fim no anterior.
            Assert.Equal("1 eventos, itens: a1", await Ler("dataInicio=2026-11-04T00:00:00&dataFim=2026-11-04T10:40:00"));
            Assert.Equal("0 eventos, itens: ", await Ler("dataInicio=2026-11-04T00:00:00&dataFim=2026-11-04T10:39:59"));
        }

        [Fact(DisplayName = "COM-04 · M01-117 · concluído em novembro e de novo em dezembro, o atendimento só vem agrupado em dezembro, e a Detalhada mostra as duas conclusões")]
        public async Task ConcluidoDeNovoEmOutroMes()
        {
            var cadastro = await MontarAsync(Casos.Ler("comissao/M01-115.json").Dado);
            const string novembro = "dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59";
            const string dezembro = "dataInicio=2026-12-01T00:00:00&dataFim=2026-12-31T23:59:59";

            foreach (var consulta in new[] { novembro, $"{novembro}&tipo=C", $"{novembro}&colaboradorId={cadastro.Colaborador("bia").Id}" })
            {
                var antigo = await LerAsync(cadastro, $"{Atendimentos}?{consulta}");
                Assert.Single(antigo["registros"]!.AsArray());
                Assert.Empty(antigo["itens"]!.AsArray());
            }

            var novo = await LerAsync(cadastro, $"{Atendimentos}?{dezembro}");
            Assert.Equal(2, novo["registros"]!.AsArray().Count);
            var item = Assert.Single(novo["itens"]!.AsArray())!;
            Assert.Equal(cadastro.Colaborador("caio").Id, item["desenvolvedorId"]!.GetValue<int>());
        }

        [Fact(DisplayName = "COM-04 · M03-04 · o Histórico de Atendimentos conclui antes os agendamentos vencidos")]
        public async Task AgendamentoVencido()
        {
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "atendimentos": { "a1": { "colaboradores": ["bia"], "cadastradoPor": "caio", "status": "A",
                    "inicio": "2025-11-10T09:00:00", "fim": "2025-11-10T10:30:00" } } }
                """)!.AsObject());

            var resposta = await LerAsync(cadastro, Atendimentos);

            // Concluídos antes da leitura: o evento já vem na visão Detalhada deste mesmo pedido.
            Assert.Equal("C", Assert.Single(resposta["registros"]!.AsArray())!["tipo"]!.GetValue<string>());
            var item = Assert.Single(resposta["itens"]!.AsArray())!;
            Assert.Equal("2025-11-10T10:30:00", item["linhas"]![1]!["dataHora"]!.GetValue<string>());
        }

        [Theory(DisplayName = "COM-04 · M03-04 · a ação Agendamento traz só os agendamentos do período, nos dois endpoints")]
        [InlineData(Atendimentos)]
        [InlineData("/api/atendimentos/historico-acoes")]
        public async Task AcaoAgendamento(string rota)
        {
            // Issue #83: a tela oferece a ação, e o servidor recusava com 400.
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "atendimentos": {
                    "a1": { "colaboradores": ["bia"], "status": "A", "inicio": "2026-11-20T14:00:00", "historico": [
                        { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-20T14:00:00" }] },
                    "a2": { "colaboradores": ["bia"], "status": "A", "inicio": "2026-12-01T09:00:00", "historico": [
                        { "tipo": "A", "colaborador": "caio", "dataHora": "2026-12-01T09:00:00" }] },
                    "a3": { "colaboradores": ["bia"], "status": "A", "inicio": "2026-11-10T09:00:00", "historico": [
                        { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-10T09:00:00" },
                        { "tipo": "C", "colaborador": "bia", "dataHora": "2026-11-10T10:00:00" },
                        { "tipo": "R", "colaborador": "bia", "dataHora": "2026-11-11T08:00:00" }] } } }
                """)!.AsObject());

            var resposta = await LerAsync(cadastro, $"{rota}?tipo=A&dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59");
            var eventos = (rota == Atendimentos ? resposta["registros"]! : resposta).AsArray();
            Assert.Equal(["A a1", "A a3"], eventos.Select(e =>
                $"{e!["tipo"]!.GetValue<string>()} {cadastro.ChaveDoAtendimento(e["atendimentoId"]!.GetValue<int>())}"));
        }

        [Theory(DisplayName = "COM-04 · M03-04 · a ação que o histórico de atendimentos não filtra é recusada com 400, nos dois endpoints")]
        [InlineData(Atendimentos)]
        [InlineData("/api/atendimentos/historico-acoes")]
        public async Task AcaoInvalida(string rota)
        {
            var cadastro = await MontarAsync();
            var resposta = await ClientePara(cadastro, "adm").GetAsync($"{rota}?tipo=X", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
            Assert.Contains("O parametro 'tipo' deve ser", await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        [Theory(DisplayName = "M03-04 · sem token, as rotas dos Históricos respondem 401")]
        [InlineData(Atendimentos)]
        [InlineData(Tarefas + "?historicoCompleto=true")]
        public async Task SemToken(string rota)
        {
            var resposta = await Banco.Api.CreateClient().GetAsync(rota, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        }

        [Theory(DisplayName = "M03-04 · parâmetro que não é data ou número responde 400")]
        [InlineData("dataInicio=abc")]
        [InlineData("dataFim=2026-13-01T00:00:00")]
        [InlineData("colaboradorId=abc")]
        [InlineData("clienteId=abc")]
        public async Task ParametroInvalido(string consulta)
        {
            var cadastro = await MontarAsync();
            var resposta = await ClientePara(cadastro, "adm").GetAsync($"{Atendimentos}?{consulta}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        }

        [Fact(DisplayName = "COM-04 · M03-04 · a visão Detalhada recebe os mesmos eventos, na mesma ordem, que historico-acoes dava")]
        public async Task EventosComoAntes()
        {
            var cadastro = await MontarAsync(Casos.Ler("historico/M01-104.json").Dado);
            string[] consultas = ["", "tipo=C", "tipo=R", $"colaboradorId={cadastro.Colaborador("ana").Id}",
                "dataInicio=2026-11-06T00:00:00&dataFim=2026-11-10T10:00:00", "dataFim=2026-11-06T09:59:59"];
            foreach (var consulta in consultas)
            {
                var antes = await LerAsync(cadastro, $"/api/atendimentos/historico-acoes?{consulta}");
                var agora = (await LerAsync(cadastro, $"{Atendimentos}?{consulta}"))["registros"];
                Assert.NotEmpty(antes.AsArray());
                Assert.True(JsonNode.DeepEquals(antes, agora), $"'{consulta}': antes {antes.ToJsonString()}, agora {agora!.ToJsonString()}");
            }
        }

        [Fact(DisplayName = "COM-02 · M03-04 · o Histórico de Tarefas corta no segundo exato, diz a situação de hoje e não monta a última ocorrência")]
        public async Task CorteESituacaoDasTarefas()
        {
            var cadastro = await MontarAsync(Casos.Ler("historico/M01-103.json").Dado);
            async Task<string[]> Itens(string consulta) =>
                (await LerAsync(cadastro, $"{Tarefas}?historicoCompleto=true&{consulta}"))["itens"]!.AsArray()
                    .Select(i => cadastro.ChaveDaTarefa(i!["id"]!.GetValue<int>())!).Order().ToArray();

            // t1 foi concluída em 06/11 às 15:00:00.
            Assert.Equal(["t1"], await Itens("dataInicio=2026-11-06T09:00:00&dataFim=2026-11-06T15:00:00"));
            Assert.Empty(await Itens("dataInicio=2026-11-06T09:00:00&dataFim=2026-11-06T14:59:59"));
            // t5 não teve responsável em passagem nenhuma (COM-05).
            Assert.Equal(["t1", "t2", "t3", "t4"], await Itens(""));

            var registros = (await LerAsync(cadastro, $"{Tarefas}?historicoCompleto=true"))["registros"]!.AsArray();
            var concluidas = registros.Where(r => r!["tarefaConcluida"]!.GetValue<bool>())
                .Select(r => cadastro.ChaveDaTarefa(r!["tarefaId"]!.GetValue<int>())!).Distinct().Order();
            Assert.Equal(["t1", "t3"], concluidas);

            var ultima = await LerAsync(cadastro, $"{Tarefas}?historicoCompleto=true&ultimaOcorrencia=true");
            Assert.NotEmpty(ultima["registros"]!.AsArray());
            Assert.Empty(ultima["itens"]!.AsArray());
        }

        private async Task<JsonNode> LerAsync(CadastroMontado cadastro, string rota)
        {
            var resposta = await ClientePara(cadastro, "adm").GetAsync(rota, TestContext.Current.CancellationToken);
            var corpo = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(resposta.StatusCode == HttpStatusCode.OK, $"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!;
        }
    }
}
