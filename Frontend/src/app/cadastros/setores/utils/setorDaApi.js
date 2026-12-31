// Cadastro de setores: o formato da tela e o da API, com a marcação "Setor de Teste" (ETP-23).

export const setorDaApi = (s) => ({
  id: s.id,
  name: s.nome,
  description: s.descricao,
  active: s.ativo,
  isTestSector: s.ehSetorTeste ?? false,
  hasActiveEmployees: s.possuiFuncionariosAtivos,
  hasActiveTasks: s.possuiTarefasAtivas ?? false,
});

export const setorParaApi = (setor) => ({
  nome: setor.name,
  descricao: setor.description,
  ehSetorTeste: setor.isTestSector ?? false,
});
