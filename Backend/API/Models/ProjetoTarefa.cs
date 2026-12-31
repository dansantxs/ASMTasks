using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class ProjetoTarefa
    {
        public int Id { get; set; }
        public int ProjetoId { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public int PrioridadeId { get; set; }
        public int? ColaboradorResponsavelId { get; set; }
        public DateTime? DataHoraAtribuicao { get; set; }
        public int? EtapaId { get; set; }
        public DateTime? DataHoraInicio { get; set; }
        public int? SetorId { get; set; }
        public int? CadastradoPorColaboradorId { get; set; }
        public DateTime? DataCadastro { get; set; }
        public int QuantidadeAnexos { get; set; }
        public int? TempoExecucaoValor { get; set; }
        public string? TempoExecucaoUnidade { get; set; }
        public int? TempoTesteValor { get; set; }
        public string? TempoTesteUnidade { get; set; }

        /// <summary>Só leitura: 'Em andamento', 'Pausada' ou 'Ociosa' (ver TarefaSql.StatusAtual).</summary>
        public string StatusAtual { get; set; } = "Ociosa";
        /// <summary>A elaboração já foi iniciada alguma vez — separa Reservado de Em elaboração.</summary>
        public bool ElaboracaoJaIniciada { get; set; }
        /// <summary>ETP-22: está na etapa de elaboração (a marcada no cadastro).</summary>
        public bool EhEtapaElaboracao { get; set; }

        public void ValidarDados()
        {
            if (string.IsNullOrWhiteSpace(Titulo))
                throw new ValidationException("O titulo da tarefa e obrigatorio.");

            if (PrioridadeId <= 0)
                throw new ValidationException("A prioridade da tarefa e obrigatoria.");

            if (SetorId.HasValue && SetorId.Value <= 0)
                throw new ValidationException("O setor da tarefa e invalido.");

            if (ColaboradorResponsavelId.HasValue && ColaboradorResponsavelId.Value <= 0)
                throw new ValidationException("O colaborador responsavel da tarefa e invalido.");

            if (EtapaId.HasValue && EtapaId.Value <= 0)
                throw new ValidationException("A etapa da tarefa e invalida.");

            if (DataHoraAtribuicao.HasValue && !ColaboradorResponsavelId.HasValue)
                throw new ValidationException("A data/hora de atribuicao da tarefa exige colaborador responsavel.");
        }
    }
}
