# Estado do projeto

Atualizado a cada PR. Versão em produção: **1.14.0**.

## Em revisão

- Semana da agenda (#55), pausa da troca de responsável (#42) e aviso do diálogo de mover (#32), branch
  `fix/32-42-55-agenda-e-kanban`.

## Marco atual

**M03 — Regras de negócio no servidor** (#43, que absorve a #41): crédito da Comissão com um cálculo
só, no servidor, usado também pelo ranking do Início, e regras de mover e trocar conferidas no
servidor. Em `specs/marcos/M03-regras-no-servidor/`, seis PRs (M03a a M03f).
Spec e design aprovados (PR #75); M03a a M03f mesclados (PRs #76 a #81): marco concluído, ainda sem deploy.

Pendências do M03, a conferir antes do deploy:

- Nível de compatibilidade do banco (130 ou mais, por causa do `OPENJSON` do ranking do Início): conferido em 30/12,
  160 no `ASMTasksTest`, o único ambiente no ar. O de produção está parado.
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

A 1.15.0, ainda sem deploy, leva o M02, a correção do período (#52), o M03 (#43 e #41) e a correção do
"Exportar Excel" dos Históricos (#82). O que entrar antes do deploy vai na mesma entrada do `versao.js`.

A juntar na 1.15.0:

- Histórico de Atendimentos: o filtro Ação = "Agendamento" volta a mostrar os agendamentos, na visão Detalhada (#83).
- Histórico de Tarefas e Histórico de Atendimentos: quando a busca falha, a tela avisa o motivo, em vez de mostrar a
  lista vazia, e não deixa exportar (#84).
- Kanban: quando um administrador inicia ou pausa a tarefa de alguém, o histórico mostra o responsável, e não o
  administrador. Vale para os registros novos (#48).
- Kanban: ao mover uma tarefa cujo responsável é de outro setor, o diálogo mostra essa pessoa selecionada; antes
  aparecia "Sem responsável", mas a tarefa seguia com ela (#50).
- Kanban: ao mover uma tarefa cujo responsável está inativo, ela vai sem responsável, como o diálogo mostra; antes
  seguia com a pessoa inativa. O crédito dela na Comissão não muda (#89).
- Kanban: a pausa gravada ao trocar o responsável mostra quem estava com a tarefa e a etapa. Vale para os registros
  novos (#42).
- Kanban: o diálogo de mover não mostra mais o aviso "Etapa de teste: só colaboradores do setor Suporte." (#32).
- Agenda de Atendimentos: o atendimento marcado entre 0h e 3h de segunda aparece na semana certa (#55).
