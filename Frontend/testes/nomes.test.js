// Padrão do nome dos testes (ADR 0002, item 9) em toda a suíte do frontend: os nomes gerados dos
// casos e os nomes escritos nos arquivos de teste.
import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { PASTA_TESTES_FRONTEND } from './casos/caminhos';
import { carregarCasos } from './casos/carregar';
import { nomeDoTeste, nomesEscritos, PADRAO_NOME_DO_TESTE } from './casos/nome';

function arquivosDeTeste(pasta) {
  return fs.readdirSync(pasta, { withFileTypes: true }).flatMap((item) => {
    const caminho = path.join(pasta, item.name);
    if (item.isDirectory()) return arquivosDeTeste(caminho);
    return item.name.endsWith('.test.js') ? [caminho] : [];
  });
}

// Monta o código de uma chamada sem escrevê-la literalmente aqui, para o próprio teste de nomes
// não ler os exemplos abaixo como testes deste arquivo.
const chamada = (funcao, resto) => `${funcao}${resto}`;

describe('nomes dos testes', () => {
  it('M01-03 · o nome gerado de cada caso traz as regras, o cenário e a descrição', () => {
    const fora = carregarCasos()
      .map(({ arquivo, caso }) => ({ arquivo, nome: nomeDoTeste(caso) }))
      .filter(({ nome }) => !PADRAO_NOME_DO_TESTE.test(nome));
    expect(fora).toEqual([]);
  });

  it('M01-03 · os testes escritos em Frontend/testes começam pelo cenário ou pelas regras', () => {
    const nomes = arquivosDeTeste(PASTA_TESTES_FRONTEND).flatMap((arquivo) =>
      nomesEscritos(fs.readFileSync(arquivo, 'utf8')).map((nome) => ({
        arquivo: path.relative(PASTA_TESTES_FRONTEND, arquivo),
        nome,
      })),
    );
    expect(nomes.length).toBeGreaterThan(0);
    expect(nomes.filter(({ nome }) => !PADRAO_NOME_DO_TESTE.test(nome))).toEqual([]);
  });

  it('M01-03 · o verificador de nomes lê aspas, crase, it.each e test.skipIf', () => {
    const fonte = [
      chamada('it', "('M01-01 · aspas simples', () => {});"),
      chamada('test', '.only("M01-01 · aspas duplas", () => {});'),
      chamada('it', '(`fora do padrão com ${valor}`, () => {});'),
      chamada('it', ".each([[1, 'a'], [2, 'b']])('sem cenário %s', (n) => {});"),
      chamada('test', '.skipIf(process.env.CI)(`M01-02 · ${x} crase`, () => {});'),
      chamada('it', '(nomeDoTeste(caso), () => {});'),
      chamada('obj.it', "('método de outro objeto', () => {});"),
    ].join('\n');
    expect(nomesEscritos(fonte)).toEqual([
      'M01-01 · aspas simples',
      'M01-01 · aspas duplas',
      'fora do padrão com x',
      'sem cenário %s',
      'M01-02 · x crase',
    ]);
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
