using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using API.DTOs.Projetos;
using API.DTOs.Relatorios;
using API.Models;
using API.Regras;

namespace API.Testes.Infra
{
    /// <summary>
    /// As ações da Comissão no backend: o relatório pedido a GET api/relatorios/comissao, ou gerado direto em
    /// RelatorioDeComissao (sem banco), com as chaves do caso no lugar dos ids. Em `exportarComissao` a parte é
    /// `relatorios`, a resposta inteira de cada geração, que o frontend recebe para exportar (M03-05).
    /// </summary>
    public static class ExecutorDaComissao
    {
        /// <summary>As partes do `entao` que saem do relatório.</summary>
        public static readonly string[] Partes = ["entram", "itens", "secoes", "resumo", "variacoes"];

        /// <summary>
        /// As opções da tela que quando.variacoes pode trocar; o período não, porque o recorte do caso é um só.
        /// `colunas` só muda a exportação, no frontend.
        /// </summary>
        private static readonly string[] _opcoesDaVariacao = ["colunas", "tipo", "colaborador", "ordem", "direcao", "totalizarPor", "exibicaoNomeCliente"];

        /// <summary>
        /// Campos que o `entao` escreve e o executor não devolve. A conferência por subconjunto trata a chave
        /// ausente como null, e um campo com nome errado e valor null passaria sem ser conferido.
        /// </summary>
        public static IEnumerable<string> CamposDesconhecidos(JsonNode? esperado, JsonNode? obtido, string caminho = "entao") =>
            (esperado, obtido) switch
            {
                (JsonObject e, JsonObject o) => e.SelectMany(p => o.ContainsKey(p.Key)
                    ? CamposDesconhecidos(p.Value, o[p.Key], $"{caminho}.{p.Key}")
                    : [$"{caminho}.{p.Key}: o executor não sabe conferir este campo"]),
                (JsonArray e, JsonArray o) => e.Zip(o).SelectMany((par, i) => CamposDesconhecidos(par.First, par.Second, $"{caminho}[{i}]")),
                _ => []
            };

        /// <summary>Pela API, com o cadastro gravado no banco.</summary>
        public static Task<JsonObject> PelaApiAsync(Caso caso, CadastroMontado cadastro, Func<string, HttpClient> clientePara,
            HttpClient leitor, CancellationToken cancelamento)
        {
            // A configuração só é gravada nos casos que a citam; nos outros vale o padrão do sistema.
            var trocaExibicao = Geracoes(caso).Any(q => q.ContainsKey("exibicaoNomeCliente"));
            return GerarAsync(caso, cadastro, async quando =>
            {
                if (trocaExibicao) await GravarExibicaoAsync(clientePara("adm"), Exibicao(quando), cancelamento);
                var resposta = await leitor.GetAsync($"/api/relatorios/comissao?{Consulta(Pedido(quando, cadastro))}", cancelamento);
                var corpo = await resposta.Content.ReadAsStringAsync(cancelamento);
                Assert.True(resposta.IsSuccessStatusCode, $"GET api/relatorios/comissao respondeu {(int)resposta.StatusCode}: {corpo}");
                return JsonNode.Parse(corpo)!.AsObject();
            });
        }

        /// <summary>Direto na função pura, com a entrada montada do `dado` e do recorte de entao.servidor.</summary>
        public static async Task<JsonObject> NaFuncaoPuraAsync(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var cadastro = CadastroSemBanco(efetivo);
            var recorte = ExecutorDoBackend.RecorteEsperadoDaComissao(caso);
            var resultado = await GerarAsync(caso, cadastro, quando =>
            {
                var dados = Dados(efetivo, cadastro, recorte, Exibicao(quando) == "nomeFantasia");
                var relatorio = RelatorioDeComissao.Gerar(dados, OpcoesDaComissao.Ler(Pedido(quando, cadastro)));
                return Task.FromResult(JsonSerializer.SerializeToNode(relatorio, JsonSerializerOptions.Web)!.AsObject());
            });
            if (caso.Acao == ExecutorDoBackend.CompararCredito) resultado["ranking"] = ExecutorDoInicio.RankingNaFuncaoPura(caso);
            return resultado;
        }

