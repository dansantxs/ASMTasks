// Padrão do nome dos testes (ADR 0002, item 9) em toda a suíte do frontend: os nomes gerados dos
// casos e os nomes escritos nos arquivos de teste.
import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { PASTA_TESTES_FRONTEND } from './casos/caminhos';
import { carregarCasos } from './casos/carregar';
import { nomeDoTeste, PADRAO_NOME_DO_TESTE } from './casos/nome';

function arquivosDeTeste(pasta) {
  return fs.readdirSync(pasta, { withFileTypes: true }).flatMap((item) => {
    const caminho = path.join(pasta, item.name);
    if (item.isDirectory()) return arquivosDeTeste(caminho);
    return item.name.endsWith('.test.js') ? [caminho] : [];
  });
}

// Nome literal do primeiro argumento de it/test ('...' ou "..."); nomes calculados
// (como os dos casos) são conferidos pelo outro teste.
const NOME_LITERAL = /(?<![.\w])(?:it|test)(?:\.(?:skip|only|todo|fails))?\(\s*(['"])((?:\\.|(?!\1).)*)\1/g;

describe('nomes dos testes', () => {
  it('M01-03 · o nome gerado de cada caso traz as regras, o cenário e a descrição', () => {
    const fora = carregarCasos()
      .map(({ arquivo, caso }) => ({ arquivo, nome: nomeDoTeste(caso) }))
      .filter(({ nome }) => !PADRAO_NOME_DO_TESTE.test(nome));
    expect(fora).toEqual([]);
  });

  it('M01-03 · os testes escritos em Frontend/testes começam pelo cenário ou pelas regras', () => {
    const nomes = arquivosDeTeste(PASTA_TESTES_FRONTEND).flatMap((arquivo) =>
      [...fs.readFileSync(arquivo, 'utf8').matchAll(NOME_LITERAL)].map((m) => ({
        arquivo: path.relative(PASTA_TESTES_FRONTEND, arquivo),
        nome: m[2],
      })),
    );
    expect(nomes.length).toBeGreaterThan(0);
    expect(nomes.filter(({ nome }) => !PADRAO_NOME_DO_TESTE.test(nome))).toEqual([]);
  });

  it('M01-03 · o padrão aceita regras e cenário e recusa nome sem cenário', () => {
    expect(nomeDoTeste({ regras: ['ETP-03'], cenario: 'M01-56', descricao: 'Caio não move a tarefa de Ana' })).toBe(
      'ETP-03 · M01-56 · Caio não move a tarefa de Ana',
    );
    expect(nomeDoTeste({ regras: ['COM-03', 'COM-05'], cenario: 'M01-19', descricao: 'x' })).toBe('COM-03, COM-05 · M01-19 · x');
    expect(PADRAO_NOME_DO_TESTE.test('M01-04 · a segunda execução dá o mesmo resultado')).toBe(true);
    expect(PADRAO_NOME_DO_TESTE.test('ETP-03 · Caio não move')).toBe(false);
    expect(PADRAO_NOME_DO_TESTE.test('move a tarefa')).toBe(false);
  });
});
