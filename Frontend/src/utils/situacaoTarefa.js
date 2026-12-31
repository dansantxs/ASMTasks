// "Reservado" não é uma etapa cadastrada: é a tarefa que está na etapa de elaboração e que
// ninguém começou ainda — o que vai ser feito, separado do que já está em elaboração.
//
// O critério é o histórico, não o status do momento: uma tarefa que já foi iniciada e volta do
// teste para a elaboração fica ociosa de novo, mas NÃO volta a ser reservada, porque ela já foi
// elaborada. Quem responde isso é o campo `elaboracaoJaIniciada` (ver TarefaSql no backend).
//
// A etapa de elaboração é a que tem a marcação no cadastro (ETP-22). A tela recebe isso pronto do
// servidor, em `ehEtapaElaboracao`, e nunca olha o nome da etapa.

export const ROTULO_RESERVADO = 'Reservado';

/** `tarefa`: o que o servidor devolve, com `ehEtapaElaboracao` (a etapa em que está) e `elaboracaoJaIniciada`. */
export const ehReservado = ({ ehEtapaElaboracao, elaboracaoJaIniciada }) => !!ehEtapaElaboracao && !elaboracaoJaIniciada;

/** Nome a exibir para a etapa atual da tarefa: "Reservado" no lugar da elaboração não iniciada. */
export const rotuloEtapa = (nomeEtapa, tarefa) =>
  ehReservado(tarefa) ? ROTULO_RESERVADO : nomeEtapa;

/**
 * ETP-09: faixas da coluna do Kanban. Na etapa de elaboração (`ehEtapaElaboracao` da coluna, ETP-22), o que alguém
 * vai fazer ("Reservado": nunca iniciada, `elaboracaoJaIniciada` do servidor) fica separado do que
 * já começou ("Em elaboração"); nas outras colunas, e no Atendimento, não há faixas (null). A ordem
 * de cada faixa é a das tarefas recebidas. Chamada pelo ColunaKanban e pelo executor dos casos.
 */
export function faixasDaColuna({ ehEtapaElaboracao, tarefas, isAtendimento = false }) {
  if (isAtendimento || !ehEtapaElaboracao) return null;
  const reservada = (t) => ehReservado({ ehEtapaElaboracao, elaboracaoJaIniciada: t.elaboracaoJaIniciada });
  return [
    { chave: 'reservado', titulo: ROTULO_RESERVADO, tarefas: tarefas.filter(reservada) },
    { chave: 'em-elaboracao', titulo: 'Em elaboração', tarefas: tarefas.filter((t) => !reservada(t)) },
  ];
}
