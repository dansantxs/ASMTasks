namespace API.Regras
{
    /// <summary>O período em que o Relatório de Comissão abre (COM-01). Função pura.</summary>
    public static class PeriodoPadrao
    {
        /// <summary>COM-01: o último mês fechado, do primeiro ao último dia do mês anterior ao de hoje.</summary>
        public static (DateOnly Inicio, DateOnly Fim) DaComissao(DateTime hoje)
        {
            var primeiroDoMes = new DateOnly(hoje.Year, hoje.Month, 1);
            return (primeiroDoMes.AddMonths(-1), primeiroDoMes.AddDays(-1));
        }
    }
}
