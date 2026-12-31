// Cadastro de etapas: o formato da tela e o da API, e as regras das marcações (ETP-02, ETP-22).

export const etapaDaApi = (e) => ({
  id: e.id,
  name: e.nome,
  description: e.descricao,
  active: e.ativo,
  hasActiveTasks: e.possuiTarefasAtivas ?? false,
  isFinalStage: e.ehEtapaFinal ?? false,
  isTestStage: e.ehEtapaTeste ?? false,
  isElaborationStage: e.ehEtapaElaboracao ?? false,
});

export const etapaParaApi = (etapa) => ({
  nome: etapa.name,
  descricao: etapa.description,
  ehEtapaFinal: etapa.isFinalStage ?? false,
  ehEtapaTeste: etapa.isTestStage ?? false,
  ehEtapaElaboracao: etapa.isElaborationStage ?? false,
});

/** ETP-22: a etapa de elaboração não pode ser a final nem a de teste. Mesma recusa do servidor. */
export function conflitoDeMarcacoes({ isElaborationStage, isFinalStage, isTestStage }) {
  if (!isElaborationStage) return null;
  if (isFinalStage) return 'A etapa de elaboração não pode ser também a etapa final.';
  if (isTestStage) return 'A etapa de elaboração não pode ser também a etapa de teste.';
  return null;
}

/** ETP-22: sem etapa ativa marcada, o que depende da elaboração para de funcionar. */
export const faltaEtapaDeElaboracao = (etapas) => !etapas.some((e) => e.active && e.isElaborationStage);
