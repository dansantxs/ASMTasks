# Spec — M07: Pausa automática no fim do expediente

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 31/12/2026 |
| **Requisitos** | ETP-25, nova ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); ETP-12, ETP-24 e COM-09 não mudam |
| **ADRs** | 0001, 0002, 0003 |
| **Issue** | #20 |
| **Design** | [design.md](design.md) |

**Origem.** Spec antiga [pausa-fim-expediente](../../mudancas/2026-12-02-pausa-fim-expediente/spec.md), aprovada por Daniel
em 02/12/2026. Os critérios CA-1 a CA-7 estão aqui; o CA-5 mudou (seção 5).

## 1. Objetivo

Quem esquece de pausar a tarefa no fim do dia não acumula mais horas até a sessão expirar: no fim do expediente, tudo o que
está em andamento é pausado com esse horário.

## 2. Cenários de aceite

**Ana** e **Caio** são responsáveis por uma tarefa cada; o expediente acaba às 18:00.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M07-01 | Tarefas de Ana (Elaboração) e de Caio (Análise) iniciadas ontem às 17:00, e a API fora do ar das 17:54 até hoje às 07:00 | A rotina roda | As duas são pausadas com a hora de ontem às 18:00, em nome do responsável, com "Pausada automaticamente: fim do expediente.". Sem configuração gravada, vale o padrão, 18:00 (CA-1, CA-2, CA-3, CA-6) | `PausaAutomaticaTestes` |
| M07-02 | Tarefa iniciada às 18:30, com sessão até as 20:00 | A rotina roda | Ela não é pausada às 18:00, e sim às 20:00, pela sessão (CA-4) | `PausaAutomaticaTestes` |
| M07-03 | A tarefa de Ana de M07-01, ainda em andamento | Ana entra, antes de a rotina rodar | A tarefa é pausada com a hora de ontem às 18:00, e só depois a sessão é renovada | `PausaAutomaticaTestes` |
| M07-04 | Início em dia útil, sábado ou domingo, e sessão que acaba antes ou depois do expediente | O limite é calculado | Vale o que vier primeiro, todos os dias. Iniciada às 18:00 ou depois, o fim de expediente é o do dia seguinte | `LimiteDaTarefaTestes` |
| M07-05 | Tarefa em andamento, e um novo horário que já passou hoje | A configuração é salva | A tarefa é pausada na hora de salvar. A que já tinha vencido pelo limite anterior fica com a hora dele. Se a configuração for recusada, ninguém é pausado | `PausaAutomaticaTestes` |
| M07-06 | Tarefa em andamento, e um novo horário que ainda não passou | A configuração é salva | O novo horário vale no mesmo dia, sem reiniciar o sistema | `PausaAutomaticaTestes` |

A falha ao gravar (CA-7) é a mesma da pausa pela sessão: M06-06.

## 3. Fora de escopo

- Avisar minutos antes (#30).
- Retomar a tarefa no dia seguinte, expediente por colaborador ou setor, feriados e opção de desligar.

## 4. Mudanças nas specs de domínio

- **ETP-25 (nova). Pausa automática no fim do expediente.**

## 5. Decisões

- **De 02/12/2026 (Daniel):** vale o "Fim da agenda" da configuração, com o rótulo novo na tela; todos os dias; sem opção de
  desligar.
- **De 31/12/2026 (Daniel, plano aprovado no chat: "Aprovo o plano da 20"):** a mudança do horário vale na hora, e não a
  partir do dia seguinte, como dizia o CA-5; a entrega em um PR só, em que a aprovação do plano vale como a da spec (G2).
