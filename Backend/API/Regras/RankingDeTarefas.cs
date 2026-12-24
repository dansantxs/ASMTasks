using API.DTOs.Projetos;
using API.Models;

namespace API.Regras
{
    /// <summary>Quem recebe o crédito por elaboração de uma tarefa.</summary>
    public sealed record CreditoDeTarefa(int TarefaId, int ColaboradorId);

    /// <summary>
    /// COM-22: o ranking "Tarefas Concluídas por Colaborador" do Início conta as mesmas tarefas, com o mesmo crédito,
    /// do Relatório de Comissão no tipo Elaboração, sem filtros. Por isso não há conta própria aqui: sai de
    /// MontagemDeItens (design do M03, D4). Ordenar, contar e limitar a lista é do DashboardDAO.
    /// </summary>
    public static class RankingDeTarefas
    {
        /// <summary>
        /// Um par por tarefa creditada. <paramref name="eventos"/>: o histórico completo das tarefas com movimento no
        /// período, até o fim dele (COM-02). <paramref name="inicioPeriodo"/>: o recorte de COM-03.
        /// </summary>
        public static List<CreditoDeTarefa> Creditos(IEnumerable<TarefaHistoricoRelatorioResponse> eventos,
            IEnumerable<Etapa> etapas, DateTime? inicioPeriodo)
        {
            // Só as tarefas: os atendimentos, os colaboradores e o nome do cliente não entram no crédito delas.
            var dados = new DadosDoRelatorio(eventos, [], [], [], etapas, UsarNomeFantasia: false);
            return MontagemDeItens.Montar(dados, TipoDoRelatorio.Tarefa, inicioPeriodo)
                .Select(item => new CreditoDeTarefa(item.Id, item.Desenvolvedor!.ColaboradorId))
                .ToList();
        }
    }
}
