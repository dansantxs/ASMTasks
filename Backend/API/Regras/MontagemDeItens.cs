using API.DTOs.Projetos;
using API.Models;

namespace API.Regras
{
    /// <summary>
    /// O que a Comissão lê do banco. <c>Eventos</c>: o histórico completo das tarefas com movimento no período,
    /// até o fim dele, do mais recente para o mais antigo (COM-02). <c>EventosDeAtendimento</c>: as conclusões
    /// do período, na mesma ordem. <c>Atendimentos</c>: os dessas conclusões. <c>Colaboradores</c>: todos.
    /// </summary>
    public sealed record DadosDoRelatorio(
        IEnumerable<TarefaHistoricoRelatorioResponse> Eventos,
        IEnumerable<AtendimentoHistoricoRelatorioItem> EventosDeAtendimento,
        IEnumerable<Atendimento> Atendimentos,
        IEnumerable<Colaborador> Colaboradores,
        IEnumerable<Etapa> Etapas,
        bool UsarNomeFantasia);

    /// <summary>Quem recebe a comissão de um item. O nome é o da passagem de onde veio o crédito.</summary>
    public sealed record Credito(int ColaboradorId, string Nome);

    /// <summary>Uma linha do item. <c>EtapaId</c> null: linha que não é etapa do cadastro, ou volta ao Atendimento.</summary>
    public sealed record LinhaDoItem(int? EtapaId, string EtapaNome, int? ColaboradorId, string ColaboradorNome,
        DateTime? DataHora, string? Observacao = null);

    /// <summary>Uma tarefa ou um atendimento, com as passagens por etapa dentro dele.</summary>
    public sealed record ItemDoRelatorio
    {
        public required bool EhTarefa { get; init; }

        /// <summary>Id da tarefa ou do atendimento.</summary>
        public required int Id { get; init; }
        public required string ClienteNome { get; init; }
        public required string ProjetoTitulo { get; init; }
        public required string Titulo { get; init; }
        public string? Descricao { get; init; }

        /// <summary>COM-10 a COM-12. Null: ninguém pode ser creditado.</summary>
        public required Credito? Desenvolvedor { get; init; }

        /// <summary>COM-14. Null no atendimento e na tarefa que não passou pelo teste.</summary>
        public Credito? Aprovador { get; init; }

        /// <summary>Na ordem em que são mostradas.</summary>
        public required IReadOnlyList<LinhaDoItem> Linhas { get; init; }

        // COM-09, em minutos; o atendimento não tem.
        public int ExecucaoPrevistaMin { get; init; }
        public int TestePrevistoMin { get; init; }
        public int ExecucaoRealizadaMin { get; init; }
        public int TesteRealizadoMin { get; init; }

        /// <summary>COM-21: a duração agendada do atendimento, em minutos.</summary>
        public int DuracaoAgendadaMin { get; init; }

        /// <summary>
        /// A mais recente das passagens. Tem de ser o máximo, e não a última linha, porque a ordem de
        /// exibição segue o fluxo e não o relógio.
        /// </summary>
        public DateTime? DataConclusao => Linhas.Max(l => l.DataHora);

        /// <summary>COM-15: no tipo "Aprovação" o crédito é de quem testou; nos outros, de quem elaborou ou concluiu.</summary>
        public Credito? CreditoNoTipo(TipoDoRelatorio tipo) => tipo == TipoDoRelatorio.Teste ? Aprovador : Desenvolvedor;
    }

    /// <summary>
    /// Transforma os eventos soltos do histórico nos itens do relatório: um por tarefa ou atendimento, com as
    /// passagens por etapa e quem recebe o crédito. Função pura (ADR 0003, item 1; design do M03, D1). Aparecem
    /// linhas que não existem no banco: o lançamento ("Atendimento"), o "Reservado" e a elaboração deduzida.
    ///
    /// É a montagem única do sistema: a Comissão, o ranking do Início (RankingDeTarefas) e os Históricos
    /// (ItensDosHistoricos) partem dela. As ordenações são estáveis (OrderBy) porque o empate de horário é comum, e
    /// a ordem dos eventos recebidos decide.
    /// </summary>
    public static class MontagemDeItens
    {
        /// <summary>COM-07: quem recebeu a demanda e a lançou. Não é etapa do cadastro.</summary>
        public const string EtapaLancamento = "Atendimento";
        public const string EtapaAtendimentoConcluido = "Atendimento Concluído";
        public const string EtapaReservado = "Reservado";
        private const string SemResponsavel = "Sem responsável";
        private const string SemNome = "—";

