using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Verificação dos casos de Testes/casos no backend (ADR 0002, item 7). Roda sem banco. O
    /// frontend confere as partes dele em Frontend/testes/formatoDosCasos.test.js.
    /// </summary>
    public class VerificacaoDosCasosTestes
    {
        private static readonly string[] _chavesDoCaso = ["$schema", "$comentario", "cenario", "regras", "descricao", "dado", "quando", "entao"];
        private static readonly string[] _camadasValidas = [Casos.Backend, Casos.Frontend];

        [Fact(DisplayName = "M01-01 · os casos de Testes/casos seguem o formato e cada parte do então tem camada")]
        public void CasosSeguemOFormato()
        {
            var camadas = Casos.Camadas();
            var casos = Casos.Carregar();
            Assert.NotEmpty(casos);

            var problemas = casos.SelectMany(caso => ProblemasDo(caso, camadas)).ToList();
            Assert.Empty(problemas);
        }

        [Fact(DisplayName = "M01-03 · toda parte do então de camada backend tem a ação no executor do backend")]
        public void PartesDoBackendTemExecutor()
        {
            var camadas = Casos.Camadas();
            var semExecutor = Casos.Carregar()
                .Where(c => Casos.ConferidoPeloBackend(c, camadas) && !ExecutorDoBackend.Acoes.Contains(c.Acao))
                .Select(c => $"{c.Arquivo}: a ação \"{c.Acao}\" tem parte do backend (ou o recorte do servidor), mas o executor do backend não a implementa")
                .ToList();
            Assert.Empty(semExecutor);
        }

        [Fact(DisplayName = "M03-01 · os dois lados conferem o relatório da Comissão enquanto a tela não usa o endpoint")]
        public void ComissaoTemAsDuasCamadas()
        {
            var daAcao = Casos.Camadas()["acoes"]![ExecutorDoBackend.GerarComissao]!;
            foreach (var parte in ExecutorDaComissao.Partes)
                Assert.Equal([Casos.Backend, Casos.Frontend], Casos.CamadasDaParte(daAcao[parte]));
            Assert.Equal([Casos.Frontend], Casos.CamadasDaParte(daAcao["pedido"]));
            Assert.Empty(Casos.CamadasDaParte(daAcao["parteQueNaoExiste"]));
        }

        [Fact(DisplayName = "M01-04 · o dado do caso altera, acrescenta e remove itens do cadastro padrão sem mudar o padrão")]
        public void DadoAlteraOCadastroPadrao()
        {
            var padrao = Casos.CadastroPadrao();
            var antes = padrao.ToJsonString();
            var dado = JsonNode.Parse("""
                { "etapas": { "concluido": { "final": false }, "testes": { "nome": "Testes", "ordem": 5 } },
                  "colaboradores": { "bia": null } }
                """)!.AsObject();

            var efetivo = MontadorDeCadastro.JuntarCadastro(dado, padrao);

            Assert.Equal("""{"nome":"Concluído","ordem":4,"final":false}""", efetivo["etapas"]!["concluido"]!.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            Assert.Equal("Testes", efetivo["etapas"]!["testes"]!["nome"]!.GetValue<string>());
            Assert.False(efetivo["colaboradores"]!.AsObject().ContainsKey("bia"));
            Assert.Equal(antes, padrao.ToJsonString());
            Assert.Empty(MontadorDeCadastro.JuntarCadastro(JsonNode.Parse("""{ "cadastroPadrao": false }""")!.AsObject(), padrao)["colaboradores"]!.AsObject());
        }

        [Fact(DisplayName = "M01-03 · a conferência por subconjunto olha só o que o caso escreve e o tamanho das listas")]
        public void ConferenciaPorSubconjunto()
        {
            var obtido = JsonNode.Parse("""{ "a": 1, "b": [ { "x": 1, "y": 2 } ], "c": "sobra" }""");
            Assert.Empty(Conferencia.Diferencas(JsonNode.Parse("""{ "a": 1.0, "b": [ { "x": 1 } ] }"""), obtido));
            Assert.Empty(Conferencia.Diferencas(JsonNode.Parse("""{ "d": null }"""), obtido));
            Assert.Single(Conferencia.Diferencas(JsonNode.Parse("""{ "b": [] }"""), obtido));
            Assert.Single(Conferencia.Diferencas(JsonNode.Parse("""{ "b": [ { "x": 2 } ] }"""), obtido));
        }

        private static IEnumerable<string> ProblemasDo(Caso caso, JsonObject camadas)
        {
            string P(string texto) => $"{caso.Arquivo}: {texto}";

            foreach (var (chave, _) in caso.Conteudo)
                if (!_chavesDoCaso.Contains(chave)) yield return P($"chave desconhecida \"{chave}\"");

            if (!Regex.IsMatch(caso.Cenario, @"^M\d{2}-\d{2,3}$"))
                yield return P("\"cenario\" fora do padrão M01-NN");
            else if (!caso.Arquivo.EndsWith($"/{caso.Cenario}.json", StringComparison.Ordinal))
                yield return P($"o arquivo deveria se chamar {caso.Cenario}.json");

            if (caso.Conteudo["regras"] is not JsonArray || caso.Regras.Any(r => !Regex.IsMatch(r, @"^[A-Z]{2,4}-\d{2}$")))
                yield return P("\"regras\" deve ser uma lista de IDs como ETP-03");
            if (string.IsNullOrWhiteSpace(caso.Descricao) || caso.Descricao.Contains('·'))
                yield return P("\"descricao\" vazia ou com \"·\"");
            if (caso.Conteudo["dado"] is not JsonObject) yield return P("\"dado\" ausente");
            if (caso.Entao.Count == 0) yield return P("\"entao\" vazio");

            if (camadas["acoes"]?[caso.Acao] is not JsonObject daAcao)
            {
                yield return P($"a ação \"{caso.Acao}\" não está em camadas.json");
                yield break;
            }
            foreach (var (parte, _) in caso.Entao)
            {
                var camadasDaParte = Casos.CamadasDaParte(daAcao[parte]);
                if (camadasDaParte.Count == 0 || camadasDaParte.Except(_camadasValidas).Any())
                    yield return P($"a parte \"{parte}\" do entao não tem camada em camadas.json (ação {caso.Acao})");
            }
        }
    }
}
