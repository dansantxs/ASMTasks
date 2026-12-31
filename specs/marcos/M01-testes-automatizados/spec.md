# Spec — M01: Testes automatizados das regras de Comissão e do fluxo do Kanban

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 23/12/2026 |
| **Requisitos** | COM-01 a COM-17, COM-19 a COM-21 ([comissao.md](../../dominio/comissao.md)); ETP-03 a ETP-07, ETP-09 a ETP-17 ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); ETP-17 é nova neste marco |
| **ADRs** | 0001, 0002 (criado neste marco) |
| **Issue** | #28 |
| **Design** | [design.md](design.md) |

## 1. Objetivo

Existir uma suíte de testes automatizados, que roda na máquina de quem desenvolve e no CI, e que
falha quando uma regra coberta do Relatório de Comissão (COM) ou do fluxo do Kanban (ETP) é
quebrada. Assim o testador da fábrica passa a escrever testes em vez de só registrar conferência
manual, e nenhuma regra muda de comportamento neste marco.

**O que conta como "verificado":** um teste automatizado da suíte monta o "dado" do cenário com
dados próprios (sem depender do banco de produção nem de dados deixados por outro teste),
executa o "quando" e confere o "então"; o nome do teste cita o ID da regra e o do cenário.

## 2. Cenários de aceite

Personagens usados nos exemplos (dados de teste, não do cadastro real): **Ana** (setor
Desenvolvimento), **Beto** e **Bia** (setor Suporte), **Caio** (setor Desenvolvimento), **Adm**
(administrador). Etapas: **Análise**, **Elaboração**, **Aprovação** (flag "Etapa de Teste") e
**Concluído** (flag "Etapa Final"), nessa ordem. Período de exemplo: novembro de 2026
(01/11/2026 00:00:00 a 30/11/2026 23:59:59).

### Suíte de testes e execução no CI (M01a)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-01 | O repositório recém-clonado, com os pré-requisitos que o `specs/processo.md` lista | Quem desenvolve roda o comando de testes documentado | A suíte roda sem acesso ao banco de produção e sem dados pré-existentes, e sai 0 com as regras cumpridas | `Backend/API.Testes/BancoDeTesteTestes.cs › BancoCriadoDoSchema` e `ApiAtendeOTokenDeTeste` (banco novo do `schema.sql`, sem dado; precisam do Docker: rodam no passo `Test` do `backend-ci.yml`); `Backend/API.Testes/InfraestruturaTestes.cs › SchemaSemPreambulo`; `Frontend/testes/formatoDosCasos.test.js › M01-01 · os casos seguem o formato de caso.schema.json e cada parte do então tem camada` |
| M01-02 | Um PR que muda código onde ficam as regras cobertas | O CI roda | A suíte roda junto com os builds, e o check do PR fica vermelho se algum teste falha | `Backend/API.Testes/InfraestruturaTestes.cs › CiDoBackendRodaOsTestes`; `Frontend/testes/infraestrutura.test.js › M01-02 · o CI do frontend roda npm test depois do build e dispara em todo PR` (conferem os workflows: passo `Test` de `backend-ci.yml` e de `frontend-ci.yml`); o check vermelho em si só se vê no CI do PR |
| M01-03 | Uma regra coberta quebrada de propósito (por exemplo, ETP-03 deixando qualquer pessoa mover) | A suíte roda | Pelo menos um teste falha, e a saída mostra o ID da regra e do cenário no nome do teste | `Frontend/testes/regraQuebrada.test.js › M01-03 · com ETP-03 deixando qualquer pessoa mover, um caso falha com a regra e o cenário no nome` (caso `frontend · Testes/casos/kanban/M01-03.json`) |
| M01-04 | A suíte já rodou uma vez | Ela roda de novo, logo em seguida, na mesma máquina | O resultado é o mesmo: nenhum teste depende de dado deixado por outro ou pela execução anterior | `Backend/API.Testes/BancoDeTesteTestes.cs › DadosZeradosEntreCasos` (precisa do Docker: passo `Test` do `backend-ci.yml`); `Frontend/testes/formatoDosCasos.test.js › M01-04 · o dado do caso altera, acrescenta e remove itens do cadastro padrão sem mudar o padrão` |
| M01-05 | A suíte existe | O marco termina | O comando dela está em `testes` do `.claude/fabrica.json`, e `specs/processo.md` (seção Testes) diz como rodá-la e deixa de dizer que não há testes | `Frontend/testes/infraestrutura.test.js › M01-05 · o comando da suíte está em testes do .claude/fabrica.json` e `M01-05 · a seção Testes do specs/processo.md diz como rodar a suíte e não diz mais que não há testes` |

### Regras do Relatório de Comissão (M01e a M01g)

