# Notas do desenvolvedor: M01e (Comissão, período e o que entra)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador, o testador e o revisor. Cenários: M01-06 a M01-21, M01-103, M01-104 e M01-105.

## Ordem da saída de referência (M01-103, M01-104)

Feita nesta ordem, sem voltar atrás:

1. Escritos os eventos fixos de `Testes/casos/historico/M01-103.json` e `M01-104.json` (sem
   `entao.saida`), o montador das entradas dos relatórios (`Frontend/testes/casos/montadorDoRelatorio.js`),
   o serializador (`Frontend/testes/referencias/serializar.js`) e o gerador
   (`Frontend/testes/referencias/gerar.mjs`). Nada em `Frontend/src` tinha mudado.
2. Ensaio sem gravar nada (cópia temporária do gerador com a escrita trocada por impressão, apagada
   em seguida) para conferir que as entradas montavam os itens esperados.
3. Geração, uma vez: `node testes/referencias/gerar.mjs` em `Frontend/`, às 16:12:56 UTC de
   23/12/2026, com o `useItensAgrupados.js` da main (commit `9c5e879be83164d5a0131f2e047939e28e10bdc8`,
   blob `5ce815fb658945ec2c2cb266ba891f4ee4fecc37`; o gerador confere o blob contra a `origin/main`
   e recusa se for outro). Gravou `entao.saida` nos dois casos (4 itens no M01-103, 2 no M01-104) e
   `Frontend/testes/referencias/origem.json` com o commit, o blob, o fuso e a data.
4. Só então a extração de `montarItensAgrupados`. A comparação, por igualdade completa, passou
   na primeira execução.

O gerador não foi rodado de novo. Ele recusa rodar com o hook diferente do da main ou com o caso já
tendo `entao.saida`. `Frontend/testes/referencias/referencias.test.js` confere que a referência
gravada está nos casos com o número de itens que o gerador registrou.

## Extrações (D6), para o orquestrador registrar no design

Nenhuma muda comportamento. A página ou o hook chama a função, e o executor chama a mesma
(injetável em `REGRAS_DO_FRONTEND`), sem cópia da regra.

- **`montarItensAgrupados(opcoes)`** em `Frontend/src/app/relatorios/useItensAgrupados.js`: o corpo do
  hook, com cada `useMemo` trocado pelo cálculo direto (os blocos de várias linhas viraram funções
  chamadas na hora). O hook `useItensAgrupados` passou a ser
  `useMemo(() => montarItensAgrupados(opcoes), [as dez opções])`, com o mesmo retorno. Os três
  relatórios (Comissão, Histórico de Tarefas e de Atendimentos) não mudaram. Os comentários
  ganharam os IDs COM-04 a COM-14.
- **`Frontend/src/app/relatorios/comissao/regrasComissao.js`** (novo), tirado de `comissao/page.js`:
  - `paraInputDate`, `ultimoMesCompleto` e **`periodoPadrao(hoje)`** (COM-01; a página usa nos
    `useState` dos campos de data);
  - `anoCompleto`, **`toIsoStartOfDay`** e **`toIsoEndOfDay`** (os limites de COM-02, que a página
    envia ao servidor). A lista do design não as previa. Entraram porque o M01-08 depende do 23:59:59
    que a tela envia;
  - `compararTexto` (a página continua usando, para ordenar os filtros);
  - **`filtrarPorColaborador(grupos, id)`** (COM-17), **`montarSecoes(...)`** (COM-19) e
    **`montarResumo(...)`** e **`totaisDoResumo(lista)`** (COM-20, COM-21), cada uma no `useMemo` da
    página, com as mesmas dependências de antes.

## Premissas

1. **Ações novas** (`camadas.json`, `caso.schema.json`):
   - `abrirComissao` (frontend: `periodo`): o relatório aberto em `quando.hoje`.
   - `gerarComissao`: `servidor` (backend). No frontend, `pedido`, `entram`, `itens`, `secoes` e
     `resumo`. O executor do frontend faz o caminho da página: limites do período, `montarItensAgrupados`
     com `somenteConcluidas: true`, filtro de colaborador, seções e Resumo. As opções de M01g (tipo,
     colaborador, ordem, direção, totalizar por, exibição do nome) já são aceitas, mas nenhum
     cenário de M01g foi entregue.
   - `montarHistoricoTarefas` e `montarHistoricoAtendimentos` (frontend: `saida`, comparada por
     igualdade completa, `PARTES_POR_IGUALDADE` no executor e `diferencasDeIgualdade` em
     `conferir.js`), com as opções que as telas passam ao hook. O que as telas fazem depois
     (reordenar os grupos, tirar a linha "Atendimento" fora do período) não é regra coberta.
