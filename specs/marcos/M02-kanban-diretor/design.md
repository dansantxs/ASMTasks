# Design — M02: Kanban do diretor: resumo por colaborador e etapa, troca de responsável em lote

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #63, com #17, #18 e #38.

Notas de leitura do código: [notas/arquiteto.md](notas/arquiteto.md).

## 1. Decisões

O G2 (merge deste PR) registra a escolha de cada D. Já decidido por Daniel em 23/12/2026: P1 a
P7 da spec (seção 5; a P7, lote em que nenhuma tarefa precisa mudar, foi levantada neste
design). Peso dado em todas as D: a issue #43 (regras de negócio no servidor) vem
depois deste marco, e o que se escolhe aqui não pode dificultar levar as regras para lá.

1. **D1 — Onde o resumo é calculado (ETP-18)**

   Fato do código que decide: o quadro **não** tem as tarefas de que o resumo precisa. O
   `GET api/projetos/kanban` já filtra pelo colaborador no servidor (`ObterTarefasKanbanAsync`,
   `colaboradorIds`), e o resumo ignora esse filtro (M02-16, M02-17). Para quem não é
   administrador, o quadro abre só com as tarefas dele.

   - (a) No frontend, por uma função pura, a partir de uma segunda leitura do **mesmo endpoint**
     do quadro, com o filtro de cliente e sem o de colaborador — **recomendado**, porque:
     sem mudança no backend nem no banco; o resumo conta exatamente o que o quadro mostraria com
     esses filtros (mesmo SQL, mesmo `p.Ativo = 1 AND p.Concluido = 0`, M02-20 e M02-23 por
     construção); a divisão Reservado / Em elaboração usa o `elaboracaoJaIniciada` que o
     servidor já calcula e a mesma `faixasDaColuna` da coluna (P1, ETP-09); a chave da query fica
     sob `['kanban-tarefas', …]`, que mover e trocar já invalidam (M02-24), e é a mesma chave do
     quadro quando ele está sem filtro de colaborador (o React Query não pede duas vezes). Para a
     #43 é o caminho do ADR 0002, item 6: a regra fica numa função pura, que o executor dos casos
     chama; levar para o servidor é implementar a ação no backend e trocar a camada no
     `camadas.json`, sem reescrever os casos. A leitura só acontece com o painel aberto.
   - (b) Endpoint novo (`GET api/projetos/kanban/resumo?clienteIds=`), com as contagens em SQL:
     adianta parte da #43, mas põe em SQL agora regras de tela (ordem do quadro com a etapa final
     por último, "Sem responsável" no fim, ordem alfabética com a colação do `pt-BR`, a faixa
     Reservado pelo nome da etapa) e soma um DAO, um DTO e casos de banco ao marco. O resumo só lê:
     não há permissão nem gravação a proteger no servidor, que é o motivo da #43.
   - (c) O quadro passa a carregar tudo (só com o filtro de cliente) e filtra o colaborador na
     tela; o resumo usa os mesmos dados: uma leitura só, mas tira do servidor um filtro que hoje é
     dele, no sentido contrário ao da #43, e quem não é administrador passa a baixar o quadro
     inteiro a cada 30 s.

