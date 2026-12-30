// O período dos relatórios: o padrão dos históricos e o que vai no pedido ao servidor, nos três.
//
// Período padrão dos relatórios de histórico: o mês corrente, do dia 1º até hoje. É o recorte do
// dia a dia ("o que aconteceu neste mês") e, de quebra, evita que a tela abra puxando o histórico
// inteiro. Quem quiser outra janela é só trocar as datas.
//
// O Relatório de Comissão não usa isto de propósito: lá o padrão é o último mês FECHADO, porque
// é sobre ele que a comissão é apurada.

/** Data no formato que o <input type="date"> entende (aaaa-mm-dd), no fuso local. */
export function paraInputDate(data) {
  const ano = data.getFullYear();
  const mes = String(data.getMonth() + 1).padStart(2, '0');
  const dia = String(data.getDate()).padStart(2, '0');
  return `${ano}-${mes}-${dia}`;
}

export function mesAtualParaInputs() {
  const hoje = new Date();
  return {
    inicio: paraInputDate(new Date(hoje.getFullYear(), hoje.getMonth(), 1)),
    fim: paraInputDate(hoje),
  };
}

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
  // O período vai em hora local, sem fuso, como o banco grava (DateTime.Now); com
  // toISOString() ele chegava em UTC e o recorte do servidor andava 3 horas (issue #52).
  return `${dateValue}T00:00:00`;
}

export function toIsoEndOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  return `${dateValue}T23:59:59`;
}

/** COM-02: os limites do pedido ao servidor, a partir das duas datas da tela (aaaa-mm-dd, ou em branco). */
export const periodoDoPedido = ({ inicio, fim } = {}) => ({
  dataInicio: toIsoStartOfDay(inicio),
  dataFim: toIsoEndOfDay(fim),
});
