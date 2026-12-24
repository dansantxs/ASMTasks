# Notas do desenvolvedor: M03b (trocar conferido no servidor)

Data: 24/12/2026. Branch `feat/M03b-trocar-no-servidor`. Cenários: M03-46 a M03-58.

## Premissas e decisões técnicas

- **`RegrasDeMover.Trocar`** fica na mesma classe do mover e reaproveita ETP-03 e ETP-07. Devolve a recusa
  ou os eventos; sem recusa e sem eventos, o controller não grava nada (mesmo responsável, 204).
- **Mesmo responsável antes de ETP-04 e ETP-07** (ordem da D5): o dado antigo fora das regras não é acusado
  quando nada muda (M03-52).
- **Transação:** igual à do mover (trava, confere, grava tarefa e histórico). Agora a hora do histórico e a da
  atribuição são a mesma; antes eram duas leituras do relógio.
- **`P` da troca** sem colaborador e sem etapa, como hoje (#42).
- **Responsável que não existe, fora do teste,** continua no erro inesperado de hoje, como no mover. No
  Atendimento a recusa é a de ETP-04.
- **M03-54 pega nove casos:** os seis da spec, M01-03, M02-42 e M02-51. São tirados do `entao`
  (`Infra/BarradasNoQuadro.cs`), e caso novo entra sozinho. M01-105 não entra: a tarefa que fica de fora já
  está na etapa de destino, sem motivo. O pedido usa o responsável do caso ou, ao mover sem escolha, o atual.
  A recusa tem de ser 400 ou 403, com mensagem, e deixar a tarefa e o histórico como estavam.
- **Quem levou a tarefa ao teste em M03-56:** a spec não diz; no caso é Ana, que era a responsável.
- **M03-58:** `quando.projetosDoPedidoAntigo`, só no backend. O pedido leva um projeto e voltam os dois.
- **Tarefa que não existe:** o teste usava M03-44. Agora cita M01-83 (mover) e M02-56 (trocar), os cenários
  em que o servidor recusa com "Tarefa não encontrada.".

## Fora do escopo, só anotado

- Depois de uma recusa no arraste de uma tarefa, o quadro só se atualiza na leitura seguinte (até 30 s): o
  `onError` do mover mostra o aviso e não busca de novo. O lote busca. M03-57 não pede isso.
- "Perguntas em aberto" de `etapas-e-fluxo.md` ainda diz que o servidor confere só ETP-03: sai no M03f.

## Não verificado na nuvem

Sem Docker, os casos pela API com banco não rodaram: o SQL, a transação, os códigos HTTP, `quando.antes`, o
pedido com `projetoIds` e o M03-54 pela API são conferidos no CI do PR. M03-57 falta conferir na tela. Não há
teste automatizado de duas trocas ao mesmo tempo.