2. **D8 no relatório.** O frontend não deduz o recorte. Ele vem de `entao.servidor`, expandido com os
   padrões por `expandirRecorte` (frontend) e por `RecorteEsperadoDaComissao` (backend), nos dois
   lados do mesmo jeito.
   - Por tarefa: `eventos` (quantos vêm, os primeiros do histórico do `dado`, que tem de estar em
     ordem cronológica), `minutosElaboracao`, `minutosTeste` e `elaboracaoIniciadaDesde` (o índice do
     primeiro evento com `ElaboracaoJaIniciadaNoEvento`; depois do primeiro `I` todos vêm com ele).
   - Por atendimento: `conclusoes` (as datas dos `C` do período) e `status` (o de hoje).
   - Seção não declarada vale o implícito. O backend confere o recorte **por igualdade**, nos dois
     sentidos: uma tarefa a mais ou a menos mudaria o relatório, e o subconjunto não pegaria.
3. **Nos Históricos o recorte é entrada fixa** (`quando.servidor` do M01-103). O backend não roda as
   duas ações: as regras próprias dos Históricos estão fora do M01 (spec, seção 3). No M01-104
   vêm todos os eventos de cada atendimento, como na tela, que não filtra por tipo.
4. **O período no backend vai como a tela o envia**: `entao.pedido`, quando o caso o declara, ou
   00:00:00 e 23:59:59 de `quando.periodo`, convertidos para UTC no fuso dos testes (o
   `toISOString()` da tela). O frontend confere esses limites no `pedido` do M01-08; o
   backend repete o formato do pedido, como já fazia com o responsável no mover, e não copia regra.
5. **Pedidos do backend, na ordem**: `GET api/atendimentos` (lista completa; ele também conclui
   agendamentos vencidos sem histórico), `GET api/projetos/tarefas/relatorio-historico?historicoCompleto=true`
   com o período, e `GET api/atendimentos/historico-acoes` com o período e `tipo=C` (204 vale lista vazia).
6. **Montador.** No `dado`, a tarefa ganhou `descricao`, `cadastradoPor`, `dataCadastro`,
   `tempoExecucao` e `tempoTeste`. A seção nova `atendimentos` traz cadastro, colaboradores,
   conclusão e histórico `C`/`R`. O backend grava tudo isso. Sem `dataCadastro`, a tarefa fica com a
   hora da montagem no backend e sem data no frontend, e os casos que conferem a linha "Atendimento" a
   declaram. O atendimento usa `inicio` como `dataCadastro` padrão. O histórico de atendimento exige
   colaborador (`AtendimentoHistoricoStatus.ColaboradorId` é NOT NULL).
7. **Partes do frontend.** `entram` são as chaves em ordem alfabética, e uma duplicata apareceria duas
   vezes. Em `itens.<chave>.linhas`, a data é local, sem fuso, e a observação vazia (`' '`) vira `null`.
8. **M01-21 sem ID de regra** (`regras: []`): o cenário não cita nenhum.
9. **M01-20 com uma tarefa só**, a do "dado". Uma tarefa de controle mudaria o dado do cenário. A
   mutação "Aprovação creditando quem elaborou" é pega assim mesmo.
10. **M01-105** usa a ação `arrastar`, partes `liberadas` e `bloqueadas`, com o Adm (para ele ninguém
    fica riscado, então sem o filtro a tarefa da Elaboração iria para o diálogo).

## Conferência por mutação

**Frontend (feita com um script que aplica cada mutação, roda a suíte e restaura o arquivo; no fim a
suíte voltou a 53 de 53):**

