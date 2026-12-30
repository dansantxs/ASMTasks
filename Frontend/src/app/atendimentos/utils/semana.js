// A semana da agenda de Atendimentos: de segunda 00:00:00 a domingo 23:59:59, em hora local.
import { paraInputDate } from '../../../utils/periodoRelatorio';

export function inicioDaSemana(data) {
  const d = new Date(data);
  const dia = d.getDay();
  const diff = dia === 0 ? -6 : 1 - dia;
  d.setDate(d.getDate() + diff);
  d.setHours(0, 0, 0, 0);
  return d;
}

export function fimDaSemana(inicioSemana) {
  const d = new Date(inicioSemana);
  d.setDate(d.getDate() + 6);
  d.setHours(23, 59, 59, 999);
  return d;
}

/**
 * O período que a agenda pede ao servidor para a semana que começa em `inicioSemana`. Vai em hora local, sem
 * fuso, como o banco grava; com toISOString() ele chegava em UTC e a semana andava 3 horas (issue #55).
 */
export function periodoDaSemana(inicioSemana) {
  return {
    dataInicio: `${paraInputDate(inicioSemana)}T00:00:00`,
    dataFim: `${paraInputDate(fimDaSemana(inicioSemana))}T23:59:59`,
  };
}