        /// <summary>
        /// Os itens do tipo pedido (COM-16) com alguém a creditar, as tarefas antes dos atendimentos.
        /// <paramref name="inicioPeriodo"/>: a tarefa só conta se entrou na etapa final a partir dele (COM-03).
        /// </summary>
        public static List<ItemDoRelatorio> Montar(DadosDoRelatorio dados, TipoDoRelatorio tipo, DateTime? inicioPeriodo)
        {
            var itens = new List<ItemDoRelatorio>();
            if (tipo != TipoDoRelatorio.Atendimento) itens.AddRange(Tarefas(dados, somenteConcluidas: true, inicioPeriodo));
            if (tipo is TipoDoRelatorio.Todos or TipoDoRelatorio.Atendimento) itens.AddRange(Atendimentos(dados));

            // COM-05: item sem ninguém a creditar fica de fora; no tipo "Aprovação", também o que ninguém testou.
            return itens.Where(i => i.CreditoNoTipo(tipo) != null).ToList();
        }

        /// <summary>
        /// As tarefas do Histórico de Tarefas: todas as que tiveram alguma passagem com responsável, concluídas ou
        /// não. COM-03 e COM-05 são recortes da comissão e não valem aqui: a tarefa em que só o Atendimento teve
        /// responsável não dá crédito a ninguém (M03-09, decisão P4 do M03), e aparece sem a linha deduzida.
        /// </summary>
        public static List<ItemDoRelatorio> MontarTodasAsTarefas(DadosDoRelatorio dados) =>
            Tarefas(dados, somenteConcluidas: false, inicioPeriodo: null).ToList();

        /// <summary>
        /// ETP-21: quem elaborou a tarefa, o mesmo de COM-10, para o Kanban. Recebe os eventos 'E', 'A' e 'I' de uma
        /// tarefa. Null se ela nunca passou pela elaboração (COM-11 não vale aqui: ninguém é deduzido) ou se ainda está
        /// nela, quando quem elabora é o responsável.
        /// </summary>
        public static Credito? QuemElaborou(IEnumerable<TarefaHistoricoRelatorioResponse> eventosDaTarefa)
        {
            var eventos = EmOrdem(eventosDaTarefa);
            var etapaAtual = eventos.LastOrDefault(e => e.Tipo == 'E');
            if (etapaAtual == null || EhEtapaElaboracao(etapaAtual.EtapaNome ?? SemNome)) return null;
            return CreditoDaLinha(UltimaElaboracao(UltimaPassagemPorEtapa(Passagens(eventos))));
        }

        /// <summary>
        /// A etapa de elaboração é reconhecida pelo nome ("Dependências do cadastro" de comissao.md), como em
        /// TarefaSql.EhEtapaElaboracao e na tela. Vale o nome gravado na passagem, não o atual.
        /// </summary>
        private static bool EhEtapaElaboracao(string nome) =>
            nome.Contains("elabora", StringComparison.OrdinalIgnoreCase)
            || nome.Contains("desenvolv", StringComparison.OrdinalIgnoreCase);

        private static string NomeDoCliente(string nome, string? nomeFantasia, bool usarNomeFantasia) =>
            usarNomeFantasia && !string.IsNullOrEmpty(nomeFantasia) ? nomeFantasia : nome;

        // Tarefas

