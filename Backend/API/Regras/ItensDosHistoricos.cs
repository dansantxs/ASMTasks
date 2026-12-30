using API.DTOs.Projetos;
using API.DTOs.Relatorios;
using API.Models;

namespace API.Regras
{
    /// <summary>
    /// Os itens da visão Agrupada do Histórico de Tarefas e do Histórico de Atendimentos: a mesma montagem da
    /// Comissão, sem os recortes dela (M03-04; design do M03, D3). Filtros, ordem dos blocos e formato são da tela.
    /// Funções puras (ADR 0003, item 1).
    /// </summary>
    public static class ItensDosHistoricos
    {
        /// <summary>
        /// Um item por tarefa. <paramref name="eventos"/>: o histórico completo das tarefas que os filtros escolheram,
        /// até o fim do período, do mais recente para o mais antigo.
        /// </summary>
        public static List<ItemDoRelatorioResponse> DasTarefas(IEnumerable<TarefaHistoricoRelatorioResponse> eventos,
            IEnumerable<Etapa> etapas, bool usarNomeFantasia) =>
            ParaResposta(MontagemDeItens.MontarTodasAsTarefas(
                new DadosDoRelatorio(eventos, [], [], [], etapas, usarNomeFantasia)));

        /// <summary>
        /// Um item por atendimento com a última conclusão entre os eventos e ainda Realizado, como na Comissão (COM-04);
        /// os outros só aparecem na visão Detalhada (M01-104). <paramref name="eventos"/>: os dos filtros da tela, do mais recente para o mais antigo.
        /// <paramref name="atendimentos"/>: ao menos os das conclusões.
        /// </summary>
        public static List<ItemDoRelatorioResponse> DosAtendimentos(IEnumerable<AtendimentoHistoricoRelatorioItem> eventos,
            IEnumerable<Atendimento> atendimentos, IEnumerable<Colaborador> colaboradores, bool usarNomeFantasia) =>
            ParaResposta(MontagemDeItens.Montar(
                new DadosDoRelatorio([], eventos, atendimentos, colaboradores, [], usarNomeFantasia),
                TipoDoRelatorio.Atendimento, inicioPeriodo: null));

        private static List<ItemDoRelatorioResponse> ParaResposta(IEnumerable<ItemDoRelatorio> itens) =>
            itens.Select(item => RespostaDoItem.Preencher(new ItemDoRelatorioResponse(), item)).ToList();
    }
}
