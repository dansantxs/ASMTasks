# Kanban: trocar o responsável de várias tarefas sem mudar a etapa

- **Status:** implementada no marco [M02](../../marcos/M02-kanban-diretor/spec.md) (issue #63, PR M02d (#69)), como ETP-19 de `dominio/etapas-e-fluxo.md`. Aprovada em 2026-12-02. Os critérios de aceite e as decisões daqui viraram cenários e decisões da spec do M02, que é a referência a partir de agora.
- **Pedido por:** Daniel, 2026-12-02
- **Branch:** `feat/kanban-trocar-responsavel-varias`
- **Versão:** a próxima depois da 1.14.0 (changelog acumulado em `specs/estado.md`)
- **Specs de domínio afetadas:** `dominio/etapas-e-fluxo.md` (ETP-03, ETP-05, ETP-07, ETP-08,
  ETP-16)

## Contexto

O Kanban já permite marcar várias tarefas e arrastá-las juntas (ETP-16), escolhendo um
responsável no diálogo de mover. Mas só dá para trocar o responsável **mudando de etapa**. Para
redistribuir tarefas entre pessoas na mesma etapa (alguém saiu de férias, por exemplo), é preciso
abrir uma por uma.

## Comportamento esperado

Com tarefas marcadas, a barra "N tarefas selecionadas" ganha o botão "Trocar responsável". Ele abre
um diálogo com a lista das tarefas e um seletor de responsável. Ao confirmar, todas passam para o
novo responsável e continuam na etapa em que estavam.

## Critérios de aceite

### Diálogo

- **CA-1.** O botão "Trocar responsável" aparece na barra de seleção sempre que houver ao menos uma
  tarefa marcada.
- **CA-2.** O diálogo lista as tarefas marcadas e tem um seletor de responsável, que começa vazio.
  O botão de confirmar só habilita depois de escolher alguém (ver pergunta 1).
- **CA-3.** Tarefas em Atendimento aparecem riscadas, com o motivo "Em Atendimento a tarefa não tem
  responsável" (ETP-04), e não são alteradas.
- **CA-4.** Tarefas que a pessoa não pode alterar aparecem riscadas, com o motivo, e não são
  enviadas. Vale a mesma regra de quando é uma tarefa só: se a tarefa tem responsável, só ele ou um
  administrador troca (ETP-03).
- **CA-5.** Tarefas que já estão com o responsável escolhido são ignoradas, sem aviso de erro.

### Seletor de responsável

- **CA-6.** Se todas as tarefas alteráveis estão na etapa de teste, o seletor oferece só o setor
  Suporte (ETP-07).
- **CA-7.** Se nenhuma está no teste, o seletor segue ETP-08: o setor das tarefas, com a opção de
  mostrar todos os setores. Se as tarefas forem de setores diferentes, ele já abre mostrando todos.
- **CA-8.** Se a seleção mistura tarefas no teste com tarefas de outras etapas, o seletor mostra
  todos os setores. Escolhendo alguém de fora do Suporte, as tarefas do teste aparecem riscadas
  com o motivo "Na etapa de teste, só o Suporte" e não são alteradas.

### Gravação

- **CA-9.** Cada tarefa é alterada como se fosse sozinha, uma depois da outra, com o mesmo
  histórico da troca individual: `A` com o novo responsável e, se o cronômetro estava aberto,
  antes dele um `P` com a observação "Troca de colaborador" (ETP-05). A etapa não muda.
- **CA-10.** Se a troca de uma tarefa falhar no servidor, as outras seguem, e o aviso final diz
  quais ficaram e por quê, como no mover várias (ETP-16).
- **CA-11.** Ao terminar, a seleção é limpa e o quadro é atualizado.

## Fora de escopo

- Tirar o responsável de várias tarefas de uma vez (deixar "Sem responsável"). Ver pergunta 1.
- Outras ações em lote (excluir, mudar prioridade, iniciar ou pausar).

## Perguntas em aberto

1. **Dá para deixar as tarefas sem responsável?** A troca individual permite, fora do Atendimento.
   *Recomendação:* não, no lote. Tirar o responsável de várias tarefas de uma vez é raro e fácil de
   fazer por engano. Quem precisar faz uma por uma.

## Decisões

- **2026-12-02 (Daniel):** no lote não dá para deixar as tarefas sem responsável; quem precisar
  faz uma por uma (pergunta 1, CA-2).
