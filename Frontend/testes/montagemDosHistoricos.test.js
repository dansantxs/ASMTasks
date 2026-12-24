// montarItensAgrupados continua sendo usada pelos Históricos até o M03f. O nome do cliente e o Reservado eram
// conferidos pelos casos da Comissão, que passaram para o servidor no M03d; aqui ficam os que os casos dos
// Históricos (M01-103, M01-104) não alcançam.
import { describe, expect, it } from 'vitest';
import { montarItensAgrupados } from '@/app/relatorios/useItensAgrupados';
import { montarCadastro } from './casos/montador';
import { expandirRecorte, montarEntradasDoRelatorio } from './casos/montadorDoRelatorio';

function montar(dado, { exibicaoNomeCliente = 'razaoSocial', servidor = {} } = {}) {
  const cadastro = montarCadastro(dado);
  const entradas = montarEntradasDoRelatorio(cadastro, expandirRecorte(cadastro.efetivo, servidor));
  return montarItensAgrupados({ ...entradas, exibicaoNomeCliente, somenteConcluidas: false }).grupos;
}

const evento = (tipo, colaborador, etapa, dataHora) => ({ tipo, colaborador, etapa, dataHora });

describe('montagem dos Históricos', () => {
  it('COM-07 · M03-05 · o nome do cliente segue a configuração, na tarefa e no atendimento', () => {
    const dado = {
      clientes: { cliente: { nome: 'Razão Ltda', nomeFantasia: 'Fantasia' } },
      tarefas: {
        t1: { historico: [evento('A', 'ana', null, '2026-11-01T09:00:00'), evento('E', null, 'elaboracao', '2026-11-01T09:00:00')] },
      },
      atendimentos: {
        a1: {
          inicio: '2026-11-10T09:00:00', status: 'R', concluidoPor: 'ana',
          historico: [{ tipo: 'C', colaborador: 'ana', dataHora: '2026-11-10T10:00:00' }],
        },
      },
    };
    const clientes = (exibicaoNomeCliente) => montar(dado, { exibicaoNomeCliente }).map((g) => g.clienteNome);

    expect(clientes('razaoSocial')).toEqual(['Razão Ltda', 'Razão Ltda']);
    expect(clientes('nomeFantasia')).toEqual(['Fantasia', 'Fantasia']);
  });

  it('COM-08 · M03-05 · a volta à elaboração já iniciada não vira Reservado', () => {
    const dado = {
      tarefas: {
        t1: {
          historico: [
            evento('A', 'ana', null, '2026-11-01T09:00:00'),
            evento('E', null, 'elaboracao', '2026-11-01T09:00:00'),
            evento('I', 'ana', null, '2026-11-02T09:00:00'),
          ],
        },
      },
    };
    const etapas = (desde) =>
      montar(dado, { servidor: { tarefas: { t1: { elaboracaoIniciadaDesde: desde } } } })[0].itens.map((l) => l.etapaNome);

    expect(etapas(2)).toEqual(['Atendimento', 'Reservado', 'Elaboração']);
    expect(etapas(1)).toEqual(['Atendimento', 'Elaboração']);
  });
});
