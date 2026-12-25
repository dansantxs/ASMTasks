# Relatório de Comissão

- **Prefixo das regras:** `COM`
- **Tela:** Relatórios › Comissão
- **Última revisão:** 2026-12-25, marco M03 (COM-22; acréscimos em COM-02, COM-10 e COM-11; versão a definir)
- **Origem:** `RelOrcaTempoDesenv.frm` do sistema antigo (SisAlwaysNFe), reformulado na 1.9.0;
  crédito por teste na 1.12.0.

## Propósito

Base de cálculo da comissão do mês. Lista as tarefas e os atendimentos **concluídos** no período
e diz quem recebe o crédito de cada um: quem desenvolveu (padrão) ou quem testou (tipo "Aprovação", chamado "Teste" até a 1.13).
O relatório não calcula valores, só conta itens por colaborador.

## Glossário

| Termo | Significado |
|---|---|
| **Item** | Uma tarefa ou um atendimento. Cada item vira um bloco com as passagens por etapa. |
| **Passagem** | Período em que a tarefa ficou numa etapa com um responsável. |
| **Etapa final** | A etapa marcada com "Etapa Final" no cadastro de Etapas. |
| **Etapa de teste** | Etapa marcada com "Etapa de Teste" no cadastro de Etapas. |
| **Etapa de elaboração** | Etapa cujo **nome** contém "desenvolv" ou "elabora" (sem diferenciar maiúsculas). Não há flag no cadastro. |
| **Desenvolvedor** | Quem recebe o crédito por elaboração (COM-10 a COM-13). |
| **Aprovador** | Quem fez a última passagem pela etapa de teste (COM-14). |

## Regras

### Período e o que entra no relatório

- **COM-01. Período padrão.** O relatório abre com o último mês completo: do dia 1 ao último dia
  do mês anterior ao atual. *Por quê:* logo depois da virada, o que interessa é o mês que fechou.