**Período e o que entra (M01e)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-06 | Hoje é 15/12/2026 | O relatório abre | O período é 01/11/2026 a 30/11/2026 (COM-01) | `frontend · Testes/casos/comissao/M01-06.json` |
| M01-07 | Tarefa elaborada por Ana em 20/10 e levada a Concluído em 05/11 | O relatório de novembro é gerado | A tarefa vem com a passagem de outubro pela Elaboração e o crédito por elaboração é de Ana (COM-02) | `backend + frontend · Testes/casos/comissao/M01-07.json` |
| M01-08 | Tarefa levada a Concluído em 30/11 23:59:59 e outra em 01/11 00:00:00 | O relatório de novembro é gerado | As duas entram: os limites do período são inclusivos (COM-02) | `backend + frontend · Testes/casos/comissao/M01-08.json` |
| M01-09 | Tarefa levada a Concluído em 28/11 e reaberta para Elaboração em 02/12 | O relatório de novembro é gerado | A tarefa entra, e a reabertura de dezembro não aparece no item (COM-02, COM-03) | `backend + frontend · Testes/casos/comissao/M01-09.json` |
| M01-10 | Tarefa levada a Concluído dentro de novembro | O relatório de novembro é gerado | A tarefa entra (COM-03) | `backend + frontend · Testes/casos/comissao/M01-10.json` |
| M01-11 | Tarefa levada a Concluído em 25/10 e com responsável trocado em 10/11 | O relatório de novembro é gerado | A tarefa não entra em novembro (COM-03) | `backend + frontend · Testes/casos/comissao/M01-11.json` |
| M01-12 | Tarefa levada a Concluído em 05/11, reaberta em 10/11 e concluída de novo em 20/11 | O relatório de novembro é gerado | A tarefa aparece uma vez (COM-03) | `backend + frontend · Testes/casos/comissao/M01-12.json` |
| M01-13 | Tarefa levada a Concluído em 05/11 e devolvida para Aprovação em 20/11 | O relatório de novembro é gerado | A tarefa não entra: a última mudança de etapa no período não leva à final (COM-03) | `backend + frontend · Testes/casos/comissao/M01-13.json` |
| M01-14 | Tarefa levada a Concluído em novembro sem responsável na etapa final | O relatório de novembro é gerado | A tarefa entra, com o crédito pelas outras passagens (COM-03) | `backend + frontend · Testes/casos/comissao/M01-14.json` |
| M01-15 | Nenhuma etapa com a flag "Etapa Final" no cadastro | O relatório de novembro é gerado | Entram todas as tarefas com movimento no período, sem aviso (COM-03, "Dependências do cadastro") | `backend + frontend · Testes/casos/comissao/M01-15.json` |
| M01-16 | Atendimento marcado como Realizado em 10/11 e ainda Realizado hoje | O relatório de novembro é gerado | O atendimento entra (COM-04) | `backend + frontend · Testes/casos/comissao/M01-16.json` |
| M01-17 | Atendimento marcado como Realizado em 10/11 e reaberto em 05/12 | O relatório de novembro é gerado | O atendimento não entra (COM-04) | `backend + frontend · Testes/casos/comissao/M01-17.json` |
| M01-18 | Atendimento marcado como Realizado duas vezes em novembro | O relatório de novembro é gerado | O atendimento aparece uma vez (COM-04) | `backend + frontend · Testes/casos/comissao/M01-18.json` |
| M01-19 | Tarefa concluída em novembro em que nenhuma passagem teve responsável | O relatório de novembro é gerado | A tarefa não aparece (COM-05) | `backend + frontend · Testes/casos/comissao/M01-19.json` |
| M01-20 | Tarefa concluída em novembro que nunca passou por Aprovação | O relatório de novembro é gerado com o tipo "Aprovação" | A tarefa não aparece (COM-05, COM-15) | `backend + frontend · Testes/casos/comissao/M01-20.json` |
| M01-21 | Nenhuma tarefa nem atendimento concluído em novembro | O relatório de novembro é gerado | O relatório sai vazio, sem seções, com total zero no Resumo, e sem erro | `backend + frontend · Testes/casos/comissao/M01-21.json` |

**Não regressão dos relatórios de Histórico que usam a mesma montagem (M01e)**

