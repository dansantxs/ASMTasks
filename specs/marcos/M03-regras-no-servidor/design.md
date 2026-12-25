# Design — M03: Regras de negócio no servidor: crédito da Comissão e regras de mover

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #43, que absorve a #41.
Notas de leitura do código: [notas/arquiteto.md](notas/arquiteto.md).

## 1. Decisões

O G2 (merge deste PR) registra a escolha de cada D. O que vale além do marco está no rascunho do
[ADR 0003](../../adr/0003-regras-no-servidor.md).

Já decidido por Daniel: levar as regras ao servidor depois do M01 (23/12), uma implementação só, com o
frontend só exibindo, e os mesmos dados dando o mesmo resultado (issue #43), e lote com uma chamada por
tarefa (M02, D2). As decisões P1 a P9 da spec **não** estão aprovadas; este design segue as
recomendações, e a tabela no fim desta seção diz o que muda com a outra opção.

**Exceções ao texto da issue #43** ("uma implementação só, no backend, e o frontend só exibindo"). Com as
recomendações, continua na tela, e precisa do aceite do Daniel:

- **ETP-04, ETP-07 e ETP-15:** o servidor confere e decide, mas o quadro mantém uma cópia para riscar e
  não deixar arrastar antes de enviar (D7). O pedido de confirmação de ETP-04 também é da tela.
- **ETP-16 (mover várias):** o servidor confere cada tarefa, mas separar as que vão das riscadas, enviar
  uma por vez e montar o aviso final continuam na tela, como decidido no M02 (D2).

Nenhuma regra de comissão da lista da issue fica na tela. Isso inclui o período padrão (COM-01), que tem
decisão própria: se a escolha for a opção (a) da "Período padrão", depois da D2, ele vira mais uma
exceção.

**Onde cada regra da issue fica no fim do marco**

| Regra | No servidor | Na tela | PR |
|---|---|---|---|
| COM-01 | calcula o período padrão | preenche os campos de data | M03d |
| COM-03, COM-05 | quais itens entram, também no ranking | — | M03d, M03e, M03f |
| COM-06, COM-07, COM-08 | linhas de cada item | formato da data | M03d, M03f |
| COM-10 a COM-13 | crédito por elaboração, também no ranking | — | M03d, M03e, M03f |
| COM-14, COM-15 | crédito por teste | — | M03d, M03f |
| COM-16, COM-17 | aplica os filtros | campos de filtro | M03d |
| COM-19 | seções, ordem e numeração | impressão das linhas | M03d |
| COM-20, COM-21 | totais e minutos | escreve os minutos em horas | M03d |
| ETP-04 | tira o responsável e recusa a troca | cópia e confirmação (exceção) | M03a, M03b |
| ETP-07 | recusa quem não é do Suporte | cópia: seletor, aviso e riscadas (exceção) | M03a, M03b |
| ETP-15 | recusa quem não é administrador | cópia: cartão preso e motivo (exceção) | M03a |
| ETP-16 | confere cada tarefa do lote | separa, envia em sequência e avisa (exceção) | M03a, M03b |

O PR é aquele em que a tela ou o ranking passa a usar a regra do servidor; o cálculo da Comissão é
escrito no M03c.

1. **D1 — Onde fica o cálculo do crédito** (→ ADR 0003, itens 1 e 2)
   - (a) Função pura em C#, em memória, sobre os eventos que o DAO lê — **recomendado**. A regra é
     sequencial (abrir e fechar passagens, ficar com a última por etapa, escolher o crédito em ordem) e
     já existe assim em JavaScript, com 47 casos. Em C# ela é traduzida quase linha a linha e pode ser
     testada sem banco.
   - (b) SQL, estendendo `TarefaSql.CreditoElaboracao`. A API leria menos dados, mas a Comissão precisa
     também das linhas de cada item (COM-06 a COM-08), que teriam de ir para o SQL ou ficar num segundo
     cálculo. Só dá para testar com banco.
   - (c) Só o crédito em C#, com a montagem das linhas na tela. O crédito depende das passagens já
     montadas (COM-06, COM-11), então a reconstrução delas existiria nos dois lados.

2. **D2 — O que o servidor devolve à tela da Comissão**
   - (a) `GET api/relatorios/comissao`, que devolve o relatório pronto: seções com itens numerados e
     linhas, mais o Resumo — **recomendado**, porque é o que M03-01 pede, e a Detalhada e o Resumo saem
     da mesma montagem (COM-20).
     - Parâmetros: `dataInicio`, `dataFim`, `tipo`, `colaboradorId`, `clienteId`, `ordem`, `direcao` e
       `totalizarPor`. A **visão não é parâmetro**: as duas vêm juntas, e trocar de visão não refaz a
       busca.
     - O nome do cliente segue a configuração do sistema, lida no servidor, como no Início.
     - Fica na tela: os campos de filtro, a escolha de colunas, o formato de datas e de horas, a
       impressão das linhas e as exportações.
     - Custo: trocar tipo, colaborador, ordem ou totalização passa a fazer uma chamada; hoje é
       instantâneo. A tela mantém o resultado anterior até o novo chegar.
   - (b) Devolver só os itens com o crédito, e a tela filtra, agrupa e soma. Não há chamada nova ao
     mudar a ordem, mas COM-17, COM-19, COM-20 e COM-21 continuariam na tela.

   **Período (COM-02).** O pedido continua como hoje, em hora local e sem fuso
   (`2026-11-01T00:00:00` a `2026-11-30T23:59:59`): o caso M01-08 confere esse texto e não muda. Para o
   último segundo entrar inteiro (P5), a consulta da Comissão usa "antes de `dataFim` mais um segundo".
   Data em branco continua querendo dizer "sem limite".

   **Período padrão — quem calcula o mês que o relatório abre (COM-01).** A issue lista COM-01 entre as
   regras a levar para o servidor.
   - (a) A tela, como hoje. O relatório abre com uma chamada a menos e nada muda no código, mas é uma
     exceção à #43, e o mês depende do relógio do computador de quem abre.
   - (b) O servidor, em `GET api/relatorios/comissao/periodo-padrao`, que devolve `inicio` e `fim`; a tela
     só preenche os campos — **recomendado**. Cumpre a issue, o mês sai do mesmo relógio que o Início usa,
     e o M03d já traz a peça que permite testar a data (`IRelogio`). Custo: uma chamada curta antes do
     primeiro relatório, com os campos de data vazios e desabilitados até ela voltar. Se ela falhar, a
     tela avisa e libera os campos para a pessoa escolher.
   - (c) O servidor assume o mês anterior quando o pedido vem sem datas. Economiza a chamada, mas data em
     branco deixaria de ser "sem limite", o que muda o comportamento de hoje.

   Os casos M01-06, M03-02 e M03-03 servem às duas primeiras opções: na (b), a parte `periodo` passa para
   a camada `backend`, sem mudar o `entao`.

3. **D3 — A montagem que os Históricos compartilham**
   - (a) Vai inteira para o servidor, e os dois Históricos também passam a recebê-la pronta —
     **recomendado**. O Histórico de Tarefas mostra a linha "Sem passagem pela elaboração — creditado
     pela etapa X", que é a regra de crédito. Só assim `montarItensAgrupados` sai do frontend.
   - (b) Fica no frontend para os Históricos. Mexe em menos telas, mas deixa o crédito duplicado em C# e
     em JavaScript, que é o problema da issue.
   - (c) Tirar o crédito da versão do frontend. O Histórico de Tarefas perderia aquela linha, contra
     M03-04.

   Como: `relatorio-historico?historicoCompleto=true` devolve também `itens`, ao lado de `registros`, e
   `GET api/relatorios/historico-atendimentos` devolve os itens de atendimento. Filtros, situação, ordem
   e visão "por evento" dessas telas não mudam. É o último PR: até lá, a versão em JavaScript atende só
   os Históricos.

4. **D4 — Como o ranking usa o mesmo cálculo**
   - (a) O Início lê os eventos das tarefas com movimento no período, com a mesma seleção da Comissão,
     chama a função de D1 e devolve ao SQL os pares tarefa e colaborador, para ordenar, limitar a 100 por
     pessoa e contar — **recomendado**, porque COM-22 passa a valer por construção.
   - (b) Manter o SQL e corrigir as diferenças uma a uma. O Início não lê mais dados, mas continuam dois
     cálculos.

   **`TarefaSql.CreditoElaboracao`** só é usado pelo ranking e é apagado. `SaidasDeEtapa` e
   `EhEtapaElaboracao` ficam: o Kanban e outros indicadores os usam.

   **Desempenho.** Hoje o SQL faz até três buscas no histórico por tarefa concluída, e
   `ProjetoTarefaHistorico` não tem índice por tarefa. A opção (a) troca isso por uma leitura dos eventos
   do período, sem as somas de tempo, que o ranking não usa. Traz mais linhas para a API, porque inclui
   as tarefas que se moveram e não foram concluídas. Só roda na visão geral do administrador. **Não foi
   medido**: o M03e compara o tempo do Início antes e depois na cópia dos dados de M03-06.

5. **D5 — Onde e em que ordem o servidor confere mover e trocar** (→ ADR 0003, itens 1 e 4)
   - (a) Função pura `Regras/RegrasDeMover.cs`, chamada pelos dois endpoints — **recomendado**, porque
     mover e trocar compartilham ETP-03, ETP-04 e ETP-07.
   - (b) `if` em cada action do controller, como hoje: menos arquivos, com ETP-04 e ETP-07 escritas duas
     vezes.
   - (c) Restrição ou trigger no banco: pegaria qualquer caminho, inclusive a criação de projeto (P9),
     mas exige mudança de banco e não sabe quem está logado.

   | Ordem | Mover | Trocar | Resposta |
   |---|---|---|---|
   | 1 | tarefa não existe | tarefa não existe | 404 |
   | 2 | ETP-15: tirar do Atendimento ou devolver, sem ser administrador | — | 403 |
   | 3 | ETP-03: com responsável, só ele ou administrador | ETP-03 | 403 |
   | 4 | ETP-04: destino Atendimento, o responsável do pedido é descartado | mesmo responsável: nada muda | mover segue; trocar, 204 |
   | 5 | — | ETP-04: tarefa no Atendimento e alguém escolhido | 400 |
   | 6 | ETP-07: destino é a etapa de teste e a etapa ou o responsável muda | ETP-07: tarefa na etapa de teste | 400 |

   ETP-07 aceita "sem responsável" e exige colaborador existente, ativo e de setor cujo nome contém
   "suporte". O código é 400, e não 403, porque vale também para o administrador: o problema é a escolha,
   não a permissão.

6. **D6 — Tarefa que muda entre a leitura e a gravação** (→ ADR 0003, item 5)
   - (a) Uma transação que lê a tarefa travando a linha, confere, grava a tarefa e o histórico —
     **recomendado**. O segundo pedido espera e é conferido contra o estado novo, então recebe uma das
     mensagens que a spec já tem. Se algo falhar no meio, a tarefa não fica movida sem histórico, o que
     hoje pode acontecer.
   - (b) Gravar só se a tarefa ainda está como foi lida e, se não, responder 409. Não trava nada, mas cria
     uma mensagem que a spec não prevê.
   - (c) Como hoje, sem proteção: um pedido no meio do caminho contorna a regra.

   A conclusão do projeto (ETP-13) continua logo depois da transação, como hoje. Dentro dela, duas
   tarefas do mesmo projeto movidas ao mesmo tempo poderiam travar uma à outra.

7. **D7 — As regras que o quadro aplica antes de enviar** (M03-53; → ADR 0003, item 3)

   O quadro precisa saber, antes do pedido, o que pode ser arrastado, o que vem riscado e por quê.
   - (a) A tela mantém as funções de hoje (`regrasMover.js`, `trocarVarias.js`), só para antecipar a
     recusa; o servidor decide — **recomendado**.
     - **O que isso custa:** continuam existindo duas versões de ETP-03, ETP-04, ETP-07 e ETP-15, e quem
       mudar uma tem de mudar a outra. Aceitar esta opção é abrir uma exceção à issue #43 (ver o começo da
       seção).
     - Se divergirem, a tela oferece algo que o servidor recusa com aviso, ou risca algo que ele
       aceitaria. Nada errado é gravado.
     - O teste de M03-54 pega todos os casos do quadro que riscam ou barram uma tarefa e faz o pedido
       direto ao servidor, que tem de recusar.
     - Não muda a resposta do Kanban nem o tempo de resposta ao arrastar.
   - (b) O servidor informa e a tela só mostra: cada tarefa do Kanban vem com o motivo para não mover e
     para não trocar, e cada colaborador com "pode ficar no teste".
     - Cumpre melhor a issue: permissão e nome do setor passam a ser decididos num lugar só.
     - Não elimina tudo: riscar as tarefas do teste conforme a pessoa escolhida no lote ainda seria uma
       combinação feita na tela.
     - Custa um PR a mais, entre o M03b e o M03c, e os casos do quadro com tarefa riscada passam a
       declarar os campos novos em `entao.servidor`.
   - (c) A tela pergunta ao servidor a cada arraste e a cada escolha no seletor. É a única versão
     totalmente sem cópia, com uma espera de rede em cada gesto.

   Recomendo a (a) porque o risco que a issue aponta, regra que só a tela confere, acaba com o servidor
   decidindo. Se a prioridade for não ter cópia nenhuma da permissão na tela, a escolha é a (b).

