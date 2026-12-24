# Notas do testador: M03c (cálculo e endpoint da Comissão no servidor)

Data: 24/12/2026. Cenário: M03-01. Sem defeito no código de produção.

## O que entrou

- `Backend/API.Testes/RamosDaComissaoTestes.cs`: 18 ramos da tradução que nenhum caso alcançava (crédito na volta
  ao Atendimento, nome da elaboração, linha deduzida, duas etapas de teste, sem etapa de teste ou final, desempates,
  data de conclusão, tempos, duração agendada, nome fantasia vazio, homônimos) e os campos da resposta que o
  executor não traz (título, projeto, descrição, nomes, data de conclusão). Os 18 ramos também foram rodados uma
  vez no executor do frontend, com o mesmo resultado; esse teste foi temporário e não ficou.
- Campo do `entao` que o executor não devolve agora falha, nos dois lados: antes, um nome errado com valor null
  passava (`ExecutorDaComissao.CamposDesconhecidos` e `Frontend/testes/camposDoRelatorio.test.js`).
- `entram` do executor do backend sai das seções, para o item repetido aparecer repetido.
- Um teste confere que a lista da API são os mesmos casos da função pura e que não há parte sem conferência.

## Provas, em cópia do repositório fora dele

- 69 quebras de `MontagemDeItens`, `RelatorioDeComissao` e `OpcoesDaComissao`: 68 reprovam algum teste; a que
  sobra não muda o resultado (buscar atendimentos no tipo "Aprovação", que COM-05 descarta em seguida). Só com os
  testes do desenvolvedor, outras 22 passavam.
- `entao` errado em `entram`, `itens`, `secoes`, `resumo` e `variacoes`, campo desconhecido e parte desconhecida:
  todos reprovam.
- Ordem pt-BR: 20.000 pares aleatórios, mesmo sinal no `localeCompare` do Node e no comparador do C#.
- `dataCadastro` padrão do montador: só muda tarefa com histórico e sem a data. Nenhuma resposta conferida do
  Kanban usa esse campo, e o frontend não usa o montador do banco.

## Não verificado

Sem Docker, os casos pela API com banco (SQL, configuração do nome do cliente, agendamento vencido, filtro de
cliente) ficam para o CI do PR.