- **COM-02. Recorte por período.** O período (início 00:00:00, fim 23:59:59) e o filtro de
  cliente escolhem as **tarefas**: as que têm algum evento no período. Cada uma vem com o
  histórico inteiro até o fim do período, inclusive o que aconteceu antes do início. Eventos
  depois do fim são ignorados. Colaborador e tipo **não** restringem a busca: o
  crédito depende de todas as reatribuições da tarefa, inclusive as de outras pessoas.
  *Por quê:* a tarefa que atravessa a virada do mês chegava pela metade, sem a elaboração ou o
  teste do mês anterior, e o crédito saía errado (corrigido na
  [historico-completo-da-tarefa](../mudancas/2026-10-30-historico-completo-da-tarefa/spec.md)).
  O último segundo do período entra inteiro, com as frações: a tarefa concluída às 23:59:59 e meio do dia 30
  conta naquele mês. Isso só tem efeito nas tarefas: as datas do atendimento são gravadas em segundos inteiros
  (`datetime2(0)`, que arredonda a fração; a partir de meio segundo, para o segundo seguinte).
  *Acréscimo: M03 (#43), decisão P5.*
- **COM-03. Tarefa concluída.** Uma tarefa entra quando a última mudança de etapa dela até o fim
  do período leva à etapa final **e** aconteceu dentro do período. Ela conta só no mês em que
  entrou na final: uma reatribuição no mês seguinte não a traz de volta. Reaberta e concluída de
  novo no mesmo período, conta uma vez. Reaberta depois do fim do período, continua contando.
  Vale também quando a etapa final ficou sem responsável.
- **COM-04. Atendimento concluído.** Um atendimento entra quando tem um evento de conclusão
  (marcado como Realizado) no período **e** continua Realizado hoje. Se foi reaberto depois, não
  entra. Se foi concluído mais de uma vez no período, conta uma vez só.
- **COM-05. Item sem crédito fica de fora.** O item em que ninguém pode ser creditado (nenhuma
  passagem com responsável, ou, no tipo "Aprovação", nenhuma passagem pela etapa de teste) não
  aparece. *Por quê:* o relatório é de comissão, e é falha de cadastro da tarefa, não do relatório.

### Montagem de cada item

- **COM-06. Uma linha por etapa.** Se a tarefa passou várias vezes pela mesma etapa, aparece só
  a passagem mais recente.
- **COM-07. Linha "Atendimento".** A primeira linha de todo item mostra quem lançou a demanda e
  quando (colaborador e data de cadastro da tarefa ou do atendimento). Não é uma etapa cadastrada.
- **COM-08. Linha "Reservado".** Quando a tarefa entrou na elaboração e ficou parada antes do
  primeiro início, esse intervalo aparece como uma linha "Reservado", e a linha da elaboração
  passa a contar a partir do início. Reinícios depois de pausa não geram nova linha.
- **COM-09. Tempos.** O tempo previsto vem do cadastro da tarefa. O tempo realizado (execução e
  teste) soma **todo** o histórico da tarefa, inclusive o que aconteceu antes do período.
  Atendimento não tem tempos.

### Crédito por elaboração (padrão)

- **COM-10. Tarefa: quem elaborou.** O desenvolvedor é o responsável pela última passagem por uma
  etapa de elaboração que tenha responsável. Vale o nome que a etapa tinha na passagem: renomeá-la depois não
  muda o crédito das passagens anteriores. *Acréscimo: M03 (#43), decisão P2.*
- **COM-11. Tarefa que não passou pela elaboração.** Se não há passagem pela elaboração, o crédito
  vai, nesta ordem, para:
  1. o responsável pela passagem mais recente que **não** seja a etapa final;
  2. o responsável pela passagem mais recente, mesmo que seja a final;
  3. ninguém, e o item sai do relatório (COM-05).

  Nesse caso o item ganha uma linha de elaboração com a observação
  "Sem passagem pela elaboração — creditado pela etapa X", posicionada antes da etapa final.
  *Por quê:* parte das tarefas é resolvida direto em análise ou atualização. Sem essa regra elas
  sumiam da contagem, embora o histórico mostre quem fez.

  O Atendimento não é etapa: o tempo nele não conta como passagem, mesmo que a tarefa tenha ficado lá com um
  responsável. *Acréscimo: M03 (#43), decisão P4.*
- **COM-12. Atendimento: quem concluiu.** O desenvolvedor é quem concluiu o atendimento. Sem
  esse registro, o crédito vai para quem disparou o evento de conclusão e, por último, para o
  primeiro colaborador atribuído ao atendimento.
- **COM-13. Participar não dá crédito.** Ter lançado, testado ou feito outra etapa do item não
  dá crédito por elaboração.

### Crédito por teste

- **COM-14. Aprovador.** O aprovador de uma tarefa é o responsável pela última passagem por uma
  etapa de teste. Atendimento não tem aprovador.
- **COM-15. Tipo "Aprovação".** "Aprovação" (chamado "Teste" até a 1.13) não é um tipo de item: são as mesmas tarefas concluídas, com o
  crédito indo para o aprovador em vez do desenvolvedor. Atendimentos não entram. Tarefa sem
  aprovador fica de fora.

### Filtros

- **COM-16. Tipo.** Todos, Elaboração (as tarefas, por quem elaborou; "Tarefas" até a 1.13), Atendimentos ou Aprovação (ver COM-15).
- **COM-17. Colaborador.** Escolhe os itens pelo **crédito de elaboração**, não pela participação:
  entram as tarefas que a pessoa elaborou e os atendimentos que ela concluiu. Dentro de cada item,
  as passagens das outras pessoas continuam visíveis. No tipo "Aprovação", o filtro continua
  escolhendo as tarefas pela elaboração, mas as seções e o total saem por quem testou.
- **COM-18.** *Removida na 1.14.0.* Era o filtro "Aprovado por", que saiu a pedido do Álvaro.
  O aprovador também saiu do cabeçalho dos itens (Daniel, 2026-11-03): aparece na linha da etapa de
  teste, dentro do item (COM-14).

### Visões

- **COM-19. Detalhada.** Itens agrupados em seções por quem recebe o crédito, em ordem
  alfabética. Dentro da seção, os itens são numerados a partir de 1 e ordenados por Cliente ou
  por Data de conclusão (a mais recente das passagens), crescente ou decrescente; a chave não
  escolhida serve de desempate, no mesmo sentido (no decrescente, o desempate também é
  decrescente). Confirmado pelo Daniel em 23/12 (M01-49).
- **COM-20. Resumo.** Por colaborador, a quantidade de itens e as horas realizadas deles, do
  maior total para o menor (empate por nome), com uma linha final de total. Pode totalizar por
  elaboração ou por aprovação; por aprovação, só contam tarefas. Detalhada e Resumo sempre
  mostram o mesmo número para o mesmo colaborador com os mesmos filtros.
- **COM-21. Horas do Resumo.** Só o tempo realizado, sem o previsto: o de execução da tarefa
  creditada por elaboração, o de teste da tarefa creditada por aprovação e, no atendimento, que
  não tem cronômetro, a duração agendada (do início ao fim marcados; sem fim, zero). O tempo da
  tarefa é o do histórico inteiro dela (COM-09), inclusive de antes do período.

### Ranking do Início

- **COM-22. Ranking de tarefas concluídas do Início.** Conta, por colaborador, as mesmas tarefas e com o
  mesmo crédito do Relatório de Comissão no tipo Elaboração, sem filtros, para o mesmo período. Dois
  colaboradores com o mesmo nome são duas linhas. O card "Concluídas no período" é outra conta: a tarefa que
  entrou na etapa final no período, mesmo que tenha saído dela depois. *Por quê:* o mesmo número em dois
  lugares não pode divergir. *Origem: M03 (#43).*

## Dependências do cadastro

O relatório depende do cadastro de Etapas, e duas dessas dependências são pelo **nome**:

| Depende de | Como é reconhecido | Se mudar |
|---|---|---|
| Etapa final | flag "Etapa Final" | Sem etapa final cadastrada, o recorte de COM-03 deixa de existir e entram todas as tarefas com movimento no período, sem aviso. Decidido em 2026-10-30 que continua assim. |
| Etapa de teste | flag "Etapa de Teste" | Seguro contra renomeação. |
| Etapa de elaboração | nome contém "desenvolv" ou "elabora" | Renomear para algo sem esses trechos faz o crédito das passagens seguintes cair no COM-11 e a linha "Reservado" delas sumir. Só afeta as passagens feitas depois da renomeação (COM-10). Nenhum erro aparece. |

## Problemas conhecidos

- **Elaboração reconhecida pelo nome.** Será trocada por flag no cadastro (decidido em
  2026-10-30): [flag-etapa-elaboracao](../mudancas/2026-10-30-flag-etapa-elaboracao/spec.md).

## Perguntas em aberto

- **COM-12, item 3 (primeiro colaborador atribuído), achado no M01f.** O último passo de COM-12 não
  é alcançável hoje, e a ordem que ele usa não é a de atribuição:
  - `AtendimentoHistoricoStatus.ColaboradorId` é NOT NULL, e `historico-acoes` faz INNER JOIN com
    `Colaborador`: todo evento de conclusão traz quem o disparou. Na montagem (`MontagemDeItens`),
    quem concluiu cai no colaborador do evento, e o "primeiro atribuído" só seria usado com um
    evento sem colaborador, que o servidor não devolve.
  - `AtendimentoColaborador` não guarda a ordem de atribuição: `ObterColaboradoresIdsAsync` devolve
    os atribuídos por `ColaboradorId`. O "primeiro atribuído" é o de menor id.
  - Cenário afetado: M01-38, tirado do M01 por decisão do Daniel (23/12). Tratado na issue #58.
    Nada foi mudado na regra nem no código.
- **Atendimento reaberto e concluído em outro mês (COM-04, COM-12), achado no M01f.** Um
  atendimento concluído em novembro, reaberto e concluído de novo em dezembro entra no relatório de
  novembro (o evento de novembro continua Realizado) com quem concluiu e a data atuais, os de
  dezembro, e conta nos dois meses. A regra não diz qual conclusão vale em cada mês. Issue #59;
  nada foi mudado na regra nem no código.

## Onde está no código

- Cálculo, no servidor, em funções puras de `Backend/API/Regras/` (ADR 0003): `MontagemDeItens` (os
  itens e o crédito, COM-03 a COM-15), `RelatorioDeComissao` (os filtros e as visões,
  COM-17 a COM-21), `RespostaDoItem` (o item como as telas o recebem, com a linha de tempos de COM-09),
  `OpcoesDaComissao` (os parâmetros e o período, COM-02) e `PeriodoPadrao` (COM-01)
- API: `RelatoriosController`, em `GET api/relatorios/comissao` e
  `GET api/relatorios/comissao/periodo-padrao`
- Tela: `Frontend/src/app/relatorios/comissao/`. `page.js` tem os filtros e as visões;
  `apresentacaoComissao.js`, os textos e as linhas do PDF e do Excel; `regrasComissao.js`, os
  limites do período no pedido (COM-02)
- Busca dos eventos: `ProjetosDAO.ObterRelatorioHistoricoAsync` (com `historicoCompleto`) e, nos
  atendimentos, `AtendimentosDAO.ObterHistoricoStatusRelatorioAsync` e `ObterDasConclusoesAsync`,
  depois de `ConcluirVencidosAsync`
- Os Históricos usam a mesma montagem, por `ItensDosHistoricos` (em `Regras/`), sem os recortes da comissão:
  entram também as tarefas não concluídas (COM-03) e as que não dão crédito a ninguém (COM-05), e o período corta
  no segundo exato que a tela pede. O Histórico de Tarefas recebe `itens` de
  `GET api/projetos/tarefas/relatorio-historico?historicoCompleto=true`; o de Atendimentos,
  de `GET api/relatorios/historico-atendimentos`. Na tela, `Frontend/src/app/relatorios/itensDosHistoricos.js`
  só filtra, ordena e escreve os cabeçalhos
- Casos de teste: `Testes/casos/comissao/` (um por cenário; os eventos que entram na conta vão em
  `entao.servidor`) e, para a não regressão dos Históricos, `Testes/casos/historico/` (saída
  guardada de quando a tela montava os itens, em `entao.saida`)
- O ranking "Tarefas Concluídas por Colaborador" do Início usa o mesmo cálculo: `DashboardController` lê os
  eventos do período com a mesma consulta, `RankingDeTarefas` (em `Regras/`) devolve quem recebe cada tarefa, e o
  `DashboardDAO` só conta, ordena e limita. Casos em `Testes/casos/inicio/`
