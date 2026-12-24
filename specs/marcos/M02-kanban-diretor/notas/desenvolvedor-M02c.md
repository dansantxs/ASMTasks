# Notas do desenvolvedor: M02c (resumo: filtros e navegação)

Data: 24/12/2026. Branch `feat/M02c-resumo-filtros`, a partir da `main` `c4a3d45`. Cenários: M02-16 a
M02-26 (ETP-18, com ETP-20). Aqui ficam as premissas técnicas (processo §3.4) e o que fica para o
orquestrador e o testador.

## O que entrou

| Arquivo | O quê |
|---|---|
| `Frontend/src/app/projetos/kanban/utils/resumoKanban.js` | `filtrosDoResumo(filtros)`, `filtrosAoEscolherNoResumo(filtros, colaboradorId)`, `escolherNoResumo(filtros, colaboradorId)`, `painelResumoInicial(armazenamento)`, `gravarPainelResumo(armazenamento, aberto)` e `CHAVE_PAINEL_RESUMO` (`asm_kanban_resumo_aberto`), com o comentário de ETP-18 |
| `kanban/page.js` | a leitura do resumo passa a usar `filtrosDoResumo(filtros)` (chave `['kanban-tarefas', { colaboradorIds: [], clienteIds }]`); o painel lido do `localStorage` depois da montagem e gravado a cada abrir e fechar; `handleEscolherNoResumo` |
| `kanban/components/ResumoKanban.js` | o nome de cada linha, inclusive "Sem responsável", é um botão que chama `aoEscolher(colaboradorId)` |
| `Testes/casos/camadas.json`, `caso.schema.json` | ação `escolherNoResumo` (`filtros`, `painelAberto`); `pedido` no `abrirResumo`; `painelResumoAberto` no `abrirKanban`; `cartoes`, `pedido` e `quadro` no `carregarKanban`; `quando.filtros` no `abrirResumo` e no `carregarKanban`; `quando.painelAntes` no `abrirKanban`; `quando.escolher` no `escolherNoResumo` |
| `Frontend/testes/casos/executor.js` | `resumoDoCaso` (chama `filtrosDoResumo`, sem repetir a regra), `abrirResumo` com `quando.filtros`, `escolherNoResumo`, `painelResumoAberto` com um `localStorage` falso, `carregarKanban` com `quando.filtros` e `cartoes` |
| `Backend/API.Testes/Infra/ExecutorDoBackend.cs` | `abrirResumo` e `carregarKanban` (com `quando.filtros`) leem o Kanban com `entao.pedido`; recorte implícito com o pedido nas duas; `ConsultaDoPedido` e `ComQuadro` extraídos do `QuadroFiltradoAsync` |
| `Testes/casos/kanban/M02-01.json`, `M02-16.json` a `M02-23.json`, `M02-25.json`, `M02-26.json` | 11 casos |
| `specs/marcos/M02-kanban-diretor/spec.md` | coluna Teste de M02-16 a M02-26 e a parte do navegador de M02-01 |
| `specs/dominio/etapas-e-fluxo.md` | "Onde está no código" (resumo e casos) |

Backend de produção e banco sem mudança (D1 (a)).

## `filtrosDoResumo` (registro do M02b)

O executor do `abrirResumo` repetia `{ colaboradorIds: [], clienteIds: [] }`. Agora a página e o
executor chamam `filtrosDoResumo(filtros)`: o executor monta os filtros do quadro do caso
(`filtrosIniciais(por)` com `quando.filtros` por cima, por `alterarFiltros`, como no `filtrarQuadro`),
passa por `filtrosDoResumo` e depois por `parametrosDoKanban`. A função devolve uma cópia de
`clienteIds` e `colaboradorIds: []`, na forma dos filtros do quadro (a mesma chave do quadro quando ele
também está sem filtro de colaborador).

## Premissas

1. **`pedido` no `abrirResumo`**, como no `abrirKanban` do M02a (premissa 4 de lá): o frontend confere
   que `filtrosDoResumo` monta esse pedido, e o backend lê o Kanban com ele. O backend não repete a
   regra "ignora o colaborador": só lê com o pedido declarado. Com `quando.filtros`, o `entao.pedido` é
   obrigatório nos dois executores; sem `quando.filtros` e sem pedido (os 17 casos do M02b), o backend
   lê sem filtros, como antes. Os casos novos sem `quando.filtros` (M02-16, M02-20) declaram o pedido
   vazio assim mesmo, para o frontend conferir que o colaborador do quadro não vai no pedido.
2. **`quando.por` no `abrirResumo`** passou a importar no frontend: o quadro abre filtrado por ele
   (`filtrosIniciais`). Ausente, o adm, como no backend. Nos casos do M02b o resultado não muda,
   porque o resumo tira o colaborador.
