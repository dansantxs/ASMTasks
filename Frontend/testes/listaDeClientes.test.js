// A lista do cadastro de clientes com muitos clientes (issue #65): busca em todos, ordem e páginas.
import { expect, it } from 'vitest';
import { clientesDaBusca, paginar, prepararClientes } from '@/app/cadastros/clientes/utils/listaDeClientes';

const cliente = (id, name, nomeFantasia, documento, active = true) => ({ id, name, nomeFantasia, documento, active });
const clientes = [
  cliente('1', 'Zeta Ltda', 'Álamo', '12.345.678/0001-90'),
  cliente('2', 'Comercial Silva Ltda', 'Mercado Bom Preço', '22345678000190'),
  cliente('3', 'ágil Transportes', null, '11122233344'),
  cliente('4', 'Bela Vista', 'Silva Modas', '33345678000190', false),
];
const ids = ({ ativos, inativos }) => [ativos.map((c) => c.id), inativos.map((c) => c.id)];
const buscar = (digitado, exibicao = 'razaoSocial') => ids(clientesDaBusca(prepararClientes(clientes, exibicao), digitado));

it('M01-113 · a lista vem na ordem do nome exibido, com ativos e inativos separados', () => {
  expect(buscar('')).toEqual([['3', '2', '1'], ['4']]);
  expect(buscar('', 'nomeFantasia')).toEqual([['3', '1', '2'], ['4']]);
});

it('M01-113 · a busca acha pela razão social, pelo nome fantasia e pelo documento, sem acento', () => {
  for (const exibicao of ['razaoSocial', 'nomeFantasia']) {
    expect(buscar('silva', exibicao)).toEqual([['2'], ['4']]);
    expect(buscar('bom preco', exibicao)).toEqual([['2'], []]);
    expect(buscar('AGIL', exibicao)).toEqual([['3'], []]);
    expect(buscar('12345678', exibicao)).toEqual([['1'], []]);
    expect(buscar('12.345.678/0001', exibicao)).toEqual([['1'], []]);
    expect(buscar('padaria', exibicao)).toEqual([[], []]);
  }
});

it('M01-113 · só a página atual é desenhada, e a que não existe mais vira a última', () => {
  const lista = Array.from({ length: 65 }, (_, i) => i + 1);
  expect(paginar(lista, 1)).toMatchObject({ pagina: 1, totalPaginas: 3, primeiro: 1, ultimo: 30, total: 65 });
  expect(paginar(lista, 1).itens).toEqual(lista.slice(0, 30));
  expect(paginar(lista, 3).itens).toEqual([61, 62, 63, 64, 65]);
  expect(paginar(lista, 9)).toMatchObject({ pagina: 3, primeiro: 61, ultimo: 65 });
  expect(paginar(lista.slice(0, 30), 1).totalPaginas).toBe(1);
  expect(paginar([], 2)).toMatchObject({ itens: [], pagina: 1, totalPaginas: 1 });
});

it('M01-113 · o cliente da última página é achado pela busca', () => {
  const muitos = Array.from({ length: 10000 }, (_, i) => cliente(String(i), `Cliente ${String(i).padStart(5, '0')}`, null, String(i)));
  const { ativos } = clientesDaBusca(prepararClientes(muitos, 'razaoSocial'), 'cliente 09999');
  expect(paginar(ativos, 1).itens.map((c) => c.id)).toEqual(['9999']);
});
