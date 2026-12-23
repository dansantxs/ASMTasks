# Notas do arquiteto: M02 (etapa 3)

Data: 23/12/2026. Leitura do código do Kanban na `docs/M02-spec` (HEAD `c198099`).

## O que o design usa do código

- `GET api/projetos/kanban` (`ProjetosController.ObterKanban` → `ProjetosDAO.ObterTarefasKanbanAsync`)
  filtra **no servidor** por `colaboradorIds` (id 0 = sem responsável), `projetoIds` e `clienteIds`,
  só projetos `Ativo = 1` e `Concluido = 0`, com Atendimento (`incluirAtendimento: true`). Por isso
  o quadro não tem as tarefas que o resumo precisa quando há filtro de colaborador (D1).
- `kanban/page.js`: a query do quadro é `['kanban-tarefas', filtros]`, com `refetchInterval` de 30 s;
  mover, trocar, iniciar e pausar invalidam o prefixo `['kanban-tarefas']`.
- Cascata (`colaboradoresParaFiltro`): com cliente ou projeto escolhido, lê as tarefas de
  `GET api/projetos` (`projetosAtivos[].tarefas`), inclusive Atendimento e etapa final, e mostra
  "Sem responsável" só se houver tarefa sem responsável no recorte; sem filtro, ativos + inativos
  com tarefa no quadro, e "Sem responsável" sempre. `handleAlterarFiltros` só descarta projetos.
- `clientesFiltrados` repete a regra do nome do cliente em linha, em vez de usar
  `utils/nomeCliente.js` (convenção). Mesmo resultado que `nomeClienteDoCadastro`; a extração do
  M02a passa a usar o utilitário.
- `FiltrosKanban.limpar` e `temFiltroAtivo` incluem `projetoIds`; os filtros não vão para o
  `localStorage` (só a ordenação, `asm_kanban_ordenacao`), então M02-63 não tem dado antigo a
  migrar.
- `QuadroKanban`: a seleção (`selecionadas`) é estado do quadro, limpa ao trocar os filtros
  (`chaveFiltros`) e com Esc; a barra "N tarefas selecionadas" só tem "Limpar seleção". A ordem das
  colunas (`etapasOrdenadas`) é: ativas, por `ordem`, com a final por último.
- `TrocarColaborador` (ETP-17): confere só ETP-03; mesmo responsável devolve 204 sem gravar; com
  cronômetro aberto grava `P` sem colaborador e sem etapa, depois `A` sem etapa.
- `opcoesResponsavel.js`: `montarOpcoesSuporte` e `montarOpcoesColaboradores` sempre põem
  "Sem responsável" (valor `''`) na frente; o lote tira essa opção.
- Executor do backend: `RecorteDoKanbanAsync` lê `GET api/projetos/kanban` sem filtro; o recorte
  implícito só tira projeto concluído. O formato dos casos não tem `projetos.ativo`.

## Conferido na spec contra o código

- M02-60 a M02-62 e M02-65 descrevem o comportamento de hoje sem o Projeto: sem divergência.
- M02-61 ("os inativos que têm tarefa no quadro"): o código usa as tarefas do quadro, já
  filtradas pelo colaborador; bate com o texto.
- Lacuna levada ao Daniel (Q1 do design): lote em que todas as tarefas alteráveis já estão com o
  escolhido. Respondida em 23/12: decisão P7 e cenário M02-66 da spec.
