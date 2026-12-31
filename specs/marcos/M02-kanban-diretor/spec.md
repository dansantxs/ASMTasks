# Spec — M02: Kanban do diretor: resumo por colaborador e etapa, troca de responsável em lote

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 23/12/2026 |
| **Requisitos** | ETP-03, ETP-04, ETP-07 a ETP-10, ETP-15 a ETP-17 ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); ETP-18 a ETP-20 são novas neste marco (proposta na seção 4; entram na spec de domínio no fechamento do marco) |
| **ADRs** | 0001, 0002 |
| **Issue** | #63, com #17 (resumo), #18 (troca em lote) e #38 (filtro de Projeto) |
| **Design** | [design.md](design.md) |

**Origem.** O marco reescreve, no formato da fábrica, duas specs antigas já aprovadas pelo Daniel,
reaproveitando os critérios de aceite (CA) e as decisões delas:

- [kanban-resumo-por-colaborador](../../mudancas/2026-12-02-kanban-resumo-por-colaborador/spec.md)
  (CA-1 a CA-10). Decisões de 02/12/2026: todos veem o resumo; a etapa final não entra; painel
  acima do quadro, que empurra as colunas para baixo.
- [kanban-trocar-responsavel-varias](../../mudancas/2026-12-02-kanban-trocar-responsavel-varias/spec.md)
  (CA-1 a CA-11). Decisão de 02/12/2026: no lote não dá para deixar as tarefas sem responsável.

E a issue #38: o filtro de Projeto do quadro é pouco usado e sai da tela, ficando os de Cliente e
Colaborador. Por isso o CA-7 do resumo, que falava dos "filtros de cliente e de projeto", passa a
falar só do filtro de cliente.

## 1. Objetivo

Quem acompanha o trabalho (o diretor, mas qualquer pessoa pode abrir) vê de uma vez, no Kanban,
quantas tarefas em aberto cada colaborador tem em cada etapa, sem filtrar o quadro pessoa por
pessoa. O quadro fica com os filtros de Cliente e Colaborador, sem o de Projeto. E, para
redistribuir o trabalho (férias, por exemplo), troca o responsável de várias
tarefas marcadas de uma só vez, sem mudar a etapa delas.

## 2. Cenários de aceite

Personagens (dados de teste, não do cadastro real): **Ana**, **Bruno** e **Caio** (setor Desenvolvimento),
**Beto** e **Bia** (setor Suporte), **Duda** (setor Comercial), **Adm** (administrador). Etapas,
nessa ordem: **Análise**, **Elaboração** (reconhecida pelo nome, ETP-09), **Aprovação** (flag
"Etapa de Teste") e **Concluído** (flag "Etapa Final"). Clientes **Alfa** e **Beta**. Salvo
quando o cenário diz outra coisa, as tarefas são de projetos ativos e não concluídos (os que o
Kanban mostra).

### Resumo por colaborador e etapa (ETP-18) (M02b e M02c)