3. **Clique no nome (`escolherNoResumo`)**: a função devolve `{ filtros, painelAberto: false }`, e a
   página aplica os dois (`handleAlterarFiltros` e o painel). O executor, como a página, passa os
   filtros por `alterarFiltros`. O executor exige que `quando.escolher` tenha linha no resumo (calculado
   do mesmo jeito que no `abrirResumo`), para o caso não clicar num nome que a tela não mostra. Ação só
   do frontend: o backend não a roda (sem `servidor`), e o que o resumo lê já é conferido pelos casos do
   `abrirResumo`.
4. **O painel fechado pelo clique num nome também fica guardado** como fechado: o navegador lembra o
   último estado do painel, qualquer que seja o jeito de fechar. Quem filtra pelo resumo e volta ao
   Kanban o encontra fechado. O cenário M02-26 fala do fechar em geral; nenhum cenário trata o fechar
   pelo clique, e a escolha é a que segue a ETP-18 ("o navegador lembra se o painel ficou aberto").
5. **Formato guardado:** `"true"` ou `"false"` (`JSON.stringify`). Sem valor, valor corrompido ou sem
   acesso ao armazenamento, o painel começa fechado (convenção de `localStorage`). A página lê o valor
   num `useEffect` depois da montagem, como a ordenação (no SSR não há `localStorage`).
6. **`quando.painelAntes`** no `abrirKanban`: uma lista de `"abrir"` e `"fechar"`, gravada por
   `gravarPainelResumo` num `localStorage` falso, na ordem, antes de `painelResumoInicial`. O backend
   roda os três casos do `abrirKanban` novos (M02-01, M02-25, M02-26) pelo `servidor`, com o `dado`
   vazio e o `entao.pedido` obrigatório da ação.
7. **M02-23 (`carregarKanban` com `quando.filtros`)**: o quadro é lido com os filtros da barra
   (`pedido`, obrigatório), as tarefas vêm como no `abrirResumo` (recorte implícito com o pedido, ou
   `entao.servidor`) e `cartoes` conta as tarefas de cada coluna do quadro (`tarefasPorColuna`, a mesma
   do resumo), com a chave da etapa ou `atendimento`. Sem `quando.filtros`, o `carregarKanban` segue
   como no M01 (os casos M01-85 a M01-90 não mudam). O cenário diz que os números do resumo batem com
   os do quadro: o caso confere os cartões com o `dado` do M02-04 (Ana com 2 na Análise e 5 na
   Elaboração), e as tarefas de Caio e Beto, que o filtro tira, provam que o quadro foi lido filtrado.
   Os dois leem o mesmo `GET api/projetos/kanban` e agrupam pela mesma `tarefasPorColuna`.
8. **M02-01**: a D4 dá ao `abrirKanban` (`painelResumoAberto`) a parte do navegador do M02-01, e a
   coluna Teste dele dizia que ela tinha caso no M02c. O caso `M02-01.json` confere o painel fechado
   sem nada guardado; a coluna Teste ganhou o caminho, e a parte de tela continua manual.
9. **Clique só no nome, e não no número.** O handoff fala em "clicar num número ou num nome"; a spec
   (M02-21, M02-22, ETP-18: "Clicar no nome de um colaborador, ou em 'Sem responsável'") e o design
   ("clicar no nome chama `filtrosAoEscolherNoResumo`") falam só do nome. Segui a spec: o número fica
   como estava (com a divisão da elaboração no tooltip). Se o Daniel quiser o número clicável, é um
   cenário novo.
10. **M02-21 e M02-22 com quem**: M02-21 com Adm (colaborador no padrão, só ele) e o cliente Alfa;
    M02-22 com Caio, que não é administrador, e o cliente Alfa, para os dois perfis passarem pelo clique.
11. **Sem divergência entre spec e código** nos cenários do M02c: o `GET api/projetos/kanban` já filtra
    por um ou mais clientes (`p.ClienteId IN (...)`), não filtra pelo usuário logado e só traz projeto
    ativo e não concluído.

## M02-24 (manual): passos para o testador

Tela: Projetos › Kanban. O revisor confere no código que a leitura do resumo usa uma chave sob
`['kanban-tarefas']` (`kanban/page.js`, `queryKey: ['kanban-tarefas', filtrosDoResumo]`) e que mover,
trocar, iniciar e pausar invalidam esse prefixo (`invalidateQueries({ queryKey: ['kanban-tarefas'] })`
em `mover`, `trocarColaborador`, `iniciar`, `pausar` e `handleMoverVarias`).

