# Spec — M08: Aviso da pausa automática

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 31/12/2026 |
| **Requisitos** | ETP-26, nova ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); ETP-24 e ETP-25 não mudam |
| **ADRs** | 0001, 0002, 0003 |
| **Issue** | #30 |
| **Design** | [design.md](design.md) |

## 1. Objetivo

Quem continua trabalhando depois do expediente sabe que a tarefa vai ser pausada, e que precisa iniciá-la de novo.

## 2. Cenários de aceite

**Ana** tem uma tarefa em andamento desde as 14:00; o expediente acaba às 18:00.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M08-01 | A tarefa de Ana, com o expediente acabando antes ou depois da sessão | A tela consulta a tarefa em andamento | O servidor devolve a hora e o motivo da próxima pausa, os mesmos com que a rotina a grava | `PausaAutomaticaTestes` |
| M08-02 | A tarefa de Ana | Faltam 10 minutos ou menos para a pausa | O aviso aparece, também se ela iniciou a tarefa dentro desses 10 minutos. Antes deles, ou depois da pausa, não | `avisoDePausa.test.js` |
| M08-03 | A próxima pausa é a do expediente, ou a da sessão | O aviso aparece | Ele diz a hora, o motivo e como continuar | `avisoDePausa.test.js` |
| M08-04 | O aviso já apareceu | A página é recarregada, ou há outra aba | Ele não se repete. Outro início ou outro horário avisa de novo | `avisoDePausa.test.js` |
| M08-05 | A tarefa saiu de andamento | A tela percebe | Se foi a pausa do fim do expediente, aparece "Tarefa pausada às 18:00", com a hora gravada. Pausa manual ou da sessão não avisa | `avisoDePausa.test.js` |

## 3. Fora de escopo

- Lista do sininho, que só aceita avisos de atendimento, e opção para mudar os 10 minutos.
- Avisar quem não está com o sistema aberto.

## 4. Mudanças nas specs de domínio

- **ETP-26 (nova). Aviso da pausa automática.**

## 5. Decisões

- **De 31/12/2026 (Daniel, plano aprovado no chat: "Sim"):** o aviso vale também para o fim da sessão; há um segundo aviso
  quando a pausa do expediente acontece; a entrega em um PR só, em que a aprovação do plano vale como a da spec (G2).
