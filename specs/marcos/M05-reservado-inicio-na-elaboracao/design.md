# Design — M05: Reservado conta só o início feito na elaboração

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #25.

## 1. Decisões

- **Onde fica a regra:** em `TarefaSql.EhInicioDaElaboracao`, que olha a etapa gravada no evento `I` contra a marcada no
  cadastro (ETP-22). `ElaboracaoJaIniciada` (Kanban, Início, Projetos) e a nova `ElaboracaoIniciadaAte` (Histórico e
  Comissão) partem dela. Antes, a condição estava escrita em cinco lugares.
- **"Elaborado por" (ETP-21):** a consulta usa a mesma função num `CROSS APPLY`, porque o SQL Server não aceita
  subconsulta dentro de `MAX(...) OVER`.
- **Sem script de banco e sem mudança nas telas:** o evento já grava a etapa (ETP-11), e a tela só lê
  `elaboracaoJaIniciada` e `elaboracaoJaIniciadaNoEvento`.

## 2. Divisão em PRs

| PR | Entrega | Cenários |
|---|---|---|
| M05a | Spec, regra no servidor, testes e specs de domínio | M05-01 a M05-06 |

## 3. Riscos

- Quem olha a Comissão de um mês passado pode ver uma linha "Reservado" que não existia. O crédito e os tempos são os
  mesmos.
