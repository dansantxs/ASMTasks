using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace API.Testes.Infra
{
    /// <summary>
    /// Ações dos casos que o executor do backend implementa (ADR 0002, item 7), pela API HTTP em
    /// processo (item 5). Cada PR da divisão do M01 que traz uma ação no backend (iniciar, pausar,
    /// carregarKanban, gerarComissao…) a acrescenta aqui e no [Theory] da área. A verificação dos
    /// casos falha se uma parte do `entao` é do backend e a ação não está nesta lista.
    ///
    /// O resultado usa as chaves do caso no lugar dos ids e tem uma chave por parte do `entao`
    /// (formato em Testes/casos/caso.schema.json, `entao.$comment`). Quem confere só olha as partes
    /// que o camadas.json dá ao backend.
    /// </summary>
    public static class ExecutorDoBackend
    {
        public const string Mover = "mover";
        public const string TrocarResponsavel = "trocarResponsavel";
        public const string Arrastar = "arrastar";
        public const string CarregarKanban = "carregarKanban";
        public const string Iniciar = "iniciar";
        public const string Pausar = "pausar";

        public static readonly IReadOnlySet<string> Acoes =
            new HashSet<string> { Mover, TrocarResponsavel, Arrastar, CarregarKanban, Iniciar, Pausar };

        /// <summary>Quem lê o estado antes e depois da ação (a leitura não depende de permissão): adm, se o caso o tem.</summary>
        private static string LeitorDe(CadastroMontado cadastro) =>
            cadastro.Colaboradores.ContainsKey("adm") ? "adm" : cadastro.Colaboradores.Keys.First();

        /// <summary>Executa o `quando` do caso contra a API e devolve o que cada parte do `entao` confere.</summary>
        public static async Task<JsonObject> ExecutarAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            return caso.Acao switch
            {
                Mover or TrocarResponsavel or Iniciar or Pausar => await AlterarTarefaAsync(caso, cadastro, clientePara, cancelamento),
                // ETP-09, ETP-10: o Kanban carregado por quem o caso diz (quando.por) ou, sem ele, pelo leitor.
                Arrastar or CarregarKanban => new JsonObject
                {
                    ["servidor"] = await RecorteDoKanbanAsync(cadastro,
                        clientePara(Texto(caso.Quando, "por") ?? LeitorDe(cadastro)), cancelamento)
                },
                _ => throw new InvalidOperationException($"A ação \"{caso.Acao}\" não tem executor no backend.")
            };
        }

        /// <summary>
        /// Recorte implícito do servidor (ADR 0002, item 8) para as ações que partem do Kanban
        /// (`arrastar`, `carregarKanban`): as tarefas do `dado` de projetos não concluídos, com etapa, responsável e setor
        /// do próprio `dado`. É o que o executor do frontend usa como entrada.
        /// </summary>
        public static JsonObject RecorteImplicito(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var projetos = efetivo["projetos"] as JsonObject ?? new JsonObject();
            var tarefas = new JsonObject();
            foreach (var (chave, valor) in efetivo["tarefas"] as JsonObject ?? new JsonObject())
            {
                var item = valor as JsonObject ?? new JsonObject();
                var projeto = item["projeto"]?.GetValue<string>() ?? "projeto";
                // GET api/projetos/kanban não traz tarefa de projeto concluído (p.Concluido = 0).
                if (projetos[projeto]?["concluido"]?.GetValue<bool>() == true) continue;
                tarefas[chave] = new JsonObject
                {
                    ["etapa"] = item["etapa"]?.DeepClone(),
                    ["responsavel"] = item["responsavel"]?.DeepClone(),
                    ["setor"] = item["setor"]?.DeepClone()
                };
            }
            return new JsonObject { ["tarefas"] = tarefas };
        }

        // ETP-03, ETP-04, ETP-05, ETP-13, ETP-15 (mover), ETP-17 (trocarResponsavel), ETP-11 e ETP-14
        // (iniciar) e ETP-12 (pausar): o pedido que a tela envia, e o estado da tarefa, o das outras
        // tarefas do caso, o histórico da tarefa e o do projeto depois do pedido.
        private static async Task<JsonObject> AlterarTarefaAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var quando = caso.Quando;
            var por = Texto(quando, "por") ?? throw new InvalidOperationException("quando.por é obrigatório.");
            var chaveTarefa = Texto(quando, "tarefa") ?? throw new InvalidOperationException("quando.tarefa é obrigatório.");
            var tarefaId = cadastro.IdDaTarefa(chaveTarefa);
            var projetoId = cadastro.Projetos[cadastro.ProjetoDaTarefa[chaveTarefa]];

            // Sem `responsavel` no quando, vai o responsável atual (o que o diálogo sugere nas demais etapas, ETP-06).
            int? ResponsavelPedido()
            {
                var chaveResponsavel = quando.ContainsKey("responsavel")
                    ? Texto(quando, "responsavel")
                    : (caso.Dado["tarefas"]?[chaveTarefa] as JsonObject)?["responsavel"]?.GetValue<string>();
                return chaveResponsavel == null ? null : cadastro.Colaborador(chaveResponsavel).Id;
            }

            var leitor = clientePara(LeitorDe(cadastro));
            var historicoAntes = IdsDe(await LerListaAsync(leitor, $"/api/projetos/tarefas/{tarefaId}/historico", cancelamento));
            var historicoProjetoAntes = IdsDe(await LerListaAsync(leitor, $"/api/projetos/{projetoId}/historico", cancelamento));

            HttpResponseMessage resposta;
            if (caso.Acao == Mover)
            {
                if (!quando.ContainsKey("para"))
                    throw new InvalidOperationException("quando.para é obrigatório em mover (null = Atendimento).");
                var para = Texto(quando, "para");
                int? etapaId = para == null ? null : cadastro.IdDaEtapa(para);
                resposta = await clientePara(por).PutAsJsonAsync($"/api/projetos/tarefas/{tarefaId}/etapa",
                    new { etapaId, colaboradorResponsavelId = ResponsavelPedido() }, cancelamento);
            }
            else if (caso.Acao == TrocarResponsavel)
            {
                resposta = await clientePara(por).PutAsJsonAsync($"/api/projetos/tarefas/{tarefaId}/colaborador",
                    new { colaboradorResponsavelId = ResponsavelPedido() }, cancelamento);
            }
            else if (caso.Acao == Iniciar)
            {
                // Como a tela (iniciarTarefa): POST sem corpo.
                resposta = await clientePara(por).PostAsync($"/api/projetos/tarefas/{tarefaId}/iniciar", null, cancelamento);
            }
            else
            {
                // Como a tela (pausarTarefa): POST com { observacao }, null sem observação.
                resposta = await clientePara(por).PostAsJsonAsync($"/api/projetos/tarefas/{tarefaId}/pausar",
                    new { observacao = Texto(quando, "observacao") }, cancelamento);
            }

            var resultado = new JsonObject { ["erro"] = await ErroDaRespostaAsync(resposta, cancelamento) };

            var projeto = await LerObjetoAsync(leitor, $"/api/projetos/{projetoId}", cancelamento);
            var tarefa = (projeto["tarefas"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .FirstOrDefault(t => t["id"]?.GetValue<int>() == tarefaId)
                ?? throw new InvalidOperationException($"GET api/projetos/{projetoId} não trouxe a tarefa {chaveTarefa}.");
            resultado["tarefa"] = EstadoDaTarefa(tarefa, cadastro);

            // Todas as tarefas do caso depois do pedido (ex.: ETP-14, a outra tarefa continua em andamento).
            var tarefas = new JsonObject();
            foreach (var idDoProjeto in cadastro.Projetos.Values)
            {
                var doProjeto = idDoProjeto == projetoId ? projeto : await LerObjetoAsync(leitor, $"/api/projetos/{idDoProjeto}", cancelamento);
                foreach (var t in (doProjeto["tarefas"] as JsonArray ?? []).OfType<JsonObject>())
                    tarefas[cadastro.ChaveDaTarefa(Inteiro(t, "id"))!] = EstadoDaTarefa(t, cadastro);
            }
            resultado["tarefas"] = tarefas;

            // O histórico da tarefa volta do mais novo para o mais antigo; aqui vai na ordem em que foi gravado.
            var novos = (await LerListaAsync(leitor, $"/api/projetos/tarefas/{tarefaId}/historico", cancelamento))
                .Where(e => !historicoAntes.Contains(e["id"]!.GetValue<int>()))
                .OrderBy(e => e["id"]!.GetValue<int>())
                .ToList();
            resultado["historico"] = new JsonArray(novos.Select(e => (JsonNode)new JsonObject
            {
                ["tipo"] = e["tipo"]?.GetValue<string>(),
                ["colaborador"] = cadastro.ChaveDoColaborador(Inteiro(e, "colaboradorId")),
                ["etapa"] = cadastro.ChaveDaEtapa(Inteiro(e, "etapaId")),
                ["observacao"] = e["observacao"]?.GetValue<string>(),
                ["realizadoPor"] = cadastro.ChaveDoColaborador(Inteiro(e, "realizadoPorColaboradorId"))
            }).ToArray());
            resultado["historicoNoMesmoInstante"] = novos.Select(e => e["dataHoraAcao"]?.GetValue<string>()).Distinct().Count() <= 1;

            resultado["projeto"] = new JsonObject { ["concluido"] = projeto["concluido"]?.GetValue<bool>() };
            var novosDoProjeto = (await LerListaAsync(leitor, $"/api/projetos/{projetoId}/historico", cancelamento))
                .Where(e => !historicoProjetoAntes.Contains(e["id"]!.GetValue<int>()))
                .OrderBy(e => e["id"]!.GetValue<int>());
            resultado["historicoDoProjeto"] = new JsonArray(novosDoProjeto.Select(e => (JsonNode)new JsonObject
            {
                ["tipo"] = e["tipo"]?.GetValue<string>(),
                ["realizadoPor"] = cadastro.ChaveDoColaborador(Inteiro(e, "realizadoPorColaboradorId"))
            }).ToArray());

            return resultado;
        }

        /// <summary>Etapa, responsável e cronômetro de uma tarefa de GET api/projetos/{id}, com as chaves do caso.</summary>
        private static JsonObject EstadoDaTarefa(JsonObject tarefa, CadastroMontado cadastro) => new()
        {
            ["etapa"] = cadastro.ChaveDaEtapa(Inteiro(tarefa, "etapaId")),
            ["responsavel"] = cadastro.ChaveDoColaborador(Inteiro(tarefa, "colaboradorResponsavelId")),
            // ETP-10: "Em andamento" é exatamente o cronômetro aberto (DataHoraInicio preenchida, TarefaSql.StatusAtual).
            ["cronometroAberto"] = tarefa["statusAtual"]?.GetValue<string>() == "Em andamento"
        };

        /// <summary>
        /// As tarefas que GET api/projetos/kanban devolve, com as chaves do caso, e o que o servidor calcula
        /// para a tela (D8): `statusAtual` (ETP-10, TarefaSql.StatusAtual) e `elaboracaoJaIniciada`
        /// (ETP-09, TarefaSql.ElaboracaoJaIniciada).
        /// </summary>
        private static async Task<JsonObject> RecorteDoKanbanAsync(CadastroMontado cadastro, HttpClient cliente,
            CancellationToken cancelamento)
        {
            var tarefas = new JsonObject();
            foreach (var t in await LerListaAsync(cliente, "/api/projetos/kanban", cancelamento))
            {
                tarefas[cadastro.ChaveDaTarefa(Inteiro(t, "id"))!] = new JsonObject
                {
                    ["etapa"] = cadastro.ChaveDaEtapa(Inteiro(t, "etapaId")),
                    ["responsavel"] = cadastro.ChaveDoColaborador(Inteiro(t, "colaboradorResponsavelId")),
                    ["setor"] = cadastro.ChaveDoSetor(Inteiro(t, "setorId")),
                    ["statusAtual"] = t["statusAtual"]?.GetValue<string>(),
                    ["elaboracaoJaIniciada"] = t["elaboracaoJaIniciada"]?.GetValue<bool>()
                };
            }
            return new JsonObject { ["tarefas"] = tarefas };
        }

        /// <summary>A mensagem de erro da API (`{ erro }`), ou null quando o pedido foi aceito.</summary>
        private static async Task<string?> ErroDaRespostaAsync(HttpResponseMessage resposta, CancellationToken cancelamento)
        {
            if (resposta.IsSuccessStatusCode) return null;
            var corpo = await resposta.Content.ReadAsStringAsync(cancelamento);
            try
            {
                if (JsonNode.Parse(corpo) is JsonObject json && json["erro"] is JsonValue erro)
                    return erro.GetValue<string>();
            }
            catch (System.Text.Json.JsonException)
            {
                // Corpo que não é JSON: cai no texto abaixo.
            }
            return $"HTTP {(int)resposta.StatusCode} sem mensagem de erro: {corpo}";
        }

        private static async Task<List<JsonObject>> LerListaAsync(HttpClient cliente, string rota, CancellationToken cancelamento)
        {
            var corpo = await LerAsync(cliente, rota, cancelamento);
            return (corpo as JsonArray ?? throw new InvalidOperationException($"GET {rota} não devolveu uma lista."))
                .OfType<JsonObject>()
                .ToList();
        }

        private static async Task<JsonObject> LerObjetoAsync(HttpClient cliente, string rota, CancellationToken cancelamento) =>
            await LerAsync(cliente, rota, cancelamento) as JsonObject
            ?? throw new InvalidOperationException($"GET {rota} não devolveu um objeto.");

        private static async Task<JsonNode?> LerAsync(HttpClient cliente, string rota, CancellationToken cancelamento)
        {
            var resposta = await cliente.GetAsync(rota, cancelamento);
            var corpo = await resposta.Content.ReadAsStringAsync(cancelamento);
            if (resposta.StatusCode != HttpStatusCode.OK)
                throw new InvalidOperationException($"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return JsonNode.Parse(corpo);
        }

        private static HashSet<int> IdsDe(IEnumerable<JsonObject> eventos) =>
            eventos.Select(e => e["id"]!.GetValue<int>()).ToHashSet();

        private static int? Inteiro(JsonObject objeto, string campo) =>
            objeto[campo] is JsonValue valor ? valor.GetValue<int>() : null;

        private static string? Texto(JsonObject objeto, string campo) =>
            objeto[campo] is JsonValue valor ? valor.GetValue<string>() : null;
    }
}
