# Notas do desenvolvedor: M02a (filtros do quadro sem o de Projeto)

Data: 23/12/2026. Branch `feat/M02a-filtros-sem-projeto`. Cenários: M02-59 a M02-65 e M02-67
(ETP-20). Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para o
orquestrador e o testador.

## Extração (D3 (a), D5 (a))

`Frontend/src/app/projetos/kanban/utils/filtrosKanban.js`, novo, com o comentário de ETP-20 em cada
função. A página, a barra e o `api/kanban.js` chamam as funções; o executor dos casos chama as
mesmas (injetáveis em `REGRAS_DO_FRONTEND`), sem cópia da regra.

| Função | De onde saiu | Mudança de comportamento |
|---|---|---|
| `filtrosIniciais(colaboradorLogadoId)` | `useState` de `kanban/page.js` | sem `projetoIds` |
| `filtrosPadrao({ ehAdmin, colaboradorLogadoId })` | `FiltrosKanban.limpar` | sem `projetoIds` |
| `alterarFiltros(atuais, novos)` | `handleAlterarFiltros` de `kanban/page.js` | o descarte de projetos fora do cliente saiu; a função devolve só `colaboradorIds` e `clienteIds` (qualquer outra chave é descartada) |
| `temFiltroAtivo(filtros, { ehAdmin, colaboradorLogadoId })` | `FiltrosKanban` | sem `projetoIds` |
| `projetosAtivosDoKanban(projetos)` | `useMemo projetosAtivos` | nenhuma |
| `clientesParaFiltro(clientes, projetosAtivos, exibicao)` | `useMemo clientesFiltrados` | passa a usar `nomeClienteDoCadastro` (`utils/nomeCliente.js`), com o mesmo resultado (a condição é a mesma: nome fantasia só com a configuração e com o campo preenchido) |
| `colaboradoresParaFiltro({ colaboradores, tarefas, projetosAtivos, clienteIds })` | `useMemo colaboradoresParaFiltro` | o ramo de projeto saiu |
| `parametrosDoKanban(filtros)` | `getTarefasKanban` (`api/kanban.js`) | não manda mais `projetoIds`; devolve um `URLSearchParams` |

Também saíram: `projetosParaFiltro` da página, a prop `projetos` e o seletor de Projeto do
`FiltrosKanban`. O `getProjetosKanban` (`GET api/projetos`) continua: é a fonte da cascata.
Backend de produção sem mudança (D5 (a)): o `projetoIds` do `GET api/projetos/kanban` fica aceito e
sem uso, anotado para a #43.

O `useState` dos filtros passou a usar o inicializador (`useState(() => filtrosIniciais(...))`),
que dá o mesmo valor na primeira renderização.

Texto do tour, passo "Filtros": "Filtre as tarefas por **colaborador** ou **cliente**. Use os dois
filtros ao mesmo tempo. Por padrão, exibe as tarefas do colaborador logado." (o resto do passo, da
ordenação, não mudou).

## Premissas

1. **Ações `abrirKanban` e `filtrarQuadro`** (`camadas.json`, `caso.schema.json`, os dois
   executores). No M02a a `abrirKanban` não tem a parte `painelResumoAberto`; ela entra no M02c.
   - `abrirKanban`: `quando.por` obrigatório. Frontend: `filtros`, `limparVisivel`, `pedido`.
   - `filtrarQuadro`: `quando.por` obrigatório, `quando.filtros` (o estado antes; o que não está
     escrito fica como ao abrir, então `{ clientes: ["alfa"] }` é o cliente Alfa com o colaborador
     no padrão), `quando.escolher` (a mudança na barra) ou `quando.limpar: true`, nunca os dois;
     sem nenhum, a barra fica como está (M02-65, "abre o filtro de Cliente"). Frontend: `filtros`,
     `pedido`, `opcoesColaborador`, `opcoesCliente`, `limparVisivelAntes`, `limparVisivel` e
     `variacoes`.
   - As duas, no backend: `servidor` e `quadro`.
2. **Parte `quadro`, a mais do que o design listava.** A conferência por subconjunto não vê, em
   `servidor.tarefas` (um objeto), uma tarefa que veio e não devia (a de Duda em M02-60). `quadro` é
   a lista das chaves que `GET api/projetos/kanban` devolve com o pedido, em ordem alfabética, e a
   lista é conferida inteira.
