# Notas do desenvolvedor: M01c (Kanban, situação da tarefa)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador e o testador. Cenários: M01-85 a M01-99.

## Extração (D6), para o orquestrador registrar no design

- **`faixasDaColuna({ titulo, tarefas, isAtendimento })`** em `Frontend/src/utils/situacaoTarefa.js`
  (ETP-09 no comentário). É o `useMemo` que estava dentro de `ColunaKanban`: devolve `null` fora da
  etapa de elaboração (ou no Atendimento) e, nela, as faixas `reservado` e `em-elaboracao`, com
  `ehReservado(titulo, t.elaboracaoJaIniciada)`. O `ColunaKanban` passou a chamar
  `useMemo(() => faixasDaColuna(...), [isAtendimento, titulo, tarefas])`, com as mesmas
  dependências: sem mudança de comportamento. O executor chama a mesma função (injetável em
  `REGRAS_DO_FRONTEND`); não há cópia da regra no executor.

## Premissas

1. **Ações novas e partes** (`camadas.json` e `caso.schema.json`):
   - `carregarKanban`: `servidor` (backend) e `reservadas` (frontend, as chaves da faixa
     "Reservado"). O recorte do servidor (`RecorteDoKanbanAsync`, o mesmo do `arrastar`) passou a
     trazer `statusAtual` e `elaboracaoJaIniciada` de `GET api/projetos/kanban`; como a conferência
     é por subconjunto, o recorte implícito do `arrastar` continua valendo.
   - `iniciar` e `pausar`: `erro`, `tarefa`, `historico` (como no `mover`) e a parte nova `tarefas`
     (etapa, responsável e cronômetro de todas as tarefas do caso depois da ação), usada no M01-96
     para "X continua em andamento". Os dois vão pelo `AlterarTarefaAsync` do M01b; o pedido é o da
     tela (`iniciarTarefa`: `POST .../iniciar` sem corpo; `pausarTarefa`: `POST .../pausar` com
     `{ observacao }`).
2. **D8 no frontend:** o `carregarKanban` exige `entao.servidor.tarefas.<chave>.elaboracaoJaIniciada`
   para cada tarefa do caso e o usa como entrada (`statusAtual`, se declarado, também). Sem ele, o
   executor lança erro: o frontend não deduz do `dado` o que o servidor calcula. O backend confere o
   mesmo valor contra a resposta real.
3. **ETP-10 só no servidor.** M01-88 a M01-90 têm só a parte `servidor` (`statusAtual`): o
   `CartaoTarefa` só exibe o texto que vem da API, sem regra própria; não extraí nada dele.
4. **Histórico no `dado`:** `dado.tarefas.<chave>.historico`, lista de
   `{ tipo, colaborador, etapa, observacao, dataHora }`, gravada como está em
   `ProjetoTarefaHistorico` pelo `MontadorDeCadastro` (o frontend não usa). O montador não confere
   se o histórico combina com a etapa e o responsável da tarefa. Datas de novembro de 2026; nenhum
   caso compara essas datas com o "agora" da ação.
5. **Colunas no executor do frontend:** Atendimento e as etapas ativas do cadastro, tarefas
   agrupadas pelo `etapaId`, como o `QuadroKanban`. O agrupamento e a ordem das colunas não são
   regra; a ordenação dentro da coluna (`criarComparador`) não entra, porque `reservadas` só tem uma
   tarefa nos casos.
6. **M01-87 sem ID de regra** (`regras: []`), como pede "Dependências do cadastro"; o nome do teste
   começa pelo cenário. O servidor continua dizendo `elaboracaoJaIniciada: false` (não depende do
   nome); o que some é a faixa no quadro.
7. **M01-90 não confere `elaboracaoJaIniciada`.** A tarefa foi iniciada na Análise, e hoje esse `I`
   conta para ETP-09 (problema conhecido, fora de escopo na spec, seção 3). O caso confere só o
   status, para não fixar o comportamento que a mudança `reservado-so-inicio-na-elaboracao` vai trocar.
8. **M01-91 com a tarefa sem responsável**, como fica no Atendimento (ETP-04). Se a conferência do
   Atendimento sumir, a recusa passa a ser "sem responsável" e o caso falha do mesmo jeito.
9. **M01-99 confere `colaborador: ana` no `P`**, pela tabela de eventos ("o responsável que pausou");
   o `PausarTarefaAsync` grava quem está logado, que aqui é a própria Ana.