**Tabela (M02b)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-01 | O Kanban aberto | Qualquer pessoa olha o topo da tela | Há um botão "Resumo" ao lado dos filtros; o painel do resumo começa fechado (CA-10) | manual: conferido por leitura do código em 23/12; conferir na tela. Projetos › Kanban, como não administrador e como administrador: a barra de filtros mostra Colaborador, Cliente e o botão "Resumo"; ao abrir a tela não há painel do resumo entre a barra e o quadro. A parte do navegador (painel fechado sem nada guardado): backend + frontend · Testes/casos/kanban/M02-01.json |
| M02-02 | O Kanban com o painel fechado | A pessoa clica em "Resumo" | Abre um painel acima do quadro, que empurra as colunas para baixo, com a tabela do resumo (decisão 3 da spec antiga) | manual: conferido por leitura do código em 23/12; conferir na tela. Projetos › Kanban: clicar em "Resumo" abre o painel "Resumo por colaborador e etapa" entre a barra de filtros e o quadro, com a tabela (Colaborador, etapas, Total e a linha de totais), e as colunas do quadro descem; passar o mouse num número da elaboração mostra "Reservado" e "Em elaboração"; clicar de novo em "Resumo" fecha o painel |
| M02-03 | Etapas Análise, Elaboração, Aprovação e Concluído | O resumo abre | As colunas da tabela são Colaborador, Análise, Elaboração, Aprovação e Total, nessa ordem, que é a do quadro: não há coluna de Atendimento nem da etapa final (CA-1, decisão 2) | backend + frontend · Testes/casos/kanban/M02-03.json |
| M02-04 | Ana com 2 tarefas na Análise e 5 na Elaboração; Beto com 1 na Aprovação | O resumo abre | A linha de Ana mostra 2, 5, "—" e total 7; a de Beto, "—", "—", 1 e total 1 (CA-1, CA-5) | backend + frontend · Testes/casos/kanban/M02-04.json |
| M02-05 | Ana com 3 tarefas na Análise e 4 em Concluído | O resumo abre | A linha de Ana tem total 3: as tarefas na etapa final não são contadas em nenhuma coluna nem no total (CA-1, decisão 2) | backend + frontend · Testes/casos/kanban/M02-05.json |
| M02-06 | Tarefas no Atendimento (sem responsável, ETP-04) | O resumo abre | Elas não entram em nenhuma linha nem em nenhum total (CA-1) | backend + frontend · Testes/casos/kanban/M02-06.json |
| M02-07 | Caio com tarefas, e Bia sem nenhuma tarefa fora do Atendimento e da etapa final | O resumo abre | Caio tem uma linha e Bia não aparece (CA-2) | backend + frontend · Testes/casos/kanban/M02-07.json |
| M02-08 | Tarefas de Caio, Ana e Bruno | O resumo abre | As linhas aparecem em ordem alfabética: Ana, Bruno, Caio (CA-2) | backend + frontend · Testes/casos/kanban/M02-08.json |
| M02-09 | Uma tarefa sem responsável na Análise (fora do Atendimento) | O resumo abre | Ela é contada numa linha "Sem responsável", que fica depois de todos os colaboradores (CA-3) | backend + frontend · Testes/casos/kanban/M02-09.json |
| M02-10 | O exemplo da spec antiga: Ana 2 na Análise e 5 na Elaboração, Bruno 3 na Elaboração e 1 na Aprovação, uma sem responsável na Análise | O resumo abre | A última linha é a de totais: Análise 3, Elaboração 8, Aprovação 1 e total geral 12 (CA-4) | backend + frontend · Testes/casos/kanban/M02-10.json |
| M02-11 | Ana sem nenhuma tarefa na Aprovação | O resumo abre | O cruzamento de Ana com a Aprovação mostra "—", e não "0" (CA-5) | backend + frontend · Testes/casos/kanban/M02-11.json |
| M02-12 | Ana com 5 tarefas na Elaboração: 2 nunca iniciadas (Reservadas, ETP-09) e 3 já iniciadas, das quais uma em andamento, uma pausada e uma ociosa (ETP-10) | A pessoa passa o mouse sobre o 5 | Aparece a divisão pelas faixas da coluna: "Reservado" 2 e "Em elaboração" 3; as três iniciadas contam em "Em elaboração", qualquer que seja o status, e a divisão soma o número (CA-6, decisão P1) | backend + frontend · Testes/casos/kanban/M02-12.json |
| M02-13 | Ana com tarefas na Análise | A pessoa passa o mouse sobre o número da Análise | Não aparece a divisão Reservado / demais: ela é só da etapa de elaboração (CA-6) | backend + frontend · Testes/casos/kanban/M02-13.json |
| M02-14 | Uma etapa inativa no cadastro com tarefas de Ana | O resumo abre | A etapa não vira coluna e essas tarefas não entram no total de Ana, como no quadro, que não mostra a coluna (CA-1, CA-9) | backend + frontend · Testes/casos/kanban/M02-14.json |
| M02-15 | Um colaborador inativo que ainda é responsável por uma tarefa na Análise | O resumo abre | Ele aparece com a sua linha, como aparece hoje no filtro de colaborador do quadro (CA-2) | backend + frontend · Testes/casos/kanban/M02-15.json |

