using System.Text.Json.Nodes;
using API.Regras;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>Históricos usados na função pura e na API, para as duas conferirem o mesmo (ETP-21, issue #71).</summary>
    internal static class HistoricosDeQuemElaborou
    {
        /// <summary>
        /// "teste": Ana elaborou, Beto testa. "voltou": Ana elaborou, voltou do teste e Caio elaborou por último.
        /// "elaborando": voltou para a elaboração e está nela. "semElaboracao": da análise direto ao teste.
        /// </summary>
        public static JsonObject Dado() => JsonNode.Parse("""
            { "tarefas": {
                "teste": { "etapa": "aprovacao", "responsavel": "beto", "historico": [
                  { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "I", "colaborador": "ana", "etapa": "elaboracao", "dataHora": "2026-11-02T10:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" } ] },
                "voltou": { "etapa": "aprovacao", "responsavel": "beto", "historico": [
                  { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-04T09:00:00" },
                  { "tipo": "E", "colaborador": "beto", "etapa": "elaboracao", "dataHora": "2026-11-04T09:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-05T09:00:00" },
                  { "tipo": "E", "colaborador": "caio", "etapa": "aprovacao", "dataHora": "2026-11-05T09:00:00" } ] },
                "elaborando": { "etapa": "elaboracao", "responsavel": "caio", "historico": [
                  { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-04T09:00:00" },
                  { "tipo": "E", "colaborador": "beto", "etapa": "elaboracao", "dataHora": "2026-11-04T09:00:00" } ] },
                "semElaboracao": { "etapa": "aprovacao", "responsavel": "beto", "historico": [
                  { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-02T09:00:00" },
                  { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                  { "tipo": "E", "colaborador": "caio", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" } ] } } }
            """)!.AsObject();

        public static readonly Dictionary<string, string?> Esperado = new()
        {
            ["teste"] = "ana", ["voltou"] = "caio", ["elaborando"] = null, ["semElaboracao"] = null
        };
    }

    /// <summary>Quem elaborou, sem banco.</summary>
    public class QuemElaborouTestes
    {
        [Fact(DisplayName = "ETP-21, COM-10 · M01-114 · vale a última elaboração; sem passar por ela, ou ainda nela, não há ninguém")]
        public void QuemElaborouPeloHistorico()
        {
            var efetivo = MontadorDeCadastro.JuntarCadastro(HistoricosDeQuemElaborou.Dado());
            var cadastro = ExecutorDaComissao.CadastroSemBanco(efetivo);
            // Todos os eventos de todas as tarefas.
            var recorte = new JsonObject { ["tarefas"] = new JsonObject(HistoricosDeQuemElaborou.Esperado.Keys.Select(chave =>
                KeyValuePair.Create<string, JsonNode?>(chave, new JsonObject { ["eventos"] = int.MaxValue }))) };
            var dados = ExecutorDaComissao.Dados(efetivo, cadastro, recorte, usarNomeFantasia: false);
            var eventos = dados.Eventos.ToLookup(e => e.TarefaId);

            foreach (var (tarefa, esperado) in HistoricosDeQuemElaborou.Esperado)
                Assert.Equal((tarefa, esperado), (tarefa, cadastro.ChaveDoColaborador(
                    MontagemDeItens.QuemElaborou(eventos[cadastro.Tarefas[tarefa]])?.ColaboradorId)));
        }

        [Fact(DisplayName = "ETP-21, COM-10 · M01-114 · nos casos da Comissão, é a mesma pessoa que o relatório credita")]
        public void MesmaPessoaDaComissao()
        {
            var comparadas = 0;
            foreach (var caso in Casos.Carregar().Where(c => c.Acao == ExecutorDoBackend.GerarComissao))
            {
                var (dados, _) = ExecutorDaComissao.EntradaSemBanco(caso);
                var itens = MontagemDeItens.MontarTodasAsTarefas(dados).ToDictionary(i => i.Id);
                foreach (var daTarefa in dados.Eventos.GroupBy(e => e.TarefaId))
                {
                    if (MontagemDeItens.QuemElaborou(daTarefa) is not { } elaborou) continue;
                    Assert.True(elaborou == itens[daTarefa.Key].Desenvolvedor, $"{caso.Nome}: tarefa {daTarefa.Key}");
                    comparadas++;
                }
            }
            Assert.True(comparadas > 0);
        }
    }

    /// <summary>Quem elaborou, pela API do Kanban. Precisa do Docker (ou de ASMTASKS_TESTES_SQL).</summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class QuemElaborouNoKanbanTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        [Fact(DisplayName = "ETP-21 · M01-114 · o Kanban devolve quem elaborou cada tarefa")]
        public async Task PelaApi()
        {
            var cadastro = await MontarAsync(HistoricosDeQuemElaborou.Dado());
            var texto = await ClientePara(cadastro, "adm").GetStringAsync("/api/projetos/kanban", TestContext.Current.CancellationToken);
            var tarefas = JsonNode.Parse(texto)!.AsArray().ToDictionary(t => cadastro.ChaveDaTarefa(t!["id"]!.GetValue<int>())!, t => t!);

            foreach (var (tarefa, esperado) in HistoricosDeQuemElaborou.Esperado)
            {
                Assert.Equal((tarefa, esperado), (tarefa, cadastro.ChaveDoColaborador(tarefas[tarefa]["elaboradoPorId"]?.GetValue<int>())));
                Assert.Equal(esperado == null ? null : cadastro.Colaborador(esperado).Nome, tarefas[tarefa]["elaboradoPorNome"]?.GetValue<string>());
            }
        }
    }
}
