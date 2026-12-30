// A busca de cliente nas combos e nas janelas de busca (issue #39): acha pelos dois nomes, mostre um ou outro.
import { readFileSync } from 'node:fs';
import { expect, it } from 'vitest';
import { clientesParaFiltro } from '@/app/projetos/kanban/utils/filtrosKanban';
import { filtrarOpcoes } from '@/utils/busca';
import { buscarClientes, opcaoDeCliente } from '@/utils/nomeCliente';

const silva = { id: 1, nome: 'Comercial Silva Ltda', nomeFantasia: 'Mercado Bom Preço', documento: '12345678000190' };
const outro = { id: 2, nome: 'José Araújo', nomeFantasia: null, documento: '11122233344' };
const clientes = [silva, outro];

const NOMES = { nomeFantasia: 'Mercado Bom Preço', razaoSocial: 'Comercial Silva Ltda' };

it.each(Object.entries(NOMES))('M01-112 · com a exibição em %s, a combo acha o cliente pelos dois nomes', (exibicao, exibido) => {
  const opcoes = clientes.map((c) => opcaoDeCliente(c, exibicao));
  for (const digitado of ['silva', 'SILVA ', 'bom preço', 'bom preco']) {
    expect(filtrarOpcoes(opcoes, digitado).map((o) => o.label)).toEqual([exibido]);
  }
  expect(filtrarOpcoes(opcoes, 'araujo').map((o) => o.value)).toEqual(['2']);
  expect(filtrarOpcoes(opcoes, 'padaria')).toEqual([]);
  expect(filtrarOpcoes(opcoes, '  ')).toEqual(opcoes);
});

it.each(Object.entries(NOMES))('ETP-20 · M01-112 · com a exibição em %s, o filtro de Cliente do Kanban acha pelos dois nomes', (exibicao, exibido) => {
  const itens = clientesParaFiltro(clientes, [{ clienteId: 1 }, { clienteId: 2 }], exibicao);
  for (const digitado of ['silva', 'bom preco']) {
    expect(filtrarOpcoes(itens, digitado, (i) => i.nome).map((i) => i.nome)).toEqual([exibido]);
  }
});

it('M01-112 · a janela de busca acha pelos dois nomes, sem acento, e pelo documento com ou sem pontuação', () => {
  for (const digitado of ['silva', 'bom preco', '12345678', '12.345.678/0001']) {
    expect(buscarClientes(clientes, digitado)).toEqual([silva]);
  }
  expect(buscarClientes(clientes, 'araujo')).toEqual([outro]);
  expect(buscarClientes(clientes, 'silva 1')).toEqual([]);
  expect(buscarClientes(clientes, '')).toEqual(clientes);
});

it.each([
  'app/atendimentos/components/FormularioAtendimento.js',
  'app/projetos/components/FormularioProjeto.js',
  'app/cadastros/clientes/components/FormularioCliente.js',
  'app/relatorios/projetos-historico/page.js',
  'app/relatorios/atendimentos-historico/page.js',
  'app/relatorios/comissao/page.js',
])('M01-112 · a combo de cliente de %s usa opcaoDeCliente', (arquivo) => {
  const fonte = readFileSync(new URL(`../src/${arquivo}`, import.meta.url), 'utf8');
  expect(fonte).toMatch(/import \{ opcaoDeCliente \}/);
  expect(fonte).toMatch(/\.map\(\((cliente|c|m)\) => opcaoDeCliente\(\1, /);
});
