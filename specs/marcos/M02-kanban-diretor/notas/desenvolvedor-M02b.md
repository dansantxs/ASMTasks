# Notas do desenvolvedor: M02b (resumo: a tabela)

Data: 23/12/2026. Branch `feat/M02b-resumo`, a partir da `main` `3f2aad0`. Cenários: M02-01 a M02-15 e
M02-27 a M02-30 (ETP-18). Aqui ficam as premissas técnicas da implementação (processo §3.4) e o que fica
para o orquestrador e o testador.

## O que entrou

| Arquivo | O quê |
|---|---|
| `Frontend/src/app/projetos/kanban/utils/colunasDoQuadro.js` (novo) | `etapasDoQuadro(etapas)` e `tarefasPorColuna(tarefas, colunas)`, extraídas do `QuadroKanban` sem mudar comportamento (D3 (a)) |
| `Frontend/src/app/projetos/kanban/utils/resumoKanban.js` (novo) | `montarResumoDoKanban({ tarefas, etapas })`, com o comentário de ETP-18 |
| `Frontend/src/app/projetos/kanban/components/ResumoKanban.js` (novo) | o painel: a tabela, ou a mensagem; a divisão da elaboração num `Tooltip` |
| `components/QuadroKanban.js` | passa a chamar `etapasDoQuadro` e `tarefasPorColuna`; a ordenação dos cartões continua nele |
| `components/FiltrosKanban.js` | botão "Resumo" na barra, antes do "Ordenar por" (`aria-pressed` com o painel aberto) |
| `kanban/page.js` | estado `resumoAberto` (começa fechado), a leitura do resumo e o painel entre a barra e o quadro |
| `Testes/casos/camadas.json`, `caso.schema.json` | ação `abrirResumo`; `projetos.<chave>.ativo` |
| `Frontend/testes/casos/executor.js` | ação `abrirResumo`; recorte implícito sem projeto inativo; `carregarKanban` com `etapasDoQuadro` e `tarefasPorColuna` |
| `Backend/API.Testes/Infra/ExecutorDoBackend.cs`, `MontadorDeCadastro.cs` | ação `abrirResumo` (`servidor`, `quadro`); recorte implícito sem projeto inativo; `Projeto.Ativo` gravado pelo caso |
| `Testes/casos/kanban/M02-03.json` a `M02-15.json`, `M02-27.json` a `M02-30.json` | 17 casos |
| `specs/dominio/etapas-e-fluxo.md` | "Dependências do cadastro" (elaboração) e "Onde está no código" |
| `specs/marcos/M02-kanban-diretor/spec.md` | coluna Teste dos 19 cenários |

Backend de produção e banco sem mudança (D1 (a)).

## Consulta do resumo

Está em `kanban/page.js`, como o design pede:

```js
queryKey: ['kanban-tarefas', { colaboradorIds: [], clienteIds: [] }]
```

- O pedido é `getTarefasKanban` com os mesmos filtros.
- `enabled: resumoAberto` e `refetchInterval: 30_000`.
- Os filtros vêm de um `useMemo` estável.
- A chave fica sob `['kanban-tarefas']`, que mover, trocar, iniciar e pausar já invalidam (M02-24, M02c). Ela tem a forma dos `filtros` do quadro: o administrador que limpa os filtros (colaborador "Todos", cliente vazio) usa a mesma leitura.
- O filtro de cliente entra no M02c.

## Premissas

1. **Formato das partes de `abrirResumo`** (`caso.schema.json`, `entao.$comment`):
   - `colunas`: as chaves das etapas que viram coluna, na ordem. Colaborador e Total são fixos no componente.
   - `linhas`: `[{ colaborador, nome, celulas: { <etapa>: { quantidade, texto, divisao } }, total: { quantidade, texto } }]`.
   - `totais`: no formato de uma linha, ou `null` sem linhas.
   - `mensagem`.
   - `colaborador` é a chave, ou `semResponsavel` (id 0, o mesmo do filtro).
   - A função pura devolve as células em lista, na ordem das colunas. O executor as põe num objeto pela chave da etapa, para o caso escrever só as que confere.
2. **Divisão da elaboração** (M02-12, P1):
   - Vem de `faixasDaColuna` (`situacaoTarefa.js`), aplicada às tarefas da célula, e por isso segue o `elaboracaoJaIniciada`, e não o status.
   - Só aparece na célula com tarefa: a célula "—" fica com `divisao: null` e sem tooltip.
   - A linha de totais também tem a divisão na coluna de elaboração.
   - O tooltip mostra "Reservado: N" e "Em elaboração: N", uma por linha.
