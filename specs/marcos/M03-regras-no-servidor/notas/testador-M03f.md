# Notas do testador: M03f (os Históricos recebem os itens do servidor)

Data: 25/12/2026. Branch `feat/M03f-historicos`. Cenário: M03-04. Parecer: aprovado com ressalvas.

## Cobertura acrescentada

- `ItensDosHistoricosTestes.cs` (sem banco): linha de tempos pronta, dois Históricos sem dados, filtro de ação
  (lido e recusado).
- `CasosDosHistoricosTestes.cs` (banco): 401 nos dois endpoints, 400 para data ou id inválido, `registros` iguais aos
  de `historico-acoes`, corte no segundo exato nas tarefas, situação de hoje (`tarefaConcluida`), última ocorrência sem
  itens, agendamento vencido já na visão Detalhada do mesmo pedido.
- `itensDosHistoricos.test.js`: empate na ordem, linha deduzida posicionando o bloco, borda do início do período,
  linhas fora do período que não são "Atendimento", vazio, resposta sem listas, cada filtro no seu parâmetro.
- Coluna Teste: M03-05 citava o `montagemDosHistoricos.test.js` removido; M03-04 ganhou a verificação manual da tela.

## Conferências

- Campos que `ExecutorDosHistoricos.cs` não compara (`elaboracaoDeduzidaDe`, `participantesIds`; na linha `id`,
  `descricao`, `concluidoPor*`, `participantesIds`, `lancadoPor*`, `duracaoAgendadaMin`): as telas da versão anterior e
  da nova não os exibem, ordenam, filtram nem exportam. As linhas só mostram etapa, colaborador, data e observação.
- Tipos no `schema.sql`: `ProjetoTarefaHistorico.DataHoraAcao` é `datetime` e a do atendimento é `datetime2(0)`; os
  testes novos usam segundos inteiros.
- `historicoCompleto=false`: os `registros` saem da mesma consulta, sem mudança; só há `itens` vazio a mais.
- Nenhum `entao` de caso mudou.

## Provas (mutações, desfeitas)

23 no código novo (montagem, resposta, filtro de ação, funções e pedidos da tela). 20 acusadas de saída; 3 sobreviveram
(borda do início, filtro da linha "Atendimento", parâmetro do colaborador) e passaram a ser acusadas com os testes novos.

## Não verificado

- Nada de `Categoria=Banco` rodou (sem Docker): `CasosDosHistoricosTestes.cs` foi revisado por leitura e compila. Ficam
  para a CI o que os controllers passam à consulta, o corte, os vencidos, o 401 e o 400.
- As páginas (`page.js`) não têm teste automatizado: colunas, linha de tempos, PDF e Excel só pela verificação manual
  do desenvolvedor.
