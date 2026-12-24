using System.Text.Json.Nodes;
using API.Regras;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Os casos de `mover` direto na função pura RegrasDeMover.Mover, sem banco (ADR 0003, item 6): dão
    /// resposta onde não há Docker. O teste que vale para o cenário continua sendo o da API
    /// (CasosDoKanbanTestes), que confere também o SQL, a transação e o código HTTP de verdade.
    /// </summary>
    public class RegrasDeMoverTestes
    {
        /// <summary>O que a função decide; `projeto` e `historicoDoProjeto` (ETP-13) são do banco.</summary>
        private static readonly string[] _partes = ["erro", "codigo", "tarefa", "historico"];

        public static IEnumerable<TheoryDataRow<string>> CasosDeMover() =>
            Casos.Carregar()
                .Where(c => c.Acao == ExecutorDoBackend.Mover && c.Entao.Any(p => _partes.Contains(p.Key)))
                .Select(c => new TheoryDataRow<string>(c.Arquivo) { TestDisplayName = $"{c.Nome} (função pura)" });

        [Theory]
        [MemberData(nameof(CasosDeMover))]
        public void CasoDeMover(string arquivo)
        {
            var caso = Casos.Ler(arquivo);
            var obtido = Mover(caso);

            var esperado = new JsonObject();
            foreach (var parte in _partes.Where(caso.Entao.ContainsKey))
                esperado[parte] = caso.Entao[parte]?.DeepClone();

            var diferencas = Conferencia.Diferencas(esperado, obtido);
            Assert.True(diferencas.Count == 0,
                $"{caso.Nome}\n{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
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

        [Fact(DisplayName = "M03-44 · tarefa que não existe é recusada como não encontrada antes de qualquer regra")]
        public void TarefaQueNaoExiste()
        {
            var decisao = RegrasDeMover.Mover(null,
                new PedidoDeMover(Aprovacao, true, Caio, null), new QuemPede(Caio, false));

            Assert.Equal(new Recusa(MotivoDaRecusa.NaoEncontrada, RegrasDeMover.TarefaNaoEncontrada), decisao.Recusa);
            Assert.Empty(decisao.Eventos);
        }

        /// <summary>Monta a entrada da função com o `dado` do caso e escreve o resultado com as chaves dele.</summary>
        private static JsonObject Mover(Caso caso)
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

            var para = Texto(quando, "para");
            var responsavel = Texto(quando.ContainsKey("responsavel") ? quando : gravada, "responsavel");
            var inexistente = responsavel == ExecutorDoBackend.ColaboradorInexistente;
            var escolhido = responsavel == null || inexistente ? null : (JsonObject)colaboradores[responsavel]!;
            var pedido = new PedidoDeMover(
                Id(idsDasEtapas, para),
                para != null && (etapas[para]!["teste"]?.GetValue<bool>() ?? false),
                inexistente ? ExecutorDoBackend.IdInexistente : Id(idsDosColaboradores, responsavel),
                escolhido == null
                    ? null
                    : new ColaboradorEscolhido(
                        escolhido["ativo"]?.GetValue<bool>() ?? true,
                        efetivo["setores"]![Texto(escolhido, "setor")!]!["nome"]!.GetValue<string>()));

            var decisao = RegrasDeMover.Mover(tarefa, pedido,
                new QuemPede(idsDosColaboradores[por], colaboradores[por]!["administrador"]?.GetValue<bool>() ?? false));

            var aceito = decisao.Recusa == null;
            return new JsonObject
            {
                ["erro"] = decisao.Recusa?.Mensagem,
                ["codigo"] = decisao.Recusa?.Motivo switch
                {
                    null => 204,
                    MotivoDaRecusa.NaoEncontrada => 404,
                    MotivoDaRecusa.SemPermissao => 403,
                    _ => 400
                },
                ["tarefa"] = new JsonObject
                {
                    ["etapa"] = Chave(idsDasEtapas, aceito ? pedido.EtapaId : tarefa.EtapaId),
                    ["responsavel"] = Chave(idsDosColaboradores, aceito ? decisao.ResponsavelId : tarefa.ResponsavelId),
                    // Mover sempre fecha o cronômetro (ProjetosDAO.AtualizarEtapaTarefaAsync).
                    ["cronometroAberto"] = !aceito && tarefa.CronometroAberto
                },
                ["historico"] = new JsonArray(decisao.Eventos.Select(e => (JsonNode)new JsonObject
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
