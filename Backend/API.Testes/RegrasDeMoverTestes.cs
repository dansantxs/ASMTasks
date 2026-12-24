using System.Text.Json.Nodes;
using API.Regras;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Os casos de `mover` e de `trocarResponsavel` direto em RegrasDeMover (Mover e Trocar), sem banco (ADR 0003, item 6): dão
    /// resposta onde não há Docker. O teste que vale para o cenário continua sendo o da API
    /// (CasosDoKanbanTestes), que confere também o SQL, a transação e o código HTTP de verdade.
    /// </summary>
    public class RegrasDeMoverTestes
    {
        /// <summary>O que a função decide; `projeto` e `historicoDoProjeto` (ETP-13) são do banco.</summary>
        private static readonly string[] _partes = ["erro", "codigo", "tarefa", "historico"];

        public static IEnumerable<TheoryDataRow<string>> CasosDeUmaTarefa() =>
            Casos.Carregar()
                .Where(c => c.Acao is ExecutorDoBackend.Mover or ExecutorDoBackend.TrocarResponsavel && c.Entao.Any(p => _partes.Contains(p.Key)))
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        [Theory]
        [MemberData(nameof(CasosDeUmaTarefa))]
        public void CasoDeUmaTarefa(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var obtido = Executar(caso);

            var esperado = new JsonObject();
            foreach (var parte in _partes.Where(caso.Entao.ContainsKey))
                esperado[parte] = caso.Entao[parte]?.DeepClone();

            var diferencas = Conferencia.Diferencas(esperado, obtido);
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        public static IEnumerable<TheoryDataRow<string, string>> BarradasPeloQuadro() => BarradasNoQuadro.Linhas(" (função pura)");

        [Theory]
        [MemberData(nameof(BarradasPeloQuadro))]
        public void OServidorRecusaOQueOQuadroBarra(string arquivo, string tarefa)
        {
            var pedido = BarradasNoQuadro.PedidoDireto(Casos.Ler(arquivo), tarefa);
            BarradasNoQuadro.ConferirRecusa(pedido, tarefa, Executar(pedido));
        }

        [Fact(DisplayName = "M03-54 · os casos do quadro com tarefa barrada que a spec lista estão entre os conferidos")]
        public void CasosBarradosDaSpec()
        {
            var conferidos = Casos.Carregar().SelectMany(c => BarradasNoQuadro.Do(c).Select(t => $"{c.Cenario} {t}")).ToHashSet();
            // Os seis da spec e os outros três que existem hoje, com as tarefas barradas de cada um.
            string[] conhecidos = ["M01-59 t1", "M01-60 t1", "M01-81 t3", "M02-37 t1", "M02-38 t2", "M02-48 t1",
                "M01-03 t1", "M02-42 t1", "M02-42 t2", "M02-51 t1"];
            Assert.Empty(conhecidos.Except(conferidos));
        }

        public static IEnumerable<TheoryDataRow<string>> CasosDeLoteComRecusa() =>
            Casos.Carregar()
                .Where(c => (c.Entao["servidor"] as JsonObject)?.ContainsKey("recusas") == true)
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        /// <summary>O lote com o quadro desatualizado: as mensagens que o servidor dá, que o frontend usa no aviso.</summary>
        [Theory]
        [MemberData(nameof(CasosDeLoteComRecusa))]
        public void RecusasDoLote(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var atual = caso.ComQuando((JsonObject)caso.Quando.DeepClone());
            foreach (var antes in caso.Antes)
            {
                var obtido = Executar(atual.ComQuando((JsonObject)antes.DeepClone()));
                Assert.Null(obtido["erro"]);
                var tarefa = (JsonObject)atual.Dado["tarefas"]![Texto(antes, "tarefa")!]!;
                foreach (var (campo, valor) in (JsonObject)obtido["tarefa"]!) tarefa[campo] = valor?.DeepClone();
            }

            var recusas = new JsonObject();
            foreach (var enviada in caso.Entao["enviadas"]!.AsArray().OfType<JsonObject>())
            {
                var pedido = new JsonObject
                {
                    ["acao"] = caso.Acao == ExecutorDoBackend.MoverVarias ? ExecutorDoBackend.Mover : ExecutorDoBackend.TrocarResponsavel,
                    ["por"] = Texto(caso.Quando, "por"),
                    ["tarefa"] = Texto(enviada, "tarefa"),
                    ["para"] = Texto(caso.Quando, "para"),
                    ["responsavel"] = Texto(enviada, "responsavel")
                };
                if (Executar(atual.ComQuando(pedido))["erro"] is { } erro)
                    recusas[Texto(enviada, "tarefa")!] = erro.DeepClone();
            }

            var esperadas = caso.Entao["servidor"]!["recusas"];
            Assert.True(JsonNode.DeepEquals(esperadas, recusas), $"{caso.Nome}\nesperado: {esperadas?.ToJsonString()}\nobtido: {recusas.ToJsonString()}");
        }

        // Linhas da tabela da D5 que os casos não cobrem.

        private const int Ana = 100, Caio = 101;
        private const int Elaboracao = 2, Aprovacao = 3;

        [Fact(DisplayName = "ETP-07 · M03-42 · quem já estava no teste fora do Suporte pede a mesma etapa com o mesmo responsável e é aceito")]
        public void MesmaEtapaEMesmoResponsavelNoTesteNaoSaoConferidos()
        {
            // Fora do Suporte, e do Suporte mas inativo: nenhum dos dois poderia ser escolhido agora.
            foreach (var escolhido in new[] { new ColaboradorEscolhido(true, "Desenvolvimento"), new ColaboradorEscolhido(false, "Suporte") })
            {
                var decisao = RegrasDeMover.Mover(new TarefaAtual(Aprovacao, Caio, false),
                    new PedidoDeMover(Aprovacao, true, Caio, escolhido), new QuemPede(Caio, false));

                Assert.Null(decisao.Recusa);
                Assert.Equal(Caio, decisao.ResponsavelId);
                Assert.False(decisao.EtapaMudou);
                Assert.Empty(decisao.Eventos);
            }
        }

        [Fact(DisplayName = "ETP-15, ETP-03 · M03-27 · devolver ao Atendimento a tarefa de outra pessoa é recusado pela regra do Atendimento")]
        public void AtendimentoEConferidoAntesDoResponsavel()
        {
            var decisao = RegrasDeMover.Mover(new TarefaAtual(Elaboracao, Ana, false),
                new PedidoDeMover(null, false, null, null), new QuemPede(Caio, false));

            Assert.Equal(new Recusa(MotivoDaRecusa.SemPermissao, RegrasDeMover.SoAdministradorDevolveAoAtendimento), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        [Fact(DisplayName = "ETP-16 · M01-83 · ao mover, a tarefa que não existe é recusada como não encontrada antes de qualquer regra")]
        public void TarefaQueNaoExiste()
        {
            var decisao = RegrasDeMover.Mover(null,
                new PedidoDeMover(Aprovacao, true, Caio, null), new QuemPede(Caio, false));

            Assert.Equal(new Recusa(MotivoDaRecusa.NaoEncontrada, RegrasDeMover.TarefaNaoEncontrada), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        [Fact(DisplayName = "ETP-19 · M02-56 · ao trocar o responsável, a tarefa que não existe é recusada como não encontrada antes de qualquer regra")]
        public void TrocaEmTarefaQueNaoExiste()
        {
            var decisao = RegrasDeMover.Trocar(null, new PedidoDeTrocar(false, Caio, null), new QuemPede(Caio, false));

            Assert.Equal(new Recusa(MotivoDaRecusa.NaoEncontrada, RegrasDeMover.TarefaNaoEncontrada), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        [Theory(DisplayName = "ETP-07 · M03-48 · a troca no teste recusa inativo do Suporte, quem não existe e quem é de outro setor, também para o administrador")]
        [InlineData(false, "Suporte", false)]
        [InlineData(null, null, false)]
        [InlineData(false, "Suporte", true)]
        [InlineData(null, null, true)]
        [InlineData(true, "Desenvolvimento", true)]
        public void TrocaNoTesteExigeSuporteAtivo(bool? ativo, string? setor, bool administrador)
        {
            var escolhido = ativo is { } a ? new ColaboradorEscolhido(a, setor!) : null;

            var decisao = RegrasDeMover.Trocar(new TarefaAtual(Aprovacao, Ana, true),
                new PedidoDeTrocar(true, Caio, escolhido), new QuemPede(Ana, administrador));

            Assert.Equal(new Recusa(MotivoDaRecusa.EscolhaInvalida, RegrasDeMover.TesteSoComSuporte), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        [Fact(DisplayName = "ETP-17, ETP-04 · M03-52 · trocar para o mesmo responsável numa tarefa do Atendimento (dado antigo) não é recusado nem grava")]
        public void MesmoResponsavelNoAtendimentoNaoEConferido()
        {
            var decisao = RegrasDeMover.Trocar(new TarefaAtual(null, Caio, false),
                new PedidoDeTrocar(false, Caio, new ColaboradorEscolhido(true, "Desenvolvimento")), new QuemPede(Caio, false));

            Assert.Null(decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        [Fact(DisplayName = "ETP-03, ETP-04 · M03-46 · na troca, a permissão é conferida antes do responsável escolhido")]
        public void PermissaoDaTrocaEConferidaAntesDaEscolha()
        {
            var decisao = RegrasDeMover.Trocar(new TarefaAtual(null, Ana, false),
                new PedidoDeTrocar(false, Caio, new ColaboradorEscolhido(true, "Desenvolvimento")), new QuemPede(Caio, false));

            Assert.Equal(new Recusa(MotivoDaRecusa.SemPermissao, RegrasDeMover.SoResponsavelOuAdministradorTroca), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        /// <summary>Monta a entrada da função com o `dado` do caso e escreve o resultado com as chaves dele.</summary>
        private static JsonObject Executar(Caso caso)
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(caso.Dado);
            var colaboradores = (JsonObject)efetivo["colaboradores"]!;
            var etapas = (JsonObject)efetivo["etapas"]!;
            // Ids diferentes nas duas seções, para uma troca entre elas aparecer.
            var idsDosColaboradores = Ids(colaboradores, 100);
            var idsDasEtapas = Ids(etapas, 1);

            var quando = caso.Quando;
            var por = Texto(quando, "por")!;
            var gravada = (JsonObject)efetivo["tarefas"]![Texto(quando, "tarefa")!]!;
            var tarefa = new TarefaAtual(
                Id(idsDasEtapas, Texto(gravada, "etapa")),
                Id(idsDosColaboradores, Texto(gravada, "responsavel")),
                gravada["cronometroAberto"]?.GetValue<bool>() ?? false);

            var responsavel = Texto(quando.ContainsKey("responsavel") ? quando : gravada, "responsavel");
            var inexistente = responsavel == ExecutorDoBackend.ColaboradorInexistente;
            var responsavelId = inexistente ? ExecutorDoBackend.IdInexistente : Id(idsDosColaboradores, responsavel);
            var cadastrado = responsavel == null || inexistente ? null : (JsonObject)colaboradores[responsavel]!;
            var escolhido = cadastrado == null
                ? null
                : new ColaboradorEscolhido(
                    cadastrado["ativo"]?.GetValue<bool>() ?? true,
                    efetivo["setores"]![Texto(cadastrado, "setor")!]!["nome"]!.GetValue<string>());
            var quem = new QuemPede(idsDosColaboradores[por], colaboradores[por]!["administrador"]?.GetValue<bool>() ?? false);
            bool EhTeste(string? etapa) => etapa != null && (etapas[etapa]!["teste"]?.GetValue<bool>() ?? false);

            Recusa? recusa;
            IReadOnlyList<EventoDeMover> eventos;
            TarefaAtual depois;
            if (caso.Acao == ExecutorDoBackend.Mover)
            {
                var para = Texto(quando, "para");
                var decisao = RegrasDeMover.Mover(tarefa, new PedidoDeMover(Id(idsDasEtapas, para), EhTeste(para), responsavelId, escolhido), quem);
                (recusa, eventos) = (decisao.Recusa, decisao.Eventos);
                // Mover sempre fecha o cronômetro (ProjetosDAO.AtualizarEtapaTarefaAsync).
                depois = recusa == null ? new TarefaAtual(Id(idsDasEtapas, para), decisao.ResponsavelId, false) : tarefa;
            }
            else
            {
                var decisao = RegrasDeMover.Trocar(tarefa, new PedidoDeTrocar(EhTeste(Texto(gravada, "etapa")), responsavelId, escolhido), quem);
                (recusa, eventos) = (decisao.Recusa, decisao.Eventos);
                // Sem eventos o controller não grava nada; com eles, a troca fecha o cronômetro.
                depois = eventos.Count > 0 ? new TarefaAtual(tarefa.EtapaId, responsavelId, false) : tarefa;
            }

            return new JsonObject
            {
                ["erro"] = recusa?.Mensagem,
                ["codigo"] = recusa?.Motivo switch
                {
                    null => 204,
                    MotivoDaRecusa.NaoEncontrada => 404,
                    MotivoDaRecusa.SemPermissao => 403,
                    _ => 400
                },
                ["tarefa"] = new JsonObject
                {
                    ["etapa"] = Chave(idsDasEtapas, depois.EtapaId),
                    ["responsavel"] = Chave(idsDosColaboradores, depois.ResponsavelId),
                    ["cronometroAberto"] = depois.CronometroAberto
                },
                ["historico"] = new JsonArray(eventos.Select(e => (JsonNode)new JsonObject
                {
                    ["tipo"] = e.Tipo.ToString(),
                    ["colaborador"] = Chave(idsDosColaboradores, e.ColaboradorId),
                    ["etapa"] = Chave(idsDasEtapas, e.EtapaId),
                    ["observacao"] = e.Observacao,
                    ["realizadoPor"] = por
                }).ToArray())
            };
        }

        private static Dictionary<string, int> Ids(JsonObject secao, int primeiro) =>
            secao.Select((p, i) => (p.Key, Id: primeiro + i)).ToDictionary(p => p.Key, p => p.Id);

        private static int? Id(Dictionary<string, int> ids, string? chave) => chave == null ? null : ids[chave];

        private static string? Chave(Dictionary<string, int> ids, int? id) =>
            id == null ? null : ids.First(p => p.Value == id).Key;

        private static string? Texto(JsonObject item, string campo) => item[campo]?.GetValue<string>();
    }
}
