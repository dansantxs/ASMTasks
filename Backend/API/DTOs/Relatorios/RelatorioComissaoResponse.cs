namespace API.DTOs.Relatorios
{
    /// <summary>
    /// O Relatório de Comissão pronto para exibir (specs/dominio/comissao.md): as duas visões vêm juntas,
    /// porque saem da mesma montagem (COM-20). O formato das datas e das horas é da tela.
    /// </summary>
    public class RelatorioComissaoResponse
    {
        /// <summary>Visão Detalhada: uma seção por quem recebe o crédito, em ordem alfabética (COM-19).</summary>
        public List<SecaoComissaoResponse> Secoes { get; set; } = [];

        /// <summary>Visão Resumo (COM-20, COM-21).</summary>
        public ResumoComissaoResponse Resumo { get; set; } = new();
    }

    public class SecaoComissaoResponse
    {
        public int ColaboradorId { get; set; }
        public string ColaboradorNome { get; set; } = string.Empty;
        public List<ItemComissaoResponse> Itens { get; set; } = [];
    }

    public class ItemComissaoResponse
    {
        /// <summary>Número do item na seção, a partir de 1 (COM-19).</summary>
        public int Numero { get; set; }

        /// <summary>'tarefa' ou 'atendimento'.</summary>
        public string Tipo { get; set; } = string.Empty;

        /// <summary>Id da tarefa ou do atendimento, conforme o <see cref="Tipo"/>.</summary>
        public int Id { get; set; }

        /// <summary>Nome conforme a configuração "Exibição do nome do cliente".</summary>
        public string ClienteNome { get; set; } = string.Empty;

        /// <summary>'—' no atendimento, que não tem projeto.</summary>
        public string ProjetoTitulo { get; set; } = string.Empty;

        /// <summary>Título da tarefa ou do atendimento.</summary>
        public string Titulo { get; set; } = string.Empty;

        public string? Descricao { get; set; }

        /// <summary>Quem recebe o crédito por elaboração (COM-10 a COM-12).</summary>
        public int? DesenvolvedorId { get; set; }
        public string? DesenvolvedorNome { get; set; }

        /// <summary>Quem recebe o crédito por teste (COM-14); null no atendimento e na tarefa sem teste.</summary>
        public int? AprovadorId { get; set; }
        public string? AprovadorNome { get; set; }

        /// <summary>A mais recente das passagens (COM-19).</summary>
        public DateTime? DataConclusao { get; set; }

        // COM-09: tempos em minutos; zero no atendimento.
        public int ExecucaoPrevistaMin { get; set; }
        public int TestePrevistoMin { get; set; }
        public int ExecucaoRealizadaMin { get; set; }
        public int TesteRealizadoMin { get; set; }

        /// <summary>COM-21: do início ao fim marcados do atendimento; zero na tarefa.</summary>
        public int DuracaoAgendadaMin { get; set; }

        /// <summary>COM-09: a linha de tempos pronta ('Execução: 2h (prev. 3h) · Teste: 1h'), ou null.</summary>
        public string? Tempos { get; set; }

        /// <summary>As passagens, na ordem do fluxo (COM-06 a COM-08, COM-11).</summary>
        public List<LinhaComissaoResponse> Linhas { get; set; } = [];
    }

    public class LinhaComissaoResponse
    {
        /// <summary>Null nas linhas que não são etapa do cadastro: Atendimento, Reservado, elaboração deduzida.</summary>
        public int? EtapaId { get; set; }
        public string EtapaNome { get; set; } = string.Empty;
        public int? ColaboradorId { get; set; }
        public string ColaboradorNome { get; set; } = string.Empty;
        public DateTime? DataHora { get; set; }
        public string? Observacao { get; set; }
    }

    public class ResumoComissaoResponse
    {
        public List<LinhaResumoComissaoResponse> Linhas { get; set; } = [];

        /// <summary>COM-20: a linha final, a soma das duas colunas.</summary>
        public TotalResumoComissaoResponse Total { get; set; } = new();
    }

    public class LinhaResumoComissaoResponse
    {
        public int ColaboradorId { get; set; }
        public string ColaboradorNome { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Minutos { get; set; }
    }

    public class TotalResumoComissaoResponse
    {
        public int Total { get; set; }
        public int Minutos { get; set; }
    }
}
