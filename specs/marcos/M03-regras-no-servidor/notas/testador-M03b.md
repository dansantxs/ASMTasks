# Notas do testador: M03b (trocar conferido no servidor)

Data: 24/12/2026. Cenários: M03-46 a M03-58.

## Conferência

- M03-46 a M03-52: o "dado" e o "então" são os da spec (mensagem, código, etapa, responsável, cronômetro, eventos).
- M03-54: os dez pares (caso, tarefa barrada) dos nove casos batem com uma varredura independente do `entao`. Lista
  vazia faz os testes falharem.
- M03-55 e M03-56: `quando.antes` é enviado pela API antes da foto do histórico e precisa ser aceito;
  `servidor.recusas` é conferido contra a resposta (e, sem banco, por igualdade na função pura).
- M03-58: com o filtro de projeto de volta, `quadro` viria com uma tarefa só (conferido por leitura; só roda com banco).

## Acrescentado

- `Testes/casos/kanban/M03-57.json`: a recusa do servidor no arraste do quadro desatualizado.
- `RegrasDeMoverTestes.cs`: troca no teste com inativo, inexistente e administrador; mesmo responsável no
  Atendimento; ETP-03 antes de ETP-04.
- M03-54: recusa sem `{ erro }` deixa de contar; a lista conhecida passa a ser por tarefa, e não por caso.

## Prova (quebrar, ver falhar, desfazer)

`entao` errado em M03-46 a M03-52, M03-55 a M03-57 e cada regra de `Trocar` e de `Mover` quebrada fizeram algum
teste falhar, assim como o aviso do lote sem a mensagem do servidor. A árvore voltou igual (mesmo `git write-tree`).

## Sem prova na nuvem

Sem Docker: controller, SQL, transação, `quando.antes` pela API, M03-54 pela API e M03-58. Ficam para o CI do PR.
Quebras no controller não foram provadas. M03-57 falta conferir na tela. Duas trocas ao mesmo tempo sem teste.
