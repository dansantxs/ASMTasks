using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// As listas de tarefas do Início (specs/dominio/inicio.md, issue #14), lidas de GET api/dashboard. Precisam do
    /// Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class ListasDoInicioTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        private async Task<(JsonObject Inicio, CadastroMontado Cadastro)> AbrirAsync(string dado, string consulta = "periodo=mesAtual",
            string exibicao = "razaoSocial")
        {
            var cadastro = await MontarAsync(JsonNode.Parse(dado)!.AsObject());
            var adm = ClientePara(cadastro, "adm");
            await ExecutorDaComissao.GravarExibicaoAsync(adm, exibicao, TestContext.Current.CancellationToken);
            return (await ExecutorDoInicio.LerAsync(adm, consulta, TestContext.Current.CancellationToken), cadastro);
        }

        /// <summary>As tarefas da lista, na ordem em que o Início as mostra.</summary>
        private static string Tarefas(JsonNode? lista, CadastroMontado cadastro) =>
            string.Join(" ", lista!["itens"]!.AsArray().Select(i => cadastro.ChaveDaTarefa(i!["id"]!.GetValue<int>())));

        [Theory(DisplayName = "DSH-01 · M01-119 · a tarefa na etapa final sai dos dois Em Atraso, no número e na lista; fora dela, continua")]
        [InlineData("\"concluido\"", false)]
        [InlineData("\"aprovacao\"", true)]
        [InlineData("\"analise\"", true)]
        [InlineData("null", true)]
        public async Task EmAtraso(string etapa, bool aparece)
        {
            // 5 horas de trabalho dentro do teste, com 1 hora prevista para a execução e 1 para o teste.
            var (inicio, cadastro) = await AbrirAsync($$"""
                { "tarefas": { "t1": { "etapa": {{etapa}}, "responsavel": "ana", "dataCadastro": "2025-11-02T08:00:00",
                    "tempoExecucao": { "valor": 1, "unidade": "H" }, "tempoTeste": { "valor": 1, "unidade": "H" }, "historico": [
                        { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2025-11-03T08:00:00" },
                        { "tipo": "I", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2025-11-03T09:00:00" },
                        { "tipo": "P", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2025-11-03T14:00:00" }] } } }
                """);

            foreach (var indicador in new[] { "execucaoEmAtraso", "testeEmAtraso" })
            {
                var lista = inicio["tarefas"]![indicador]!;
                Assert.Equal((indicador, aparece ? 1 : 0, aparece ? "t1" : ""),
                    (indicador, lista["total"]!.GetValue<int>(), Tarefas(lista, cadastro)));
            }
        }

        [Fact(DisplayName = "DSH-02 · M01-120 · quem só tem tarefa na etapa final aparece sem tarefas, e ninguém está também na carga")]
        public async Task SemTarefas()
        {
            var (inicio, _) = await AbrirAsync("""
                { "projetos": { "encerrado": { "cliente": "cliente", "concluido": true } }, "tarefas": {
                    "deAna": { "etapa": "concluido", "responsavel": "ana" },
                    "deBeto": { "etapa": "concluido", "responsavel": "beto" }, "abertaDeBeto": { "etapa": "analise", "responsavel": "beto" },
                    "deBia": { "etapa": null, "responsavel": "bia" },
                    "deCaio": { "etapa": "analise", "responsavel": "caio", "projeto": "encerrado" } } }
                """);

            static string Nomes(JsonNode? lista) => string.Join(" ", lista!.AsArray().Select(c => c!["nome"]!.GetValue<string>()).Order());
            Assert.Equal("Adm Ana Caio", Nomes(inicio["colaboradores"]!["semTarefasAtribuidas"]));
            Assert.Equal("Beto Bia", Nomes(inicio["tarefas"]!["cargaPorColaborador"]));
        }

        // Pela razão social: Alfa (a3, a1), Beta (b), Zeta (z). Pelo nome fantasia, a Zeta é "Abelha" e vem primeiro; a
        // Beta tem o nome fantasia em branco e fica pela razão social.
        [Theory(DisplayName = "DSH-03 · M01-121 · as listas de tarefas saem pelo nome do cliente mostrado ou pelas mais recentes")]
        [InlineData("&ordem=cliente", "razaoSocial", "a3 a1 b z")]
        [InlineData("&ordem=cliente", "nomeFantasia", "z a3 a1 b")]
        [InlineData("&ordem=etapa", "razaoSocial", "a3 a1 b z")]
        [InlineData("", "razaoSocial", "a3 a1 b z")]
        [InlineData("&ordem=recentes", "razaoSocial", "z a3 b a1")]
        public async Task Ordem(string ordem, string exibicao, string esperada)
        {
            var (inicio, cadastro) = await AbrirAsync("""
                { "clientes": { "alfa": { "nome": "Alfa" }, "beta": { "nome": "Beta", "nomeFantasia": " " }, "zeta": { "nome": "Zeta", "nomeFantasia": "Abelha" } },
                  "projetos": { "pa": { "cliente": "alfa" }, "pb": { "cliente": "beta" }, "pz": { "cliente": "zeta" } },
                  "tarefas": {
                    "a1": { "projeto": "pa", "etapa": "analise", "responsavel": "ana", "dataCadastro": "2025-11-01T08:00:00" },
                    "b": { "projeto": "pb", "etapa": "analise", "responsavel": "ana", "dataCadastro": "2025-11-02T08:00:00" },
                    "a3": { "projeto": "pa", "etapa": "analise", "responsavel": "ana", "dataCadastro": "2025-11-03T08:00:00" },
                    "z": { "projeto": "pz", "etapa": "analise", "responsavel": "ana", "dataCadastro": "2025-11-04T08:00:00" },
                    "outraEtapa": { "projeto": "pa", "etapa": "concluido", "dataCadastro": "2025-11-05T08:00:00" } } }
                """, $"periodo=mesAtual{ordem}", exibicao);

            var tarefas = inicio["tarefas"]!;
            // Por Etapa: as faixas seguem o fluxo, e a ordem vale dentro de cada uma.
            Assert.Equal(["Análise", "Concluído"], tarefas["porEtapa"]!.AsArray().Select(f => f!["etapa"]!.GetValue<string>()));
            Assert.Equal((esperada, esperada, esperada), (Tarefas(tarefas["porEtapa"]![0], cadastro),
                Tarefas(tarefas["porPrioridade"]![0], cadastro), Tarefas(tarefas["cargaPorColaborador"]![0], cadastro)));
        }
    }
}