**Filtros e navegação (M02c)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-16 | Caio, que não é administrador, com o filtro de colaborador do quadro no padrão (só ele) | Caio abre o resumo | A tabela mostra todos os colaboradores com tarefas, e não só Caio: o resumo ignora o filtro de colaborador (CA-7, decisão 1) | backend + frontend · Testes/casos/kanban/M02-16.json |
| M02-17 | Adm com o quadro filtrado por Ana e Beto | Adm abre o resumo | A tabela mostra todos os colaboradores com tarefas, inclusive os que não estão no filtro (CA-7) | backend + frontend · Testes/casos/kanban/M02-17.json |
| M02-18 | Tarefas de Ana no cliente Alfa e de Caio no cliente Beta, e o quadro filtrado pelo cliente Alfa | O resumo abre | Só as tarefas do cliente Alfa são contadas: Caio não aparece (CA-7) | backend + frontend · Testes/casos/kanban/M02-18.json |
| M02-19 | Tarefas de Ana no cliente Alfa, de Caio no cliente Beta e de Duda num terceiro cliente, e o quadro filtrado pelos clientes Alfa e Beta | O resumo abre | Ana e Caio aparecem e Duda não: com mais de um cliente no filtro, contam as tarefas de todos eles (CA-7) | backend + frontend · Testes/casos/kanban/M02-19.json |
| M02-20 | Tarefas de projeto concluído ou inativo | O resumo abre | Elas não são contadas, como não aparecem no quadro (CA-9) | backend + frontend · Testes/casos/kanban/M02-20.json |
| M02-21 | O resumo aberto e o quadro filtrado pelo cliente Alfa | A pessoa clica no nome de Ana | O filtro de colaborador do quadro passa a ser só Ana, o filtro de cliente continua Alfa, e o painel fecha (CA-8) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban, como administrador: escolher um cliente no filtro, abrir o "Resumo" e clicar no nome de um colaborador; o filtro de Colaborador passa a mostrar só ele, o de Cliente não muda, o quadro mostra só as tarefas dele e o painel fecha. A regra: frontend · Testes/casos/kanban/M02-21.json |
| M02-22 | O resumo aberto, com a linha "Sem responsável" | A pessoa clica em "Sem responsável" | O filtro de colaborador do quadro passa a ser só "Sem responsável", os outros filtros continuam, e o painel fecha (CA-8, decisão P4) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban, com uma tarefa sem responsável fora do Atendimento: abrir o "Resumo" e clicar em "Sem responsável"; o filtro de Colaborador passa a ser só "Sem responsável", o de Cliente não muda e o painel fecha. A regra: frontend · Testes/casos/kanban/M02-22.json |
| M02-23 | O resumo mostra Ana com 2 na Análise e 5 na Elaboração | O quadro é filtrado só por Ana | A coluna Análise tem 2 cartões e a Elaboração tem 5: os números do resumo batem com os do quadro (CA-9) | backend + frontend · Testes/casos/kanban/M02-23.json |
| M02-24 | O resumo aberto, com Ana com 2 na Análise | Uma tarefa de Ana é movida da Análise para a Elaboração (por ela ou por outra pessoa, e o quadro se atualiza) | O resumo passa a mostrar Ana com 1 na Análise e mais 1 na Elaboração, sem precisar fechar e abrir de novo (CA-9) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban, como administrador, filtro de Colaborador em "Todos": abrir o "Resumo" e anotar os números de Ana na Análise e na Elaboração; com o painel aberto, arrastar uma tarefa de Ana da Análise para a Elaboração e confirmar; sem fechar o painel, a Análise de Ana tem 1 a menos e a Elaboração 1 a mais. Repetir com o quadro filtrado só por outra pessoa (a tarefa movida em outro navegador, por outra pessoa): o número muda em até 30 s, sem fechar o painel |
| M02-25 | A pessoa deixou o painel aberto e saiu do Kanban | Ela volta ao Kanban no mesmo navegador | O painel já abre aberto (CA-10) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban: abrir o "Resumo", ir para outra tela e voltar (e também recarregar a página); o painel já está aberto, com a tabela. A regra: backend + frontend · Testes/casos/kanban/M02-25.json |
| M02-26 | A pessoa deixou o painel aberto e depois o fechou | Ela volta ao Kanban no mesmo navegador | O painel abre fechado (CA-10) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban: abrir o "Resumo", fechar pelo botão, ir para outra tela e voltar; o painel está fechado. Repetir fechando pelo clique num nome do resumo; também volta fechado. A regra: backend + frontend · Testes/casos/kanban/M02-26.json |

