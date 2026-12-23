// "Reservado" não é uma etapa cadastrada: é a tarefa que está na etapa de elaboração e que
// ninguém começou ainda — o que vai ser feito, separado do que já está em elaboração.
//
// O critério é o histórico, não o status do momento: uma tarefa que já foi iniciada e volta do
// teste para a elaboração fica ociosa de novo, mas NÃO volta a ser reservada, porque ela já foi
// elaborada. Quem responde isso é o campo `elaboracaoJaIniciada` (ver TarefaSql no backend).
//
// A etapa de elaboração é reconhecida pelo NOME, igual ao Relatório de Comissão e a
// TarefaSql.EhEtapaElaboracao. Renomear a etapa exige ajustar os três.

export const ROTULO_RESERVADO = 'Reservado';

export const ehEtapaElaboracao = (nomeEtapa) => /elabora|desenvolv/i.test(nomeEtapa ?? '');

export const ehReservado = (nomeEtapa, elaboracaoJaIniciada) =>
  ehEtapaElaboracao(nomeEtapa) && !elaboracaoJaIniciada;

/** Nome a exibir para a etapa atual da tarefa: "Reservado" no lugar da elaboração não iniciada. */
export const rotuloEtapa = (nomeEtapa, elaboracaoJaIniciada) =>
  ehReservado(nomeEtapa, elaboracaoJaIniciada) ? ROTULO_RESERVADO : nomeEtapa;

/**
 * ETP-09: faixas da coluna do Kanban. Na etapa de elaboração (reconhecida pelo nome), o que alguém
 * vai fazer ("Reservado": nunca iniciada, `elaboracaoJaIniciada` do servidor) fica separado do que
 * já começou ("Em elaboração"); nas outras colunas, e no Atendimento, não há faixas (null). A ordem
 * de cada faixa é a das tarefas recebidas. Chamada pelo ColunaKanban e pelo executor dos casos.
 */
export function faixasDaColuna({ titulo, tarefas, isAtendimento = false }) {
  if (isAtendimento || !ehEtapaElaboracao(titulo)) return null;
  return [
    { chave: 'reservado', titulo: ROTULO_RESERVADO, tarefas: tarefas.filter((t) => ehReservado(titulo, t.elaboracaoJaIniciada)) },
    { chave: 'em-elaboracao', titulo: 'Em elaboração', tarefas: tarefas.filter((t) => !ehReservado(titulo, t.elaboracaoJaIniciada)) },
  ];
}
