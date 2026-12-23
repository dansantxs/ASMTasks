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

// Leitura dos nomes escritos à mão nos arquivos de teste, para o teste de nomes conferir o padrão.
// Acha cada chamada de it/test, com modificadores (.skip, .only, .each(tabela), .skipIf(cond)…),
// e lê o primeiro argumento quando é literal: entre aspas simples ou duplas, ou entre crases
// (cada ${…} vira "x"). Nome calculado (como o dos casos, nomeDoTeste) fica de fora: é conferido
// pelo teste dos casos.
const INICIO_DA_CHAMADA = /(?<![.\w$])(?:it|test)\b/g;
const MODIFICADORES_COM_ARGUMENTO = ['each', 'for', 'skipIf', 'runIf'];

const pularEspacos = (fonte, i) => {
  while (i < fonte.length && /\s/.test(fonte[i])) i += 1;
  return i;
};

// Fim de um literal de texto que começa em i (aspas ou crase); devolve o índice depois dele e o
// texto, com cada ${…} trocado por "x".
function lerTexto(fonte, i) {
  const aspa = fonte[i];
  let texto = '';
  let j = i + 1;
  while (j < fonte.length && fonte[j] !== aspa) {
    if (fonte[j] === '\\') {
      texto += fonte[j + 1] ?? '';
      j += 2;
    } else if (aspa === '`' && fonte[j] === '$' && fonte[j + 1] === '{') {
      j = fimDoBloco(fonte, j + 1, '{', '}');
      texto += 'x';
    } else {
      texto += fonte[j];
      j += 1;
    }
  }
  return { fim: j + 1, texto };
}

// Índice depois do fechamento do bloco aberto em i, pulando os textos de dentro.
function fimDoBloco(fonte, i, abre, fecha) {
  let nivel = 0;
  let j = i;
  while (j < fonte.length) {
    const c = fonte[j];
    if (c === "'" || c === '"' || c === '`') {
      j = lerTexto(fonte, j).fim;
      continue;
    }
    if (c === abre) nivel += 1;
    else if (c === fecha) {
      nivel -= 1;
      if (nivel === 0) return j + 1;
    }
    j += 1;
  }
  return j;
}

/** Nomes literais de it/test no código-fonte de um arquivo de teste, na ordem. */
export function nomesEscritos(fonte) {
  const nomes = [];
  for (const achado of fonte.matchAll(INICIO_DA_CHAMADA)) {
    let i = achado.index + achado[0].length;
    for (;;) {
      const modificador = /^\s*\.\s*([A-Za-z]+)/.exec(fonte.slice(i));
      if (!modificador) break;
      i += modificador[0].length;
      if (!MODIFICADORES_COM_ARGUMENTO.includes(modificador[1])) continue;
      i = pularEspacos(fonte, i);
      if (fonte[i] === '(') i = fimDoBloco(fonte, i, '(', ')');
      else if (fonte[i] === '`') i = lerTexto(fonte, i).fim; // it.each`tabela`
    }
    i = pularEspacos(fonte, i);
    if (fonte[i] !== '(') continue;
    i = pularEspacos(fonte, i + 1);
    if (["'", '"', '`'].includes(fonte[i])) nomes.push(lerTexto(fonte, i).texto);
  }
  return nomes;
}
