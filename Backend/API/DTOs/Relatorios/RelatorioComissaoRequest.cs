namespace API.DTOs.Relatorios
{
    /// <summary>
    /// Parâmetros de GET api/relatorios/comissao como vêm na URL. São textos, e não datas e números, para o
    /// valor inválido receber a mensagem em português de OpcoesDaComissao.Ler, e não a do ASP.NET.
    /// </summary>
    public class RelatorioComissaoRequest
    {
        /// <summary>Início do período, 'AAAA-MM-DDTHH:mm:ss' em hora local e sem fuso (COM-02). Em branco, sem limite.</summary>
        public string? DataInicio { get; set; }

        /// <summary>Fim do período, no mesmo formato, inclusivo (COM-02). Em branco, sem limite.</summary>
        public string? DataFim { get; set; }

        /// <summary>COM-16: 'todos' (padrão), 'tarefa' (Elaboração), 'atendimento' ou 'teste' (Aprovação).</summary>
        public string? Tipo { get; set; }

        /// <summary>COM-17: só os itens que a pessoa elaborou ou concluiu.</summary>
        public string? ColaboradorId { get; set; }

        public string? ClienteId { get; set; }

        /// <summary>COM-19: 'cliente' (padrão) ou 'data', a chave da ordem dos itens em cada seção.</summary>
        public string? Ordem { get; set; }

        /// <summary>COM-19: 'asc' (padrão) ou 'desc'.</summary>
        public string? Direcao { get; set; }

        /// <summary>COM-20: 'elaboracao' (padrão) ou 'teste', o crédito que o Resumo soma.</summary>
        public string? TotalizarPor { get; set; }
    }
}
