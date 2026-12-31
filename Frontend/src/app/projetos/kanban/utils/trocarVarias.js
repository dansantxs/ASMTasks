// Trocar o responsável de várias tarefas marcadas de uma vez (ETP-19), em funções puras: o que fica
// de fora e por quê, o seletor de responsável, quando o confirmar habilita e o aviso final. Chamadas
// por kanban/components/DialogoTrocarResponsavelVarias.js, kanban/page.js (handleTrocarVarias) e pelos
// testes (Frontend/testes/casos/executor.js). A gravação de cada tarefa é a da troca de uma só
// (ETP-17, PUT api/projetos/tarefas/{id}/colaborador), em sequência, por moverEmSequencia
// (utils/moverVarias.js; convenção "Ação em lote" em specs/convencoes/codigo.md).
//
// Quem decide é o servidor (RegrasDeMover.Trocar, em Backend/API/Regras/RegrasDeMover.cs): ETP-03, ETP-04
// e ETP-07 aqui são uma cópia para o diálogo riscar o que vai ser recusado (ADR 0003, item 3). Mudou a
// regra lá, mude aqui.

import { montarOpcoesColaboradores, montarOpcoesDoSetorDeTeste } from './opcoesResponsavel';
import { avisoSetorDeTesteVazio, motivoParaNaoMover, setorComumDasTarefas } from './regrasMover';

// ETP-04: em Atendimento a tarefa não tem responsável; o lote não a altera, nem para o administrador.
export const MOTIVO_ATENDIMENTO = 'Em Atendimento a tarefa não tem responsável';
// ETP-07: na etapa de teste, só o setor de teste (ETP-23).
export const MOTIVO_TESTE_SO_SETOR_DE_TESTE = 'Na etapa de teste, só o setor de teste';

const etapaDaTarefa = (tarefa, etapas) => etapas.find((e) => e.id === tarefa.etapaId) ?? null;

// A etapa de teste é reconhecida pela flag do cadastro (ETP-02), e não pelo nome.
const estaNoTeste = (tarefa, etapas) => !!etapaDaTarefa(tarefa, etapas)?.ehEtapaTeste;

/**
 * ETP-19: separa as tarefas marcadas para a troca. Na ordem dos motivos:
 * - ETP-04: em Atendimento (sem etapa), riscada com MOTIVO_ATENDIMENTO, também para o administrador;
 * - ETP-03: com responsável, só ele ou um administrador troca; riscada com o texto de
 *   motivoParaNaoMover ("está com Ana"). O ramo de Atendimento de ETP-15 não se aplica aqui: a tarefa
 *   do Atendimento já saiu no motivo anterior;
 * - ETP-07: com um escolhido fora do setor de teste (`ehSetorTeste` do colaborador), a
 *   tarefa na etapa de teste fica riscada com MOTIVO_TESTE_SO_SETOR_DE_TESTE.
 * As que já estão com o escolhido são ignoradas: não vão em `aEnviar` e não têm motivo (CA-5).
 * `alteraveis` são as que passaram por ETP-04 e ETP-03 (as que o seletor considera); `aEnviar`, as
 * que o lote envia ao confirmar. `motivo` é injetável para os testes, como em separarPorPermissao.
 * Devolve { alteraveis, riscadas: [{ tarefa, motivo }], ignoradas, aEnviar }, na ordem das tarefas.
 */
export function separarParaTrocar(tarefas, { ehAdmin, colaboradorLogadoId, escolhidoId = null, etapas = [], colaboradores = [] }, motivo = motivoParaNaoMover) {
  const alteraveis = [];
  const riscadas = [];
  const ignoradas = [];
  const aEnviar = [];
  const escolhido = escolhidoId == null ? null : colaboradores.find((c) => c.id === escolhidoId) ?? null;
  const escolhidoDoTeste = !!escolhido?.ehSetorTeste;

  for (const tarefa of tarefas) {
    if ((tarefa.etapaId ?? null) === null) {
      riscadas.push({ tarefa, motivo: MOTIVO_ATENDIMENTO });
      continue;
    }
    // etapaDestinoId undefined: a tarefa não muda de etapa (o mesmo que podeMoverTarefa passa).
    const semPermissao = motivo(tarefa, { ehAdmin, colaboradorLogadoId, etapaDestinoId: undefined });
    if (semPermissao) {
      riscadas.push({ tarefa, motivo: semPermissao });
      continue;
    }
    alteraveis.push(tarefa);
    if (escolhidoId == null) {
      aEnviar.push(tarefa);
      continue;
    }
    if (!escolhidoDoTeste && estaNoTeste(tarefa, etapas)) {
      riscadas.push({ tarefa, motivo: MOTIVO_TESTE_SO_SETOR_DE_TESTE });
      continue;
    }
    if (tarefa.colaboradorResponsavelId === escolhidoId) {
      ignoradas.push(tarefa);
      continue;
    }
    aEnviar.push(tarefa);
  }
  return { alteraveis, riscadas, ignoradas, aEnviar };
}

// No lote não há "Sem responsável" (decisão da spec antiga, M02-35): a opção de valor '' sai.
const semOpcaoVazia = (opcoes) => opcoes.filter((o) => o.value !== '');

