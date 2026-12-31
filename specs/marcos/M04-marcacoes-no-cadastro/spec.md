# Spec — M04: Marcações da etapa de elaboração e do setor de teste no cadastro

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 31/12/2026 |
| **Requisitos** | ETP-06, ETP-07, ETP-09, ETP-18, ETP-19, ETP-21 ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); COM-08, COM-10, COM-11, COM-22 ([comissao.md](../../dominio/comissao.md)); regras novas de cadastro na seção 4 |
| **ADRs** | 0001, 0002, 0003 |
| **Issue** | #23 |
| **Design** | [design.md](design.md) |

**Origem.** Spec antiga [flag-etapa-elaboracao](../../mudancas/2026-10-30-flag-etapa-elaboracao/spec.md), aprovada
por Daniel em 30/10/2026. Os critérios CA-1 a CA-8 e as duas decisões dela estão aqui.

## 1. Objetivo

Renomear a etapa de elaboração ou o setor Suporte deixa de quebrar a Comissão, o Reservado, a sugestão de
responsável e a etapa de teste. O sistema passa a reconhecer os dois por uma marcação no cadastro, como já faz com a
etapa final e a de teste.

## 2. Cenários de aceite

Personagens e etapas dos casos de teste: **Ana** e **Caio** (Desenvolvimento), **Beto** e **Bia** (Suporte, com a
marcação "Setor de Teste"); **Análise**, **Elaboração** (marcação "Etapa de Elaboração"), **Aprovação** (marcação
"Etapa de Teste") e **Concluído** (marcação "Etapa Final").

### Banco e cadastro (M04a)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M04-01 | Banco da 1.14.0 com a etapa "Elaboração" e o setor "Suporte" | O script do marco roda | Só a etapa "Elaboração" fica marcada como de elaboração, e só o setor "Suporte", como de teste (CA-3) | `MarcacoesDoCadastroTestes`, `MigracaoM04Testes` |
| M04-02 | Banco em que o script já rodou e a marcação foi trocada depois no cadastro | O script roda de novo | Nada muda, e não há erro | `MarcacoesDoCadastroTestes` |
| M04-03 | Banco com uma etapa inativa "Desenvolvimento" e a ativa "Elaboração" | O script roda | Só a ativa fica marcada, e o script avisa que havia mais de uma candidata e quais eram | `MarcacoesDoCadastroTestes` |
| M04-04 | Banco sem nenhuma etapa nem setor com esses nomes | O script roda | Nada fica marcado, o script avisa, e não há erro | `MarcacoesDoCadastroTestes` |
| M04-05 | "Elaboração" marcada | "Análise" é salva com a marcação | "Análise" fica marcada e "Elaboração", desmarcada (CA-1) | `MarcacoesDoCadastroTestes` |
| M04-06 | Etapa marcada como final, ou como de teste | Ela é salva também como de elaboração, ao criar ou ao alterar | O cadastro recusa, diz o motivo e não muda nenhuma etapa (CA-2) | `MarcacoesDoCadastroTestes`, `marcacoesDoCadastro.test.js` |
| M04-07 | "Suporte" marcado | "Desenvolvimento" é salvo com a marcação | "Desenvolvimento" fica marcado e "Suporte", desmarcado (CA-8) | `MarcacoesDoCadastroTestes` |
| M04-08 | Nenhuma etapa ativa marcada como de elaboração (nenhuma, ou só uma inativa) | A tela de Etapas abre | Aparece um aviso de que a marcação está faltando e do que deixa de funcionar; com uma ativa marcada, não aparece (CA-6) | `marcacoesDoCadastro.test.js` |
| M04-09 | Etapa e setor marcados | As telas de Etapas e de Setores abrem | A marcação aparece na lista, no detalhe e no formulário, ao lado das que já existem | `MarcacoesDoCadastroTestes`, `marcacoesDoCadastro.test.js`; conferência na tela |

