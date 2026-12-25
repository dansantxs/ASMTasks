# Notas do desenvolvedor: M03f (os Históricos recebem os itens do servidor)

Data: 25/12/2026. Branch `feat/M03f-historicos`. Cenário: M03-04.

## Premissas e decisões técnicas

- **Sem COM-03 e sem COM-05 no Histórico de Tarefas.** Entra a tarefa que teve alguma passagem com responsável, como
  antes. Com P4, a tarefa em que só o Atendimento teve responsável não dá crédito a ninguém; o filtro de COM-05 a
  tiraria do Histórico, o que M03-04 não aceita. Ela continua aparecendo, sem a linha deduzida.
- **P4 e a ordem dos blocos.** A tela ordena pela linha de elaboração, inclusive a deduzida. Quando P4 muda a data dessa
  linha ou a tira, o bloco pode mudar de lugar. É consequência da mesma decisão.
- **`relatorio-historico`** devolve `itens` só com `historicoCompleto=true`; sem ele a tarefa vem pela metade, e a lista
  sai vazia. O filtro de situação continua na tela, pelos `registros`.
- **`GET api/relatorios/historico-atendimentos`** devolve `registros` (visão Detalhada) e `itens` (Agrupada) numa
  resposta. O design fala só dos itens; juntar evita ler os mesmos eventos duas vezes e mantém as duas visões iguais. A
  tela deixou de pedir a lista completa de atendimentos.
- **Agendamentos vencidos:** o endpoint os conclui antes de ler. Antes isso acontecia em `GET api/atendimentos`, pedido
  ao mesmo tempo, e a conclusão podia só aparecer na segunda abertura da tela.
- **`historico-acoes` ficou:** telas abertas durante o deploy ainda o chamam, e os testes do recorte da Comissão o usam.
- **Conferência de M01-103 e M01-104 no backend:** por igualdade, no formato da saída guardada. Ficam de fora os campos
  que a montagem antiga guardava para as próprias contas e nenhuma tela mostra (lista em `ExecutorDosHistoricos.cs`).
- **Saíram** `gerar.mjs` e `serializar.js`: dependiam do hook. `origem.json` diz o commit em que estavam.

## Comparação com o resultado antigo

- Montagem: 4.000 conjuntos aleatórios (12.381 tarefas, 6.354 atendimentos), JavaScript antigo contra C#. Nenhuma diferença
  fora da linha deduzida nos 1.881 itens em que a montagem antiga creditava pela volta ao Atendimento.
- Telas, com a API simulada: 27 combinações de visão e filtros, comparando a tabela, o texto do PDF e as células do Excel.
  Sem volta ao Atendimento nos dados, tudo igual. Com ela, mudou só a linha deduzida.
- Para comparar o Excel foi preciso corrigir, em cópias fora do repositório, o defeito abaixo.

## Achados, sem mudança

- **"Exportar Excel" dos dois Históricos não funciona**, já na main: `exportToExcel` usa `colunasDaLinha` antes de
  declará-la, e o clique dá erro no console sem baixar nada. Vem do commit `a0c8e7b`, de 30/09. Basta mover a declaração
  para antes de `headerRows`.
- **Filtro Ação = "Agendamento"** no Histórico de Atendimentos: o servidor só aceita conclusão e reabertura e responde
  400; a tela mostra a lista vazia.
- **Erro da busca não aparece** em nenhuma das duas telas: elas mostram a lista vazia.

## Não verificado na nuvem

- Sem Docker, os testes com `Categoria=Banco` não rodaram (`CasosDosHistoricosTestes.cs`). Não há SQL novo: o endpoint usa
  as consultas da Comissão, com os tipos conferidos no `schema.sql`.
- Telas com a API e os dados de verdade.