        private static IEnumerable<ItemDoRelatorio> Tarefas(DadosDoRelatorio dados, bool somenteConcluidas, DateTime? inicioPeriodo)
        {
            var fluxo = new Fluxo(dados.Etapas);

            // 'E' = mudança de etapa, 'A' = troca de responsável, 'I' = início. O filtro vem antes do
            // agrupamento: a ordem das tarefas é a do evento mais recente entre esses três.
            foreach (var daTarefa in dados.Eventos.Where(e => e.Tipo is 'E' or 'A' or 'I').GroupBy(e => e.TarefaId))
            {
                var eventos = EmOrdem(daTarefa);
                if (somenteConcluidas && !ConcluidaNoPeriodo(eventos, fluxo.EtapaFinalId, inicioPeriodo)) continue;

                var passagens = UltimaPassagemPorEtapa(Passagens(eventos));
                // COM-05: nenhuma passagem teve responsável.
                if (passagens.All(l => l.ColaboradorId == null)) continue;

                yield return ItemDaTarefa(daTarefa.First(), passagens, fluxo, dados.UsarNomeFantasia);
            }
        }

        /// <summary>Dois eventos do mesmo movimento têm a mesma data: desempata o Id, a ordem de gravação.</summary>
        private static List<TarefaHistoricoRelatorioResponse> EmOrdem(IEnumerable<TarefaHistoricoRelatorioResponse> eventos) =>
            eventos.OrderBy(e => e.DataHoraAcao).ThenBy(e => e.Id).ToList();

        /// <summary>COM-10: a última passagem pela elaboração que tenha responsável.</summary>
        private static LinhaDoItem? UltimaElaboracao(List<LinhaDoItem> passagens) =>
            passagens.LastOrDefault(l => EhEtapaElaboracao(l.EtapaNome) && l.ColaboradorId != null);

        /// <summary>
        /// COM-03: a última mudança de etapa leva à final e aconteceu a partir do início do período (o fim já
        /// limitou os eventos lidos). Sai dos eventos, e não das passagens: a final sem responsável não vira
        /// passagem e conta do mesmo jeito. Sem etapa final no cadastro não há recorte ("Dependências do cadastro").
        /// </summary>
        private static bool ConcluidaNoPeriodo(List<TarefaHistoricoRelatorioResponse> eventos, int? etapaFinalId, DateTime? inicio)
        {
            if (etapaFinalId == null) return true;
            var ultimaMudanca = eventos.LastOrDefault(e => e.Tipo == 'E');
            return ultimaMudanca != null
                && ultimaMudanca.EtapaId == etapaFinalId
                && (inicio == null || ultimaMudanca.DataHoraAcao >= inicio);
        }

        /// <summary>A etapa em que a tarefa está enquanto os eventos são percorridos.</summary>
        private sealed class EtapaAberta(TarefaHistoricoRelatorioResponse entrada)
        {
            public TarefaHistoricoRelatorioResponse Entrada { get; } = entrada;
            public string Nome { get; } = entrada.EtapaNome ?? SemNome;

            /// <summary>COM-08: entrou na elaboração antes de qualquer início.</summary>
            public bool Reservada => EhEtapaElaboracao(Nome) && !Entrada.ElaboracaoJaIniciadaNoEvento;
            public DateTime? InicioDaElaboracao { get; set; }
            public TarefaHistoricoRelatorioResponse? ReservadaPor { get; set; }
        }