8. **D8 — Testes** (→ ADR 0003, item 6)
   - (a) Trocar a camada das partes `entram`, `itens`, `secoes`, `resumo` e `variacoes` de
     `gerarComissao` em duas etapas: no M03c as duas camadas conferem, e no M03d fica só o backend —
     **recomendado**. Enquanto a tela ainda usa o cálculo antigo, os mesmos 47 casos conferem os dois.
     Nenhum `entao` muda. A parte `periodo` de `abrirComissao` (COM-01) passa direto para o backend no
     M03d, quando a tela troca.
   - (b) Trocar direto para `backend` no M03c: o cálculo que a tela ainda usa ficaria sem teste por um PR.

   | Onde roda | O que confere |
   |---|---|
   | Sem Docker (nuvem) | os casos direto nas funções de `Regras/`, com a entrada montada do `dado` e de `entao.servidor`; os testes do frontend |
   | Com banco (CI do PR) | os mesmos casos pela API; é o teste que vale para a coluna Teste |
   | Manual | M03-06, a tela em M03-05 e o aviso em M03-57 |

   **M03-06** usa só o que já existe: um backup de produção que o Daniel já tenha, restaurado na máquina
   dele com `restore-local.ps1`. A versão 1.15.0 e a branch do M03d abrem o relatório sobre essa cópia,
   nos três meses e nos três tipos, e os arquivos Excel do Resumo e da Detalhada são comparados. Nenhum
   script novo e nada roda contra a produção. O merge do M03d espera essa conferência.

