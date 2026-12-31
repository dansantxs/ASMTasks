# Relatórios de histórico

- **Prefixo das regras:** `HIS`
- **Telas:** Relatórios › Histórico de Tarefas; Relatórios › Histórico de Atendimentos
- **Última revisão:** 2026-12-31, HIS-01 e HIS-02 (#14)
- **Situação:** parcial. Só estão escritas as regras que já mudaram por aqui. O que os Históricos dividem com a
  Comissão está em [comissao.md](comissao.md).

## Regras

- **HIS-01. Histórico de Tarefas: a etapa do filtro é a de hoje.** Com uma etapa escolhida, entram só as tarefas que
  estão nela agora, com o que aconteceu em qualquer etapa: na Detalhada, os eventos do período; na Agrupada, a tarefa
  inteira até o fim do período (COM-02). A que já passou pela etapa, a que ainda não chegou e a que está no Atendimento
  não aparecem. O período continua valendo: a tarefa sem nenhum evento
  nele não aparece, mesmo que esteja na etapa.
- **HIS-02. Histórico de Tarefas: filtro Colaborador.** Lista os colaboradores ativos em ordem alfabética, sem
  diferenciar maiúsculas e acentos, com "Todos" no topo.

## Perguntas em aberto

Nenhuma.

## Onde está no código

- `Backend/API/DB/DAOs/ProjetosDAO.cs`, `ObterRelatorioHistoricoAsync` (HIS-01)
- `Frontend/src/app/relatorios/projetos-historico/`: `page.js` e `colaboradoresDoFiltro.js` (HIS-02)
- Testes: `Backend/API.Testes/CasosDosHistoricosTestes.cs` e `Frontend/testes/colaboradoresDoFiltro.test.js`
