// M03-04: o que os dois Históricos fazem na tela com os itens montados pelo servidor (a montagem é conferida no
// backend, ItensDosHistoricosTestes e CasosDosHistoricosTestes), e o que pedem à API.
import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  atendimentosDaVisaoAgrupada,
  cabecalhoDaTarefa,
  cabecalhoDoAtendimento,
  mensagemDaAgrupadaVazia,
  mensagemDaFalha,
  tarefasDaVisaoAgrupada,
} from '@/app/relatorios/itensDosHistoricos';
import { getHistoricoAtendimentos } from '@/app/relatorios/atendimentos-historico/api/historicoAtendimentos';
import { getHistoricoTarefas } from '@/app/relatorios/projetos-historico/api/historicoTarefas';

const linha = (etapaNome, dataHora) => ({ etapaNome, dataHora, ehEtapaElaboracao: false });
// ETP-22: a marcação vem do servidor; o nome da etapa pode ser qualquer um.
const elaboracao = (dataHora, etapaNome = 'Elaboração') => ({ ...linha(etapaNome, dataHora), ehEtapaElaboracao: true });
const item = (id, ...linhas) => ({ id, linhas });
const ids = (itens) => itens.map((i) => i.id);

describe('visão Agrupada dos Históricos', () => {
  it('COM-10 · M03-04 · tarefas pela data da elaboração; as que não têm elaboração vão para o fim, pelo lançamento', () => {
    const itens = [
      item(1, linha('Atendimento', '2026-11-01T08:00:00'), linha('Desenvolvimento de testes', '2026-11-01T09:00:00')),
      item(2, linha('Atendimento', '2026-11-01T07:00:00'), elaboracao('2026-11-09T09:00:00')),
      item(3, linha('Atendimento', '2026-11-08T07:00:00'), elaboracao('2026-11-08T09:00:00', 'Programação')),
      // Sem data no lançamento vale a linha mais antiga.
      item(4, linha('Atendimento', null), linha('Aprovação', '2026-10-31T09:00:00'), linha('Análise', '2026-10-30T09:00:00')),
    ];
    const registros = [1, 2, 3, 4].map((tarefaId) => ({ tarefaId }));

    expect(ids(tarefasDaVisaoAgrupada(itens, registros))).toEqual([3, 2, 4, 1]);
    expect(ids(itens)).toEqual([1, 2, 3, 4]);
  });

  it('M03-04 · no empate fica a ordem do servidor, e a elaboração deduzida posiciona o bloco como as outras', () => {
    const deduzida = { ...elaboracao('2026-11-02T08:00:00'), observacao: 'Sem passagem pela elaboração — creditado pela etapa Análise' };
    const itens = [
      item(5, linha('Reservado', '2026-11-01T08:00:00'), elaboracao('2026-11-03T08:00:00')),
      item(9, linha('Análise', '2026-11-01T08:00:00'), deduzida),
      item(4, elaboracao('2026-11-03T08:00:00')),
      item(8, linha('Atendimento', '2026-11-04T08:00:00')),
      item(2, linha('Atendimento', '2026-11-04T08:00:00')),
    ];
    const registros = itens.map(({ id }) => ({ tarefaId: id }));
    expect(ids(tarefasDaVisaoAgrupada(itens, registros))).toEqual([9, 5, 4, 8, 2]);
  });

  it('M03-04 · sem nada no período as duas visões Agrupadas ficam vazias', () => {
    expect(tarefasDaVisaoAgrupada([], [])).toEqual([]);
    expect(atendimentosDaVisaoAgrupada([], { inicio: '2026-11-01', fim: '2026-11-30' })).toEqual([]);
  });

  it('M03-04 · só aparecem as tarefas dos registros que passaram pelo filtro de situação', () => {
    const itens = [item(1, elaboracao('2026-11-01T08:00:00')), item(2, elaboracao('2026-11-02T08:00:00'))];
    expect(ids(tarefasDaVisaoAgrupada(itens, [{ tarefaId: 2 }, { tarefaId: 2 }]))).toEqual([2]);
    expect(tarefasDaVisaoAgrupada(itens, [])).toEqual([]);
  });

  it('M03-04 · no Histórico de Atendimentos a linha "Atendimento" só entra se couber no período, e a ordem segue as linhas que ficaram', () => {
    const itens = [
      item(1, linha('Atendimento', '2026-10-31T23:59:59'), linha('Atendimento Concluído', '2026-11-20T10:00:00')),
      item(2, linha('Atendimento', '2026-11-10T08:00:00'), linha('Atendimento Concluído', '2026-11-21T10:00:00')),
      item(3, linha('Atendimento', '2026-11-30T23:59:59'), linha('Atendimento Concluído', '2026-11-30T23:59:59')),
      item(4, linha('Atendimento', '2026-12-01T00:00:00'), linha('Atendimento Concluído', '2026-11-05T10:00:00')),
    ];

    const doPeriodo = atendimentosDaVisaoAgrupada(itens, { inicio: '2026-11-01', fim: '2026-11-30' });
    expect(ids(doPeriodo)).toEqual([4, 2, 1, 3]);
    expect(doPeriodo.map((i) => i.linhas.length)).toEqual([1, 2, 1, 2]);

    const semLimite = atendimentosDaVisaoAgrupada(itens, { inicio: '', fim: '' });
    expect(ids(semLimite)).toEqual([1, 2, 3, 4]);
    expect(semLimite.every((i) => i.linhas.length === 2)).toBe(true);
  });

  it('M03-04 · a borda do início entra no segundo exato, e o filtro de período só tira a linha "Atendimento"', () => {
    const itens = [item(1, linha('Atendimento', '2026-11-01T00:00:00'), linha('Atendimento Concluído', '2026-10-31T23:00:00'))];
    const [doPeriodo] = atendimentosDaVisaoAgrupada(itens, { inicio: '2026-11-01', fim: '2026-11-30' });
    expect(doPeriodo.linhas.map((l) => l.etapaNome)).toEqual(['Atendimento', 'Atendimento Concluído']);
  });

  it('M03-04 · o cabeçalho do bloco usa as colunas ligadas e a descrição', () => {
    const tarefa = { id: 7, clienteNome: 'Alfa', projetoTitulo: 'Portal', titulo: 'Tela', descricao: ' detalhe ' };
    expect(cabecalhoDaTarefa(tarefa, ['clienteNome', 'projetoTitulo', 'tarefaTitulo'], 1)).toBe('1 - Alfa — Portal — Tela — detalhe');
    expect(cabecalhoDaTarefa({ ...tarefa, descricao: null }, [], 2)).toBe('2 - Tarefa #7');
    expect(cabecalhoDoAtendimento(tarefa, ['clienteNome', 'atendimentoTitulo'], 1)).toBe('1 - Alfa — Tela — detalhe');
    expect(cabecalhoDoAtendimento({ ...tarefa, descricao: '  ' }, [], 3)).toBe('3 - Atendimento atendimento-7');
  });
});

