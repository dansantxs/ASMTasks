// Issue #82: o "Exportar Excel" dos dois Históricos dava erro e não baixava nada.
import { describe, expect, it } from 'vitest';
import { planilhaDoHistorico } from '@/app/relatorios/planilhaDosHistoricos';

const colunas = [{ id: 'data', label: 'Data' }, { id: 'etapa', label: 'Etapa' }];
const base = { cabecalho: ['Histórico', 'Filtros: nenhum'], colunas, celula: (linha, coluna) => linha[coluna.id], rodape: ['ASM'] };

describe('planilha dos Históricos', () => {
  it('M03-04 · Agrupada: os títulos de cada bloco vêm antes das linhas dele, na ordem da tela', () => {
    const { linhas, mesclas } = planilhaDoHistorico({
      ...base,
      blocos: [
        { titulos: ['1 - Cliente A', 'Tempo: 1h'], linhas: [{ data: '01/11', etapa: 'Análise' }, { data: '02/11', etapa: null }] },
        { titulos: ['2 - Cliente B'], linhas: [{ data: '03/11', etapa: 'Elaboração' }] },
      ],
    });
    expect(linhas).toEqual([
      ['Histórico'], ['Filtros: nenhum'], [], ['Data', 'Etapa'],
      ['1 - Cliente A'], ['Tempo: 1h'], ['01/11', 'Análise'], ['02/11', ''],
      ['2 - Cliente B'], ['03/11', 'Elaboração'],
      [], ['ASM'],
    ]);
    expect(mesclas).toEqual([0, 1].map((r) => ({ s: { r, c: 0 }, e: { r, c: 1 } })));
  });

  it('M03-04 · Detalhada: um bloco só, sem título; vazia, ficam o cabeçalho e o rodapé', () => {
    expect(planilhaDoHistorico({ ...base, blocos: [{ linhas: [{ data: '01/11', etapa: 'Análise' }] }] }).linhas.slice(3))
      .toEqual([['Data', 'Etapa'], ['01/11', 'Análise'], [], ['ASM']]);
    expect(planilhaDoHistorico({ ...base, blocos: [{ linhas: [] }] }).linhas.slice(3)).toEqual([['Data', 'Etapa'], [], ['ASM']]);
  });

  it('M03-04 · com uma coluna só não há o que mesclar', () => {
    const { linhas, mesclas } = planilhaDoHistorico({ ...base, colunas: [colunas[1]], blocos: [{ linhas: [{ etapa: 'Análise' }] }] });
    expect(linhas[4]).toEqual(['Análise']);
    expect(mesclas).toEqual([]);
  });
});
