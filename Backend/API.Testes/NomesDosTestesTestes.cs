using System.Reflection;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>Padrão do nome dos testes em toda a suíte do backend (ADR 0002, item 9).</summary>
    public class NomesDosTestesTestes
    {
        [Fact(DisplayName = "M01-03 · todo teste do backend tem nome de exibição que começa pelo cenário ou pelas regras")]
        public void TestesTemNomeNoPadrao()
        {
            var testes = typeof(NomesDosTestesTestes).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Select(m => (Metodo: m, Fato: m.GetCustomAttribute<FactAttribute>()))
                .Where(x => x.Fato != null)
                .ToList();
            Assert.NotEmpty(testes);

            // [Theory] com os casos como dados leva o nome de cada caso (TheoryDataRow.TestDisplayName),
            // conferido pelo teste seguinte; o DisplayName do método fica sem uso e pode faltar.
            var fora = testes
                .Where(x => x.Fato is not TheoryAttribute)
                .Where(x => x.Fato!.DisplayName == null || !NomesDosTestes.Padrao().IsMatch(x.Fato.DisplayName))
                .Select(x => $"{x.Metodo.DeclaringType!.Name}.{x.Metodo.Name}: \"{x.Fato!.DisplayName}\"")
                .ToList();
            Assert.Empty(fora);
        }

        [Fact(DisplayName = "M01-03 · o nome gerado de cada caso traz as regras, o cenário e a descrição")]
        public void NomeDosCasosNoPadrao()
        {
            var fora = Casos.Carregar()
                .Where(c => !NomesDosTestes.Padrao().IsMatch(c.Nome))
                .Select(c => $"{c.Arquivo}: \"{c.Nome}\"")
                .ToList();
            Assert.Empty(fora);
        }

        [Fact(DisplayName = "M01-03 · o padrão aceita regras e cenário e recusa nome sem cenário")]
        public void PadraoDoNome()
        {
            var caso = new Caso("kanban", "kanban/M01-56.json", System.Text.Json.Nodes.JsonNode.Parse(
                """{ "cenario": "M01-56", "regras": ["ETP-03"], "descricao": "Caio não move a tarefa de Ana" }""")!.AsObject());
            Assert.Equal("ETP-03 · M01-56 · Caio não move a tarefa de Ana", caso.Nome);
            Assert.Matches(NomesDosTestes.Padrao(), "M01-04 · a segunda execução dá o mesmo resultado");
            Assert.Matches(NomesDosTestes.Padrao(), "COM-03, COM-05 · M01-19 · tarefa sem responsável não aparece");
            Assert.DoesNotMatch(NomesDosTestes.Padrao(), "ETP-03 · Caio não move");
            Assert.DoesNotMatch(NomesDosTestes.Padrao(), "move a tarefa");
        }
    }
}