| Mutação | Casos que falharam |
|---|---|
| COM-01: mês atual no lugar do anterior | M01-06 |
| COM-01: fim no dia 28 | M01-06 |
| COM-02: `toIsoEndOfDay` às 00:00:00 | M01-08 |
| COM-02: `toIsoStartOfDay` às 08:00:00 | M01-08 |
| COM-03: sem conferir o início do período | M01-11 |
| COM-03: início exclusivo (`<` vira `<=`) | M01-08 |
| COM-03: sem conferir que a última mudança leva à final | M01-13, M01-21 |
| COM-03: a primeira mudança de etapa no lugar da última | M01-07, M01-08, M01-09, M01-10, M01-12, M01-14 |
| COM-03: exigindo responsável na etapa final | M01-07, M01-08, M01-09, M01-10, M01-12, M01-14 |
| COM-03: sem etapa final, recorte que tira tudo | M01-15 |
| COM-04: sem conferir o status de hoje | M01-17, M01-104 |
| COM-04: só os abertos | M01-16, M01-17, M01-18, M01-104 |
| COM-04: sem a conclusão única por atendimento | M01-18, M01-104 |
| COM-05: sem tirar o item sem crédito | M01-20 |
| COM-05: passagem sem responsável vira linha, e o item sem crédito fica | M01-14, M01-19, M01-20, M01-103 |
| COM-15: tipo Aprovação creditando quem elaborou | M01-20 |
| COM-06: sem reduzir a etapa repetida | M01-103 |
| COM-07: sem a linha "Atendimento" | M01-07, M01-09, M01-14, M01-18, M01-103, M01-104 |
| COM-08: sem a linha "Reservado" | M01-103 |
| COM-09: sem o tempo realizado | M01-103 |
| COM-11: sem a elaboração deduzida | M01-103 |
| Resumo que quebra sem itens (`reduce` sem valor inicial) | M01-11, M01-13, M01-17, M01-19, M01-20, M01-21 |
| ETP-16: `separarPorPermissao` sem o filtro da tarefa já na coluna de destino | M01-105 |

Sobre o M01-19: tirar só o filtro de COM-05 não derruba o caso. A passagem sem responsável já não vira
linha (`fecharEtapa`), e sem linha o item nem existe. A regra está nas duas camadas, e a mutação que
tira as duas é pega. Tirar só o filtro é pego pelo M01-20.

**Backend (por leitura, sem Docker):** os 15 casos de `gerarComissao` (M01-07 a M01-21) e o
M01-105 são `Categoria=Banco` e valem pelo check de CI do PR. O `[Theory]` lista os 15 da Comissão
e o M01-105 no do Kanban (`dotnet test --list-tests`). Conferi por leitura o
`ProjetosController.ObterRelatorioHistorico`, o `ProjetosDAO.ObterRelatorioHistoricoAsync` (CTE
`Selecionados`, `ateOFim`, `ElaboracaoJaIniciadaNoEvento`, tempos), o
`AtendimentosController.ObterHistoricoAcoes`, o `AtendimentosDAO.ObterHistoricoStatusRelatorioAsync`, o
`ObterTodosAsync` e a varredura `AtualizarAtendimentosVencidosAsync`:

| Regra quebrada | Caso que falha | Por quê |
|---|---|---|
| sem `historicoCompleto` (só os eventos do período) | M01-07 | vem 1 evento dos 7; `eventos` vira a lista |
| sem o `ateOFim` (eventos depois do fim) | M01-09 | vêm 7, declarados 5 |
| `ElaboracaoJaIniciadaNoEvento` sempre 1 | M01-07 e os demais com tarefa | `elaboracaoIniciadaDesde` esperado null, vem 0 |
| `historico-acoes` sem o filtro `tipo` | M01-18 | a reabertura de 12/11 entra em `conclusoes` |
| `AtendimentoStatusAtual` fixo em 'R' | M01-17 | `status` esperado 'A' |
| `>=` do início trocado por `>` | M01-08 (t2, às 00:00:00 de 01/11) | só depois de resolvida a divergência abaixo |
| `<=` do fim trocado por `<` | M01-08 (t1, às 23:59:59 de 30/11) | só depois de resolvida a divergência abaixo |