9. **D9 — Divisão em PRs** (seção 3)
   - (a) Seis PRs — **recomendado**: mover e trocar primeiro, porque fecham a brecha da #41, e depois o
     crédito em quatro passos, cada um deixando a `main` coerente.
   - (b) Quatro PRs, juntando M03c com M03d e M03e com M03f. Menos esperas de merge, mas o cálculo novo e
     a troca da tela entrariam juntos, sem o período em que os dois são conferidos.

### Se a escolha em P1 a P9 for outra

| Decisão | O design segue | Com a outra opção |
|---|---|---|
| P1 | ranking = Comissão | D4: o ranking mantém a seleção "toda entrada na final" e usa só o crédito da função. Os totais podem divergir; mudam M03-14, M03-18 e COM-22. Linhas separadas para homônimos não dependem disso |
| P2 | nome da etapa no evento | D1: usa o nome atual do cadastro. Uma renomeação passa a mudar a Comissão de meses já fechados. Mudam M03-07 e M03-08 |
| P3 | ranking igual à Comissão | D4: sem etapa final, o ranking sai vazio antes de calcular. Muda M03-13 |
| P4 | Atendimento não dá crédito | D1: sai uma condição. Mudam M03-09 e o ranking |
| P5 | último segundo inteiro | D2 e D4: os dois usam o limite de 23:59:59 exato. Muda M03-11 |
| P6 | recusa inativo | D5: sai a conferência de ativo. Muda M03-35 |
| P7 | `projetoIds` sai | O parâmetro fica na API. Sai M03-58 |
| P8 | textos da spec | Só as constantes de `RegrasDeMover.cs` e os casos |
| P9 | criação fora do marco | Um PR a mais depois do M03b: a criação ignora etapa e responsável. Pede cenário novo |