2. **D2 — Como o lote chama a API (ETP-19)** (→ convenção nova em
   [`specs/convencoes/codigo.md`](../../convencoes/codigo.md), Frontend, "Ação em lote")

   - (a) Uma chamada por tarefa ao endpoint de uma tarefa só (`PUT api/projetos/tarefas/{id}/colaborador`),
     em sequência, pela `moverEmSequencia` que o mover várias já usa — **recomendado**, porque é o
     que a ETP-19 pede ("cada tarefa é trocada como se fosse sozinha (ETP-17), uma depois da
     outra; uma falha não interrompe as outras"): permissão (ETP-03), `P` "Troca de colaborador"
     com o cronômetro aberto (M02-54), "mesmo responsável não grava nada" e o histórico saem do
     código que já existe e já tem caso (M01). Para a #43 é o melhor: quando a #41 puser ETP-04 e
     ETP-07 no `TrocarColaborador`, o lote passa a ser conferido no servidor sem mudar nada. Sem
     backend novo no marco.
   - (b) Endpoint em lote (`PUT api/projetos/tarefas/colaborador` com a lista): um pedido só, mas
     repete a permissão e o histórico do `TrocarColaborador`, tem de decidir o que fazer com a
     falha parcial (tudo ou nada, contra a ETP-19) e, na #43, seriam dois lugares a receber as
     mesmas regras.
   - (c) Endpoint em lote que chama a mesma rotina por tarefa no servidor: evita a repetição de
     (b), mas troca a resposta de erro por tarefa (que o aviso final usa, M02-55) por um formato
     novo, e o marco passa a ter backend e casos de banco sem necessidade.

   Vale além do marco: outras ações em lote (fora do escopo da spec: excluir, prioridade, iniciar,
   pausar) seguiriam o mesmo padrão. Por isso vira item de convenção no mesmo PR.

3. **D3 — Onde ficam as funções puras novas**

   - (a) Um módulo por regra em `Frontend/src/app/projetos/kanban/utils/`, ao lado dos que já
     existem — **recomendado**, porque cada módulo vira, na #43, um ponto só a levar ao servidor, e
     o executor importa cada um como já faz com `regrasMover.js` e `moverVarias.js`:
     - `resumoKanban.js` (ETP-18): a tabela, a divisão da elaboração, o filtro ao clicar numa
       linha e a preferência do painel no navegador;
     - `trocarVarias.js` (ETP-19): o que fica de fora e por quê, o seletor e o aviso final; usa
       `opcoesResponsavel.js`, `setorComumDasTarefas` (`regrasMover.js`) e `moverEmSequencia`;
     - `filtrosKanban.js` (ETP-20): filtros iniciais e padrão, "Limpar filtros", a cascata
       cliente → colaborador, a lista de clientes e os parâmetros do pedido;
     - `colunasDoQuadro.js`: a ordem das colunas (`etapasDoQuadro`, hoje dentro do
       `QuadroKanban`) e as tarefas por coluna, usadas pelo quadro e pelo resumo, para o resumo
       ter "a ordem do quadro" (M02-03) por construção.
   - (b) Tudo em `regrasMover.js`: um arquivo só, mas mistura mover, resumo e filtros num módulo
     que já tem 150 linhas.
   - (c) Em `Frontend/src/utils/`: é a pasta das regras que mais de uma tela usa
     (`situacaoTarefa.js`, `nomeCliente.js`); nenhuma destas sai do Kanban.

4. **D4 — Ações novas dos casos e camada de cada parte** (ADR 0002, itens 7 e 8)

   - (a) Ações novas no formato do ADR 0002, com a regra conferida no frontend e o que o servidor
     devolve conferido no backend (`entao.servidor`); o que é só presença ou posição na tela fica
     com verificação manual — **recomendado**, porque segue o ADR (Vitest em `node`, sem jsdom) e a
     #43 troca só a camada. Ações (detalhe das partes em "Decisões de implementação"):

     | Ação | Frontend | Backend | Cenários |
     |---|---|---|---|
     | `abrirResumo` | `colunas`, `linhas`, `totais`, `mensagem` | `servidor` (o `GET api/projetos/kanban` com o filtro de cliente do caso, sem o de colaborador) | M02-03 a M02-20, M02-27 a M02-30 |
     | `escolherNoResumo` | `filtros`, `painelAberto` | — | M02-21, M02-22 |
     | `abrirKanban` | `painelResumoAberto`, `filtros`, `pedido` | `servidor` | M02-01 (painel fechado), M02-25, M02-26, M02-63 |
     | `filtrarQuadro` | `opcoesColaborador`, `opcoesCliente`, `filtros`, `limparVisivel`, `pedido` | `servidor` | M02-60, M02-61, M02-62, M02-65, M02-67 |
     | `carregarKanban` (existe) | parte nova `cartoes` (quantos cartões por coluna) | `servidor` com `quando.filtros` | M02-23 |
     | `abrirDialogoTrocarVarias` | `tarefas`, `riscadas`, `opcoes`, `semResponsavel`, `mostrarTodosSetores`, `podeMostrarTodosSetores`, `aviso`, `confirmarHabilitado` | `servidor` | M02-33 a M02-36, M02-42 a M02-47, M02-50 a M02-52 |
     | `trocarVarias` | `dialogo`, `enviadas`, `trocadas`, `aviso`, `linhaDoTempo` | `tarefas`, `historicos`, `servidor` | M02-37 a M02-41, M02-48, M02-49, M02-53 a M02-58, M02-66 |

     Verificação manual (tela, passos e data na coluna Teste): M02-02 (painel acima do quadro), o
     botão "Resumo" de M02-01, M02-24 (o resumo se atualiza sem reabrir), M02-31 e M02-32 (barra de
     seleção), a seleção limpa de M02-57, M02-59 (barra sem o filtro de Projeto) e M02-64 (texto do
     tour). Os cenários que olham o diálogo **e** o que acontece ao confirmar (M02-37, M02-38,
     M02-48, M02-66) usam `trocarVarias`, que devolve também o diálogo (`dialogo`, com
     `confirmarHabilitado`), como o `moverVarias` do M01: um arquivo só por cenário.

     **Como os manuais são conferidos:** o testador do PR que entrega o cenário faz os passos na
     tela e escreve na coluna Teste a tela, os passos e a data (`specs/processo.md`, seção
     Testes). M02-01 e M02-57 levam as duas coisas na coluna: o caso automático da parte de regra
     e o passo manual da parte de tela. O M02-24 depende de a leitura do resumo usar uma chave sob
     `['kanban-tarefas']`, que mover e trocar já invalidam (decisões de implementação, "Consulta
     do resumo"): o passo manual move uma tarefa com o painel aberto e confere que o número muda
     sem fechar o painel, e o revisor confere a chave no código.
   - (b) Testes de componente com jsdom para os cenários de tela: cobriria M02-01, M02-02, M02-31,
     M02-32 e M02-59, mas contraria o ADR 0002, item 2 (sem jsdom), e pediria ADR novo.
   - (c) Testes escritos à mão em `Frontend/testes/*.test.js` para as funções novas: contraria o
     ADR 0002, item 7 (regra de negócio por caso), e não sobrevive à #43.

5. **D5 — Como tirar o filtro de Projeto sem quebrar a cascata (ETP-20, #38)**

   Hoje a cascata está em `kanban/page.js` (`colaboradoresParaFiltro`, `projetosParaFiltro`,
   `handleAlterarFiltros`), lê as tarefas de `GET api/projetos` e trata cliente e projeto juntos.

   - (a) Tirar o Projeto só da tela e extrair a cascata, sem o ramo de projeto, para
     `filtrosKanban.js`, com casos (M02-60 a M02-62) que conferem a cascata pela função que a
     página chama; o `api/kanban.js` deixa de mandar `projetoIds`; o backend fica como está (o
     parâmetro `projetoIds` do `GET api/projetos/kanban` continua aceito e sem uso) —
     **recomendado**, porque a cascata é testada antes de qualquer outra mudança no `page.js`, o
     contrato da API não muda (uma aba aberta com o código antigo continua funcionando) e o marco
     fica sem mudança no backend. O parâmetro sem uso fica anotado para a #43, que vai mexer
     nesse endpoint de qualquer forma.
   - (b) Como (a), e também tirar `projetoIds` do `ObterKanban` e do `ObterTarefasKanbanAsync`:
     API mais limpa, mas põe backend num PR de tela; o ASP.NET ignora parâmetro desconhecido, e um
     pedido antigo passaria a vir sem o filtro, sem erro.
   - (c) Esconder o filtro e manter o estado `projetoIds` vazio: muda menos linhas, mas deixa a
     cascata com um ramo morto e sem teste.

6. **D6 — Divisão em PRs** (só deste marco)

   - (a) Quatro PRs, alinhados às tabelas da spec (seção 3): filtros (7 cenários), resumo:
     tabela e bordas (19), resumo: filtros e navegação (11), troca em lote (29) — **recomendado**,
     porque o filtro de cliente (M02a) vem antes do resumo, que o usa; o resumo fica em dois PRs
     revisáveis; e a troca em lote fica num PR só, porque o seletor (ETP-07, ETP-08), a permissão
     (ETP-03, ETP-04) e a gravação são o mesmo diálogo: separar deixaria a `main`, entre um merge e
     outro, com um lote que põe qualquer pessoa na etapa de teste.
   - (b) Cinco PRs, com a troca em lote dividida em diálogo e gravação (M02-31 a M02-42 e M02-53 a
     M02-58) e seletor (M02-43 a M02-52): PRs menores, com o buraco de ETP-07 descrito em (a)
     entre os dois merges.
   - (c) Três PRs (filtros, resumo inteiro com 30 cenários, lote): menos PRs, e um resumo grande
     para revisar numa sentada.

Decisões de implementação (sem portão):

- **Banco e backend de produção:** sem mudança (D1, D2, D5 (a)). O `schema.sql` não muda.
- **Consulta do resumo** (M02b): no `kanban/page.js`, `useQuery` com a chave
  `['kanban-tarefas', { colaboradorIds: [], clienteIds }]`, `getTarefasKanban({ clienteIds })`,
  `enabled` só com o painel aberto e o mesmo `refetchInterval` de 30 s do quadro. No M02b,
  `clienteIds` é sempre `[]` (o resumo ainda não segue o filtro de cliente); o M02c passa o
  `filtros.clienteIds`. A forma da chave é a mesma do `filtros` do quadro depois do M02a
  (`{ colaboradorIds, clienteIds }`), para o React Query reaproveitar a leitura quando os dois
  coincidem.
- **`resumoKanban.js`** (cada função com o comentário de ETP-18):
  - `montarResumoDoKanban({ tarefas, etapas })` → `{ colunas, linhas, totais, mensagem }`. Colunas:
    `etapasDoQuadro(etapas)` sem a etapa final (M02-03, M02-14, M02-29, M02-30). Tarefa sem etapa
    (Atendimento), na etapa final ou numa etapa que não virou coluna não entra (M02-05, M02-06,
    M02-14). Linhas pelo `colaboradorResponsavelId`, com o nome do `colaboradorResponsavelNome` da
    própria tarefa (o inativo aparece, M02-15), em ordem `localeCompare` `pt-BR` com
    `sensitivity: 'base'` (como os filtros), e a linha "Sem responsável" (id 0, o mesmo sentinela
    do filtro) por último (M02-09). Cada célula traz `quantidade` e `texto` ("—" para zero,
    M02-11); na coluna da etapa de elaboração, `divisao` com as faixas de `faixasDaColuna`
    (`situacaoTarefa.js`), as duas sempre listadas, mesmo com zero, para somarem o número (M02-12,
    P1). A faixa vem só do `elaboracaoJaIniciada`, e não do status: em andamento, pausada e ociosa
    caem em "Em elaboração" (o caso do M02-12 declara `statusAtual` e `elaboracaoJaIniciada` em
    `entao.servidor`, para o backend provar os três status); nas outras colunas e com a etapa renomeada, sem `divisao` (M02-13, M02-28). Sem nenhuma
    tarefa nas colunas, `mensagem: 'Nenhuma tarefa em aberto.'` e sem linhas (M02-27, P3).
  - `filtrosAoEscolherNoResumo(filtros, colaboradorId)` → filtros com `colaboradorIds: [id]` e os
    demais como estavam (M02-21; id 0 em M02-22, P4). A página fecha o painel.
  - `painelResumoInicial(armazenamento)` e `gravarPainelResumo(armazenamento, aberto)`, com o
    `localStorage` injetado (o executor passa um falso). Chave `asm_kanban_resumo_aberto`; sem
    valor, ou valor corrompido, o painel começa fechado (M02-01, convenção de `localStorage`).
- **`trocarVarias.js`** (ETP-19, com ETP-03, ETP-04, ETP-07 e ETP-08 nos comentários):
  - `separarParaTrocar(tarefas, { ehAdmin, colaboradorLogadoId, escolhidoId, etapas, colaboradores }, motivo)`
    → `{ alteraveis, riscadas: [{ tarefa, motivo }], ignoradas, aEnviar }`. Ordem dos motivos:
    Atendimento, "Em Atendimento a tarefa não tem responsável" (ETP-04, também para o
    administrador, M02-37); quem não pode, o texto de `motivoParaNaoMover` ("está com Ana",
    ETP-03, M02-38), sem o ramo de Atendimento de ETP-15, que aqui não se aplica; escolhido fora
    do Suporte e tarefa na etapa de teste (flag), "Na etapa de teste, só o Suporte" (ETP-07,
    M02-48, M02-51). Já com o escolhido: `ignoradas`, fora de `aEnviar` e sem motivo (M02-41).
    `motivo` injetável, como em `separarPorPermissao`.
  - `seletorDaTroca({ alteraveis, etapas, colaboradores, mostrarTodosSetores })` →
    `{ opcoes, mostrarTodosSetores, podeMostrarTodosSetores, aviso }`, sobre as `alteraveis` (as
    que não ficaram de fora por ETP-03 e ETP-04): todas no teste, só o Suporte, com o aviso de
    `avisoSuporteVazio` quando ninguém ativo (M02-43, M02-44, M02-50); nenhuma no teste, o setor
    comum com a opção de todos (M02-45, M02-52) ou todos quando os setores diferem (M02-46);
    misturadas, todos (M02-47). Sem a opção "Sem responsável" (M02-35): reaproveita
    `montarOpcoesSuporte` e `montarOpcoesColaboradores` e tira a de valor `''`. Só os ativos, pela
    `colaboradoresAtivos` que a página já passa (M02-36).
  - `podeConfirmarTroca({ escolhidoId, aEnviar, ignoradas })`: desabilitado sem escolhido
    (M02-33) ou com todas riscadas (M02-42, P5); habilitado quando há escolhido e nem todas
    estão riscadas (M02-37, M02-38, M02-48), mesmo com `aEnviar` vazio porque todas já estão
    com o escolhido (M02-66, P7). `dialogoDaTroca` junta as regras do diálogo (riscadas,
    opções, confirmar) para a página e os testes. Corrigido no M02d: o texto aprovado dizia
    "nenhuma riscada", o que contradizia os cenários.
  - `avisoFinalDaTroca({ total, falhas, nomeEscolhido })`, no molde de `avisoFinalDeMoverVarias`:
    `"<n> tarefas passaram para <nome>."`, `"<n> de <total> passaram para <nome>. Não foi possível
    trocar: <título> (<motivo do servidor>)"` e `"Nenhuma tarefa foi trocada. <título> (<motivo>); …"`
    (M02-55, M02-56). `total` conta só as enviadas (M02-41). Com nada enviado (todas ignoradas),
    nenhum pedido sai e o aviso é `"Nenhuma tarefa precisou mudar: todas já estavam com <nome>."`
    (M02-66, P7).
- **Tela do lote** (M02d): botão "Trocar responsável" na barra de seleção do `QuadroKanban`
  (M02-32); diálogo novo `kanban/components/DialogoTrocarResponsavelVarias.js`, no molde do
  `DialogoMoverTarefa` (lista com as riscadas e o motivo, seletor `Combobox`, "mostrar todos os
  setores"); `kanban/page.js handleTrocarVarias` chama `moverEmSequencia` com
  `trocarColaboradorTarefa` por tarefa, mostra o progresso ("Trocando 1 de 3…"), invalida
  `['kanban-tarefas']` e `['tarefa-historico']`, mostra o aviso e limpa a seleção (M02-57).
- **Tela do resumo** (M02b): botão "Resumo" na barra de `FiltrosKanban` (M02-01); painel
  `kanban/components/ResumoKanban.js` entre a barra de filtros e o quadro (M02-02), com a divisão
  da elaboração no `title` ou num `Tooltip` da célula; clicar no nome chama
  `filtrosAoEscolherNoResumo` pelo `handleAlterarFiltros` e fecha o painel (M02c).
- **`filtrosKanban.js`** (ETP-20; extração sem mudar comportamento, além de tirar o Projeto):
  `filtrosIniciais(colaboradorLogadoId)` e `filtrosPadrao({ ehAdmin, colaboradorLogadoId })` sem
  `projetoIds`; `temFiltroAtivo(filtros, { ehAdmin, colaboradorLogadoId })` (o "Limpar filtros" de
  M02-62); `filtrosPadrao` dá, ao limpar, só o colaborador logado para quem não é administrador
  (M02-62) e nenhum colaborador escolhido ("Todos") para o administrador (M02-67), como o
  `FiltrosKanban.limpar` de hoje, enquanto `filtrosIniciais` abre com o logado para os dois; `projetosAtivosDoKanban(projetos)`; `clientesParaFiltro(clientes, projetosAtivos,
  exibicao)`, que passa a usar `nomeClienteDoCadastro` (`utils/nomeCliente.js`), como pede a
  convenção, com o mesmo resultado do código de hoje (M02-65); `colaboradoresParaFiltro({
  colaboradores, tarefas, projetosAtivos, clienteIds })` (M02-60, M02-61); e
  `parametrosDoKanban(filtros)`, que o `getTarefasKanban` usa para montar o pedido (M02-63). O
  `FiltrosKanban` perde o seletor de Projeto e a página perde `projetosParaFiltro` e o descarte de
  projetos em `handleAlterarFiltros`. Texto do tour: "Filtre as tarefas por **colaborador** ou
  **cliente**…" (M02-64).
- **`colunasDoQuadro.js`:** `etapasDoQuadro(etapas)` (as ativas, por `ordem`, a final por último:
  o `useMemo` de hoje do `QuadroKanban`) e `tarefasPorColuna(tarefas, colunas)` (o agrupamento por
  `etapaId`, sem a ordenação dos cartões). Extraídas no M02b, sem mudar comportamento; o quadro e o
  resumo chamam as mesmas.
- **Casos:** área `Testes/casos/kanban/`, um arquivo por cenário (`M02-NN.json`). Bruno, Duda, o
  setor Comercial e os clientes Alfa e Beta entram no `dado` de cada caso, e não no
  `cadastro-padrao.json`, para não mudar as listas de opções conferidas nos casos do M01.
- **Formato dos casos (`caso.schema.json`):** `projetos.<chave>.ativo` (padrão `true`, M02-20);
  `quando.filtros` (`colaboradores`, `clientes`, com `semResponsavel` para o id 0) nas ações que
  leem o Kanban; `quando.painelAntes` em `abrirKanban` (a sequência "abrir"/"fechar" gravada no
  armazenamento falso antes de voltar à tela, M02-25, M02-26); `quando.responsavel` e
  `quando.recusadas` em `abrirDialogoTrocarVarias` e `trocarVarias` (a recusa do servidor simulada
  no frontend, como em M01-83; M02-55, M02-56); `entao.servidor.historicos` em `trocarVarias`, os
  eventos que a API devolve depois do lote, que o backend confere (D8) e o frontend usa como
  entrada de `acoesDoHistorico` para a parte `linhaDoTempo` (M02-58).
- **Executor do backend:** `RecorteDoKanbanAsync` passa a aceitar os filtros do caso
  (`clienteIds`, `colaboradorIds`) na query; o recorte implícito aplica os mesmos filtros e tira
  as tarefas de projeto inativo. Sem filtro e com `ativo` no padrão, os casos do M01 dão o mesmo
  resultado. `trocarVarias` envia um `PUT api/projetos/tarefas/{id}/colaborador` por tarefa de
  `quando.tarefas` que o caso manda enviar, na ordem, como o `moverVarias` faz com o de mover, e
  devolve `tarefas` e `historicos`.
- **Dependências do cadastro** (`etapas-e-fluxo.md`, regra de revisão do projeto): o M02b acrescenta
  à linha da etapa de elaboração "e a divisão Reservado / Em elaboração do resumo"; o M02d, à do
  setor Suporte, "e, no lote, o seletor fica vazio e as tarefas da etapa de teste ficam riscadas".
  Nenhuma dependência de nome nova: as duas reaproveitam `ehEtapaElaboracao` e `ehSetorSuporte`.

Riscos:

- **Carga do `GET api/projetos/kanban`:** a consulta tem subconsultas por tarefa (status, último
  responsável). Com o painel aberto, quem tem filtro de colaborador faz duas leituras a cada 30 s.
  Mitigação: a leitura do resumo só com o painel aberto, e a mesma chave quando os filtros
  coincidem. Se pesar, a #43 pode trazer o endpoint de contagem (D1 (b)).
- **Servidor não confere ETP-04 e ETP-07 na troca** (#41): como na troca de uma tarefa só, o lote
  confia na tela para essas duas; um pedido feito fora da tela passa. Fora do escopo (spec, seção 3).
- **Quadro desatualizado:** entre a marcação e o confirmar, outra pessoa pode pegar a tarefa; o
  servidor recusa (ETP-03) e o aviso final mostra a recusa (M02-55).
- **Extrações no `page.js` e no `QuadroKanban`:** `filtrosKanban.js` (M02a) e `colunasDoQuadro.js`
  (M02b) mudam código que o quadro inteiro usa. Os casos do M01 (`arrastar`, `carregarKanban`,
  `moverVarias`) continuam rodando e pegam uma mudança na ordem das colunas ou na cascata.
- **M02d grande (29 cenários):** fica num PR só, pelo motivo da D6 (separar o seletor deixaria a
  `main` com um lote que põe qualquer pessoa na etapa de teste). Para caber numa revisão, o
  revisor e o testador trabalham por grupo de cenários da spec: botão e diálogo (M02-31 a M02-36),
  quem pode (M02-37 a M02-42), seletor (M02-43 a M02-52) e gravação e fim (M02-53 a M02-58,
  M02-66); o desenvolvedor faz os commits na mesma ordem.
- **Trocar os filtros limpa a seleção** (comportamento de hoje, `chaveFiltros`): clicar num nome
  do resumo com tarefas marcadas desmarca todas. Sem mudança; anotado para o testador.

Fora do que o design faz (além da seção 3 da spec): endpoint de resumo (D1 (b)), tirar
`projetoIds` da API (D5 (b)) e unificar a fonte da cascata (`GET api/projetos`) com a leitura do
resumo.

### Lote em que nada precisa mudar (P7)

Levantado neste design (era a Q1) e decidido pelo Daniel em 23/12: a spec registra a decisão P7
e o cenário M02-66, no PR M02d. O design segue a P7 em `podeConfirmarTroca` e `avisoFinalDaTroca`.

## 2. Impacto nos documentos

- `specs/README.md`: nenhum (a linha de `etapas-e-fluxo.md` já existe).
- `Backend/Database/schema.sql`: nenhum. Sem mudança de banco no marco.
- `GUIA-POWERSHELL.md`: nenhum (sem comando novo).
- `README.md`: nenhum (não descreve as telas).
- `CLAUDE.md` (`regrasDoProjeto`): nenhum. A dependência de nome continua a mesma; só a lista do que
  ela afeta cresce, em `etapas-e-fluxo.md`.
- `specs/processo.md`: nenhum.
- `.claude/fabrica.json`: nenhum.
- `specs/convencoes/codigo.md`: item novo "Ação em lote" em Frontend (D2), neste PR.
- `specs/convencoes/commit.md` e `pr.md`: nenhum.
- ADR: nenhum novo. As D seguem o ADR 0001 e o ADR 0002 (conferência abaixo).
- `specs/dominio/etapas-e-fluxo.md`:
  - "Onde está no código", em cada PR: `filtrosKanban.js` (M02a); `resumoKanban.js`,
    `colunasDoQuadro.js` e `ResumoKanban.js` (M02b); `DialogoTrocarResponsavelVarias.js` e
    `trocarVarias.js` (M02d); os casos `Testes/casos/kanban/M02-*`.
  - "Dependências do cadastro": M02b (elaboração) e M02d (Suporte), ver acima.
  - No último PR (`aoConcluirMarco`): as regras ETP-18, ETP-19 e ETP-20 da spec, seção 4, com a
    P7 citada na ETP-19; "Última revisão" atualizada.
- `specs/dominio/comissao.md`: nenhum.
- `specs/mudancas/2026-12-02-kanban-resumo-por-colaborador/spec.md` e
  `2026-12-02-kanban-trocar-responsavel-varias/spec.md`: marcadas como implementadas, apontando
  para o M02, no último PR (`aoConcluirMarco`).
- `specs/estado.md`: no último PR, as linhas do changelog na "Próxima versão" (resumo no Kanban,
  troca de responsável em lote, filtro de Projeto removido do Kanban).
- `Testes/casos/caso.schema.json` e `Testes/casos/camadas.json`: ações e campos novos (D4), em cada
  PR que os usa.
- `Frontend/src/versao.js`: nenhum (regra do projeto).

### Conferência contra os ADRs

- **ADR 0001** (fábrica agêntica): spec e design no mesmo PR, `specs/dominio/` como fonte da
  verdade, regras novas com ID. Sem conflito.
- **ADR 0002** (testes): item 2, sem jsdom, por isso a verificação manual dos cenários só de tela
  (D4 (a)); item 6, regra em função pura chamada pelo componente (D3); item 7, casos em JSON com a
  camada no `camadas.json` (D4); item 8, o que o servidor devolve em `entao.servidor` (resumo,
  diálogo e lote); item 9, nome do teste gerado do caso. As extrações (`filtrosKanban.js`,
  `colunasDoQuadro.js`) vão no PR do teste e não mudam comportamento (item 6). Sem conflito.

## 3. Divisão em PRs

Cada PR contra a `main`, sem empilhar, com testes e CI verde. Dependências: M02b depende do M02a
(o resumo lê `filtros.clienteIds` na forma nova e mexe no mesmo `page.js`); M02c depende do M02b;
M02d não depende dos outros na regra, mas mexe no `page.js` e no `QuadroKanban`, e vai por último
para não brigar com as extrações. Ordem: a, b, c, d.

| PR | Branch | Entrega | Cenários |
|---|---|---|---|
| M02a | `feat/M02a-filtros-sem-projeto` | ETP-20: `filtrosKanban.js` (extração da cascata, filtros iniciais e padrão, clientes pelo `nomeCliente.js`, parâmetros do pedido, "Limpar filtros" de cada perfil), sem o filtro de Projeto na barra, na página e no pedido; texto do tour; ações `filtrarQuadro` e `abrirKanban` (filtros e pedido) | M02-59 a M02-65, M02-67 |
| M02b | `feat/M02b-resumo` | ETP-18, a tabela: botão "Resumo" e painel acima do quadro, `resumoKanban.js` (`montarResumoDoKanban`), `colunasDoQuadro.js` (extração do `QuadroKanban`), a leitura sem filtro de colaborador; ação `abrirResumo` e `projetos.ativo` no formato dos casos; "Dependências do cadastro" (elaboração) | M02-01 a M02-15, M02-27 a M02-30 |
| M02c | `feat/M02c-resumo-filtros` | ETP-18 com os filtros: a leitura do resumo passa a seguir o filtro de cliente, clicar num nome ou em "Sem responsável" filtra o quadro e fecha o painel, o navegador lembra o painel; ações `escolherNoResumo`, `abrirKanban` (painel), `quando.filtros` no `abrirResumo` e no `carregarKanban` (`cartoes`) | M02-16 a M02-26 |
| M02d | `feat/M02d-trocar-responsavel-varias` | ETP-19: botão na barra de seleção, `DialogoTrocarResponsavelVarias.js`, `trocarVarias.js`, `handleTrocarVarias`; ações `abrirDialogoTrocarVarias` e `trocarVarias` nos dois executores; "Dependências do cadastro" (Suporte). Fecha o marco | M02-31 a M02-58, M02-66 |

Total: 8 + 19 + 11 + 29 = 67 cenários, cada um em um PR.

O último PR é o **M02d**. É ele que marca a spec `Concluída`, roda `aoConcluirMarco` (ETP-18 a
ETP-20 em `etapas-e-fluxo.md`, as duas specs antigas marcadas como implementadas, as linhas do
changelog em `specs/estado.md`) e fecha a issue #63 (`Closes #63`; as issues #17, #18 e #38 também,
na mesma descrição). Se a ordem mudar no G3, quem fecha é o último a ser mesclado.

## 4. Registro

Uma linha por PR: o que entrou e as decisões não óbvias que surgiram na implementação.

- 23/12 — rascunho (arquiteto). Títulos das tabelas da spec passaram a nomear o PR de cada grupo.
  Q1 aberta (cenário que falta no lote).
- 23/12 — devolução do `/fabrica:plano` (Daniel: "Todos"): Q1 virou a P7 da spec, com o M02-66
  (M02d); M02-67 novo (Limpar do administrador, M02a); M02-12 com os três status; revisão do M02d
  por grupo de cenários; como os cenários manuais são conferidos.
- 23/12 — M02a (PR #66): `filtrosKanban.js` e o Kanban sem o filtro de Projeto; ações `abrirKanban`
  e `filtrarQuadro` (`painelResumoAberto` fica para o M02c). Além das partes previstas: `quadro`
  (a lista inteira, para ver tarefa a mais), `limparVisivelAntes` e `opcoesColaboradorAntes`;
  `entao.pedido` é obrigatório, e o backend lê o quadro com ele; `quando.variacoes` só troca
  `exibicaoNomeCliente`; o montador do frontend passou a montar `clientes` e `projetos`. Desvio da
  D4 (a): M02-59 e M02-64 conferidos só por leitura de código; falta conferir na tela.
- 23/12 — M02b (PR #67): `colunasDoQuadro.js` (extraído do `QuadroKanban`), `resumoKanban.js`,
  `ResumoKanban.js` e o botão "Resumo"; ação `abrirResumo`, com a parte `quadro`, e `projetos.ativo`
  nos casos. O resumo ainda não segue o filtro de cliente, e o executor repete o filtro da página:
  extrair `filtrosDoResumo` no M02c. O M02-03 cadastra as etapas fora de ordem. Desvio da D4 (a):
  M02-01 e M02-02 conferidos só por leitura do código; falta conferir na tela. Falha na primeira
  leitura mostra mensagem própria ("Não foi possível carregar o resumo."), e não a do M02-27.
- 24/12 — M02c (PR #68): `filtrosDoResumo` compartilhada pela página e pelo executor;
  `escolherNoResumo` e painel lembrado (`asm_kanban_resumo_aberto`; fechar clicando num nome também
  grava fechado; só o nome é clicável). Nos casos: `pedido` em `abrirResumo`; `cartoes`, `pedido` e
  `quadro` em `carregarKanban`; `painelResumoAberto`, `painelAntes` e `variacoes.painelGuardado` em
  `abrirKanban`; `quando.escolher`. Desvio da D4 (a): M02-21, 22, 24, 25 e 26 conferidos só por
  leitura do código; falta a tela.
- 24/12 — M02d (PR #69): `trocarVarias.js` (`dialogoDaTroca`, `podeConfirmarTroca`,
  `avisoFinalDaTroca`) e `DialogoTrocarResponsavelVarias.js`; uma chamada por tarefa via
  `moverEmSequencia` (D2), sem mudança no backend de produção. Nos casos: ações
  `abrirDialogoTrocarVarias` e `trocarVarias`, parte `responsavel`, `quando.mostrarTodosSetores` e
  `entao.enviadas`, que o backend usa como entrada (como o `entao.pedido`) e o frontend confere.
  **Para o decisor decidir:** (1) quatro testes em código (`Frontend/testes/trocarVarias.test.js`),
  fora do formato de caso (ADR 0002, item 7; D4 (c)); (2) cenários de tela conferidos só por
  leitura do código (desvio da D4 (a)): M02-01, 02, 21, 22, 24, 25, 26, 31, 32, 57, 59 e 64,
  a conferir na tela antes do merge. Fechamento do marco: ETP-18 a ETP-20 em `etapas-e-fluxo.md`,
  as duas specs antigas marcadas como implementadas, changelog em `estado.md`; spec `Concluída`.