## Conferência por mutação

**Frontend (feita, e desfeita depois; a suíte voltou a 18 de 18):**

| Mutação em `situacaoTarefa.js` | Caso que falhou |
|---|---|
| `faixasDaColuna` sem conferir o nome da etapa (e Reservado só pelo flag) | `M01-87` |
| `ehReservado` ignorando `elaboracaoJaIniciada` | `ETP-09 · M01-86` |
| `faixasDaColuna` sempre `null` (sem faixa Reservado) | `ETP-09 · M01-85` |
| `ehEtapaElaboracao` aceitando qualquer nome | `M01-87` |

Cada mutação derrubou um caso só (17 de 18 passaram).

**Backend (por leitura, sem Docker):** os 15 casos são `Categoria=Banco` e valem pelo check de CI
do PR. Conferi que o `[Theory]` lista os 15 (`dotnet test --list-tests`) e, por leitura do
`ProjetosController` (`ObterKanban`, `IniciarTarefa`, `PausarTarefa`, `ObterPorId`,
`ObterHistoricoTarefa`), do `ProjetosDAO` (`ObterTarefasKanbanAsync`, `ObterEstadoAtualTarefaAsync`,
`IniciarTarefaAsync`, `PausarTarefaAsync`), do `TarefaSql` e das colunas de
`ProjetoTarefaHistorico` no `schema.sql`, que cada caso falha se a regra for quebrada no lugar dela:

| Regra quebrada | Caso que falha | Por quê |
|---|---|---|
| `TarefaSql.ElaboracaoJaIniciada` sempre 1 | M01-85, M01-87 | `servidor.elaboracaoJaIniciada` esperado `false` |
| `TarefaSql.ElaboracaoJaIniciada` sempre 0 | M01-86 | esperado `true` (há `I`) |
| `StatusAtual` sem o ramo do `DataHoraInicio` | M01-88 | sai "Ociosa", esperado "Em andamento" |
| `StatusAtual` sem o ramo "Pausada" | M01-89 | sai "Ociosa" |
| `StatusAtual` contando qualquer `P`, sem comparar com o último `E` | M01-90 | sai "Pausada" |
| `IniciarTarefa` sem a recusa do Atendimento | M01-91 | a recusa vira "sem responsável" |
| sem a recusa de tarefa sem responsável | M01-92 | para o Adm a permissão não olha o responsável, o ETP-14 compara com NULL (zero tarefas) e o início é aceito: `erro` null, cronômetro aberto e um `I` |
| sem a recusa de "já foi iniciada" | M01-93 | o `UPDATE ... WHERE DataHoraInicio IS NULL` não muda linha e a mensagem vira "Não foi possível iniciar a tarefa..." |
| sem a permissão (ETP-11) | M01-94 | o início é aceito: `erro` null e um `I` no histórico |
| `IniciarTarefaAsync` sem gravar o `I`, ou com outra etapa, ou sem abrir o cronômetro | M01-95 | `historico` ou `tarefa.cronometroAberto` |
| sem a conferência de ETP-14 no DAO | M01-96 | Y é iniciada: `erro` null, `y.cronometroAberto` true, um `I` |
| `PausarTarefa` sem a recusa de "não está em andamento" | M01-97 | a mensagem vira "Não foi possível pausar a tarefa..." |
| sem a permissão (ETP-12) | M01-98 | a pausa é aceita e o cronômetro fecha |
| `PausarTarefaAsync` sem gravar o `P` ou sem fechar o cronômetro | M01-99 | `historico` ou `tarefa.cronometroAberto` |

## Observações para o testador e o revisor (sem mudar regra)

- **Colaborador do `I` e do `P`:** os dois gravam quem está logado, não o responsável. No M01-95 o
  `I` sai com o Adm. A tabela de eventos da spec de domínio diz "—" para o `I` e "o responsável que
  pausou" para o `P`; com um administrador pausando a tarefa de outra pessoa, o `P` sai com o
  administrador. Nenhum cenário do M01 confere isso; fica como observação, não como divergência a
  corrigir aqui.
- **ETP-14 conta tarefas de projetos concluídos ou inativos:** a consulta de
  `IniciarTarefaAsync` não filtra o projeto. A spec de domínio não diz; nenhum cenário depende disso.
