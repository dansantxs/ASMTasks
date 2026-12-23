namespace API.Testes.Infra
{
    /// <summary>Caminhos do repositório que os testes leem (schema.sql, casos, workflows).</summary>
    public static class Caminhos
    {
        private static readonly Lazy<string> _raiz = new(AcharRaiz);

        public static string Raiz => _raiz.Value;

        public static string Casos => Path.Combine(Raiz, "Testes", "casos");

        public static string Schema => Path.Combine(Raiz, "Backend", "Database", "schema.sql");

        public static string NoRepositorio(params string[] partes) => Path.Combine([Raiz, .. partes]);

        private static string AcharRaiz()
        {
            var pasta = new DirectoryInfo(AppContext.BaseDirectory);
            while (pasta != null)
            {
                if (Directory.Exists(Path.Combine(pasta.FullName, "Testes", "casos"))
                    && File.Exists(Path.Combine(pasta.FullName, "Backend", "Database", "schema.sql")))
                    return pasta.FullName;
                pasta = pasta.Parent;
            }
            throw new InvalidOperationException(
                $"Não achei a raiz do repositório (com Testes/casos e Backend/Database/schema.sql) acima de {AppContext.BaseDirectory}.");
        }
    }
}
