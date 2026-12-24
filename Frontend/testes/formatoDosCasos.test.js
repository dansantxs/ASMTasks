// Verificação dos casos (ADR 0002, item 7): formato de caso.schema.json, camada de cada parte do
// `entao` e executor do frontend para as partes que são dele. O backend confere as partes dele em
// Backend/API.Testes/VerificacaoDosCasosTestes.cs.
import { describe, expect, it } from 'vitest';
import { carregarCadastroPadrao, carregarCamadas, carregarCasos } from './casos/carregar';
import { ACOES_DO_FRONTEND, camadasDaParte, partesDaCamada } from './casos/executor';
import { juntarCadastro, SECOES_DO_CADASTRO } from './casos/montador';

const CAMADAS_VALIDAS = ['backend', 'frontend'];
// Uma camada válida ou a lista das duas, sem repetição.
const camadaValida = (valor) => {
  const camadas = camadasDaParte(valor);
  return camadas.length > 0 && new Set(camadas).size === camadas.length && camadas.every((c) => CAMADAS_VALIDAS.includes(c));
};
const CHAVES_DO_CASO = ['$schema', '$comentario', 'cenario', 'regras', 'descricao', 'dado', 'quando', 'entao'];

function problemasDoCaso({ arquivo, caso }, camadas) {
  const problemas = [];
  const p = (texto) => problemas.push(`${arquivo}: ${texto}`);

  for (const chave of Object.keys(caso)) if (!CHAVES_DO_CASO.includes(chave)) p(`chave desconhecida "${chave}"`);
  if (!/^M\d{2}-\d{2,3}$/.test(caso.cenario ?? '')) p('"cenario" fora do padrão M01-NN');
  else if (!arquivo.endsWith(`/${caso.cenario}.json`)) p(`o arquivo deveria se chamar ${caso.cenario}.json`);
  if (!Array.isArray(caso.regras) || caso.regras.some((r) => !/^[A-Z]{2,4}-\d{2}$/.test(r))) {
    p('"regras" deve ser uma lista de IDs como ETP-03');
  }
  if (typeof caso.descricao !== 'string' || !caso.descricao.trim() || caso.descricao.includes('·')) {
    p('"descricao" vazia ou com "·"');
  }
  if (typeof caso.dado !== 'object' || caso.dado === null) p('"dado" ausente');
  if (typeof caso.entao !== 'object' || caso.entao === null || !Object.keys(caso.entao).length) p('"entao" vazio');

  const acao = caso.quando?.acao;
  const daAcao = camadas.acoes?.[acao];
  if (!daAcao) {
    p(`a ação "${acao}" não está em camadas.json`);
    return problemas;
  }
  for (const parte of Object.keys(caso.entao ?? {})) {
    if (!camadaValida(daAcao[parte])) p(`a parte "${parte}" do entao não tem camada em camadas.json (ação ${acao})`);
  }
  if (partesDaCamada(caso, camadas, 'frontend').length && !ACOES_DO_FRONTEND.includes(acao)) {
    p(`a ação "${acao}" tem parte do frontend, mas o executor do frontend não a implementa`);
  }
  try {
    juntarCadastro(caso.dado);
  } catch (erro) {
    p(`dado inválido: ${erro.message}`);
  }
  return problemas;
}

describe('Testes/casos', () => {
  const camadas = carregarCamadas();
  const casos = carregarCasos();

  it('M01-01 · os casos seguem o formato de caso.schema.json e cada parte do então tem camada', () => {
    expect(casos.length).toBeGreaterThan(0);
    expect(casos.flatMap((item) => problemasDoCaso(item, camadas))).toEqual([]);
  });

  it('M01-01 · cada ação de camadas.json dá a cada parte a camada backend, frontend ou as duas', () => {
    const problemas = Object.entries(camadas.acoes).flatMap(([acao, partes]) =>
      Object.entries(partes)
        .filter(([, camada]) => !camadaValida(camada))
        .map(([parte, camada]) => `${acao}.${parte}: camada "${camada}"`),
    );
    expect(problemas).toEqual([]);
  });

  it('M01-01 · o cadastro padrão tem as seções do montador e só chaves conhecidas', () => {
    const padrao = carregarCadastroPadrao();
    const secoes = Object.keys(padrao).filter((chave) => chave !== '$comentario');
    expect(secoes.sort()).toEqual([...SECOES_DO_CADASTRO].sort());
  });

  it('M01-04 · o dado do caso altera, acrescenta e remove itens do cadastro padrão sem mudar o padrão', () => {
    const padrao = carregarCadastroPadrao();
    const antes = JSON.stringify(padrao);
    const efetivo = juntarCadastro(
      { etapas: { concluido: { final: false }, testes: { nome: 'Testes', ordem: 5 } }, colaboradores: { bia: null } },
      padrao,
    );
    expect(efetivo.etapas.concluido).toEqual({ nome: 'Concluído', ordem: 4, final: false });
    expect(efetivo.etapas.testes).toEqual({ nome: 'Testes', ordem: 5 });
    expect(efetivo.colaboradores.bia).toBeUndefined();
    expect(JSON.stringify(padrao)).toBe(antes);
    expect(juntarCadastro({ cadastroPadrao: false }, padrao).colaboradores).toEqual({});
  });
});
