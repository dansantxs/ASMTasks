using System.Text.Json.Nodes;

namespace API.Testes.Infra
{
    /// <summary>
    /// M03-54: as tarefas que o quadro risca ou não deixa arrastar, tiradas do `entao` de todos os casos, e o
    /// pedido que chegaria ao servidor se a tela não as barrasse. Cruza a cópia das regras que fica na tela com
    /// RegrasDeMover (ADR 0003, item 3): caso novo com tarefa barrada entra sozinho.
    /// </summary>
    public static class BarradasNoQuadro
    {
        /// <summary>Uma linha por tarefa barrada: o arquivo do caso e a chave da tarefa.</summary>
        public static IEnumerable<TheoryDataRow<string, string>> Linhas(string sufixo = "") =>
            Casos.Carregar().SelectMany(caso => Do(caso).Select(tarefa =>
                new TheoryDataRow<string, string>(caso.Arquivo, tarefa)
                {
                    TestDisplayName = $"{string.Join(", ", caso.Regras)} · M03-54 · o servidor recusa {tarefa}, que o quadro barra em {caso.Cenario}{sufixo}"
                }));

        /// <summary>Chaves das tarefas que o caso diz que o quadro barra, na ordem de quando.tarefas.</summary>
        public static IReadOnlyList<string> Do(Caso caso)
        {
            var barradas = new HashSet<string>();
            switch (caso.Acao)
            {
                case ExecutorDoBackend.Arrastar:
                    barradas.UnionWith(ChavesDosItens(caso.Entao["bloqueadas"]));
                    // O cartão que a coluna não deixa arrastar.
                    if (caso.Entao["arrastaveis"] is JsonArray arrastaveis)
                        barradas.UnionWith(Marcadas(caso).Except(Textos(arrastaveis)));
                    // Soltar no Atendimento sem chegar à confirmação (ETP-15), fora as que já estão lá.
                    if (caso.Quando["para"] == null && caso.Entao["paraConfirmarAtendimento"] is JsonArray paraConfirmar)
                        barradas.UnionWith(Marcadas(caso)
                            .Where(tarefa => caso.Dado["tarefas"]?[tarefa]?["etapa"] != null)
                            .Except(Textos(paraConfirmar)));
                    break;
                case ExecutorDoBackend.MoverVarias:
                    barradas.UnionWith(ChavesDosItens(caso.Entao["dialogo"]?["bloqueadas"]));
                    break;
                case ExecutorDoBackend.AbrirDialogoTrocarVarias:
                    barradas.UnionWith(ChavesDosItens(caso.Entao["riscadas"]));
                    break;
                case ExecutorDoBackend.TrocarVarias:
                    barradas.UnionWith(ChavesDosItens(caso.Entao["dialogo"]?["riscadas"]));
                    break;
            }
            return Marcadas(caso).Where(barradas.Contains).ToList();
        }

        /// <summary>
        /// O pedido direto da tarefa barrada, com a mesma pessoa, o mesmo destino e o mesmo responsável do caso
        /// (ao mover sem escolha, o atual da tarefa).
        /// </summary>
        public static Caso PedidoDireto(Caso caso, string tarefa)
        {
            var mover = caso.Acao is ExecutorDoBackend.Arrastar or ExecutorDoBackend.MoverVarias;
            if (!mover && caso.Quando["responsavel"] == null)
                throw new InvalidOperationException($"{caso.Arquivo}: sem quando.responsavel não há troca a pedir ao servidor (M03-54).");
            var quando = new JsonObject
            {
                ["acao"] = mover ? ExecutorDoBackend.Mover : ExecutorDoBackend.TrocarResponsavel,
                ["por"] = caso.Quando["por"]?.DeepClone(),
                ["tarefa"] = tarefa
            };
            if (mover) quando["para"] = caso.Quando["para"]?.DeepClone();
            if (caso.Quando.ContainsKey("responsavel")) quando["responsavel"] = caso.Quando["responsavel"]?.DeepClone();
            return caso.ComQuando(quando);
        }

        /// <summary>
        /// Recusada por uma regra (403 ou 400, com mensagem; nunca erro inesperado), sem mexer na tarefa nem no
        /// histórico. `obtido` tem as partes do `mover` e do `trocarResponsavel`.
        /// </summary>
        public static void ConferirRecusa(Caso pedido, string tarefa, JsonObject obtido)
        {
            var resposta = $"{pedido.Arquivo}, {pedido.Quando.ToJsonString()}: {obtido.ToJsonString()}";
            Assert.True(obtido["codigo"]!.GetValue<int>() is 400 or 403, resposta);
            Assert.False(string.IsNullOrWhiteSpace(obtido["erro"]?.GetValue<string>()), resposta);
            // Um 400 sem `{ erro }` (corpo que o ASP.NET não entendeu) não é recusa de regra.
            Assert.DoesNotContain("sem mensagem de erro", obtido["erro"]!.GetValue<string>());

            var gravada = pedido.Dado["tarefas"]![tarefa]!;
            var esperado = new JsonObject
            {
                ["tarefa"] = new JsonObject
                {
                    ["etapa"] = gravada["etapa"]?.DeepClone(),
                    ["responsavel"] = gravada["responsavel"]?.DeepClone(),
                    ["cronometroAberto"] = gravada["cronometroAberto"]?.GetValue<bool>() ?? false
                },
                ["historico"] = new JsonArray()
            };
            var diferencas = Conferencia.Diferencas(esperado, obtido);
            Assert.True(diferencas.Count == 0, $"{resposta}\n{string.Join("\n", diferencas)}");
        }

        private static List<string> Marcadas(Caso caso) => Textos(caso.Quando["tarefas"]);

        private static List<string> Textos(JsonNode? lista) =>
            (lista as JsonArray ?? []).Select(n => n!.GetValue<string>()).ToList();

        private static IEnumerable<string> ChavesDosItens(JsonNode? lista) =>
            (lista as JsonArray ?? []).Select(n => n!["tarefa"]!.GetValue<string>());
    }
}
