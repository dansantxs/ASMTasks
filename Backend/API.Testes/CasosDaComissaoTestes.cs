using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Casos de Testes/casos/comissao que o backend confere (ADR 0002, item 7): o recorte que o servidor
    /// devolve ao Relatório de Comissão (D8, item 8): quais tarefas e eventos vêm pelo período (COM-02),
    /// se a elaboração já tinha sido iniciada em cada evento, os tempos realizados (COM-09) e as conclusões
    /// de atendimento do período (COM-04). O recorte é conferido por igualdade, declarado ou implícito:
    /// é a entrada do frontend, e uma tarefa a mais ou a menos mudaria o relatório. Um teste por caso, com
    /// o nome do caso (item 9). Precisam do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDaComissaoTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        public static IEnumerable<TheoryDataRow<string>> CasosDaComissao() =>
            Casos.DoBackend("comissao", ExecutorDoBackend.Acoes);

        [Theory]
        [MemberData(nameof(CasosDaComissao))]
        public async Task CasoDaComissao(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var camadas = Casos.Camadas();
            var cadastro = await MontarAsync(caso.Dado);

            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            var esperado = new JsonObject();
            foreach (var parte in Casos.PartesDaCamada(caso, camadas, Casos.Backend))
                esperado[parte] = caso.Entao[parte]?.DeepClone();
            // O recorte vale por extenso (o declarado com os implícitos), e nos dois sentidos: nada a mais.
            esperado["servidor"] = ExecutorDoBackend.RecorteEsperadoDaComissao(caso);

            var diferencas = Conferencia.Diferencas(esperado, obtido).ToList();
            diferencas.AddRange(Conferencia.Diferencas(obtido["servidor"], esperado["servidor"], "entao.servidor (veio a mais)"));
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }
    }
}
