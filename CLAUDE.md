# ASMTasks

Sistema de gestão de projetos, tarefas (Kanban por etapas) e atendimentos, com relatórios de
histórico e de comissão.

- **Backend:** ASP.NET (.NET 9), ADO.NET puro com DAOs — `Backend/API` (Controllers → regras em
  `Regras/` e DAOs em `DB/DAOs`, DTOs, Models). Scripts SQL em `Backend/Database` (`schema.sql` + `migration_*.sql`).
- **Frontend:** Next.js (App Router) + React Query — `Frontend/src/app/<tela>/` com `api/` por tela.
- **Build (é o que o CI roda):** `dotnet build Backend/ASMTasks-Backend.sln` e, em `Frontend/`,
  `npm run build`. Testes (o CI roda os mesmos): `dotnet test Backend/ASMTasks-Backend.sln` e,
  em `Frontend/`, `npm test`. Os testes de banco precisam do Docker; ver
  [GUIA-POWERSHELL.md](GUIA-POWERSHELL.md), seção 8, e `specs/processo.md`, seção Testes.
- Comandos de ambiente (setup, containers, deploy, backup): [GUIA-POWERSHELL.md](GUIA-POWERSHELL.md).

## Fluxo: fábrica agêntica

Desde 2026-12-23 as mudanças são conduzidas pela fábrica agêntica (plugin `fabrica`):
configuração em [.claude/fabrica.json](.claude/fabrica.json), o que é próprio do projeto em
[specs/processo.md](specs/processo.md) e a decisão em [specs/adr/0001](specs/adr/0001-fabrica-agentica.md).
Resumo do que é obrigatório:

1. **Antes de mexer em regra de negócio**, leia a spec de domínio da área em `specs/dominio/`.
   Ela é a fonte da verdade do comportamento; se o código divergir dela, aponte a divergência
   em vez de "corrigir" em silêncio para um dos lados.
2. **O backlog são as GitHub Issues.** Trabalho que pede spec tem o rótulo `marco` e passa pelo
   `/fabrica:marco`: spec e design em `specs/marcos/<marco>-<nome>/`, aprovados no mesmo PR (G2),
   e só depois o código. Ajuste pequeno sem spec tem o rótulo `melhoria`; ajuste puramente visual
   ou de texto não precisa de spec.
3. **Ao concluir um marco**, incorpore as regras novas ou alteradas na spec de domínio
   correspondente (no mesmo branch).
4. Regras têm ID (`COM-03`, por exemplo). Cite o ID em comentários de código e, quando houver
   testes, no nome do teste.
5. `specs/mudancas/` é o fluxo antigo (spec → plano), mantido como histórico. Só os ajustes no
   Início e no Histórico (issue #14) terminam por ele.

## Convenções de trabalho

- Uma branch por tarefa, sempre criada a partir da `main` (nunca de uma branch de versão).
- A mudança de versão (`Frontend/src/versao.js`: `VERSAO_ATUAL` + `CHANGELOG`) vai numa branch
  própria, por último. Siga a regra de versionamento escrita no topo do arquivo.
- Não fazer merge nem push sem pedido explícito.
- Texto de interface, comentários, specs e mensagens de commit em português.

## Pontos frágeis conhecidos

Algumas regras reconhecem etapas e setores pelo **nome**, não por flag do cadastro. Renomear
o cadastro quebra essas regras sem nenhum erro aparente. Detalhes em `specs/dominio/comissao.md`
(seção "Dependências do cadastro").
