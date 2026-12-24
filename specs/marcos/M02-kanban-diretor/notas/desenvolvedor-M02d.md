# Notas do desenvolvedor: M02d (troca de responsável em lote)

Data: 24/12/2026. Branch `feat/M02d-trocar-responsavel-varias`, a partir da `main` `143e2cd`. Cenários:
M02-31 a M02-58 e M02-66 (ETP-19, com ETP-03, ETP-04, ETP-07, ETP-08 e ETP-17). É o último PR do marco:
traz também o `aoConcluirMarco`, menos a spec `Concluída`, que fica para o orquestrador.

## O que entrou

| Arquivo | O quê |
|---|---|
| `Frontend/src/app/projetos/kanban/utils/trocarVarias.js` (novo) | `separarParaTrocar`, `seletorDaTroca`, `podeConfirmarTroca`, `dialogoDaTroca` e `avisoFinalDaTroca`, com `MOTIVO_ATENDIMENTO` e `MOTIVO_TESTE_SO_SUPORTE`; comentário de ETP-19 (e ETP-03, ETP-04, ETP-07, ETP-08) em cada função |
| `Frontend/src/app/projetos/kanban/components/DialogoTrocarResponsavelVarias.js` (novo) | o diálogo, no molde do `DialogoMoverTarefa`: a lista com as riscadas e o motivo, o seletor `Combobox` e a caixinha "Mostrar todos os setores"; chama `dialogoDaTroca` |
| `kanban/components/QuadroKanban.js` | botão "Trocar responsável" na barra de seleção, o diálogo e `handleConfirmarTroca` (chama a página e limpa a seleção); props `onTrocarVarias` e `isTrocando` |
| `kanban/page.js` | `handleTrocarVarias`: `moverEmSequencia` com `trocarColaboradorTarefa` por tarefa, o progresso "Trocando N de M…", a invalidação de `['kanban-tarefas']` e `['tarefa-historico']` e o aviso final |
| `Testes/casos/camadas.json`, `caso.schema.json` | ações `abrirDialogoTrocarVarias` e `trocarVarias` |
| `Frontend/testes/casos/executor.js` | as duas ações (`dialogoDaTrocaNoCaso`, `linhaDoTempoDoCaso`) |
| `Backend/API.Testes/Infra/ExecutorDoBackend.cs`, `CasosDoKanbanTestes.cs` | `abrirDialogoTrocarVarias` (o recorte do Kanban) e `trocarVarias` (`TrocarVariasAsync`) |
| `Testes/casos/kanban/M02-33.json` a `M02-58.json`, `M02-66.json` | 27 casos |
| `specs/marcos/M02-kanban-diretor/spec.md` | coluna Teste dos 29 cenários |
| `specs/dominio/etapas-e-fluxo.md` | ETP-18, ETP-19 e ETP-20; "Onde está no código", "Dependências do cadastro" (Suporte), "Perguntas em aberto" (ETP-04 e ETP-07 também no lote) e "Última revisão" |
| `specs/mudancas/2026-12-02-kanban-resumo-por-colaborador/spec.md`, `2026-12-02-kanban-trocar-responsavel-varias/spec.md` | marcadas como implementadas no M02 |
| `specs/estado.md` | três linhas na "Próxima versão (changelog acumulado)" |
| `specs/convencoes/codigo.md` | "Ação em lote" cita `trocarVarias.js` ao lado do `moverVarias.js` |

Backend de produção e banco sem mudança (D2 (a)): o lote chama o `PUT api/projetos/tarefas/{id}/colaborador`
de sempre, uma vez por tarefa. O `schema.sql` não muda. `versao.js` não muda.

## Commits sugeridos (um por grupo de cenários, na ordem da spec)

O código das regras está num módulo só e o diálogo usa todas elas; por isso a parte de produção vai num
commit só, antes dos casos.

1. `feat(M02d): trocar o responsável de várias tarefas (ETP-19)`: `trocarVarias.js`,
   `DialogoTrocarResponsavelVarias.js`, `QuadroKanban.js`, `page.js`.
2. `test(M02d): ações do lote e casos do botão e do diálogo (M02-33 a M02-36)`: `camadas.json`,
   `caso.schema.json`, `executor.js`, `ExecutorDoBackend.cs`, `CasosDoKanbanTestes.cs` e os casos
   M02-33 a M02-36.
