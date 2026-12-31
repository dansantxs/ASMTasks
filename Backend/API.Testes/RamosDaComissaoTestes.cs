using System.Text.Json.Nodes;
using API.DTOs.Projetos;
using API.DTOs.Relatorios;
using API.Models;
using API.Regras;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// Ramos da tradução da Comissão que os casos de Testes/casos/comissao não alcançam (M03-01: o mesmo resultado
    /// da tela). Cada linha tem o `dado`, o `quando` e o `entao` no formato dos casos e roda na função pura, pelo
    /// mesmo executor. Novembro de 2026; sem banco.
    /// </summary>
    public class RamosDaComissaoTestes
    {
        public static IEnumerable<TheoryDataRow<string, string, string>> Ramos()
        {
            yield return Ramo("COM-10 · M03-01 · a linha da elaboração leva o nome que a etapa tem, qualquer que seja",
                """
                { "etapas": { "elaboracao": { "nome": "EM ELABORAÇÃO" } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "caio", "etapa": "elaboracao", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "ana", "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Análise" }, { "etapa": "EM ELABORAÇÃO" }, { "etapa": "Concluído" } ] } } }
                """);

            yield return Ramo("COM-11 · M03-01 · a linha deduzida usa o nome que a elaboração tem no cadastro",
                """
                { "etapas": { "elaboracao": { "nome": "Desenvolvimento" } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "colaborador": "caio", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "caio", "linhas": [
                    { "etapa": "Atendimento", "colaborador": "adm" }, { "etapa": "Análise", "colaborador": "caio" },
                    { "etapa": "Desenvolvimento", "colaborador": "caio", "data": "2026-11-01T09:00:00",
                      "observacao": "Sem passagem pela elaboração — creditado pela etapa Análise" },
                    { "etapa": "Concluído", "colaborador": "beto" } ] } } }
                """);

            yield return Ramo("COM-11 · M03-01 · sem nenhuma etapa marcada como de elaboração a linha deduzida se chama Elaboração",
                """
                { "etapas": { "elaboracao": { "nome": "Programação", "elaboracao": false } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "ana", "etapa": "aprovacao", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "beto", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "beto", "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Elaboração", "colaborador": "beto" },
                    { "etapa": "Programação", "colaborador": "ana" }, { "etapa": "Aprovação" }, { "etapa": "Concluído" } ] } } }
                """);

            yield return Ramo("COM-11 · M03-01 · a linha deduzida vem antes da final mesmo com a mesma ordem e a mesma data",
                """
                { "etapas": { "elaboracao": { "ordem": 4 } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "beto", "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Elaboração" }, { "etapa": "Concluído" } ] } } }
                """);

            yield return Ramo("COM-11 · M03-09 · a volta ao Atendimento com responsável não dá crédito, e a linha dela continua no item",
                """
                { "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "analise", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "caio", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "caio", "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Análise", "colaborador": "caio" },
                    { "etapa": "Elaboração", "colaborador": "caio", "observacao": "Sem passagem pela elaboração — creditado pela etapa Análise" },
                    { "etapa": "Concluído", "colaborador": "beto" }, { "etapa": "—", "colaborador": "bia" } ] } } }
                """);

            // Passo 2 de COM-11 (a passagem mais recente, mesmo que final): a final sem responsável não vira
            // passagem, e a volta ao Atendimento, mais recente, também não pode ser escolhida.
            yield return Ramo("COM-11 · M03-09 · no segundo passo a volta ao Atendimento, mais recente, é pulada",
                """
                { "tarefas": { "t1": { "historico": [
                    { "tipo": "E", "etapa": "concluido", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "caio", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "colaborador": "caio", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "A", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "caio", "linhas": [
                    { "etapa": "Atendimento" },
                    { "etapa": "Elaboração", "colaborador": "caio", "observacao": "Sem passagem pela elaboração — creditado pela etapa Concluído" },
                    { "etapa": "Concluído", "colaborador": "caio" }, { "etapa": "—", "colaborador": "bia" } ] } } }
                """);

            yield return Ramo("COM-05, COM-11 · M03-09 · a tarefa em que só o Atendimento teve responsável sai do relatório",
                """
                { "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "A", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{}""",
                """{ "entram": [], "secoes": [], "resumo": { "linhas": [], "total": { "total": 0, "minutos": 0 } } }""");

            yield return Ramo("COM-06, COM-08 · M03-01 · o Reservado e a volta ao Atendimento não se fundem por não terem etapa",
                """
                { "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "I", "colaborador": "ana", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "colaborador": "ana", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-04T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "desenvolvedor": "ana", "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Reservado", "colaborador": "ana", "data": "2026-11-01T09:00:00" },
                    { "etapa": "Elaboração", "colaborador": "ana", "data": "2026-11-02T09:00:00" },
                    { "etapa": "Concluído", "colaborador": "beto" }, { "etapa": "—", "colaborador": "bia" } ] } } }
                """);

            yield return Ramo("COM-08 · M03-01 · início sem ninguém atribuído reserva para quem fez a passagem",
                """
                { "tarefas": { "t1": { "historico": [
                    { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "I", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-03T09:00:00" },
                    { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": { "t1": { "linhas": [
                    { "etapa": "Atendimento" }, { "etapa": "Reservado", "colaborador": "ana" }, { "etapa": "Elaboração", "colaborador": "ana" },
                    { "etapa": "Concluído" } ] } } }
                """);

            yield return Ramo("COM-03 · M03-01 · sem etapa final no cadastro entra toda tarefa com movimento",
                """
                { "etapas": { "concluido": { "final": false } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" } ] } } }
                """,
                """{}""",
                """{ "entram": ["t1"], "itens": { "t1": { "desenvolvedor": "ana" } } }""");

            yield return Ramo("COM-14, COM-15 · M03-01 · sem etapa de teste no cadastro o tipo Aprovação sai vazio",
                """
                { "etapas": { "aprovacao": { "teste": false } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "aprovacao", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{ "tipo": "teste" }""",
                """{ "entram": [], "secoes": [], "resumo": { "linhas": [], "total": { "total": 0, "minutos": 0 } } }""");

            yield return Ramo("COM-14 · M03-01 · com duas etapas de teste o aprovador é o da última passagem",
                """
                { "etapas": { "homologacao": { "nome": "Homologação", "ordem": 3, "teste": true } },
                  "tarefas": { "t1": { "historico": [
                    { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "E", "etapa": "aprovacao", "dataHora": "2026-11-01T09:00:00" },
                    { "tipo": "A", "colaborador": "bia", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "beto", "etapa": "homologacao", "dataHora": "2026-11-02T09:00:00" },
                    { "tipo": "E", "colaborador": "bia", "etapa": "concluido", "dataHora": "2026-11-03T09:00:00" } ] } } }
                """,
                """{ "tipo": "teste" }""",
                """{ "itens": { "t1": { "aprovador": "bia" } } }""");

            yield return Ramo("COM-12 · M03-01 · quem concluiu no cadastro vale mais que quem disparou o evento",
                """
                { "atendimentos": { "a1": { "colaboradores": ["ana"], "inicio": "2026-11-10T09:00:00", "status": "R",
                    "concluidoPor": "bia", "dataHoraConclusao": "2026-11-12T10:00:00", "observacaoConclusao": "atual",
                    "historico": [{ "tipo": "C", "colaborador": "caio", "dataHora": "2026-11-10T10:00:00", "observacao": "do evento" }] },
                  "a2": { "colaboradores": ["ana"], "inicio": "2026-11-11T09:00:00", "status": "R",
                    "historico": [{ "tipo": "C", "colaborador": "caio", "dataHora": "2026-11-11T10:00:00", "observacao": "do evento" }] } } }
                """,
                """{}""",
                """
                { "itens": {
                    "a1": { "desenvolvedor": "bia", "linhas": [ { "etapa": "Atendimento" },
                      { "colaborador": "bia", "data": "2026-11-12T10:00:00", "observacao": "atual" } ] },
                    "a2": { "desenvolvedor": "caio", "linhas": [ { "etapa": "Atendimento" },
                      { "colaborador": "caio", "data": "2026-11-11T10:00:00", "observacao": "do evento" } ] } } }
                """);

            yield return Ramo("COM-04 · M03-01 · o atendimento concluído duas vezes aparece uma vez só",
                """
                { "atendimentos": { "a1": { "colaboradores": ["ana"], "inicio": "2026-11-10T09:00:00", "status": "R", "concluidoPor": "ana",
                    "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" },
                                  { "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-11T10:00:00" }] } } }
                """,
                """{}""",
                """{ "entram": ["a1"], "secoes": [ { "colaborador": "ana", "itens": ["a1"] } ], "resumo": { "total": { "total": 1 } } }""");

            yield return Ramo("COM-19 · M03-01 · a outra chave desempata os itens no mesmo sentido",
                """
                { "clientes": { "alfa": { "nome": "Alfa" }, "beta": { "nome": "Beta" } },
                  "projetos": { "pa": { "cliente": "alfa" }, "pb": { "cliente": "beta" } },
                  "tarefas": {
                    "t1": { "projeto": "pa", "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] },
                    "t2": { "projeto": "pa", "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-05T09:00:00" } ] },
                    "t3": { "projeto": "pb", "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-05T09:00:00" } ] } } }
                """,
                """{ "variacoes": [ { "direcao": "desc" }, { "ordem": "data" }, { "ordem": "data", "direcao": "desc" } ] }""",
                """
                { "secoes": [ { "itens": ["t1", "t2", "t3"] } ],
                  "variacoes": [ { "secoes": [ { "itens": ["t3", "t2", "t1"] } ] },
                                 { "secoes": [ { "itens": ["t1", "t2", "t3"] } ] },
                                 { "secoes": [ { "itens": ["t3", "t2", "t1"] } ] } ] }
                """);

            yield return Ramo("COM-19 · M03-01 · a data de conclusão é a passagem mais recente, e não a última linha",
                """
                { "tarefas": {
                    "t1": { "historico": [
                      { "tipo": "A", "colaborador": "beto", "dataHora": "2026-11-03T09:00:00" },
                      { "tipo": "E", "etapa": "aprovacao", "dataHora": "2026-11-03T09:00:00" },
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-20T09:00:00" },
                      { "tipo": "E", "colaborador": "beto", "etapa": "elaboracao", "dataHora": "2026-11-20T09:00:00" },
                      { "tipo": "A", "dataHora": "2026-11-21T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-21T09:00:00" } ] },
                    "t2": { "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-10T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-10T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-10T09:00:00" } ] } } }
                """,
                """{ "ordem": "data" }""",
                """{ "secoes": [ { "colaborador": "ana", "itens": ["t2", "t1"] } ] }""");

            yield return Ramo("COM-20 · M03-01 · homônimos têm cada um a própria seção e a própria linha do Resumo",
                """
                { "colaboradores": { "ana2": { "nome": "Ana", "setor": "desenvolvimento" } },
                  "tarefas": {
                    "t1": { "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] },
                    "t2": { "historico": [
                      { "tipo": "A", "colaborador": "ana2", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana2", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "entram": ["t1", "t2"], "itens": { "t1": { "desenvolvedor": "ana" }, "t2": { "desenvolvedor": "ana2" } },
                  "resumo": { "linhas": [ { "total": 1 }, { "total": 1 } ] } }
                """);

            yield return Ramo("COM-09 · M03-01 · o previsto em dias, horas, minutos ou sem unidade e o realizado na linha de tempos",
                """
                { "tarefas": {
                    "t1": { "tempoExecucao": { "valor": 1, "unidade": "D" }, "tempoTeste": { "valor": 45, "unidade": "M" }, "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] },
                    "t2": { "tempoExecucao": { "valor": 30, "unidade": "H" }, "tempoTeste": { "valor": 2, "unidade": null }, "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] } } }
                """,
                """{}""",
                """
                { "itens": {
                    "t1": { "previsto": { "execucao": 1440, "teste": 45 }, "tempos": "Execução: prev. 1d · Teste: prev. 45min" },
                    "t2": { "previsto": { "execucao": 1800, "teste": 120 }, "tempos": "Execução: prev. 1d 6h · Teste: prev. 2h" } } }
                """);

            yield return Ramo("COM-21 · M03-01 · a duração agendada arredonda como a tela e nunca é negativa",
                """
                { "atendimentos": {
                    "a1": { "inicio": "2026-11-10T09:00:00", "fim": "2026-11-10T09:01:30", "status": "R", "concluidoPor": "ana",
                      "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] },
                    "a2": { "inicio": "2026-11-10T09:00:00", "fim": "2026-11-10T09:02:30", "status": "R", "concluidoPor": "ana",
                      "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] },
                    "a3": { "inicio": "2026-11-10T09:00:00", "fim": "2026-11-10T08:00:00", "status": "R", "concluidoPor": "ana",
                      "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] } } }
                """,
                """{}""",
                """
                { "itens": { "a1": { "duracaoAgendada": 2 }, "a2": { "duracaoAgendada": 3 }, "a3": { "duracaoAgendada": 0 } },
                  "resumo": { "total": { "total": 3, "minutos": 5 } } }
                """);

            yield return Ramo("COM-07, COM-19 · M03-01 · cliente sem nome fantasia preenchido aparece pela razão social",
                """
                { "clientes": { "cliente": { "nomeFantasia": "" }, "com": { "nome": "Zeta Ltda", "nomeFantasia": "Zetinha" } },
                  "tarefas": { "t1": { "historico": [
                      { "tipo": "A", "colaborador": "ana", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "etapa": "elaboracao", "dataHora": "2026-11-01T09:00:00" },
                      { "tipo": "E", "colaborador": "ana", "etapa": "concluido", "dataHora": "2026-11-04T09:00:00" } ] } },
                  "atendimentos": { "a1": { "cliente": "com", "inicio": "2026-11-10T09:00:00", "status": "R", "concluidoPor": "ana",
                      "historico": [{ "tipo": "C", "colaborador": "ana", "dataHora": "2026-11-10T10:00:00" }] } } }
                """,
                """{ "exibicaoNomeCliente": "nomeFantasia" }""",
                """{ "itens": { "t1": { "cliente": "Cliente de Teste" }, "a1": { "cliente": "Zetinha" } } }""");
        }

        private static TheoryDataRow<string, string, string> Ramo(string nome, string dado, string quando, string entao) =>
            new(dado, quando, entao) { TestDisplayName = nome };

        [Theory]
        [MemberData(nameof(Ramos))]
        public async Task RamoDaTraducao(string dado, string quando, string entao)
        {
            var pedido = JsonNode.Parse(quando)!.AsObject();
            pedido["acao"] = ExecutorDoBackend.GerarComissao;
            pedido["periodo"] = JsonNode.Parse("""{ "inicio": "2026-11-01", "fim": "2026-11-30" }""");
            var caso = new Caso("comissao", "ramo", new JsonObject { ["dado"] = JsonNode.Parse(dado), ["quando"] = pedido });

            var obtido = await ExecutorDaComissao.NaFuncaoPuraAsync(caso);

            var esperado = JsonNode.Parse(entao)!;
            var diferencas = Conferencia.Diferencas(esperado, obtido).Concat(ExecutorDaComissao.CamposDesconhecidos(esperado, obtido)).ToList();
            Assert.True(diferencas.Count == 0, $"{string.Join("\n", diferencas)}\nobtido: {obtido.ToJsonString()}");
        }

        // Campos da resposta que os casos não olham (o executor não os traz), e que a tela exibe e exporta (M03-05).

        [Fact(DisplayName = "COM-07, COM-09, COM-19 · M03-01 · a resposta traz nomes, projeto, título, descrição e data de conclusão")]
        public void CamposDeExibicao()
        {
            var dia = new DateTime(2026, 11, 10, 10, 0, 0);
            TarefaHistoricoRelatorioResponse Evento(int id, char tipo, int? etapaId, string? etapa) => new()
            {
                Id = id, TarefaId = 7, Tipo = tipo, EtapaId = etapaId, EtapaNome = etapa, EhEtapaElaboracao = etapaId == 1,
                ColaboradorId = tipo == 'A' || etapaId == 2 ? 100 : null,
                ColaboradorNome = tipo == 'A' || etapaId == 2 ? "Ana" : null,
                TarefaTitulo = "Tela nova", TarefaDescricao = "detalhe", ProjetoTitulo = "Portal", ClienteNome = "Alfa",
                // Sem data de cadastro e com nome: a linha do lançamento aparece sem data; etapa 9 saiu do cadastro.
                CadastradoPorColaboradorId = 101, CadastradoPorNome = "Bia", DataHoraAcao = dia.AddMinutes(id)
            };
            var dados = new DadosDoRelatorio(
                [Evento(4, 'E', 2, "Concluído"), Evento(3, 'E', 9, "Antiga"), Evento(2, 'A', null, null), Evento(1, 'E', 1, "Elaboração")],
                [new AtendimentoHistoricoRelatorioItem
                {
                    Id = 1, AtendimentoId = 3, AtendimentoTitulo = "Ligação", ClienteNome = "Zeta", Tipo = 'C', ColaboradorId = 100,
                    ColaboradorNome = "Ana", DataHoraAcao = dia, AtendimentoStatusAtual = 'R'
                }],
                [new Atendimento { Id = 3, Descricao = "", CadastradoPorColaboradorId = 999, DataHoraInicio = dia, DataCadastro = dia }],
                [new Colaborador { Id = 100, Nome = "Ana" }],
                [new Etapa { Id = 1, Nome = "Elaboração", Ordem = 1, EhEtapaElaboracao = true }, new Etapa { Id = 2, Nome = "Concluído", Ordem = 2, EhEtapaFinal = true }],
                false);

            var relatorio = RelatorioDeComissao.Gerar(dados, new OpcoesDaComissao());

            var secao = Assert.Single(relatorio.Secoes);
            Assert.Equal("Ana", secao.ColaboradorNome);
            Assert.Equal("Ana", Assert.Single(relatorio.Resumo.Linhas).ColaboradorNome);
            var tarefa = secao.Itens.Single(i => i.Tipo == "tarefa");
            Assert.Equal(("Tela nova", "Portal", "detalhe", "Ana"), (tarefa.Titulo, tarefa.ProjetoTitulo, tarefa.Descricao, tarefa.DesenvolvedorNome));
            Assert.Equal(["Atendimento", "Elaboração", "Concluído", "Antiga"], tarefa.Linhas.Select(l => l.EtapaNome));
            Assert.Equal(("Bia", null), (tarefa.Linhas[0].ColaboradorNome, tarefa.Linhas[0].DataHora));
            Assert.Equal(dia.AddMinutes(4), tarefa.DataConclusao);
            var atendimento = secao.Itens.Single(i => i.Tipo == "atendimento");
            Assert.Equal(("Ligação", "—", null, "Ana"), (atendimento.Titulo, atendimento.ProjetoTitulo, atendimento.Descricao, atendimento.DesenvolvedorNome));
            // Quem lançou não está no cadastro: a linha fica "Sem responsável".
            Assert.Equal("Sem responsável", atendimento.Linhas[0].ColaboradorNome);
            Assert.Null(atendimento.Tempos);
        }
    }
}
