// Conferência por subconjunto (ADR 0002, item 7): num objeto, só as chaves que o esperado
// escreve; numa lista, o tamanho e cada item, na ordem. Igual ao Conferencia.cs do backend.

const ehObjeto = (valor) => valor !== null && typeof valor === 'object' && !Array.isArray(valor);

/** Lista de diferenças ("caminho: esperado X, veio Y"); vazia quando confere. */
export function diferencasDeSubconjunto(esperado, obtido, caminho = 'entao') {
  if (Array.isArray(esperado)) {
    if (!Array.isArray(obtido)) return [`${caminho}: esperada uma lista, veio ${JSON.stringify(obtido)}`];
    if (esperado.length !== obtido.length) {
      return [`${caminho}: esperados ${esperado.length} itens, vieram ${obtido.length} (${JSON.stringify(obtido)})`];
    }
    return esperado.flatMap((item, i) => diferencasDeSubconjunto(item, obtido[i], `${caminho}[${i}]`));
  }
  if (ehObjeto(esperado)) {
    if (!ehObjeto(obtido)) return [`${caminho}: esperado um objeto, veio ${JSON.stringify(obtido)}`];
    return Object.keys(esperado).flatMap((chave) =>
      diferencasDeSubconjunto(esperado[chave], obtido[chave], `${caminho}.${chave}`),
    );
  }
  const obtidoNormalizado = obtido === undefined ? null : obtido;
  if (esperado !== obtidoNormalizado) {
    return [`${caminho}: esperado ${JSON.stringify(esperado)}, veio ${JSON.stringify(obtido)}`];
  }
  return [];
}

/**
 * Igualdade completa (exceção ao subconjunto, design do M01, "Saída de referência dos históricos"):
 * num objeto, as mesmas chaves dos dois lados; numa lista, o mesmo tamanho e cada item igual.
 */
export function diferencasDeIgualdade(esperado, obtido, caminho = 'entao') {
  if (Array.isArray(esperado)) {
    if (!Array.isArray(obtido)) return [`${caminho}: esperada uma lista, veio ${JSON.stringify(obtido)}`];
    if (esperado.length !== obtido.length) {
      return [`${caminho}: esperados ${esperado.length} itens, vieram ${obtido.length}`];
    }
    return esperado.flatMap((item, i) => diferencasDeIgualdade(item, obtido[i], `${caminho}[${i}]`));
  }
  if (ehObjeto(esperado)) {
    if (!ehObjeto(obtido)) return [`${caminho}: esperado um objeto, veio ${JSON.stringify(obtido)}`];
    const sobra = Object.keys(obtido).filter((chave) => !(chave in esperado));
    return [
      ...sobra.map((chave) => `${caminho}.${chave}: não estava na saída guardada, veio ${JSON.stringify(obtido[chave])}`),
      ...Object.keys(esperado).flatMap((chave) =>
        chave in obtido
          ? diferencasDeIgualdade(esperado[chave], obtido[chave], `${caminho}.${chave}`)
          : [`${caminho}.${chave}: estava na saída guardada e não veio`],
      ),
    ];
  }
  if (esperado !== obtido) {
    return [`${caminho}: esperado ${JSON.stringify(esperado)}, veio ${JSON.stringify(obtido)}`];
  }
  return [];
}
