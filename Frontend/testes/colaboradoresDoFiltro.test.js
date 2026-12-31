// O filtro Colaborador do Histórico de Tarefas (issue #14).
import { expect, it } from 'vitest';
import { colaboradoresDoFiltro } from '@/app/relatorios/projetos-historico/colaboradoresDoFiltro';

it('HIS-02 · M01-124 · o filtro lista os ativos em ordem alfabética, sem diferenciar maiúsculas e acentos', () => {
  const nomes = ['Daniel', 'anderson', 'Álvaro', 'Alan'].map((nome) => ({ nome }));
  expect(colaboradoresDoFiltro([...nomes, { nome: 'Abel', ativo: false }]).map((c) => c.nome)).toEqual(['Alan', 'Álvaro', 'anderson', 'Daniel']);
});
