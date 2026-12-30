// O que os casos do Kanban não alcançam nas regras do diálogo de mover: neles o cadastro sempre chega.
import { expect, it } from 'vitest';
import { responsavelSugerido } from '@/app/projetos/kanban/utils/regrasMover';

it('ETP-06 · M01-108 · sem o cadastro de colaboradores carregado, a sugestão continua sendo o responsável atual', () => {
  const tarefa = { colaboradorResponsavelId: 7, setorId: 1 };
  const concluido = { id: 4, nome: 'Concluído' };
  expect(responsavelSugerido(tarefa, concluido, []).colaboradorId).toBe(7);
  expect(responsavelSugerido(tarefa, concluido, [{ id: 8, setorId: 1 }]).colaboradorId).toBeNull();
});
