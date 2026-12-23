using System.Text.RegularExpressions;

namespace API.Testes.Infra
{
    /// <summary>
    /// Lê o Backend/Database/schema.sql (UTF-16) e devolve os lotes que criam a estrutura, sem o
    /// preâmbulo (CREATE DATABASE com caminho do Windows e nível de compatibilidade 170, que a
    /// imagem 2022 do container não aceita) e sem o fechamento (USE [master], SET READ_WRITE).
    /// O schema.sql não muda (design do M01, "Criação do banco").
    /// </summary>
    public static partial class EsquemaDoBanco
    {
        private const string InicioDaEstrutura = "USE [ASMTasks]";
        private const string Fechamento = "USE [master]";

        [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
        private static partial Regex SeparadorDeLote();

        [GeneratedRegex(@"CREATE\s+TABLE\s+\[dbo\]\.\[(\w+)\]", RegexOptions.IgnoreCase)]
        private static partial Regex CriacaoDeTabela();

        public static IReadOnlyList<string> LerLotes(string? caminho = null) =>
            SepararLotes(File.ReadAllText(caminho ?? Caminhos.Schema));

        public static IReadOnlyList<string> SepararLotes(string script)
        {
            var inicio = script.IndexOf(InicioDaEstrutura, StringComparison.OrdinalIgnoreCase);
            if (inicio < 0)
                throw new InvalidOperationException($"O schema.sql não tem a linha {InicioDaEstrutura}; o formato mudou.");
            inicio += InicioDaEstrutura.Length;

            var fim = script.LastIndexOf(Fechamento, StringComparison.OrdinalIgnoreCase);
            if (fim < inicio) fim = script.Length;

            return SeparadorDeLote()
                .Split(script[inicio..fim])
                .Select(lote => lote.Trim())
                .Where(lote => lote.Length > 0)
                .ToList();
        }

        /// <summary>Tabelas que o schema.sql cria, na ordem do arquivo.</summary>
        public static IReadOnlyList<string> Tabelas(IEnumerable<string> lotes) =>
            lotes.SelectMany(lote => CriacaoDeTabela().Matches(lote).Select(m => m.Groups[1].Value)).ToList();
    }
}
