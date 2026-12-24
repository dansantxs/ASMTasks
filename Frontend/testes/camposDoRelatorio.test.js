// M03-01: a conferência por subconjunto trata chave ausente como null, e um campo do `entao` com nome errado e
// valor null passaria sem ser conferido. Todo campo escrito nos casos da Comissão tem de existir no obtido.
// Igual a ExecutorDaComissao.CamposDesconhecidos, no backend.
import { describe, expect, it } from 'vitest';
import { carregarCamadas, carregarCasos } from './casos/carregar';
import { executarCaso, partesDaCamada } from './casos/executor';

function camposDesconhecidos(esperado, obtido, caminho) {
  if (!esperado || typeof esperado !== 'object' || !obtido || typeof obtido !== 'object') return [];
  return Object.keys(esperado).flatMap((chave) =>
    Object.hasOwn(obtido, chave) ? camposDesconhecidos(esperado[chave], obtido[chave], `${caminho}.${chave}`) : [`${caminho}.${chave}`],
  );
}

const camadas = carregarCamadas();
const casos = carregarCasos()
  .map(({ caso }) => caso)
  .filter((caso) => caso.quando.acao === 'gerarComissao');

describe('campos do então da Comissão', () => {
  it('M03-01 · campo que o executor não devolve é apontado, mesmo esperando null', () => {
    expect(camposDesconhecidos({ a: [{ b: null }] }, { a: [{ b: null }] }, 'entao')).toEqual([]);
    expect(camposDesconhecidos({ a: [{ c: null }] }, { a: [{ b: null }] }, 'entao')).toEqual(['entao.a.0.c']);
  });

  it('M03-01 · todo campo escrito nos casos é conferido pelo executor do frontend', async () => {
    const problemas = [];
    for (const caso of casos) {
      const obtido = await executarCaso(caso);
      for (const parte of partesDaCamada(caso, camadas, 'frontend')) {
        const faltam = camposDesconhecidos({ [parte]: caso.entao[parte] }, obtido, caso.cenario);
        problemas.push(...faltam);
      }
    }
    expect(casos.length).toBeGreaterThanOrEqual(47);
    expect(problemas).toEqual([]);
  });
});