3. **`elaboracaoJaIniciada` no `abrirResumo`** (frontend):
   - Vem de `entao.servidor`, como no `carregarKanban`.
   - Sem declaração, só a tarefa sem nenhum evento no histórico do `dado` fica com `false`. A que tem histórico precisa declarar, senão o executor dá erro: o frontend não deduz o que o servidor calcula (D8).
   - Como no resto do executor, declarar `servidor.tarefas` vale como a lista inteira do que o servidor devolve: M02-12 e M02-28 declaram todas as tarefas.
4. **Parte `quadro` no `abrirResumo`**, como no M02a: a conferência por subconjunto de `servidor` não vê uma tarefa a mais. O M02-27 a usa para provar que as tarefas de projeto inativo e de projeto concluído não vêm.
5. **`projetos.ativo` no formato dos casos:**
   - Padrão `true`. O montador do backend grava `Projeto.Ativo`; antes era sempre 1.
   - O recorte implícito dos dois lados tira as tarefas de projeto inativo (`ExecutorDoBackend.RecorteImplicito`, `tarefasDoQuadro`).
   - Nenhum caso do M01 nem do M02a declara `ativo`: o resultado deles não muda.
   - O caso que usa `ativo` é o M02-27. O M02-20 (M02c) é o cenário próprio dele.
6. **`quando.filtros` recusado no `abrirResumo`** (os dois executores), até o M02c, que traz o filtro de cliente ao resumo.
7. **`quando.por` no `abrirResumo`:** quem lê o Kanban no backend; ausente, o adm. O servidor não filtra pelo usuário, então o resultado não muda; o M02-08 usa Caio.
8. **Ordem das linhas:**
   - Por `localeCompare` `pt-BR` com `sensitivity: 'base'`, como os filtros; o desempate é pelo id.
   - O nome vem da própria tarefa (`colaboradorResponsavelNome`), por isso o inativo aparece (M02-15).
9. **Personagens e cadastro a mais**, só no `dado` dos casos:
   - Bruno (Desenvolvimento) em M02-08 e M02-10.
   - Vera (Desenvolvimento) em M02-09: o nome dela vem depois de "Sem responsável" na ordem alfabética, e o caso prova que a linha vai para o fim por ser a das tarefas sem responsável.
   - A etapa inativa "Revisão" (ordem 5) em M02-14.
10. **ETP-01 citada** em `colunasDoQuadro.js` e no M02-03: é a regra da ordem das colunas.
11. **M02-29 e M02-30:**
    - M02-29 tira a flag "final" do Concluído.
    - M02-30 tira Análise, Elaboração e Aprovação do cadastro (`null`) e deixa só o Concluído.
    - "Só a etapa final cadastrada e ativa" foi lida como "a única etapa do cadastro". Uma etapa inativa a mais daria o mesmo resultado (M02-14).
12. **Painel começa fechado** com `useState(false)`. O navegador lembrar o painel (`painelResumoInicial`, `gravarPainelResumo`, `asm_kanban_resumo_aberto`) e o clique no nome (`filtrosAoEscolherNoResumo`) são do M02c, como a divisão do design diz.
13. **`carregarKanban` no executor do frontend** passou a montar as colunas com `etapasDoQuadro` e agrupar com `tarefasPorColuna`, para os casos do M01 passarem pela extração. Os 6 casos (M01-85 a M01-90) passam sem mudança: só a coluna de elaboração tem faixa Reservado, e a ordem das colunas não muda o resultado.
14. **Sem divergência entre spec e código** encontrada nos cenários do M02b.

## Cenários manuais (D4): passos para o testador

**M02-01** (botão "Resumo"). Tela: Projetos › Kanban.
1. Entrar com quem não é administrador e abrir o Kanban.
2. Conferir que a barra de filtros tem "Filtros", "Colaborador: …", "Cliente: …", o botão "Resumo" e, à direita, "Ordenar por".
3. Conferir que não há painel do resumo entre a barra e o quadro.
4. Repetir entrando como administrador.
5. Escrever na coluna Teste: tela, passos e data. A parte do painel lembrado pelo navegador tem caso no M02c (`abrirKanban`, `painelResumoAberto`).

**M02-02** (painel acima do quadro). Tela: Projetos › Kanban.
1. Com o painel fechado, clicar em "Resumo".
2. Conferir:
   - O painel "Resumo por colaborador e etapa" abre entre a barra de filtros e o quadro.
   - As colunas do quadro descem.
   - O botão fica destacado.
   - A tabela tem Colaborador, as etapas e Total, com a linha de totais no fim.
