using System.ComponentModel.DataAnnotations;

namespace API.Regras
{
    /// <summary>O filtro de ação do histórico de atendimentos.</summary>
    public static class AcaoDoAtendimento
    {
        /// <summary>Em branco, null (todas); valor inválido lança ValidationException com a mensagem do 400.</summary>
        public static char? Ler(string? tipo)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return null;
            return tipo.Trim().ToUpperInvariant() switch
            {
                "A" => 'A',
                "C" => 'C',
                "R" => 'R',
                _ => throw new ValidationException("O parametro 'tipo' deve ser 'A' (agendamento), 'C' (conclusao) ou 'R' (reabertura).")
            };
        }
    }
}