### Decisões de implementação (sem portão)

- **`Regras/MontagemDeItens.cs`** é a tradução de `montarItensAgrupados`, e
  **`Regras/RelatorioDeComissao.cs`** a de `filtrarPorColaborador`, `montarSecoes`, `montarResumo` e
  `totaisDoResumo`, com os IDs das regras nos comentários. O Resumo vem em minutos, e a linha de tempos do
  item (`tempos`) vem pronta em texto.
- **Ordenação:** a do JavaScript é estável; em C#, usar `OrderBy`, e não `List.Sort`. Texto comparado em
  pt-BR sem diferenciar maiúsculas nem acentos, com um teste de nomes acentuados e com espaço.
- **P4:** a passagem sem etapa sai só da escolha do crédito; a linha dela continua no item.
- **Atendimentos vencidos:** abrir a Comissão hoje chama `GET api/atendimentos`, que conclui os
  agendamentos vencidos. O endpoint novo faz essa leitura antes de buscar as conclusões.
- **Seleção de tarefas:** a consulta de `ObterRelatorioHistoricoAsync` é a única, com opção de pular as
  somas de tempo (ranking) e de incluir o último segundo (Comissão e ranking). Os Históricos mantêm o
  corte de hoje.
- **Pares do ranking:** vão ao SQL num parâmetro JSON (`OPENJSON`), sem limite de quantidade de parâmetros.
- **Homônimos:** `TopColaboradorDTO` ganha `ColaboradorId`, usado para juntar as linhas do ranking de
  tarefas e como `key` na tela. O de atendimentos continua juntando por nome (fora de escopo).