O Histórico de Tarefas (visão Agrupada) e o Histórico de Atendimentos montam os itens com a mesma
lógica da Comissão. Estes cenários só garantem que eles continuam mostrando o mesmo resultado; as
regras próprias desses relatórios não são verificadas aqui.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-103 | Um conjunto fixo de eventos de tarefas com: tarefa ainda não concluída, tarefa concluída, linha "Reservado", passagem repetida pela mesma etapa e tarefa sem passagem pela Elaboração; e a saída que o Histórico de Tarefas (visão Agrupada) mostra para ele, guardada antes da mudança no código | O Histórico de Tarefas, visão Agrupada, é montado de novo com esses eventos | Saem os mesmos itens, na mesma ordem, com as mesmas linhas em cada um (etapa, colaborador, data e observação, inclusive "Atendimento", "Reservado" e a elaboração deduzida) e os mesmos tempos; as tarefas não concluídas continuam aparecendo | `frontend · Testes/casos/historico/M01-103.json` |
| M01-104 | Um conjunto fixo de eventos de atendimentos com: atendimento concluído, atendimento ainda aberto e atendimento concluído duas vezes; e a saída que o Histórico de Atendimentos mostra para ele, guardada antes da mudança no código | O Histórico de Atendimentos é montado de novo com esses eventos | Saem os mesmos itens, na mesma ordem, com as mesmas linhas em cada um (etapa, colaborador e data, inclusive "Atendimento" e "Atendimento Concluído"); o atendimento ainda aberto continua sem aparecer na visão Agrupada, como hoje (só sai item de atendimento concluído e com status Realizado) | `frontend · Testes/casos/historico/M01-104.json` |
| M01-111 | Um atendimento no domingo às 23:00 e outro na segunda à 01:00 | A agenda de Atendimentos abre em cada semana | A tela pede de segunda 00:00:00 a domingo 23:59:59, em hora local, e o de segunda vem na semana dessa segunda. Acrescentado depois do marco, pela #55. | `backend + frontend · Backend/API.Testes/AgendaDeAtendimentosTestes.cs, Frontend/testes/semanaDaAgenda.test.js` |
| M01-112 | Cliente com razão social "Comercial Silva Ltda" e nome fantasia "Mercado Bom Preço" | A pessoa digita "silva" ou "bom preço" numa combo ou janela de busca de cliente, com qualquer "Exibição do nome do cliente" | O cliente é achado e aparece com o nome da configuração. Acrescentado depois do marco, pela #39. | `frontend · Frontend/testes/buscaDeCliente.test.js` |
| M01-113 | Cadastro com até 10 mil clientes | A pessoa abre Cadastros > Clientes, digita na busca ou muda de página | A busca olha todos os clientes, na ordem do nome exibido, e a tela desenha só a página atual (30) de Ativos e de Inativos. Acrescentado depois do marco, pela #65. | `frontend · Frontend/testes/listaDeClientes.test.js` |
| M01-114 | Tarefa no teste com Beto, elaborada por Ana e lançada pelo Adm; outra que voltou do teste e foi elaborada por último por Caio; uma ainda na elaboração; uma que nunca passou por ela | Alguém abre o Kanban | A primeira mostra "Elaborado por Ana" e "Testando: Beto"; a segunda, Caio; as outras duas não mostram o campo. O nome é o que a Comissão credita (ETP-21, COM-10). Acrescentado depois do marco, pela #71. | `backend · Backend/API.Testes/QuemElaborouTestes.cs` e `frontend · Frontend/testes/textoDoResponsavel.test.js` |
| M01-123 | Três tarefas que passaram pela Elaboração em novembro, uma delas ainda nela | O Histórico de Tarefas é filtrado por etapa | Só vem a que está na etapa hoje, com os eventos do período em qualquer etapa (HIS-01). Acrescentado depois do marco, pela #14. | `backend · Backend/API.Testes/CasosDosHistoricosTestes.cs` |
| M01-124 | Colaboradores fora de ordem, com acento e minúscula | O filtro Colaborador do Histórico de Tarefas é montado | Vêm os ativos, em ordem alfabética (HIS-02). Acrescentado depois do marco, pela #14. | `frontend · Frontend/testes/colaboradoresDoFiltro.test.js` |
| M01-115 | Atendimento concluído por Bia em 10/11, reaberto em 02/12 e concluído de novo por Caio em 05/12 | O relatório de novembro é gerado | O atendimento não entra (COM-04). Acrescentado depois do marco, pela #59. | `backend · Testes/casos/comissao/M01-115.json` |
| M01-116 | O mesmo atendimento | O relatório de dezembro é gerado | O atendimento entra uma vez, com o crédito de Caio (COM-04, COM-12). Acrescentado depois do marco, pela #59. | `backend · Testes/casos/comissao/M01-116.json` |
| M01-117 | O mesmo atendimento | O Histórico de Atendimentos de novembro e o de dezembro são abertos | Na Agrupada ele só aparece em dezembro, com Caio; a Detalhada mostra cada conclusão no mês dela (COM-04). Acrescentado depois do marco, pela #73. | `backend · Backend/API.Testes/CasosDosHistoricosTestes.cs` |
| M01-118 | Período de 01/11 a 30/11 nos Históricos de Tarefas e de Atendimentos | A tela busca | O pedido vai de 01/11 00:00:00 a 30/11 23:59:59, em hora local; data em branco ou incompleta vai sem limite (COM-02). Acrescentado depois do marco, pela #56. | `frontend · Frontend/testes/periodoDosHistoricos.test.js` |
| M01-119 | Tarefa com mais horas do que o previsto na execução e no teste | O Início abre, com ela na etapa final e fora dela | Na etapa final, não está em nenhum Em Atraso; fora dela, está nos dois (DSH-01). Acrescentado depois do marco, pela #14. | `backend · Backend/API.Testes/ListasDoInicioTestes.cs` |
| M01-120 | Ana só com tarefa em Concluído, Beto com uma em Concluído e outra em aberto | O Início abre | Ana aparece em Sem Tarefas Atribuídas e Beto, na Carga por Colaborador (DSH-02). Acrescentado depois do marco, pela #14. | `backend · Backend/API.Testes/ListasDoInicioTestes.cs` |
| M01-121 | Tarefas de três clientes, lançadas em dias diferentes | O Início abre com cada ordem, pela razão social e pelo nome fantasia | As listas saem pelo nome mostrado do cliente ou pelas mais recentes, também em Por Etapa (DSH-03). Acrescentado depois do marco, pela #14. | `backend · Backend/API.Testes/ListasDoInicioTestes.cs` |
| M01-122 | Navegador com "Etapa e colaborador" guardado | O Início abre | A ordem é Cliente (DSH-03). Acrescentado depois do marco, pela #14. | `frontend · Frontend/testes/ordemDasListas.test.js` |

