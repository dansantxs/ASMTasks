# Notas do testador: M03e (o ranking do Início usa o cálculo da Comissão)

Data: 24/12/2026. Cenários: M03-07, 08, 10 e 13 a 25. Sem defeito no código de produção.

## O que entrou

- `CasosDoInicioTestes.cs` (com banco): bordas dos três períodos do Início (faltavam o começo e o fim do "Mês
  anterior", o fim do "Mês atual" e o dia seguinte nos "Últimos 30 dias"); sem etapa final, a tarefa sem movimento no
  período não conta. Este último é o único que acusa a consulta do ranking sem a data inicial.
- `RankingDeTarefasTestes.cs` (sem banco): as janelas de `ResolverPeriodo` e a condição de `EhVisaoGlobal`.
- `comissao/M03-14.json`: Caio passou a inativo e o projeto a concluído, com o mesmo `entao`.

## Conferências

- `compararCredito` ficou mais exigente: confere o id e o nome de cada linha, as mesmas pessoas e totais no Resumo e
  no ranking, nos dois sentidos, e roda também sem banco. M03-09, 11 e 12 continuam esperando o ranking.
- Tipos no `schema.sql`: `ProjetoTarefaHistorico.DataHoraAcao` é `datetime` (os testes usam `.997`, que não
  arredonda); as datas do atendimento são `datetime2(0)` (M03-25 usa segundos inteiros). Compatibilidade 170.
- `ProjetoTarefaHistorico.ColaboradorId` não tem chave estrangeira. O ranking faz `INNER JOIN` com `Colaborador` e a
  Comissão não; como colaborador não é excluído, só inativado, os dois não divergem por isso.

## Provas (mutações, desfeitas)

14 no código novo e no que ele usa, todas acusadas sem banco: tipo do relatório, recorte do início, crédito do
aprovador, lista de etapas, tarefa perdida, um par por colaborador, as cinco bordas das janelas, as duas condições da
visão geral e o nome da etapa na passagem.

## Não verificado

Sem Docker, nada de `Categoria=Banco` rodou: os casos pela API e `CasosDoInicioTestes`. Com isso ficam para o CI a
consulta do ranking (contagem, ordem, limite de 100, homônimos, `OPENJSON`), o que o controller passa à consulta do
histórico, o card (M03-19), o ranking de atendimentos (M03-25) e a ausência para quem não é administrador. Os testes
novos com banco foram revisados só por leitura. A tela não tem teste automatizado.
