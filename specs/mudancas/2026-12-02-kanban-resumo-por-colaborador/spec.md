# Kanban: resumo de tarefas por colaborador e etapa

- **Status:** implementada no marco [M02](../../marcos/M02-kanban-diretor/spec.md) (issue #63, PRs M02b (#67) e M02c (#68)), como ETP-18 de `dominio/etapas-e-fluxo.md`. Aprovada em 2026-12-02. Os critérios de aceite e as decisões daqui viraram cenários e decisões da spec do M02, que é a referência a partir de agora.
- **Pedido por:** diretor, via Daniel, 2026-12-02
- **Branch:** `feat/kanban-resumo-por-colaborador`
- **Versão:** a próxima depois da 1.14.0 (changelog acumulado em `specs/estado.md`)
- **Specs de domínio afetadas:** `dominio/etapas-e-fluxo.md` (regra nova)

## Contexto

Para saber quantas tarefas cada pessoa tem em cada etapa, hoje é preciso filtrar o Kanban por
colaborador, um por vez, e contar os cartões. O diretor quer ver isso de uma vez.

## Comportamento esperado

Um botão "Resumo" no topo do Kanban, ao lado dos filtros, abre um painel com uma tabela: uma
linha por colaborador, uma coluna por etapa e a quantidade de tarefas em cada cruzamento.

Exemplo:

| Colaborador | Análise | Elaboração | Teste | Total |
|---|---|---|---|---|
| Ana | 2 | 5 | — | 7 |
| Bruno | — | 3 | 1 | 4 |
| Sem responsável | 1 | — | — | 1 |
| **Total** | **3** | **8** | **1** | **12** |

## Critérios de aceite

### Tabela

- **CA-1.** As colunas são as etapas, na ordem do quadro (ETP-01), mais uma coluna de total por
  colaborador. Atendimento não entra, porque lá a tarefa não tem responsável (ETP-04); a etapa
  final também não (ver pergunta 2).
- **CA-2.** Uma linha por colaborador com ao menos uma tarefa nas colunas mostradas, em ordem
  alfabética. Quem tem zero em tudo não aparece.
- **CA-3.** Tarefas sem responsável, fora do Atendimento, aparecem numa linha "Sem responsável",
  no fim.
- **CA-4.** A última linha tem o total de cada etapa e o total geral.
- **CA-5.** Cruzamento com zero mostra "—", para os números se destacarem.
- **CA-6.** Na coluna da etapa de elaboração, passando o mouse sobre o número aparece quantas
  dessas tarefas estão Reservadas (ETP-09) e quantas estão em andamento ou pausadas.

### Filtros e navegação

- **CA-7.** O resumo respeita os filtros de cliente e de projeto do quadro, e **ignora** o filtro
  de colaborador, para sempre mostrar todas as pessoas.
- **CA-8.** Clicando no nome de um colaborador, o quadro passa a ser filtrado por ele, e o painel
  fecha.
- **CA-9.** Os números batem com o quadro: filtrando o quadro pelo colaborador, cada coluna tem
  tantos cartões quanto o número dele naquela etapa.
- **CA-10.** O painel abre fechado. O quadro lembra, neste navegador, se a pessoa o deixou aberto.

## Fora de escopo

- Tempo gasto ou horas estimadas por pessoa (ver Relatório de Comissão e Dashboard).
- Exportar o resumo para PDF ou Excel.

## Perguntas em aberto

1. **Quem vê o resumo?** *Recomendação:* todos. O Kanban já deixa qualquer pessoa filtrar por
   outros colaboradores, então o resumo não mostra nada que ela não veja hoje.
2. **A etapa final entra?** Com ela, a tabela soma tudo o que já foi concluído nos projetos ativos,
   e o número cresce sem parar.
   *Recomendação:* não entra, para o resumo mostrar só o que está em aberto, como a "Carga por
   Colaborador" do Início.
3. **Painel acima do quadro ou janela?** *Recomendação:* painel que abre acima do quadro e empurra
   as colunas para baixo. Assim dá para comparar com os cartões sem fechar nada.

## Decisões

- **2026-12-02 (Daniel):** todos veem o resumo (pergunta 1).
- **2026-12-02 (Daniel):** a etapa final não entra; o resumo mostra só o que está em aberto
  (pergunta 2, CA-1).
- **2026-12-02 (Daniel):** painel acima do quadro, que empurra as colunas para baixo (pergunta 3).