        /// <summary>A entrada das funções puras (Dados) e as chaves do caso para os ids dela.</summary>
        public static (DadosDoRelatorio Dados, CadastroMontado Cadastro) EntradaSemBanco(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var cadastro = CadastroSemBanco(efetivo);
            return (Dados(efetivo, cadastro, ExecutorDoBackend.RecorteEsperadoDaComissao(caso), usarNomeFantasia: false), cadastro);
        }

        private static async Task<JsonObject> GerarAsync(Caso caso, CadastroMontado cadastro, Func<JsonObject, Task<JsonObject>> gerar)
        {
            var geracoes = Geracoes(caso);
            if (caso.Acao == ExecutorDoBackend.ExportarComissao)
            {
                var relatorios = new JsonArray();
                foreach (var quando in geracoes)
                    relatorios.Add(IdsPorChaves(await gerar(quando), cadastro));
                return new JsonObject { ["relatorios"] = relatorios };
            }
            var resultado = ComChaves(await gerar(geracoes[0]), cadastro);
            if (geracoes.Count == 1) return resultado;
            var variacoes = new JsonArray();
            foreach (var quando in geracoes.Skip(1))
                variacoes.Add(ComChaves(await gerar(quando), cadastro));
            resultado["variacoes"] = variacoes;
            return resultado;
        }

        /// <summary>O `quando` do caso e, com quando.variacoes, o mesmo com cada troca, na ordem.</summary>
        private static List<JsonObject> Geracoes(Caso caso)
        {
            var geracoes = new List<JsonObject> { caso.Quando };
            foreach (var variacao in (caso.Quando["variacoes"] as JsonArray ?? []).OfType<JsonObject>())
            {
                var quando = (JsonObject)caso.Quando.DeepClone();
                foreach (var (opcao, valor) in variacao)
                {
                    if (!_opcoesDaVariacao.Contains(opcao))
                        throw new InvalidOperationException($"quando.variacoes troca {opcao}; só valem {string.Join(", ", _opcoesDaVariacao)}.");
                    quando[opcao] = valor?.DeepClone();
                }
                geracoes.Add(quando);
            }
            return geracoes;
        }

        private static string Exibicao(JsonObject quando) => Texto(quando, "exibicaoNomeCliente") ?? "razaoSocial";

        /// <summary>O pedido da tela: os limites do período de COM-02 e só as opções que o caso escreve.</summary>
        private static RelatorioComissaoRequest Pedido(JsonObject quando, CadastroMontado cadastro)
        {
            var periodo = quando["periodo"] as JsonObject
                          ?? throw new InvalidOperationException("quando.periodo { inicio, fim } é obrigatório nas ações da Comissão.");
            return new RelatorioComissaoRequest
            {
                DataInicio = $"{Texto(periodo, "inicio")}T00:00:00",
                DataFim = $"{Texto(periodo, "fim")}T23:59:59",
                Tipo = Texto(quando, "tipo"),
                ColaboradorId = Texto(quando, "colaborador") is { } chave
                    ? cadastro.Colaborador(chave).Id.ToString(CultureInfo.InvariantCulture)
                    : null,
                Ordem = Texto(quando, "ordem"),
                Direcao = Texto(quando, "direcao"),
                TotalizarPor = Texto(quando, "totalizarPor")
            };
        }

        private static string Consulta(RelatorioComissaoRequest pedido) =>
            string.Join("&", JsonSerializer.SerializeToNode(pedido, JsonSerializerOptions.Web)!.AsObject()
                .Where(p => p.Value != null)
                .Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!.GetValue<string>())}"));

