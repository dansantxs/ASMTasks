# Spec — M03: Regras de negócio no servidor: crédito da Comissão e regras de mover

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 24/12/2026 |
| **Requisitos** | COM-01 a COM-17, COM-19 a COM-21 ([comissao.md](../../dominio/comissao.md)); ETP-03 a ETP-05, ETP-07, ETP-15 a ETP-17, ETP-19, ETP-20 ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); COM-22 é nova, e COM-02, COM-10, COM-11, ETP-04, ETP-07, ETP-15 e ETP-17 ganham texto (proposta na seção 4) |
| **ADRs** | 0001, 0002 |
| **Issue** | #43, que absorve a #41 |
| **Design** | [design.md](design.md) |

**Origem.** No M01 o Daniel escolheu o caminho 1: testar as regras onde estavam e levá-las ao servidor
depois. Este é o depois. Os casos do M01 e do M02 são a rede de segurança: os mesmos dados têm de dar
o mesmo resultado antes e depois, menos nos pontos da seção 5, que o Daniel decide no G2.

## 1. Objetivo

O crédito da comissão passa a ter um cálculo só, no servidor: o Relatório de Comissão e o ranking de
tarefas concluídas do Início mostram sempre o mesmo número, e a tela só exibe. As regras de mover e de
trocar o responsável passam a valer também para quem não usa a tela: o servidor recusa o que o quadro
já não deixa fazer.

## 2. Cenários de aceite

Personagens (dados de teste, não do cadastro real): **Ana** e **Caio** (setor Desenvolvimento), **Beto** e
**Bia** (setor Suporte), **Adm** (administrador; os demais não são). Etapas, nessa ordem: **Análise**,
**Elaboração** (reconhecida pelo nome), **Aprovação** (flag "Etapa de Teste") e **Concluído** (flag
"Etapa Final"). Período de exemplo: novembro de 2026; no Início, o período "Mês anterior" visto em
15/12/2026. "Ranking" é a lista "Tarefas Concluídas por Colaborador" do Início.

Salvo quando o cenário diz outra coisa, "recusado" quer dizer que o servidor responde com erro e
mensagem, a tarefa fica como estava (etapa, responsável e cronômetro) e nada entra no histórico. Os
cenários de mover e trocar falam do pedido feito direto ao servidor, sem passar pelo quadro.

### Relatório de Comissão calculado no servidor

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-01 | Os dados dos casos M01-07 a M01-37 e M01-39 a M01-54 | O Relatório de Comissão é pedido ao servidor, com o período, o tipo, o colaborador e a ordem de cada caso | O servidor devolve os mesmos itens, linhas, créditos, seções e Resumo que cada caso já espera; o esperado dos casos não muda (COM-02 a COM-17, COM-19 a COM-21) | backend · Testes/casos/comissao/, os casos que o cenário cita, com o `entao` sem mudança, pela API com banco (Backend/API.Testes/CasosDaComissaoTestes.cs › CasoDaComissao) e na função pura (Backend/API.Testes/RelatorioDeComissaoTestes.cs › CasoDaComissao). Os ramos que os casos não alcançam: Backend/API.Testes/RamosDaComissaoTestes.cs › RamoDaTraducao e CamposDeExibicao |
| M03-02 | Hoje é 15/12/2026 | O relatório abre | O período é 01/11/2026 a 30/11/2026, como em M01-06 (COM-01) | backend · Testes/casos/comissao/M03-02.json, pela API com banco (Backend/API.Testes/CasosDaComissaoTestes.cs › CasoDeOutraAcao) e na função pura (Backend/API.Testes/RelatorioDeComissaoTestes.cs › PeriodoPadraoDoCaso) |
| M03-03 | Hoje é 10/01/2027 | O relatório abre | O período é 01/12/2026 a 31/12/2026 (COM-01) | backend · Testes/casos/comissao/M03-03.json, como M03-02 |
| M03-04 | Os eventos dos casos M01-103 e M01-104 | O Histórico de Tarefas (visão Agrupada) e o Histórico de Atendimentos são montados | A saída é a mesma já guardada nesses casos: os Históricos usam a mesma montagem e não mudam | backend · Testes/casos/historico/M01-103.json e M01-104.json, sem mudança no `entao`, pela API com banco (Backend/API.Testes/CasosDosHistoricosTestes.cs › CasoDosHistoricos) e na função pura (Backend/API.Testes/ItensDosHistoricosTestes.cs › SaidaGuardada). Filtros, corte e ordem: os outros testes desses dois arquivos e Frontend/testes/itensDosHistoricos.test.js. Tela, manual: os dois Históricos com a API simulada, 27 combinações de visão e filtros, comparando a tabela, o texto do PDF e as células do Excel (este só com a correção do defeito anterior em cópia fora do repositório), em 25/12/2026 (notas/desenvolvedor-M03f.md) |
| M03-05 | O relatório de um mês com tarefas e atendimentos concluídos | A pessoa vê a Detalhada e o Resumo na tela e exporta os dois | A tela e os arquivos exportados mostram os mesmos itens, a mesma ordem e os mesmos totais de antes do marco | backend + frontend · Testes/casos/comissao/M03-05.json: a resposta do servidor no backend e as linhas do PDF e do Excel no frontend, iguais às guardadas do cálculo antigo. Pedido e erro: Frontend/testes/relatorioDaComissao.test.js. Tela, manual: Relatórios › Comissão no Chromium com a API simulada, em 24/12/2026; a tabela, o Excel e o PDF iguais aos da versão anterior nas duas visões (notas/desenvolvedor-M03d.md). Variações da exportação (vazio, colunas desligadas, título do total) e período: Frontend/testes/relatorioDaComissao.test.js. Data em branco: Backend/API.Testes/FronteirasDaComissaoTestes.cs › DataEmBranco. Nome do cliente e Reservado na montagem que os Históricos também usam: Backend/API.Testes/ItensDosHistoricosTestes.cs › NomeDoCliente e Reservado |
| M03-06 | Uma cópia dos dados de produção, com os três últimos meses fechados | O relatório de cada mês é gerado na versão anterior e na nova, nos tipos Elaboração, Atendimentos e Aprovação | Os totais por colaborador são iguais; toda diferença é uma tarefa dos casos de M03-09 ou M03-11 (decisões P4 e P5) | manual, do decisor · roteiro em notas/roteiro-M03-06.md; conferido pelo decisor em 24/12/2026, antes do merge do PR #79; data do backup, meses e diferenças não informados |

