namespace API.DTOs.Relatorios
{
    /// <summary>COM-01: os dois dias do período padrão, 'AAAA-MM-DD', como os campos de data da tela.</summary>
    public class PeriodoPadraoResponse
    {
        public required DateOnly Inicio { get; init; }
        public required DateOnly Fim { get; init; }
    }
}
