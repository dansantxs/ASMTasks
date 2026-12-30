// O período que a agenda de Atendimentos pede ao servidor (issue #55). Roda em America/Sao_Paulo (vitest.config).
import { expect, it } from 'vitest';
import { inicioDaSemana, periodoDaSemana } from '@/app/atendimentos/utils/semana';

it('M01-111 · a agenda pede a semana de segunda 00:00 a domingo 23:59:59, em hora local e sem fuso', () => {
  const semana = { dataInicio: '2026-11-09T00:00:00', dataFim: '2026-11-15T23:59:59' };
  // Segunda à 01:00, quarta à tarde e domingo no fim da noite são da mesma semana.
  for (const dia of ['2026-11-09T01:00:00', '2026-11-11T15:00:00', '2026-11-15T23:30:00']) {
    expect(periodoDaSemana(inicioDaSemana(new Date(dia)))).toEqual(semana);
  }
});

it('M01-111 · a semana que vira o ano também sai em hora local', () => {
  expect(periodoDaSemana(inicioDaSemana(new Date('2027-01-01T10:00:00')))).toEqual({
    dataInicio: '2026-12-28T00:00:00',
    dataFim: '2027-01-03T23:59:59',
  });
});