- **Relógio:** o período do Início usa `DateTime.Today`. Entra uma interface pequena (`IRelogio`), usada
  pelo Início e pelo período padrão da Comissão (COM-01), que o teste fixa em `quando.hoje`. Não é o `TimeProvider` do .NET, que o ASP.NET também usa na autenticação.
- **M03-05:** as linhas do PDF e do Excel saem de `comissao/page.js` para uma função pura. A saída com o
  cálculo antigo é guardada antes da troca, como em M01-103.
- **Casos:** `historico[].etapaNome` (nome na passagem, M03-07 e M03-08); `quando.hoje`; `quando.antes`
  (o que outra pessoa fez com o quadro desatualizado, M03-55 e M03-56); parte `codigo` em `mover` e
  `trocarResponsavel`; ações `compararCredito`, `abrirInicio` e `exportarComissao`. No lote, a mensagem do
  servidor vai em `entao.servidor.recusas`: o backend confere e o frontend usa.
- **M03-01, M03-04 e M03-53** apontam para os casos do M01 e do M02 que já existem, sem arquivo novo.

### Riscos e reversão

- **Tradução com diferença sutil** (ordenação, empate de horário): 47 casos nos dois lados no M03c e
  M03-06 com dados reais.
- **Números que mudam para quem usa:** o ranking pode diminuir (P1), e a Comissão pode mudar nos casos de
  P4 e P5. Vai no changelog.
- **Histórico de Tarefas em dado antigo:** com P4, uma tarefa que ficou no Atendimento com responsável
  pode mostrar outra pessoa na linha "Sem passagem pela elaboração". Só acontece com esse dado; os casos
  de M03-04 não o têm.
- **Tela aberta durante o deploy:** ela usa os endpoints antigos, que continuam existindo.
- **Setor Suporte renomeado:** passa a travar a escolha de responsável no teste também no servidor.
- **Reversão:** cada PR se desfaz com `git revert`, sem mudança de banco nem de dado gravado. Do M03d em
  diante, na ordem inversa dos merges.

## 2. Impacto nos documentos