### As regras usam as marcações (M04b)

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M04-10 | Todos os casos dos marcos anteriores que não renomeiam o cadastro | Os testes rodam com as marcações no cadastro padrão | O resultado de cada um é o mesmo de antes (CA-3) | todos os casos de `Testes/casos` anteriores ao marco, salvo os do registro do design (§4) |
| M04-11 | A Elaboração renomeada para "Programação", e uma tarefa nela, nunca iniciada | O Kanban e o Início abrem | A tarefa aparece como Reservada nos dois (ETP-09, ETP-18) (CA-4) | `Testes/casos/kanban/M01-87.json`, `Testes/casos/kanban/M02-28.json`, `RegrasPelasMarcacoesTestes` |
| M04-12 | A Elaboração renomeada para "Programação"; tarefa elaborada antes por Ana, hoje na Aprovação com Beto | O diálogo de mover para a Programação abre | Ana vem sugerida (ETP-06) (CA-4) | `Testes/casos/kanban/M01-77.json` |
| M04-13 | A Elaboração renomeada para "Programação"; uma tarefa elaborada por Ana antes da mudança e outra, por Caio, depois; as duas testadas e concluídas por Beto | A Comissão e o ranking do Início são gerados | O crédito é de Ana e de Caio, sem a linha "Sem passagem pela elaboração", e com a linha "Reservado" (COM-08, COM-10, COM-22) (CA-4) | `Testes/casos/comissao/M04-13.json`, `Testes/casos/comissao/M03-07.json`, `Testes/casos/comissao/M03-08.json`, `Testes/casos/comissao/M01-35.json` |
| M04-14 | A Elaboração renomeada para "Programação", com uma tarefa hoje na Aprovação | O Kanban, o Histórico de Tarefas e o projeto abrem | "Elaborado por" (ETP-21), "Reservada" e "Início de Elaboração" aparecem como antes da mudança (CA-4) | `RegrasPelasMarcacoesTestes`, `situacaoTarefa.test.js`, `itensDosHistoricos.test.js` |
| M04-15 | Outra etapa, sem a marcação, chamada "Desenvolvimento de testes" | A tarefa passa por ela | A etapa não é tratada como de elaboração: sem Reservado e sem crédito por COM-10 | `Testes/casos/kanban/M04-15.json`, `Testes/casos/comissao/M04-15.json`, `RegrasPelasMarcacoesTestes`, `situacaoTarefa.test.js` |
| M04-16 | O setor Suporte renomeado para "Qualidade" | O seletor de responsável da Aprovação abre, e a tarefa é movida para Beto | Beto e Bia são oferecidos, e o servidor aceita (ETP-07, ETP-19) (CA-5) | `Testes/casos/kanban/M01-80.json`, `Testes/casos/kanban/M02-50.json`, `Testes/casos/kanban/M02-51.json`, `Testes/casos/kanban/M03-37.json`, `Testes/casos/kanban/M03-51.json` |
| M04-17 | Nenhuma etapa marcada como de elaboração | O Kanban e a Comissão são gerados | Nada aparece como Reservado, e o crédito segue COM-11, sem erro (CA-6) | `Testes/casos/kanban/M04-17.json`, `Testes/casos/comissao/M04-17.json` |
| M04-18 | Nenhum setor marcado como de teste, ou o marcado sem ninguém ativo | O diálogo de mover para a Aprovação abre | O diálogo avisa que não há ninguém no setor de teste; mover sem responsável continua possível, e o servidor recusa qualquer responsável (ETP-07) (CA-7) | `Testes/casos/kanban/M04-18.json`, `Testes/casos/kanban/M01-79.json`, `RegrasPelasMarcacoesTestes` |
| M04-19 | A marcação trocada da Elaboração para a Análise; tarefa concluída em novembro, com Caio na Análise e Ana na Elaboração | A Comissão de novembro é gerada de novo | O crédito passa a ser de Caio: vale a etapa marcada hoje, também para os meses passados (decisão P1) | `Testes/casos/comissao/M04-19.json` |

## 3. Fora de escopo

- Mais de uma etapa de elaboração ou mais de um setor de teste ao mesmo tempo.
- O Reservado contar só o início feito na elaboração: issue #25.
- Quem pode alterar os cadastros: continua como hoje.
- Trocar "Suporte" por outro nome nos textos que não falam desta regra.

## 4. Mudanças nas specs de domínio (texto proposto)

- **ETP-22 (nova). Etapa de elaboração.** É a etapa com a marcação "Etapa de Elaboração". Só uma pode tê-la: marcar
  outra desmarca a anterior. Ela não pode ser a etapa final nem a de teste. Sem etapa ativa marcada, a tela de Etapas
  avisa, nada aparece como Reservado e o crédito segue COM-11.
- **ETP-23 (nova). Setor de teste.** É o setor com a marcação "Setor de Teste". Só um pode tê-la. Os colaboradores
  ativos dele são os que podem ser responsáveis na etapa de teste (ETP-07).
- **ETP-07 e ETP-19:** "setor Suporte" vira "setor de teste".
- **COM-10:** sai "vale o nome que a etapa tinha na passagem". Entra "vale a etapa marcada hoje, também para as
  passagens antigas".
- **Glossário e "Dependências do cadastro"** das duas specs: a etapa de elaboração e o setor passam a "marcação, seguro
  contra renomeação".

## 5. Decisões

- **De 30/10/2026 (Daniel):** a marcação do setor entra junto; só pode haver um setor de teste.
- **De 31/12/2026 (Daniel, plano aprovado no chat):** a entrega em spec e dois PRs, o script de banco e a P1.
- **P1. O passado segue a marcação de hoje.** Substitui a decisão P2 do M03 ("vale o nome que a etapa tinha na
  passagem"). Muda o esperado do caso M03-08, em que a etapa só depois passou a se chamar Elaboração: o crédito passa de
  Beto para Ana. O custo é que trocar a marcação muda o crédito de meses já fechados. Daniel confirmou em 31/12/2026,
  depois de ver a alternativa (D1 do design): "Pode mudar o passado".

## 6. Conferência antes de instalar

- **Etapas que já tiveram "elabora" ou "desenvolv" no nome no banco em uso.** Consulta enviada a Daniel em 31/12, sem
  resposta ainda. Não impede o código, mas o resultado é conferido antes de rodar o script: com uma só, nenhum número
  muda; com mais de uma, o crédito das passagens pela que não ficar marcada muda, e Daniel precisa saber quais são.
