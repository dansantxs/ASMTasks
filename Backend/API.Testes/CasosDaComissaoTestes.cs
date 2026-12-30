using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Casos de Testes/casos/comissao pela API (ADR 0002, item 7): o relatório pronto de GET
    /// api/relatorios/comissao (M03-01) e o recorte dele (item 8): quais tarefas e eventos vêm pelo período (COM-02),
    /// se a elaboração já tinha sido iniciada em cada evento, os tempos realizados (COM-09) e as conclusões
    /// de atendimento do período (COM-04). O recorte é conferido por igualdade, declarado ou implícito:
    /// é a entrada dos testes sem banco, e uma tarefa a mais ou a menos mudaria o relatório. Um teste por caso, com
    /// o nome do caso (item 9). Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDaComissaoTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        public static IEnumerable<TheoryDataRow<string>> CasosDaComissao() =>
            Casos.DoBackend("comissao", [ExecutorDoBackend.GerarComissao]);

        /// <summary>O período padrão (COM-01), a resposta que a exportação usa (M03-05) e o crédito na Comissão e no ranking.</summary>
        public static IEnumerable<TheoryDataRow<string>> CasosDasOutrasAcoes() =>
            Casos.DoBackend("comissao", ExecutorDoBackend.Acoes.Except([ExecutorDoBackend.GerarComissao]));

        [Theory]
        [MemberData(nameof(CasosDaComissao))]
        public Task CasoDaComissao(string arquivo) => ConferirAsync(arquivo);

        [Theory]
        [MemberData(nameof(CasosDasOutrasAcoes))]
        public Task CasoDeOutraAcao(string arquivo) => ConferirAsync(arquivo);

        private async Task ConferirAsync(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var camadas = Casos.Camadas();
            var cadastro = await MontarAsync(caso.Dado);
            Banco.Api.Relogio.Fixar(caso.Quando["hoje"]?.GetValue<string>());

            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            var esperado = new JsonObject();
            foreach (var parte in Casos.PartesDaCamada(caso, camadas, Casos.Backend))
                esperado[parte] = caso.Entao[parte]?.DeepClone();
            // O recorte vale por extenso (o declarado com os implícitos), e nos dois sentidos: nada a mais.
            var temRecorte = Casos.ServidorDoBackend(caso, camadas);
            if (temRecorte) esperado["servidor"] = ExecutorDoBackend.RecorteEsperadoDaComissao(caso);

            var diferencas = Conferencia.Diferencas(esperado, obtido).ToList();
            diferencas.AddRange(ExecutorDaComissao.CamposDesconhecidos(esperado, obtido));
            if (caso.Acao == ExecutorDoBackend.CompararCredito) diferencas.AddRange(ExecutorDoInicio.DiferencasDoResumo(obtido));
            if (temRecorte)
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

        [Fact(DisplayName = "COM-04 · M03-01 · só a última conclusão traz o atendimento, no mês dela, com os dados atuais do cadastro")]
        public async Task AtendimentosDasConclusoes()
        {
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "atendimentos": {
                    "a1": { "colaboradores": ["bia"], "inicio": "2026-11-10T09:00:00", "fim": "2026-11-10T09:40:00", "status": "R", "concluidoPor": "caio",
                      "dataHoraConclusao": "2026-12-02T10:00:00", "observacaoConclusao": "Refeito", "historico": [
                        { "tipo": "C", "colaborador": "bia", "dataHora": "2026-11-10T10:00:00" },
                        { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-11T10:00:00" },
                        { "tipo": "C", "colaborador": "caio", "dataHora": "2026-12-02T10:00:00" }] },
                    "a2": { "colaboradores": ["bia"], "inicio": "2026-10-10T09:00:00", "status": "R", "concluidoPor": "bia",
                      "dataHoraConclusao": "2026-10-10T10:00:00", "historico": [{ "tipo": "C", "colaborador": "bia", "dataHora": "2026-10-10T10:00:00" }] } } }
                """)!.AsObject());

            // Concluído de novo em dezembro, sai de novembro (#59).
            var novembro = await LerAsync(cadastro, "dataInicio=2026-11-01T00:00:00&dataFim=2026-11-30T23:59:59");
            Assert.Empty(novembro["secoes"]!.AsArray());

            var relatorio = await LerAsync(cadastro, "dataInicio=2026-12-01T00:00:00&dataFim=2026-12-31T23:59:59");

            var secao = Assert.Single(relatorio["secoes"]!.AsArray())!;
            Assert.Equal(cadastro.Colaborador("caio").Id, secao["colaboradorId"]!.GetValue<int>());
            var item = Assert.Single(secao["itens"]!.AsArray())!;
            Assert.Equal((cadastro.Atendimentos["a1"], 40), (item["id"]!.GetValue<int>(), item["duracaoAgendadaMin"]!.GetValue<int>()));
            Assert.Equal(("2026-12-02T10:00:00", "Refeito"),
                (item["linhas"]![1]!["dataHora"]!.GetValue<string>(), item["linhas"]![1]!["observacao"]!.GetValue<string>()));
        }

        [Fact(DisplayName = "COM-02 · M03-11 · o Histórico de Tarefas mantém o corte no segundo exato que recebe")]
        public async Task HistoricoMantemOCorte()
        {
            var cadastro = await MontarAsync(Casos.Ler("comissao/M03-11.json").Dado);

            var resposta = await ClientePara(cadastro, "adm").GetAsync(
                "/api/projetos/tarefas/relatorio-historico?dataInicio=2026-11-30T00:00:00&dataFim=2026-11-30T23:59:59",
                TestContext.Current.CancellationToken);

            var historico = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
            Assert.Empty(historico["registros"]!.AsArray());
        }

        [Theory(DisplayName = "M03-01 · sem token, as rotas da Comissão respondem 401")]
        [InlineData("/api/relatorios/comissao")]
        [InlineData("/api/relatorios/comissao/periodo-padrao")]
        public async Task SemToken(string rota)
        {
            var resposta = await Banco.Api.CreateClient().GetAsync(rota, TestContext.Current.CancellationToken);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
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
