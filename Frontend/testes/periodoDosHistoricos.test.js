// O período que os Históricos de Tarefas e de Atendimentos mandam ao servidor (issue #56). A função é a mesma da
// Comissão; em UTC, o recorte andava 3 horas (issue #52).
import { afterEach, expect, it, vi } from 'vitest';
import { getHistoricoTarefas } from '@/app/relatorios/projetos-historico/api/historicoTarefas';
import { getHistoricoAtendimentos } from '@/app/relatorios/atendimentos-historico/api/historicoAtendimentos';
import { periodoDoPedido } from '@/utils/periodoRelatorio';

afterEach(() => vi.unstubAllGlobals());

const limitesDoPedido = async (buscar, periodo) => {
  const fetchFalso = vi.fn(async () => new Response('{}'));
  vi.stubGlobal('fetch', fetchFalso);
  await buscar(periodoDoPedido(periodo));
  const { searchParams } = new URL(fetchFalso.mock.calls[0][0]);
  return [searchParams.get('dataInicio'), searchParams.get('dataFim')];
};

it.each([
  ['de Tarefas', getHistoricoTarefas],
  ['de Atendimentos', getHistoricoAtendimentos],
])('COM-02 · M01-118 · o Histórico %s pede do início do primeiro dia ao fim do último, em hora local', async (_nome, buscar) => {
  expect(await limitesDoPedido(buscar, { inicio: '2026-11-01', fim: '2026-11-30' })).toEqual(['2026-11-01T00:00:00', '2026-11-30T23:59:59']);
  // Data em branco, ou com o ano ainda sendo digitado: sem limite daquele lado.
  expect(await limitesDoPedido(buscar, { inicio: '', fim: '0202-11-30' })).toEqual([null, null]);
});
