# Design — M07: Pausa automática no fim do expediente

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #20.

## 1. Decisões

- **Banco:** nada muda. O horário é `ConfiguracaoSistema.HoraFimAgenda`.
- **Conta do limite:** `Regras/LimiteDaTarefa` (era `LimiteDaSessao`): o limite da sessão ou o primeiro fim de expediente
  depois do início, o que vier antes. No empate, a observação é a do expediente.
- **Rotina:** a do M06, renomeada para `PausaAutomaticaProcessor`. Ela lê o horário do banco a cada minuto, então a mudança
  vale sem reiniciar. O login usa a mesma conta.
- **Mudança do horário:** antes de gravar a configuração, já validada, `MudarFimDoExpedienteAsync` pausa agora as tarefas
  que o horário novo já teria vencido. Se fosse depois, a rotina poderia passar no meio e gravar a hora nova, e o tempo
  trabalhado desde ela se perderia. Se uma dessas pausas falhar, a configuração é gravada mesmo assim, a falha vai para o
  log e a rotina pausa a tarefa com o horário novo.
- **Tela:** só o rótulo e os textos de ajuda da configuração.

## 2. Divisão em PRs

| PR | Entrega | Cenários |
|---|---|---|
| M07a | Spec, regra, rotina, configuração, testes e spec de domínio | M07-01 a M07-06 |
