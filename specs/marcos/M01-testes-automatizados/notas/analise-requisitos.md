# Notas do analista: M01 (etapa 2)

Data: 23/12/2026. Leitura de `comissao.md`, `etapas-e-fluxo.md` e do código da área.

## Onde cada regra está hoje

| Regra | Onde é aplicada | Camada |
|---|---|---|
| COM-01 | `Frontend/src/app/relatorios/comissao/page.js` | frontend |
| COM-02 (recorte, histórico completo, eventos depois do fim) | `ProjetosDAO.ObterRelatorioHistoricoAsync` | backend (SQL) |
| COM-03 | `useItensAgrupados.js` (`tarefasFinalizadas`) | frontend |
| COM-04 | `AtendimentosDAO` (eventos) + `useItensAgrupados.js` | backend + frontend |
| COM-05 a COM-08, COM-10 a COM-17, COM-19 a COM-21 | `useItensAgrupados.js`, `comissao/page.js` | frontend |
| COM-09 (tempo realizado de execução e de teste) | `ProjetosDAO` (`temposRealizados`) | backend (SQL) |
| COM-09 (previsto) | `useItensAgrupados.js` (`previstoEmMinutos`) | frontend |
| COM-10/COM-11 para o Dashboard | `TarefaSql.CreditoElaboracao` | backend (SQL), fora do escopo (dashboard) |
| ETP-03, ETP-05, ETP-11, ETP-12, ETP-14 | `ProjetosController` + `ProjetosDAO` | backend |
| ETP-03, ETP-15, ETP-06 (sugestão) | `kanban/utils/regrasMover.js` (funções puras) | frontend |
| ETP-04 (confirmação), ETP-16 | `QuadroKanban.js`, `DialogoMoverTarefa.js` | frontend |
| ETP-07 | `kanban/utils/opcoesResponsavel.js` | frontend |
| ETP-09, ETP-10 | `TarefaSql` (Kanban) e `utils/situacaoTarefa.js` | backend + frontend |
| ETP-13 | `ProjetosDAO.AtualizarStatusConclusaoProjetoAsync` | backend |

Consequência: um projeto de testes só no backend (proposta da issue #28) verifica COM-02, COM-04
(parte do banco) e COM-09 (realizado). O crédito por elaboração do relatório (COM-10 a COM-13), que
a issue cita, está no frontend. Ver pergunta P1.

## Divergências entre código e spec de domínio (não corrigidas)

1. **ETP-15 não é conferida no servidor.** `MoverEtapa` só confere ETP-03. Um não administrador
   consegue, pela API, tirar do Atendimento uma tarefa sem responsável ou devolver para lá uma
   tarefa dele. O comentário de `regrasMover.js` diz "O servidor confere de novo a permissão",
   o que vale só para ETP-03. Ver P2.
2. **ETP-04 e ETP-07 também só no frontend.** O servidor não força "sem responsável" ao voltar
   para Atendimento e aceita qualquer colaborador na etapa de teste. Mesma pergunta P2.
3. **Pausa da troca de responsável fora do mover.** `TrocarColaborador` grava o `P` "Troca de
   colaborador" sem colaborador e sem etapa; `MoverEtapa` (mesma etapa, cronômetro aberto) grava
   o `P` com o responsável de antes e a etapa. Ver P3.
4. **Mover para a mesma etapa com o mesmo responsável** zera o cronômetro
   (`AtualizarEtapaTarefaAsync` sempre faz `DataHoraInicio = NULL`) sem gravar nenhum evento. O
   quadro não envia esse caso (ignora a coluna de origem), então não aparece no uso normal.
   Registrado aqui, sem cenário.
5. **Pausa grava quem pausou, não o responsável.** `PausarTarefaAsync` grava como colaborador do
   `P` o usuário logado; se um administrador pausa a tarefa de outra pessoa, o `P` fica com o
   nome do administrador. A tabela de eventos de `etapas-e-fluxo.md` diz "O responsável que
   pausou", ambíguo. Sem cenário sobre esse detalhe.
6. **Cronômetro aberto não entra no tempo realizado.** `temposRealizados` só soma intervalos `I`
   com evento de fim; uma tarefa concluída com cronômetro aberto não existe (mover fecha com
   `F`), então não afeta a Comissão. Sem cenário.

## Requisito acrescentado

- **ETP-17** em `specs/dominio/etapas-e-fluxo.md`: trocar o responsável sem mover a tarefa.
  O comportamento já existe (`PUT /projetos/tarefas/{id}/colaborador`, usado pelo Kanban) e não
  estava escrito; a regra descreve o que o código faz hoje, para poder ser testada. Daniel
  confirma no G2.

## Fora do que os cenários fixam

- ETP-09 com início fora da elaboração: comportamento atual é indesejado e tem mudança própria
  (`reservado-so-inicio-na-elaboracao`). Os cenários não travam esse caso.
- Filtro de colaborador do Kanban e do Início (caso obrigatório): não é regra ETP/COM; não se aplica.
