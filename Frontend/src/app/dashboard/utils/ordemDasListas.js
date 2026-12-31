// DSH-03: as ordens das listas de tarefas do Início. Quem ordena é o servidor (DashboardDAO).
export const ORDEM_PADRAO = 'cliente';

export const ORDENS_DAS_LISTAS = [
  { value: 'cliente', label: 'Cliente' },
  { value: 'recentes', label: 'Mais recentes primeiro' },
];

/** A ordem a usar com o que o navegador guardou: valor que não existe mais (o antigo "etapa") vira a padrão. */
export const ordemDasListas = (guardada) =>
  ORDENS_DAS_LISTAS.some((o) => o.value === guardada) ? guardada : ORDEM_PADRAO;
