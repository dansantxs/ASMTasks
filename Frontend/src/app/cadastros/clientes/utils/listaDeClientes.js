// O que a lista do cadastro de clientes mostra: a ordem, a busca e a página. Funções puras, sem React.
// Com milhares de clientes, desenhar todos de uma vez trava a tela (issue #65): a busca olha todos, e só a
// página atual vai para o DOM.
import { buscarClientes, nomeClienteDoCadastro } from '../../../../utils/nomeCliente';

export const CLIENTES_POR_PAGINA = 30;

const ordemDosNomes = new Intl.Collator('pt-BR', { sensitivity: 'base' });

/**
 * Os clientes da tela (com `name`) prontos para a busca e em ordem alfabética do nome exibido. É a parte cara:
 * refaça só quando os clientes ou a configuração mudarem, e não a cada tecla.
 */
export function prepararClientes(clientes, exibicao) {
  return clientes
    .map((cliente) => {
      const item = { cliente, nome: cliente.name, nomeFantasia: cliente.nomeFantasia, documento: cliente.documento };
      return { ...item, exibido: nomeClienteDoCadastro(item, exibicao) ?? '' };
    })
    .sort((a, b) => ordemDosNomes.compare(a.exibido, b.exibido));
}

/** Os clientes achados pela busca (a mesma das combos, issue #39), na ordem, separados em ativos e inativos. */
export function clientesDaBusca(preparados, digitado) {
  const achados = buscarClientes(preparados, digitado).map((item) => item.cliente);
  return { ativos: achados.filter((c) => c.active), inativos: achados.filter((c) => !c.active) };
}

/** A página pedida da lista. Se ela não existe mais (a lista encolheu), vale a última. */
export function paginar(lista, pagina, tamanho = CLIENTES_POR_PAGINA) {
  const totalPaginas = Math.max(1, Math.ceil(lista.length / tamanho));
  const atual = Math.min(Math.max(1, pagina), totalPaginas);
  const inicio = (atual - 1) * tamanho;
  const itens = lista.slice(inicio, inicio + tamanho);
  return { itens, pagina: atual, totalPaginas, primeiro: inicio + 1, ultimo: inicio + itens.length, total: lista.length };
}
