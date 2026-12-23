# ADR 0001: Fábrica agêntica para conduzir as mudanças

- **Status:** Aceito
- **Data:** 2026-12-23
- **Decisor:** Daniel

## Contexto

Desde a 1.13.0 o projeto segue um fluxo de specs (`specs/mudancas/`, spec → plano → código),
conduzido à mão em sessões do Claude Code. O fluxo funciona, mas depende de cada sessão lembrar
das regras, e várias sessões paralelas deixaram trabalho espalhado em branches.

## Decisão

Adotar o plugin da fábrica agêntica (`fabrica`), com o orquestrador `/fabrica:marco`, subagentes
por papel e os portões G1 a G4 decididos pelo Daniel.

- Marcos novos em `specs/marcos/`, no formato da fábrica (spec com cenários `<marco>-NN`, design
  com decisões D). `specs/mudancas/` fica como histórico.
- `specs/dominio/` continua sendo a fonte da verdade e faz o papel de requisitos.
- O backlog passa a ser o GitHub Issues, com os rótulos da fábrica e o `banco`.

## Consequências

- Cada marco passa por spec e design aprovados no mesmo PR antes do código.
- Sem testes automatizados, as garantias do testador ficam limitadas à verificação manual até
  existir um projeto de testes (issue #28).
- Na nuvem, os comandos que usam `gh issue`/`gh pr` precisam do `gh api` (ver `specs/processo.md`).
