// Regras de mover tarefa no Kanban, em funções puras: valem para uma tarefa ou para várias de
// uma vez (ver specs/mudancas/2026-10-30-kanban-mover-varias-tarefas). Quem decide é o
// servidor (RegrasDeMover, em Backend/API/Regras/RegrasDeMover.cs): ETP-03, ETP-04, ETP-07 e
// ETP-15 aqui são uma cópia para o quadro não oferecer o que vai ser recusado (ADR 0003, item 3).
// Mudou a regra lá, mude aqui.

import { colaboradoresDoSuporte, montarOpcoesColaboradores, montarOpcoesSuporte } from './opcoesResponsavel';
import { ehEtapaElaboracao } from '../../../../utils/situacaoTarefa';

/**
 * Motivo pelo qual a pessoa não pode mover a tarefa, ou null se pode.
 * ETP-03: com responsável, só ele ou um administrador. ETP-15: Atendimento é do administrador.
 */
export function motivoParaNaoMover(tarefa, { ehAdmin, colaboradorLogadoId, etapaDestinoId }) {
  if (ehAdmin) return null;
  if ((tarefa.etapaId ?? null) === null) return 'está em Atendimento, que só um administrador movimenta';
  if (etapaDestinoId === null) return 'só um administrador devolve tarefas para Atendimento';
  if (tarefa.colaboradorResponsavelId != null && tarefa.colaboradorResponsavelId !== colaboradorLogadoId) {
    return `está com ${tarefa.colaboradorResponsavelNome ?? 'outra pessoa'}`;
  }
  return null;
}

/**
 * Separação das tarefas soltas numa coluna do quadro (QuadroKanban.handleDragEnd). As que já estão
 * na coluna de destino ficam de fora; várias tarefas seguem a mesma regra de uma só (ETP-16).
 * - Destino Atendimento (etapaDestinoId null), ETP-15 e ETP-04: só um administrador devolve; as
 *   tarefas dele vão para a confirmação (paraConfirmarAtendimento), e para os demais nada acontece.
 * - Outra etapa, ETP-03 (e ETP-15 para quem tira do Atendimento): as que a pessoa não pode mover
 *   vão para bloqueadas, com o motivo (aparecem riscadas e não são enviadas); as demais, liberadas.
 * `motivo` é injetável para os testes (Frontend/testes/casos/executor.js).
 */
export function separarPorPermissao(tarefas, { ehAdmin, colaboradorLogadoId, etapaDestinoId }, motivo = motivoParaNaoMover) {
  const destino = etapaDestinoId ?? null;
  const aMover = tarefas.filter((t) => (t.etapaId ?? null) !== destino);
  const liberadas = [];
  const bloqueadas = [];
  const paraConfirmarAtendimento = [];

  if (destino === null) {
    if (ehAdmin) paraConfirmarAtendimento.push(...aMover);
    return { liberadas, bloqueadas, paraConfirmarAtendimento };
  }

  const contexto = { ehAdmin, colaboradorLogadoId, etapaDestinoId: destino };
  aMover.forEach((tarefa) => {
    const texto = motivo(tarefa, contexto);
    if (texto) bloqueadas.push({ tarefa, motivo: texto });
    else liberadas.push(tarefa);
  });
  return { liberadas, bloqueadas, paraConfirmarAtendimento };
}

export function podeMoverTarefa(tarefa, contexto) {
  return motivoParaNaoMover(tarefa, { ...contexto, etapaDestinoId: undefined }) === null;
}

/**
 * Responsável que o diálogo de mover já traz preenchido (ETP-06), e se a lista precisa abrir em
 * "todos os setores" para essa pessoa aparecer.
 */
export function responsavelSugerido(tarefa, etapaDestino, colaboradores) {
  const moverParaAtendimento = etapaDestino?.id == null;
  if (moverParaAtendimento) return { colaboradorId: null, mostrarTodosSetores: false };

  if (etapaDestino?.ehEtapaTeste) {
    // Primeira vez no teste: sem responsável. Voltando: quem estava nele da última vez, desde que
    // ainda seja do Suporte, senão a opção nem existe na lista.
    const anterior = tarefa?.ultimoResponsavelTesteId ?? null;
    const suporte = colaboradoresDoSuporte(colaboradores);
    return { colaboradorId: suporte.some((col) => col.id === anterior) ? anterior : null, mostrarTodosSetores: false };
  }

  // ETP-08: quem é de outro setor só aparece na lista com "todos os setores". Sem isso, o seletor mostraria
  // "Sem responsável" e enviaria a pessoa (issue #50).
  const sugerir = (colaborador) => ({
    colaboradorId: colaborador.id,
    mostrarTodosSetores: !!tarefa?.setorId && colaborador.setorId !== tarefa.setorId,
  });

  // Voltando para a elaboração: quem desenvolveu na última passagem por ela.
  if (ehEtapaElaboracao(etapaDestino?.nome)) {
    const ultimoDev = tarefa?.ultimoResponsavelElaboracaoId ?? null;
    const dev = ultimoDev != null ? colaboradores.find((col) => col.id === ultimoDev) : null;
    if (dev) return sugerir(dev);
  }

  const atualId = tarefa?.colaboradorResponsavelId ?? null;
  const atual = atualId != null ? colaboradores.find((col) => col.id === atualId) : null;
  if (atual) return sugerir(atual);
  // `colaboradores` são os ativos: quem não está entre eles ficou inativo, e a tarefa vai sem responsável, como o
  // seletor mostra (issue #89). Lista vazia é cadastro não carregado: aí não se tira o responsável de ninguém.
  return { colaboradorId: colaboradores.length === 0 ? atualId : null, mostrarTodosSetores: false };
}

