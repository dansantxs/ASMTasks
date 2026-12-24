using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using API.DB.DAOs;
using API.Regras;

namespace API.Testes.Infra
{
    /// <summary>
    /// A ação `abrirInicio` e o ranking de tarefas concluídas do Início (COM-22), que `compararCredito` também usa:
    /// lidos de GET api/dashboard ou, sem banco, calculados direto em RankingDeTarefas.
    /// </summary>
    public static class ExecutorDoInicio
    {
        /// <summary>As partes do `entao` de `abrirInicio`.</summary>
        public static readonly string[] Partes = ["ranking", "concluidasPeriodo", "atendimentos"];

        public static async Task<JsonObject> PelaApiAsync(Caso caso, CadastroMontado cadastro, Func<string, HttpClient> clientePara,
            CancellationToken cancelamento)
        {
            var consulta = $"periodo={Texto(caso.Quando, "periodo") ?? "mesAnterior"}";
            if (Texto(caso.Quando, "colaborador") is { } filtro) consulta += $"&colaboradorId={cadastro.Colaborador(filtro).Id}";
            var inicio = await LerAsync(clientePara(Texto(caso.Quando, "por") ?? "adm"), consulta, cancelamento);

            var concluidas = inicio["tarefas"]!["concluidasPeriodo"]!;
            return new JsonObject
            {
                ["ranking"] = Ranking(inicio, cadastro),
                ["concluidasPeriodo"] = new JsonObject
                {
                    ["total"] = concluidas["total"]!.GetValue<int>(),
                    ["tarefas"] = Chaves(concluidas["itens"], cadastro.ChaveDaTarefa)
                },
                // Junta por nome (fora do escopo do M03) e não traz o id: a chave sai do nome.
                ["atendimentos"] = Linhas(inicio, "atendimentosPeriodo", l => new JsonObject
                {
                    ["colaborador"] = cadastro.Colaboradores.First(c => c.Value.Nome == Texto(l, "nome")).Key,
                    ["total"] = l["total"]!.GetValue<int>(),
                    ["atendimentos"] = Chaves(l["itens"], cadastro.ChaveDoAtendimento)
                })
            };
        }

        public static async Task<JsonObject> LerAsync(HttpClient cliente, string consulta, CancellationToken cancelamento)
        {
            var resposta = await cliente.GetAsync($"/api/dashboard?{consulta}", cancelamento);
            var corpo = await resposta.Content.ReadAsStringAsync(cancelamento);
            Assert.True(resposta.StatusCode == HttpStatusCode.OK, $"GET api/dashboard?{consulta} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo)!.AsObject();
        }

        /// <summary>O ranking da resposta do Início com as chaves do caso; null quando ele não vem.</summary>
        public static JsonArray? Ranking(JsonObject inicio, CadastroMontado cadastro) =>
            Linhas(inicio, "tarefasConcluidasPeriodo", l =>
            {
                var chave = cadastro.ChaveDoColaborador(l["colaboradorId"]!.GetValue<int>())!;
                Assert.Equal(cadastro.Colaborador(chave).Nome, Texto(l, "nome"));
                return Linha(chave, l["total"]!.GetValue<int>(), Chaves(l["itens"], cadastro.ChaveDaTarefa));
            });

        /// <summary>
        /// O ranking calculado sem banco. A função devolve os pares; contar e ordenar é do SQL e é refeito aqui só para
        /// a comparação. Vão todos os eventos do `dado`: a consulta do período só a API confere.
        /// </summary>
        public static JsonArray RankingNaFuncaoPura(Caso caso)
        {
            var (dados, cadastro) = ExecutorDaComissao.EntradaSemBanco(caso);
            var periodo = caso.Quando["periodo"] is JsonValue valor ? valor.GetValue<string>() : "mesAnterior";
            var inicio = DashboardDAO.ResolverPeriodo(periodo, RelogioDeTeste.Dia(Texto(caso.Quando, "hoje")!)).Inicio;

            return new JsonArray(RankingDeTarefas.Creditos(dados.Eventos, dados.Etapas, inicio)
                .GroupBy(c => c.ColaboradorId)
                .Select(daPessoa => (Chave: cadastro.ChaveDoColaborador(daPessoa.Key)!, Id: daPessoa.Key, Creditos: daPessoa.ToList()))
                .OrderByDescending(l => l.Creditos.Count)
                .ThenBy(l => cadastro.Colaborador(l.Chave).Nome, StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), ignoreCase: true))
                .ThenBy(l => l.Id)
                .Select(l => (JsonNode)Linha(l.Chave, l.Creditos.Count, EmOrdem(l.Creditos.Select(c => cadastro.ChaveDaTarefa(c.TarefaId)!))))
                .ToArray());
        }

        /// <summary>COM-22: o Resumo da Comissão e o ranking têm as mesmas pessoas com os mesmos totais.</summary>
        public static IEnumerable<string> DiferencasDoResumo(JsonObject obtido)
        {
            var resumo = Totais(obtido["resumo"]!["linhas"]!);
            var ranking = Totais(obtido["ranking"]!);
            if (!resumo.SequenceEqual(ranking))
                yield return $"COM-22: o Resumo tem [{string.Join(", ", resumo)}] e o ranking, [{string.Join(", ", ranking)}]";

            static List<string> Totais(JsonNode linhas) =>
                linhas.AsArray().Select(l => $"{l!["colaborador"]} {l["total"]}").Order(StringComparer.Ordinal).ToList();
        }

        private static JsonObject Linha(string colaborador, int total, JsonArray tarefas) =>
            new() { ["colaborador"] = colaborador, ["total"] = total, ["tarefas"] = tarefas };

        private static JsonArray? Linhas(JsonObject inicio, string lista, Func<JsonObject, JsonObject> linha) =>
            inicio["colaboradores"]?[lista] is JsonArray linhas
                ? new JsonArray(linhas.Select(l => (JsonNode)linha(l!.AsObject())).ToArray())
                : null;

        private static JsonArray Chaves(JsonNode? itens, Func<int?, string?> chave) =>
            EmOrdem(itens!.AsArray().Select(i => chave(i!["id"]!.GetValue<int>())!));

        private static JsonArray EmOrdem(IEnumerable<string> chaves) =>
            new(chaves.Order(StringComparer.Ordinal).Select(c => (JsonNode)c!).ToArray());

        private static string? Texto(JsonObject item, string campo) => item[campo]?.GetValue<string>();
    }
}
