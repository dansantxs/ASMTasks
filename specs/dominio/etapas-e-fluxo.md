# Etapas e fluxo do Kanban

- **Prefixo das regras:** `ETP`
- **Telas:** Projetos › Kanban; Cadastros › Etapas
- **Última revisão:** 2026-12-31, marco M08 (ETP-26, #30); antes, marco M07 (ETP-25, #20); antes, marco M06 (ETP-24, #22); antes, marco M05 (ETP-09, #25); antes, marco M04 (ETP-07, ETP-19, ETP-22 e ETP-23: marcações no cadastro, #23); antes, ETP-06 (#50, #89), ETP-17 (#42), ETP-20 (#39), ETP-21 (#71) e fim da divergência do `I` e do `P` (#48); antes, marco M03 (acréscimos em
  ETP-04, ETP-07, ETP-15 e ETP-17), versão 1.15.0

## Propósito

Como uma tarefa anda pelo fluxo: as colunas, quem pode movê-la, quem fica responsável em cada
etapa e o que fica gravado no histórico. O histórico gravado aqui é a matéria-prima dos
relatórios de histórico e de comissão.

## Glossário

| Termo | Significado |
|---|---|
| **Atendimento** | Primeira coluna do Kanban. **Não** é uma etapa cadastrada: é a tarefa sem etapa. |
| **Etapa final** | A etapa marcada com "Etapa Final". Chegar nela conclui a tarefa. |
| **Etapa de teste** | A etapa marcada com "Etapa de Teste". |
| **Etapa de elaboração** | A etapa marcada com "Etapa de Elaboração" (ETP-22), qualquer que seja o nome. |
| **Setor de teste** | O setor marcado com "Setor de Teste" (ETP-23), qualquer que seja o nome. Hoje é o Suporte. |
| **Reservado** | Faixa dentro da etapa de elaboração (ETP-09). Não é etapa nem coluna. |

### Eventos do histórico da tarefa

| Tipo | Quando é gravado | Colaborador gravado |
|---|---|---|
| `E` | Mudança de etapa | O responsável **de antes** da mudança, ou seja, quem fez a etapa que está sendo deixada |
| `A` | Troca de responsável | O novo responsável |
| `I` | Início (cronômetro aberto) | O responsável da tarefa no momento, mesmo quando um administrador inicia por ele |
| `P` | Pausa | O responsável da tarefa no momento, mesmo quando um administrador pausa por ele (o `P` da troca de responsável segue ETP-05 e ETP-17) |
| `F` | Fim da elaboração por mudança de etapa com cronômetro aberto | — |

### Como o histórico é mostrado

No detalhe da tarefa, os eventos não aparecem um por linha: os gravados no mesmo instante pela
mesma pessoa (`F`, `P` de troca, `A` e `E`, ver ETP-05) formam **uma ação**, mostrada como frase
("Fulano moveu de Elaboração para Aprovação e passou para Beltrano"). A etapa de origem é
reconstruída percorrendo os `E` em ordem. `I` e `P` avulsos viram "começou a trabalhar" e "pausou
o trabalho". Detalhes e exemplos em
[linha-do-tempo-legivel](../mudancas/2026-11-03-linha-do-tempo-legivel/spec.md).

## Regras

### Cadastro de etapas

- **ETP-01. Ordem.** As etapas têm uma ordem, que define as colunas do Kanban depois de
  Atendimento. O nome é único.
- **ETP-02. Uma final e uma de teste.** Só pode haver uma etapa final e uma de teste. Marcar
  outra etapa desmarca a anterior.
