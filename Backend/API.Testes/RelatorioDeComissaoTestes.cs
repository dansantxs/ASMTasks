using System.Text.Json.Nodes;
using API.Controllers;
using API.DTOs.Projetos;
using API.DTOs.Relatorios;
using API.Models;
using API.Regras;
using API.Testes.Infra;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace API.Testes
{
    /// <summary>
    /// Os casos de `gerarComissao` direto em RelatorioDeComissao, sem banco (ADR 0003, item 6), e o que eles não
    /// cobrem. O teste que vale para o cenário continua sendo o da API (CasosDaComissaoTestes), que confere
    /// também o SQL.
    /// </summary>
    public class RelatorioDeComissaoTestes
    {
        private static IEnumerable<Caso> CasosDoRelatorio() =>
            Casos.Carregar().Where(c => c.Acao == ExecutorDoBackend.GerarComissao);

        public static IEnumerable<TheoryDataRow<string>> CasosDaComissao() =>
            CasosDoRelatorio().Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        [Theory]
        [MemberData(nameof(CasosDaComissao))]
        public Task CasoDaComissao(string arquivo) => ConferirAsync(arquivo, ExecutorDaComissao.Partes);

        public static IEnumerable<TheoryDataRow<string>> CasosDasOutrasAcoes() =>
            Casos.Carregar().Where(c => c.Acao is ExecutorDoBackend.ExportarComissao or ExecutorDoBackend.CompararCredito)
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        /// <summary>M03-05 e os casos de compararCredito, com o ranking. A consulta do período só a API confere.</summary>
        [Theory]
        [MemberData(nameof(CasosDasOutrasAcoes))]
        public Task CasoDeOutraAcao(string arquivo) => ConferirAsync(arquivo, [.. ExecutorDaComissao.Partes, "relatorios", "ranking"]);

        private static async Task ConferirAsync(string arquivo, string[] partes)
        {
            var caso = Casos.Ler(arquivo);
            var obtido = await ExecutorDaComissao.NaFuncaoPuraAsync(caso);

            var esperado = new JsonObject();
            foreach (var parte in partes.Where(caso.Entao.ContainsKey))
                esperado[parte] = caso.Entao[parte]?.DeepClone();

            var diferencas = Conferencia.Diferencas(esperado, obtido)
                .Concat(ExecutorDaComissao.CamposDesconhecidos(esperado, obtido)).ToList();
            if (caso.Acao == ExecutorDoBackend.CompararCredito) diferencas.AddRange(ExecutorDoInicio.DiferencasDoResumo(obtido));
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        [Theory]
        [MemberData(nameof(CasosDoPeriodoPadrao))]
        public void PeriodoPadraoDoCaso(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var (inicio, fim) = PeriodoPadrao.DaComissao(RelogioDeTeste.Dia(caso.Quando["hoje"]!.GetValue<string>()));
            Assert.Equal((caso.Entao["periodo"]!["inicio"]!.GetValue<string>(), caso.Entao["periodo"]!["fim"]!.GetValue<string>()),
                ($"{inicio:yyyy-MM-dd}", $"{fim:yyyy-MM-dd}"));
        }

        public static IEnumerable<TheoryDataRow<string>> CasosDoPeriodoPadrao() =>
            Casos.Carregar().Where(c => c.Acao == ExecutorDoBackend.AbrirComissao)
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        // quando.variacoes é recurso do executor: uma troca que não fosse gerada passaria sem ser notada.

        [Fact(DisplayName = "M01-49 · cada caso com variações espera um resultado para cada uma")]
        public void VariacoesTemResultado()
        {
            var comVariacoes = CasosDoRelatorio().Where(c => c.Quando.ContainsKey("variacoes")).ToList();
            Assert.NotEmpty(comVariacoes);
            Assert.All(comVariacoes, c =>
            {
                var esperadas = c.Entao["variacoes"]!.AsArray();
                Assert.Equal(c.Quando["variacoes"]!.AsArray().Count, esperadas.Count);
                Assert.All(esperadas, e => Assert.NotEmpty(e!.AsObject()));
            });
        }

        [Fact(DisplayName = "M01-49 · a variação não pode trocar o período")]
        public async Task VariacaoNaoTrocaOPeriodo()
        {
            var caso = Casos.Ler("comissao/M01-49.json");
            caso.Quando["variacoes"] = JsonNode.Parse("""[ { "periodo": { "inicio": "2026-10-01", "fim": "2026-10-31" } } ]""");
            var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => ExecutorDaComissao.NaFuncaoPuraAsync(caso));
            Assert.Contains("periodo", erro.Message);
        }

        [Fact(DisplayName = "M01-49 · a variação é gerada com a opção trocada, e o resultado da geração original não serve para ela")]
        public async Task VariacaoEGerada()
        {
            var caso = Casos.Ler("comissao/M01-49.json");
            var obtido = await ExecutorDaComissao.NaFuncaoPuraAsync(caso);
            Assert.Empty(Conferencia.Diferencas(caso.Entao["variacoes"], obtido["variacoes"]));
            Assert.NotEmpty(Conferencia.Diferencas(caso.Entao["secoes"], obtido["variacoes"]![0]!["secoes"]));
        }

        [Fact(DisplayName = "M03-01 · os 47 casos que o cenário cita estão entre os conferidos")]
        public void CasosDoCenario()
        {
            var citados = Enumerable.Range(7, 48).Where(n => n != 38).Select(n => $"M01-{n:00}").ToList();
            Assert.Equal(47, citados.Count);
            Assert.Empty(citados.Except(CasosDoRelatorio().Select(c => c.Cenario)));
        }

        [Fact(DisplayName = "M03-01 · os 47 casos rodam também pela API, e nenhuma parte do então fica sem conferir")]
        public void NenhumaParteFicaDeFora()
        {
            var pelaApi = CasosDaComissaoTestes.CasosDaComissao().Select(l => Casos.Ler(l.Data)).ToList();
            Assert.Equal(CasosDoRelatorio().Select(c => c.Arquivo), pelaApi.Select(c => c.Arquivo));

            // `pedido` é do frontend (o texto que a tela envia) e `servidor` é o recorte que só a API confere.
            var semConferencia = pelaApi.SelectMany(c => c.Entao.Select(p => p.Key))
                .Except(ExecutorDaComissao.Partes).Except(["pedido", "servidor"]);
            Assert.Empty(semConferencia);

            var doBackend = Casos.Camadas()["acoes"]![ExecutorDoBackend.GerarComissao]!.AsObject()
                .Where(p => Casos.CamadasDaParte(p.Value).Contains(Casos.Backend))
                .Select(p => p.Key);
            Assert.Equal(ExecutorDaComissao.Partes.Append("servidor").Order(), doBackend.Order());
        }

        [Fact(DisplayName = "M03-01 · campo do então que o executor não devolve é apontado, mesmo esperando null")]
        public void CampoDesconhecidoFalha()
        {
            var obtido = JsonNode.Parse("""{ "itens": { "t1": { "linhas": [ { "etapa": "x", "observacao": null } ] } } }""");
            var certo = JsonNode.Parse("""{ "itens": { "t1": { "linhas": [ { "observacao": null } ] } } }""");
            var errado = JsonNode.Parse("""{ "itens": { "t1": { "linhas": [ { "observacoa": null } ] } } }""");

            Assert.Empty(ExecutorDaComissao.CamposDesconhecidos(certo, obtido));
            Assert.Empty(Conferencia.Diferencas(errado, obtido));
            Assert.Single(ExecutorDaComissao.CamposDesconhecidos(errado, obtido));
        }

        private const int Elaboracao = 1, Concluido = 2;
        private static readonly DateTime _dia = new(2026, 11, 10, 10, 0, 0);

        [Fact(DisplayName = "COM-19 · M03-01 · a ordem alfabética não diferencia maiúsculas nem acentos, e espaço e pontuação contam como no localeCompare da tela")]
        public void OrdemAlfabetica()
        {
            // A ordem é a de localeCompare(b, 'pt-BR', { sensitivity: 'base' }); nenhum par aqui empata.
            string[] nomes = ["", "- Zeta", "'Zeta", "1 Real", "Águia", "alfa", "Alfa Beta", "ALFA GAMA", "alfa-beta", "Alfabeta",
                "ÁLVARO", "Caça", "Cação", "Cacau", "Élder", "Elder Souza", "Éverton", "Ônibus", "Zeta"];
            Assert.Equal(nomes, Clientes(nomes.Reverse(), new OpcoesDaComissao()));
            Assert.Equal(nomes.Reverse(), Clientes(nomes, new OpcoesDaComissao(Decrescente: true)));
        }

        [Fact(DisplayName = "COM-19 · M03-01 · itens que empatam no cliente e na data ficam na ordem em que chegaram, nos dois sentidos")]
        public void EmpateEstavel()
        {
            string[] nomes = ["ação", "Acao", "AÇÃO", "acão"];
            foreach (var decrescente in new[] { false, true })
                foreach (var porData in new[] { false, true })
                    Assert.Equal(nomes, Clientes(nomes, new OpcoesDaComissao(OrdenarPorData: porData, Decrescente: decrescente)));
        }

        /// <summary>Uma tarefa de Ana por cliente, todas concluídas no mesmo instante; os clientes na ordem da seção.</summary>
        private static List<string> Clientes(IEnumerable<string> nomes, OpcoesDaComissao opcoes)
        {
            var eventos = nomes.SelectMany((nome, i) => new[]
            {
                Evento(i, 3, 'E', "Ana", Concluido, "Concluído", nome),
                Evento(i, 2, 'E', null, Elaboracao, "Elaboração", nome),
                Evento(i, 1, 'A', "Ana", null, null, nome)
            });
            var dados = new DadosDoRelatorio(eventos, [], [], [],
                [new Etapa { Id = Elaboracao, Nome = "Elaboração", Ordem = 1, EhEtapaElaboracao = true }, new Etapa { Id = Concluido, Nome = "Concluído", Ordem = 2, EhEtapaFinal = true }],
                false);
            return Assert.Single(RelatorioDeComissao.Gerar(dados, opcoes).Secoes).Itens.Select(i => i.ClienteNome).ToList();
        }

        private static TarefaHistoricoRelatorioResponse Evento(int tarefa, int id, char tipo, string? colaborador, int? etapaId,
            string? etapa, string cliente) => new()
            {
                Id = tarefa * 10 + id,
                TarefaId = tarefa + 1,
                Tipo = tipo,
                ColaboradorId = colaborador == null ? null : 100,
                ColaboradorNome = colaborador,
                EtapaId = etapaId,
                EtapaNome = etapa,
                EhEtapaElaboracao = etapaId == Elaboracao,
                ClienteNome = cliente,
                DataHoraAcao = _dia
            };

        // Os parâmetros do endpoint. A leitura deles vem antes de qualquer acesso ao banco.

        [Theory(DisplayName = "M03-01 · parâmetro inválido responde 400 com a mensagem em português")]
        [InlineData("dataInicio", "01/11/2026")]
        [InlineData("dataInicio", "2026-11-01")]
        [InlineData("dataInicio", "2026-11-01T03:00:00Z")]
        [InlineData("dataInicio", "0020-11-01T00:00:00")]
        [InlineData("dataFim", "2026-11-31T23:59:59")]
        [InlineData("tipo", "tarefas")]
        [InlineData("colaboradorId", "ana")]
        [InlineData("colaboradorId", "0")]
        [InlineData("clienteId", "-1")]
        [InlineData("ordem", "nome")]
        [InlineData("direcao", "ASC")]
        [InlineData("totalizarPor", "aprovacao")]
        public async Task ParametroInvalido(string parametro, string valor)
        {
            var pedido = new RelatorioComissaoRequest();
            typeof(RelatorioComissaoRequest).GetProperties()
                .Single(p => p.Name.Equals(parametro, StringComparison.OrdinalIgnoreCase))
                .SetValue(pedido, valor);

            var resposta = await new RelatoriosController(null!, new RelogioDoSistema(), NullLogger<RelatoriosController>.Instance).ObterComissao(pedido);

            var recusa = Assert.IsType<BadRequestObjectResult>(resposta);
            var erro = Assert.IsType<string>(recusa.Value!.GetType().GetProperty("erro")!.GetValue(recusa.Value));
            Assert.StartsWith($"O parâmetro '{parametro}' deve ser ", erro);
        }

        [Fact(DisplayName = "COM-02, COM-16, COM-19, COM-20 · M03-01 · parâmetro em branco vale o padrão da tela, e data em branco é sem limite")]
        public void ParametrosEmBranco()
        {
            var padrao = new OpcoesDaComissao(null, null, TipoDoRelatorio.Todos, null, null, false, false, false);
            Assert.Equal(padrao, OpcoesDaComissao.Ler(new RelatorioComissaoRequest()));
            Assert.Equal(padrao, OpcoesDaComissao.Ler(new RelatorioComissaoRequest { DataInicio = "", Tipo = "", ColaboradorId = " ", Ordem = "" }));
        }

        [Fact(DisplayName = "COM-02 · M03-11 · a consulta vai até antes do segundo seguinte ao fim do período, e sem fim não há limite")]
        public void LimiteDaConsulta()
        {
            DateTime? AntesDe(string? fim) => OpcoesDaComissao.Ler(new RelatorioComissaoRequest { DataFim = fim }).AntesDe;
            Assert.Equal(new DateTime(2026, 12, 1), AntesDe("2026-11-30T23:59:59"));
            Assert.Null(AntesDe(null));
            Assert.Null(AntesDe("9999-12-31T23:59:59"));
        }

        [Fact(DisplayName = "COM-02, COM-16, COM-19, COM-20 · M03-01 · cada parâmetro vai para a opção dele")]
        public void ParametrosPreenchidos()
        {
            var pedido = new RelatorioComissaoRequest
            {
                DataInicio = "2026-11-01T00:00:00", DataFim = "2026-11-30T23:59:59", Tipo = "teste", ColaboradorId = "7",
                ClienteId = "9", Ordem = "data", Direcao = "desc", TotalizarPor = "teste"
            };
            Assert.Equal(new OpcoesDaComissao(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30, 23, 59, 59),
                TipoDoRelatorio.Teste, 7, 9, true, true, true), OpcoesDaComissao.Ler(pedido));
        }
    }
}