**Montagem de cada item (M01f)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-22 | Tarefa que passou duas vezes pela Elaboração (Ana, depois Caio) | O item é montado | Aparece uma linha de Elaboração só, a da passagem de Caio (COM-06) | `backend + frontend · Testes/casos/comissao/M01-22.json` |
| M01-23 | Tarefa cadastrada por Beto em 01/11 08:00 | O item é montado | A primeira linha é "Atendimento", com Beto e 01/11 08:00 (COM-07) | `backend + frontend · Testes/casos/comissao/M01-23.json` |
| M01-24 | Tarefa que entrou na Elaboração com Ana em 03/11 09:00 e foi iniciada em 04/11 10:00 | O item é montado | Há uma linha "Reservado" de 03/11 09:00 a 04/11 10:00, e a linha de Elaboração conta a partir de 04/11 10:00 (COM-08) | `backend + frontend · Testes/casos/comissao/M01-24.json` |
| M01-25 | A mesma tarefa de M01-24, pausada em 04/11 12:00 e reiniciada em 05/11 08:00 | O item é montado | Continua havendo uma linha "Reservado" só, a do primeiro início (COM-08) | `backend + frontend · Testes/casos/comissao/M01-25.json` |
| M01-26 | Tarefa com tempo previsto de execução de 2 horas e de teste de 30 minutos no cadastro | O item é montado | O previsto de execução é 2h e o de teste 30min, vindos do cadastro (COM-09) | `backend + frontend · Testes/casos/comissao/M01-26.json` |
| M01-27 | Tarefa sem tempo previsto no cadastro | O item é montado | O previsto é zero e não aparece no item (COM-09) | `backend + frontend · Testes/casos/comissao/M01-27.json` |
| M01-28 | Tarefa com 2h de cronômetro em outubro e 1h em novembro, concluída em novembro | O relatório de novembro é gerado | O tempo realizado de execução é 3h (COM-09) | `backend + frontend · Testes/casos/comissao/M01-28.json` |
| M01-29 | Tarefa com 3h de cronômetro, das quais 1h com a tarefa na Aprovação | O relatório é gerado | O realizado de execução é 3h e o de teste é 1h (COM-09) | `backend + frontend · Testes/casos/comissao/M01-29.json` |
| M01-30 | Atendimento concluído em novembro | O item é montado | O item não tem tempo previsto nem realizado (COM-09) | `backend + frontend · Testes/casos/comissao/M01-30.json` |

