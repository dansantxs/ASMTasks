using System.Text.Json;
using System.Text.Json.Nodes;

namespace API.Testes.Infra
{
    /// <summary>
    /// Conferência por subconjunto (ADR 0002, item 7): num objeto, só as chaves que o esperado
    /// escreve; numa lista, o tamanho e cada item, na ordem. Igual ao Frontend/testes/casos/conferir.js.
    /// Chave ausente no obtido vale como null.
    /// </summary>
    public static class Conferencia
    {
        public static IReadOnlyList<string> Diferencas(JsonNode? esperado, JsonNode? obtido, string caminho = "entao")
        {
            var diferencas = new List<string>();
            Comparar(esperado, obtido, caminho, diferencas);
            return diferencas;
        }

        private static void Comparar(JsonNode? esperado, JsonNode? obtido, string caminho, List<string> diferencas)
        {
            switch (esperado)
            {
                case JsonArray listaEsperada:
                    if (obtido is not JsonArray listaObtida)
                    {
                        diferencas.Add($"{caminho}: esperada uma lista, veio {Texto(obtido)}");
                        return;
                    }
                    if (listaEsperada.Count != listaObtida.Count)
                    {
                        diferencas.Add($"{caminho}: esperados {listaEsperada.Count} itens, vieram {listaObtida.Count} ({Texto(obtido)})");
                        return;
                    }
                    for (var i = 0; i < listaEsperada.Count; i++)
                        Comparar(listaEsperada[i], listaObtida[i], $"{caminho}[{i}]", diferencas);
                    return;

                case JsonObject objetoEsperado:
                    if (obtido is not JsonObject objetoObtido)
                    {
                        diferencas.Add($"{caminho}: esperado um objeto, veio {Texto(obtido)}");
                        return;
                    }
                    foreach (var (chave, valor) in objetoEsperado)
                        Comparar(valor, objetoObtido[chave], $"{caminho}.{chave}", diferencas);
                    return;

                default:
                    if (!JsonNode.DeepEquals(Normalizar(esperado), Normalizar(obtido)))
                        diferencas.Add($"{caminho}: esperado {Texto(esperado)}, veio {Texto(obtido)}");
                    return;
            }
        }

        // Números comparados pelo valor (1 e 1.0 são iguais), como no JavaScript.
        private static JsonNode? Normalizar(JsonNode? valor) =>
            valor is JsonValue v && v.GetValueKind() == JsonValueKind.Number ? JsonValue.Create(decimal.Parse(v.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture)) : valor;

        private static string Texto(JsonNode? valor) => valor?.ToJsonString() ?? "null";
    }
}
