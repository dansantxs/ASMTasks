# Estado do projeto

Atualizado a cada PR. Versão em produção: **1.14.0**.

## Em revisão

- M03f: os Históricos recebem do servidor os itens montados; sai a montagem da tela; fecha o marco M03 (branch
  `feat/M03f-historicos`; M03-04). O merge fecha a #43 e a #41.

## Marco atual

**M03 — Regras de negócio no servidor** (#43, que absorve a #41): crédito da Comissão com um cálculo
só, no servidor, usado também pelo ranking do Início, e regras de mover e trocar conferidas no
servidor. Em `specs/marcos/M03-regras-no-servidor/`, seis PRs (M03a a M03f).
Spec e design aprovados (PR #75); M03a a M03e mesclados (PRs #76 a #80); M03f, o último, em revisão.

Pendências do M03, a conferir antes do deploy:

- Nível de compatibilidade do banco de produção: 130 ou mais, por causa do `OPENJSON` do ranking do Início.
- Tempo do Início, antes e depois (`notas/roteiro-medicao-M03e.md`).
- Aviso no quadro quando o servidor recusa um arraste (M03-57), na tela.
- Ordem do deploy: o servidor antes da tela.

Concluídos: **M01 — Testes automatizados** (#28), PRs #45 a #61; **M02 — Kanban do diretor** (#63),
PRs #64 a #69.

## Próximos marcos já combinados

- Nenhum além do M03.

## Fluxo antigo em andamento

- Ajustes no Início e no Histórico (#14): spec aprovada, plano aguardando aprovação.

## Próxima versão (changelog acumulado)

A 1.15.0 (24/12) levou o M02 e a correção do período (#52). Para a seguinte, do M03:

- Relatório de Comissão: a tarefa concluída no último segundo do mês passa a contar naquele mês (M03, #43).
- Relatório de Comissão: o tempo que a tarefa passou no Atendimento com um responsável deixa de dar crédito; vale
  quem fez a última etapa. No Histórico de Tarefas, a linha "Sem passagem pela elaboração" segue a mesma regra
  (M03, #43).
- Início: o ranking "Tarefas Concluídas por Colaborador" passa a mostrar os mesmos números do Relatório de Comissão;
  a tarefa que saiu da etapa final no período não conta mais, e duas pessoas com o mesmo nome aparecem em linhas
  separadas (M03, #43).
- Kanban: só um administrador tira uma tarefa do Atendimento ou a devolve para lá, e na etapa de teste o
  responsável só pode ser alguém ativo do Suporte. Se o quadro estiver desatualizado, o sistema recusa a mudança e mostra o motivo
  (M03, #41).