- `specs/README.md`: nenhum.
- `Backend/Database/schema.sql`: nenhum. Sem índice novo: se a medição do M03e mostrar o Início mais
  lento, o índice em `ProjetoTarefaHistorico` vira issue com o rótulo `banco`.
- `GUIA-POWERSHELL.md`: nenhum. `restore-local.ps1` já existe.
- `README.md`: M03a acrescenta `Regras/` em "Estrutura do projeto".
- `CLAUDE.md`: a linha do backend cita "Controllers → DAOs"; acrescentar `Regras/` depende do aval do
  Daniel no G2 (M03a).
- `specs/processo.md` e `.claude/fabrica.json`: nenhum.
- `specs/convencoes/codigo.md`: neste PR, a regra em função pura e os códigos de recusa. M03b atualiza o
  item "Ação em lote", que cita a #43 como futura.
- `specs/convencoes/commit.md` e `pr.md`: nenhum.
- `specs/adr/`: [0003](../../adr/0003-regras-no-servidor.md), Proposto, neste PR.
- `specs/dominio/etapas-e-fluxo.md`: M03a e M03b, "Onde está no código"; as regras da seção 4 da spec e a
  saída da pergunta sobre ETP-15, ETP-04 e ETP-07 no M03f (`aoConcluirMarco`).
- `specs/dominio/comissao.md`: M03d a M03f, "Onde está no código", com a saída da frase "Mudou a regra num
  lado, mude no outro" no M03e; COM-22 e os acréscimos no M03f.
- `Testes/casos/caso.schema.json` e `camadas.json`: em cada PR que usa os campos novos.
- `specs/estado.md`: a cada PR; no M03f, as linhas do changelog.
- `Frontend/src/versao.js`: nenhum (regra do projeto).

**Conferência contra os ADRs aceitos.** ADR 0001: sem conflito. ADR 0002: os casos continuam em JSON e o
teste que vale é o da API (itens 5 e 7); a execução sem banco e a camada dupla são acréscimos, escritos no
ADR 0003, item 6. Sem conflito.

## 3. Divisão em PRs

Cada PR contra a `main`, na ordem, um mesclado antes do próximo começar. M03b depende do M03a. M03c não
depende dos dois primeiros; M03d depende do M03c, M03e do M03d e M03f do M03d.

| PR | Entrega | Como fica a `main` | Cenários |
|---|---|---|---|
| M03a | `Regras/RegrasDeMover.cs`, mover em transação, ETP-04, ETP-07 e ETP-15 no servidor | mover conferido; trocar como hoje | M03-26 a M03-45 |
| M03b | trocar com as mesmas regras e em transação; recusas no lote; teste que cruza o quadro com o servidor; `projetoIds` sai da API | a #41 está resolvida | M03-46 a M03-58 |
| M03c | `Regras/MontagemDeItens.cs`, `Regras/RelatorioDeComissao.cs` e `GET api/relatorios/comissao`; os casos rodam nos dois lados | telas iguais; endpoint pronto e ainda sem uso | M03-01 |
| M03d | a tela da Comissão usa o endpoint; período padrão no servidor (COM-01); de `regrasComissao.js` ficam só os utilitários dos campos de data e de texto; P4 e P5; `IRelogio` | Comissão no servidor; ranking ainda em SQL | M03-02, M03-03, M03-05, M03-06, M03-09, M03-11, M03-12 |
| M03e | o ranking usa a mesma função; sai `TarefaSql.CreditoElaboracao`; homônimos | Comissão e ranking com um cálculo só | M03-07, M03-08, M03-10, M03-13 a M03-25 |
| M03f | os Históricos recebem os itens do servidor; sai `montarItensAgrupados`; fecha o marco | nenhuma regra de crédito no frontend | M03-04 |

Total: 20 + 13 + 1 + 7 + 16 + 1 = 58 cenários.

- M03-09, M03-11 e M03-12 estão no M03d porque é nele que a Comissão muda; o ranking de hoje já dá o
  resultado esperado nos três.
- M03c tem um cenário só, mas é o maior em código: a tradução da montagem e 47 casos.

O último PR é o **M03f**: marca a spec `Concluída`, roda `aoConcluirMarco` e fecha a #43 e a #41.

## 4. Registro