        /// <summary>
        /// Uma linha por passagem de etapa, na ordem dos eventos. O colaborador do evento 'E' é quem estava
        /// responsável pela etapa que está sendo DEIXADA (ETP-05): o 'E' fecha a passagem anterior com ele e
        /// abre a seguinte, cujo responsável vem dos 'A'. A última, ainda aberta, fica com o último
        /// responsável conhecido. Passagem sem responsável não entra (COM-05).
        /// </summary>
        private static List<LinhaDoItem> Passagens(List<TarefaHistoricoRelatorioResponse> eventos)
        {
            var linhas = new List<LinhaDoItem>();
            EtapaAberta? aberta = null;
            TarefaHistoricoRelatorioResponse? responsavel = null;

            foreach (var evento in eventos)
            {
                switch (evento.Tipo)
                {
                    case 'A':
                        responsavel = evento;
                        break;
                    case 'I':
                        // COM-08: só o primeiro início; o reinício depois de pausa não conta.
                        if (aberta is { Reservada: true, InicioDaElaboracao: null })
                        {
                            aberta.InicioDaElaboracao = evento.DataHoraAcao;
                            aberta.ReservadaPor = responsavel;
                        }
                        break;
                    default:
                        Fechar(evento);
                        aberta = new EtapaAberta(evento);
                        break;
                }
            }
            Fechar(responsavel);
            return linhas;

            void Fechar(TarefaHistoricoRelatorioResponse? quem)
            {
                if (aberta == null || string.IsNullOrEmpty(quem?.ColaboradorNome)) return;

                // COM-08: da entrada na elaboração ao início vira a linha "Reservado", e a da elaboração conta do início.
                if (aberta.InicioDaElaboracao != null)
                {
                    var reservadaPor = string.IsNullOrEmpty(aberta.ReservadaPor?.ColaboradorNome) ? quem : aberta.ReservadaPor;
                    linhas.Add(new LinhaDoItem(null, EtapaReservado, reservadaPor.ColaboradorId, reservadaPor.ColaboradorNome!,
                        aberta.Entrada.DataHoraAcao));
                }
                linhas.Add(new LinhaDoItem(aberta.Entrada.EtapaId, aberta.Nome, quem.ColaboradorId, quem.ColaboradorNome,
                    aberta.InicioDaElaboracao ?? aberta.Entrada.DataHoraAcao, quem.Observacao));
            }
        }

        /// <summary>
        /// COM-06: só a passagem mais recente de cada etapa, em ordem de data. No empate de data vale a ordem
        /// em que as etapas apareceram pela primeira vez (a do GroupBy).
        /// </summary>
        private static List<LinhaDoItem> UltimaPassagemPorEtapa(List<LinhaDoItem> passagens) =>
            passagens
                .OrderBy(l => l.DataHora)
                .GroupBy(l => (l.EtapaId, Nome: l.EtapaId == null ? l.EtapaNome : null))
                .Select(daEtapa => daEtapa.Last())
                .OrderBy(l => l.DataHora)
                .ToList();

        private static ItemDoRelatorio ItemDaTarefa(TarefaHistoricoRelatorioResponse tarefa, List<LinhaDoItem> passagens,
            Fluxo fluxo, bool usarNomeFantasia)
        {
            // COM-10: quem fez a última passagem pela elaboração que tenha responsável.
            var elaboracao = UltimaElaboracao(passagens);

            // COM-11: sem elaboração, quem fez a passagem mais recente que não é a final e, por último, a mais
            // recente de todas. COM-13: quem só testou ou concluiu só recebe por aqui.
            var referencia = elaboracao
                ?? passagens.LastOrDefault(l => l.EtapaId != fluxo.EtapaFinalId && PodeDarCredito(l))
                ?? passagens.LastOrDefault(PodeDarCredito);

            // COM-14: quem fez a última passagem pelo teste (flag do cadastro).
            var teste = passagens.LastOrDefault(l => fluxo.EhEtapaTeste(l.EtapaId));

            var linhas = new List<LinhaDoItem>(passagens);
            // COM-07
            if (Lancamento(tarefa.CadastradoPorColaboradorId, tarefa.CadastradoPorNome, tarefa.TarefaDataCadastro) is { } lancamento)
                linhas.Insert(0, lancamento);

            // COM-11: a linha que justifica o crédito de quem não passou pela elaboração, antes da etapa final. A
            // passagem de onde ele veio continua no item.
            if (elaboracao == null && referencia != null)
            {
                var deduzida = new LinhaDoItem(null, fluxo.NomeDaElaboracao, referencia.ColaboradorId, referencia.ColaboradorNome,
                    referencia.DataHora, $"Sem passagem pela elaboração — creditado pela etapa {referencia.EtapaNome}");
                var posicaoDaFinal = linhas.FindIndex(l => l.EtapaId == fluxo.EtapaFinalId);
                linhas.Insert(posicaoDaFinal >= 0 ? posicaoDaFinal : linhas.Count, deduzida);
            }

            return new ItemDoRelatorio
            {
                EhTarefa = true,
                Id = tarefa.TarefaId,
                ClienteNome = NomeDoCliente(tarefa.ClienteNome, tarefa.ClienteNomeFantasia, usarNomeFantasia),
                ProjetoTitulo = tarefa.ProjetoTitulo,
                Titulo = tarefa.TarefaTitulo,
                Descricao = tarefa.TarefaDescricao,
                Desenvolvedor = CreditoDaLinha(referencia),
                Aprovador = CreditoDaLinha(teste),
                // Na ordem do fluxo, e não do relógio: com só a última passagem por etapa, a tarefa que voltou do
                // teste mostraria a elaboração depois dele. Na mesma etapa, a mais antiga primeiro.
                Linhas = linhas.OrderBy(fluxo.OrdemDaLinha).ThenBy(l => l.DataHora).ToList(),
                ExecucaoPrevistaMin = EmMinutos(tarefa.TempoExecucaoValor, tarefa.TempoExecucaoUnidade),
                TestePrevistoMin = EmMinutos(tarefa.TempoTesteValor, tarefa.TempoTesteUnidade),
                ExecucaoRealizadaMin = tarefa.MinutosElaboracao ?? 0,
                TesteRealizadoMin = tarefa.MinutosTeste ?? 0
            };
        }

