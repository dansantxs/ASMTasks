// Busca por digitação: sem diferenciar maiúsculas e acentos. Uma regra só para as combos e as janelas de busca.

const DIACRITICOS = /[\u0300-\u036f]/g;

export function normalizarBusca(texto) {
  return (texto ?? '').normalize('NFD').replace(DIACRITICOS, '').toLowerCase();
}

/**
 * Opções que casam com o que foi digitado: pelo texto que aparece (`rotulo(opcao)`) ou por algum dos
 * textos de `opcao.busca`, que não aparecem (ex.: o outro nome do cliente, issue #39).
 */
export function filtrarOpcoes(opcoes, digitado, rotulo = (opcao) => opcao.label) {
  const termo = normalizarBusca(digitado).trim();
  if (!termo) return opcoes;
  return opcoes.filter((opcao) =>
    [rotulo(opcao), ...(opcao.busca ?? [])].some((texto) => normalizarBusca(texto).includes(termo))
  );
}