**Casos de borda e dependências do cadastro (M02b)**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-27 | Nenhuma tarefa fora do Atendimento e da etapa final (no escopo do filtro de cliente) | O resumo abre | O painel abre sem erro e mostra "Nenhuma tarefa em aberto." no lugar da tabela (decisão P3) | backend + frontend · Testes/casos/kanban/M02-27.json |
| M02-28 | A etapa "Elaboração" renomeada para "Produção" (o nome deixa de conter "elabora" ou "desenvolv") | A pessoa passa o mouse sobre o número da coluna "Produção" | A divisão Reservado / demais não aparece em nenhuma coluna, sem erro; os números da tabela não mudam. É a dependência do nome já registrada em "Dependências do cadastro" de etapas-e-fluxo.md. *Desde o M04 (#23): a divisão continua.* | backend + frontend · Testes/casos/kanban/M02-28.json |
| M02-29 | Nenhuma etapa com a flag "Etapa Final" no cadastro | O resumo abre | Todas as etapas ativas viram colunas, e nenhuma tarefa fora do Atendimento é deixada de fora (CA-1) | backend + frontend · Testes/casos/kanban/M02-29.json |
| M02-30 | Só a etapa final cadastrada e ativa | O resumo abre | Não há coluna de etapa; o resumo se comporta como em M02-27 | backend + frontend · Testes/casos/kanban/M02-30.json |

### Filtros do quadro sem o de Projeto (ETP-20) (M02a)

Hoje os filtros do Kanban ficam só na tela (estado da página): o navegador guarda a ordenação dos
cartões, mas não os filtros. M02-63 garante que isso continue sem erro para quem tinha um projeto
escolhido.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-59 | O Kanban aberto | A pessoa olha a barra de filtros | Não há o filtro de Projeto; continuam os filtros de Colaborador e Cliente e a ordenação (#38) | manual: conferido por leitura do código em 23/12; conferir na tela. Projetos › Kanban: a barra de filtros mostra Colaborador, Cliente e "Ordenar por", sem "Projeto"; entrando como quem não é administrador, escolher um cliente faz aparecer "Limpar filtros", e clicar nele o faz sumir (para o administrador o botão já aparece ao abrir, e limpar deixa o colaborador em "Todos") |
| M02-60 | Tarefas de Ana e Caio no cliente Alfa e de Duda no cliente Beta | A pessoa filtra pelo cliente Alfa | O quadro mostra só as tarefas do cliente Alfa, e o filtro de Colaborador passa a listar só Ana e Caio (mais "Sem responsável", se houver tarefa sem responsável no recorte): a cascata cliente → colaborador continua (item I da 1.14.0) | backend + frontend · Testes/casos/kanban/M02-60.json |
| M02-61 | O quadro filtrado pelo cliente Alfa e por Ana | A pessoa tira o filtro de cliente | O filtro de Colaborador volta a listar os ativos e os inativos que têm tarefa no quadro, e Ana continua escolhida | backend + frontend · Testes/casos/kanban/M02-61.json |
| M02-62 | Caio, que não é administrador, com o filtro de cliente Alfa | Caio clica em "Limpar filtros" | O filtro de cliente fica vazio e o de colaborador volta ao padrão (só Caio); o botão "Limpar filtros" só aparece quando o filtro de cliente ou o de colaborador sai do padrão | backend + frontend · Testes/casos/kanban/M02-62.json |
| M02-67 | Adm com o filtro de cliente Alfa (e o de colaborador no padrão ao abrir, só Adm) | Adm clica em "Limpar filtros" | O filtro de cliente fica vazio e o de colaborador fica sem ninguém escolhido ("Todos"), e o quadro mostra as tarefas de todos os colaboradores; é o comportamento de hoje, que não muda | backend + frontend · Testes/casos/kanban/M02-67.json |
| M02-63 | A pessoa tinha um projeto escolhido no filtro antes da mudança | Ela abre o Kanban depois da mudança (inclusive recarregando a página) | O quadro abre sem erro, sem filtro de projeto aplicado, com todas as tarefas que os filtros de Colaborador e Cliente permitem (#38) | backend + frontend · Testes/casos/kanban/M02-63.json |
| M02-64 | O Kanban aberto | A pessoa segue o tour da tela até o passo "Filtros" | O texto fala dos filtros de colaborador e cliente e não cita mais o de projeto | manual: conferido por leitura do código em 23/12; conferir na tela. Projetos › Kanban: abrir o tour da tela e avançar até o passo "Filtros"; o texto fala de colaborador e cliente e não cita projeto |
| M02-65 | O cliente Alfa com razão social "Alfa Comércio Ltda" e nome fantasia "Alfa", e a configuração "Exibição do nome do cliente" em nome fantasia | A pessoa abre o filtro de Cliente | O cliente aparece como "Alfa"; com a configuração em razão social, como "Alfa Comércio Ltda" (comportamento de hoje, que continua sem o filtro de Projeto) | backend + frontend · Testes/casos/kanban/M02-65.json |

### Trocar o responsável de várias tarefas (ETP-19) (M02d)

**Botão e diálogo**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-31 | Nenhuma tarefa marcada | A pessoa olha o quadro | Não há barra de seleção nem botão "Trocar responsável" (CA-1) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban, sem nenhuma tarefa marcada: não há a barra "N tarefas selecionadas" nem o botão "Trocar responsável"; marcar uma tarefa e desmarcá-la (ou Esc) faz a barra sumir de novo |
| M02-32 | Uma tarefa marcada | A pessoa olha a barra "1 tarefa selecionada" | A barra tem o botão "Trocar responsável" (CA-1) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban: marcar uma tarefa pela caixinha do cartão (ou Ctrl+clique); a barra "1 tarefa selecionada" tem o botão "Trocar responsável", ao lado de "Limpar seleção" |
| M02-33 | Três tarefas marcadas | A pessoa clica em "Trocar responsável" | Abre um diálogo com a lista das três tarefas e um seletor de responsável vazio, e o botão de confirmar fica desabilitado (CA-2) | backend + frontend · Testes/casos/kanban/M02-33.json |
| M02-34 | O diálogo aberto, com o seletor vazio | A pessoa escolhe Caio | O botão de confirmar habilita (CA-2) | backend + frontend · Testes/casos/kanban/M02-34.json |
| M02-35 | O diálogo aberto | A pessoa abre o seletor de responsável | Não há a opção "Sem responsável": no lote não dá para tirar o responsável (decisão da spec antiga, CA-2) | backend + frontend · Testes/casos/kanban/M02-35.json |
| M02-36 | O diálogo aberto, com um colaborador inativo no cadastro do setor das tarefas | A pessoa abre o seletor | O inativo não é oferecido: só os colaboradores ativos (como nos outros seletores do Kanban) | backend + frontend · Testes/casos/kanban/M02-36.json |

**Quem pode e quais tarefas ficam de fora**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-37 | Adm marca uma tarefa no Atendimento e duas na Análise | Adm abre o diálogo | A tarefa do Atendimento aparece riscada com o motivo "Em Atendimento a tarefa não tem responsável" (ETP-04) e não é alterada ao confirmar; as outras duas são (CA-3) | backend + frontend · Testes/casos/kanban/M02-37.json; ao abrir o diálogo: frontend · Frontend/testes/trocarVarias.test.js › M02-37 · ao abrir, antes de escolher, a tarefa do Atendimento já vem riscada |
| M02-38 | Caio, que não é administrador, marca uma tarefa dele e uma de Ana, as duas na Análise | Caio abre o diálogo e confirma com Bruno | A tarefa de Ana aparece riscada com o motivo (está com Ana) e continua com Ana; só a de Caio passa para Bruno (ETP-03, CA-4) | backend + frontend · Testes/casos/kanban/M02-38.json; ao abrir o diálogo: frontend · Frontend/testes/trocarVarias.test.js › M02-38 · ao abrir, antes de escolher, a tarefa de outra pessoa já vem riscada |
| M02-39 | Caio, que não é administrador, marca uma tarefa sem responsável na Análise | Caio confirma com Ana | A tarefa passa para Ana: tarefa sem responsável pode ser alterada por qualquer pessoa (ETP-03, CA-4) | backend + frontend · Testes/casos/kanban/M02-39.json |
| M02-40 | Adm marca tarefas de Ana e de Caio na Análise | Adm confirma com Bruno | As duas passam para Bruno: o administrador troca o responsável de qualquer tarefa (ETP-03, CA-4) | backend + frontend · Testes/casos/kanban/M02-40.json |
| M02-41 | Adm marca duas tarefas de Ana e uma de Caio | Adm confirma com Ana | A de Caio passa para Ana; as duas que já eram de Ana não são enviadas, não ganham nada no histórico e não aparecem como falha no aviso final (CA-5) | backend + frontend · Testes/casos/kanban/M02-41.json |
| M02-42 | Caio, que não é administrador, marca só tarefas de Ana | Caio clica em "Trocar responsável" | O diálogo abre com todas as tarefas riscadas e o motivo de cada uma, o confirmar fica desabilitado e nenhuma tarefa é alterada (decisão P5) | backend + frontend · Testes/casos/kanban/M02-42.json; ao abrir o diálogo: frontend · Frontend/testes/trocarVarias.test.js › M02-42 · ao abrir, antes de escolher, todas vêm riscadas com o motivo |

**Seletor de responsável**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-43 | Todas as tarefas alteráveis estão na Aprovação | A pessoa abre o seletor | Só aparecem os colaboradores ativos do setor Suporte (Beto e Bia) (ETP-07, CA-6) | backend + frontend · Testes/casos/kanban/M02-43.json |
| M02-44 | Todas as tarefas alteráveis estão na Aprovação, e ninguém ativo no setor Suporte | O diálogo abre | O diálogo avisa "Nenhum colaborador ativo no setor Suporte." e não há quem escolher, então o confirmar continua desabilitado (ETP-07) | backend + frontend · Testes/casos/kanban/M02-44.json |
| M02-45 | Nenhuma tarefa na Aprovação, todas do setor Desenvolvimento | A pessoa abre o seletor | Aparecem os colaboradores do Desenvolvimento, com a opção de mostrar todos os setores (ETP-08, CA-7) | backend + frontend · Testes/casos/kanban/M02-45.json; desmarcar a caixinha: frontend · Frontend/testes/trocarVarias.test.js › M02-45 · desmarcar "Mostrar todos os setores" com alguém de outro setor volta o seletor a vazio |
| M02-46 | Nenhuma tarefa na Aprovação, tarefas dos setores Desenvolvimento e Comercial | A pessoa abre o seletor | Ele já abre mostrando todos os setores (CA-7) | backend + frontend · Testes/casos/kanban/M02-46.json |
| M02-47 | Uma tarefa na Aprovação e uma na Análise | A pessoa abre o seletor | Ele mostra todos os setores (CA-8) | backend + frontend · Testes/casos/kanban/M02-47.json |
| M02-48 | Uma tarefa na Aprovação e uma na Análise | A pessoa escolhe Caio (Desenvolvimento) | A tarefa da Aprovação aparece riscada com o motivo "Na etapa de teste, só o Suporte" e não é alterada ao confirmar; a da Análise passa para Caio (CA-8) | backend + frontend · Testes/casos/kanban/M02-48.json |
| M02-49 | Uma tarefa na Aprovação e uma na Análise | A pessoa escolhe Bia (Suporte) e confirma | As duas passam para Bia (CA-8) | backend + frontend · Testes/casos/kanban/M02-49.json |
| M02-50 | O setor "Suporte" renomeado para "Atendimento ao cliente" (o nome deixa de conter "suporte"), com tarefas só na Aprovação marcadas | O diálogo abre | O seletor fica sem ninguém e o aviso de M02-44 aparece, sem outro erro; é a dependência do nome registrada em "Dependências do cadastro" de etapas-e-fluxo.md (ETP-07). *Desde o M04 (#23): Beto e Bia são oferecidos, sem aviso.* | backend + frontend · Testes/casos/kanban/M02-50.json |
| M02-51 | O mesmo setor renomeado, com uma tarefa na Aprovação e uma na Análise | A pessoa escolhe Beto | A tarefa da Aprovação aparece riscada com o motivo de M02-48, porque ninguém é reconhecido como Suporte (ETP-07). *Desde o M04 (#23): a tarefa da Aprovação não é riscada.* | backend + frontend · Testes/casos/kanban/M02-51.json |
| M02-52 | Nenhuma etapa com a flag "Etapa de Teste" no cadastro | A pessoa abre o seletor | Ele segue ETP-08 para todas as tarefas, como em M02-45 | backend + frontend · Testes/casos/kanban/M02-52.json |

**Gravação e fim**

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M02-53 | Duas tarefas de Ana na Elaboração, com o cronômetro fechado | Adm confirma com Caio | Cada uma ganha no histórico um `A` com Caio, continua na Elaboração e não ganha `E` nem `F` (CA-9, ETP-17) | backend + frontend · Testes/casos/kanban/M02-53.json |
| M02-54 | Uma tarefa de Ana na Elaboração com o cronômetro aberto | Adm a troca, no lote, para Caio | O cronômetro fecha, e o histórico ganha um `P` com a observação "Troca de colaborador" antes do `A` com Caio, como na troca de uma tarefa só; o cenário não confere colaborador e etapa do `P` (CA-9, ETP-17, decisão P2) | backend + frontend · Testes/casos/kanban/M02-54.json |
| M02-55 | Três tarefas alteráveis; a segunda é recusada pelo servidor (por exemplo, Ana a pegou antes de o quadro se atualizar, e quem troca não é administrador) | A pessoa confirma | A primeira e a terceira são trocadas, e o aviso final diz quantas foram trocadas e qual ficou, com o motivo do servidor (CA-10, como em ETP-16) | backend + frontend · Testes/casos/kanban/M02-55.json |
| M02-56 | Todas as tarefas enviadas são recusadas pelo servidor | A pessoa confirma | Nenhuma muda, e o aviso final diz que nenhuma foi trocada, com o motivo de cada uma (CA-10) | backend + frontend · Testes/casos/kanban/M02-56.json |
| M02-57 | A troca em lote terminou | O aviso final aparece | A seleção está limpa e o quadro mostra os novos responsáveis (CA-11) | manual: conferido por leitura do código em 24/12; conferir na tela. Projetos › Kanban: marcar duas tarefas, "Trocar responsável", escolher alguém e confirmar; ao aparecer o aviso final, a barra de seleção sumiu, nenhum cartão está marcado e os cartões mostram o novo responsável. A parte do servidor (as tarefas com o novo responsável): backend + frontend · Testes/casos/kanban/M02-57.json |
| M02-66 | Adm marca duas tarefas de Ana na Análise | Adm confirma com Ana | O confirmar estava habilitado, nenhuma tarefa é enviada, nada é gravado no histórico, e o aviso final diz "Nenhuma tarefa precisou mudar: todas já estavam com Ana." (decisão P7) | backend + frontend · Testes/casos/kanban/M02-66.json |
| M02-58 | Uma tarefa de Ana trocada para Caio no lote por Adm | A pessoa abre o detalhe dela | O histórico mostra a troca como a de uma tarefa só: uma ação "Adm passou a tarefa para Caio", feita por quem confirmou o lote (linha do tempo legível) | backend + frontend · Testes/casos/kanban/M02-58.json |

## 3. Fora de escopo

- Tempo gasto ou horas estimadas por pessoa no resumo (ver o Relatório de Comissão e o Início).
- Exportar o resumo para PDF ou Excel.
- Tirar o responsável de várias tarefas de uma vez (decisão do Daniel na spec antiga).
- Outras ações em lote: excluir, mudar prioridade, iniciar ou pausar.
- Conferir no servidor, na troca de responsável, ETP-04 (Atendimento sem responsável) e ETP-07
  (teste só com o Suporte). Hoje a troca de responsável no servidor confere só ETP-03, como o mover (issue #41,
  dentro de "Regras de negócio no servidor", #43). O lote segue a troca de uma tarefa só e confere
  essas duas regras na tela.
- Igualar o `P` da troca de responsável (ETP-17) ao do diálogo de mover (ETP-05): issue #42 (decisão P2).
- Gravar o responsável, e não quem está logado, no `I` e no `P` de iniciar e pausar: issue #48.
  Não muda o resumo (o status vem dos tipos de evento, não do colaborador gravado) nem a troca em lote.
- Issue #50 (seletor do diálogo de mover quando o responsável atual é de outro setor): decisão P6.
- Filtro de projeto de outras telas (relatórios, Início): a #38 tira só o do Kanban.
- ETP-09 com o início feito fora da Elaboração: a contagem de Reservadas do resumo segue o quadro
  e herda o problema conhecido, que tem mudança própria
  (`specs/mudancas/2026-10-30-reservado-so-inicio-na-elaboracao`).
- Filtro de colaborador do **Início**: é de outra tela (o Início), não é compartilhado com o
  Kanban e não afeta o resumo. O filtro de colaborador do Kanban está em M02-16, M02-17, M02-21, M02-60 a M02-62 e M02-67.
- Nome do cliente conforme a configuração "Exibição do nome do cliente" no resumo e no lote: não
  se aplica. O resumo não mostra cliente (só usa o filtro de cliente, coberto em M02-65), e o diálogo do lote
  lista as tarefas pelo título, como o diálogo de mover.
- Mudar o cadastro (flag de etapa de elaboração ou de setor Suporte): a dependência do nome continua
  e está nos cenários M02-28, M02-50 e M02-51.

## 4. Regras novas (proposta para etapas-e-fluxo.md)

Entram na spec de domínio no fechamento do marco (`aoConcluirMarco`), com estes IDs.

- **ETP-18. Resumo por colaborador e etapa.** No Kanban, o botão "Resumo" abre, acima do quadro,
  uma tabela com uma linha por colaborador e uma coluna por etapa ativa, na ordem do quadro,
  sem Atendimento e sem a etapa final, mais o total por colaborador e uma linha de totais. Entram
  só colaboradores com ao menos uma tarefa nas colunas mostradas, em ordem alfabética, e as tarefas
  sem responsável fora do Atendimento ficam numa linha "Sem responsável", no fim. Zero aparece como
  "—". Na etapa de elaboração, o número mostra, ao passar o mouse, quantas tarefas estão Reservadas
  (ETP-09) e quantas estão na faixa "Em elaboração", como as faixas da coluna no quadro. Sem tarefa
  nas colunas, o painel mostra "Nenhuma tarefa em aberto.". O resumo conta as mesmas tarefas que o quadro mostra com os filtros de
  cliente (ETP-20), ignora o filtro de colaborador e é visível para todos. Clicar no nome de um
  colaborador, ou em "Sem responsável", filtra o quadro por ele e fecha o painel. O navegador lembra se o painel ficou aberto.
- **ETP-19. Trocar o responsável de várias tarefas.** Com tarefas marcadas (ETP-16), o botão
  "Trocar responsável" da barra de seleção troca o responsável de todas sem mudar a etapa. É
  obrigatório escolher alguém (não há "Sem responsável" no lote). Ficam de fora, riscadas e com o
  motivo: as do Atendimento (ETP-04), as que a pessoa não pode alterar (ETP-03) e, se o escolhido
  não for do Suporte, as da etapa de teste (ETP-07). As que já estão com o escolhido são ignoradas.
  Se nenhuma pode ser alterada, o diálogo abre com todas riscadas e o confirmar desabilitado. Se
  todas as que podem ser alteradas já estão com o escolhido, o confirmar fica habilitado, nada é
  enviado nem gravado, e o aviso final diz "Nenhuma tarefa precisou mudar: todas já estavam com
  <escolhido>."
  O seletor segue ETP-07 quando todas estão no teste, ETP-08 quando nenhuma está (todos os setores
  se forem de setores diferentes) e mostra todos os setores quando a seleção mistura as duas. Cada
  tarefa é trocada como se fosse sozinha (ETP-17), uma depois da outra; uma falha não interrompe as
  outras, e o aviso final diz quais ficaram.
- **ETP-20. Filtros do quadro.** O Kanban filtra por Colaborador (com a opção "Sem responsável" e,
  por padrão, o colaborador logado) e por Cliente; não há filtro de Projeto. Escolhido um ou mais
  clientes, o filtro de Colaborador lista só os responsáveis por tarefas desses clientes. O quadro
  abre filtrado pelo colaborador logado, para todos, inclusive o administrador. "Limpar filtros"
  esvazia o filtro de cliente; o de colaborador volta, para quem não é administrador, a só ele
  mesmo, e, para o administrador, fica sem ninguém escolhido (tarefas de todos). O resumo
  (ETP-18) segue o filtro de cliente e ignora o de colaborador.

## 5. Decisões

P1 a P6 respondidas por Daniel em 23/12/2026 ("Sim", à pergunta "Sigo as recomendações nas
seis perguntas?"); P7, levantada no design, respondida no mesmo dia (ver abaixo).

- **P1. Divisão da coluna de elaboração (CA-6, M02-12): pelas faixas do quadro.** A spec antiga
  pedia "Reservadas" e "em andamento ou pausadas", mas uma tarefa já iniciada pode estar Ociosa
  (ETP-10) e não entraria em nenhuma das duas. Ao passar o mouse, a divisão é "Reservado" e
  "Em elaboração" (já iniciadas, qualquer status), como as faixas da coluna, e sempre soma o número.
- **P2. Histórico da troca em lote (CA-9, M02-54): o mesmo da troca de uma tarefa só (ETP-17).** A
  spec antiga citava ETP-05 para o `P` "Troca de colaborador", mas a troca individual segue ETP-17,
  cujo `P` sai sem colaborador e sem etapa. O lote grava o mesmo que a troca individual, e o
  cenário não confere esses dois campos do `P`; quando a issue #42 for feita, vale para os dois.
- **P3. Resumo sem nenhuma tarefa (M02-27, M02-30).** O painel abre e mostra "Nenhuma tarefa em
  aberto." no lugar da tabela.
- **P4. Clicar em "Sem responsável" (M02-22).** A linha também é clicável e filtra o quadro por
  "Sem responsável", opção que o filtro de colaborador já tem.
- **P5. Lote em que nenhuma tarefa pode ser alterada (M02-42).** O diálogo abre mesmo assim, com
  todas riscadas e o motivo de cada uma, e o confirmar fica desabilitado (no mover várias, o quadro
  só avisa com a primeira tarefa).
- **P6. Issue #50 fora do marco.** A #50 trata do seletor do diálogo de mover quando o responsável
  atual é de outro setor (ETP-06, ETP-08). O lote usa um diálogo próprio, e ela não muda nenhum
  cenário do M02.

- **P7. Lote em que todas as tarefas alteráveis já estão com o escolhido (M02-66).** Levantada no
  design (Q1). Daniel respondeu "Todos" em 23/12/2026, aceitando as recomendações do
  `/fabrica:plano`: o confirmar fica habilitado, nada é enviado nem gravado, e o aviso final diz
  "Nenhuma tarefa precisou mudar: todas já estavam com <escolhido>.".

## 6. Perguntas em aberto

Nenhuma.
