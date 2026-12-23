# Notas do desenvolvedor: M01b (Kanban, mover e gravar)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador e o testador.

## Premissas

1. **Partes do `entao` de `mover` e `trocarResponsavel`** (todas do backend no `camadas.json`):
   `erro` (mensagem da recusa, `null` = aceito), `tarefa` (`{ etapa, responsavel, cronometroAberto }`
   depois da ação), `historico` (só os eventos que a ação gravou, na ordem de gravação, com
   `{ tipo, colaborador, etapa, observacao, realizadoPor }`), `historicoNoMesmoInstante` (todos esses
   eventos com a mesma data e hora, para o "no mesmo instante" do M01-63), `projeto` (`{ concluido }`)
   e `historicoDoProjeto` (eventos gravados no histórico do projeto). A mensagem e o estado ficam
   neutros quanto à camada: quando a regra for para outro lugar (#41, #43), o caso não muda.
   Formato documentado no `caso.schema.json` (`quando.$comment` e `entao.$comment`).
2. **`quando` de `mover`:** `por`, `tarefa`, `para` (obrigatório; `null` = Atendimento) e
   `responsavel` (o que o diálogo envia; ausente = o responsável atual). Os casos escrevem sempre o
   `responsavel`, porque o pedido da tela sempre o leva (`moverTarefaEtapa`). No M01-58 o pedido vai
   sem responsável (a sugestão do diálogo para tarefa sem responsável, ETP-06).
3. **Leitura do estado pela API:** a tarefa e o projeto por `GET api/projetos/{id}` (o Kanban não traz
   tarefa de projeto concluído, e o M01-100 e o M01-101 precisam dela); "cronômetro aberto" é o
   `statusAtual` "Em andamento", que no `TarefaSql.StatusAtual` é exatamente `DataHoraInicio`
   preenchida; o histórico da tarefa por `GET api/projetos/tarefas/{id}/historico` e o do projeto por
   `GET api/projetos/{id}/historico`, os dois lidos antes e depois da ação para separar o que ela
   gravou. Quem lê é o `adm` do cadastro (a leitura não confere permissão).
4. **`cronometroAberto` no `dado.tarefas`:** o montador grava `DataHoraInicio` (uma hora antes de
   agora) e não grava o `I` no histórico. Nenhum cenário do M01b depende do `I`; o histórico no
   `dado` fica para quando um cenário precisar (M01c).
5. **Ordem do histórico:** a API devolve do mais novo para o mais antigo (`DataHoraAcao DESC, Id
   DESC`); como F, A e E saem no mesmo instante, o executor ordena pelo `id` (ordem de gravação).
6. **Testes de banco por caso:** `Backend/API.Testes/CasosDoKanbanTestes.cs`, um `[Theory]` com uma
   linha por caso (`Casos.DoBackend`). A linha leva o caminho do caso (texto serializável), para o
   xUnit listar um teste por caso já na descoberta; o xUnit v3 acrescenta `(arquivo: "...")` ao nome
   de exibição, o que não tira o nome do padrão. `DoBackend` passou a receber a lista de ações e a
   devolver o caminho (era `TheoryDataRow<Caso>` e não tinha uso).
7. **Frontend, `arrastar` para o Atendimento (M01-60):** reproduz o `handleDragEnd`: destino
   Atendimento não passa por `motivoParaNaoMover`; para administrador as tarefas vão para a
   confirmação (parte `paraConfirmarAtendimento`), para os demais nada acontece (as três listas
   vazias). Parte nova `arrastaveis`: os cartões que a coluna deixa arrastar (`podeMoverTarefa`, como
   o `ColunaKanban`), usada no M01-59 ("os cartões da coluna Atendimento não podem ser arrastados").
   A separação continua repetida no executor até a extração de `separarPorPermissao` (M01d).

## Ressalvas do M01a

- **Recorte implícito do servidor em caso sem parte `backend` (ADR 0002, item 8): tratado.**
  `arrastar` ganhou a parte `servidor` na camada `backend` no `camadas.json`. `Casos.ConferidoPeloBackend`
  inclui o caso no `[Theory]` do backend quando a ação tem `servidor` no backend, mesmo sem parte do
  backend no `entao`; sem `entao.servidor`, o teste confere o recorte implícito
  (`ExecutorDoBackend.RecorteImplicito`: as tarefas do `dado` de projetos não concluídos, com etapa,
  responsável e setor do `dado`) contra o `GET api/projetos/kanban`. Assim M01-03, M01-59 e M01-60
  também rodam no backend. A verificação de executor do backend usa o mesmo critério. O `entao.servidor`
  declarado (o último responsável pelo teste e pela elaboração, `elaboracaoJaIniciada`) chega no
  M01c e no M01d: até lá o executor do frontend recusa um caso de `arrastar` que o declare, porque
  ainda não o usa como entrada.
- **Verificador de nomes do frontend: tratado.** `nomesEscritos` (`Frontend/testes/casos/nome.js`)
  lê o primeiro argumento de `it`/`test` com modificadores (`.skip`, `.only`, `.each(...)`,
  `.skipIf(...)`, `` it.each`tabela` ``), entre aspas ou crases (cada `${…}` vira "x"); nome
  calculado continua conferido só pelo teste dos casos. Novo teste
  `M01-03 · o verificador de nomes lê aspas, crase, it.each e test.skipIf`.

## Observações para o testador e o revisor

- **M01-65 ("pelo diálogo de mover, sem mudar de etapa"):** no quadro, arrastar para a própria coluna
  descarta a tarefa antes do diálogo (`handleDragEnd`), e não achei outro caminho da tela que envie
  `PUT .../etapa` com a mesma etapa. O caso confere o que o servidor grava para esse pedido (o
  ramo "P antes do A" de ETP-05), que é o que o cenário descreve. Não é divergência de regra.
- **Reabertura do projeto (M01-101):** ao sair do Concluído o projeto volta a ficar em aberto, mas o
  `MoverEtapa` não grava nada no histórico do projeto (o `R` só sai pelo "desmarcar conclusão").
  ETP-13 só fala do registro da conclusão; o caso não confere o histórico do projeto nesse cenário.
- Os 19 casos de backend (16 de `mover`/`trocarResponsavel` e 3 de `arrastar`) são `Categoria=Banco`:
  não rodaram nesta sessão (sem Docker) e valem pelo check de CI do PR. Conferi por leitura as rotas
  (`ProjetosController`: `MoverEtapa`, `TrocarColaborador`, `ObterPorId`, `ObterHistoricoTarefa`,
  `ObterHistoricoProjeto`, `ObterKanban`), os SQL do `ProjetosDAO` que elas usam e as colunas do
  `schema.sql` que o montador grava (`ProjetoTarefa.DataHoraInicio`, `datetime`).

## Devolução 1 (testador: M01-60 não pegava a regra do quadro)

- **Extração antecipada do M01d (D6):** `separarPorPermissao(tarefas, { ehAdmin, colaboradorLogadoId,
  etapaDestinoId }, motivo = motivoParaNaoMover)` em `Frontend/src/app/projetos/kanban/utils/regrasMover.js`,
  com ETP-03, ETP-15 e ETP-04 no comentário. Devolve `liberadas`, `bloqueadas` (`{ tarefa, motivo }`) e
  `paraConfirmarAtendimento`, já sem as tarefas que estão na coluna de destino. Sem React.
- **`QuadroKanban.handleDragEnd`** passou a chamá-la, sem mudar comportamento: Atendimento abre a
  confirmação só quando há tarefas (antes, `aMover` vazio saía antes, e só o administrador chegava ao
  `setPendenteAtendimento`); nas outras colunas, o toast "Nenhuma das tarefas pode ser movida por
  você: …" sai quando nenhuma é liberada e há bloqueada (antes, `aMover` vazio saía em silêncio, o que
  continua igual porque aí não há bloqueada); o diálogo recebe as mesmas `liberadas` e `bloqueadas`.
- **Executor (`arrastar`)** chama a mesma função, injetável em `REGRAS_DO_FRONTEND`, passando
  `motivoParaNaoMover` (o que o teste de M01-03 troca); a cópia da separação foi apagada.
- **Mutação conferida:** trocar `if (ehAdmin) paraConfirmarAtendimento.push(...aMover)` por
  `paraConfirmarAtendimento.push(...aMover)` derrubou só o `ETP-15 · M01-60` (1 falha, 14 passaram);
  a mutação foi desfeita e a suíte voltou a 15 de 15.
- Item 7 das premissas e a ressalva "a separação continua repetida no executor até o M01d" deixam de
  valer para a separação; `separarPorPermissao` já existe para o M01d reaproveitar.
