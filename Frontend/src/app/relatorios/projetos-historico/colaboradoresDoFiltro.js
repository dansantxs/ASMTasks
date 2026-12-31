/** HIS-02: os colaboradores do filtro, só os ativos, em ordem alfabética sem diferenciar maiúsculas e acentos. */
export const colaboradoresDoFiltro = (colaboradores) =>
  colaboradores
    .filter((c) => c.ativo !== false)
    .sort((a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }));
