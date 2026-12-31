// M03-05: o que a tela da Comissão pede ao servidor, o erro que ela mostra e as variações da exportação que o
// caso Testes/casos/comissao/M03-05.json não alcança. O relatório em si é conferido no backend.
import { afterEach, describe, expect, it, vi } from 'vitest';
import { getPeriodoPadrao, getRelatorioComissao } from '@/app/relatorios/comissao/api/comissao';
import { planilhaDoExcel, rotuloTotalResumo, tabelaDoPdf } from '@/app/relatorios/comissao/apresentacaoComissao';
import { periodoParaBuscar } from '@/app/relatorios/comissao/regrasComissao';
import { periodoDoPedido } from '@/utils/periodoRelatorio';

const responder = (resposta) => {
  const fetchFalso = vi.fn(async () => resposta());
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
};

afterEach(() => vi.unstubAllGlobals());

describe('pedido e erro do Relatório de Comissão', () => {
  it('COM-02 · M03-05 · data em branco e filtro em "Todos" não vão no pedido', async () => {
    const relatorio = { secoes: [], resumo: { linhas: [], total: { total: 0, minutos: 0 } } };
    const fetchFalso = responder(() => new Response(JSON.stringify(relatorio)));

    const opcoes = { ...periodoDoPedido({ inicio: '', fim: '2026-11-30' }), tipo: 'teste', colaboradorId: null, clienteId: '7' };
    expect(await getRelatorioComissao(opcoes)).toEqual(relatorio);

    const url = new URL(fetchFalso.mock.calls[0][0]);
    expect(url.pathname).toMatch(/\/relatorios\/comissao$/);
    expect(Object.fromEntries(url.searchParams)).toEqual({ dataFim: '2026-11-30T23:59:59', tipo: 'teste', clienteId: '7' });
  });

  it('COM-01, COM-02 · M03-02 · sem o período padrão, só busca com as duas datas válidas', () => {
    const completo = { inicio: '2026-11-01', fim: '2026-11-30' };
    expect(periodoParaBuscar(null, undefined)).toBeNull();
    expect(periodoParaBuscar({ inicio: '2026-11-01', fim: '' }, undefined)).toBeNull();
    expect(periodoParaBuscar({ inicio: '', fim: '2026-11-30' }, undefined)).toBeNull();
    expect(periodoParaBuscar({ inicio: '', fim: '' }, undefined)).toBeNull();
    expect(periodoParaBuscar({ inicio: '0020-11-01', fim: '2026-11-30' }, undefined)).toBeNull();
    expect(periodoParaBuscar({ inicio: '2026-11-01', fim: '0202-11-30' }, undefined)).toBeNull();
    expect(periodoParaBuscar(completo, undefined)).toEqual(completo);
  });

  it('COM-01, COM-02 · M03-02 · com o período padrão, vale ele até a escolha, e apagar uma data é sem limite', () => {
    const padrao = { inicio: '2026-11-01', fim: '2026-11-30' };
    expect(periodoParaBuscar(null, padrao)).toEqual(padrao);
    expect(periodoParaBuscar({ inicio: '', fim: '2026-11-30' }, padrao)).toEqual({ inicio: '', fim: '2026-11-30' });
    expect(periodoParaBuscar({ inicio: '', fim: '' }, padrao)).toEqual({ inicio: '', fim: '' });
  });

  it('M03-05 · a mensagem do servidor chega inteira ao erro que a tela mostra', async () => {
    const mensagem = "O parâmetro 'tipo' deve ser 'todos', 'tarefa', 'atendimento' ou 'teste'.";
    responder(() => new Response(JSON.stringify({ erro: mensagem }), { status: 400 }));
    await expect(getRelatorioComissao({})).rejects.toMatchObject({ message: mensagem, status: 400 });
  });

  it('COM-01 · M03-02 · sem resposta do servidor, ou com uma que não é JSON, o erro sai em português', async () => {
    responder(() => new Response('<html>Bad Gateway</html>', { status: 502 }));
    await expect(getPeriodoPadrao()).rejects.toThrow('Ocorreu um erro. Tente novamente.');
    responder(() => {
      throw new TypeError('Failed to fetch');
    });
    await expect(getPeriodoPadrao()).rejects.toThrow(/^Não foi possível falar com o servidor/);
  });
});

