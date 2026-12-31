/**
 * O que fica na tela do Relatório de Comissão: o período do pedido e a ordem dos nomes nos filtros.
 * Funções puras, sem React. As regras da comissão (specs/dominio/comissao.md) estão no servidor, em
 * Backend/API/Regras (ADR 0003).
 */

import { toIsoEndOfDay, toIsoStartOfDay } from '../../../utils/periodoRelatorio';

/**
 * O período { inicio, fim } a buscar, ou null quando ainda não há o que buscar. Sem escolha vale o padrão
 * (COM-01), e com ele carregado apagar uma data é "sem limite" daquele lado (COM-02). Sem o padrão
 * (carregando, ou falhou), só com as duas datas válidas: a pessoa ainda está preenchendo os campos, e uma
 * data só, ou com o ano incompleto, traria o histórico inteiro.
 */
export function periodoParaBuscar(escolhido, padrao) {
  if (!escolhido) return padrao ?? null;
  if (padrao) return escolhido;
  return toIsoStartOfDay(escolhido.inicio) && toIsoEndOfDay(escolhido.fim) ? escolhido : null;
}

export const compararTexto = (a, b) =>
  (a ?? '').localeCompare(b ?? '', 'pt-BR', { sensitivity: 'base' });
