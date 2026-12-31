# Início

- **Prefixo das regras:** `DSH`
- **Tela:** Início
- **Última revisão:** 2026-12-31, DSH-01 a DSH-03 (#14)
- **Situação:** parcial. Só estão escritas as regras que já mudaram por aqui; o resto da tela ainda não tem spec.

## Regras

- **DSH-01. Em Atraso: a etapa final não conta.** Uma tarefa que está hoje na etapa final não entra em Em Atraso —
  Execução nem em Em Atraso — Teste, no número e na lista. Se sair da etapa final e continuar acima do previsto, volta
  a aparecer. As outras continuam, inclusive as que estão no Atendimento e as que já saíram da elaboração.
- **DSH-02. Colaboradores sem Tarefas Atribuídas.** Aparece o colaborador ativo que não é responsável por nenhuma
  tarefa em aberto, isto é, fora da etapa final, em projeto ativo e não concluído. É o mesmo universo da Carga por
  Colaborador: quem está em um não está no outro.
- **DSH-03. Ordem das listas de tarefas.** Cada pessoa escolhe entre **Cliente** (a padrão) e **Mais recentes
  primeiro**, e a escolha fica no navegador.
  - Cliente: ordem alfabética do nome mostrado na tela (razão social ou nome fantasia, conforme a configuração); no
    mesmo cliente, o lançamento mais recente primeiro.
  - A ordem vale para todas as listas de tarefas, e o corte no limite de itens a respeita. Em Por Etapa ela vale dentro
    de cada faixa, e as faixas seguem a ordem do fluxo.
  - As listas de atendimentos e de projetos não mudam com ela.

O ranking Tarefas Concluídas por Colaborador é a COM-22, em [comissao.md](comissao.md).

## Perguntas em aberto

Nenhuma.

## Onde está no código

- `Backend/API/DB/DAOs/DashboardDAO.cs`: `ObterTarefasAsync` (DSH-01), `ObterColaboradoresAsync` (DSH-02) e
  `OrdemTarefas` (DSH-03)
- `Frontend/src/app/dashboard/utils/ordemDasListas.js`: as opções do seletor e a escolha guardada (DSH-03)
- Testes: `Backend/API.Testes/ListasDoInicioTestes.cs` e `Frontend/testes/ordemDasListas.test.js`