describe('período', () => {
  it('COM-01 · M03-02 · o período padrão vem do servidor, como ele o devolve', async () => {
    const periodo = { inicio: '2026-11-01', fim: '2026-11-30' };
    const fetchFalso = responder(() => new Response(JSON.stringify(periodo)));

    expect(await getPeriodoPadrao()).toEqual(periodo);
    expect(new URL(fetchFalso.mock.calls[0][0]).pathname).toMatch(/\/relatorios\/comissao\/periodo-padrao$/);
  });

  it('COM-02 · M03-05 · o ano ainda sendo digitado não vai como data', () => {
    expect(periodoDoPedido({ inicio: '0020-11-01', fim: '0202-11-30' })).toEqual({ dataInicio: null, dataFim: null });
  });
});

describe('exportações fora do caso M03-05', () => {
  const item = (dados) => ({
    numero: 1, tipo: 'tarefa', id: 7, clienteNome: 'Alfa', projetoTitulo: 'Portal', titulo: 'Tela',
    descricao: null, tempos: null, linhas: [], ...dados,
  });
  const relatorio = (...itens) => ({
    secoes: itens.length ? [{ colaboradorNome: 'Ana', itens }] : [],
    resumo: { linhas: [], total: { total: 0, minutos: 0 } },
  });
  const exportar = (dados) => ({
    relatorio: relatorio(), opcoes: { tipo: 'todos', totalizarPor: 'elaboracao' }, visao: 'detalhado',
    colunas: ['etapaNome', 'colaboradorNome'], filtros: 'F', emissao: 'E', rodape: [], ...dados,
  });

  it('COM-19 · M03-05 · relatório sem nenhum registro exporta só o cabeçalho', () => {
    expect(tabelaDoPdf(exportar({})).body).toEqual([]);
    const { linhas } = planilhaDoExcel(exportar({}));
    expect(linhas.slice(2)).toEqual([
      ['Total: 0 item(ns) (tarefas e atendimentos)'], ['Filtros: F'], [], ['Etapa', 'Colaborador'], [],
    ]);
  });

  it('COM-19 · M03-05 · descrição em branco não entra no cabeçalho, e sem coluna de cabeçalho vale o número do item', () => {
    const itens = [item({ descricao: '   ' }), item({ numero: 2, tipo: 'atendimento', id: 9 })];
    const textos = (colunas) => tabelaDoPdf(exportar({ relatorio: relatorio(...itens), colunas })).body.map((l) => l[0].content);

    expect(textos(['tarefaTitulo', 'descricao'])).toEqual(['Ana — 2 item(ns)', '1 - Tela', '2 - Tela']);
    expect(textos([])).toEqual(['Ana — 2 item(ns)', '1 - Tarefa #7', '2 - Tarefa #atendimento-9']);
  });

  it('COM-19 · M03-05 · sem nenhuma coluna da tabela a linha de texto ainda ocupa uma coluna, sem mescla no Excel', () => {
    const dados = exportar({ relatorio: relatorio(item({})), colunas: ['clienteNome'] });

    expect(tabelaDoPdf(dados).body.map((l) => l[0].colSpan)).toEqual([1, 1]);
    expect(planilhaDoExcel(dados).mesclas).toEqual([]);
  });

  it('COM-20 · M03-05 · o título do total do Resumo segue o tipo e o "Totalizar por"', () => {
    const rotulo = (tipo, totalizarPor = 'elaboracao') => rotuloTotalResumo({ tipo, totalizarPor });

    expect([rotulo('todos'), rotulo('tarefa'), rotulo('atendimento'), rotulo('teste'), rotulo('todos', 'teste')]).toEqual([
      'Total (elaboração + atendimentos)', 'Total (elaboração)', 'Total (atendimentos concluídos)',
      'Total (aprovação)', 'Total (aprovação)',
    ]);
  });
});