/**
 * ETP-19: o seletor de responsável do lote, sobre as `alteraveis` (separarParaTrocar). `colaboradores`
 * são os ativos (colaboradoresAtivos, em opcoesResponsavel.js). `mostrarTodosSetores` é a caixinha
 * "Mostrar todos os setores".
 * - ETP-07: todas no teste, só o setor de teste, sem a caixinha; sem ninguém ativo nele, o aviso de
 *   avisoSetorDeTesteVazio;
 * - ETP-08: nenhuma no teste, o setor comum das tarefas, com a caixinha; de setores diferentes (ou sem
 *   setor), todos os setores, sem a caixinha;
 * - misturadas (algumas no teste e outras não), todos os setores, sem a caixinha.
 * Devolve { opcoes, mostrarTodosSetores (o que vale), podeMostrarTodosSetores (a caixinha aparece),
 * aviso }.
 */
export function seletorDaTroca({ alteraveis, etapas = [], colaboradores = [], mostrarTodosSetores = false }) {
  const noTeste = alteraveis.filter((t) => estaNoTeste(t, etapas));
  if (alteraveis.length > 0 && noTeste.length === alteraveis.length) {
    const etapaDeTeste = etapaDaTarefa(noTeste[0], etapas);
    return {
      opcoes: semOpcaoVazia(montarOpcoesDoSetorDeTeste(colaboradores)),
      mostrarTodosSetores: false,
      podeMostrarTodosSetores: false,
      aviso: avisoSetorDeTesteVazio(etapaDeTeste, colaboradores),
    };
  }
  const setorComum = noTeste.length === 0 ? setorComumDasTarefas(alteraveis) : null;
  if (setorComum == null) {
    return {
      opcoes: semOpcaoVazia(montarOpcoesColaboradores(colaboradores, null, true)),
      mostrarTodosSetores: true,
      podeMostrarTodosSetores: false,
      aviso: null,
    };
  }
  return {
    opcoes: semOpcaoVazia(montarOpcoesColaboradores(colaboradores, setorComum, mostrarTodosSetores)),
    mostrarTodosSetores,
    podeMostrarTodosSetores: true,
    aviso: null,
  };
}

/**
 * ETP-19: o confirmar habilita com alguém escolhido e alguma tarefa que não ficou riscada. Desabilitado
 * sem escolhido (M02-33) ou com todas riscadas (decisão P5); habilitado mesmo sem nada a enviar,
 * quando todas as que podem ser alteradas já estão com o escolhido (decisão P7).
 */
export function podeConfirmarTroca({ escolhidoId, aEnviar = [], ignoradas = [] }) {
  return escolhidoId != null && aEnviar.length + ignoradas.length > 0;
}

/**
 * ETP-19: o diálogo inteiro para as tarefas marcadas e o escolhido no seletor, como
 * DialogoTrocarResponsavelVarias o mostra. O escolhido que não está nas opções (por exemplo, depois de
 * desmarcar "Mostrar todos os setores") vale como seletor vazio. Devolve { escolhidoId (o que vale),
 * seletor, alteraveis, riscadas, ignoradas, aEnviar, confirmarHabilitado }.
 */
export function dialogoDaTroca({ tarefas, ehAdmin, colaboradorLogadoId, etapas = [], colaboradores = [], escolhidoId = null, mostrarTodosSetores = false }, motivo = motivoParaNaoMover) {
  const contexto = { ehAdmin, colaboradorLogadoId, etapas, colaboradores };
  const { alteraveis } = separarParaTrocar(tarefas, contexto, motivo);
  const seletor = seletorDaTroca({ alteraveis, etapas, colaboradores, mostrarTodosSetores });
  const valido = escolhidoId != null && seletor.opcoes.some((o) => o.value === String(escolhidoId)) ? escolhidoId : null;
  const separacao = separarParaTrocar(tarefas, { ...contexto, escolhidoId: valido }, motivo);
  return {
    escolhidoId: valido,
    seletor,
    ...separacao,
    confirmarHabilitado: podeConfirmarTroca({ escolhidoId: valido, ...separacao }),
  };
}

/**
 * ETP-19: o aviso final, no molde de avisoFinalDeMoverVarias. `total` conta só as enviadas (as
 * ignoradas não entram, M02-41); `falhas` vem de moverEmSequencia (cada item é a tarefa). Sem nada
 * enviado (todas já estavam com o escolhido, decisão P7), o aviso diz que nada precisou mudar.
 * Devolve { tipo, texto }, com `tipo` 'sucesso', 'info' (nada a mudar), 'erro' (nenhuma trocada) ou
 * 'aviso' (parte trocada).
 */
export function avisoFinalDaTroca({ total, falhas = [], nomeEscolhido }) {
  if (total === 0) {
    return { tipo: 'info', texto: `Nenhuma tarefa precisou mudar: todas já estavam com ${nomeEscolhido}.` };
  }
  const textos = falhas.map(({ item, erro }) => `${item.titulo} (${erro?.message ?? 'erro ao trocar o responsável'})`);
  const trocadas = total - falhas.length;
  if (falhas.length === 0) {
    return {
      tipo: 'sucesso',
      texto: trocadas === 1 ? `1 tarefa passou para ${nomeEscolhido}.` : `${trocadas} tarefas passaram para ${nomeEscolhido}.`,
    };
  }
  if (trocadas === 0) {
    return { tipo: 'erro', texto: `Nenhuma tarefa foi trocada. ${textos.join('; ')}` };
  }
  return {
    tipo: 'aviso',
    texto: `${trocadas} de ${total} passaram para ${nomeEscolhido}. Não foi possível trocar: ${textos.join('; ')}`,
  };
}