        /// <summary>
        /// COM-11: a passagem tem colaborador e é por uma etapa. A volta ao Atendimento (EtapaId null) não é: não
        /// dá crédito, e a linha dela continua no item (M03-09, decisão P4 do M03). O Reservado também não tem
        /// EtapaId, mas é a passagem pela elaboração.
        /// </summary>
        private static bool PodeDarCredito(LinhaDoItem linha) =>
            linha.ColaboradorId != null && (linha.EtapaId != null || linha.EtapaNome == EtapaReservado);

        private static Credito? CreditoDaLinha(LinhaDoItem? linha) =>
            linha?.ColaboradorId is { } id ? new Credito(id, linha.ColaboradorNome) : null;

        /// <summary>COM-07: a primeira linha, com quem lançou e quando; null quando não se sabe nenhum dos dois.</summary>
        private static LinhaDoItem? Lancamento(int? colaboradorId, string? nome, DateTime? data) =>
            string.IsNullOrEmpty(nome) && data == null
                ? null
                : new LinhaDoItem(null, EtapaLancamento, colaboradorId, nome ?? SemResponsavel, data);

        /// <summary>COM-09: o tempo previsto do cadastro (D = dia de 24h, H, M; sem unidade, horas) em minutos.</summary>
        private static int EmMinutos(int? valor, string? unidade) =>
            (valor ?? 0) * unidade switch { "D" => 1440, "M" => 1, _ => 60 };

        /// <summary>O cadastro de etapas: as flags, o nome da elaboração e o lugar de cada linha.</summary>
        private sealed class Fluxo
        {
            private readonly HashSet<int> _etapasDeTeste;
            private readonly Dictionary<int, int> _ordemPorEtapa;
            private readonly int _ordemDaElaboracao;

            public Fluxo(IEnumerable<Etapa> etapas)
            {
                var lista = etapas.ToList();
                var elaboracao = lista.FirstOrDefault(e => EhEtapaElaboracao(e.Nome));
                EtapaFinalId = lista.FirstOrDefault(e => e.EhEtapaFinal)?.Id;
                NomeDaElaboracao = elaboracao?.Nome ?? "Elaboração";
                _ordemDaElaboracao = elaboracao?.Ordem ?? 0;
                _etapasDeTeste = lista.Where(e => e.EhEtapaTeste).Select(e => e.Id).ToHashSet();
                _ordemPorEtapa = lista.ToDictionary(e => e.Id, e => e.Ordem);
            }

            public int? EtapaFinalId { get; }

            /// <summary>Como está no cadastro, para a linha deduzida usar o mesmo nome das outras.</summary>
            public string NomeDaElaboracao { get; }

