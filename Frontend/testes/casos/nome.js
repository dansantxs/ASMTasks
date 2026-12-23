// Nome do teste (ADR 0002, item 9): "<regras> · <cenário> · <descrição>", gerado do caso.
// Teste sem regra (infraestrutura) começa pelo cenário: "M01-04 · ...".

export const SEPARADOR = ' · ';

export const PADRAO_NOME_DO_TESTE =
  /^(?:[A-Z]{2,4}-\d{2}(?:, [A-Z]{2,4}-\d{2})* · )?M\d{2}-\d{2,3} · [^·\s][^·]*$/;

export function nomeDoTeste(caso) {
  const partes = [];
  if (caso.regras?.length) partes.push(caso.regras.join(', '));
  partes.push(caso.cenario, caso.descricao);
  return partes.join(SEPARADOR);
}
