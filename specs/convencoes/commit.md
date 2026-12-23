# Convenções de commit

Mensagem em português, no formato `<tipo>: <resumo>`, com o resumo no imperativo ou descritivo,
em minúsculas, sem ponto final.

| Tipo | Uso |
|---|---|
| `feat` | Funcionalidade nova ou mudança de comportamento |
| `fix` | Correção de comportamento errado |
| `docs` | Specs, ADRs, convenções, guias |
| `chore` | Versão, changelog, configuração, dependências |
| `refactor` | Mudança de código sem mudar comportamento |
| `test` | Testes |

- O corpo explica o porquê e cita o marco e os cenários (`M01-03`) ou o ID da regra (`ETP-07`).
- Commits agrupados por camada quando o PR mexe em várias: banco, backend, frontend, docs.
- Exemplos do histórico: `feat: Kanban move várias tarefas de uma vez`,
  `fix: Atendimentos mostram o cliente conforme a configuração`, `chore: versão 1.14.0`.
