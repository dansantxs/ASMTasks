namespace API.Models
{
    public class AtendimentoHistoricoRelatorioItem
    {
        public int Id { get; set; }
        public int AtendimentoId { get; set; }
        public string AtendimentoTitulo { get; set; } = string.Empty;
        public string? AtendimentoDescricao { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNome { get; set; } = string.Empty;

        /// <summary>Para a tela mostrar o cliente conforme a configuracao do sistema.</summary>
        public string? ClienteNomeFantasia { get; set; }
        public char Tipo { get; set; }
        public int ColaboradorId { get; set; }
        public string ColaboradorNome { get; set; } = string.Empty;
        public DateTime DataHoraAcao { get; set; }
        public string? Observacao { get; set; }
        public char AtendimentoStatusAtual { get; set; }

        /// <summary>O atendimento foi concluído de novo depois deste evento, mesmo que fora do período pedido (COM-04).</summary>
        public bool HaConclusaoPosterior { get; set; }
    }
}