- **ETP-22. Etapa de elaboração.** É a etapa com a marcação "Etapa de Elaboração". Só uma pode
  tê-la: marcar outra desmarca a anterior. Ela não pode ser a etapa final nem a de teste. Sem etapa
  ativa marcada, a tela de Etapas avisa. Sem nenhuma marcada, nada aparece como Reservado e o
  crédito segue COM-11. *Origem: M04 (#23).*
- **ETP-23. Setor de teste.** É o setor com a marcação "Setor de Teste". Só um pode tê-la: marcar
  outro desmarca o anterior. Os colaboradores ativos dele são os que podem ser responsáveis na etapa
  de teste (ETP-07). *Origem: M04 (#23).*

### Mover a tarefa

- **ETP-03. Quem pode mover.** Se a tarefa tem responsável, só ele ou um administrador pode
  movê-la. Tarefa sem responsável pode ser movida por qualquer pessoa.
- **ETP-04. Voltar para Atendimento** remove o responsável, e o sistema pede confirmação antes.
  No Atendimento a tarefa não tem responsável: o servidor o remove ao mover para lá, qualquer que seja o
  pedido, e recusa a troca que põe alguém. *Acréscimo: M03 (#41, #43).*
- **ETP-15. Atendimento é do administrador.** Só um administrador tira uma tarefa do Atendimento
  ou a devolve para lá. Para os demais, os cartões da coluna Atendimento não podem ser arrastados.
  O servidor também recusa o pedido de quem não é administrador. *Acréscimo: M03 (#41, #43).*
- **ETP-16. Mover várias de uma vez.** Tarefas marcadas (Ctrl+clique ou a caixinha do cartão) vão
  juntas ao arrastar uma delas, com um diálogo só. Cada uma é movida como se fosse sozinha, uma
  depois da outra, e segue ETP-03 a ETP-07 e ETP-13. As que a pessoa não pode mover aparecem
  riscadas, com o motivo, e não são enviadas; se uma falhar no servidor, as outras seguem e o
  aviso final diz quais ficaram. Quando a sugestão de responsável (ETP-06) não é a mesma para
  todas, o padrão é "Manter o sugerido de cada tarefa".
- **ETP-05. O que é gravado ao mover.** Nesta ordem:
  1. se o cronômetro estava aberto e a etapa mudou, um `F` encerra a elaboração;
  2. se o responsável mudou, um `A` com o novo responsável (e, se o cronômetro estava aberto e
     a etapa **não** mudou, antes dele um `P` com a observação "Troca de colaborador");
  3. se a etapa mudou, um `E` com o responsável de antes.
- **ETP-06. Responsável sugerido ao mover.** O diálogo de mover já abre com:
  - **teste:** quem fez o teste da última vez, se ainda for do setor de teste; senão, ninguém;
  - **elaboração:** quem desenvolveu na última passagem por ela; se essa pessoa for de outro
    setor, a lista abre mostrando todos os setores para ela aparecer selecionada;
  - **Atendimento:** ninguém (ETP-04);
  - **demais etapas:** o responsável atual; se for de outro setor, a lista também abre mostrando todos os
    setores. *Acréscimo: #50.* Se estiver inativo, ninguém: a tarefa vai sem responsável. *Acréscimo: #89.*
- **ETP-07. Teste só com o setor de teste.** Na etapa de teste, o seletor de responsável oferece apenas
  os colaboradores do setor de teste (ETP-23). Sem ninguém ativo no setor, o diálogo avisa.
  O servidor recusa, ao mover para a etapa de teste e ao trocar o responsável nela, quem não é colaborador
  ativo do setor de teste, também para o administrador. Sem responsável é aceito. A tarefa que já estava no teste com
  alguém de fora pode sair normalmente. *Acréscimo: M03 (#41, #43).*
- **ETP-17. Trocar o responsável sem mover.** Fora do diálogo de mover, a troca de responsável
  segue a mesma permissão de ETP-03 (com responsável, só ele ou um administrador). Trocar para o
  mesmo responsável não grava nada. Com o cronômetro aberto, a troca o fecha e grava um `P` com a
  observação "Troca de colaborador", o responsável de antes e a etapa (como em ETP-05, *acréscimo: #42*),
  antes do `A` com o novo responsável. *Registrada no M01, a
  partir do código, para poder ser testada; não muda o comportamento.* A troca segue também ETP-04 e
  ETP-07. *Acréscimo: M03 (#41, #43).*
- **ETP-08. Responsáveis por setor.** Nas outras etapas, o seletor mostra os colaboradores do
  setor da tarefa, com a opção de mostrar todos os setores.
- **ETP-19. Trocar o responsável de várias tarefas.** Com tarefas marcadas (ETP-16), o botão
  "Trocar responsável" da barra de seleção troca o responsável de todas sem mudar a etapa. É
  obrigatório escolher alguém (não há "Sem responsável" no lote). Ficam de fora, riscadas e com o
  motivo: as do Atendimento (ETP-04), as que a pessoa não pode alterar (ETP-03) e, se o escolhido
  não for do setor de teste, as da etapa de teste (ETP-07). As que já estão com o escolhido são ignoradas.
  Se nenhuma pode ser alterada, o diálogo abre com todas riscadas e o confirmar desabilitado. Se
  todas as que podem ser alteradas já estão com o escolhido, o confirmar fica habilitado, nada é
  enviado nem gravado, e o aviso final diz "Nenhuma tarefa precisou mudar: todas já estavam com
  <escolhido>." (decisão P7 do [M02](../marcos/M02-kanban-diretor/spec.md)).
  O seletor segue ETP-07 quando todas estão no teste, ETP-08 quando nenhuma está (todos os setores
  se forem de setores diferentes) e mostra todos os setores quando a seleção mistura as duas. Cada
  tarefa é trocada como se fosse sozinha (ETP-17), uma depois da outra; uma falha não interrompe as
  outras, e o aviso final diz quais ficaram. *Origem: M02 (#18).*

### Quadro: filtros e resumo

- **ETP-20. Filtros do quadro.** O Kanban filtra por Colaborador (com a opção "Sem responsável" e,
  por padrão, o colaborador logado) e por Cliente; não há filtro de Projeto. A busca do filtro de
  Cliente acha pela razão social e pelo nome fantasia, qualquer que seja o exibido (*acréscimo: #39*). Escolhido um ou mais
  clientes, o filtro de Colaborador lista só os responsáveis por tarefas desses clientes. O quadro
  abre filtrado pelo colaborador logado, para todos, inclusive o administrador. "Limpar filtros"
  esvazia o filtro de cliente; o de colaborador volta, para quem não é administrador, a só ele
  mesmo, e, para o administrador, fica sem ninguém escolhido (tarefas de todos). O resumo
  (ETP-18) segue o filtro de cliente e ignora o de colaborador. *Origem: M02 (#38).*
- **ETP-18. Resumo por colaborador e etapa.** No Kanban, o botão "Resumo" abre, acima do quadro,
  uma tabela com uma linha por colaborador e uma coluna por etapa ativa, na ordem do quadro,
  sem Atendimento e sem a etapa final, mais o total por colaborador e uma linha de totais. Entram
  só colaboradores com ao menos uma tarefa nas colunas mostradas, em ordem alfabética, e as tarefas
  sem responsável fora do Atendimento ficam numa linha "Sem responsável", no fim. Zero aparece como
  "—". Na etapa de elaboração, o número mostra, ao passar o mouse, quantas tarefas estão Reservadas
  (ETP-09) e quantas estão na faixa "Em elaboração", como as faixas da coluna no quadro. Sem tarefa
  nas colunas, o painel mostra "Nenhuma tarefa em aberto.". O resumo conta as mesmas tarefas que o
  quadro mostra com os filtros de cliente (ETP-20), ignora o filtro de colaborador e é visível para
  todos. Clicar no nome de um colaborador, ou em "Sem responsável", filtra o quadro por ele e fecha
  o painel. O navegador lembra se o painel ficou aberto. *Origem: M02 (#17).*

### Situação da tarefa

- **ETP-09. Reservado.** A tarefa está "Reservada" quando está na etapa de elaboração e **nunca**
  foi iniciada nessa etapa. O início em outra etapa, como a análise ou o teste, não conta (vale a etapa
  gravada no `I`; o `I` antigo sem etapa conta). Se voltar do teste para a elaboração depois de iniciada
  nela, não volta a ser reservada, porque já foi elaborada. *Alterada: M05 (#25).* *Por quê:* separa o que alguém vai fazer
  do que já está sendo feito, como o status "Reservado" do sistema antigo.
- **ETP-10. Status.** "Em andamento" com o cronômetro aberto; "Pausada" se houve pausa depois da
  última mudança de etapa; senão, "Ociosa".
- **ETP-11. Iniciar.** Só é possível iniciar uma tarefa que está numa etapa (não em Atendimento),
  tem responsável e não está em andamento. Só o responsável ou um administrador pode iniciar. O
  início é permitido em qualquer etapa, e o evento `I` grava a etapa em que aconteceu.
- **ETP-14. Uma tarefa em andamento por pessoa.** O responsável não pode iniciar uma tarefa se
  já tiver outra em andamento: o sistema pede que ele pause a outra antes.
- **ETP-12. Pausar.** Só é possível pausar uma tarefa em andamento, e só o responsável ou um
  administrador pode fazê-lo.
- **ETP-24. Pausa automática no limite da sessão.** A tarefa em andamento é pausada quando termina a sessão mais
  recente do responsável (12h a partir do login, `Jwt:ExpirationMinutes`), com a hora do limite, mesmo que o sistema
  só perceba depois, e a observação "Pausada automaticamente: sessão expirada.". Um novo login renova o limite; o que já
  tinha vencido é pausado antes. Sair do sistema não pausa nem muda o limite. Se a sessão do responsável não cobre o
  início (um administrador iniciou por ele, por exemplo), o limite conta a partir do início da tarefa. *Por quê:* o
  cronômetro esquecido distorce o tempo realizado (COM-09). *Origem: M06 (#22).*
- **ETP-25. Pausa automática no fim do expediente.** No horário do campo "Fim do expediente (agenda e pausa
  automática)" da configuração (18:00 por padrão), todas as tarefas em andamento são pausadas com esse horário, em
  nome do responsável, com a observação "Pausada automaticamente: fim do expediente.". Vale todos os dias, para
  qualquer pessoa e etapa. A tarefa iniciada nesse horário ou depois segue até o limite da sessão (ETP-24) ou o fim do
  expediente seguinte, o que vier primeiro. Mudar o horário vale na hora: se o novo já passou, o que está em
  andamento é pausado ao salvar, com a hora de salvar. *Por quê:* quem esquece de pausar acumulava horas até a sessão
  acabar. *Origem: M07 (#20).*
- **ETP-26. Aviso da pausa automática.** Nos 10 minutos antes da pausa (ETP-24, ETP-25), o responsável com o sistema
  aberto recebe um aviso, uma vez, com a hora, o motivo e como continuar, e o cronômetro mostra a hora da pausa. Quando
  a pausa do fim do expediente acontece, um segundo aviso diz a hora gravada. A pausa manual não avisa. *Por quê:* quem
  faz hora extra precisa iniciar a tarefa de novo. *Origem: M08 (#30).*
- **ETP-21. Elaborado por.** O detalhe da tarefa no Kanban mostra "Elaborado por" quando ela já passou pela
  elaboração: é o responsável pela última passagem por ela, o mesmo que a Comissão credita (COM-10). Se mais de
  uma pessoa elaborou, vale a última. Não aparece na tarefa que nunca passou pela elaboração (o crédito de COM-11 é
  da Comissão, e não quer dizer que a pessoa elaborou), nem enquanto ela está na elaboração, quando quem elabora é o
  responsável. Na etapa de teste, o cartão também mostra "Elaborado por", e o responsável aparece como "Testando:".
  *Por quê:* quem testa lia o nome de quem lançou como o de quem fez. *Origem: #71.*

### Projeto

- **ETP-13. Conclusão automática.** O projeto fica concluído quando todas as tarefas dele estão
  na etapa final, e volta a ficar em aberto se alguma sair dela. A conclusão é registrada no
  histórico do projeto.

## Dependências do cadastro

| Depende de | Como é reconhecido | Se mudar |
|---|---|---|
| Etapa final | flag | Seguro contra renomeação. |
| Etapa de teste | flag | Seguro contra renomeação. |
| Etapa de elaboração | flag (ETP-22) | Seguro contra renomeação. Sem nenhuma marcada, ETP-22 diz o que acontece. |
| Setor de teste | flag (ETP-23) | Seguro contra renomeação. Sem nenhum marcado, ninguém pode ser responsável na etapa de teste: o seletor fica vazio, com o aviso, e o servidor recusa; mover sem responsável continua possível. |

## Problemas conhecidos

- Nenhum.

## Perguntas em aberto

- Nenhuma.

## Divergências conhecidas do código

- Nenhuma no código. Nos dados, o `I` e o `P` gravados antes da 1.15.0 têm quem clicou, e não o responsável (#48);
  não foram corrigidos. O `P` da troca de responsável dessa época está sem colaborador e sem etapa (#42).

## Onde está no código

- Mover, trocar responsável, iniciar e pausar: `ProjetosController` (`MoverEtapa`, `TrocarColaborador`, `IniciarTarefa`, `PausarTarefa`)
- O que o servidor confere e grava ao mover e ao trocar o responsável: `Backend/API/Regras/RegrasDeMover.cs`
  (`Mover`: ETP-15, ETP-03, ETP-04 e ETP-07, nesta ordem, e os eventos de ETP-05; `Trocar`: ETP-03, o mesmo
  responsável de ETP-17, ETP-04 e ETP-07, nesta ordem, e os eventos de ETP-17), chamadas por
  `ProjetosController.MoverEtapa` e `TrocarColaborador` numa transação que trava a tarefa
  (`ProjetosDAO.ObterTarefaComTravaAsync`; ADR 0003)
- Status e Reservado: `Backend/API/DB/DAOs/TarefaSql.cs` (`StatusAtual`, `ElaboracaoJaIniciada`),
  `Frontend/src/utils/situacaoTarefa.js` (faixa "Reservado" da coluna em `faixasDaColuna`, chamada por `ColunaKanban`)
- Diálogo de mover e seletor de responsável: `Frontend/src/app/projetos/kanban/components/DialogoMoverTarefa.js`,
  que chama `Frontend/src/app/projetos/kanban/utils/regrasMover.js` (ETP-06: `responsavelSugerido`,
  `sugestoesDoDialogo`, `valorInicialDoSeletor`; ETP-07 e ETP-08: `opcoesDoSeletor`, `avisoSetorDeTesteVazio`;
  ETP-16: `responsaveisEscolhidos` e o "Manter o sugerido de cada tarefa") e
  `Frontend/src/app/projetos/kanban/utils/opcoesResponsavel.js` (`colaboradoresAtivos`, chamado por
  `kanban/page.js`, e as opções por setor); o último responsável pelo teste e pela elaboração vem de
  `ProjetosDAO.ObterTarefasKanbanAsync` (`UltimoResponsavelTesteId`, `UltimoResponsavelElaboracaoId`)
- Quem pode mover no quadro (ETP-03, ETP-15, ETP-16): `Frontend/src/app/projetos/kanban/utils/regrasMover.js`
  (`motivoParaNaoMover`, `separarPorPermissao`; antecipa a recusa de `RegrasDeMover.Mover`), chamado por `QuadroKanban.handleDragEnd`
- Mover várias em sequência e o aviso final (ETP-16): `Frontend/src/app/projetos/kanban/utils/moverVarias.js`
  (`moverEmSequencia`, `avisoFinalDeMoverVarias`), chamado por `kanban/page.js handleMoverVarias`
- Filtros do quadro (Colaborador e Cliente, sem Projeto; ETP-20): `Frontend/src/app/projetos/kanban/utils/filtrosKanban.js` (`filtrosIniciais`,
  `filtrosPadrao`, `alterarFiltros`, `temFiltroAtivo`, `projetosAtivosDoKanban`, `clientesParaFiltro`
  com `utils/nomeCliente.js`, `colaboradoresParaFiltro` e `parametrosDoKanban`), chamado por
  `kanban/page.js`, `components/FiltrosKanban.js` e `api/kanban.js getTarefasKanban`. O
  `GET api/projetos/kanban` também não filtra por projeto: um pedido antigo com esse filtro é aceito, e ele
  é ignorado
- Ordem das colunas do quadro e tarefas por coluna (ETP-01): `Frontend/src/app/projetos/kanban/utils/colunasDoQuadro.js`
  (`etapasDoQuadro`, `tarefasPorColuna`), chamado por `QuadroKanban` e pelo resumo
- Resumo por colaborador e etapa (ETP-18):
  `Frontend/src/app/projetos/kanban/utils/resumoKanban.js` (`montarResumoDoKanban`, com a divisão da
  elaboração por `faixasDaColuna`; `filtrosDoResumo`, que segue o filtro de cliente e ignora o de
  colaborador; `filtrosAoEscolherNoResumo` e `escolherNoResumo`, o clique num nome ou em "Sem
  responsável"; `painelResumoInicial` e `gravarPainelResumo`, o painel lembrado no navegador, chave
  `asm_kanban_resumo_aberto`), mostrado por `kanban/components/ResumoKanban.js`; o botão "Resumo" fica
  em `components/FiltrosKanban.js`, e `kanban/page.js` lê `GET api/projetos/kanban` com
  `filtrosDoResumo(filtros)` (chave `['kanban-tarefas', { colaboradorIds: [], clienteIds }]`, que mover,
  trocar, iniciar e pausar invalidam), só com o painel aberto
- Trocar o responsável de várias tarefas (ETP-19): botão "Trocar responsável" na barra de seleção de
  `kanban/components/QuadroKanban.js`, que abre `kanban/components/DialogoTrocarResponsavelVarias.js`;
  as regras em `Frontend/src/app/projetos/kanban/utils/trocarVarias.js` (`separarParaTrocar`, o que fica
  riscado e por quê, ETP-03, ETP-04 e ETP-07; antecipa a recusa de `RegrasDeMover.Trocar`; `seletorDaTroca`, ETP-07 e ETP-08, sem "Sem responsável";
  `podeConfirmarTroca`; `dialogoDaTroca`, que junta as três para o diálogo; `avisoFinalDaTroca`);
  `kanban/page.js handleTrocarVarias` chama `moverEmSequencia` (`utils/moverVarias.js`) com
  `trocarColaboradorTarefa` (`PUT api/projetos/tarefas/{id}/colaborador`, `ProjetosController.TrocarColaborador`,
  ETP-17) por tarefa, sem endpoint de lote (convenção "Ação em lote", `specs/convencoes/codigo.md`)
- Elaborado por (ETP-21): `MontagemDeItens.QuemElaborou`, com os eventos de `ProjetosDAO.ObterEventosDasPassagensAsync`,
  em `GET api/projetos/kanban` (`elaboradoPorId`, `elaboradoPorNome`); na tela, `kanban/components/CartaoTarefa.js`,
  `DialogoVisualizarTarefa.js` e `kanban/utils/textoDoResponsavel.js`. Testes: `Backend/API.Testes/QuemElaborouTestes.cs`
- Cadastro de etapas (ETP-02, ETP-22): `Backend/API/Models/Etapa.cs`, `EtapasController`; na tela,
  `Frontend/src/app/cadastros/etapas/utils/marcacoesDaEtapa.js` e o aviso em `etapas/page.js`
- Cadastro de setores (ETP-23): `Backend/API/Models/Setor.cs`, `SetoresController`; na tela,
  `Frontend/src/app/cadastros/setores/utils/setorDaApi.js`
- Marcação inicial em banco já existente: `Backend/Database/migration_M04.sql`. Testes das marcações e do
  script: `Backend/API.Testes/MarcacoesDoCadastroTestes.cs`
- ETP-26: `Frontend/src/utils/avisoDePausa.js`, `Frontend/src/hooks/useAvisoDePausa.js`. Testes:
  `Frontend/testes/avisoDePausa.test.js`
- ETP-24 e ETP-25: `Backend/API/Regras/LimiteDaTarefa.cs`, `Backend/API/Services/PausaAutomaticaProcessor.cs` (rotina, login e
  mudança do horário na configuração). Testes:
  `Backend/API.Testes/PausaAutomaticaTestes.cs`
- ETP-09: `TarefaSql.EhInicioDaElaboracao`. Testes: `Backend/API.Testes/ReservadoPeloInicioNaElaboracaoTestes.cs` e os casos M05
- As regras pela marcação: `TarefaSql.EhEtapaElaboracao` e `PassagemPelaElaboracao` nas consultas; a API devolve
  `ehEtapaElaboracao` (etapas, tarefas, eventos e linhas) e `ehSetorTeste` (colaborador), e a tela só lê esses campos.
  Testes: `Backend/API.Testes/RegrasPelasMarcacoesTestes.cs` e os casos M04
- Conclusão do projeto: `ProjetosDAO.AtualizarStatusConclusaoProjetoAsync`
- Casos de teste: `Testes/casos/kanban/` (um por cenário do M01 e do M02; os filtros do quadro,
  `abrirKanban` e `filtrarQuadro`, a partir do M02-60; o resumo, `abrirResumo`, de M02-03 a M02-20 e de
  M02-27 a M02-30; o clique no resumo, `escolherNoResumo`, em M02-21 e M02-22; o painel lembrado,
  `abrirKanban`, em M02-01, M02-25 e M02-26; os cartões por coluna, `carregarKanban`, em M02-23; a troca de
  responsável em lote, `abrirDialogoTrocarVarias` e `trocarVarias`, de M02-33 a M02-58 e em M02-66; mover, trocar responsável,
  iniciar, pausar, mover várias, trocar várias, conclusão do projeto e o status, o Reservado e o último responsável
  pelo teste e pela elaboração que o Kanban devolve pela API em
  `Backend/API.Testes/CasosDoKanbanTestes.cs`; mover e trocar conferidos no servidor, de M03-26 a M03-52, que rodam também
  sem banco, com os outros casos de `mover` e `trocarResponsavel`, em `Backend/API.Testes/RegrasDeMoverTestes.cs`;
  o lote com o quadro desatualizado em M03-55 e M03-56; o que o quadro barra pedido direto ao servidor,
  M03-54, nos dois arquivos; o pedido antigo com filtro de projeto em M03-58; arrastar, a faixa Reservado, o diálogo de mover e
  mover várias e trocar várias no quadro em `Frontend/testes/casos/executor.js`)
