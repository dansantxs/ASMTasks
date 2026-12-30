// O responsável no cartão do Kanban (issue #71).
import { expect, it } from 'vitest';
import { textoDoResponsavel } from '@/app/projetos/kanban/utils/textoDoResponsavel';

it('ETP-21 · M01-114 · só na etapa de teste o responsável aparece como quem está testando', () => {
  const comCaio = { colaboradorResponsavelNome: 'Caio' };
  expect(textoDoResponsavel(comCaio, true)).toBe('Testando: Caio');
  expect(textoDoResponsavel(comCaio, false)).toBe('Caio');
  expect(textoDoResponsavel({ colaboradorResponsavelNome: null }, true)).toBe('Sem responsável');
});
