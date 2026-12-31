// Opções do seletor de responsável no Kanban (mover tarefa e trocar responsável).

const SEM_RESPONSAVEL = { value: '', label: 'Sem responsável' };

const rotulo = (col) => `${col.nome}${col.cargoNome ? ` — ${col.cargoNome}` : ''}`;
const opcao = (col, prefixo = '') => ({ value: String(col.id), label: `${prefixo}${rotulo(col)}` });

// Colaboradores que os seletores de responsável do Kanban oferecem: só os ativos, por nome
// (ETP-07: "sem ninguém ativo no setor, o diálogo avisa"). O cadastro devolve também os inativos.
export const colaboradoresAtivos = (colaboradores) =>
  colaboradores
    .filter((c) => c.ativo !== false)
    .sort((a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }));

// ETP-07: a etapa de teste só aceita o setor de teste, o que tem a marcação no cadastro (ETP-23).
export const colaboradoresDoSetorDeTeste = (colaboradores) => colaboradores.filter((col) => !!col.ehSetorTeste);

export function montarOpcoesDoSetorDeTeste(colaboradores) {
  return [SEM_RESPONSAVEL, ...colaboradoresDoSetorDeTeste(colaboradores).map((col) => opcao(col))];
}

export function montarOpcoesColaboradores(colaboradores, setorId, mostrarTodosSetores) {
  if (!setorId) {
    return [SEM_RESPONSAVEL, ...colaboradores.map((col) => opcao(col))];
  }

  const doSetor = colaboradores.filter((c) => c.setorId === setorId);
  if (!mostrarTodosSetores) {
    return [SEM_RESPONSAVEL, ...doSetor.map((col) => opcao(col))];
  }

  const outros = colaboradores.filter((c) => c.setorId !== setorId);
  return [
    SEM_RESPONSAVEL,
    ...doSetor.map((col) => opcao(col, 'Setor da tarefa · ')),
    ...outros.map((col) => opcao(col, 'Outros setores · ')),
  ];
}