// Valor do seletor que aplica a sugestão de ETP-06 tarefa por tarefa, quando ela não é a mesma
// para todas (ETP-16). Não é id de colaborador.
export const MANTER_SUGERIDO = '__manter';

/** Sugestão de ETP-06 para cada tarefa do diálogo de mover: [{ tarefa, colaboradorId, mostrarTodosSetores }]. */
export function sugestoesDoDialogo(tarefas, etapaDestino, colaboradores) {
  return tarefas.map((t) => ({ tarefa: t, ...responsavelSugerido(t, etapaDestino, colaboradores) }));
}

/**
 * Com que valor o seletor de responsável do diálogo abre (DialogoMoverTarefa).
 * ETP-06: com uma sugestão só (ou a mesma para todas), ela vem selecionada, e a lista abre em
 * "todos os setores" quando a sugestão pede. ETP-16: com sugestões diferentes entre as tarefas,
 * o seletor vem em "Manter o sugerido de cada tarefa" (MANTER_SUGERIDO).
 * `sugestoesIguais` diz se a opção "Manter o sugerido" fica de fora da lista.
 */
export function valorInicialDoSeletor(sugestoes) {
  const sugestoesIguais = sugestoes.every((s) => s.colaboradorId === sugestoes[0]?.colaboradorId);
  if (sugestoesIguais) {
    return {
      colaboradorId: sugestoes[0]?.colaboradorId ?? null,
      mostrarTodosSetores: sugestoes[0]?.mostrarTodosSetores ?? false,
      sugestoesIguais,
    };
  }
  return { colaboradorId: MANTER_SUGERIDO, mostrarTodosSetores: false, sugestoesIguais };
}

/** Setor das opções do seletor: o das tarefas, ou null (todos) quando são de setores diferentes. */
export function setorComumDasTarefas(tarefas) {
  const primeira = tarefas[0] ?? null;
  return tarefas.every((t) => t.setorId === primeira?.setorId) ? primeira?.setorId ?? null : null;
}

/**
 * Opções do seletor de responsável do diálogo de mover. ETP-07: na etapa de teste, só o setor
 * Suporte. ETP-08: nas outras, o setor da tarefa, com a opção de todos os setores. ETP-16: com
 * sugestões diferentes, a primeira opção é "Manter o sugerido de cada tarefa".
 */
export function opcoesDoSeletor({ etapaDestino, colaboradores, setorComum, mostrarTodosSetores, sugestoesIguais }) {
  const moverParaTeste = etapaDestino?.id != null && !!etapaDestino?.ehEtapaTeste;
  const base = moverParaTeste
    ? montarOpcoesSuporte(colaboradores)
    : montarOpcoesColaboradores(colaboradores, setorComum, mostrarTodosSetores);
  return sugestoesIguais ? base : [{ value: MANTER_SUGERIDO, label: 'Manter o sugerido de cada tarefa' }, ...base];
}

/**
 * ETP-07: sem ninguém ativo no setor Suporte, o diálogo de mover para a etapa de teste avisa.
 * Devolve o aviso, ou null quando o destino não é a etapa de teste ou há alguém no Suporte.
 * `colaboradores` são os ativos (colaboradoresAtivos, em opcoesResponsavel.js).
 */
export function avisoSuporteVazio(etapaDestino, colaboradores) {
  const moverParaTeste = etapaDestino?.id != null && !!etapaDestino?.ehEtapaTeste;
  if (!moverParaTeste) return null;
  return colaboradoresDoSuporte(colaboradores).length === 0 ? 'Nenhum colaborador ativo no setor Suporte.' : null;
}

/**
 * O que o diálogo envia ao confirmar: [{ tarefa, colaboradorResponsavelId }]. Com
 * MANTER_SUGERIDO (ETP-16), cada tarefa vai com a própria sugestão (ETP-06); senão, todas com o
 * responsável escolhido.
 */
export function responsaveisEscolhidos(sugestoes, colaboradorId) {
  return sugestoes.map((s) => ({
    tarefa: s.tarefa,
    colaboradorResponsavelId: colaboradorId === MANTER_SUGERIDO ? s.colaboradorId : colaboradorId,
  }));
}
