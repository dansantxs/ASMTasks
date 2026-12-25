using System.Globalization;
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
        public const string AbrirDialogoMover = "abrirDialogoMover";
        public const string MoverVarias = "moverVarias";
        public const string AbrirComissao = "abrirComissao";
        public const string GerarComissao = "gerarComissao";
        public const string ExportarComissao = "exportarComissao";
        public const string CompararCredito = "compararCredito";
        public const string AbrirInicio = "abrirInicio";
        public const string AbrirKanban = "abrirKanban";
        public const string FiltrarQuadro = "filtrarQuadro";
        public const string AbrirResumo = "abrirResumo";
        public const string AbrirDialogoTrocarVarias = "abrirDialogoTrocarVarias";
        public const string TrocarVarias = "trocarVarias";
        public const string MontarHistoricoTarefas = "montarHistoricoTarefas";
        public const string MontarHistoricoAtendimentos = "montarHistoricoAtendimentos";

        public static readonly IReadOnlySet<string> Acoes =
            new HashSet<string> { Mover, TrocarResponsavel, Arrastar, CarregarKanban, Iniciar, Pausar, AbrirDialogoMover, MoverVarias, AbrirComissao, GerarComissao, ExportarComissao, CompararCredito, AbrirInicio, AbrirKanban, FiltrarQuadro, AbrirResumo, AbrirDialogoTrocarVarias, TrocarVarias, MontarHistoricoTarefas, MontarHistoricoAtendimentos };

        /// <summary>ETP-20: nos filtros do caso, a opção "Sem responsável" do filtro de colaborador (id 0 na API).</summary>
        public const string SemResponsavel = "semResponsavel";

        /// <summary>Em quando.responsavel: um colaborador que não existe no cadastro (M03-36).</summary>
        public const string ColaboradorInexistente = "inexistente";
        public const int IdInexistente = int.MaxValue;

        /// <summary>Quem lê o estado antes e depois da ação (a leitura não depende de permissão): adm, se o caso o tem.</summary>
        private static string LeitorDe(CadastroMontado cadastro) =>
            cadastro.Colaboradores.ContainsKey("adm") ? "adm" : cadastro.Colaboradores.Keys.First();

        /// <summary>Executa o `quando` do caso contra a API e devolve o que cada parte do `entao` confere.</summary>
        public static async Task<JsonObject> ExecutarAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            if (caso.Quando.ContainsKey("antes") && caso.Acao is not (MoverVarias or TrocarVarias))
                throw new InvalidOperationException($"quando.antes só vale em {MoverVarias} e {TrocarVarias}; veio em {caso.Acao}.");

            return caso.Acao switch
            {
                Mover or TrocarResponsavel or Iniciar or Pausar => await AlterarTarefaAsync(caso, cadastro, clientePara, cancelamento),
                MoverVarias => await MoverVariasAsync(caso, cadastro, clientePara, cancelamento),
                // ETP-19: várias tarefas com o responsável trocado, uma troca de cada vez (ETP-17).
                TrocarVarias => await TrocarVariasAsync(caso, cadastro, clientePara, cancelamento),
                AbrirComissao => new JsonObject { ["periodo"] = await LerObjetoAsync(clientePara(LeitorDe(cadastro)), "/api/relatorios/comissao/periodo-padrao", cancelamento) },
                GerarComissao or ExportarComissao => await GerarComissaoAsync(caso, cadastro, clientePara, cancelamento),
                CompararCredito => await CompararCreditoAsync(caso, cadastro, clientePara, cancelamento),
                MontarHistoricoTarefas or MontarHistoricoAtendimentos =>
                    await ExecutorDosHistoricos.PelaApiAsync(caso, cadastro, clientePara(LeitorDe(cadastro)), cancelamento),
                AbrirInicio => await ExecutorDoInicio.PelaApiAsync(caso, cadastro, clientePara, cancelamento),
                // ETP-06, ETP-09, ETP-10: o Kanban carregado por quem o caso diz (quando.por) ou, sem ele, pelo leitor.
                // Com quando.filtros, o carregarKanban lê o quadro com entao.pedido (M02-23).
                CarregarKanban when caso.Quando.ContainsKey("filtros") => await QuadroFiltradoAsync(caso, cadastro, clientePara, cancelamento),
                // ETP-20 (M03-58): o pedido de uma tela antiga, ainda com projetoIds, que o servidor ignora.
                CarregarKanban when caso.Quando.ContainsKey("projetosDoPedidoAntigo") => ComQuadro(await RecorteDoKanbanAsync(cadastro,
                    clientePara(Texto(caso.Quando, "por") ?? LeitorDe(cadastro)), cancelamento,
                    string.Join("&", ChavesNaOrdem(caso.Quando["projetosDoPedidoAntigo"]).Select(chave => $"projetoIds={cadastro.Projetos[chave]}")))),
                Arrastar or CarregarKanban or AbrirDialogoMover or AbrirDialogoTrocarVarias => new JsonObject
                {
                    ["servidor"] = await RecorteDoKanbanAsync(cadastro,
                        clientePara(Texto(caso.Quando, "por") ?? LeitorDe(cadastro)), cancelamento)
                },
                // ETP-20: o Kanban lido com o pedido que a barra de filtros monta.
                AbrirKanban or FiltrarQuadro => await QuadroFiltradoAsync(caso, cadastro, clientePara, cancelamento),
                // ETP-18: o resumo lê o Kanban com o filtro de cliente e sem o de colaborador (entao.pedido).
                AbrirResumo => await QuadroDoResumoAsync(caso, cadastro, clientePara, cancelamento),
                _ => throw new InvalidOperationException($"A ação \"{caso.Acao}\" não tem executor no backend.")
            };
        }

        /// <summary>
        /// Recorte implícito do servidor (ADR 0002, item 8) para as ações que partem do Kanban
        /// (`arrastar`, `carregarKanban`, `abrirDialogoMover`, `moverVarias`, `abrirKanban`, `filtrarQuadro`, `abrirResumo`, `abrirDialogoTrocarVarias`, `trocarVarias`): as tarefas do `dado` de projetos ativos e não concluídos, com etapa, responsável e setor
        /// do próprio `dado`. Em `abrirKanban` e `filtrarQuadro`, e em `abrirResumo` e `carregarKanban` quando o
        /// caso declara entao.pedido, só as que passam pelos filtros do pedido
        /// (cliente do projeto e responsável; `semResponsavel` = sem responsável), como o servidor filtra (ETP-18, ETP-20).
        /// É o que o executor do frontend usa como entrada.
        /// </summary>
        public static JsonObject RecorteImplicito(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var projetos = efetivo["projetos"] as JsonObject ?? new JsonObject();
            var pedido = caso.Acao is AbrirKanban or FiltrarQuadro or AbrirResumo or CarregarKanban ? caso.Entao["pedido"] as JsonObject : null;
            var colaboradores = ChavesDe(pedido?["colaboradores"]);
            var clientes = ChavesDe(pedido?["clientes"]);
            var tarefas = new JsonObject();
            foreach (var (chave, valor) in efetivo["tarefas"] as JsonObject ?? new JsonObject())
            {
                var item = valor as JsonObject ?? new JsonObject();
                var projeto = item["projeto"]?.GetValue<string>() ?? "projeto";
                // GET api/projetos/kanban só traz tarefa de projeto ativo e não concluído (p.Ativo = 1 AND p.Concluido = 0).
                if (projetos[projeto]?["concluido"]?.GetValue<bool>() == true) continue;
                if (projetos[projeto]?["ativo"]?.GetValue<bool>() == false) continue;
                if (clientes.Count > 0 && !clientes.Contains(projetos[projeto]?["cliente"]?.GetValue<string>() ?? "cliente")) continue;
                if (colaboradores.Count > 0 && !colaboradores.Contains(item["responsavel"]?.GetValue<string>() ?? SemResponsavel)) continue;
                tarefas[chave] = new JsonObject
                {
                    ["etapa"] = item["etapa"]?.DeepClone(),
                    ["responsavel"] = item["responsavel"]?.DeepClone(),
                    ["setor"] = item["setor"]?.DeepClone()
                };
            }
            return new JsonObject { ["tarefas"] = tarefas };
        }

        /// <summary>
        /// Recorte esperado do Relatório de Comissão (ADR 0002, item 8), por extenso: o declarado em
        /// entao.servidor, com os valores implícitos no que falta (caso.schema.json). Sem `tarefas`
        /// declarado, vêm todas as tarefas do `dado` com histórico, com todos os eventos, tempos zero e
        /// nenhum evento com a elaboração já iniciada; sem `atendimentos`, os atendimentos com alguma
        /// conclusão ('C'), com todas elas.
        /// </summary>
        public static JsonObject RecorteEsperadoDaComissao(Caso caso) =>
            RecortePorExtenso(caso, caso.Entao["servidor"] as JsonObject);

        /// <summary>O mesmo com o recorte declarado noutro lugar (quando.servidor, nas ações dos Históricos).</summary>
        public static JsonObject RecortePorExtenso(Caso caso, JsonObject? recorteDeclarado)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var declarado = recorteDeclarado ?? new JsonObject();
            var tarefasDoDado = efetivo["tarefas"] as JsonObject ?? new JsonObject();
            var atendimentosDoDado = efetivo["atendimentos"] as JsonObject ?? new JsonObject();

            var tarefas = new JsonObject();
            var chavesDasTarefas = declarado["tarefas"] is JsonObject tarefasDeclaradas
                ? tarefasDeclaradas.Select(p => p.Key).ToList()
                : tarefasDoDado.Where(p => (p.Value?["historico"] as JsonArray)?.Count > 0).Select(p => p.Key).ToList();
            foreach (var chave in chavesDasTarefas)
            {
                var historico = tarefasDoDado[chave]?["historico"] as JsonArray ?? [];
                var d = declarado["tarefas"]?[chave] as JsonObject ?? new JsonObject();
                tarefas[chave] = new JsonObject
                {
                    ["eventos"] = d["eventos"]?.GetValue<int>() ?? historico.Count,
                    ["minutosElaboracao"] = d["minutosElaboracao"]?.GetValue<int>() ?? 0,
                    ["minutosTeste"] = d["minutosTeste"]?.GetValue<int>() ?? 0,
                    ["elaboracaoIniciadaDesde"] = d["elaboracaoIniciadaDesde"]?.GetValue<int>()
                };
            }

            var atendimentos = new JsonObject();
            var chavesDosAtendimentos = declarado["atendimentos"] is JsonObject atendimentosDeclarados
                ? atendimentosDeclarados.Select(p => p.Key).ToList()
                : atendimentosDoDado.Where(p => ConclusoesDoDado(p.Value).Count > 0).Select(p => p.Key).ToList();
            foreach (var chave in chavesDosAtendimentos)
            {
                var d = declarado["atendimentos"]?[chave] as JsonObject ?? new JsonObject();
                var conclusoes = d["conclusoes"] is JsonArray lista
                    ? lista.Select(n => n!.GetValue<string>()).ToList()
                    : ConclusoesDoDado(atendimentosDoDado[chave]);
                atendimentos[chave] = new JsonObject
                {
                    ["conclusoes"] = new JsonArray(conclusoes.Select(c => (JsonNode)c!).ToArray()),
                    ["status"] = d["status"]?.GetValue<string>() ?? atendimentosDoDado[chave]?["status"]?.GetValue<string>() ?? "A"
                };
            }
            return new JsonObject { ["tarefas"] = tarefas, ["atendimentos"] = atendimentos };
        }

        private static HashSet<string> ChavesDe(JsonNode? lista) =>
            (lista as JsonArray ?? []).Select(n => n!.GetValue<string>()).ToHashSet();

        /// <summary>
        /// ETP-20: o Kanban lido por quem o caso diz (quando.por), com o pedido que a página monta
        /// (entao.pedido, conferido no frontend por parametrosDoKanban): `servidor`, as tarefas que GET
        /// api/projetos/kanban devolve, e `quadro`, as chaves delas em ordem alfabética, para conferir
        /// também as que não deviam vir (a conferência por subconjunto não as vê em `servidor`).
        /// </summary>
        private static async Task<JsonObject> QuadroFiltradoAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            // No carregarKanban (M02-23), quando.por ausente vale o leitor, como sem filtros.
            var por = Texto(caso.Quando, "por")
                      ?? (caso.Acao == CarregarKanban ? LeitorDe(cadastro) : throw new InvalidOperationException($"quando.por é obrigatório em {caso.Acao}."));
            var pedido = caso.Entao["pedido"] as JsonObject
                         ?? throw new InvalidOperationException($"entao.pedido é obrigatório em {caso.Acao}: é com ele que o backend lê o quadro.");
            return ComQuadro(await RecorteDoKanbanAsync(cadastro, clientePara(por), cancelamento, ConsultaDoPedido(pedido, cadastro)));
        }

        /// <summary>
        /// ETP-18, ETP-20: a consulta de GET api/projetos/kanban para o pedido do caso ({ colaboradores,
        /// clientes }, com chaves; `semResponsavel` = id 0), na ordem do pedido.
        /// </summary>
        private static string ConsultaDoPedido(JsonObject pedido, CadastroMontado cadastro)
        {
            var parametros = new List<string>();
            foreach (var chave in ChavesNaOrdem(pedido["colaboradores"]))
                parametros.Add($"colaboradorIds={(chave == SemResponsavel ? 0 : cadastro.Colaborador(chave).Id)}");
            foreach (var chave in ChavesNaOrdem(pedido["clientes"]))
                parametros.Add($"clienteIds={(cadastro.Clientes.TryGetValue(chave, out var id) ? id : throw new InvalidOperationException($"entao.pedido cita o cliente \"{chave}\", que não está no cadastro."))}");
            return string.Join("&", parametros);
        }

        /// <summary>`servidor` e `quadro`, as chaves das tarefas dele em ordem alfabética (a lista inteira).</summary>
        private static JsonObject ComQuadro(JsonObject servidor)
        {
            var quadro = (servidor["tarefas"] as JsonObject ?? new JsonObject())
                .Select(p => p.Key)
                .OrderBy(k => k, StringComparer.Ordinal)
                .Select(k => (JsonNode)k!)
                .ToArray();
            return new JsonObject { ["servidor"] = servidor, ["quadro"] = new JsonArray(quadro) };
        }

        /// <summary>
        /// ETP-18: o Kanban como o resumo o lê, por quem o caso diz (quando.por; ausente = o leitor): GET
        /// api/projetos/kanban com o pedido de entao.pedido (o filtro de cliente, sem o de colaborador; o
        /// frontend confere que filtrosDoResumo monta esse pedido), obrigatório com quando.filtros; sem
        /// quando.filtros nem pedido (os casos do M02b), sem filtros. `servidor` são as tarefas que vêm, e
        /// `quadro` as chaves delas em ordem alfabética, para conferir também as que não deviam vir
        /// (projeto inativo ou concluído, outro cliente, por exemplo).
        /// </summary>
        private static async Task<JsonObject> QuadroDoResumoAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var pedido = caso.Entao["pedido"] as JsonObject;
            if (pedido == null && caso.Quando.ContainsKey("filtros"))
                throw new InvalidOperationException("entao.pedido é obrigatório em abrirResumo com quando.filtros: é com ele que o backend lê o Kanban.");
            var consulta = pedido == null ? "" : ConsultaDoPedido(pedido, cadastro);
            return ComQuadro(await RecorteDoKanbanAsync(cadastro, clientePara(Texto(caso.Quando, "por") ?? LeitorDe(cadastro)), cancelamento, consulta));
        }

        private static List<string> ChavesNaOrdem(JsonNode? lista) =>
            (lista as JsonArray ?? []).Select(n => n!.GetValue<string>()).ToList();

        private static List<string> ConclusoesDoDado(JsonNode? atendimento) =>
            (atendimento?["historico"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .Where(e => e["tipo"]?.GetValue<string>() == "C")
                .Select(e => e["dataHora"]!.GetValue<string>())
                .ToList();

        /// <summary>
        /// COM-02 a COM-21: o relatório pronto (GET api/relatorios/comissao, M03-01) e o recorte dele (`servidor`). O
        /// relatório vem primeiro: ele tem de concluir sozinho os agendamentos vencidos.
        /// </summary>
        private static async Task<JsonObject> GerarComissaoAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var leitor = clientePara(LeitorDe(cadastro));
            var resultado = await ExecutorDaComissao.PelaApiAsync(caso, cadastro, clientePara, leitor, cancelamento);
            resultado["servidor"] = await RecorteDaComissaoAsync(caso, cadastro, leitor, cancelamento);
            return resultado;
        }

        /// <summary>
        /// COM-22: o mesmo mês nos dois lugares que dão o crédito: a Comissão e o ranking de tarefas do Início (parte
        /// `ranking`), lido com o período "Mês anterior" do dia de quando.hoje.
        /// </summary>
        private static async Task<JsonObject> CompararCreditoAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var leitor = clientePara("adm");
            var resultado = await ExecutorDaComissao.PelaApiAsync(caso, cadastro, clientePara, leitor, cancelamento);

            var inicio = await ExecutorDoInicio.LerAsync(leitor, "periodo=mesAnterior", cancelamento);
            var periodo = caso.Quando["periodo"]!.AsObject();
            var fim = DateTime.Parse(Texto(periodo, "fim")!, CultureInfo.InvariantCulture).AddDays(1);
            Assert.Equal(($"{Texto(periodo, "inicio")}T00:00:00", $"{fim:yyyy-MM-dd}T00:00:00"),
                (inicio["periodo"]!["inicio"]!.GetValue<string>(), inicio["periodo"]!["fim"]!.GetValue<string>()));

            resultado["ranking"] = ExecutorDoInicio.Ranking(inicio, cadastro);
            return resultado;
        }

        /// <summary>
        /// COM-02, COM-04, COM-09 (D8): os eventos que entram na conta do Relatório de Comissão, com as chaves do
        /// caso, lidos pelos endpoints dos Históricos, que usam as mesmas consultas: GET
        /// api/projetos/tarefas/relatorio-historico com historicoCompleto=true e GET api/atendimentos/historico-acoes
        /// com tipo=C. O período é o da tela (toIsoStartOfDay e toIsoEndOfDay de regrasComissao.js, conferidas no
        /// frontend pela parte `pedido`), ou o `pedido` declarado, com o último segundo inteiro (M03-11). Nas
        /// tarefas o fim vai em .997, o maior valor da coluna datetime antes do segundo seguinte, porque os Históricos
        /// cortam no valor que recebem. Nos atendimentos a coluna é datetime2(0), sem fração: o fim da tela já basta.
        /// Por tarefa: `eventos` (quantos vêm, se são os primeiros do histórico do `dado`, na ordem; senão a
        /// lista dos que vieram), `minutosElaboracao` e `minutosTeste` (null vale zero, como na tela) e
        /// `elaboracaoIniciadaDesde` (o primeiro evento com ElaboracaoJaIniciadaNoEvento; senão a lista
        /// dos valores). Por atendimento: `conclusoes`, as datas dos 'C' que vieram, em ordem, e `status`, o
        /// status de hoje que vem em cada evento (AtendimentoStatusAtual).
        /// </summary>
        private static async Task<JsonObject> RecorteDaComissaoAsync(Caso caso, CadastroMontado cadastro, HttpClient leitor,
            CancellationToken cancelamento)
        {
            var (dataInicio, dataFim) = PeriodoDoPedido(caso);
            var ate = $"dataInicio={Uri.EscapeDataString(dataInicio)}&dataFim={Uri.EscapeDataString(dataFim)}";

            var relatorio = await LerObjetoAsync(leitor, $"/api/projetos/tarefas/relatorio-historico?historicoCompleto=true&{ate}.997", cancelamento);
            var conclusoes = await LerListaOuVaziaAsync(leitor, $"/api/atendimentos/historico-acoes?{ate}&tipo=C", cancelamento);

            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var tarefas = new JsonObject();
            var registros = (relatorio["registros"] as JsonArray ?? []).OfType<JsonObject>();
            foreach (var porTarefa in registros.GroupBy(r => Inteiro(r, "tarefaId")))
            {
                var chave = cadastro.ChaveDaTarefa(porTarefa.Key)!;
                var eventos = porTarefa
                    .OrderBy(r => r["dataHoraAcao"]!.GetValue<string>(), StringComparer.Ordinal)
                    .ThenBy(r => Inteiro(r, "id"))
                    .ToList();
                var doDado = (efetivo["tarefas"]?[chave]?["historico"] as JsonArray ?? []).OfType<JsonObject>().ToList();
                var vieram = eventos.Select(r => $"{r["tipo"]?.GetValue<string>()} {r["dataHoraAcao"]?.GetValue<string>()}").ToList();
                var primeirosDoDado = doDado.Take(eventos.Count)
                    .Select(e => $"{e["tipo"]?.GetValue<string>()} {e["dataHora"]?.GetValue<string>()}").ToList();
                var iniciada = eventos.Select(r => r["elaboracaoJaIniciadaNoEvento"]?.GetValue<bool>() == true).ToList();
                var desde = iniciada.IndexOf(true);
                tarefas[chave] = new JsonObject
                {
                    ["eventos"] = vieram.SequenceEqual(primeirosDoDado)
                        ? (JsonNode)eventos.Count
                        : new JsonArray(vieram.Select(v => (JsonNode)v!).ToArray()),
                    ["minutosElaboracao"] = Inteiro(eventos[0], "minutosElaboracao") ?? 0,
                    ["minutosTeste"] = Inteiro(eventos[0], "minutosTeste") ?? 0,
                    // Depois do primeiro 'I', todo evento vem com a elaboração já iniciada.
                    ["elaboracaoIniciadaDesde"] = desde < 0
                        ? null
                        : iniciada.Skip(desde).All(v => v)
                            ? (JsonNode)desde
                            : new JsonArray(iniciada.Select(v => (JsonNode)v).ToArray())
                };
            }

            var atendimentos = new JsonObject();
            foreach (var porAtendimento in conclusoes.GroupBy(e => Inteiro(e, "atendimentoId")))
            {
                atendimentos[cadastro.ChaveDoAtendimento(porAtendimento.Key)!] = new JsonObject
                {
                    ["conclusoes"] = new JsonArray(porAtendimento
                        .Select(e => e["dataHoraAcao"]!.GetValue<string>())
                        .OrderBy(d => d, StringComparer.Ordinal)
                        .Select(d => (JsonNode)d!)
                        .ToArray()),
                    // COM-04: o status de hoje (a.Status), igual em todos os eventos do atendimento.
                    ["status"] = porAtendimento.Select(e => e["atendimentoStatusAtual"]?.GetValue<string>()).Distinct().Count() == 1
                        ? porAtendimento.First()["atendimentoStatusAtual"]?.GetValue<string>()
                        : string.Join(",", porAtendimento.Select(e => e["atendimentoStatusAtual"]?.GetValue<string>()))
                };
            }
            return new JsonObject { ["tarefas"] = tarefas, ["atendimentos"] = atendimentos };
        }

        /// <summary>
        /// Os limites do período como a tela os envia (COM-02): `AAAA-MM-DDT00:00:00` e o mesmo com
        /// 23:59:59, em hora local e sem fuso, como o banco grava (issue #52): entao.pedido, quando o
        /// caso o declara, ou quando.periodo.
        /// </summary>
        private static (string Inicio, string Fim) PeriodoDoPedido(Caso caso)
        {
            var periodo = caso.Quando["periodo"] as JsonObject
                          ?? throw new InvalidOperationException("quando.periodo { inicio, fim } é obrigatório em gerarComissao.");
            var pedido = caso.Entao["pedido"] as JsonObject;
            var inicio = Texto(pedido ?? new JsonObject(), "dataInicio") ?? $"{Texto(periodo, "inicio")}T00:00:00";
            var fim = Texto(pedido ?? new JsonObject(), "dataFim") ?? $"{Texto(periodo, "fim")}T23:59:59";
            return (inicio, fim);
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

            var leitor = clientePara(LeitorDe(cadastro));
            var historicoAntes = IdsDe(await LerListaAsync(leitor, $"/api/projetos/tarefas/{tarefaId}/historico", cancelamento));
            var historicoProjetoAntes = IdsDe(await LerListaAsync(leitor, $"/api/projetos/{projetoId}/historico", cancelamento));

            HttpResponseMessage resposta;
            if (caso.Acao is Mover or TrocarResponsavel)
            {
                resposta = await EnviarAlteracaoAsync(quando, caso.Dado, cadastro, clientePara, cancelamento);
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

            var resultado = new JsonObject
            {
                ["erro"] = await ErroDaRespostaAsync(resposta, cancelamento),
                ["codigo"] = (int)resposta.StatusCode
            };

            var projeto = await LerObjetoAsync(leitor, $"/api/projetos/{projetoId}", cancelamento);
            var tarefa = (projeto["tarefas"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .FirstOrDefault(t => t["id"]?.GetValue<int>() == tarefaId)
                ?? throw new InvalidOperationException($"GET api/projetos/{projetoId} não trouxe a tarefa {chaveTarefa}.");
            resultado["tarefa"] = EstadoDaTarefa(tarefa, cadastro);

            // Todas as tarefas do caso depois do pedido (ex.: ETP-14, a outra tarefa continua em andamento).
            resultado["tarefas"] = await EstadoDasTarefasAsync(cadastro, leitor, (projetoId, projeto), cancelamento);

            var novos = await EventosNovosAsync(leitor, tarefaId, historicoAntes, cancelamento);
            resultado["historico"] = EventosDoCaso(novos, cadastro);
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

        /// <summary>
        /// ETP-16 (e ETP-05 em cada tarefa): várias tarefas movidas juntas. Primeiro o recorte do Kanban
        /// que o diálogo usa (D8), lido por quem move. Os pedidos só são enviados quando o caso tem parte do
        /// backend além do `servidor` (`tarefas`, `historicos`) ou declara entao.servidor.recusas: sem isso, quem decide o que é enviado é o
        /// quadro (separarPorPermissao, responsaveisEscolhidos), e o frontend confere. Como
        /// moverEmSequencia (kanban/utils/moverVarias.js): um PUT api/projetos/tarefas/{id}/etapa por
        /// tarefa de quando.tarefas, na ordem, cada um com quando.responsavel (o "Responsável para todas";
        /// ausente = o responsável atual de cada uma); uma recusa não interrompe as outras. Antes dos pedidos
        /// vai o de quando.antes, e as mensagens das recusas ficam em `servidor.recusas` (M03-55).
        /// </summary>
        private static async Task<JsonObject> MoverVariasAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var quando = caso.Quando;
            var por = Texto(quando, "por") ?? throw new InvalidOperationException("quando.por é obrigatório em moverVarias.");
            var servidor = await RecorteDoKanbanAsync(cadastro, clientePara(por), cancelamento);
            var resultado = new JsonObject { ["servidor"] = servidor };

            if (!EnviaOLote(caso)) return resultado;

            if (quando.ContainsKey("recusadas"))
                throw new InvalidOperationException("quando.recusadas simula a recusa só no frontend; com parte do backend os pedidos vão de verdade.");
            if (!quando.ContainsKey("para"))
                throw new InvalidOperationException("quando.para é obrigatório em moverVarias.");
            var para = Texto(quando, "para");
            int? etapaId = para == null ? null : cadastro.IdDaEtapa(para);
            var chaves = (quando["tarefas"] as JsonArray ?? throw new InvalidOperationException("quando.tarefas é obrigatório em moverVarias."))
                .Select(n => n!.GetValue<string>())
                .ToList();

            // Depois da leitura do quadro e antes da foto do histórico, que assim só mostra o que o lote gravou.
            await FazerOQueVeioAntesAsync(caso, cadastro, clientePara, cancelamento);
            var leitor = clientePara(LeitorDe(cadastro));
            var antes = new Dictionary<string, HashSet<int>>();
            foreach (var chave in chaves)
                antes[chave] = IdsDe(await LerListaAsync(leitor, $"/api/projetos/tarefas/{cadastro.IdDaTarefa(chave)}/historico", cancelamento));

            var erros = new JsonObject();
            foreach (var chave in chaves)
            {
                var resposta = await clientePara(por).PutAsJsonAsync($"/api/projetos/tarefas/{cadastro.IdDaTarefa(chave)}/etapa",
                    new { etapaId, colaboradorResponsavelId = ResponsavelPedido(quando, caso.Dado, cadastro, chave) }, cancelamento);
                erros[chave] = await ErroDaRespostaAsync(resposta, cancelamento);
            }
            // Fica no resultado para a mensagem do teste; nenhuma parte do `entao` o confere.
            resultado["erros"] = erros;
            servidor["recusas"] = Recusas(erros);

            resultado["tarefas"] = await EstadoDasTarefasAsync(cadastro, leitor, null, cancelamento);
            var historicos = new JsonObject();
            foreach (var chave in chaves)
                historicos[chave] = EventosDoCaso(await EventosNovosAsync(leitor, cadastro.IdDaTarefa(chave), antes[chave], cancelamento), cadastro);
            resultado["historicos"] = historicos;
            return resultado;
        }

        /// <summary>
        /// ETP-19 (e ETP-17 em cada tarefa): o responsável de várias tarefas trocado de uma vez. Primeiro o
        /// recorte do Kanban que o diálogo usa (D8), lido por quem troca. Os pedidos só são enviados quando o
        /// caso tem parte do backend além do `servidor` (`tarefas`, `historicos`) ou declara
        /// entao.servidor.historicos ou entao.servidor.recusas. Quem decide o que é enviado é o diálogo (trocarVarias.js: sem as
        /// riscadas e sem as que já estão com o escolhido), e o frontend confere que ele envia entao.enviadas;
        /// o backend envia exatamente essa lista, como lê o Kanban com o entao.pedido do abrirKanban. Como
        /// moverEmSequencia (kanban/utils/moverVarias.js): um PUT api/projetos/tarefas/{id}/colaborador por
        /// item, na ordem; uma recusa não interrompe as outras. Depois, o estado das tarefas e os eventos
        /// novos do histórico de cada tarefa de quando.tarefas, em `historicos` e em `servidor.historicos`
        /// (o que o frontend usa na linha do tempo, M02-58). quando.antes e `servidor.recusas`, como no
        /// moverVarias (M03-56).
        /// </summary>
        private static async Task<JsonObject> TrocarVariasAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var quando = caso.Quando;
            var por = Texto(quando, "por") ?? throw new InvalidOperationException("quando.por é obrigatório em trocarVarias.");
            var servidor = await RecorteDoKanbanAsync(cadastro, clientePara(por), cancelamento);
            var resultado = new JsonObject { ["servidor"] = servidor };

            if (!EnviaOLote(caso)) return resultado;

            if (quando.ContainsKey("recusadas"))
                throw new InvalidOperationException("quando.recusadas simula a recusa só no frontend; com parte do backend os pedidos vão de verdade.");
            var enviadas = caso.Entao["enviadas"] as JsonArray
                           ?? throw new InvalidOperationException("entao.enviadas é obrigatório em trocarVarias com parte do backend: é a lista que o backend envia.");
            var chaves = (quando["tarefas"] as JsonArray ?? throw new InvalidOperationException("quando.tarefas é obrigatório em trocarVarias."))
                .Select(n => n!.GetValue<string>())
                .ToList();

            // Depois da leitura do quadro e antes da foto do histórico, que assim só mostra o que o lote gravou.
            await FazerOQueVeioAntesAsync(caso, cadastro, clientePara, cancelamento);
            var leitor = clientePara(LeitorDe(cadastro));
            var antes = new Dictionary<string, HashSet<int>>();
            foreach (var chave in chaves)
                antes[chave] = IdsDe(await LerListaAsync(leitor, $"/api/projetos/tarefas/{cadastro.IdDaTarefa(chave)}/historico", cancelamento));

            var erros = new JsonObject();
            foreach (var item in enviadas.OfType<JsonObject>())
            {
                var chave = Texto(item, "tarefa") ?? throw new InvalidOperationException("Cada item de entao.enviadas tem 'tarefa'.");
                if (!chaves.Contains(chave))
                    throw new InvalidOperationException($"entao.enviadas cita a tarefa \"{chave}\", que não está em quando.tarefas.");
                var responsavel = Texto(item, "responsavel")
                                  ?? throw new InvalidOperationException("Cada item de entao.enviadas tem 'responsavel': no lote não há \"Sem responsável\".");
                var resposta = await clientePara(por).PutAsJsonAsync($"/api/projetos/tarefas/{cadastro.IdDaTarefa(chave)}/colaborador",
                    new { colaboradorResponsavelId = cadastro.Colaborador(responsavel).Id }, cancelamento);
                erros[chave] = await ErroDaRespostaAsync(resposta, cancelamento);
            }
            // Fica no resultado para a mensagem do teste; nenhuma parte do `entao` o confere.
            resultado["erros"] = erros;
            servidor["recusas"] = Recusas(erros);

            resultado["tarefas"] = await EstadoDasTarefasAsync(cadastro, leitor, null, cancelamento);
            var historicos = new JsonObject();
            foreach (var chave in chaves)
                historicos[chave] = EventosDoCaso(await EventosNovosAsync(leitor, cadastro.IdDaTarefa(chave), antes[chave], cancelamento), cadastro);
            resultado["historicos"] = historicos;
            servidor["historicos"] = historicos.DeepClone();
            return resultado;
        }

        /// <summary>
        /// O pedido de `mover` ou `trocarResponsavel` descrito por `pedido` ({ acao, por, tarefa, para,
        /// responsavel }, o próprio `quando` ou um item de quando.antes), como a tela o envia.
        /// </summary>
        private static async Task<HttpResponseMessage> EnviarAlteracaoAsync(JsonObject pedido, JsonObject dado,
            CadastroMontado cadastro, Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            var acao = Texto(pedido, "acao");
            var por = Texto(pedido, "por") ?? throw new InvalidOperationException($"'por' é obrigatório em {acao}.");
            var tarefa = Texto(pedido, "tarefa") ?? throw new InvalidOperationException($"'tarefa' é obrigatório em {acao}.");
            var rota = $"/api/projetos/tarefas/{cadastro.IdDaTarefa(tarefa)}";
            var colaboradorResponsavelId = ResponsavelPedido(pedido, dado, cadastro, tarefa);

            switch (acao)
            {
                case Mover:
                    if (!pedido.ContainsKey("para"))
                        throw new InvalidOperationException("'para' é obrigatório em mover (null = Atendimento).");
                    var para = Texto(pedido, "para");
                    int? etapaId = para == null ? null : cadastro.IdDaEtapa(para);
                    return await clientePara(por).PutAsJsonAsync($"{rota}/etapa", new { etapaId, colaboradorResponsavelId }, cancelamento);
                case TrocarResponsavel:
                    return await clientePara(por).PutAsJsonAsync($"{rota}/colaborador", new { colaboradorResponsavelId }, cancelamento);
                default:
                    throw new InvalidOperationException($"\"{acao}\" não é um pedido de mover nem de trocar o responsável.");
            }
        }

        /// <summary>
        /// quando.antes (M03-55, M03-56): o que outra pessoa fez depois que o quadro foi lido e antes do lote.
        /// Cada pedido tem de ser aceito; senão o caso não monta o quadro desatualizado que descreve.
        /// </summary>
        private static async Task FazerOQueVeioAntesAsync(Caso caso, CadastroMontado cadastro,
            Func<string, HttpClient> clientePara, CancellationToken cancelamento)
        {
            foreach (var pedido in caso.Antes)
            {
                var resposta = await EnviarAlteracaoAsync(pedido, caso.Dado, cadastro, clientePara, cancelamento);
                if (await ErroDaRespostaAsync(resposta, cancelamento) is { } erro)
                    throw new InvalidOperationException($"O servidor recusou {pedido.ToJsonString()}, de quando.antes: {erro}");
            }
        }

        /// <summary>
        /// O lote sai de verdade no backend: o caso tem parte do backend além do `servidor`, ou declara em
        /// `servidor` o que só existe depois dele (`historicos`, `recusas`).
        /// </summary>
        private static bool EnviaOLote(Caso caso) =>
            Casos.PartesDaCamada(caso, Casos.Camadas(), Casos.Backend).Any(p => p != "servidor")
            || (caso.Entao["servidor"] is JsonObject servidor && (servidor.ContainsKey("historicos") || servidor.ContainsKey("recusas")));

        /// <summary>As mensagens das tarefas que o servidor recusou no lote: { tarefa: mensagem } (entao.servidor.recusas).</summary>
        private static JsonObject Recusas(JsonObject erros) =>
            new(erros.Where(e => e.Value != null).Select(e => KeyValuePair.Create(e.Key, e.Value?.DeepClone())));

        /// <summary>
        /// O responsável que vai no pedido: `responsavel` ou, sem ele, o responsável atual do `dado` (o que o
        /// diálogo sugere nas demais etapas, ETP-06). `inexistente` vira um id que não está no cadastro.
        /// </summary>
        private static int? ResponsavelPedido(JsonObject pedido, JsonObject dado, CadastroMontado cadastro, string chaveTarefa)
        {
            var chaveResponsavel = pedido.ContainsKey("responsavel")
                ? Texto(pedido, "responsavel")
                : (dado["tarefas"]?[chaveTarefa] as JsonObject)?["responsavel"]?.GetValue<string>();
            if (chaveResponsavel == ColaboradorInexistente) return IdInexistente;
            return chaveResponsavel == null ? null : cadastro.Colaborador(chaveResponsavel).Id;
        }

        /// <summary>
        /// Etapa, responsável e cronômetro de todas as tarefas do caso, por GET api/projetos/{id} de cada
        /// projeto; `jaLido` evita ler de novo o projeto que a ação já leu.
        /// </summary>
        private static async Task<JsonObject> EstadoDasTarefasAsync(CadastroMontado cadastro, HttpClient leitor,
            (int Id, JsonObject Projeto)? jaLido, CancellationToken cancelamento)
        {
            var tarefas = new JsonObject();
            foreach (var idDoProjeto in cadastro.Projetos.Values)
            {
                var doProjeto = jaLido is { } lido && lido.Id == idDoProjeto
                    ? lido.Projeto
                    : await LerObjetoAsync(leitor, $"/api/projetos/{idDoProjeto}", cancelamento);
                foreach (var t in (doProjeto["tarefas"] as JsonArray ?? []).OfType<JsonObject>())
                    tarefas[cadastro.ChaveDaTarefa(Inteiro(t, "id"))!] = EstadoDaTarefa(t, cadastro);
            }
            return tarefas;
        }

        /// <summary>
        /// Eventos que a ação gravou no histórico da tarefa (os que não estavam em `antes`). A API devolve
        /// do mais novo para o mais antigo; aqui vão na ordem em que foram gravados.
        /// </summary>
        private static async Task<List<JsonObject>> EventosNovosAsync(HttpClient leitor, int tarefaId, HashSet<int> antes,
            CancellationToken cancelamento) =>
            (await LerListaAsync(leitor, $"/api/projetos/tarefas/{tarefaId}/historico", cancelamento))
                .Where(e => !antes.Contains(e["id"]!.GetValue<int>()))
                .OrderBy(e => e["id"]!.GetValue<int>())
                .ToList();

        /// <summary>Eventos do histórico com as chaves do caso: { tipo, colaborador, etapa, observacao, realizadoPor }.</summary>
        private static JsonArray EventosDoCaso(IEnumerable<JsonObject> eventos, CadastroMontado cadastro) =>
            new(eventos.Select(e => (JsonNode)new JsonObject
            {
                ["tipo"] = e["tipo"]?.GetValue<string>(),
                ["colaborador"] = cadastro.ChaveDoColaborador(Inteiro(e, "colaboradorId")),
                ["etapa"] = cadastro.ChaveDaEtapa(Inteiro(e, "etapaId")),
                ["observacao"] = e["observacao"]?.GetValue<string>(),
                ["realizadoPor"] = cadastro.ChaveDoColaborador(Inteiro(e, "realizadoPorColaboradorId"))
            }).ToArray());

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
        /// para a tela (D8): `statusAtual` (ETP-10, TarefaSql.StatusAtual), `elaboracaoJaIniciada`
        /// (ETP-09, TarefaSql.ElaboracaoJaIniciada) e o último responsável pelo teste e pela elaboração
        /// (ETP-06, `UltimoResponsavelTesteId` e `UltimoResponsavelElaboracaoId` de
        /// ProjetosDAO.ObterTarefasKanbanAsync), com a chave do colaborador.
        /// </summary>
        private static async Task<JsonObject> RecorteDoKanbanAsync(CadastroMontado cadastro, HttpClient cliente,
            CancellationToken cancelamento, string consulta = "")
        {
            var tarefas = new JsonObject();
            var rota = string.IsNullOrEmpty(consulta) ? "/api/projetos/kanban" : $"/api/projetos/kanban?{consulta}";
            foreach (var t in await LerListaAsync(cliente, rota, cancelamento))
            {
                tarefas[cadastro.ChaveDaTarefa(Inteiro(t, "id"))!] = new JsonObject
                {
                    ["etapa"] = cadastro.ChaveDaEtapa(Inteiro(t, "etapaId")),
                    ["responsavel"] = cadastro.ChaveDoColaborador(Inteiro(t, "colaboradorResponsavelId")),
                    ["setor"] = cadastro.ChaveDoSetor(Inteiro(t, "setorId")),
                    ["statusAtual"] = t["statusAtual"]?.GetValue<string>(),
                    ["elaboracaoJaIniciada"] = t["elaboracaoJaIniciada"]?.GetValue<bool>(),
                    ["ultimoResponsavelTeste"] = cadastro.ChaveDoColaborador(Inteiro(t, "ultimoResponsavelTesteId")),
                    ["ultimoResponsavelElaboracao"] = cadastro.ChaveDoColaborador(Inteiro(t, "ultimoResponsavelElaboracaoId"))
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

        /// <summary>Lista de um GET que responde 204 quando não há nada (GET api/atendimentos e o histórico de atendimentos).</summary>
        private static async Task<List<JsonObject>> LerListaOuVaziaAsync(HttpClient cliente, string rota, CancellationToken cancelamento)
        {
            var resposta = await cliente.GetAsync(rota, cancelamento);
            if (resposta.StatusCode == HttpStatusCode.NoContent) return [];
            var corpo = await resposta.Content.ReadAsStringAsync(cancelamento);
            if (resposta.StatusCode != HttpStatusCode.OK)
                throw new InvalidOperationException($"GET {rota} respondeu {(int)resposta.StatusCode}: {corpo}");
            return (JsonNode.Parse(corpo) as JsonArray ?? throw new InvalidOperationException($"GET {rota} não devolveu uma lista."))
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