        /// <summary>A configuração "Exibição do nome do cliente" gravada como a tela de Configurações faz.</summary>
        internal static async Task GravarExibicaoAsync(HttpClient administrador, string exibicao, CancellationToken cancelamento)
        {
            const string rota = "/api/configuracoessistema";
            var configuracao = (await administrador.GetFromJsonAsync<JsonObject>(rota, cancelamento))!;
            configuracao["exibicaoNomeCliente"] = exibicao;
            var resposta = await administrador.PutAsJsonAsync(rota, configuracao, cancelamento);
            Assert.True(resposta.IsSuccessStatusCode,
                $"PUT {rota} respondeu {(int)resposta.StatusCode}: {await resposta.Content.ReadAsStringAsync(cancelamento)}");
        }

        /// <summary>A resposta do endpoint tal qual, só com as chaves do caso no lugar dos ids.</summary>
        private static JsonObject IdsPorChaves(JsonObject resposta, CadastroMontado cadastro)
        {
            foreach (var secao in Lista(resposta["secoes"]))
            {
                Trocar(secao, "colaboradorId", cadastro.ChaveDoColaborador);
                foreach (var item in Lista(secao["itens"]))
                {
                    Trocar(item, "id", Texto(item, "tipo") == "tarefa" ? cadastro.ChaveDaTarefa : cadastro.ChaveDoAtendimento);
                    Trocar(item, "desenvolvedorId", cadastro.ChaveDoColaborador);
                    Trocar(item, "aprovadorId", cadastro.ChaveDoColaborador);
                    foreach (var linha in Lista(item["linhas"]))
                    {
                        Trocar(linha, "etapaId", cadastro.ChaveDaEtapa);
                        Trocar(linha, "colaboradorId", cadastro.ChaveDoColaborador);
                    }
                }
            }
            foreach (var linha in Lista(resposta["resumo"]!["linhas"]))
                Trocar(linha, "colaboradorId", cadastro.ChaveDoColaborador);
            return resposta;

            static void Trocar(JsonObject de, string campo, Func<int?, string?> chave) => de[campo] = chave(Inteiro(de, campo));
        }

        /// <summary>A resposta do endpoint no formato das partes do caso (caso.schema.json, `entao.$comment`).</summary>
        private static JsonObject ComChaves(JsonObject resposta, CadastroMontado cadastro)
        {
            string? Colaborador(JsonObject de, string campo) => cadastro.ChaveDoColaborador(Inteiro(de, campo));
            string Chave(JsonObject item) =>
                (Texto(item, "tipo") == "tarefa" ? cadastro.ChaveDaTarefa(Inteiro(item, "id")) : cadastro.ChaveDoAtendimento(Inteiro(item, "id")))!;

            var secoes = Lista(resposta["secoes"]);
            var itens = new JsonObject();
            foreach (var item in secoes.SelectMany(s => Lista(s["itens"])))
            {
                itens[Chave(item)] = new JsonObject
                {
                    ["tipo"] = Texto(item, "tipo"),
                    ["cliente"] = Texto(item, "clienteNome"),
                    ["desenvolvedor"] = Colaborador(item, "desenvolvedorId"),
                    ["aprovador"] = Colaborador(item, "aprovadorId"),
                    ["linhas"] = new JsonArray(Lista(item["linhas"]).Select(l => (JsonNode)new JsonObject
                    {
                        ["etapa"] = Texto(l, "etapaNome"),
                        ["colaborador"] = Colaborador(l, "colaboradorId"),
                        ["data"] = Texto(l, "dataHora"),
                        ["observacao"] = string.IsNullOrWhiteSpace(Texto(l, "observacao")) ? null : Texto(l, "observacao")
                    }).ToArray()),
                    ["previsto"] = new JsonObject { ["execucao"] = Inteiro(item, "execucaoPrevistaMin"), ["teste"] = Inteiro(item, "testePrevistoMin") },
                    ["realizado"] = new JsonObject { ["execucao"] = Inteiro(item, "execucaoRealizadaMin"), ["teste"] = Inteiro(item, "testeRealizadoMin") },
                    ["duracaoAgendada"] = Inteiro(item, "duracaoAgendadaMin"),
                    ["tempos"] = Texto(item, "tempos")
                };
            }

            var resumo = resposta["resumo"]!.AsObject();
            return new JsonObject
            {
                // Todo item do relatório está numa seção (COM-05, COM-19).
                // Sai das seções, e não das chaves de `itens`, para o item repetido aparecer repetido.
                ["entram"] = new JsonArray(secoes.SelectMany(s => Lista(s["itens"])).Select(Chave).Order(StringComparer.Ordinal)
                    .Select(c => (JsonNode)c!).ToArray()),
                ["itens"] = itens,
                ["secoes"] = new JsonArray(secoes.Select(s => (JsonNode)new JsonObject
                {
                    ["colaborador"] = Colaborador(s, "colaboradorId"),
                    ["itens"] = new JsonArray(Lista(s["itens"]).Select(i => (JsonNode)Chave(i)).ToArray()),
                    ["numeros"] = new JsonArray(Lista(s["itens"]).Select(i => (JsonNode)Inteiro(i, "numero")!.Value).ToArray())
                }).ToArray()),
                ["resumo"] = new JsonObject
                {
                    ["linhas"] = new JsonArray(Lista(resumo["linhas"]).Select(l => (JsonNode)new JsonObject
                    {
                        ["colaborador"] = Colaborador(l, "colaboradorId"),
                        ["total"] = Inteiro(l, "total"),
                        ["minutos"] = Inteiro(l, "minutos")
                    }).ToArray()),
                    ["total"] = resumo["total"]!.DeepClone()
                }
            };
        }

