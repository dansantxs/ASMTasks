// quando.variacoes (gerarComissao) é recurso do executor: estes testes conferem que ele não troca o
// período (o recorte do servidor é um só, COM-02), que cada troca é gerada de fato e que nenhum caso
// pede uma variação sem dizer o que espera dela.
import { describe, expect, it } from 'vitest';
import { carregarCamadas, carregarCasos } from './casos/carregar';
import { executarCaso, verificarCaso } from './casos/executor';

const casos = carregarCasos().map(({ caso }) => caso);
const comVariacoes = casos.filter((caso) => caso.quando.variacoes !== undefined);
const copia = (valor) => JSON.parse(JSON.stringify(valor));

describe('quando.variacoes', () => {
  it('M01-49 · cada caso com variações espera um resultado para cada uma', () => {
    expect(comVariacoes.length).toBeGreaterThan(0);
    const semConferencia = comVariacoes
      .filter(
        (caso) =>
          caso.entao.variacoes?.length !== caso.quando.variacoes.length ||
          caso.entao.variacoes.some((esperado) => Object.keys(esperado).length === 0),
      )
      .map((caso) => caso.cenario);
    expect(semConferencia).toEqual([]);
  });

  it('M01-49 · a variação não pode trocar o período', async () => {
    const caso = copia(comVariacoes[0]);
    caso.quando.variacoes = [{ periodo: { inicio: '2026-10-01', fim: '2026-10-31' } }];
    await expect(executarCaso(caso)).rejects.toThrow(/periodo/);
  });

  it('M01-49 · a variação é gerada com a opção trocada e a diferença dela reprova o caso', async () => {
    const caso = copia(casos.find((c) => c.cenario === 'M01-49'));
    const camadas = carregarCamadas();
    expect(await verificarCaso(caso, camadas)).toEqual([]);
    // A variação esperando o resultado da geração original tem de ser acusada.
    caso.entao.variacoes[0] = { secoes: caso.entao.secoes };
    const diferencas = await verificarCaso(caso, camadas);
    expect(diferencas.length).toBeGreaterThan(0);
    expect(diferencas.every((d) => d.startsWith('entao.variacoes[0]'))).toBe(true);
  });
});