3. `test(M02d): quem pode e o que fica de fora (M02-37 a M02-42)`: os casos M02-37 a M02-42.
4. `test(M02d): seletor de responsável (M02-43 a M02-52)`: os casos M02-43 a M02-52.
5. `test(M02d): gravação e fim (M02-53 a M02-58, M02-66)`: os casos M02-53 a M02-58 e M02-66.
6. `docs(M02d): fechamento do M02 (ETP-18 a ETP-20, specs antigas, changelog)`: `spec.md` (coluna Teste),
   `etapas-e-fluxo.md`, as duas specs de `specs/mudancas/`, `estado.md`, `codigo.md` e estas notas.

## Premissas

1. **`podeConfirmarTroca({ escolhidoId, aEnviar, ignoradas })`.** O design diz "habilitado quando há
   escolhido e nenhuma riscada", mas M02-37, M02-38 e M02-48 confirmam com riscadas. Li como "não todas
   riscadas": habilita com alguém escolhido e pelo menos uma tarefa fora das riscadas (a enviar ou já com o
   escolhido). Por isso a função recebe também `ignoradas`: com `aEnviar` vazio só dá para saber se tudo
   ficou riscado (P5) ou tudo já estava com o escolhido (P7) olhando as ignoradas.
2. **`dialogoDaTroca`, a mais do que o design lista.** Junta as quatro regras do jeito que o diálogo as
   usa: as `alteraveis` (sem escolhido) dão o seletor; o escolhido que não está nas opções vale como seletor
   vazio (por exemplo, ao desmarcar "Mostrar todos os setores"); a separação é refeita com o escolhido
   que vale. O componente e o executor chamam a mesma função, sem repetir a ordem das chamadas.
3. **Ordem dos motivos:** Atendimento (ETP-04), permissão (ETP-03, o texto de `motivoParaNaoMover` com
   `etapaDestinoId: undefined`, como o `podeMoverTarefa`), etapa de teste com escolhido fora do Suporte
   (ETP-07) e só então "já está com o escolhido". Uma tarefa da etapa de teste que já está com um escolhido
   de fora do Suporte fica riscada, e não ignorada: nenhum cenário trata esse caso, e a ETP-19 lista as da
   etapa de teste entre as que ficam de fora.
4. **Etapa de teste pela flag** (`ehEtapaTeste`) e Suporte pelo nome (`ehSetorSuporte`, de
   `opcoesResponsavel.js`). Nenhuma dependência de nome nova: a do Suporte já existia; a linha de
   "Dependências do cadastro" diz agora o que ela faz no lote (M02-50, M02-51).
5. **Seletor sem nenhuma alterável** (todas riscadas, P5): mostra todos os setores, sem a caixinha. O
   confirmar continua desabilitado mesmo com alguém escolhido (M02-42 escolhe Bruno para provar).
6. **Seletor com setores diferentes, ou misturado:** `mostrarTodosSetores: true` e sem a caixinha
   (`podeMostrarTodosSetores: false`), como o `DialogoMoverTarefa`, que só mostra a caixinha com um setor
   comum. Com o setor comum, as opções vêm de `montarOpcoesColaboradores`, com os prefixos "Setor da tarefa
   · " e "Outros setores · " quando a caixinha está marcada.