3. **Parte `limparVisivelAntes`, a mais.** O M02-62 diz que o botão "só aparece quando o filtro sai
   do padrão": o caso confere o botão visível antes de limpar (cliente Alfa) e escondido depois.
4. **O backend lê o quadro com `entao.pedido`**, obrigatório nas duas ações, como o `gerarComissao`
   usa o `entao.pedido` declarado. O frontend confere que a página monta esse pedido
   (`parametrosDoKanban`); o backend confere o que a API devolve com ele. No recorte implícito
   (`ExecutorDoBackend.RecorteImplicito` e `tarefasDoQuadro` no frontend), só entram as tarefas que
   passam pelos filtros do pedido (cliente do projeto e responsável, `semResponsavel` = sem
   responsável).
5. **Formato do pedido no caso:** `{ parametros, colaboradores, clientes }`, com `parametros` = os
   nomes dos parâmetros na ordem, sem repetição. É o `parametros` que mostra que não há mais
   `projetoIds` (M02-63).
6. **"Sem responsável" nos filtros do caso:** a chave `semResponsavel` (id 0 na API). Nenhum caso do
   M02a a escolhe; ela aparece nas opções (M02-61).
7. **Montador do frontend:** `montarCadastro` passou a devolver também `clientes` (formato de
   `GET api/clientes`) e `projetos` (formato de `GET api/projetos`, com as tarefas do `dado` de cada
   projeto, inclusive Atendimento e etapa final). O projeto sem cliente no cadastro fica com
   `clienteId: null` em vez de dar erro, para não mudar nenhum caso do M01. O backend não confere o
   `GET api/projetos` (não há regra calculada no servidor ali, só o cadastro).
8. **`quando.variacoes` no `filtrarQuadro`** (M02-65), só com `exibicaoNomeCliente`, como no
   `gerarComissao`; a convenção (`specs/convencoes/codigo.md`, Testes) ganhou a frase.
9. **M02-60, Adm com o colaborador em "Todos":** o cenário diz "o quadro mostra só as tarefas do
   cliente Alfa"; com o colaborador no padrão (só Adm) o quadro viria vazio. O caso parte de
   `filtros: { colaboradores: [] }`.
10. **M02-61, personagem Edu (inativo):** o "então" fala dos inativos com tarefa no quadro; o caso
    precisa de um inativo. Edu tem tarefa no cliente Alfa e sai da lista quando o cliente é tirado
    (o quadro fica filtrado por Ana).
11. **M02-63:** os filtros nunca foram para o `localStorage` (só a ordenação,
    `asm_kanban_ordenacao`, notas do arquiteto), então não há dado antigo a migrar: abrir e recarregar
    começam de `filtrosIniciais`. O caso confere que o pedido não leva `projetoIds` e que as tarefas
    de Caio dos dois projetos vêm. `alterarFiltros` descarta um `projetoIds` que chegue.
12. **Casos do M01 sem mudança:** nenhum usa `projetoIds`; os 94 testes do frontend passam.

## Cenários manuais (D4): passos para o testador

**M02-59** (barra sem o filtro de Projeto). Tela: Projetos › Kanban.
1. Entrar com um usuário qualquer e abrir o Kanban.
2. Conferir a barra de filtros: "Filtros", "Colaborador: …", "Cliente: …", "Ordenar por:"
   (Prioridade / Lançamento e a seta). Não há "Projeto: …".
3. Entrando como quem não é administrador, escolher um cliente e conferir que aparece "Limpar filtros"; clicar nele e conferir que some. (Para o administrador o botão já aparece ao abrir.)
4. Escrever na coluna Teste: tela, passos e data.

**M02-64** (texto do tour). Tela: Projetos › Kanban.
1. Abrir o Kanban e clicar no botão do tour (guia da tela).
2. Avançar até o passo "Filtros".
3. Conferir o texto: "Filtre as tarefas por **colaborador** ou **cliente**. Use os dois filtros ao
   mesmo tempo. Por padrão, exibe as tarefas do colaborador logado." e o trecho da ordenação. Não
   cita "projeto".