### Um crédito só: Comissão e ranking do Início

Hoje a Comissão e o ranking têm cálculos separados, que dão resultados diferentes em alguns dados. A
coluna "Hoje" da seção 5 mostra cada diferença. Nesta tabela, "o crédito" é o dos dois lugares.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-07 | Tarefa elaborada por Ana quando a etapa se chamava "Elaboração", testada e concluída por Beto em novembro; depois a etapa foi renomeada para "Programação" | A Comissão e o ranking de novembro são gerados | O crédito é de Ana nos dois: vale o nome que a etapa tinha na passagem, e o item não ganha a linha "Sem passagem pela elaboração" (COM-10, decisão P2) | backend · Testes/casos/comissao/M03-07.json, pela API com banco (Backend/API.Testes/CasosDaComissaoTestes.cs › CasoDeOutraAcao) e na função pura (Backend/API.Testes/RelatorioDeComissaoTestes.cs › CasoDeOutraAcao), a Comissão e o ranking nas duas |
| M03-08 | Tarefa que passou com Ana pela etapa então chamada "Produção", foi testada e concluída por Beto em novembro; depois a etapa foi renomeada para "Elaboração" | A Comissão e o ranking de novembro são gerados | O crédito é de Beto nos dois, por COM-11 (a passagem mais recente que não é a final é a Aprovação) (decisão P2). *Desde o M04 (#23): vale a etapa marcada hoje, e o crédito é de Ana.* | backend · Testes/casos/comissao/M03-08.json, como M03-07 |
| M03-09 | Tarefa que passou pela Análise com Caio, voltou ao Atendimento, onde ficou com Bia como responsável (dado gravado antes deste marco), e foi levada a Concluído em novembro com Beto | A Comissão e o ranking de novembro são gerados | O crédito é de Caio nos dois: o Atendimento não é etapa e não dá crédito (COM-11, decisão P4) | backend · Testes/casos/comissao/M03-09.json, pela API com banco (Backend/API.Testes/CasosDaComissaoTestes.cs › CasoDeOutraAcao), com o ranking do Início, e na função pura (Backend/API.Testes/RelatorioDeComissaoTestes.cs › CasoDeOutraAcao). O segundo passo de COM-11 e a tarefa em que só o Atendimento teve responsável: Backend/API.Testes/RamosDaComissaoTestes.cs › RamoDaTraducao |
| M03-10 | Tarefa levada a Concluído com Beto em 05/11, reaberta para a Análise sem responsável em 10/11 e concluída de novo, sem responsável, em 12/11 | A Comissão e o ranking de novembro são gerados | O crédito é de Beto nos dois: é o responsável pela passagem mais recente que teve alguém (COM-11, item 2) | backend · Testes/casos/comissao/M03-10.json, como M03-07 |
| M03-11 | Tarefa elaborada por Ana e levada a Concluído em 30/11 às 23:59:59 e meio segundo | A Comissão e o ranking de novembro são gerados | A tarefa conta em novembro nos dois: o último segundo do período entra inteiro (COM-02, decisão P5) | backend · Testes/casos/comissao/M03-11.json, como M03-09. O corte dos Históricos: Backend/API.Testes/CasosDaComissaoTestes.cs › HistoricoMantemOCorte; Backend/API.Testes/FronteirasDaComissaoTestes.cs › Bordas (o meio segundo na tarefa; no atendimento, que o banco guarda em segundos inteiros, as bordas em segundos inteiros) e HistoricosMantemOCorte |
| M03-12 | A tarefa de M03-11 | A Comissão e o ranking de dezembro são gerados | A tarefa não conta em dezembro em nenhum dos dois (COM-03) | backend · Testes/casos/comissao/M03-12.json, como M03-09; o atendimento, concluído em segundo inteiro: Backend/API.Testes/FronteirasDaComissaoTestes.cs › Bordas |
| M03-13 | Nenhuma etapa com a flag "Etapa Final", e uma tarefa elaborada por Ana com movimento em novembro | A Comissão e o ranking de novembro são gerados | A tarefa conta para Ana nos dois ("Dependências do cadastro" de comissao.md, decisão P3) | backend · Testes/casos/comissao/M03-13.json, como M03-07; a tarefa só com movimento antes do período: Backend/API.Testes/CasosDoInicioTestes.cs › SemEtapaFinalSoOMovimentoDoPeriodo |
| M03-14 | Um mês com tarefas elaboradas, tarefas sem passagem pela Elaboração, uma reaberta e reconcluída, uma devolvida da final e uma sem nenhum responsável | A Comissão, no tipo Elaboração, e o ranking são gerados para o mesmo período, sem filtro de colaborador nem de cliente | Cada colaborador tem no ranking o mesmo total de tarefas que no Resumo, e quem não está num não está no outro (COM-22) | backend · Testes/casos/comissao/M03-14.json, como M03-07; o teste compara também o Resumo com o ranking, pessoa a pessoa. O mesmo com os dados de todos os casos da Comissão: Backend/API.Testes/RankingDeTarefasTestes.cs › MesmoCreditoEmTodosOsCasos. Limite da lista, janela do período, reabertura depois dele e tarefa em que só o Atendimento teve responsável: Backend/API.Testes/CasosDoInicioTestes.cs › LimiteDaLista, JanelaDoPeriodo, ReabertaDepoisDoPeriodo e SoOAtendimentoTeveResponsavel. As janelas, sem banco: Backend/API.Testes/RankingDeTarefasTestes.cs › JanelaDeCadaPeriodo |

### Ranking do Início

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-15 | Tarefa elaborada por Ana, testada por Beto e levada por ele a Concluído em novembro | O ranking de novembro é gerado | Conta 1 para Ana e nada para Beto (COM-10, COM-13) | backend · Testes/casos/inicio/M03-15.json, pela API com banco (Backend/API.Testes/CasosDoInicioTestes.cs › CasoDoInicio) e na função pura (Backend/API.Testes/RankingDeTarefasTestes.cs › RankingDoCaso) |
| M03-16 | Tarefa que foi da Análise (Caio) direto para Concluído (Beto) em novembro | O ranking de novembro é gerado | Conta 1 para Caio (COM-11) | backend · Testes/casos/inicio/M03-16.json, como M03-15 |
| M03-17 | Tarefa concluída em novembro em que nenhuma passagem teve responsável | O ranking de novembro é gerado | A tarefa não conta para ninguém, sem erro (COM-05) | backend · Testes/casos/inicio/M03-17.json, como M03-15 |
| M03-18 | Tarefa elaborada por Ana, levada a Concluído em 05/11 e devolvida para a Aprovação em 20/11 | O ranking de novembro é gerado | A tarefa não conta, como na Comissão (M01-13) (COM-03, decisão P1) | backend · Testes/casos/inicio/M03-18.json, como M03-15 |
| M03-19 | A tarefa de M03-18 | O card "Concluídas no período" do Início é gerado para novembro | O card continua contando a tarefa: ele conta a entrada na etapa final e não muda (decisão de 30/10/2026) | backend · Testes/casos/inicio/M03-19.json, só pela API com banco (Backend/API.Testes/CasosDoInicioTestes.cs › CasoDoInicio) |
| M03-20 | Tarefa elaborada por Ana, levada a Concluído em 05/11, reaberta em 10/11 e concluída de novo em 20/11 | O ranking de novembro é gerado | A tarefa conta uma vez para Ana (COM-03) | backend · Testes/casos/inicio/M03-20.json, como M03-15 |
| M03-21 | Tarefa levada a Concluído em 25/10, com o responsável trocado em 10/11 | O ranking de novembro é gerado | A tarefa não conta em novembro (COM-03) | backend · Testes/casos/inicio/M03-21.json, como M03-15 |
| M03-22 | Dois colaboradores com o mesmo nome, um com 3 tarefas creditadas em novembro e o outro com 2 | O ranking de novembro é gerado | São duas linhas, uma com 3 e outra com 2, e cada uma lista só as tarefas da pessoa (COM-22, decisão P1) | backend · Testes/casos/inicio/M03-22.json, como M03-15; homônimos com o mesmo total: Backend/API.Testes/CasosDoInicioTestes.cs › HomonimosEmpatados. Tela, manual: Início no Chromium com a API simulada, em 24/12/2026; duas linhas com o mesmo nome, cada uma abrindo a sua lista, também depois de "Ver todos" e "Ver menos" |
| M03-23 | Nenhuma tarefa concluída em novembro | O ranking de novembro é gerado | O ranking sai vazio, sem erro | backend · Testes/casos/inicio/M03-23.json, como M03-15 |
| M03-24 | Adm com o filtro de colaborador do Início em Ana | O Início abre | O ranking não aparece, como hoje: ele é só da visão geral | backend · Testes/casos/inicio/M03-24.json, como M03-19; quem não é administrador: Backend/API.Testes/CasosDoInicioTestes.cs › SemRankingParaQuemNaoEAdministrador; quem vê o ranking, sem banco: Backend/API.Testes/RankingDeTarefasTestes.cs › SoNaVisaoGeral. Tela, manual: Início no Chromium com a API simulada, em 24/12/2026; com o filtro em Ana, o ranking não aparece |
| M03-25 | Atendimento atribuído a Ana e a Bia e concluído por Bia em novembro | O Início é gerado para novembro | O ranking de tarefas não conta o atendimento, e "Atendimentos Realizados por Colaborador" continua contando 1 para Ana e 1 para Bia, como hoje | backend · Testes/casos/inicio/M03-25.json, como M03-15; o ranking de atendimentos, só pela API com banco |

### Mover: o servidor confere o Atendimento (ETP-15, ETP-04)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-26 | Tarefa no Atendimento, sem responsável | Caio pede para movê-la para a Análise com ele como responsável | Recusado por falta de permissão (403), com "Apenas um administrador pode tirar uma tarefa do Atendimento." (ETP-15, #41) | backend · Testes/casos/kanban/M03-26.json |
| M03-27 | Tarefa na Análise com Caio | Caio pede para devolvê-la ao Atendimento | Recusado por falta de permissão (403), com "Apenas um administrador pode devolver uma tarefa para o Atendimento." (ETP-15, #41) | backend · Testes/casos/kanban/M03-27.json |
| M03-28 | Tarefa na Análise sem responsável | Caio pede para devolvê-la ao Atendimento | Recusado como em M03-27: a liberação de ETP-03 para tarefa sem responsável não vale para o Atendimento (ETP-15) | backend · Testes/casos/kanban/M03-28.json |
| M03-29 | Tarefa na Elaboração com Ana, cronômetro fechado | Adm pede para devolvê-la ao Atendimento mandando Ana como responsável | A tarefa vai para o Atendimento sem responsável (ETP-04, #41) | backend · Testes/casos/kanban/M03-29.json |
| M03-30 | Tarefa na Elaboração com Ana, cronômetro aberto | Adm faz o pedido de M03-29 | O histórico ganha, nesta ordem, um `F`, um `A` sem colaborador e um `E` com Ana, e o cronômetro fica fechado: o mesmo de quando o pedido já vem sem responsável (ETP-04, ETP-05) | backend · Testes/casos/kanban/M03-30.json |
| M03-31 | Tarefa no Atendimento, sem responsável | Adm pede para "movê-la" para o próprio Atendimento com Ana como responsável | A tarefa continua no Atendimento sem responsável e nada é gravado no histórico (ETP-04) | backend · Testes/casos/kanban/M03-31.json |

### Mover: o servidor confere o teste só com o Suporte (ETP-07)

A mensagem da recusa por ETP-07 é "Na etapa de teste, o responsável tem de ser um colaborador ativo do
setor Suporte." (decisão P8).

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-32 | Tarefa na Elaboração com Ana, cronômetro aberto | Ana pede para movê-la para a Aprovação com Caio | Recusado com a mensagem de ETP-07; a tarefa continua na Elaboração com Ana e com o cronômetro aberto (ETP-07, #41) | backend · Testes/casos/kanban/M03-32.json |
| M03-33 | A mesma tarefa | Adm pede para movê-la para a Aprovação com Caio | Recusado do mesmo jeito: a regra vale também para o administrador (ETP-07) | backend · Testes/casos/kanban/M03-33.json |
| M03-34 | Tarefa na Elaboração com Ana | Ana pede para movê-la para a Aprovação sem responsável | A tarefa vai para a Aprovação sem responsável, como o seletor permite hoje (ETP-07) | backend · Testes/casos/kanban/M03-34.json |
| M03-35 | Beto inativo no cadastro | Ana pede para mover a tarefa dela para a Aprovação com Beto | Recusado com a mensagem de ETP-07: o seletor também só oferece os ativos (ETP-07, decisão P6) | backend · Testes/casos/kanban/M03-35.json |
| M03-36 | Um responsável que não existe no cadastro | Ana pede para mover a tarefa dela para a Aprovação com ele | Recusado com a mensagem de ETP-07, e não com erro inesperado | backend · Testes/casos/kanban/M03-36.json |
| M03-37 | O setor "Suporte" renomeado para "Atendimento ao Cliente" | Ana pede para mover a tarefa dela para a Aprovação com Beto | Recusado com a mensagem de ETP-07: ninguém é reconhecido como Suporte ("Dependências do cadastro"). *Desde o M04 (#23): Beto é aceito.* | backend · Testes/casos/kanban/M03-37.json |
| M03-38 | O mesmo setor renomeado | Ana pede para mover a tarefa dela para a Aprovação sem responsável | A tarefa vai: a renomeação não trava o fluxo, só a escolha do responsável ("Dependências do cadastro") | backend · Testes/casos/kanban/M03-38.json |
| M03-39 | O setor chamado "SUPORTE TÉCNICO" | Ana pede para mover a tarefa dela para a Aprovação com Beto | A tarefa vai para a Aprovação com Beto: basta o nome conter "suporte", com maiúsculas ou não (ETP-07) | backend · Testes/casos/kanban/M03-39.json |
| M03-40 | A etapa "Aprovação" renomeada para "Homologação", com a flag "Etapa de Teste" | Ana pede para mover a tarefa dela para lá com Caio | Recusado com a mensagem de ETP-07: a etapa de teste é reconhecida pela flag (ETP-02, ETP-07) | backend · Testes/casos/kanban/M03-40.json |
| M03-41 | Nenhuma etapa com a flag "Etapa de Teste" | Ana pede para mover a tarefa dela para a Aprovação com Caio | A tarefa vai para a Aprovação com Caio: sem etapa de teste, a regra não se aplica (ETP-07) | backend · Testes/casos/kanban/M03-41.json |
| M03-42 | Tarefa já na Aprovação com Caio (dado gravado antes deste marco) | Caio pede para movê-la para Concluído continuando como responsável | A tarefa vai: a regra é para quem fica responsável no teste, e não prende o que já estava lá (ETP-07) | backend · Testes/casos/kanban/M03-42.json; Backend/API.Testes/RegrasDeMoverTestes.cs › MesmaEtapaEMesmoResponsavelNoTesteNaoSaoConferidos |
| M03-43 | Tarefa na Aprovação com Beto | Beto pede, pelo mover, para trocar o responsável para Caio sem mudar de etapa | Recusado com a mensagem de ETP-07 (ETP-07) | backend · Testes/casos/kanban/M03-43.json |
| M03-44 | Tarefa na Análise com Ana | Caio pede para movê-la para a Aprovação com Caio | Recusado por falta de permissão (403) com a mensagem de M01-56: a permissão é conferida antes do responsável escolhido (ETP-03) | backend · Testes/casos/kanban/M03-44.json |
| M03-45 | Tarefa na Análise com Ana (setor Desenvolvimento) | Ana pede para movê-la para a Elaboração com Beto (setor Suporte) | A tarefa vai: fora do teste, o setor da tarefa só organiza o seletor e não é restrição (ETP-08) | backend · Testes/casos/kanban/M03-45.json |

### Trocar o responsável sem mover (ETP-17)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-46 | Tarefa no Atendimento, sem responsável | Adm pede para trocar o responsável para Ana | Recusado com "Em Atendimento a tarefa não tem responsável." (ETP-04) | backend · Testes/casos/kanban/M03-46.json |
| M03-47 | Tarefa no Atendimento com Caio como responsável (dado gravado antes deste marco) | Adm pede para deixá-la sem responsável | A tarefa fica sem responsável: a troca que corrige o dado é aceita (ETP-04, ETP-17) | backend · Testes/casos/kanban/M03-47.json |
| M03-48 | Tarefa na Aprovação com Beto, cronômetro aberto | Beto pede para trocar o responsável para Caio | Recusado com a mensagem de ETP-07; a tarefa continua com Beto e com o cronômetro aberto (ETP-07) | backend · Testes/casos/kanban/M03-48.json |
| M03-49 | Tarefa na Aprovação com Beto | Beto pede para trocar o responsável para Bia | A tarefa passa para Bia, e o histórico ganha um `A` com Bia (ETP-07, ETP-17) | backend · Testes/casos/kanban/M03-49.json |
| M03-50 | Tarefa na Aprovação com Beto | Beto pede para deixá-la sem responsável | A tarefa fica na Aprovação sem responsável, como hoje (ETP-07, ETP-17) | backend · Testes/casos/kanban/M03-50.json |
| M03-51 | O setor "Suporte" renomeado para "Atendimento ao Cliente", e uma tarefa na Aprovação com Beto | Beto pede para trocar o responsável para Bia | Recusado com a mensagem de ETP-07 ("Dependências do cadastro"). *Desde o M04 (#23): Bia é aceita.* | backend · Testes/casos/kanban/M03-51.json |
| M03-52 | Tarefa na Aprovação com Caio (dado gravado antes deste marco) | Caio pede para "trocar" o responsável para ele mesmo | Nada muda, nada é gravado e não há erro (ETP-17) | backend · Testes/casos/kanban/M03-52.json |

### Quadro e ações em lote (ETP-16, ETP-19)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M03-53 | Os dados dos casos do quadro e dos diálogos: M01-59, M01-60, M01-70 a M01-81, M01-84, M01-105 e M02-33 a M02-52 | A pessoa arrasta, abre o diálogo de mover ou o de trocar várias | O quadro mostra o mesmo de hoje antes de enviar: o que pode ser arrastado, o que vem riscado e o motivo, a sugestão e a lista de responsáveis (ETP-06, ETP-07, ETP-15, ETP-16, ETP-19) | backend + frontend · Testes/casos/kanban/, os casos que o cenário cita (M01-59, M01-60, M01-70 a M01-81, M01-84, M01-105 e M02-33 a M02-52), com o `entao` sem mudança |
| M03-54 | As tarefas que o quadro barra em M01-59, M01-60, M01-81, M02-37, M02-38 e M02-48 | O pedido de cada uma é feito direto ao servidor, com a mesma pessoa, o mesmo destino e o mesmo responsável | O servidor recusa cada uma: o que a tela não deixa, o servidor também não aceita | Backend/API.Testes/CasosDoKanbanTestes.cs › OServidorRecusaOQueOQuadroBarra (pela API, com banco); Backend/API.Testes/RegrasDeMoverTestes.cs › OServidorRecusaOQueOQuadroBarra e CasosBarradosDaSpec (função pura). Pega todos os casos com tarefa barrada: os seis citados, M01-03, M02-42 e M02-51 |
| M03-55 | Caio marcou duas tarefas dele na Análise; antes de o quadro se atualizar, Adm devolveu a segunda ao Atendimento | Caio move as duas para a Elaboração | A primeira é movida, a segunda é recusada por ETP-15, e o aviso final diz qual ficou, com a mensagem do servidor (ETP-16) | backend + frontend · Testes/casos/kanban/M03-55.json |
| M03-56 | Adm marcou duas tarefas de Ana na Análise; antes de o quadro se atualizar, a segunda foi para a Aprovação com Beto | Adm troca o responsável das duas para Caio | A primeira passa para Caio, a segunda é recusada por ETP-07, e o aviso final diz qual ficou, com a mensagem do servidor (ETP-19) | backend + frontend · Testes/casos/kanban/M03-56.json |
| M03-57 | O quadro desatualizado: a tarefa que Caio vê na Análise já está no Atendimento | Caio a arrasta para a Elaboração e confirma | Aparece um aviso com a mensagem do servidor, e a tarefa não vai para a Elaboração | backend · Testes/casos/kanban/M03-57.json (a recusa e a tarefa que não vai); aviso na tela, manual: conferido por leitura do código em 24/12/2026; falta conferir na tela. Projetos › Kanban, em dois navegadores: Caio abre o quadro com uma tarefa dele na Análise; o administrador a devolve ao Atendimento; antes de o quadro de Caio se atualizar (até 30 s), Caio a arrasta para a Elaboração e confirma; aparece o aviso "Apenas um administrador pode tirar uma tarefa do Atendimento.", e a tarefa não vai para a Elaboração. A mensagem do servidor até o aviso: Frontend/testes/recusaDoServidor.test.js › ETP-15 · M03-57 · mover uma tarefa recusada dá um erro com a mensagem do servidor |
| M03-58 | Tarefas de dois projetos | Um pedido antigo do Kanban chega com o filtro de projeto | O servidor devolve as tarefas dos dois projetos, sem erro: o filtro de projeto deixou de existir também no servidor (ETP-20, decisão P7) | backend · Testes/casos/kanban/M03-58.json |

**Casos obrigatórios já cobertos por M03-01.** Relatório sem nenhum registro (M01-21), colaborador sem
crédito (M01-47), nome do cliente conforme a configuração (M01-50) e etapa renomeada antes da passagem
(M01-35, M01-42). O filtro de colaborador do Kanban não muda (M02-60 a M02-62 e M02-67); o do Início
está em M03-24.

## 3. Fora de escopo

Têm issue própria, e o marco preserva o comportamento de hoje:

- #58: o passo "primeiro colaborador atribuído" de COM-12.
- #59: atendimento reaberto e concluído em outro mês.
- #50: seletor do diálogo de mover com o responsável atual de outro setor.
- #48: gravar o responsável, e não quem está logado, no `I` e no `P` de iniciar e pausar.
- #42: o `P` da troca de responsável sem colaborador e sem etapa. Os cenários não conferem esses campos.
- #23: flags de etapa de elaboração e de setor de teste. As duas continuam reconhecidas pelo nome.
- #25: Reservado contar só o início feito na elaboração.

E também:

- O texto do ranking do Início ("por quem estava com a etapa"), que é da issue #14 (item B).
- O card "Concluídas no período" e os outros indicadores do Início (M03-19 garante que o card não muda).
- O ranking "Atendimentos Realizados por Colaborador": conta cada colaborador atribuído, e não quem
  concluiu (COM-12). É outra contagem, não uma cópia do crédito (M03-25 garante que não muda).
- Criar projeto pela API com a tarefa já numa etapa ou com responsável (decisão P9).
- Conferir no servidor a permissão de tela de quem pede o relatório. Hoje qualquer pessoa logada lê o
  histórico pela API; a área de permissões ainda não tem spec de domínio.
- ETP-06 e ETP-08 como restrição do servidor: são sugestão e organização da lista.
- Corrigir tarefas antigas gravadas fora das regras: elas continuam andando (M03-42, M03-47, M03-52).

## 4. Regras novas e alteradas (proposta)

Entram nas specs de domínio no fechamento do marco (`aoConcluirMarco`). O que depende de decisão
segue a recomendação da seção 5.

**comissao.md**

- **COM-22 (nova). Ranking de tarefas concluídas do Início.** Conta, por colaborador, as mesmas tarefas
  e com o mesmo crédito do Relatório de Comissão no tipo Elaboração, sem filtros, para o mesmo período.
  Dois colaboradores com o mesmo nome são duas linhas. O card "Concluídas no período" é outra conta: a
  tarefa que entrou na etapa final no período, mesmo que tenha saído dela depois. *Por quê:* o mesmo
  número em dois lugares não pode divergir.
- **COM-02 (acréscimo).** O último segundo do período entra inteiro, com as frações.
- **COM-10 (acréscimo).** Vale o nome que a etapa tinha na passagem: renomeá-la depois não muda o
  crédito das passagens anteriores.
- **COM-11 (acréscimo).** O Atendimento não é etapa: o tempo nele não conta como passagem, mesmo que a
  tarefa tenha ficado lá com um responsável.
- **"Dependências do cadastro" (etapa de elaboração).** Renomear a etapa afeta só as passagens feitas
  depois da renomeação.

**etapas-e-fluxo.md**

- **ETP-04 (acréscimo).** No Atendimento a tarefa não tem responsável: o servidor o remove ao mover para
  lá, qualquer que seja o pedido, e recusa a troca que põe alguém.
- **ETP-07 (acréscimo).** O servidor recusa, ao mover para a etapa de teste e ao trocar o responsável
  nela, quem não é colaborador ativo do Suporte, também para o administrador. Sem responsável é aceito.
  A tarefa que já estava no teste com alguém de fora pode sair normalmente.
- **ETP-15 (acréscimo).** O servidor recusa o pedido de quem não é administrador.
- **ETP-17 (acréscimo).** A troca segue também ETP-04 e ETP-07.
- **"Dependências do cadastro" (setor Suporte).** Renomeado o setor, o servidor também recusa qualquer
  responsável no teste; mover sem responsável continua possível.
- Sai das "Perguntas em aberto" o item sobre ETP-15, ETP-04 e ETP-07 só no frontend.

## 5. Decisões propostas (para aprovar no G2)

Nenhuma está decidida. Cada uma traz a recomendação já escrita nos cenários; a escolha de outra opção
muda os cenários citados.

As diferenças entre os dois cálculos do crédito, vistas com os mesmos eventos:

| Caso | Hoje na Comissão | Hoje no ranking | Proposta | Decisão |
|---|---|---|---|---|
| Concluída em 05/11 e devolvida para a Aprovação em 20/11 (M03-18) | não conta | conta para Ana | não conta | P1 |
| Dois colaboradores com o mesmo nome (M03-22) | uma seção para cada | uma linha só, com o total de um e as tarefas dos dois | uma linha para cada | P1 |
| Elaborada por Ana, etapa renomeada depois para "Programação" (M03-07) | Ana | Beto | Ana | P2 |
| Etapa renomeada depois de "Produção" para "Elaboração" (M03-08) | Beto | Ana | Beto | P2 |
| Nenhuma etapa final no cadastro (M03-13) | conta para Ana | não conta | conta para Ana | P3 |
| Tarefa que ficou no Atendimento com Bia (M03-09) | Bia | Caio | Caio | P4 |
| Concluída em 30/11 às 23:59:59 e meio (M03-11) | não conta em mês nenhum | conta para Ana | conta em novembro | P5 |
| Concluída com Beto, reaberta e reconcluída sem responsável (M03-10) | Beto | não conta | Beto | COM-11, item 2, já resolve |

- **P1. O ranking segue a Comissão quando a tarefa sai da etapa final: opção (a).** O número do ranking
  pode diminuir.
  - (a) O ranking conta só o que a Comissão conta, por pessoa — **recomendado**: em 30/10/2026 foi
    decidido que os dois têm o mesmo total por colaborador.
  - (b) O ranking continua contando toda entrada na etapa final: não muda, mas os dois divergem.
- **P2. Nome da etapa: opção (a).** A spec de domínio não diz qual nome vale.
  - (a) O nome no momento da passagem — **recomendado**: é o da Comissão de hoje, e renomear uma etapa
    não altera a comissão de meses já pagos. Pode mudar o ranking.
  - (b) O nome atual: muda a Comissão de meses anteriores a uma renomeação.
- **P3. Ranking sem etapa final no cadastro: opção (a).** Para a Comissão está decidido desde 30/10/2026.
  - (a) Igual à Comissão: entram as tarefas com movimento no período — **recomendado**, pela mesma razão
    de P1; é falha de cadastro.
  - (b) O ranking continua vazio nesse caso.
- **P4. Tempo no Atendimento com responsável: opção (a).** Só acontece com dado gravado fora da tela.
  - (a) Não dá crédito — **recomendado**: pelo glossário, o Atendimento não é etapa. Pode mudar o crédito
    na Comissão de tarefas antigas; M03-06 mostra quais.
  - (b) Mantém o crédito que a Comissão dá hoje.
- **P5. Último segundo do período: opção (a).**
  - (a) Entra inteiro — **recomendado**: hoje a tarefa concluída nesse segundo não é paga em mês nenhum.
  - (b) Mantém o corte em 23:59:59 exato, também no ranking.
- **P6. Colaborador inativo do Suporte no teste: opção (a).**
  - (a) O servidor recusa — **recomendado**: o seletor já não o oferece.
  - (b) O servidor confere só o setor.
- **P7. Filtro de projeto do Kanban no servidor: opção (a).** O M02 deixou o parâmetro sem uso até este marco.
  - (a) Sai agora — **recomendado**: nenhuma tela o usa, e um pedido antigo não dá erro.
  - (b) Continua aceito, sem uso.
- **P8. Textos das recusas.** Os propostos estão em M03-26, M03-27, M03-46 e antes de M03-32, no tom das
  mensagens de ETP-03.
- **P9. Criar projeto pela API com a tarefa já numa etapa: opção (a).** A criação aceita etapa e
  responsável sem conferir nada, e dá para contornar ETP-04, ETP-07 e ETP-15 por ela.
  - (a) Fora do marco, com issue própria — **recomendado**: a #41 e a #43 falam de mover, e a criação não
    tem regra escrita sobre isso.
  - (b) Incluir: a tarefa nova nasce sempre no Atendimento, sem responsável.

## 6. Perguntas em aberto

Nenhuma além das decisões P1 a P9.
