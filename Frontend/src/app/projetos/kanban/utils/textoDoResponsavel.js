/**
 * ETP-21: o responsável no cartão do Kanban. Na etapa de teste ele vem com "Testando:", para não ser lido como quem
 * fez a tarefa.
 */
export function textoDoResponsavel(tarefa, ehEtapaTeste) {
  const nome = tarefa.colaboradorResponsavelNome;
  if (!nome) return 'Sem responsável';
  return ehEtapaTeste ? `Testando: ${nome}` : nome;
}