4. Escrever na coluna Teste: tela, passos e data.

## Conferência por mutação (frontend)

Cada mutação no código-fonte (`filtrosKanban.js` ou `utils/nomeCliente.js`), com `npx vitest run`,
e desfeita depois (os arquivos voltaram iguais, e a suíte a 94 de 94).

| Mutação | Casos que falharam |
|---|---|
| `filtrosIniciais` sem o colaborador logado | M02-63, M02-65 |
| `filtrosPadrao`: administrador volta ao logado | M02-67 |
| `filtrosPadrao`: quem não é administrador vai a "Todos" | M02-62 |
| `filtrosPadrao` sem esvaziar o cliente | M02-62, M02-67 |
| `alterarFiltros` ignorando a mudança de cliente | M02-60, M02-62 |
| `alterarFiltros` perdendo o colaborador | M02-61, M02-65 |
| `temFiltroAtivo` ignorando o cliente | M02-62 |
| `temFiltroAtivo` sempre verdadeiro | M02-62, M02-63, M02-67 |
| `temFiltroAtivo` tratando quem não é administrador como administrador | M02-62, M02-63 |
| clientes sem ordem alfabética | M02-65 |
| cascata desligada (cliente não restringe) | M02-60 |
| cascata sempre com "Sem responsável" | M02-60 |
| sem cliente, sem "Sem responsável" | M02-61 |
| inativos sem tarefa entram na lista | M02-61 |
| cascata com os projetos de todos os clientes | M02-60 |
| pedido sem `clienteIds` | M02-60 |
| pedido com `projetoIds` | M02-60, M02-61, M02-62, M02-63, M02-65, M02-67 |
| pedido sem `colaboradorIds` | M02-61, M02-62, M02-63, M02-65 |
| `nomeClienteDoCadastro` sem o nome fantasia | M02-65 |
| `nomeClienteDoCadastro` ignorando a configuração | M02-65 |

**Não pegas** (nenhum cenário do M02a tem o dado que as mostraria; acrescentar mudaria o "dado"
do cenário):

- `clientesParaFiltro` sem o filtro "cliente com projeto ativo": nenhum caso tem cliente sem
  projeto ativo. Cobrir pede um cenário como "Cliente Beta só com projeto concluído → o filtro de
  Cliente não o lista".
- `colaboradoresParaFiltro` sem os inativos que têm tarefa no quadro (`c.ativo !== false` só): no
  M02-61 o quadro, filtrado por Ana, não tem tarefa de inativo. Cobrir pede um cenário com o quadro
  sem filtro de colaborador e um inativo com tarefa nele.

**Backend (por leitura, sem Docker):** os 6 casos são `Categoria=Banco` e valem pelo check de CI do
PR; o `[Theory]` lista os 6 (`dotnet test --list-tests`). Por leitura do
`ProjetosDAO.ObterTarefasKanbanAsync`: tirar o filtro de `clienteIds` derruba M02-60 (`quadro` com a
tarefa de Duda); tirar o de `colaboradorIds` derruba M02-61, M02-62 e M02-63 (`quadro` com as
tarefas dos outros); tirar `p.Concluido = 0` não é pego (nenhum projeto concluído nos casos do
M02a; os do M01 já o pegam no recorte implícito).

## Para o testador e o revisor

- O `useUsuarioAtual` carrega o usuário por React Query; o `useState` dos filtros usa o valor da
  primeira renderização, como antes da extração. Sem mudança.
- Trocar os filtros continua limpando a seleção do quadro (`chaveFiltros`), como hoje.

## Atualização do orquestrador (23/12)

- **"Não pegas":** as duas mutações agora são pegas. O testador reforçou os casos:
  - M02-65: Gama, cliente só com projeto concluído, e Delta, cliente sem projeto.
  - M02-61: Ana inativa, com tarefa no quadro.
- **Outros reforços do testador:**
  - "Sem responsável" dentro do recorte de cliente, com a parte nova `opcoesColaboradorAntes` (M02-61).
  - `limparVisivel` em M02-61 e M02-65.
  - Escolha de Ana antes de limpar (M02-62).
- **Projeto inativo** (`projetos.ativo`) segue sem caso. O design o coloca no M02b.
