using System.Text.Json.Nodes;
using API.DB.DAOs;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// O ranking de tarefas do Início direto em RankingDeTarefas, sem banco (ADR 0003, item 6). O teste que vale para
    /// o cenário é o da API (CasosDoInicioTestes), que confere também o período, a contagem e a ordem, que são do SQL.
    /// </summary>
    public class RankingDeTarefasTestes
    {
        /// <summary>Os casos em que o ranking aparece: com filtro de colaborador (M03-24) ele nem é calculado.</summary>
        public static IEnumerable<TheoryDataRow<string>> CasosDoRanking() =>
            Casos.Carregar().Where(c => c.Acao == ExecutorDoBackend.AbrirInicio && c.Entao["ranking"] is JsonArray)
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        [Theory]
        [MemberData(nameof(CasosDoRanking))]
        public void RankingDoCaso(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var obtido = ExecutorDoInicio.RankingNaFuncaoPura(caso);
            Assert.Empty(Conferencia.Diferencas(caso.Entao["ranking"], obtido));
            Assert.Empty(ExecutorDaComissao.CamposDesconhecidos(caso.Entao["ranking"], obtido));
        }

        [Theory(DisplayName = "COM-03, COM-22 · M03-14 · a janela de cada período do Início, com o fim exclusivo")]
        [InlineData("mesAtual", "2026-12-01", "2027-01-01")]
        [InlineData("mesAnterior", "2026-11-01", "2026-12-01")]
        [InlineData("ultimos30", "2026-11-16", "2026-12-16")]
        public void JanelaDeCadaPeriodo(string periodo, string inicio, string fim)
        {
            var janela = DashboardDAO.ResolverPeriodo(periodo, new DateTime(2026, 12, 15));
            Assert.Equal((DateTime.Parse(inicio), DateTime.Parse(fim)), (janela.Inicio, janela.Fim));
        }

        [Theory(DisplayName = "COM-22 · M03-24 · o ranking é só da visão geral: administrador sem filtro de colaborador")]
        [InlineData(true, null, true)]
        [InlineData(true, 1, false)]
        [InlineData(false, null, false)]
        [InlineData(false, 1, false)]
        public void SoNaVisaoGeral(bool administrador, int? filtro, bool visaoGeral) =>
            Assert.Equal(visaoGeral, DashboardDAO.EhVisaoGlobal(administrador, filtro));

        [Fact(DisplayName = "COM-22 · M03-14 · em todos os casos da Comissão, o ranking credita as mesmas pessoas com os mesmos totais do tipo Elaboração")]
        public async Task MesmoCreditoEmTodosOsCasos()
        {
            var casos = Casos.Carregar().Where(c => c.Acao == ExecutorDoBackend.GerarComissao).ToList();
            Assert.NotEmpty(casos);
            foreach (var caso in casos)
            {
                // O mesmo dado e recorte, sem filtro nem variação, com o ranking do mesmo mês.
                var inicio = DateTime.Parse(caso.Quando["periodo"]!["inicio"]!.GetValue<string>());
                caso.Quando.Remove("colaborador");
                caso.Quando.Remove("variacoes");
                caso.Quando.Remove("totalizarPor");
                caso.Quando["tipo"] = "tarefa";
                caso.Quando["acao"] = ExecutorDoBackend.CompararCredito;
                caso.Quando["hoje"] = $"{inicio.AddMonths(1):yyyy-MM}-15";

                var obtido = await ExecutorDaComissao.NaFuncaoPuraAsync(caso);
                Assert.True(!ExecutorDoInicio.DiferencasDoResumo(obtido).Any(),
                    $"{caso.Nome}: {string.Join("\n", ExecutorDoInicio.DiferencasDoResumo(obtido))}");
            }
        }
    }
}
