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

        /// <summary>quando.antes: os pedidos que outra pessoa fez com o quadro já lido (M03-55, M03-56).</summary>
        public IEnumerable<JsonObject> Antes => (Quando["antes"] as JsonArray ?? []).OfType<JsonObject>();

        /// <summary>O mesmo cadastro e as mesmas tarefas com outro `quando`, e sem `entao`: o pedido direto ao servidor.</summary>
        public Caso ComQuando(JsonObject quando)
        {
            var conteudo = (JsonObject)Conteudo.DeepClone();
            conteudo["quando"] = quando;
            conteudo["entao"] = new JsonObject();
            return this with { Conteudo = conteudo };
        }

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

        /// <summary>
        /// As camadas de uma parte no camadas.json: um texto ou, enquanto a regra está nos dois lados, a lista
        /// das duas (ADR 0003, item 6). Vazia quando a parte não está lá. Igual a camadasDaParte, no frontend.
        /// </summary>
        public static IReadOnlyList<string> CamadasDaParte(JsonNode? valor) => valor switch
        {
            null => [],
            JsonArray lista => lista.Select(n => n!.GetValue<string>()).ToList(),
            _ => [valor.GetValue<string>()]
        };

        /// <summary>Partes do `entao` do caso que a camada confere, segundo o camadas.json.</summary>
        public static IReadOnlyList<string> PartesDaCamada(Caso caso, JsonObject camadas, string camada)
        {
            var daAcao = camadas["acoes"]?[caso.Acao] as JsonObject;
            if (daAcao == null) return [];
            return caso.Entao
                .Where(p => CamadasDaParte(daAcao[p.Key]).Contains(camada))
                .Select(p => p.Key)
                .ToList();
        }

        /// <summary>
        /// A ação tem a parte `servidor` (ADR 0002, item 8) na camada backend: o backend confere o
        /// recorte da API mesmo quando o caso não o declara (recorte implícito), e por isso o caso
        /// roda no backend ainda que as outras partes sejam só do frontend.
        /// </summary>
        public static bool ServidorDoBackend(Caso caso, JsonObject camadas) =>
            CamadasDaParte((camadas["acoes"]?[caso.Acao] as JsonObject)?["servidor"]).Contains(Backend);

        /// <summary>O executor do backend roda o caso: tem parte do backend ou recorte do servidor a conferir.</summary>
        public static bool ConferidoPeloBackend(Caso caso, JsonObject camadas) =>
            PartesDaCamada(caso, camadas, Backend).Count > 0 || ServidorDoBackend(caso, camadas);

        /// <summary>Um caso pelo caminho relativo a Testes/casos (ex.: "kanban/M01-56.json").</summary>
        public static Caso Ler(string arquivo)
        {
            var area = arquivo.Split('/')[0];
            return new Caso(area, arquivo, LerJson(Path.Combine(Caminhos.Casos, arquivo)));
        }

        /// <summary>
        /// Dados de um [Theory] por área: um caso por linha, com o nome do caso (ADR 0002, item 9).
        /// Só os casos que o backend confere (ConferidoPeloBackend) nas ações pedidas. A linha leva o
        /// caminho do caso (texto, serializável), para o xUnit listar um teste por caso já na descoberta;
        /// o teste lê o caso com Ler.
        /// </summary>
        public static IEnumerable<TheoryDataRow<string>> DoBackend(string area, IEnumerable<string> acoes)
        {
            var camadas = Camadas();
            var lista = acoes.ToHashSet();
            return Carregar()
                .Where(c => c.Area == area && lista.Contains(c.Acao) && ConferidoPeloBackend(c, camadas))
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = c.Nome });
        }
    }
}
