// A ordem das listas do Início (issue #14). A ordenação em si é do servidor: Backend/API.Testes/ListasDoInicioTestes.cs.
import { expect, it } from 'vitest';
import { ORDENS_DAS_LISTAS, ordemDasListas } from '@/app/dashboard/utils/ordemDasListas';

it('DSH-03 · M01-122 · o seletor tem Cliente e Mais recentes, e o "etapa" guardado de antes vira Cliente', () => {
  expect(ORDENS_DAS_LISTAS.map((o) => o.label)).toEqual(['Cliente', 'Mais recentes primeiro']);
  expect(['etapa', 'cliente', 'recentes', ''].map(ordemDasListas)).toEqual(['cliente', 'cliente', 'recentes', 'cliente']);
});