7. **Aviso final:** os textos do design, com duas escolhas minhas: o singular ("1 tarefa passou para
   Bruno.") e o `tipo` `'info'` para o aviso da P7, que a página mostra com `toast.info`. Os outros tipos
   seguem o `avisoFinalDeMoverVarias` (`sucesso`, `erro`, `aviso`).
8. **Uma tarefa marcada** segue o mesmo caminho do lote (diálogo, `moverEmSequencia`, aviso final): ao
   contrário do mover, não há um caminho próprio para uma tarefa só.
9. **A seleção é limpa ao confirmar**, antes de os pedidos terminarem, como o mover várias faz
   (`handleConfirmarMover`); quando o aviso final aparece, ela já está limpa (M02-57). O botão "Trocar
   responsável" fica desabilitado enquanto um lote (de mover ou de trocar) está em andamento.
10. **Tarefas ignoradas** aparecem na lista do diálogo sem risco, com "— já está com <nome>" depois do
    título, para a pessoa entender por que não vão contar no aviso.
11. **O backend envia `entao.enviadas`**, obrigatório quando o `trocarVarias` tem parte do backend além do
    `servidor` ou declara `entao.servidor.historicos`. É o mesmo arranjo do `entao.pedido` do `abrirKanban`:
    o frontend confere que o diálogo envia essa lista, e o backend confere o que o servidor faz com ela. Se o
    backend mandasse todas as de `quando.tarefas`, a tarefa do Atendimento e a da etapa de teste seriam
    alteradas no servidor, que não confere ETP-04 e ETP-07 (#41), e o caso não mostraria o que a tela faz.
    `quando.recusadas` continua só no frontend, como no `moverVarias`.
12. **`entao.servidor.historicos` e `linhaDoTempo` (M02-58).** O backend devolve em `servidor.historicos`
    os eventos novos depois do lote (os mesmos de `historicos`). O frontend os passa por `acoesDoHistorico`,
    com os nomes do cadastro e o mesmo instante para todos os eventos de uma tarefa (a troca grava `P` e `A`
    com o mesmo `agora`; os casos do `trocarResponsavel` do M01 conferem `historicoNoMesmoInstante`).
13. **Partes a mais nos casos:** `responsavel` no `abrirDialogoTrocarVarias` (o escolhido que vale; `null`
    é o seletor vazio de M02-33) e `quando.mostrarTodosSetores` (a caixinha, M02-36). O executor recusa um
    `quando.responsavel` que o seletor não oferece, para o caso não escolher alguém que a tela não mostra.
14. **Personagens a mais, só no `dado`:** Bruno (Desenvolvimento), Duda (setor Comercial, M02-46) e Edu
    (Desenvolvimento, inativo, M02-36).
15. **Sem divergência entre a spec e o código** nos cenários do M02d: `TrocarColaborador` confere só
    ETP-03 (o não administrador troca tarefa sem responsável, M02-39, e é recusado na de outra pessoa,
    M02-55), não grava nada para o mesmo responsável, e com o cronômetro aberto grava `P` "Troca de
    colaborador" e depois `A` e zera o `DataHoraInicio` (M02-54).

## Cenários manuais (D4): passos para o testador

Tela: Projetos › Kanban, com pelo menos três tarefas fora do Atendimento.

**M02-31** (sem barra sem seleção).
1. Abrir o Kanban sem nenhuma tarefa marcada: não há a barra "N tarefas selecionadas" nem o botão
   "Trocar responsável".
2. Marcar uma tarefa e desmarcá-la (ou apertar Esc): a barra some de novo.

**M02-32** (o botão na barra).
1. Marcar uma tarefa pela caixinha do cartão (ou Ctrl+clique).
2. A barra "1 tarefa selecionada" tem o botão "Trocar responsável", antes de "Limpar seleção".
3. Com duas marcadas, a barra diz "2 tarefas selecionadas" e o botão continua lá.

**M02-57** (seleção limpa e o quadro atualizado).
1. Como administrador, marcar duas tarefas de pessoas diferentes e clicar em "Trocar responsável".
2. Escolher outra pessoa e confirmar.
3. Durante o lote aparece "Trocando N de 2…" acima do quadro; no fim, o aviso "2 tarefas passaram para
   <nome>.".
4. Quando o aviso aparece, nenhum cartão está marcado e a barra de seleção sumiu; os dois cartões mostram o
   novo responsável sem recarregar a página.

**Conferir também na tela** (os casos conferem a regra, não a tela; ADR 0002, item 2):
- o diálogo abre com o seletor vazio e o confirmar desabilitado (M02-33), e o confirmar habilita ao
  escolher alguém (M02-34);
- a tarefa do Atendimento, a de outra pessoa (entrando como quem não é administrador) e, escolhendo alguém
  de fora do Suporte, a da etapa de teste aparecem riscadas com o motivo (M02-37, M02-38, M02-48);
- só tarefas de outra pessoa: todas riscadas e o confirmar desabilitado (M02-42);
- todas na etapa de teste: só o Suporte no seletor, sem a caixinha (M02-43); tarefas do mesmo setor: a
  caixinha "Mostrar todos os setores" aparece (M02-45);
- confirmar com quem já é responsável de todas: aviso "Nenhuma tarefa precisou mudar: todas já estavam com
  <nome>." (M02-66);
- abrir o detalhe de uma tarefa trocada: "Adm passou a tarefa para <nome>" na linha do tempo (M02-58).

Escrever na coluna Teste: tela, passos e data.

## Conferência por mutação

**Frontend.** Cada mutação foi feita no código-fonte e conferida com `npx vitest run`; depois o arquivo
voltou ao original, e a suíte voltou a 149 de 149.

| Mutação | Casos que falharam |
|---|---|
| Atendimento não fica riscado (`trocarVarias.js`) | M02-37 |
| ETP-03 ignorado: qualquer um troca | M02-38, M02-42 |
| administrador sujeito a ETP-03 | M02-33 a M02-37, M02-40, M02-41, M02-45, M02-47 a M02-54, M02-57, M02-58, M02-66 |
| tarefa da etapa de teste sempre riscada | M02-49 |
| tarefa da etapa de teste nunca riscada | M02-48, M02-51 |
| etapa de teste pelo nome ("aprova") em vez da flag | M02-52 |
| tarefa já com o escolhido é enviada | M02-41, M02-66 |
| tarefa já com o escolhido vira riscada | M02-41, M02-66 |
| "Sem responsável" fica no seletor | M02-35, M02-36, M02-43 |
| todas no teste mostram todos os setores | M02-43, M02-44, M02-50 |
| sem o aviso de Suporte vazio | M02-44, M02-50 |
| misturadas seguem o setor comum | M02-47, M02-49, M02-51 |
| setor comum vira todos os setores | M02-35, M02-36, M02-45, M02-52 |
| setor comum sem a caixinha | M02-45, M02-52 |
| setores diferentes com a caixinha | M02-46, M02-47 |
| caixinha ignorada | M02-36 |
| confirmar só olha o escolhido | M02-42 |
| confirmar exige algo a enviar | M02-66 |
| confirmar sem escolhido | M02-33, M02-44, M02-50 |
| aviso da P7 sem o nome | M02-66 |
| aviso conta as falhas como trocadas | M02-55, M02-56 |
| aviso sem o motivo do servidor | M02-55, M02-56 |
| aviso sem o singular | M02-38, M02-41, M02-48 |
| Suporte reconhecido também por "atendimento" (`opcoesResponsavel.js`) | M01-80, M02-50, M02-51 |
| lote para na primeira falha (`moverVarias.js`) | M01-83, M02-55, M02-56 |
| troca mostrada como "assumiu a tarefa" (`acoesDoHistorico.js`) | M02-58 |

**Não pega:**

- **O escolhido fora das opções valer** (tirar a validação de `dialogoDaTroca`): o executor recusa um
  `quando.responsavel` que o seletor não oferece, então nenhum caso chega a esse estado. Na tela ele
  aparece ao desmarcar "Mostrar todos os setores" com alguém de outro setor escolhido. Cobrir pede um cenário
  ("desmarcar a caixinha com alguém de outro setor escolhido → o seletor volta a vazio") e uma ação que
  desmarque a caixinha depois de escolher.
- **A página e o quadro não usarem as funções** (o botão fora da barra, a seleção não limpa, o
  `moverEmSequencia` trocado por chamadas em paralelo): é ligação da tela, que o ADR 0002 deixa para a
  verificação manual; o revisor confere por leitura.

**Backend, por leitura (sem Docker nesta sessão):** os 27 casos são `Categoria=Banco` e valem pelo check
de CI do PR; `dotnet test --list-tests` lista os 27 no `[Theory]`. Pelo `ProjetosController.TrocarColaborador`:

- tirar a conferência de ETP-03 não é pega aqui (os casos do lote não enviam a tarefa de outra pessoa; a
  recusa é simulada no M02-55 e no M02-56), mas já é pega pelo M01-68;
- tirar o `P` "Troca de colaborador" ou gravá-lo depois do `A` derruba o M02-54 (`historicos`);
- não zerar o `DataHoraInicio` em `AtualizarColaboradorTarefaAsync` derruba o M02-54 (`cronometroAberto`);
- gravar algo com o mesmo responsável não é pego no lote (o diálogo não envia; M02-41 e M02-66 têm
  `historicos` vazios porque nada sai), mas é pego pelos casos do `trocarResponsavel` do M01;
- gravar `E` ou mudar a etapa na troca derruba o M02-53 (`historicos` com um evento só e `tarefas` com a
  etapa).

## Fechamento do marco (`aoConcluirMarco`)

- ETP-18, ETP-19 e ETP-20 entraram em `etapas-e-fluxo.md` com o texto da spec, seção 4 (a ETP-19 cita a
  P7), e os textos "do M02, que entra nesta spec no fechamento do marco" saíram de "Onde está no código".
- As duas specs antigas estão marcadas como implementadas, apontando para o M02.
- `specs/estado.md` ganhou as três linhas do changelog (o Resumo, a troca em lote e o filtro de Projeto
  removido). O resto do `estado.md` (em revisão, marco atual) fica para o orquestrador.
- A spec do marco continua `Aprovada`, como o handoff pede: vários cenários manuais ainda esperam a
  conferência na tela (M02-01, M02-02, M02-21, M02-22, M02-24 a M02-26, M02-31, M02-32, M02-57, M02-59 e
  M02-64).

## Para o testador e o revisor

- Sem Docker nesta sessão: os casos de banco do M02d não rodaram aqui.
- Trocar os filtros continua limpando a seleção (`chaveFiltros`); a troca em lote não mexe nisso.
- O progresso usa o mesmo `progressoLote` do mover várias, agora com o verbo ("Movendo" ou "Trocando").
