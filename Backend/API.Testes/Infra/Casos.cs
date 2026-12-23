using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace API.Testes.Infra
{
    /// <summary>Um caso de Testes/casos/&lt;área&gt;/&lt;cenário&gt;.json (ADR 0002, item 7).</summary>
    public sealed record Caso(string Area, string Arquivo, JsonObject Conteudo)
    {
        public string Cenario => Conteudo["cenario"]?.GetValue<string>() ?? string.Empty;

        public IReadOnlyList<string> Regras =>
            Conteudo["regras"] is JsonArray regras ? regras.Select(r => r!.GetValue<string>()).ToList() : [];

        public string Descricao => Conteudo["descricao"]?.GetValue<string>() ?? string.Empty;

        public JsonObject Dado => Conteudo["dado"] as JsonObject ?? new JsonObject();

        public JsonObject Quando => Conteudo["quando"] as JsonObject ?? new JsonObject();

        public string Acao => Quando["acao"]?.GetValue<string>() ?? string.Empty;

        public JsonObject Entao => Conteudo["entao"] as JsonObject ?? new JsonObject();

        /// <summary>Nome do teste (ADR 0002, item 9).</summary>
        public string Nome => NomesDosTestes.Do(this);

        public override string ToString() => Nome;
    }

    /// <summary>Padrão do nome dos testes: "&lt;regras&gt; · &lt;cenário&gt; · &lt;descrição&gt;" (ADR 0002, item 9).</summary>
    public static partial class NomesDosTestes
    {
        public const string Separador = " · ";

        [GeneratedRegex(@"^(?:[A-Z]{2,4}-\d{2}(?:, [A-Z]{2,4}-\d{2})* · )?M\d{2}-\d{2,3} · [^·\s][^·]*$")]
        public static partial Regex Padrao();

        public static string Do(Caso caso)
        {
            var partes = new List<string>();
            if (caso.Regras.Count > 0) partes.Add(string.Join(", ", caso.Regras));
            partes.Add(caso.Cenario);
            partes.Add(caso.Descricao);
            return string.Join(Separador, partes);
        }
    }

    public static class Casos
    {
        public const string Backend = "backend";
        public const string Frontend = "frontend";

        private static readonly JsonDocumentOptions _opcoes = new() { CommentHandling = JsonCommentHandling.Disallow };

        public static JsonObject LerJson(string caminho) =>
            JsonNode.Parse(File.ReadAllText(caminho), documentOptions: _opcoes) as JsonObject
            ?? throw new InvalidOperationException($"{caminho} não é um objeto JSON.");

        /// <summary>Todos os casos, em ordem de área e de arquivo.</summary>
        public static IReadOnlyList<Caso> Carregar() =>
            Directory.GetDirectories(Caminhos.Casos)
                .OrderBy(p => p, StringComparer.Ordinal)
                .SelectMany(pasta =>
                {
                    var area = Path.GetFileName(pasta);
                    return Directory.GetFiles(pasta, "*.json")
                        .OrderBy(p => p, StringComparer.Ordinal)
                        .Select(arquivo => new Caso(area, $"{area}/{Path.GetFileName(arquivo)}", LerJson(arquivo)));
                })
                .ToList();

        public static JsonObject Camadas() => LerJson(Path.Combine(Caminhos.Casos, "camadas.json"));

        public static JsonObject CadastroPadrao() => LerJson(Path.Combine(Caminhos.Casos, "cadastro-padrao.json"));

        /// <summary>Partes do `entao` do caso que a camada confere, segundo o camadas.json.</summary>
        public static IReadOnlyList<string> PartesDaCamada(Caso caso, JsonObject camadas, string camada)
        {
            var daAcao = camadas["acoes"]?[caso.Acao] as JsonObject;
            if (daAcao == null) return [];
            return caso.Entao
                .Where(p => daAcao[p.Key]?.GetValue<string>() == camada)
                .Select(p => p.Key)
                .ToList();
        }

        /// <summary>
        /// Dados de um [Theory] por área: um caso por linha, com o nome do caso (ADR 0002, item 9).
        /// Só os casos com parte do backend na ação pedida.
        /// </summary>
        public static IEnumerable<TheoryDataRow<Caso>> DoBackend(string area, params string[] acoes)
        {
            var camadas = Camadas();
            return Carregar()
                .Where(c => c.Area == area && acoes.Contains(c.Acao) && PartesDaCamada(c, camadas, Backend).Count > 0)
                .Select(c => new TheoryDataRow<Caso>(c) { TestDisplayName = c.Nome });
        }
    }
}
