using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using API.DTOs.Relatorios;
using API.Regras;

namespace API.Testes.Infra
{
    /// <summary>
    /// A visão Agrupada dos Históricos nos casos M01-103 e M01-104 (M03-04): os itens que o servidor monta, no formato
    /// de `entao.saida`, a saída guardada quando a montagem era da tela. Diferenças de formato, desfeitas aqui: os ids
    /// da referência são a posição no cadastro; as datas dela estão em UTC (America/Sao_Paulo no `dado`); o id do
    /// atendimento é "atendimento-N"; e as linhas repetem os campos do item.
    /// </summary>
    public static class ExecutorDosHistoricos
    {
        private static readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        /// <summary>
        /// O que a montagem antiga guardava só para as próprias contas e nenhuma tela mostra: fica fora da conferência.
        /// O crédito que esses campos levavam é conferido em desenvolvedor*, aprovador* e nas linhas.
        /// </summary>
        private static readonly string[] _internosDoItem = ["elaboracaoDeduzidaDe", "participantesIds"];
        private static readonly string[] _internosDaLinha =
            ["id", "descricao", "concluidoPorId", "concluidoPorNome", "participantesIds", "lancadoPorColaboradorId", "lancadoPorNome", "lancadoPorData", "duracaoAgendadaMin"];

        /// <summary>`entao.saida` só com o que as telas usam.</summary>
        public static JsonArray SaidaEsperada(Caso caso)
        {
            var saida = (JsonArray)caso.Entao["saida"]!.DeepClone();
            foreach (var item in saida.OfType<JsonObject>())
            {
                foreach (var campo in _internosDoItem) item.Remove(campo);
                foreach (var linha in item["itens"]!.AsArray().OfType<JsonObject>())
                    foreach (var campo in _internosDaLinha) linha.Remove(campo);
            }
            return saida;
        }

        public static async Task<JsonObject> PelaApiAsync(Caso caso, CadastroMontado cadastro, HttpClient leitor, CancellationToken cancelamento)
        {
            var rota = caso.Acao == ExecutorDoBackend.MontarHistoricoTarefas
                ? "/api/projetos/tarefas/relatorio-historico?historicoCompleto=true"
                : "/api/relatorios/historico-atendimentos";
            var resposta = await leitor.GetAsync(rota, cancelamento);
            Assert.True(resposta.IsSuccessStatusCode, $"GET {rota} respondeu {(int)resposta.StatusCode}: {await resposta.Content.ReadAsStringAsync(cancelamento)}");
            var corpo = (await resposta.Content.ReadFromJsonAsync<JsonObject>(cancelamento))!;
            return NoFormatoDaReferencia(corpo["itens"]!.AsArray(), caso, cadastro);
        }

        /// <summary>Direto na função pura, com a entrada montada do `dado` e do recorte de quando.servidor.</summary>
        public static JsonObject NaFuncaoPura(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var cadastro = ExecutorDaComissao.CadastroSemBanco(efetivo);
            var recorte = ExecutorDoBackend.RecortePorExtenso(caso, caso.Quando["servidor"] as JsonObject);
            var itens = Itens(ExecutorDaComissao.Dados(efetivo, cadastro, recorte, usarNomeFantasia: false), caso.Acao);
            return NoFormatoDaReferencia(JsonSerializer.SerializeToNode(itens, JsonSerializerOptions.Web)!.AsArray(), caso, cadastro);
        }

        public static List<ItemDoRelatorioResponse> Itens(DadosDoRelatorio dados, string acao) =>
            acao == ExecutorDoBackend.MontarHistoricoTarefas
                ? ItensDosHistoricos.DasTarefas(dados.Eventos, dados.Etapas, dados.UsarNomeFantasia)
                : ItensDosHistoricos.DosAtendimentos(dados.EventosDeAtendimento, dados.Atendimentos, dados.Colaboradores, dados.UsarNomeFantasia);

        private static JsonObject NoFormatoDaReferencia(JsonArray itens, Caso caso, CadastroMontado cadastro)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            JsonNode? Posicao(string secao, string? chave) =>
                chave == null ? null : efetivo[secao]!.AsObject().Select(p => p.Key).ToList().IndexOf(chave) + 1;
            JsonNode? Colaborador(JsonObject de, string campo) =>
                Posicao("colaboradores", cadastro.ChaveDoColaborador(de[campo]?.GetValue<int>()));

            var saida = itens.OfType<JsonObject>().Select(item =>
            {
                var id = item["id"]!.GetValue<int>();
                var ehTarefa = item["tipo"]!.GetValue<string>() == "tarefa";
                JsonNode Id() => ehTarefa
                    ? Posicao("tarefas", cadastro.ChaveDaTarefa(id))!
                    : $"atendimento-{Posicao("atendimentos", cadastro.ChaveDoAtendimento(id))}";
                JsonObject Bloco() => new()
                {
                    ["tarefaId"] = Id(),
                    ["itemTipo"] = item["tipo"]!.DeepClone(),
                    ["clienteNome"] = item["clienteNome"]?.DeepClone(),
                    ["projetoTitulo"] = item["projetoTitulo"]?.DeepClone(),
                    ["tarefaTitulo"] = item["titulo"]?.DeepClone()
                };

                var bloco = Bloco();
                foreach (var campo in new[] { "descricao", "execucaoPrevistaMin", "testePrevistoMin", "execucaoRealizadaMin", "testeRealizadoMin", "desenvolvedorNome", "aprovadorNome" })
                    bloco[campo] = item[campo]?.DeepClone();
                if (!ehTarefa) bloco["duracaoAgendadaMin"] = item["duracaoAgendadaMin"]?.DeepClone();
                bloco["desenvolvedorId"] = Colaborador(item, "desenvolvedorId");
                bloco["aprovadorId"] = Colaborador(item, "aprovadorId");
                bloco["dataConclusao"] = EmUtc(item["dataConclusao"]);
                bloco["itens"] = new JsonArray(item["linhas"]!.AsArray().OfType<JsonObject>().Select(l =>
                {
                    var linha = Bloco();
                    linha["colaboradorId"] = Colaborador(l, "colaboradorId");
                    linha["colaboradorNome"] = l["colaboradorNome"]?.DeepClone();
                    linha["etapaId"] = Posicao("etapas", cadastro.ChaveDaEtapa(l["etapaId"]?.GetValue<int>()));
                    linha["etapaNome"] = l["etapaNome"]?.DeepClone();
                    linha["rawDataHoraAcao"] = EmUtc(l["dataHora"]);
                    linha["dataHoraAcao"] = Data(l["dataHora"])?.ToString("dd/MM/yyyy, HH:mm", CultureInfo.InvariantCulture);
                    linha["observacao"] = l["observacao"]?.GetValue<string>() ?? " ";
                    return (JsonNode)linha;
                }).ToArray());
                return (JsonNode)bloco;
            }).ToArray();
            return new JsonObject { ["saida"] = new JsonArray(saida) };
        }

        private static DateTime? Data(JsonNode? data) =>
            data == null ? null : DateTime.Parse(data.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.None);

        private static string? EmUtc(JsonNode? data) => Data(data) is { } local
            ? TimeZoneInfo.ConvertTimeToUtc(local, _fuso).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)
            : null;
    }
}