describe('pedido dos Históricos', () => {
  afterEach(() => vi.unstubAllGlobals());

  const responder = (status, corpo) => {
    const fetchFalso = vi.fn(async () => new Response(JSON.stringify(corpo), { status }));
    vi.stubGlobal('fetch', fetchFalso);
    return fetchFalso;
  };

  it('M03-04 · o Histórico de Atendimentos pede eventos e itens numa chamada, só com os filtros preenchidos', async () => {
    const corpo = { registros: [{ id: 1 }], itens: [{ id: 3, linhas: [] }] };
    const fetchFalso = responder(200, corpo);

    expect(await getHistoricoAtendimentos({ tipo: 'todos', clienteId: '7', colaboradorId: 'todos', dataInicio: null, dataFim: '2026-11-30T23:59:59' })).toEqual(corpo);

    expect(fetchFalso).toHaveBeenCalledTimes(1);
    const url = new URL(fetchFalso.mock.calls[0][0]);
    expect(url.pathname).toMatch(/\/relatorios\/historico-atendimentos$/);
    expect(Object.fromEntries(url.searchParams)).toEqual({ clienteId: '7', dataFim: '2026-11-30T23:59:59' });
  });

  it('M03-04 · o Histórico de Atendimentos manda cada filtro escolhido no parâmetro dele', async () => {
    const fetchFalso = responder(200, {});
    await getHistoricoAtendimentos({ tipo: 'R', clienteId: '7', colaboradorId: '3', dataInicio: '2026-11-01T00:00:00', dataFim: '2026-11-30T23:59:59' });
    expect(Object.fromEntries(new URL(fetchFalso.mock.calls[0][0]).searchParams)).toEqual({
      tipo: 'R', clienteId: '7', colaboradorId: '3', dataInicio: '2026-11-01T00:00:00', dataFim: '2026-11-30T23:59:59',
    });
  });

  it('M03-04 · resposta sem listas vira listas vazias nos dois Históricos', async () => {
    responder(200, {});
    expect(await getHistoricoAtendimentos({})).toEqual({ registros: [], itens: [] });
    expect(await getHistoricoTarefas({})).toEqual({ registros: [], totalTarefas: 0, itens: [] });
  });

  it('M03-04 · o Histórico de Tarefas entrega os itens do servidor, e a recusa vira a mensagem dele', async () => {
    responder(200, { registros: [{ tarefaId: 1 }], totalTarefas: 1, itens: [{ id: 1, linhas: [] }] });
    expect(await getHistoricoTarefas({ historicoCompleto: true })).toEqual({ registros: [{ tarefaId: 1 }], totalTarefas: 1, itens: [{ id: 1, linhas: [] }] });

    responder(400, { erro: 'Recusado.' });
    await expect(getHistoricoTarefas({})).rejects.toThrow('Recusado.');
    await expect(getHistoricoAtendimentos({})).rejects.toThrow('Recusado.');
  });

  // Issue #84: o aviso da tela.
  it('M03-04 · a falha mostra a mensagem do servidor e, sem resposta dele, um texto em português', async () => {
    for (const buscar of [getHistoricoTarefas, getHistoricoAtendimentos]) {
      responder(500, { erro: 'Erro ao obter o histórico.' });
      expect(mensagemDaFalha(await buscar({}).catch((erro) => erro))).toBe('Erro ao obter o histórico.');

      vi.stubGlobal('fetch', vi.fn(async () => { throw new TypeError('Failed to fetch'); }));
      expect(mensagemDaFalha(await buscar({}).catch((erro) => erro))).toMatch(/^Não foi possível falar com o servidor/);
    }
  });

  // Issue #83: a Agrupada só tem blocos de atendimentos concluídos.
  it('M03-04 · com a ação Agendamento ou Reabertura, a Agrupada vazia aponta a visão Detalhada', () => {
    expect(['A', 'R'].map(mensagemDaAgrupadaVazia)).toEqual(Array(2).fill(expect.stringContaining('visão Detalhada')));
    expect(['todos', 'C'].map(mensagemDaAgrupadaVazia)).toEqual(Array(2).fill('Nenhum atendimento encontrado com os filtros selecionados.'));
  });
});
