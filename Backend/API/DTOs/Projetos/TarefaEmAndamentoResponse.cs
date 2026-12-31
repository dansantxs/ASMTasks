namespace API.DTOs.Projetos
{
    public class TarefaEmAndamentoResponse
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string ProjetoTitulo { get; set; } = string.Empty;
        public DateTime DataHoraInicio { get; set; }

        /// <summary>ETP-26: quando ela será pausada sozinha (ETP-24, ETP-25), e por quê: "expediente" ou "sessao".</summary>
        public DateTime PausaAutomaticaEm { get; set; }
        public string PausaAutomaticaMotivo { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public DateTime? SessaoExpiraEm { get; set; }
    }
}
