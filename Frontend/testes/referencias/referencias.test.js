// A saída de referência dos Históricos (M01-103, M01-104) foi gerada uma vez por gerar.mjs, com o
// useItensAgrupados da main, antes da extração de montarItensAgrupados (design do M01). Estes testes
// conferem que ela está guardada nos casos como o gerador a deixou; a comparação com o código novo
// é o caso (Testes/casos/historico, em casos.test.js).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';
import { RAIZ_REPOSITORIO } from '../casos/caminhos';

const origem = JSON.parse(fs.readFileSync(path.join(path.dirname(fileURLToPath(import.meta.url)), 'origem.json'), 'utf8'));
const lerCaso = (arquivo) => JSON.parse(fs.readFileSync(path.join(RAIZ_REPOSITORIO, arquivo), 'utf8'));

function conferirReferencia(cenario) {
  const registro = origem.casos.find((c) => c.caso === `Testes/casos/historico/${cenario}.json`);
  expect(registro).toBeDefined();
  expect(origem.hook).toBe('Frontend/src/app/relatorios/useItensAgrupados.js');
  expect(origem.commitDaMain).toMatch(/^[0-9a-f]{40}$/);
  expect(origem.fuso).toBe('America/Sao_Paulo');
  const saida = lerCaso(registro.caso).entao.saida;
  expect(Array.isArray(saida)).toBe(true);
  expect(saida.length).toBe(registro.itens);
}

describe('saída de referência dos Históricos', () => {
  it('M01-103 · a referência veio do hook da main e está guardada no caso, com os itens que o gerador gravou', () => {
    conferirReferencia('M01-103');
  });

  it('M01-104 · a referência veio do hook da main e está guardada no caso, com os itens que o gerador gravou', () => {
    conferirReferencia('M01-104');
  });
});