Uma linha por PR: o que entrou e as decisões não óbvias que surgiram na implementação.

- 24/12 — rascunho (arquiteto), com o ADR 0003 (Proposto) e dois itens em `convencoes/codigo.md`.
- 24/12 — devolução do `/fabrica:plano`: COM-01 virou escolha explícita, com a recomendação de levá-la ao
  servidor (antes ficava na tela sem aviso); as exceções à #43 e o destino de cada regra da issue foram
  para o começo da seção 1; o ADR 0003, item 3, diz o que pode ficar na tela.
- 24/12 — G2: PR #75 mesclado, com as recomendações de P1 a P9 e D1 a D9.
- 24/12 — **M03a:** `Regras/RegrasDeMover.cs` confere ETP-15, ETP-03, ETP-04 e ETP-07 e monta os eventos de
  ETP-05; `MoverEtapa` lê com trava, confere e grava numa transação. Decisões da implementação: o pedido de
  Atendimento para Atendimento não cai em ETP-15; fora do teste, responsável que não existe continua dando o
  erro inesperado de hoje. Detalhes em `notas/desenvolvedor-M03a.md`.
- 24/12 — **M03b** (depois do M03a, PR #76): `RegrasDeMover.Trocar` e a troca em transação; recusas do servidor
  nos lotes; `projetoIds` fora da API; M03-54 tira do `entao` dos casos do quadro as tarefas barradas (nove
  casos) e as pede direto ao servidor. O `P` da troca segue sem colaborador e sem etapa (#42). Detalhes em
  `notas/desenvolvedor-M03b.md`.
- 24/12 — **M03c** (depois do M03b, PR #77): `Regras/MontagemDeItens.cs`, `RelatorioDeComissao.cs` e
  `OpcoesDaComissao.cs`, com `GET api/relatorios/comissao`, ainda sem uso na tela e sem P4 e P5. Comparado com
  o JavaScript em 37.500 relatórios aleatórios, sem diferença. `somenteConcluidas` não foi traduzido: entra no
  M03f. Para o M03d: medir ou enxugar a leitura de todos os atendimentos, que passa a rodar a cada filtro.
  Detalhes em `notas/desenvolvedor-M03c.md`.
- 24/12 — **M03d** (depois do M03c, PR #78): a tela da Comissão mostra e exporta o que vem de
  `GET api/relatorios/comissao`; `apresentacaoComissao.js` tem as linhas do PDF e do Excel, iguais às do cálculo
  antigo. Período padrão em `GET api/relatorios/comissao/periodo-padrao`, com `IRelogio`, que o Início também usa.
  P4 em `MontagemDeItens` e P5 com um limite exclusivo (`antesDe`) nas consultas de histórico. A Comissão passa a
  ler só os atendimentos das conclusões do período, numa consulta. Detalhes em `notas/desenvolvedor-M03d.md`;
  roteiro de M03-06 em `notas/roteiro-M03-06.md`.
- 24/12 — **M03e** (depois do M03d, PR #79): o ranking de tarefas do Início sai de `Regras/RankingDeTarefas.cs`, sobre
  `MontagemDeItens`, com a consulta da Comissão sem as somas de tempo; os pares vão ao SQL por `OPENJSON`. Homônimos em
  linhas separadas (`ColaboradorId`), com o id no desempate depois do nome. Saiu `TarefaSql.CreditoElaboracao`. Tempo do
  Início ainda não medido: roteiro em `notas/roteiro-medicao-M03e.md`. Detalhes em `notas/desenvolvedor-M03e.md`.
- 25/12 — **M03f** (depois do M03e, PR #80): `Regras/ItensDosHistoricos.cs` devolve os itens dos dois Históricos sobre
  `MontagemDeItens`, sem COM-03 e COM-05; saiu `montarItensAgrupados`. `GET api/relatorios/historico-atendimentos` devolve
  `registros` e `itens` numa resposta, e a tela deixa de ler a lista completa de atendimentos. Comparado com o JavaScript em
  4.000 conjuntos aleatórios e nas duas telas: só muda a linha deduzida de P4. Detalhes em `notas/desenvolvedor-M03f.md`.