**Crédito (M01f)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-31 | Tarefa elaborada por Ana, devolvida da Aprovação e elaborada de novo por Caio | O crédito é calculado | O desenvolvedor é Caio (COM-10) | `backend + frontend · Testes/casos/comissao/M01-31.json` |
| M01-32 | Tarefa elaborada por Ana e, depois, com uma passagem pela Elaboração sem responsável | O crédito é calculado | O desenvolvedor é Ana: a passagem sem responsável não conta (COM-10) | `backend + frontend · Testes/casos/comissao/M01-32.json` |
| M01-33 | Tarefa que foi de Análise (Caio) direto para Concluído (Beto) | O crédito é calculado | O desenvolvedor é Caio, e o item ganha uma linha de Elaboração com "Sem passagem pela elaboração — creditado pela etapa Análise", antes da linha de Concluído (COM-11) | `backend + frontend · Testes/casos/comissao/M01-33.json` |
| M01-34 | Tarefa que foi de Atendimento direto para Concluído, com Beto como responsável na final | O crédito é calculado | O desenvolvedor é Beto (COM-11, item 2) | `backend + frontend · Testes/casos/comissao/M01-34.json` |
| M01-35 | A etapa "Elaboração" renomeada para "Programação"; tarefa elaborada por Ana nessa etapa, testada por Beto e concluída | O relatório é gerado | O crédito cai na regra COM-11 e vai para Beto (a passagem mais recente que não é a final é a Aprovação), o item ganha a observação "Sem passagem pela elaboração — creditado pela etapa Aprovação", a linha "Reservado" some, e nenhum erro aparece ("Dependências do cadastro"). *Desde o M04 (#23): o crédito e a linha "Reservado" continuam de Ana.* | `backend + frontend · Testes/casos/comissao/M01-35.json` |
| M01-36 | Atendimento concluído por Bia | O crédito é calculado | O desenvolvedor é Bia (COM-12) | `backend + frontend · Testes/casos/comissao/M01-36.json` |
| M01-37 | Atendimento sem registro de quem concluiu, com o evento de conclusão disparado por Beto | O crédito é calculado | O desenvolvedor é Beto (COM-12) | `backend + frontend · Testes/casos/comissao/M01-37.json` |
| M01-38 | Atendimento sem registro de quem concluiu nem de quem disparou a conclusão, atribuído a Caio e depois a Ana | O crédito é calculado | O desenvolvedor é Caio, o primeiro atribuído (COM-12) | Fora do M01 (P7, issue #58) |
| M01-39 | Tarefa lançada e testada por Beto e elaborada por Ana | O Resumo por elaboração é gerado | A tarefa conta só para Ana; Beto não ganha item por ter lançado ou testado (COM-13) | `backend + frontend · Testes/casos/comissao/M01-39.json` |
| M01-40 | Tarefa testada por Beto, devolvida e testada de novo por Bia | O aprovador é calculado | O aprovador é Bia (COM-14) | `backend + frontend · Testes/casos/comissao/M01-40.json` |
| M01-41 | Tarefas e atendimentos concluídos em novembro | O relatório é gerado com o tipo "Aprovação" | Só tarefas aparecem, agrupadas pelo aprovador (COM-15) | `backend + frontend · Testes/casos/comissao/M01-41.json` |
| M01-42 | A etapa "Aprovação" renomeada para "Homologação", mantendo a flag "Etapa de Teste" | O relatório é gerado com o tipo "Aprovação" | O aprovador continua o mesmo de antes da renomeação ("Dependências do cadastro") | `backend + frontend · Testes/casos/comissao/M01-42.json` |

**Filtros e visões (M01g)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-43 | Tarefas e atendimentos concluídos em novembro | O tipo escolhido é "Elaboração" | Só tarefas aparecem, por quem elaborou (COM-16) | `backend + frontend · Testes/casos/comissao/M01-43.json` |
| M01-44 | Tarefas e atendimentos concluídos em novembro | O tipo escolhido é "Atendimentos" | Só atendimentos aparecem (COM-16) | `backend + frontend · Testes/casos/comissao/M01-44.json` |
| M01-45 | Tarefa X elaborada por Ana e testada por Beto; tarefa Y elaborada por Caio e testada por Ana; atendimento concluído por Ana | O filtro de colaborador é Ana | Entram X e o atendimento; Y não entra; no item X a linha de Aprovação de Beto continua visível (COM-02, COM-17) | `backend + frontend · Testes/casos/comissao/M01-45.json` |
| M01-46 | As tarefas X e Y de M01-45 | O filtro é Ana com o tipo "Aprovação" | Entra só X (escolhida pela elaboração de Ana), na seção de Beto (COM-17) | `backend + frontend · Testes/casos/comissao/M01-46.json` |
| M01-47 | Colaborador sem nenhum crédito em novembro | O filtro de colaborador é esse colaborador | O relatório sai vazio, sem erro (COM-17) | `backend + frontend · Testes/casos/comissao/M01-47.json` |
| M01-48 | Itens creditados a Caio e a Ana | A visão Detalhada é gerada | As seções saem em ordem alfabética (Ana, depois Caio), e os itens de cada seção são numerados a partir de 1 (COM-19) | `backend + frontend · Testes/casos/comissao/M01-48.json` |
| M01-49 | Dois itens da mesma seção com clientes diferentes | A ordem escolhida é Data de conclusão, crescente e depois decrescente | Os itens saem pela mais recente das passagens, nos dois sentidos; com a mesma data, o cliente desempata (COM-19) | `backend + frontend · Testes/casos/comissao/M01-49.json` |
| M01-50 | Cliente com razão social "Zeta Comércio Ltda" e nome fantasia "Alfa Lojas", e outro com razão social "Beta Serviços" e fantasia "Beta" | A ordem escolhida é Cliente, com a configuração "Exibição do nome do cliente" em razão social e depois em nome fantasia | Com razão social, "Beta Serviços" vem antes; com nome fantasia, "Alfa Lojas" vem antes; o nome mostrado segue a configuração (COM-19) | `backend + frontend · Testes/casos/comissao/M01-50.json` |
| M01-51 | Ana com 3 itens, Caio com 3 e Beto com 1 | O Resumo por elaboração é gerado | Ana e Caio (empate, por nome) vêm antes de Beto, com uma linha final de total 7, e cada número é o mesmo da visão Detalhada com os mesmos filtros (COM-20) | `backend + frontend · Testes/casos/comissao/M01-51.json` |
| M01-52 | Tarefas e atendimentos concluídos em novembro | O Resumo por aprovação é gerado | Só tarefas contam (COM-20) | `backend + frontend · Testes/casos/comissao/M01-52.json` |
| M01-53 | Tarefa creditada a Ana por elaboração, com 3h de execução e 1h de teste | O Resumo por elaboração e o por aprovação são gerados | Ana soma 3h no por elaboração; o aprovador soma 1h no por aprovação; o previsto não entra (COM-21) | `backend + frontend · Testes/casos/comissao/M01-53.json` |
| M01-54 | Atendimento agendado das 09:00 às 10:30 e outro sem horário de fim | O Resumo é gerado | O primeiro soma 1h 30min e o segundo zero (COM-21) | `backend + frontend · Testes/casos/comissao/M01-54.json` |
| M01-110 | Tarefa que saiu da Elaboração de Ana, hoje inativa, para o Concluído sem responsável | O relatório de novembro é gerado | A tarefa entra, com o crédito de Ana (COM-03, COM-10). Acrescentado depois do marco, pela #89. | `backend · Testes/casos/comissao/M01-110.json` |

### Regras de mover, permissão e histórico do Kanban (M01b a M01d)

**Quem pode mover (M01b)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-55 | Tarefa na Análise com Ana como responsável | Ana a move para a Elaboração | A tarefa vai para a Elaboração (ETP-03) | `backend · Testes/casos/kanban/M01-55.json` |
| M01-56 | Tarefa na Análise com Ana como responsável | Caio, que não é administrador, tenta movê-la | A mudança é recusada com "Apenas o responsável ou um administrador pode mover esta tarefa.", a tarefa continua na Análise com Ana e nada é gravado no histórico (ETP-03) | `backend · Testes/casos/kanban/M01-56.json` |
| M01-57 | Tarefa na Análise com Ana como responsável | Adm a move para a Elaboração | A tarefa vai para a Elaboração (ETP-03) | `backend · Testes/casos/kanban/M01-57.json` |
| M01-58 | Tarefa na Análise sem responsável | Caio, que não é administrador, a move para a Elaboração | A tarefa vai para a Elaboração (ETP-03) | `backend · Testes/casos/kanban/M01-58.json` |
| M01-59 | Tarefa no Atendimento | Caio, que não é administrador, tenta tirá-la de lá | O quadro não deixa: a regra é verificada onde está hoje, no frontend (ETP-15; decisão P2) | `frontend · Testes/casos/kanban/M01-59.json` |
| M01-60 | Tarefa na Análise com Caio como responsável | Caio, que não é administrador, tenta devolvê-la para o Atendimento | O quadro não deixa: a regra é verificada onde está hoje, no frontend (ETP-15; decisão P2) | `frontend · Testes/casos/kanban/M01-60.json` |
| M01-61 | Tarefa no Atendimento | Adm a move para a Análise com Ana | A tarefa vai para a Análise com Ana (ETP-15) | `backend · Testes/casos/kanban/M01-61.json` |
| M01-62 | Tarefa na Elaboração com Ana como responsável | Adm a devolve para o Atendimento e confirma | A tarefa fica no Atendimento sem responsável (ETP-04) | `backend · Testes/casos/kanban/M01-62.json` |

**O que é gravado ao mover e ao trocar o responsável (M01b)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-63 | Tarefa na Elaboração com Ana, cronômetro aberto | Ana a move para a Aprovação com Beto | O histórico ganha, nesta ordem e no mesmo instante, um `F`, um `A` com Beto e um `E` (Aprovação) com Ana; o cronômetro fica fechado; não há `P` (ETP-05) | `backend · Testes/casos/kanban/M01-63.json` |
| M01-64 | Tarefa na Análise com Caio, cronômetro fechado | Caio a move para a Elaboração mantendo-se como responsável | O histórico ganha só um `E` (Elaboração) com Caio (ETP-05) | `backend · Testes/casos/kanban/M01-64.json` |
| M01-65 | Tarefa na Elaboração com Ana, cronômetro aberto | Ana troca o responsável para Caio pelo diálogo de mover, sem mudar de etapa | O histórico ganha um `P` com a observação "Troca de colaborador" e depois um `A` com Caio; não há `F` nem `E`; o cronômetro fica fechado (ETP-05) | `backend · Testes/casos/kanban/M01-65.json` |
| M01-66 | Tarefa na Análise sem responsável | Caio a move para a Elaboração com Ana | O histórico ganha um `A` com Ana e um `E` (Elaboração) sem colaborador (ETP-05) | `backend · Testes/casos/kanban/M01-66.json` |
| M01-67 | Tarefa na Elaboração com Ana, cronômetro aberto | Ana troca o responsável para Caio pela troca de responsável (sem mover) | O responsável passa a ser Caio; o histórico ganha um `P` "Troca de colaborador", com Ana e a Elaboração (#42), e um `A` com Caio; o cronômetro fica fechado (ETP-17) | `backend · Testes/casos/kanban/M01-67.json` |
| M01-68 | Tarefa na Elaboração com Ana | Caio, que não é administrador, tenta trocar o responsável | A troca é recusada com "Apenas o responsável ou um administrador pode alterar o responsável desta tarefa." e nada é gravado (ETP-17) | `backend · Testes/casos/kanban/M01-68.json` |
| M01-69 | Tarefa na Elaboração com Ana | Ana "troca" o responsável para ela mesma | Nada muda e nada é gravado no histórico (ETP-17) | `backend · Testes/casos/kanban/M01-69.json` |

**Responsável sugerido e seletor (M01d)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-70 | Tarefa que nunca passou pela Aprovação | O diálogo de mover para a Aprovação abre | Sem responsável sugerido (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-70.json` |
| M01-71 | Tarefa testada antes por Beto, que continua no Suporte | O diálogo de mover para a Aprovação abre | Beto vem sugerido (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-71.json` |
| M01-72 | Tarefa testada antes por Beto, que saiu do Suporte | O diálogo de mover para a Aprovação abre | Sem responsável sugerido (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-72.json` |
| M01-73 | Tarefa do setor Desenvolvimento elaborada antes por Ana, hoje na Aprovação com Beto | O diálogo de mover para a Elaboração abre | Ana vem sugerida, com a lista do setor (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-73.json` |
| M01-74 | Tarefa do setor Suporte elaborada antes por Ana (setor Desenvolvimento) | O diálogo de mover para a Elaboração abre | Ana vem sugerida e a lista abre mostrando todos os setores (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-74.json` |
| M01-75 | Tarefa na Análise com Caio | O diálogo de mover para o Atendimento abre | Sem responsável sugerido (ETP-04, ETP-06) | `backend + frontend · Testes/casos/kanban/M01-75.json` |
| M01-76 | Tarefa na Elaboração com Ana | O diálogo de mover para o Concluído abre | Ana, a responsável atual, vem sugerida (ETP-06) | `backend + frontend · Testes/casos/kanban/M01-76.json` |
| M01-77 | A etapa "Elaboração" renomeada para "Programação"; tarefa elaborada antes por Ana, hoje na Aprovação com Beto | O diálogo de mover para a Programação abre | Beto, o responsável atual, vem sugerido, sem erro ("Dependências do cadastro"). *Desde o M04 (#23): Ana vem sugerida.* | `backend + frontend · Testes/casos/kanban/M01-77.json` |
| M01-78 | Beto e Bia ativos no Suporte, Ana e Caio em outro setor | O seletor de responsável da Aprovação abre | Só Beto e Bia aparecem (ETP-07) | `backend + frontend · Testes/casos/kanban/M01-78.json` |
| M01-79 | Nenhum colaborador ativo no Suporte | O seletor de responsável da Aprovação abre | O diálogo avisa que não há ninguém no Suporte (ETP-07) | `backend + frontend · Testes/casos/kanban/M01-79.json` |
| M01-80 | O setor "Suporte" renomeado para "Atendimento ao Cliente" | O seletor de responsável da Aprovação abre | A lista fica vazia, sem erro ("Dependências do cadastro"). *Desde o M04 (#23): Beto e Bia são oferecidos.* | `backend + frontend · Testes/casos/kanban/M01-80.json` |

**Mover várias de uma vez (M01d)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-81 | Caio, não administrador, marca três tarefas da Análise: uma dele, uma sem responsável e uma de Ana | Arrasta as três para a Elaboração | O diálogo é um só; a de Ana aparece riscada com o motivo "está com Ana" e não é enviada; as outras duas são movidas (ETP-16) | `backend + frontend · Testes/casos/kanban/M01-81.json` |
| M01-82 | Duas tarefas movidas juntas para a Aprovação, ambas com cronômetro fechado | A movimentação termina | Cada uma tem no histórico o `A` e o `E` dela, como se tivesse sido movida sozinha (ETP-16, ETP-05) | `backend · Testes/casos/kanban/M01-82.json` |
| M01-83 | Três tarefas movidas juntas, e o servidor recusa a segunda | A movimentação termina | A primeira e a terceira são movidas, e o aviso final diz que a segunda ficou (ETP-16) | `backend + frontend · Testes/casos/kanban/M01-83.json` |
| M01-84 | Duas tarefas com sugestões de responsável diferentes para a etapa de destino | O diálogo de mover várias abre | O seletor vem em "Manter o sugerido de cada tarefa" (ETP-16) | `backend + frontend · Testes/casos/kanban/M01-84.json` |
| M01-105 | Adm marca três tarefas: duas na Análise e uma já na Elaboração | Arrasta as três para a Elaboração | O diálogo traz só as duas da Análise; a que já estava na Elaboração não aparece, nem riscada, e não é enviada (ETP-16). Entregue no M01e. | `backend + frontend · Testes/casos/kanban/M01-105.json` |
| M01-107 | Tarefa do Desenvolvimento, na Análise, com Beto, do Suporte | O diálogo de mover para o Concluído abre | Beto, o responsável atual, vem selecionado e a lista abre mostrando todos os setores (ETP-06, ETP-08). Acrescentado depois do marco, pela #50. | `backend + frontend · Testes/casos/kanban/M01-107.json` |
| M01-108 | Tarefa na Análise com Ana, que ficou inativa | O diálogo de mover para o Concluído abre | O seletor vem em "Sem responsável", e é assim que a tarefa vai (ETP-06). Acrescentado depois do marco, pela #89. | `backend + frontend · Testes/casos/kanban/M01-108.json` |
| M01-109 | Duas tarefas na Análise, a de Ana, inativa, e a de Caio | O diálogo de mover as duas para o Concluído abre | A de Ana é sugerida sem responsável e a de Caio, com ele (ETP-06, ETP-16). Acrescentado depois do marco, pela #89. | `backend + frontend · Testes/casos/kanban/M01-109.json` |

**Situação da tarefa (M01c)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-85 | Tarefa na Elaboração que nunca foi iniciada | O Kanban é carregado | A tarefa aparece como Reservada (ETP-09) | `backend + frontend · Testes/casos/kanban/M01-85.json` |
| M01-86 | Tarefa iniciada na Elaboração, enviada à Aprovação e devolvida à Elaboração | O Kanban é carregado | A tarefa não aparece como Reservada (ETP-09) | `backend + frontend · Testes/casos/kanban/M01-86.json` |
| M01-87 | A etapa "Elaboração" renomeada para "Programação"; tarefa nela, nunca iniciada | O Kanban é carregado | A tarefa não aparece como Reservada, sem erro ("Dependências do cadastro"). *Desde o M04 (#23): a tarefa aparece como Reservada.* | `backend + frontend · Testes/casos/kanban/M01-87.json` |
| M01-88 | Tarefa com cronômetro aberto | O Kanban é carregado | Status "Em andamento" (ETP-10) | `backend · Testes/casos/kanban/M01-88.json` |
| M01-89 | Tarefa pausada depois da última mudança de etapa | O Kanban é carregado | Status "Pausada" (ETP-10) | `backend · Testes/casos/kanban/M01-89.json` |
| M01-90 | Tarefa pausada na Análise e depois movida para a Elaboração, sem novo início | O Kanban é carregado | Status "Ociosa" (ETP-10) | `backend · Testes/casos/kanban/M01-90.json` |
| M01-91 | Tarefa no Atendimento | Adm tenta iniciá-la | O início é recusado com "Não é possível iniciar uma tarefa que está em Atendimento." (ETP-11) | `backend · Testes/casos/kanban/M01-91.json` |
| M01-92 | Tarefa na Análise sem responsável | Adm tenta iniciá-la | O início é recusado com "Não é possível iniciar uma tarefa sem responsável." (ETP-11) | `backend · Testes/casos/kanban/M01-92.json` |
| M01-93 | Tarefa de Ana já em andamento | Ana tenta iniciá-la de novo | O início é recusado com "Esta tarefa já foi iniciada." (ETP-11) | `backend · Testes/casos/kanban/M01-93.json` |
| M01-94 | Tarefa na Análise com Ana | Caio, que não é administrador, tenta iniciá-la | O início é recusado com "Apenas o responsável ou um administrador pode iniciar esta tarefa." e nada é gravado (ETP-11) | `backend · Testes/casos/kanban/M01-94.json` |
| M01-95 | Tarefa na Análise com Ana, sem outra tarefa de Ana em andamento | Adm a inicia | O cronômetro abre e o histórico ganha um `I` com a etapa Análise, em nome de Ana, a responsável (ETP-11, #48) | `backend · Testes/casos/kanban/M01-95.json` |
| M01-96 | Ana com a tarefa X em andamento | Ana tenta iniciar a tarefa Y, também dela | O início é recusado com "O responsável já possui outra tarefa em andamento. Pause-a antes de iniciar esta." e X continua em andamento (ETP-14) | `backend · Testes/casos/kanban/M01-96.json` |
| M01-97 | Tarefa de Ana que não está em andamento | Ana tenta pausá-la | A pausa é recusada com "Esta tarefa não está em andamento." (ETP-12) | `backend · Testes/casos/kanban/M01-97.json` |
| M01-98 | Tarefa de Ana em andamento | Caio, que não é administrador, tenta pausá-la | A pausa é recusada com "Apenas o responsável ou um administrador pode pausar esta tarefa.", e a tarefa continua em andamento (ETP-12) | `backend · Testes/casos/kanban/M01-98.json` |
| M01-99 | Tarefa de Ana em andamento | Ana a pausa | O cronômetro fecha e o histórico ganha um `P` (ETP-12) | `backend · Testes/casos/kanban/M01-99.json` |
| M01-106 | Tarefa de Ana em andamento | Adm a pausa | O cronômetro fecha e o histórico ganha um `P` em nome de Ana, a responsável (ETP-12). Acrescentado depois do marco, pela #48. | `backend · Testes/casos/kanban/M01-106.json` |

**Conclusão do projeto (M01b)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M01-100 | Projeto com duas tarefas, uma já em Concluído | A outra é movida para Concluído | O projeto fica concluído e o histórico do projeto ganha um registro de conclusão (ETP-13) | `backend · Testes/casos/kanban/M01-100.json` |
| M01-101 | Projeto concluído | Uma das tarefas é movida de Concluído para a Aprovação | O projeto volta a ficar em aberto (ETP-13) | `backend · Testes/casos/kanban/M01-101.json` |
| M01-102 | Projeto com a tarefa A na Aprovação e a tarefa B no Atendimento | A é movida para Concluído | O projeto continua em aberto e nada é gravado no histórico do projeto: tarefa no Atendimento não está na etapa final (ETP-13) | `backend · Testes/casos/kanban/M01-102.json` |

## 3. Fora de escopo

- Testes de interface no navegador e ponta a ponta (E2E). A lógica do frontend onde estão as
  regras (crédito, sugestão de responsável, permissão de mover) **entra**, com testes que rodam
  sem navegador (decisão P1).
- Conferir no servidor ETP-15, ETP-04 e ETP-07: issue #41 (decisão P2).
- Igualar o `P` gravado pela troca de responsável (ETP-17) ao do diálogo de mover: issue #42
  (decisão P3).
- Testes dos relatórios de histórico e do Dashboard (inclusive o ranking que usa
  `TarefaSql.CreditoElaboracao`). Exceção: o Histórico de Tarefas (visão Agrupada) e o de
  Atendimentos entram só nos cenários de não regressão M01-103 e M01-104, porque usam a mesma
  montagem de itens da Comissão; as regras próprias deles continuam fora.
- Mudar qualquer regra de negócio. Divergência entre código e spec de domínio fica como pergunta
  (seção 4 e `notas/analise-requisitos.md`), não como cenário que muda a regra.
- ETP-01, ETP-02 (cadastro de etapas) e ETP-08 (seletor por setor nas outras etapas).
- ETP-09 com o início feito fora da Elaboração: o comportamento de hoje não é o desejado e tem
  mudança própria (`specs/mudancas/2026-10-30-reservado-so-inicio-na-elaboracao`).
- A confirmação de ETP-04 como diálogo da tela (o cenário M01-62 verifica só o resultado).
- Filtro de colaborador do Início e do Kanban (caso obrigatório do projeto): não é regra COM nem
  ETP coberta por este marco.

## 4. Decisões

Respondidas por Daniel em 2026-12-23 ("Seguir as recomendações").

- **P1. Testes da lógica que está no frontend: opção (a).** A maior parte das regras COM (COM-01,
  COM-03, COM-05 a COM-08, COM-10 a COM-17, COM-19 a COM-21) e parte das ETP (ETP-06, ETP-07,
  ETP-15 e ETP-16) é calculada no frontend (`useItensAgrupados.js`, `regrasMover.js`,
  `opcoesResponsavel.js`). A suíte cobre também essa lógica, com testes que rodam sem navegador
  (não são E2E). M01-06 a M01-54, M01-59, M01-60, M01-70 a M01-84 e M01-105 ficam no marco.
- **P2. ETP-15, ETP-04 e ETP-07 só no frontend: opção (a).** O servidor confere só ETP-03 ao mover.
  Cada regra é testada onde está hoje (M01-59 e M01-60 no quadro), e a conferência no servidor é
  a issue #41 (`bug`), fora deste marco.
- **P3. Pausa gravada pela troca de responsável: fora do M01.** A troca fora do diálogo de mover
  (ETP-17) grava o `P` "Troca de colaborador" sem colaborador e sem etapa; pelo diálogo de mover
  (ETP-05) ele sai com o responsável de antes e a etapa. M01-67 não confere esses dois campos.
  Igualar é a issue #42 (`melhoria`).
- **P4. Cenário M01-105 (ETP-16, tarefa já na coluna de destino).** O testador do M01d achou que
  nenhum caso pega a remoção desse filtro em `separarPorPermissao` e propôs o cenário. Daniel
  aprovou incluí-lo ("pode abrir issue e adicionar M01-105 na spec", 23/12); o caso entra no M01e.
- **P5. M01-104, atendimento aberto.** O "então" dizia que os atendimentos abertos continuam
  aparecendo, mas hoje a visão Agrupada só mostra atendimento concluído e com status Realizado.
  Daniel decidiu que o comportamento de hoje é o certo e o texto do cenário foi ajustado (23/12).
- **P6. Período em UTC (COM-02).** O M01-08 achou que o período chegava ao servidor 3 horas
  adiantado. Daniel decidiu corrigir antes de mesclar o M01e: issue #52, PR #53 (23/12).
- **P7. M01-38 fora do marco.** O passo "primeiro colaborador atribuído" da COM-12 não é alcançável
  (toda conclusão grava quem a disparou) e a ordem de atribuição não é guardada. Daniel decidiu
  tirar o cenário do M01 e tratar o assunto na issue #58 (23/12).
