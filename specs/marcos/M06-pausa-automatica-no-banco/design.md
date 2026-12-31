# Design — M06: Pausa automática no limite da sessão, guardada no banco

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #22.

## 1. Decisões

- **Banco:** `Usuario.SessaoExpiraEm`, `datetime NULL`, em hora local como `ProjetoTarefa.DataHoraInicio`. Script
  `migration_M06.sql`, sem preencher nada: quem já estava com a sessão aberta cai no limite a partir do início (M06-05).
- **Conta do limite:** `Regras/LimiteDaSessao`, sem banco. A rotina lê do banco todas as tarefas em andamento, que são no
  máximo uma por pessoa (ETP-14), e compara.
- **Rotina:** `SessaoExpiradaProcessor`, a cada minuto. Cada tarefa é gravada por si: a falha de uma não impede as outras, e
  ela continua em andamento para a próxima tentativa. `SessaoAtivaTracker` (a lista em memória) sai.
- **Pausa condicionada ao início lido:** quem pausou e reiniciou entre a leitura e a gravação não é pausado.
- **Login:** `RenovarSessaoAsync` pausa o que venceu e depois grava o novo fim. Se algo falhar, registra no log, mantém o
  limite antigo e deixa entrar. Por isso o login também funciona se o script ainda não tiver rodado.
- **Telas:** não mudam. A pausa já aparece no histórico com a observação.

## 2. Divisão em PRs

| PR | Entrega | Cenários |
|---|---|---|
| M06a | Spec, script, regra, rotina, login, testes e spec de domínio | M06-01 a M06-08 |

## 3. Ordem de instalação

`migration_M06.sql` antes do servidor. A versão anterior funciona com a coluna criada. Sem a coluna, o servidor novo sobe e
aceita login, mas a pausa automática não funciona, e o erro aparece no log a cada minuto.