Não é pego: a CTE `Selecionados` sem o filtro de período (nenhum caso tem tarefa sem evento no mês)
e o `historico-acoes` sem o período (nenhum caso tem conclusão fora de novembro). Os cenários do
M01e não trazem esses dados, e acrescentá-los mudaria o "dado".

## Divergências (precisam do Daniel; nada foi corrigido)

1. **O período chega ao servidor deslocado pelo fuso (COM-02); o M01-08 deve falhar no CI do backend.**
   - O que acontece: a tela envia `toISOString()`, e 00:00 de 01/11 vira `2026-11-01T03:00:00.000Z`.
     O ASP.NET liga DateTime com `Z` como UTC. Conferi com um projeto ASP.NET mínimo: a
     query `d=2026-11-01T03:00:00.000Z` chega como `2026-11-01 03:00:00 Utc`, e
     `d=2026-11-01T00:00:00` chega como `00:00:00 Unspecified`. O SqlClient manda o valor sem
     converter, e o `DataHoraAcao` está gravado em hora local (`DateTime.Now`, API em
     `TZ=America/Sao_Paulo` no `docker-compose.yml`).
   - Efeito: o servidor recorta de 01/11 03:00:00 a 01/12 02:59:59. No M01-08 a tarefa t2, cujo
     único evento de novembro é às 00:00:00 do dia 1, não vem, e o backend acusa
     `servidor.tarefas.t2`. O frontend passa, porque usa o recorte declarado.
   - Por que o caso ficou assim: o executor do backend envia o que a tela envia, de propósito. Mandar
     a data sem `Z` deixaria o teste verde e esconderia o problema.
   - Registro: "Perguntas em aberto" de `specs/dominio/comissao.md`. Afeta também o Histórico de
     Tarefas e o de Atendimentos, que enviam o período do mesmo jeito.
   - Decisão pedida: corrigir antes (um `bug`, fora do M01: muda o que entra na comissão perto da
     virada do mês) ou outro encaminhamento para o M01-08.
2. **M01-104: "os atendimentos abertos continuam aparecendo" não vale hoje.**
   - O que acontece: `montarItensAgrupados` só monta item de atendimento com um evento `C` e o status
     de hoje `R`. Por isso o atendimento aberto (a2, nunca concluído) e o reaberto (a4) não saem na
     visão Agrupada do Histórico de Atendimentos, antes e depois da extração.
   - O que o caso garante: a saída de referência guarda isso como está, e a comparação por igualdade
     garante que continua igual. A frase do "então" fica sem cobertura.
   - Decisão pedida: o texto do cenário (por exemplo, "os abertos continuam sem aparecer") ou uma
     mudança de comportamento, que fica fora do M01.

## Observações para o M01f e o revisor (sem mudar regra)

- `AtendimentoHistoricoStatus.ColaboradorId` é NOT NULL. O M01-38 ("sem registro de quem disparou a
  conclusão") não cabe no banco como o cenário descreve, e o M01f vai precisar ver isso.
- A ordem dos colaboradores atribuídos (COM-12, item 3; M01-38) vem de `ObterColaboradoresIdsAsync`
  no backend e da ordem do `dado` no frontend. O M01f precisa conferir que batem.
- `minutosTeste` usa `GETDATE()` para a passagem pela etapa de teste ainda aberta. Caso de COM-09 com
  `I` na Aprovação sem saída depende do dia em que roda.
- `gerar.mjs` usa o `vite` instalado com o `vitest` (`ssrLoadModule`) para carregar o hook sem
  navegador, com o `react` e o `react-dom/server` do `node_modules`.

## Atualização do orquestrador (23/12)

- **Fuso (COM-02):** resolvido. O Daniel decidiu corrigir antes (P6): issue #52, PR #53, trazido para esta branch. O executor do backend envia o período em hora local, e o do frontend devolve o texto como vai ao servidor (reforço do testador). Com isso, desfazer a correção derruba o M01-08. No CI, 78 de 78.
- **M01-104:** resolvido. O Daniel decidiu que vale o comportamento de hoje (P5), e o texto do cenário foi ajustado.
- **"Não é pego":** o testador acrescentou controles fora de novembro ao M01-15 (tarefa parada desde outubro) e ao M01-16 (conclusões em outubro e em dezembro).
