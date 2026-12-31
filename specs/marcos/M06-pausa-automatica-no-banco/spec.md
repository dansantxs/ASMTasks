# Spec — M06: Pausa automática no limite da sessão, guardada no banco

O **quê** o marco entrega. O **como** fica em [design.md](design.md). Processo: skill `fabrica:processo`, §3.2.

| | |
|---|---|
| **Status** | Concluída |
| **Data** | 31/12/2026 |
| **Requisitos** | ETP-24, nova ([etapas-e-fluxo.md](../../dominio/etapas-e-fluxo.md)); ETP-12 e COM-09 não mudam |
| **ADRs** | 0001, 0002, 0003 |
| **Issue** | #22 |
| **Design** | [design.md](design.md) |

**Origem.** Spec antiga [pausa-automatica-sessao](../../mudancas/2026-12-02-pausa-automatica-sessao/spec.md), aprovada por
Daniel em 02/12/2026. Os critérios CA-1 a CA-6 e as três decisões dela estão aqui.

## 1. Objetivo

Nenhuma tarefa fica em andamento além do limite da sessão, mesmo que a API tenha reiniciado ou ficado fora do ar, e o
tempo apurado termina no limite. Antes, o fim de cada sessão ficava só na memória da API, e uma tarefa chegou a rodar 14h.

## 2. Cenários de aceite

**Ana** e **Caio** são responsáveis por uma tarefa cada; **Adm** é administrador. A sessão dura 12h.

| Id | Dado | Quando | Então | Teste |
|---|---|---|---|---|
| M06-01 | Tarefa de Ana iniciada ontem às 17:00, com sessão até as 20:00, e a API fora do ar até hoje às 07:00 | A rotina roda pela primeira vez | A tarefa é pausada com a hora de ontem às 20:00, em nome de Ana, com "Pausada automaticamente: sessão expirada." (CA-1, CA-2, CA-3) | `PausaAutomaticaTestes` |
| M06-02 | Tarefa antes do limite, e outra já pausada | A rotina roda | Nenhuma das duas é tocada (CA-5) | `PausaAutomaticaTestes` |
| M06-03 | A tarefa de M06-01, ainda em andamento | Ana entra de manhã, antes de a rotina rodar | A tarefa é pausada com a hora de ontem às 20:00, e só depois o limite é renovado | `PausaAutomaticaTestes` |
| M06-04 | Tarefa em andamento dentro do limite | Ana entra de novo e depois sai do sistema | O novo login renova o limite. Sair não pausa: a tarefa segue até o limite e é pausada nele | `PausaAutomaticaTestes` |
| M06-05 | Ana nunca entrou, ou a sessão dela terminou antes | Adm inicia a tarefa dela | O limite é 12h a partir do início | `PausaAutomaticaTestes` |
| M06-06 | O banco recusa a gravação da pausa de uma tarefa | A rotina roda, e Ana entra | As outras tarefas são pausadas, o login funciona, e a rotina seguinte pausa a que faltou com a hora do limite original (CA-4) | `PausaAutomaticaTestes` |
| M06-07 | `Jwt:ExpirationMinutes` em 240 | O limite é calculado | Ele é de 4h (CA-6) | `MigracaoM06Testes` |
| M06-08 | Banco da versão anterior | O script roda, uma ou duas vezes | A coluna existe, nada se perde e a versão anterior continua gravando | `PausaAutomaticaTestes`, `MigracaoM06Testes` |

## 3. Fora de escopo

- Corrigir os registros antigos que ficaram com tempo a mais.
- Pausar no fim do expediente (#20) e avisar antes (#30).

## 4. Mudanças nas specs de domínio

- **ETP-24 (nova). Pausa automática no limite da sessão.**

## 5. Decisões

- **De 02/12/2026 (Daniel):** o limite conta a partir do login; sair do sistema não pausa; um novo login renova.
- **De 31/12/2026 (Daniel, plano aprovado no chat: "Aprovo o plano da 22"):** o login pausa o que venceu antes de renovar;
  sem sessão válida do responsável, o limite conta a partir do início da tarefa; a entrega em um PR só, em que a aprovação
  do plano vale como a da spec (G2).