            public bool EhEtapaTeste(int? etapaId) => etapaId is { } id && _etapasDeTeste.Contains(id);

            /// <summary>
            /// O lançamento abre o item, o Reservado encosta na elaboração e a deduzida ocupa o lugar dela; o que
            /// não está no cadastro vai para o fim.
            /// </summary>
            public double OrdemDaLinha(LinhaDoItem linha)
            {
                if (linha.EtapaId is { } id) return _ordemPorEtapa.TryGetValue(id, out var ordem) ? ordem : double.MaxValue;
                if (linha.EtapaNome == EtapaLancamento) return double.MinValue;
                if (linha.EtapaNome == EtapaReservado) return _ordemDaElaboracao - 0.5;
                if (linha.EtapaNome == NomeDaElaboracao) return _ordemDaElaboracao;
                return double.MaxValue;
            }
        }

        // Atendimentos

        /// <summary>
        /// COM-04: um item por atendimento cuja última conclusão está no período e que continua Realizado. Concluído
        /// mais de uma vez, conta uma vez, no mês da última; por isso quem concluiu e a data são os atuais do cadastro.
        /// </summary>
        private static IEnumerable<ItemDoRelatorio> Atendimentos(DadosDoRelatorio dados)
        {
            var cadastro = dados.Atendimentos.ToDictionary(a => a.Id);
            var nomes = dados.Colaboradores.ToDictionary(c => c.Id, c => c.Nome);

            foreach (var evento in dados.EventosDeAtendimento
                         .Where(e => e.Tipo == 'C' && e.AtendimentoStatusAtual == 'R' && !e.HaConclusaoPosterior)
                         .DistinctBy(e => e.AtendimentoId))
            {
                var atendimento = cadastro.GetValueOrDefault(evento.AtendimentoId);

                // COM-12: quem concluiu e, sem o registro, quem disparou o evento. O terceiro passo da regra (o
                // primeiro atribuído) não é alcançável: todo evento tem colaborador (issue #58).
                var concluidoPorId = atendimento?.ConcluidoPorColaboradorId ?? evento.ColaboradorId;
                var concluidoPor = new Credito(concluidoPorId, nomes.GetValueOrDefault(concluidoPorId) ?? evento.ColaboradorNome);

                var linhas = new List<LinhaDoItem>
                {
                    new(null, EtapaAtendimentoConcluido, concluidoPor.ColaboradorId, concluidoPor.Nome,
                        atendimento?.DataHoraConclusao ?? evento.DataHoraAcao, atendimento?.ObservacaoConclusao ?? evento.Observacao)
                };
                // COM-07
                if (atendimento != null && Lancamento(atendimento.CadastradoPorColaboradorId,
                        nomes.GetValueOrDefault(atendimento.CadastradoPorColaboradorId), atendimento.DataCadastro) is { } lancamento)
                    linhas.Insert(0, lancamento);

                yield return new ItemDoRelatorio
                {
                    EhTarefa = false,
                    Id = evento.AtendimentoId,
                    ClienteNome = NomeDoCliente(evento.ClienteNome, evento.ClienteNomeFantasia, dados.UsarNomeFantasia),
                    ProjetoTitulo = SemNome,
                    Titulo = evento.AtendimentoTitulo,
                    Descricao = string.IsNullOrEmpty(atendimento?.Descricao) ? null : atendimento.Descricao,
                    Desenvolvedor = concluidoPor,
                    Linhas = linhas,
                    DuracaoAgendadaMin = DuracaoAgendada(atendimento)
                };
            }
        }

        /// <summary>COM-21: atendimento não tem cronômetro; vale do início ao fim marcados. Sem fim, zero.</summary>
        private static int DuracaoAgendada(Atendimento? atendimento)
        {
            if (atendimento?.DataHoraFim is not { } fim) return 0;
            var minutos = (fim - atendimento.DataHoraInicio).TotalMinutes;
            return minutos > 0 ? (int)Math.Round(minutos, MidpointRounding.AwayFromZero) : 0;
        }
    }
}
