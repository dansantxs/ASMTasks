# Spec — M05: Reservado conta só o início feito na elaboração

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 31/12/2026 |
| **Requisitos** | ETP-09 ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); COM-08 ([comissao.md](../../dominio/comissao.md)) |
| **ADRs** | 0001, 0002, 0003 |
| **Issue** | #25 |
| **Design** | [design.md](design.md) |

**Origem.** Spec antiga [reservado-so-inicio-na-elaboracao](../../mudancas/2026-10-30-reservado-so-inicio-na-elaboracao/spec.md),
rascunho de 30/10/2026. Os critérios CA-1 a CA-5 dela estão aqui.

## 1. Objetivo

A tarefa iniciada só na Análise deixa de contar como elaborada: ao chegar na elaboração, ela aparece como Reservada até
alguém iniciá-la ali.

## 2. Cenários de aceite

Personagens e etapas dos casos de teste, como no M04: **Ana** e **Caio** (Desenvolvimento), **Beto** (setor de teste);
**Análise**, **Elaboração**, **Aprovação** (teste) e **Concluído** (final).

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M05-01 | Tarefa iniciada e pausada na Análise, movida para a Elaboração e não iniciada nela | O Kanban abre | Ela aparece como Reservada (CA-1) | `Testes/casos/kanban/M05-01.json` |
| M05-02 | A mesma tarefa, e outra que foi iniciada também na Elaboração | O Início e a tela de Projetos abrem | Só a primeira é Reservada (CA-1, CA-2) | `ReservadoPeloInicioNaElaboracaoTestes` |
| M05-03 | Tarefa que passou pela Elaboração sem início, foi iniciada na Aprovação e voltou | O Kanban abre | Ela aparece como Reservada. A que foi iniciada na Elaboração não volta a ser (M01-86) (CA-3) | `Testes/casos/kanban/M05-03.json`, `Testes/casos/kanban/M01-86.json` |
| M05-04 | Tarefa na Elaboração com um início sem etapa gravada | O Kanban abre | O início conta, e ela não é Reservada | `Testes/casos/kanban/M05-04.json` |
| M05-05 | Tarefa iniciada por 1h na Análise e, no dia seguinte, por 6h na Elaboração, concluída em novembro | A Comissão de novembro é gerada | Há uma linha "Reservado" da entrada na Elaboração ao início nela. O crédito é de Ana e o realizado, 7h, como antes (CA-2, CA-5) | `Testes/casos/comissao/M05-05.json` |
| M05-06 | As tarefas de M05-02, com Caio responsável na Elaboração | O Histórico de Tarefas abre, sem filtro e filtrado por Caio | A entrada na Elaboração é "Reservada", de Caio, nas duas tarefas (CA-1) | `ReservadoPeloInicioNaElaboracaoTestes` |

## 3. Fora de escopo

- Impedir o início fora da elaboração (ETP-11 não muda).
- Os tempos (COM-09) e o crédito (COM-10, COM-11).

## 4. Mudanças nas specs de domínio

- **ETP-09:** "nunca foi iniciada" vira "nunca foi iniciada nessa etapa".
- **COM-08:** "primeiro início" vira "primeiro início feito nela".

## 5. Decisões

- **De 30/10/2026 (Daniel):** o início em outra etapa não conta para o Reservado.
- **De 31/12/2026 (Daniel, plano aprovado no chat: "Aprovo o plano da 25"):** a entrega em um PR só, com spec e código; a
  aprovação do plano vale como a da spec (G2). O início antigo sem etapa gravada continua contando, para nenhuma tarefa
  voltar a Reservada por falta de dado. Vale também para meses passados: a linha "Reservado" aparece neles, sem mudar o
  crédito.
