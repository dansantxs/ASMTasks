# Notas do testador: M03a (mover conferido no servidor)

Data: 24/12/2026. Cenários: M03-26 a M03-45.

## Conferência

- Os 20 casos têm o "dado" e o "então" da spec (mensagem, código, etapa, responsável, cronômetro, eventos em
  ordem). Nenhum caso foi alterado.
- Prova na função pura: um valor errado em `erro`, `codigo`, `etapa`, `responsavel`, `cronometroAberto` ou num
  evento a mais faz os 20 falharem; ordem e colaborador dos eventos também são pegos. Tirar ETP-15, ETP-03,
  ETP-04, ETP-07, a conferência de ativo, o "maiúsculas ou não" do Suporte ou o `F` faz algum teste falhar.
- Na API (só leitura do código, sem Docker): `ExecutorDoBackend` devolve todas as partes que os casos declaram,
  e o `camadas.json` as dá ao backend, inclusive `codigo`.

## Acrescentado em `RegrasDeMoverTestes.cs`

- Mesma etapa e mesmo responsável, já no teste (D5, linha 6): aceito, sem evento. Era o único teste a falhar
  quando ETP-07 passa a conferir sempre.
- ETP-15 antes de ETP-03, e tarefa que não existe (D5, linhas 1 a 3).

## Sem teste

- A trava e a transação (D6) com dois pedidos ao mesmo tempo, e o 404 pela API: sem cenário neste PR.
