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

    public class ItemComissaoResponse : ItemDoRelatorioResponse
    {
        /// <summary>Número do item na seção, a partir de 1 (COM-19).</summary>
        public int Numero { get; set; }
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
