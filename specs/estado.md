# Estado do projeto

Atualizado a cada PR. Versão em produção: **1.14.0**.

## Em revisão

- M08a (#30): aviso da pausa automática, branch `feat/M08-aviso-de-pausa`. PR único do marco.

## Marco atual

**M08 — Aviso da pausa automática** (#30), em `specs/marcos/M08-aviso-da-pausa-automatica/`, um PR só, com spec e código.
Sem script de banco.

## Marcos anteriores

**M07 — Pausa automática no fim do expediente** (#20), em `specs/marcos/M07-pausa-no-fim-do-expediente/`, PR #105:
concluído, ainda sem deploy. Sem script de banco.

**M06 — Pausa automática no limite da sessão, guardada no banco** (#22), em
`specs/marcos/M06-pausa-automatica-no-banco/`, PR #104: concluído, ainda sem deploy. No deploy, `migration_M06.sql`
depois do `migration_M04.sql` e antes do servidor.

**M05 — Reservado conta só o início feito na elaboração** (#25), em
`specs/marcos/M05-reservado-inicio-na-elaboracao/`, PR #103: concluído, ainda sem deploy. Sem script de banco.

**M04 — Marcações da etapa de elaboração e do setor de teste no cadastro** (#23), em
`specs/marcos/M04-marcacoes-no-cadastro/`, dois PRs (M04a e M04b). Spec e design aprovados (PR #100); M04a e M04b
mesclados (PRs #101 e #102): marco concluído, ainda sem deploy.

Ordem do deploy: a consulta da seção 6 da spec, `migration_M04.sql`, conferir na saída a etapa e o setor marcados, o
servidor e, por último, a tela.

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

- Nenhum além do M08.

## Fluxo antigo em andamento

- Nenhum. O último foi o dos ajustes no Início e no Histórico (#14), PRs #98 e #99.

## Próxima versão (changelog acumulado)

A 1.15.0, ainda sem deploy, leva o M02, a correção do período (#52), o M03 (#43 e #41) e as correções #82, #83, #84,
#48, #50, #89, #55, #42 e #32, todas já no `versao.js`. O que entrar antes do deploy vai na mesma entrada, e a data
dela (30/12) é acertada para o dia do deploy.

A juntar na 1.15.0:

- Cadastros: a etapa de elaboração e o setor de teste agora são escolhidos por uma marcação em Etapas e em Setores.
  Renomear a etapa ou o setor não afeta mais o Reservado, o responsável sugerido, a etapa de teste nem a Comissão (#23).
- Reservado: a tarefa iniciada só em outra etapa, como a Análise, agora aparece como Reservada ao chegar na elaboração,
  até ser iniciada nela, no Kanban, no Início, em Projetos, no Histórico e na Comissão. O crédito não muda (#25).
- Pausa automática: a tarefa esquecida em andamento é pausada no fim da sessão mesmo que o servidor tenha reiniciado, e
  com a hora em que a sessão terminou, não a de quando o sistema percebeu (#22).
- Fim do expediente: no horário da configuração (18:00), todos os dias, as tarefas em andamento são pausadas com esse
  horário. Quem inicia depois dele não é pausado naquele dia. O campo mudou de nome em Configurações (#20).
- Aviso da pausa: 10 minutos antes da pausa automática, quem está com tarefa em andamento é avisado na tela, e de novo
  quando a do fim do expediente acontece (#30).
- Busca de cliente: nas combos, no filtro do Kanban e na lupa, o cliente é achado pela razão social e pelo nome
  fantasia, com ou sem acento, qualquer que seja o nome mostrado (#39).
- Cadastro de Clientes: a tela abre e pesquisa rápido mesmo com milhares de clientes. A lista mostra 30 por página, e
  a busca procura em todos, sem diferenciar acentos (#65).
- Kanban: o detalhe da tarefa mostra quem a elaborou, e, na etapa de teste, o cartão também, com o responsável como
  "Testando:" (#71).
- Histórico de Tarefas: o filtro de etapa traz só as tarefas que estão hoje na etapa escolhida, e o filtro Colaborador
  vem em ordem alfabética (#14).
- Comissão e Histórico de Atendimentos: o atendimento reaberto e concluído de novo em outro mês conta só no mês da
  última conclusão. Antes entrava nos dois, e o mês antigo creditava quem fez a conclusão nova (#59, #73).
- Início: a tarefa concluída não aparece mais em Em Atraso; quem só tem tarefas concluídas aparece em Colaboradores sem
  Tarefas Atribuídas; e as listas de tarefas podem ser ordenadas por Cliente, agora a ordem padrão, no lugar de Etapa e
  colaborador, inclusive em Por Etapa (#14).
