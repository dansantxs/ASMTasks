// Aviso da pausa automática no fim do expediente ou no fim da sessão (ETP-26). A hora e o motivo da próxima pausa vêm do
// servidor (LimiteDaTarefa), junto com a tarefa em andamento.

const MINUTOS_DE_AVISO = 10;

// O texto que o servidor grava na pausa (PausaAutomaticaProcessor.ObservacaoFimDoExpediente).
const OBSERVACAO_FIM_DO_EXPEDIENTE = 'Pausada automaticamente: fim do expediente.';

const hora = (data) => new Date(data).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });

/** Faltam 10 minutos ou menos para a pausa, e ela ainda não venceu. */
export function pausaEstaProxima(tarefa, agora) {
  if (!tarefa?.pausaAutomaticaEm) return false;
  const falta = new Date(tarefa.pausaAutomaticaEm).getTime() - agora;
  return falta > 0 && falta <= MINUTOS_DE_AVISO * 60_000;
}

export const textoDaPausaProxima = (tarefa) => `Pausa automática às ${hora(tarefa.pausaAutomaticaEm)}`;

export function avisoAntesDaPausa(tarefa) {
  const doExpediente = tarefa.pausaAutomaticaMotivo === 'expediente';
  return {
    chave: `antes|${tarefa.id}|${tarefa.dataHoraInicio}|${tarefa.pausaAutomaticaEm}`,
    titulo: `Sua tarefa será pausada às ${hora(tarefa.pausaAutomaticaEm)}, no fim ${doExpediente ? 'do expediente' : 'da sua sessão'}`,
    descricao: doExpediente
      ? `"${tarefa.titulo}": para continuar depois disso, inicie-a de novo.`
      : `"${tarefa.titulo}": para continuar sem pausa, saia e entre de novo no sistema antes disso.`,
  };
}

/**
 * A tarefa saiu de andamento: o aviso, se foi a pausa do fim do expediente. Vem do histórico, porque quem pausa à mão
 * perto do horário não deve recebê-lo. Null nos outros casos.
 */
export function avisoDaPausaFeita(tarefa, historico) {
  const inicio = new Date(tarefa.dataHoraInicio).getTime();
  const pausa = (historico ?? [])
    .filter((e) => e.tipo === 'P' && new Date(e.dataHoraAcao).getTime() >= inicio)
    .sort((a, b) => a.id - b.id)[0];
  if (pausa?.observacao !== OBSERVACAO_FIM_DO_EXPEDIENTE) return null;
  return {
    chave: `feita|${tarefa.id}|${tarefa.dataHoraInicio}`,
    titulo: `Tarefa pausada às ${hora(pausa.dataHoraAcao)}, no fim do expediente`,
    descricao: `"${tarefa.titulo}": para continuar, inicie-a de novo.`,
  };
}

const CHAVE_DO_ARMAZENAMENTO = 'asm_avisos_de_pausa';
const dadosNestaPagina = new Set();

/** True só para quem pede primeiro, entre as abas e depois de recarregar. Sem armazenamento, vale por página. */
export function reservarAviso(chave, armazenamento) {
  if (dadosNestaPagina.has(chave)) return false;
  dadosNestaPagina.add(chave);
  try {
    const dados = JSON.parse(armazenamento.getItem(CHAVE_DO_ARMAZENAMENTO) ?? '[]');
    if (dados.includes(chave)) return false;
    armazenamento.setItem(CHAVE_DO_ARMAZENAMENTO, JSON.stringify([...dados, chave].slice(-10)));
  } catch {
    // Armazenamento bloqueado ou corrompido: avisa assim mesmo.
  }
  return true;
}