        // A entrada da função pura

        /// <summary>Ids em faixas diferentes por seção, para uma troca entre elas aparecer.</summary>
        internal static CadastroMontado CadastroSemBanco(JsonObject efetivo)
        {
            var cadastro = new CadastroMontado();
            Numerar("etapas", 1, cadastro.Etapas);
            Numerar("tarefas", 200, cadastro.Tarefas);
            Numerar("atendimentos", 300, cadastro.Atendimentos);
            foreach (var (chave, item) in Itens(efetivo, "colaboradores"))
                cadastro.Colaboradores[chave] = new ColaboradorMontado(100 + cadastro.Colaboradores.Count, 0, Texto(item, "nome") ?? chave, chave, false, 0);
            return cadastro;

            void Numerar(string secao, int primeiro, Dictionary<string, int> ids)
            {
                foreach (var (chave, _) in Itens(efetivo, secao)) ids[chave] = primeiro + ids.Count;
            }
        }

        /// <summary>
        /// O que os DAOs leriam: o `dado` como o MontadorDeCadastro o grava, só com as tarefas, os eventos e as
        /// conclusões do recorte. A função não usa os ids de projeto e de cliente.
        /// </summary>
        internal static DadosDoRelatorio Dados(JsonObject efetivo, CadastroMontado cadastro, JsonObject recorte, bool usarNomeFantasia)
        {
            var agora = DateTime.Now;
            var cadastrante = cadastro.Colaboradores.ContainsKey("adm") ? "adm" : cadastro.Colaboradores.Keys.First();
            (string Nome, string? Fantasia) Cliente(string? chave)
            {
                var item = efetivo["clientes"]![chave ?? "cliente"]!.AsObject();
                return (Texto(item, "nome") ?? chave ?? "cliente", Texto(item, "nomeFantasia"));
            }

            var eventos = new List<TarefaHistoricoRelatorioResponse>();
            var id = 0;
            foreach (var (chave, tarefa) in Itens(efetivo, "tarefas"))
            {
                var doRecorte = recorte["tarefas"]![chave] as JsonObject;
                var chaveDoProjeto = Texto(tarefa, "projeto") ?? "projeto";
                var projeto = efetivo["projetos"]![chaveDoProjeto]!.AsObject();
                var cliente = Cliente(Texto(projeto, "cliente"));
                var lancadoPor = cadastro.Colaborador(Texto(tarefa, "cadastradoPor") ?? cadastrante);
                var historico = Lista(tarefa["historico"]);
                for (var i = 0; i < historico.Count; i++)
                {
                    id++;
                    if (doRecorte == null || i >= Inteiro(doRecorte, "eventos")) continue;
                    var evento = historico[i];
                    var colaborador = Texto(evento, "colaborador") is { } quem ? cadastro.Colaborador(quem) : null;
                    var etapa = Texto(evento, "etapa");
                    eventos.Add(new TarefaHistoricoRelatorioResponse
                    {
                        Id = id,
                        TarefaId = cadastro.Tarefas[chave],
                        TarefaTitulo = Texto(tarefa, "titulo") ?? chave,
                        TarefaDescricao = Texto(tarefa, "descricao"),
                        ProjetoTitulo = Texto(projeto, "titulo") ?? chaveDoProjeto,
                        ClienteNome = cliente.Nome,
                        ClienteNomeFantasia = cliente.Fantasia,
                        Tipo = Texto(evento, "tipo")![0],
                        ColaboradorId = colaborador?.Id,
                        ColaboradorNome = colaborador?.Nome,
                        EtapaId = etapa == null ? null : cadastro.Etapas[etapa],
                        EtapaNome = MontadorDeCadastro.NomeDaEtapaNoEvento(efetivo, evento),
                        EhEtapaElaboracao = EhDeElaboracao(efetivo, etapa),
                        Observacao = Texto(evento, "observacao"),
                        DataHoraAcao = Data(evento, "dataHora")!.Value,
                        CadastradoPorColaboradorId = lancadoPor.Id,
                        CadastradoPorNome = lancadoPor.Nome,
                        TarefaDataCadastro = MontadorDeCadastro.DataDeCadastro(tarefa, agora),
                        ElaboracaoJaIniciadaNoEvento = i >= (Inteiro(doRecorte, "elaboracaoIniciadaDesde") ?? int.MaxValue),
                        TempoExecucaoValor = tarefa["tempoExecucao"]?["valor"]?.GetValue<int>(),
                        TempoExecucaoUnidade = tarefa["tempoExecucao"]?["unidade"]?.GetValue<string>(),
                        TempoTesteValor = tarefa["tempoTeste"]?["valor"]?.GetValue<int>(),
                        TempoTesteUnidade = tarefa["tempoTeste"]?["unidade"]?.GetValue<string>(),
                        MinutosElaboracao = Inteiro(doRecorte, "minutosElaboracao"),
                        MinutosTeste = Inteiro(doRecorte, "minutosTeste")
                    });
                }
            }

            var conclusoes = new List<AtendimentoHistoricoRelatorioItem>();
            var atendimentos = new List<Atendimento>();
            id = 0;
            foreach (var (chave, atendimento) in Itens(efetivo, "atendimentos"))
            {
                var doRecorte = recorte["atendimentos"]![chave] as JsonObject;
                var inicio = Data(atendimento, "inicio")!.Value;
                var concluidoPor = Texto(atendimento, "concluidoPor");
                atendimentos.Add(new Atendimento
                {
                    Id = cadastro.Atendimentos[chave],
                    Titulo = Texto(atendimento, "titulo") ?? chave,
                    Descricao = Texto(atendimento, "descricao") ?? string.Empty,
                    CadastradoPorColaboradorId = cadastro.Colaborador(Texto(atendimento, "cadastradoPor") ?? cadastrante).Id,
                    DataHoraInicio = inicio,
                    DataHoraFim = Data(atendimento, "fim"),
                    Status = (Texto(atendimento, "status") ?? "A")[0],
                    ObservacaoConclusao = Texto(atendimento, "observacaoConclusao"),
                    ConcluidoPorColaboradorId = concluidoPor == null ? null : cadastro.Colaborador(concluidoPor).Id,
                    DataHoraConclusao = Data(atendimento, "dataHoraConclusao"),
                    DataCadastro = Data(atendimento, "dataCadastro") ?? inicio
                });

                var doPeriodo = (doRecorte?["conclusoes"] as JsonArray ?? []).Select(n => n!.GetValue<string>()).ToHashSet();
                var cliente = Cliente(Texto(atendimento, "cliente"));
                foreach (var evento in Lista(atendimento["historico"]))
                {
                    id++;
                    if (Texto(evento, "tipo") != "C" || !doPeriodo.Contains(Texto(evento, "dataHora")!)) continue;
                    var colaborador = cadastro.Colaborador(Texto(evento, "colaborador")!);
                    conclusoes.Add(new AtendimentoHistoricoRelatorioItem
                    {
                        Id = id,
                        AtendimentoId = cadastro.Atendimentos[chave],
                        AtendimentoTitulo = Texto(atendimento, "titulo") ?? chave,
                        ClienteNome = cliente.Nome,
                        ClienteNomeFantasia = cliente.Fantasia,
                        Tipo = 'C',
                        ColaboradorId = colaborador.Id,
                        ColaboradorNome = colaborador.Nome,
                        DataHoraAcao = Data(evento, "dataHora")!.Value,
                        Observacao = Texto(evento, "observacao"),
                        AtendimentoStatusAtual = Texto(doRecorte!, "status")![0],
                        // O histórico do `dado` está em ordem cronológica; olha todo ele, e não só o recorte.
                        HaConclusaoPosterior = Lista(atendimento["historico"])
                            .SkipWhile(e => !ReferenceEquals(e, evento)).Skip(1).Any(e => Texto(e, "tipo") == "C")
                    });
                }
            }

            // As ordens de EtapasDAO.ObterTodosAsync e dos dois históricos (do mais recente para o mais antigo).
            var etapas = Itens(efetivo, "etapas")
                .Select(p => new Etapa
                {
                    Id = cadastro.Etapas[p.Chave],
                    Nome = Texto(p.Item, "nome") ?? p.Chave,
                    Ordem = Inteiro(p.Item, "ordem") ?? 0,
                    EhEtapaFinal = p.Item["final"]?.GetValue<bool>() ?? false,
                    EhEtapaTeste = p.Item["teste"]?.GetValue<bool>() ?? false,
                    EhEtapaElaboracao = EhDeElaboracao(efetivo, p.Chave)
                })
                .OrderBy(e => e.EhEtapaFinal).ThenBy(e => e.Ordem).ThenBy(e => e.Id);
            return new DadosDoRelatorio(
                eventos.OrderByDescending(e => e.DataHoraAcao).ThenByDescending(e => e.Id),
                conclusoes.OrderByDescending(e => e.DataHoraAcao).ThenByDescending(e => e.Id),
                atendimentos,
                cadastro.Colaboradores.Values.Select(c => new Colaborador { Id = c.Id, Nome = c.Nome }),
                etapas,
                usarNomeFantasia);
        }

        /// <summary>ETP-22: a marcação do cadastro do caso, como a consulta do histórico a lê pelo id da etapa.</summary>
        private static bool EhDeElaboracao(JsonObject efetivo, string? etapa) =>
            etapa != null && (efetivo["etapas"]![etapa]!["elaboracao"]?.GetValue<bool>() ?? false);

        private static List<(string Chave, JsonObject Item)> Itens(JsonObject cadastro, string secao) =>
            cadastro[secao]!.AsObject().Select(p => (p.Key, p.Value as JsonObject ?? new JsonObject())).ToList();

        private static List<JsonObject> Lista(JsonNode? lista) => (lista as JsonArray ?? []).OfType<JsonObject>().ToList();

        private static string? Texto(JsonObject item, string campo) => item[campo]?.GetValue<string>();

        private static int? Inteiro(JsonObject item, string campo) => item[campo]?.GetValue<int>();

        private static DateTime? Data(JsonObject item, string campo) =>
            Texto(item, campo) is { } texto ? DateTime.Parse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None) : null;
    }
}
