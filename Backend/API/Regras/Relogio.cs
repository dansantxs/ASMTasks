namespace API.Regras
{
    /// <summary>
    /// O dia de hoje para as regras que dependem da data: o período padrão da Comissão (COM-01) e o período do
    /// Início. Quem chama lê o relógio e passa o dia às regras, que não o consultam (ADR 0003, item 1). Não é o
    /// TimeProvider do .NET, que o ASP.NET também usa na autenticação: o teste muda o dia sem mexer nela.
    /// </summary>
    public interface IRelogio
    {
        DateTime Hoje { get; }
    }

    /// <summary>O relógio do servidor, na hora local dele, como as datas que o sistema grava.</summary>
    public sealed class RelogioDoSistema : IRelogio
    {
        public DateTime Hoje => DateTime.Today;
    }
}
