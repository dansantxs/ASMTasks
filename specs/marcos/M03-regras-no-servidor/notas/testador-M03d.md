# Notas do testador: M03d (a tela da Comissão usa o servidor; período padrão, P4 e P5)

Data: 24/12/2026. Cenários: M03-02, 03, 05, 06, 09, 11 e 12. Sem defeito no código de produção.

## O que entrou

- `RamosDaComissaoTestes.cs`: o ramo da volta ao Atendimento passou a esperar o de M03-09 (crédito de Caio pela
  Análise, linha "—" de Bia mantida). Dois ramos novos: o segundo passo de COM-11 pula o Atendimento, e a tarefa
  em que só o Atendimento teve responsável sai do relatório.
- `FronteirasDaComissaoTestes.cs` (com banco): primeiro instante e último segundo do período nas tarefas e nos
  atendimentos; data em branco; corte dos dois Históricos. A fração de segundo vai só na tarefa: as datas do
  atendimento são `datetime2(0)`, que arredonda (devolução 1: os casos com `.500` e `.997` falhariam na CI).
- `Frontend/testes/relatorioDaComissao.test.js`: período padrão, ano incompleto, exportação sem registro, sem
  colunas, descrição em branco e título do total do Resumo.
- `Frontend/testes/montagemDosHistoricos.test.js`: com a saída dos casos da Comissão do frontend, três quebras de
  `montarItensAgrupados` (nome fantasia na tarefa, no atendimento, e a elaboração já iniciada) deixaram de ser
  acusadas, e os Históricos usam a função até o M03f.
- `variacoesDoRelatorio.test.js`: os três testes estão em `RelatorioDeComissaoTestes.cs`.

## Provas (mutações, desfeitas)

- Backend, sem banco: 10 em `MontagemDeItens`, `OpcoesDaComissao` e `PeriodoPadrao`. Sobra uma, sem efeito: tirar o
  Reservado de `PodeDarCredito`. A linha "Reservado" só existe junto de uma de elaboração, que ganha o crédito
  antes; essa condição não é alcançada.
- Exportação e pedido da tela: 21; sobra `valor != null` por `valor`, sem efeito com as opções que a tela manda.
- `montarItensAgrupados`: 12; sobram duas (desempate por Id e posição da linha deduzida) que já passavam antes do
  M03d.

## Observações

- Uma conclusão de atendimento no último meio segundo do mês é gravada à 00:00:00 do mês seguinte
  (`datetime2(0)`): P5 só tem efeito nas tarefas.
- `periodoParaBuscar`: com o padrão carregado, um ano incompleto é buscado, e aquele lado vai sem limite enquanto
  a pessoa não termina de digitar. Os testes não fixam esse ramo.

- Até o M03e o ranking é em SQL (`TarefaSql.CreditoElaboracao`): no passo 3 ele pega a última atribuição, mesmo
  que seja a do Atendimento. Na tarefa em que só o Atendimento teve responsável e nenhuma atribuição veio depois,
  o ranking credita e a Comissão não. Visto por leitura; vale um caso no M03e.

## Não verificado

Sem Docker, nada de `Categoria=Banco` rodou: `FronteirasDaComissaoTestes`, os casos pela API (inclusive o ranking de
M03-09, 11 e 12), os 401, o período padrão pela API e o agendamento vencido ficam para o CI do PR. O SQL e as
esperas foram revisados por leitura. A tela (`page.js`) não tem teste automatizado. M03-06 é do decisor.