1. Entrar como administrador e deixar o filtro de colaborador em "Todos" (ou em Ana).
2. Abrir o resumo e anotar o número de Ana na Análise (por exemplo, 2) e na Elaboração.
3. Com o painel aberto, arrastar uma tarefa de Ana da Análise para a Elaboração e confirmar.
4. Sem fechar o painel, conferir que Ana passa a ter 1 na Análise e mais 1 na Elaboração.
5. Repetir com outra pessoa movendo, em outro navegador: em até 30 s (`refetchInterval`) o número muda
   sem fechar o painel.
6. Com o painel aberto, iniciar e pausar uma tarefa da Elaboração e passar o mouse no número: a divisão
   "Reservado" / "Em elaboração" acompanha.
7. Escrever na coluna Teste: tela, passos e data.

Para os outros cenários, conferir também na tela (não há caso de tela, ADR 0002, item 2): clicar no nome
de um colaborador e em "Sem responsável" filtra o quadro e fecha o painel (M02-21, M02-22); abrir o
painel, sair e voltar ao Kanban o encontra aberto, e fechado depois de fechar (M02-25, M02-26).

## Conferência por mutação

**Frontend.** Cada mutação foi feita no código-fonte (`resumoKanban.js`, salvo a última, em
`colunasDoQuadro.js`) e conferida com `npx vitest run`; depois o arquivo voltou ao original (`git diff`
sem a mutação) e a suíte voltou a 122 de 122.

| Mutação | Casos que falharam |
|---|---|
| `filtrosDoResumo` mantém o filtro de colaborador | M02-03 a M02-11, M02-13 a M02-22, M02-29 |
| `filtrosDoResumo` ignora o filtro de cliente | M02-18, M02-19 |
| `filtrosDoResumo` só com o primeiro cliente | M02-19 |
| clique soma o colaborador aos que já estavam | M02-21, M02-22 |
| clique limpa o filtro de cliente | M02-21, M02-22 |
| clique em "Sem responsável" vira "Todos" | M02-22 |
| clique não muda o filtro | M02-21, M02-22 |
| clique não fecha o painel | M02-21, M02-22 |
| painel sempre fechado ao voltar | M02-25 |
| painel sempre aberto ao voltar | M02-01, M02-26 |
| sem valor guardado, painel aberto | M02-01 |
| gravar sempre "aberto" | M02-26 |
| gravar não guarda nada | M02-25 |
| gravar em outra chave | M02-25 |
| `tarefasPorColuna` guarda no máximo duas tarefas por coluna | M02-04, M02-05, M02-09, M02-10, M02-12, M02-23, M02-28 |

**Não pegas:**

> Atualização do orquestrador (24/12): o valor corrompido passou a ser pego pelo M02-01, com
> `variacoes: [{ painelGuardado }]` (reforço do testador, commit `3494003`).

- **Valor corrompido no `localStorage`** (tirar o `try` de `painelResumoInicial`): nenhum cenário tem
  um valor corrompido; `quando.painelAntes` só grava pelo `gravarPainelResumo`. Pede um cenário de
  borda ("valor guardado inválido → painel fechado, sem erro"), ou um campo do caso que escreva o valor
  cru.
- **A página não usar as funções** (por exemplo, `alterarResumoAberto` sem `gravarPainelResumo`, ou o
  `useEffect` sem `painelResumoInicial`): é ligação da tela, que o ADR 0002 deixa para a verificação
  manual; o revisor confere por leitura.

**Backend, por leitura (sem Docker):** os 9 casos do backend (M02-01, M02-16 a M02-20, M02-23, M02-25,
M02-26) são `Categoria=Banco` e valem pelo check de CI do PR; `dotnet test --list-tests` os lista no
`[Theory]`. M02-21 e M02-22 são só do frontend. Pelo `ProjetosDAO.ObterTarefasKanbanAsync`:

- tirar o filtro de `clienteIds` derruba M02-18 e M02-19 (`quadro` com a tarefa de Caio, de Duda);
- tirar o de `colaboradorIds` derruba M02-23 (`quadro` com as de Caio e Beto);
- tirar `p.Ativo = 1` ou `p.Concluido = 0` derruba M02-20 (`quadro` com `doInativo` ou `doConcluido`).

## Para o testador e o revisor

- Sem Docker nesta sessão: os casos de banco do M02c não rodaram aqui.
- Clicar num nome do resumo com tarefas marcadas desmarca todas (`chaveFiltros`, risco do design).
- Com o painel aberto e o quadro filtrado por colaborador, são duas leituras do Kanban a cada 30 s;
  sem filtro de colaborador, a chave do resumo é a mesma do quadro e a leitura é uma só.
