/**
 * O que fica na tela do Relatório de Comissão: o período do pedido e a ordem dos nomes nos filtros.
 * Funções puras, sem React. As regras da comissão (specs/dominio/comissao.md) estão no servidor, em
 * Backend/API/Regras (ADR 0003).
 */

// Enquanto o usuário ainda está digitando o ano no <input type="date">, o navegador já reporta
// um valor "completo" com o ano truncado (ex.: 0020-08-26 depois de digitar só "20") — sem essa
// checagem, isso vira uma busca com uma data absurda a cada tecla, que o servidor recusa.
function anoCompleto(dateValue) {
  const ano = Number(dateValue?.slice(0, 4));
  return Number.isFinite(ano) && ano >= 1753;
}

// COM-02: o período vai do início do primeiro dia (00:00:00) ao fim do último (23:59:59); o servidor
// inclui o último segundo inteiro. Data em branco vai como null: sem limite.
export function toIsoStartOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  // COM-02: o período vai em hora local, sem fuso, como o banco grava (DateTime.Now); com
  // toISOString() ele chegava em UTC e o recorte do servidor andava 3 horas (issue #52).
  return `${dateValue}T00:00:00`;
}

export function toIsoEndOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  return `${dateValue}T23:59:59`;
}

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
