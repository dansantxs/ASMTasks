using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Casos de Testes/casos/kanban que o backend confere (ADR 0002, item 7): mover, trocar o
    /// responsável (ETP-03, ETP-04, ETP-05, ETP-13, ETP-15, ETP-17), iniciar e pausar (ETP-11,
    /// ETP-12, ETP-14), mover várias de uma vez (ETP-16) e o recorte do Kanban que o frontend usa no
    /// arrastar, no carregarKanban, no abrirDialogoMover e no moverVarias, com o status, o Reservado e o
    /// último responsável pelo teste e pela elaboração que o servidor calcula (ETP-06, ETP-09, ETP-10;
    /// item 8), e o quadro lido com os filtros de Colaborador e Cliente (abrirKanban, filtrarQuadro, ETP-20) e sem o de colaborador, pelo resumo (abrirResumo, ETP-18), e a troca de responsável em lote (abrirDialogoTrocarVarias e trocarVarias, ETP-19, com ETP-17 em cada tarefa). Um teste por caso, com o nome do caso (item 9). Precisam do Docker (ou de
    /// ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class CasosDoKanbanTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        public static IEnumerable<TheoryDataRow<string>> CasosDoKanban() =>
            Casos.DoBackend("kanban", ExecutorDoBackend.Acoes);

        [Theory]
        [MemberData(nameof(CasosDoKanban))]
        public async Task CasoDoKanban(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var camadas = Casos.Camadas();
            var cadastro = await MontarAsync(caso.Dado);

            var obtido = await ExecutorDoBackend.ExecutarAsync(caso, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            var esperado = new JsonObject();
            foreach (var parte in Casos.PartesDaCamada(caso, camadas, Casos.Backend))
                esperado[parte] = caso.Entao[parte]?.DeepClone();
            // Sem `entao.servidor`, vale o recorte implícito, conferido do mesmo jeito (ADR 0002, item 8).
            if (Casos.ServidorDoBackend(caso, camadas) && !caso.Entao.ContainsKey("servidor"))
                esperado["servidor"] = ExecutorDoBackend.RecorteImplicito(caso);

            var diferencas = Conferencia.Diferencas(esperado, obtido);
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        public static IEnumerable<TheoryDataRow<string, string>> BarradasPeloQuadro() => BarradasNoQuadro.Linhas();

        // M03-54: o que a tela não deixa fazer, o servidor também não aceita.
        [Theory]
        [MemberData(nameof(BarradasPeloQuadro))]
        public async Task OServidorRecusaOQueOQuadroBarra(string arquivo, string tarefa)
        {
            var pedido = BarradasNoQuadro.PedidoDireto(Casos.Ler(arquivo), tarefa);
            var cadastro = await MontarAsync(pedido.Dado);

            var obtido = await ExecutorDoBackend.ExecutarAsync(pedido, cadastro, chave => ClientePara(cadastro, chave),
                TestContext.Current.CancellationToken);

            BarradasNoQuadro.ConferirRecusa(pedido, tarefa, obtido);
        }
    }
}
