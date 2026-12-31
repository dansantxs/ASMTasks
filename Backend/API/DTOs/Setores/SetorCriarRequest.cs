using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Setores
{
    public class SetorCriarRequest
    {
        [Required]
        [StringLength(100)]
        public string Nome { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Descricao { get; set; }

        /// <summary>ETP-23. Ausente, a alteração mantém a marcação: a tela aberta desde antes do M04 não a envia.</summary>
        public bool? EhSetorTeste { get; set; }
    }
}