3. Passar o mouse sobre um número da coluna de elaboração: aparece "Reservado: N" e "Em elaboração: N".
4. Clicar de novo em "Resumo": o painel fecha e o quadro sobe.
5. Com um usuário cujo quadro tem tarefas de outros colaboradores, conferir que o resumo mostra também os outros (a leitura sem o filtro de colaborador; o cenário próprio é o M02-16, no M02c).
6. Escrever na coluna Teste: tela, passos e data.

## Conferência por mutação

**Frontend.** Cada mutação foi feita no código-fonte e conferida com `npx vitest run`. Depois cada arquivo voltou ao original, e a suíte voltou a 111 de 111.

| Mutação | Casos que falharam |
|---|---|
| etapa final vira coluna (`resumoKanban.js`) | M02-03, M02-05, M02-07, M02-14, M02-27, M02-28, M02-30 |
| Atendimento e etapas fora das colunas contam | M02-03, M02-05, M02-06, M02-07, M02-09, M02-14, M02-27, M02-29, M02-30 |
| zero aparece como "0" | M02-03, M02-04, M02-05, M02-06, M02-09, M02-10, M02-11, M02-28 |
| linhas sem ordem alfabética | M02-08, M02-09, M02-15 |
| "Sem responsável" ordenado pelo nome | M02-09 |
| "Sem responsável" primeiro | M02-09, M02-10 |
| sem a linha "Sem responsável" | M02-09, M02-10 |
| nome da linha vazio | M02-04, M02-07, M02-08, M02-09, M02-15 |
| divisão em todas as colunas | M02-13, M02-28 |
| divisão nunca aparece | M02-12 |
| divisão pelo status em vez das faixas | M02-12 |
| sem a mensagem "Nenhuma tarefa em aberto." | M02-27, M02-30 |
| total geral sem o "Sem responsável" | M02-10 |
| totais por coluna errados | M02-10, M02-13 |
| total da linha com todas as tarefas do colaborador (inclusive a final e a etapa inativa) | M02-05, M02-09, M02-14 |
| etapas inativas viram coluna (`colunasDoQuadro.js`) | M02-14 |
| Reservado sem olhar o `elaboracaoJaIniciada` (`situacaoTarefa.js`) | M01-86, M02-12 |
| elaboração reconhecida também por "produ" | M02-28 |

**Não pegas:**

- **`etapasDoQuadro` sem a ordem do cadastro** (`a.ordem - b.ordem` trocado por 0).
  - Nos casos, a ordem das chaves do cadastro padrão já é a da `ordem`.
  - Para pegar, um caso precisaria de etapas cadastradas fora da ordem. No M02-03 isso mudaria o "dado" do cenário (as etapas são Análise, Elaboração, Aprovação e Concluído, nessa ordem) e a lista das colunas que o "então" confere.
  - Fica para o testador decidir se vale um caso com uma etapa a mais fora da ordem; seria um "dado" diferente do cenário.
- **`etapasDoQuadro` sem a final por último:** o resumo tira a final de qualquer jeito, e o `carregarKanban` só olha a faixa Reservado. É comportamento só do quadro, sem parte de caso que o veja. A parte `cartoes` do `carregarKanban` (M02c, M02-23) também não veria a posição.
- **`tarefasPorColuna` aceitando tarefa de etapa que não é coluna:** é uma mutação equivalente. O quadro e o resumo só leem as colunas que montam, então a entrada a mais nunca aparece.

**Backend, por leitura (sem Docker):** os 17 casos são `Categoria=Banco` e valem pelo check de CI do PR. `dotnet test --list-tests` lista os 17 no `[Theory]`. Pelo `ProjetosDAO.ObterTarefasKanbanAsync`:

- Tirar `p.Ativo = 1` derruba o M02-27: `quadro` passaria a ter `doInativo`.
- Tirar `p.Concluido = 0` também derruba o M02-27 (`doConcluido`), além dos casos do M01 que já o pegavam.
- Quebrar o `ElaboracaoJaIniciada` derruba o M02-12 e o M02-28 (`servidor`); quebrar o `StatusAtual`, o M02-12.

## Para o testador e o revisor

- Sem Docker nesta sessão: os casos de banco do M02b não rodaram aqui.
- Com o painel aberto, quem tem filtro de colaborador faz duas leituras do Kanban a cada 30 s (risco do design). Sem o filtro, a leitura é uma só.
- O tour da tela não ganhou passo do resumo: nenhum cenário pede.
