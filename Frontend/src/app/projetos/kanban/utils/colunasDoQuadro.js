// Colunas do quadro do Kanban: a ordem das etapas e as tarefas de cada coluna. Funções puras,
// chamadas pelo QuadroKanban, pelo resumo (resumoKanban.js, ETP-18) e pelo executor dos casos
// (Frontend/testes/casos/executor.js), para o resumo ter a ordem do quadro por construção
// (design do M02, D3 (a)). Extraídas do QuadroKanban sem mudar comportamento.

/**
 * ETP-01: as etapas que viram coluna no quadro, depois do Atendimento: só as ativas, pela `ordem`
 * do cadastro, com a etapa final sempre por último.
 */
export function etapasDoQuadro(etapas) {
  return [...(etapas ?? []).filter((e) => e.ativo)].sort((a, b) => {
    if (a.ehEtapaFinal !== b.ehEtapaFinal) return a.ehEtapaFinal ? 1 : -1;
    return a.ordem - b.ordem;
  });
}

/**
 * As tarefas de cada coluna, pelo `etapaId` (Atendimento = null), na ordem em que chegam, sem a
 * ordenação dos cartões. Devolve um Map com uma entrada só para as colunas que têm tarefa; a tarefa
 * de uma etapa que não virou coluna (inativa, por exemplo) fica de fora, como no quadro, que não a
 * mostra.
 */
export function tarefasPorColuna(tarefas, colunas) {
  const ids = new Set((colunas ?? []).map((c) => c.id ?? null));
  const mapa = new Map();
  for (const tarefa of tarefas ?? []) {
    const chave = tarefa.etapaId ?? null;
    if (!ids.has(chave)) continue;
    const lista = mapa.get(chave);
    if (lista) lista.push(tarefa);
    else mapa.set(chave, [tarefa]);
  }
  return mapa;
}
