# Estado do projeto

Atualizado a cada PR. Versão em produção: **1.14.0**.

## Em revisão

- M02d: troca de responsável em lote, que fecha o M02 (PR #69, ETP-19).

## Marco atual

**M02 — Kanban do diretor** (#63, com #17, #18 e #38): resumo por colaborador e etapa, troca de
responsável em lote e o Kanban sem o filtro de Projeto. Spec e design aprovados (PR #64),
em `specs/marcos/M02-kanban-diretor/`. M02a a M02c mesclados (PRs #66 a #68); M02d (troca em
lote) em revisão, último PR do marco. Conferências de tela pendentes antes do merge.

Concluído: **M01 — Testes automatizados** (#28), PRs #45 a #61.

## Próximos marcos já combinados

- Regras de negócio no servidor (#43), depois do M01, absorvendo a #41.

## Fluxo antigo em andamento

- Ajustes no Início e no Histórico (#14): spec aprovada, plano aguardando aprovação.

## Próxima versão (changelog acumulado)

- Comissão e Históricos: o período escolhido passa a valer do primeiro ao último segundo do dia; antes, o que acontecia entre meia-noite e 3h caía no mês errado (#52).
- Kanban: botão "Resumo", que abre acima do quadro uma tabela com quantas tarefas em aberto cada colaborador tem em cada etapa, seguindo o filtro de cliente; clicar num nome filtra o quadro por ele, e o navegador lembra se o painel ficou aberto (M02, #17).
- Kanban: com tarefas marcadas, o botão "Trocar responsável" passa todas para outra pessoa sem mudar a etapa; as que não podem ser alteradas aparecem riscadas, com o motivo (M02, #18).
- Kanban: sai o filtro de Projeto; ficam os de Colaborador e Cliente (M02, #38).
