namespace API.Testes.Infra
{
    /// <summary>
    /// Ações dos casos que o executor do backend implementa (ADR 0002, item 7). Cada PR da divisão
    /// do M01 que traz uma ação no backend (mover, trocarResponsavel, iniciar, pausar,
    /// carregarKanban, gerarComissao…) a acrescenta aqui e no [Theory] da área. A verificação dos
    /// casos falha se uma parte do `entao` é do backend e a ação não está nesta lista.
    /// </summary>
    public static class ExecutorDoBackend
    {
        public static readonly IReadOnlySet<string> Acoes = new HashSet<string>();
    }
}
