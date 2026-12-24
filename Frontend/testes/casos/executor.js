// Executor dos casos no frontend (ADR 0002, itens 6 e 7): cada ação chama a função pura da regra,
// com a entrada montada do `dado`, e devolve o resultado com as chaves do caso. As funções da regra
// são injetáveis: o teste de M01-03 troca uma delas por uma versão quebrada e confere que um caso falha.
import {
  MANTER_SUGERIDO,
  avisoSuporteVazio,
  motivoParaNaoMover,
  opcoesDoSeletor,
  podeMoverTarefa,
  responsaveisEscolhidos,
  separarPorPermissao,
  setorComumDasTarefas,
  sugestoesDoDialogo,
  valorInicialDoSeletor,
} from '@/app/projetos/kanban/utils/regrasMover';
import { colaboradoresAtivos } from '@/app/projetos/kanban/utils/opcoesResponsavel';
import { avisoFinalDeMoverVarias, moverEmSequencia } from '@/app/projetos/kanban/utils/moverVarias';
import { avisoFinalDaTroca, dialogoDaTroca } from '@/app/projetos/kanban/utils/trocarVarias';
import { acoesDoHistorico } from '@/app/projetos/kanban/utils/acoesDoHistorico';
import {
  ID_SEM_RESPONSAVEL,
  alterarFiltros,
  clientesParaFiltro,
  colaboradoresParaFiltro,
  filtrosIniciais,
  filtrosPadrao,
  parametrosDoKanban,
  projetosAtivosDoKanban,
  temFiltroAtivo,
} from '@/app/projetos/kanban/utils/filtrosKanban';
import { etapasDoQuadro, tarefasPorColuna } from '@/app/projetos/kanban/utils/colunasDoQuadro';
import {
  escolherNoResumo,
  filtrosDoResumo,
  gravarPainelResumo,
  montarResumoDoKanban,
  painelResumoInicial,
} from '@/app/projetos/kanban/utils/resumoKanban';
import { faixasDaColuna } from '@/utils/situacaoTarefa';
import { montarItensAgrupados } from '@/app/relatorios/useItensAgrupados';
import {
  filtrarPorColaborador,
  montarResumo,
  montarSecoes,
  periodoPadrao,
  temposDoItem,
  toIsoEndOfDay,
  toIsoStartOfDay,
  totaisDoResumo,
} from '@/app/relatorios/comissao/regrasComissao';
import { montarCadastro } from './montador';
import { expandirRecorte, montarEntradasDoRelatorio } from './montadorDoRelatorio';
import { serializarGrupos } from '../referencias/serializar';
import { diferencasDeIgualdade, diferencasDeSubconjunto } from './conferir';

export const REGRAS_DO_FRONTEND = {
  motivoParaNaoMover,
  podeMoverTarefa,
  separarPorPermissao,
  faixasDaColuna,
  colaboradoresAtivos,
  sugestoesDoDialogo,
  valorInicialDoSeletor,
  setorComumDasTarefas,
  opcoesDoSeletor,
  avisoSuporteVazio,
  responsaveisEscolhidos,
  moverEmSequencia,
  avisoFinalDeMoverVarias,
  dialogoDaTroca,
  avisoFinalDaTroca,
  acoesDoHistorico,
  filtrosIniciais,
  filtrosPadrao,
  alterarFiltros,
  temFiltroAtivo,
  projetosAtivosDoKanban,
  clientesParaFiltro,
  colaboradoresParaFiltro,
  parametrosDoKanban,
  etapasDoQuadro,
  tarefasPorColuna,
  montarResumoDoKanban,
  filtrosDoResumo,
  escolherNoResumo,
  painelResumoInicial,
  gravarPainelResumo,
  montarItensAgrupados,
  periodoPadrao,
  toIsoStartOfDay,
  toIsoEndOfDay,
  filtrarPorColaborador,
  montarSecoes,
  montarResumo,
  totaisDoResumo,
  temposDoItem,
};

// Partes conferidas por igualdade completa, e não por subconjunto: a saída de referência dos
// Históricos (M01-103, M01-104), que tem de sair igual à guardada antes da extração.
const PARTES_POR_IGUALDADE = {
  montarHistoricoTarefas: ['saida'],
  montarHistoricoAtendimentos: ['saida'],
};

const exigirColaborador = (cadastro, chave) => {
  const col = cadastro.colaboradores[chave];
  if (!col) throw new Error(`quando.por cita "${chave}", que não está no cadastro.`);
  return col;
};

const exigirTarefa = (cadastro, chave) => {
  const tarefa = cadastro.tarefas[chave];
  if (!tarefa) throw new Error(`quando.tarefas cita "${chave}", que não está em dado.tarefas.`);
  return tarefa;
};

const idDoColaborador = (cadastro, chave, onde) => {
  if (chave === null || chave === undefined) return null;
  const col = cadastro.colaboradores[chave];
  if (!col) throw new Error(`${onde} cita o colaborador "${chave}", que não está no cadastro.`);
  return col.id;
};

/** Chave do colaborador pelo id (null fica null). */
const chaveDoColaborador = (cadastro, id) =>
  id == null ? null : Object.keys(cadastro.colaboradores).find((chave) => cadastro.colaboradores[chave].id === id) ?? `#${id}`;

// ETP-20: nos filtros do caso, a opção "Sem responsável" do filtro de colaborador (id 0).
const SEM_RESPONSAVEL = 'semResponsavel';

const chaveDoCliente = (cadastro, id) =>
  Object.keys(cadastro.ids.clientes).find((chave) => cadastro.ids.clientes[chave] === id) ?? `#${id}`;

/** Chave de um item do filtro de colaborador: a do colaborador, ou 'semResponsavel' para o id 0. */
const chaveNoFiltroDeColaborador = (cadastro, id) =>
  id === ID_SEM_RESPONSAVEL ? SEM_RESPONSAVEL : chaveDoColaborador(cadastro, id);

/**
 * Filtros do caso ({ colaboradores, clientes }, com chaves) no formato da página
 * ({ colaboradorIds, clienteIds }). Só as chaves escritas: { clientes: [] } muda só o de cliente.
 */
function filtrosDoCaso(cadastro, filtros, onde) {
  const { colaboradores, clientes, ...resto } = filtros ?? {};
  if (Object.keys(resto).length) {
    throw new Error(`${onde} só tem 'colaboradores' e 'clientes' (não há filtro de Projeto, #38); veio ${Object.keys(resto).join(', ')}.`);
  }
  const resultado = {};
  if (colaboradores !== undefined) {
    resultado.colaboradorIds = colaboradores.map((chave) =>
      chave === SEM_RESPONSAVEL ? ID_SEM_RESPONSAVEL : idDoColaborador(cadastro, chave, onde),
    );
  }
  if (clientes !== undefined) {
    resultado.clienteIds = clientes.map((chave) => {
      if (!(chave in cadastro.ids.clientes)) throw new Error(`${onde} cita o cliente "${chave}", que não está no cadastro.`);
      return cadastro.ids.clientes[chave];
    });
  }
  return resultado;
}

/** Os filtros da página com as chaves do caso. */
const filtrosComChaves = (cadastro, filtros) => ({
  colaboradores: filtros.colaboradorIds.map((id) => chaveNoFiltroDeColaborador(cadastro, id)),
  clientes: filtros.clienteIds.map((id) => chaveDoCliente(cadastro, id)),
});

/** O pedido de GET api/projetos/kanban (URLSearchParams) com as chaves do caso, e os nomes dos parâmetros. */
const pedidoComChaves = (cadastro, params) => ({
  parametros: [...new Set(params.keys())],
  colaboradores: params.getAll('colaboradorIds').map((v) => chaveNoFiltroDeColaborador(cadastro, Number(v))),
  clientes: params.getAll('clienteIds').map((v) => chaveDoCliente(cadastro, Number(v))),
});

/**
 * As tarefas que o quadro recebe de GET api/projetos/kanban com o pedido: as de entao.servidor, se o
 * caso o declara (D8), ou o recorte implícito com os filtros do pedido (projeto ativo e não concluído,
 * cliente e responsável; id 0 = sem responsável), o mesmo que o backend confere
 * (ExecutorDoBackend.RecorteImplicito).
 */
function tarefasDoQuadro(caso, cadastro, params) {
  const declaradas = caso.entao?.servidor?.tarefas;
  const colaboradorIds = params.getAll('colaboradorIds').map(Number);
  const clienteIds = params.getAll('clienteIds').map(Number);
  const projetoPorId = Object.fromEntries(Object.values(cadastro.projetos).map((p) => [p.id, p]));
  return tarefasDoServidor(caso, cadastro, []).filter((tarefa) => {
    if (declaradas) return cadastro.chaveDaTarefa[tarefa.id] in declaradas;
    const projeto = projetoPorId[tarefa.projetoId];
    if (projeto?.concluido || projeto?.ativo === false) return false;
    if (clienteIds.length && !clienteIds.includes(projeto?.clienteId)) return false;
    if (colaboradorIds.length && !colaboradorIds.includes(tarefa.colaboradorResponsavelId ?? ID_SEM_RESPONSAVEL)) return false;
    return true;
  });
}

/**
 * ETP-20: os filtros do quadro no caso: os com que o Kanban abre para `pessoa` (filtrosIniciais) com
 * quando.filtros por cima (o que não está escrito fica como ao abrir), como no filtrarQuadro.
 */
function filtrosDoQuadroNoCaso(caso, cadastro, pessoa, regras) {
  const { filtros } = caso.quando;
  const iniciais = regras.filtrosIniciais(pessoa.id);
  return filtros === undefined ? iniciais : regras.alterarFiltros(iniciais, filtrosDoCaso(cadastro, filtros, 'quando.filtros'));
}

/** Com quando.filtros, o backend lê o Kanban com entao.pedido; sem ele, o caso não diz o que o servidor recebe. */
function exigirPedidoComFiltros(caso) {
  if (caso.quando.filtros !== undefined && caso.entao?.pedido === undefined) {
    throw new Error(`entao.pedido é obrigatório em ${caso.quando.acao} com quando.filtros: é com ele que o backend lê o Kanban.`);
  }
}

/** A chave do caso de uma etapa do cadastro, pelo id. */
const chaveDaEtapa = (cadastro, id) => Object.keys(cadastro.etapas).find((chave) => cadastro.etapas[chave].id === id) ?? `#${id}`;

/**
 * ETP-18: o resumo como kanban/page.js o monta: os filtros do quadro (filtrosDoQuadroNoCaso) passam
 * por filtrosDoResumo, que dá o pedido de GET api/projetos/kanban; as tarefas que vêm com ele (as de
 * entao.servidor, ou o recorte implícito com esse pedido) vão, com as etapas do cadastro, para
 * montarResumoDoKanban. Devolve os filtros do quadro, o pedido e o resumo como a função o devolve.
 */
function resumoDoCaso(caso, cadastro, regras) {
  const pessoa = exigirColaborador(cadastro, caso.quando.por ?? 'adm');
  const filtrosDoQuadro = filtrosDoQuadroNoCaso(caso, cadastro, pessoa, regras);
  const params = regras.parametrosDoKanban(regras.filtrosDoResumo(filtrosDoQuadro));
  const tarefas = tarefasDoQuadro(caso, cadastro, params).map((tarefa) => comElaboracaoIniciada(caso, cadastro, tarefa));
  const resumo = regras.montarResumoDoKanban({ tarefas, etapas: Object.values(cadastro.etapas) });
  return { pessoa, filtrosDoQuadro, params, resumo };
}

/**
 * ETP-09 (D8): o `elaboracaoJaIniciada` que o servidor calcula. Vem de entao.servidor; sem ele, só a
 * tarefa sem nenhum evento no histórico do `dado` fica com false (nunca iniciada). A que tem histórico
 * precisa declará-lo, para o frontend não deduzir o que é do servidor.
 */
function comElaboracaoIniciada(caso, cadastro, tarefa) {
  if (tarefa.elaboracaoJaIniciada !== undefined) return tarefa;
  const chave = cadastro.chaveDaTarefa[tarefa.id];
  if ((cadastro.efetivo.tarefas[chave]?.historico ?? []).length > 0) {
    throw new Error(`entao.servidor.tarefas.${chave}.elaboracaoJaIniciada é obrigatório: a tarefa tem histórico, e é o servidor que o calcula (D8).`);
  }
  return { ...tarefa, elaboracaoJaIniciada: false };
}

// Opções que quando.variacoes pode trocar no filtrarQuadro: só a exibição do nome do cliente, que não
// muda o que o servidor devolve.
const OPCOES_DA_VARIACAO_DO_FILTRO = ['exibicaoNomeCliente'];

// D8 (ADR 0002, item 8): campos que o servidor calcula e o caso declara em entao.servidor.tarefas;
// o frontend os recebe como vieram (colaborador pela chave, trocada pelo id), no lugar do que o
// montador deduz do `dado`. Chave no caso → campo de TarefaKanbanResponse.
const CAMPOS_DO_SERVIDOR = {
  elaboracaoJaIniciada: { campo: 'elaboracaoJaIniciada', valor: (v) => v },
  statusAtual: { campo: 'statusAtual', valor: (v) => v },
  // ETP-06: o último responsável pelo teste e pela elaboração (ProjetosDAO.ObterTarefasKanbanAsync).
  ultimoResponsavelTeste: {
    campo: 'ultimoResponsavelTesteId',
    valor: (v, cadastro) => idDoColaborador(cadastro, v, 'entao.servidor'),
  },
  ultimoResponsavelElaboracao: {
    campo: 'ultimoResponsavelElaboracaoId',
    valor: (v, cadastro) => idDoColaborador(cadastro, v, 'entao.servidor'),
  },
};

// O que o diálogo de mover usa do servidor (ETP-06); obrigatório nas ações do diálogo.
const CAMPOS_DO_DIALOGO = ['ultimoResponsavelTeste', 'ultimoResponsavelElaboracao'];

/** Tarefas do Kanban como o servidor as devolve: as do `dado`, com os campos declarados em entao.servidor. */
function tarefasDoServidor(caso, cadastro, exigidos) {
  const doServidor = caso.entao?.servidor?.tarefas ?? {};
  for (const chave of Object.keys(doServidor)) exigirTarefa(cadastro, chave);
  return Object.entries(cadastro.tarefas).map(([chave, tarefa]) => {
    const declarado = doServidor[chave] ?? {};
    for (const campo of exigidos) {
      if (!(campo in declarado)) {
        throw new Error(`entao.servidor.tarefas.${chave}.${campo} é obrigatório: é o servidor que o calcula (D8).`);
      }
    }
    const extra = Object.fromEntries(
      Object.entries(CAMPOS_DO_SERVIDOR)
        .filter(([doCaso]) => doCaso in declarado)
        .map(([doCaso, { campo, valor }]) => [campo, valor(declarado[doCaso], cadastro)]),
    );
    return { ...tarefa, ...extra };
  });
}

/** As tarefas de quando.tarefas, na ordem, como o servidor as devolve (D8). */
function pacoteDoServidor(caso, cadastro, exigidos) {
  const porChave = Object.fromEntries(
    tarefasDoServidor(caso, cadastro, exigidos).map((tarefa) => [cadastro.chaveDaTarefa[tarefa.id], tarefa]),
  );
  return (caso.quando.tarefas ?? []).map((chave) => {
    exigirTarefa(cadastro, chave);
    return porChave[chave];
  });
}

/**
 * As tarefas que o pedido falso do lote recusa, com a mensagem de cada uma: entao.servidor.recusas, as
 * que o servidor de fato dá (conferidas pelo backend), ou quando.recusadas, simuladas só no frontend.
 */
function recusasDoLote(caso, cadastro) {
  const { recusadas } = caso.quando;
  const doServidor = caso.entao?.servidor?.recusas;
  if (recusadas !== undefined && doServidor !== undefined) {
    throw new Error('Use entao.servidor.recusas (as mensagens do servidor) ou quando.recusadas (simuladas), não os dois.');
  }
  const recusas = doServidor ?? recusadas ?? {};
  for (const chave of Object.keys(recusas)) exigirTarefa(cadastro, chave);
  return recusas;
}

/** Etapa de destino como o QuadroKanban a passa ao diálogo: a do cadastro, ou a coluna Atendimento (null). */
function etapaDestinoDe(cadastro, para) {
  if (para === null || para === undefined) return { id: null, nome: 'Atendimento' };
  const etapa = cadastro.etapas[para];
  if (!etapa) throw new Error(`quando.para cita a etapa "${para}", que não está no cadastro.`);
  return etapa;
}

/**
 * O diálogo de mover (DialogoMoverTarefa) ao abrir com estas tarefas, para esta etapa e com os
 * colaboradores que o quadro passa (os ativos). Só chama as funções de regrasMover.js que o
 * componente chama, na mesma ordem.
 */
function abrirDialogo(tarefas, etapaDestino, cadastro, regras) {
  if (tarefas.length === 0) throw new Error('O diálogo de mover não abre sem tarefas.');
  const colaboradores = regras.colaboradoresAtivos(Object.values(cadastro.colaboradores));
  const sugestoes = regras.sugestoesDoDialogo(tarefas, etapaDestino, colaboradores);
  const inicial = regras.valorInicialDoSeletor(sugestoes);
  const opcoes = regras.opcoesDoSeletor({
    etapaDestino,
    colaboradores,
    setorComum: regras.setorComumDasTarefas(tarefas),
    mostrarTodosSetores: inicial.mostrarTodosSetores,
    sugestoesIguais: inicial.sugestoesIguais,
  });
  const manter = inicial.colaboradorId === MANTER_SUGERIDO;
  // O Combobox recebe o id em texto ('' = "Sem responsável").
  const valor = manter ? MANTER_SUGERIDO : inicial.colaboradorId != null ? String(inicial.colaboradorId) : '';
  const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
  return {
    sugestoes,
    inicial,
    resultado: {
      tarefas: tarefas.map(chave),
      sugeridos: Object.fromEntries(sugestoes.map((s) => [chave(s.tarefa), chaveDoColaborador(cadastro, s.colaboradorId)])),
      seletor: {
        responsavel: manter ? null : chaveDoColaborador(cadastro, inicial.colaboradorId),
        manterSugeridoDeCadaTarefa: manter,
        mostrarTodosSetores: inicial.mostrarTodosSetores,
        rotulo: opcoes.find((o) => o.value === valor)?.label ?? null,
      },
      opcoes: opcoes
        .filter((o) => o.value !== '' && o.value !== MANTER_SUGERIDO)
        .map((o) => chaveDoColaborador(cadastro, Number(o.value))),
      aviso: regras.avisoSuporteVazio(etapaDestino, colaboradores),
    },
  };
}

/**
 * ETP-19: o diálogo de trocar o responsável das marcadas (DialogoTrocarResponsavelVarias) aberto por
 * quando.por com quando.tarefas (na ordem do quadro), com os colaboradores que o quadro passa (os
 * ativos), quando.responsavel escolhido no seletor (ausente = o seletor como abre, vazio) e
 * quando.mostrarTodosSetores (a caixinha). Chama dialogoDaTroca (trocarVarias.js), a mesma função do
 * componente. O caso não pode escolher alguém que o seletor não oferece.
 */
function dialogoDaTrocaNoCaso(caso, cadastro, regras) {
  const { por, mostrarTodosSetores = false } = caso.quando;
  if (!por) throw new Error(`quando.por é obrigatório em ${caso.quando.acao}.`);
  const pessoa = exigirColaborador(cadastro, por);
  const tarefas = pacoteDoServidor(caso, cadastro, []);
  if (tarefas.length === 0) throw new Error('O diálogo de trocar o responsável não abre sem tarefas marcadas (quando.tarefas).');
  const colaboradores = regras.colaboradoresAtivos(Object.values(cadastro.colaboradores));
  const escolhidoId = 'responsavel' in caso.quando ? idDoColaborador(cadastro, caso.quando.responsavel, 'quando.responsavel') : null;
  const dialogo = regras.dialogoDaTroca(
    {
      tarefas,
      ehAdmin: pessoa.ehAdministrador,
      colaboradorLogadoId: pessoa.id,
      etapas: Object.values(cadastro.etapas),
      colaboradores,
      escolhidoId,
      mostrarTodosSetores,
    },
    regras.motivoParaNaoMover,
  );
  if (escolhidoId != null && dialogo.escolhidoId !== escolhidoId) {
    throw new Error(`quando.responsavel cita "${caso.quando.responsavel}", que o seletor não oferece: não há quem escolher.`);
  }
  const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
  return {
    dialogo,
    escolhido: escolhidoId == null ? null : colaboradores.find((c) => c.id === escolhidoId),
    resultado: {
      tarefas: tarefas.map(chave),
      riscadas: dialogo.riscadas.map(({ tarefa, motivo }) => ({ tarefa: chave(tarefa), motivo })),
      responsavel: chaveDoColaborador(cadastro, dialogo.escolhidoId),
      opcoes: dialogo.seletor.opcoes.filter((o) => o.value !== '').map((o) => chaveDoColaborador(cadastro, Number(o.value))),
      semResponsavel: dialogo.seletor.opcoes.some((o) => o.value === ''),
      mostrarTodosSetores: dialogo.seletor.mostrarTodosSetores,
      podeMostrarTodosSetores: dialogo.seletor.podeMostrarTodosSetores,
      aviso: dialogo.seletor.aviso,
      confirmarHabilitado: dialogo.confirmarHabilitado,
    },
  };
}

// Instante dado aos eventos de uma tarefa na linha do tempo do trocarVarias: a troca de uma tarefa
// grava o P e o A no mesmo instante (ProjetosController.TrocarColaborador, `agora`; os casos do
// trocarResponsavel do M01 conferem historicoNoMesmoInstante).
const INSTANTE_DA_TROCA = '2026-12-24T10:00:00';

/**
 * ETP-19, ETP-17: a linha do tempo do detalhe da tarefa (acoesDoHistorico, a mesma função do
 * DialogoVisualizarTarefa) com os eventos que o servidor devolve depois do lote (entao.servidor.historicos,
 * conferidos pelo backend), cada um com o nome do colaborador e de quem fez, como a API os devolve.
 * Devolve { <chave>: [frase] }, da ação mais recente para a mais antiga.
 */
function linhaDoTempoDoCaso(caso, cadastro, regras) {
  const historicos = caso.entao?.servidor?.historicos;
  if (historicos === undefined) {
    if ('linhaDoTempo' in (caso.entao ?? {})) {
      throw new Error('entao.linhaDoTempo usa entao.servidor.historicos (os eventos que a API devolve depois do lote), que o caso não declara.');
    }
    return {};
  }
  const colaborador = (chave) => {
    if (chave == null) return null;
    const col = cadastro.colaboradores[chave];
    if (!col) throw new Error(`entao.servidor.historicos cita o colaborador "${chave}", que não está no cadastro.`);
    return col;
  };
  let id = 0;
  return Object.fromEntries(
    Object.entries(historicos).map(([chaveTarefa, eventos]) => {
      exigirTarefa(cadastro, chaveTarefa);
      const daApi = eventos.map((evento) => {
        const col = colaborador(evento.colaborador);
        const quem = colaborador(evento.realizadoPor);
        const etapa = evento.etapa == null ? null : cadastro.etapas[evento.etapa];
        id += 1;
        return {
          id,
          tipo: evento.tipo,
          colaboradorId: col?.id ?? null,
          colaboradorNome: col?.nome ?? null,
          etapaId: etapa?.id ?? null,
          etapaNome: etapa?.nome ?? null,
          observacao: evento.observacao ?? null,
          realizadoPorColaboradorId: quem?.id ?? null,
          realizadoPorColaboradorNome: quem?.nome ?? null,
          dataHoraAcao: INSTANTE_DA_TROCA,
        };
      });
      return [chaveTarefa, regras.acoesDoHistorico(daApi).map((acao) => acao.frase)];
    }),
  );
}

/** Data local sem fuso ('2026-11-05T10:00:00'), como o caso a escreve; null fica null. */
const dataLocal = (valor) => {
  if (valor == null) return null;
  const d = valor instanceof Date ? valor : new Date(valor);
  const p = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
};

/** Chave do item do relatório: a da tarefa ou a do atendimento ('atendimento-<id>'). */
function chaveDoItem(cadastro, grupo) {
  if (grupo.itemTipo === 'atendimento') {
    const id = Number(String(grupo.tarefaId).replace('atendimento-', ''));
    return Object.keys(cadastro.ids.atendimentos).find((chave) => cadastro.ids.atendimentos[chave] === id) ?? `#${grupo.tarefaId}`;
  }
  return cadastro.chaveDaTarefa[grupo.tarefaId] ?? `#${grupo.tarefaId}`;
}

/**
 * Um item do relatório com as chaves do caso (formato da parte 'itens' em caso.schema.json). 'tempos'
 * é a linha de tempos que a visão Detalhada mostra (regrasComissao.temposDoItem, COM-09).
 */
function itemDoCaso(cadastro, grupo, regras) {
  const colaborador = (id) => chaveDoColaborador(cadastro, id);
  return {
    tipo: grupo.itemTipo,
    // O nome do cliente como a tela o mostra, conforme a configuração "Exibição do nome do cliente".
    cliente: grupo.clienteNome,
    desenvolvedor: colaborador(grupo.desenvolvedorId),
    aprovador: colaborador(grupo.aprovadorId),
    linhas: grupo.itens.map((linha) => ({
      etapa: linha.etapaNome,
      colaborador: colaborador(linha.colaboradorId),
      data: dataLocal(linha.rawDataHoraAcao),
      observacao: linha.observacao?.trim() ? linha.observacao : null,
    })),
    previsto: { execucao: grupo.execucaoPrevistaMin, teste: grupo.testePrevistoMin },
    realizado: { execucao: grupo.execucaoRealizadaMin, teste: grupo.testeRealizadoMin },
    duracaoAgendada: grupo.duracaoAgendadaMin ?? 0,
    tempos: regras.temposDoItem(grupo),
  };
}

const TIPOS_DO_RELATORIO = ['todos', 'tarefa', 'atendimento', 'teste'];

/** O Histórico (de Tarefas ou de Atendimentos) montado com as opções da tela; a saída serializada. */
function montarHistorico(caso, cadastro, regras, opcoesDaTela) {
  const recorte = expandirRecorte(cadastro.efetivo, caso.quando.servidor ?? {});
  const entradas = montarEntradasDoRelatorio(cadastro, recorte);
  const { grupos } = regras.montarItensAgrupados({
    ...opcoesDaTela(entradas),
    exibicaoNomeCliente: caso.quando.exibicaoNomeCliente ?? 'razaoSocial',
    somenteConcluidas: false,
  });
  return { saida: serializarGrupos(grupos) };
}

// Opções da tela que quando.variacoes pode trocar (gerarComissao). Nenhuma muda o que o servidor
// devolve (COM-02: tipo e colaborador não restringem a busca), então o recorte é o mesmo em todas.
const OPCOES_DA_VARIACAO = ['tipo', 'colaborador', 'ordem', 'direcao', 'totalizarPor', 'exibicaoNomeCliente'];

/**
 * COM-02 a COM-21: o Relatório de Comissão gerado com as opções de `quando`, como comissao/page.js o
 * monta: os limites do período enviados ao servidor (toIsoStartOfDay/toIsoEndOfDay), os itens de
 * montarItensAgrupados com o recorte da comissão (só o que chegou na etapa final), o filtro de
 * colaborador, as seções e o Resumo de regrasComissao.js. O que o servidor devolve (quais tarefas e
 * eventos, se a elaboração já tinha começado em cada evento, os tempos realizados, quais conclusões de
 * atendimento) vem de entao.servidor (D8), conferido pelo backend; sem ele, o recorte implícito.
 */
function relatorioDaComissao(caso, quando, cadastro, regras) {
  const {
    periodo,
    tipo = 'todos',
    colaborador = null,
    ordem = 'cliente',
    direcao = 'asc',
    totalizarPor = 'elaboracao',
    exibicaoNomeCliente = 'razaoSocial',
  } = quando;
  if (!periodo?.inicio || !periodo?.fim) throw new Error('quando.periodo { inicio, fim } é obrigatório em gerarComissao.');
  if (!TIPOS_DO_RELATORIO.includes(tipo)) throw new Error(`quando.tipo "${tipo}" não é um dos tipos do relatório.`);

  const pedido = { dataInicio: regras.toIsoStartOfDay(periodo.inicio), dataFim: regras.toIsoEndOfDay(periodo.fim) };
  const recorte = expandirRecorte(cadastro.efetivo, caso.entao?.servidor ?? {});
  const entradas = montarEntradasDoRelatorio(cadastro, recorte, { tiposDeAtendimento: ['C'] });

  const base = regras.montarItensAgrupados({
    ...entradas,
    exibicaoNomeCliente,
    somenteConcluidas: true,
    inicioPeriodo: pedido.dataInicio,
    tipoItem: tipo,
  });
  const colaboradorIdFiltro = idDoColaborador(cadastro, colaborador, 'quando.colaborador');
  const gruposVisiveis = regras.filtrarPorColaborador(base.grupos, colaboradorIdFiltro);
  const secoes = regras.montarSecoes({
    gruposVisiveis,
    creditoDoGrupo: base.creditoDoGrupo,
    colaboradorNomePorId: base.colaboradorNomePorId,
    sortConfig: { ordem, direction: direcao },
  });
  const resumo = regras.montarResumo({
    grupos: base.grupos,
    gruposVisiveis,
    tipoItemBase: base.tipoItemBase,
    creditoPorTeste: base.creditoPorTeste,
    colaboradorIdFiltro,
    totalizarPor,
  });
  const totais = regras.totaisDoResumo(resumo);

  const itens = {};
  for (const grupo of gruposVisiveis) {
    const chave = chaveDoItem(cadastro, grupo);
    itens[chave] = itemDoCaso(cadastro, grupo, regras);
  }
  return {
    // COM-02 (issue #52): o texto exatamente como vai ao servidor, sem reinterpretar. Passá-lo por
    // dataLocal converteria um valor em UTC ('...Z') de volta à hora local e esconderia o desvio.
    pedido: { dataInicio: pedido.dataInicio, dataFim: pedido.dataFim },
    entram: gruposVisiveis.map((grupo) => chaveDoItem(cadastro, grupo)).sort(),
    itens,
    // COM-19: as chaves na ordem da seção e o número que a tela mostra antes de cada item.
    secoes: secoes.map((secao) => ({
      colaborador: chaveDoColaborador(cadastro, secao.colaboradorId),
      itens: secao.grupos.map((grupo) => chaveDoItem(cadastro, grupo)),
      numeros: secao.grupos.map((grupo) => grupo.numero),
    })),
    resumo: {
      linhas: resumo.map((linha) => ({
        colaborador: chaveDoColaborador(cadastro, linha.colaboradorId),
        total: linha.total,
        minutos: linha.minutos,
      })),
      total: totais,
    },
  };
}

/** Um localStorage falso, em memória, com getItem e setItem (o executor roda em `node`). */
function armazenamentoFalso() {
  const itens = new Map();
  return {
    getItem: (chave) => (itens.has(chave) ? itens.get(chave) : null),
    setItem: (chave, valor) => itens.set(chave, String(valor)),
  };
}

/**
 * ETP-18: o navegador antes de voltar ao Kanban: um armazenamento falso em que o painel foi aberto
 * ('abrir') e fechado ('fechar') na ordem de quando.painelAntes, por gravarPainelResumo, como a página
 * grava a cada clique. Sem quando.painelAntes, o navegador nunca guardou nada.
 */
function armazenamentoDoPainel(caso, regras) {
  const { painelAntes = [] } = caso.quando;
  if (!Array.isArray(painelAntes) || painelAntes.some((passo) => passo !== 'abrir' && passo !== 'fechar')) {
    throw new Error('quando.painelAntes é uma lista de "abrir" e "fechar".');
  }
  const armazenamento = armazenamentoFalso();
  for (const passo of painelAntes) regras.gravarPainelResumo(armazenamento, passo === 'abrir');
  return armazenamento;
}

/**
 * ETP-18: quando.variacoes do abrirKanban: cada uma é { painelGuardado }, o texto que o navegador tem
 * guardado, tal qual (sem passar por gravarPainelResumo), para conferir o valor inválido.
 */
function painelComValorGuardado(caso, regras) {
  return caso.quando.variacoes.map((variacao) => {
    const { painelGuardado, ...resto } = variacao;
    if (typeof painelGuardado !== 'string' || Object.keys(resto).length) {
      throw new Error('No abrirKanban, cada item de quando.variacoes é { painelGuardado: "<texto>" }.');
    }
    return { painelResumoAberto: regras.painelResumoInicial({ getItem: () => painelGuardado }) };
  });
}

/** ETP-01: a chave de cada coluna do quadro na parte 'cartoes': a da etapa, ou 'atendimento'. */
const ATENDIMENTO = 'atendimento';

const ACOES = {
  // ETP-20: o Kanban aberto por quando.por: os filtros com que a página começa (filtrosIniciais), o
  // "Limpar filtros" visível ou não e o pedido de GET api/projetos/kanban (parametrosDoKanban, que
  // api/kanban.js usa). O que o servidor devolve com esse pedido é do backend (`servidor`, `quadro`).
  abrirKanban(caso, cadastro, regras) {
    const { por } = caso.quando;
    if (!por) throw new Error('quando.por é obrigatório em abrirKanban.');
    const pessoa = exigirColaborador(cadastro, por);
    const filtros = regras.filtrosIniciais(pessoa.id);
    return {
      filtros: filtrosComChaves(cadastro, filtros),
      limparVisivel: regras.temFiltroAtivo(filtros, { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id }),
      pedido: pedidoComChaves(cadastro, regras.parametrosDoKanban(filtros)),
      painelResumoAberto: regras.painelResumoInicial(armazenamentoDoPainel(caso, regras)),
      ...(caso.quando.variacoes ? { variacoes: painelComValorGuardado(caso, regras) } : {}),
    };
  },

  // ETP-20: uma mudança na barra de filtros do Kanban, como kanban/page.js e FiltrosKanban.js a fazem.
  // Parte de quando.filtros (ausente = os filtros com que o quadro abre; o que não está escrito fica como
  // ao abrir) e aplica quando.escolher (o que a barra muda, por alterarFiltros) ou quando.limpar ("Limpar
  // filtros", filtrosPadrao); sem nenhum dos dois, nada muda. Depois: o
  // pedido, as opções do filtro de colaborador (a cascata, colaboradoresParaFiltro, com as tarefas que
  // o quadro recebe e os projetos de GET api/projetos), as do filtro de cliente (clientesParaFiltro,
  // com quando.exibicaoNomeCliente) e o "Limpar filtros" antes e depois.
  filtrarQuadro(caso, cadastro, regras) {
    const { por, filtros, escolher, limpar = false, exibicaoNomeCliente = 'razaoSocial', variacoes } = caso.quando;
    if (!por) throw new Error('quando.por é obrigatório em filtrarQuadro.');
    if (limpar && escolher !== undefined) {
      throw new Error('filtrarQuadro aceita quando.escolher (a mudança na barra) ou quando.limpar: true, não os dois.');
    }
    const pessoa = exigirColaborador(cadastro, por);
    const contexto = { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id };

    const antes = filtros === undefined
      ? regras.filtrosIniciais(pessoa.id)
      : regras.alterarFiltros(regras.filtrosIniciais(pessoa.id), filtrosDoCaso(cadastro, filtros, 'quando.filtros'));
    // Sem escolher nem limpar, a barra fica como está (a pessoa só abre um dos filtros, M02-65).
    const novos = limpar ? regras.filtrosPadrao(contexto) : filtrosDoCaso(cadastro, escolher ?? {}, 'quando.escolher');
    const depois = regras.alterarFiltros(antes, novos);

    const params = regras.parametrosDoKanban(depois);
    const projetosAtivos = regras.projetosAtivosDoKanban(Object.values(cadastro.projetos));
    const opcoesDeColaborador = (filtrosDoQuadro) =>
      regras
        .colaboradoresParaFiltro({
          colaboradores: Object.values(cadastro.colaboradores),
          tarefas: tarefasDoQuadro(caso, cadastro, regras.parametrosDoKanban(filtrosDoQuadro)),
          projetosAtivos,
          clienteIds: filtrosDoQuadro.clienteIds,
        })
        .map((item) => chaveNoFiltroDeColaborador(cadastro, item.id));
    const opcoesCliente = (exibicao) =>
      regras
        .clientesParaFiltro(Object.values(cadastro.clientes), projetosAtivos, exibicao)
        .map((cliente) => ({ cliente: chaveDoCliente(cadastro, cliente.id), nome: cliente.nome }));

    const resultado = {
      filtros: filtrosComChaves(cadastro, depois),
      pedido: pedidoComChaves(cadastro, params),
      opcoesColaboradorAntes: opcoesDeColaborador(antes),
      opcoesColaborador: opcoesDeColaborador(depois),
      opcoesCliente: opcoesCliente(exibicaoNomeCliente),
      limparVisivelAntes: regras.temFiltroAtivo(antes, contexto),
      limparVisivel: regras.temFiltroAtivo(depois, contexto),
    };
    if (variacoes === undefined) return resultado;
    if (!Array.isArray(variacoes) || variacoes.length === 0) {
      throw new Error('quando.variacoes, quando existe, é uma lista com as opções trocadas.');
    }
    return {
      ...resultado,
      variacoes: variacoes.map((variacao, i) => {
        const invalidas = Object.keys(variacao ?? {}).filter((chave) => !OPCOES_DA_VARIACAO_DO_FILTRO.includes(chave));
        if (invalidas.length) {
          throw new Error(`quando.variacoes[${i}] troca ${invalidas.join(', ')}; só vale ${OPCOES_DA_VARIACAO_DO_FILTRO.join(', ')}.`);
        }
        return { opcoesCliente: opcoesCliente(variacao.exibicaoNomeCliente ?? exibicaoNomeCliente) };
      }),
    };
  },

  // COM-01: o relatório aberto em quando.hoje ('AAAA-MM-DD'): o período com que os campos de data
  // começam, pela mesma função que comissao/page.js chama (regrasComissao.periodoPadrao).
  abrirComissao(caso, _cadastro, regras) {
    const { hoje } = caso.quando;
    if (!/^\d{4}-\d{2}-\d{2}$/.test(hoje ?? '')) throw new Error('quando.hoje é obrigatório em abrirComissao (AAAA-MM-DD).');
    return { periodo: regras.periodoPadrao(new Date(`${hoje}T12:00:00`)) };
  },

  // COM-02 a COM-21: o Relatório de Comissão gerado (relatorioDaComissao) e, com quando.variacoes,
  // gerado de novo com cada troca de opção; a parte 'variacoes' traz um resultado por troca, na ordem.
  gerarComissao(caso, cadastro, regras) {
    const resultado = relatorioDaComissao(caso, caso.quando, cadastro, regras);
    const { variacoes } = caso.quando;
    if (variacoes === undefined) return resultado;
    if (!Array.isArray(variacoes) || variacoes.length === 0) {
      throw new Error('quando.variacoes, quando existe, é uma lista com as opções trocadas de cada nova geração.');
    }
    // O mesmo relatório gerado de novo com as opções da tela trocadas (ordem, direção, totalizar por,
    // exibição do nome do cliente, tipo, colaborador). O período não muda: o recorte do servidor é um só.
    return {
      ...resultado,
      variacoes: variacoes.map((variacao, i) => {
        const invalidas = Object.keys(variacao ?? {}).filter((chave) => !OPCOES_DA_VARIACAO.includes(chave));
        if (invalidas.length) {
          throw new Error(`quando.variacoes[${i}] troca ${invalidas.join(', ')}; só valem ${OPCOES_DA_VARIACAO.join(', ')}.`);
        }
        return relatorioDaComissao(caso, { ...caso.quando, ...variacao }, cadastro, regras);
      }),
    };
  },

  // M01-103: o Histórico de Tarefas, visão Agrupada, como projetos-historico/page.js chama o hook.
  montarHistoricoTarefas(caso, cadastro, regras) {
    return montarHistorico(caso, cadastro, regras, (e) => ({
      registrosTarefa: e.registrosTarefa,
      colaboradores: e.colaboradores,
      clientes: e.clientes,
      etapas: e.etapas,
      tipoItem: 'tarefa',
    }));
  },

  // M01-104: o Histórico de Atendimentos, visão Agrupada, como atendimentos-historico/page.js chama o hook.
  montarHistoricoAtendimentos(caso, cadastro, regras) {
    return montarHistorico(caso, cadastro, regras, (e) => ({
      eventosAtendimento: e.eventosAtendimento,
      atendimentos: e.atendimentos,
      colaboradores: e.colaboradores,
      clientes: e.clientes,
      tipoItem: 'atendimento',
    }));
  },

  // ETP-18: o resumo aberto por quando.por (ausente = adm), com o quadro filtrado por quando.filtros
  // (ausente = como o quadro abre): resumoDoCaso, com filtrosDoResumo (segue o filtro de cliente e
  // ignora o de colaborador) e montarResumoDoKanban. 'pedido' é o que a leitura do resumo envia; as
  // tarefas vêm de entao.servidor ou do recorte implícito com esse pedido, e o backend confere as duas
  // coisas (`servidor`, `quadro`), lendo com entao.pedido, obrigatório com quando.filtros.
  abrirResumo(caso, cadastro, regras) {
    exigirPedidoComFiltros(caso);
    const { params, resumo } = resumoDoCaso(caso, cadastro, regras);
    const { colunas, linhas, totais, mensagem } = resumo;
    const celulasComChaves = (celulas) =>
      Object.fromEntries(
        celulas.map((celula, i) => [
          chaveDaEtapa(cadastro, colunas[i].id),
          {
            quantidade: celula.quantidade,
            texto: celula.texto,
            divisao: celula.divisao ? celula.divisao.map((f) => ({ faixa: f.titulo, quantidade: f.quantidade })) : null,
          },
        ]),
      );
    return {
      pedido: pedidoComChaves(cadastro, params),
      colunas: colunas.map((coluna) => chaveDaEtapa(cadastro, coluna.id)),
      linhas: linhas.map((linha) => ({
        colaborador: chaveNoFiltroDeColaborador(cadastro, linha.colaboradorId),
        nome: linha.nome,
        celulas: celulasComChaves(linha.celulas),
        total: linha.total,
      })),
      totais: totais ? { celulas: celulasComChaves(totais.celulas), total: totais.total } : null,
      mensagem,
    };
  },

  // ETP-18 (decisão P4): com o resumo aberto (o mesmo do abrirResumo), a pessoa clica no nome de
  // quando.escolher (chave do colaborador, ou 'semResponsavel'), que precisa ser uma linha do resumo.
  // escolherNoResumo (resumoKanban.js) dá os filtros do quadro depois do clique, que a página aplica
  // por alterarFiltros (handleAlterarFiltros), e o painel depois do clique.
  escolherNoResumo(caso, cadastro, regras) {
    const { escolher } = caso.quando;
    if (escolher === undefined) throw new Error('quando.escolher (a chave do colaborador clicado, ou semResponsavel) é obrigatório em escolherNoResumo.');
    const id = escolher === SEM_RESPONSAVEL ? ID_SEM_RESPONSAVEL : idDoColaborador(cadastro, escolher, 'quando.escolher');
    const { filtrosDoQuadro, resumo } = resumoDoCaso(caso, cadastro, regras);
    if (!resumo.linhas.some((linha) => linha.colaboradorId === id)) {
      throw new Error(`quando.escolher cita "${escolher}", que não tem linha no resumo: não há em que clicar.`);
    }
    const escolha = regras.escolherNoResumo(filtrosDoQuadro, id);
    const depois = regras.alterarFiltros(filtrosDoQuadro, escolha.filtros);
    return {
      filtros: filtrosComChaves(cadastro, depois),
      painelAberto: escolha.painelAberto,
    };
  },

  // ETP-03, ETP-15 (e ETP-16 com várias): o que o quadro faz ao soltar as tarefas arrastadas numa
  // coluna. QuadroKanban.handleDragEnd e este executor chamam a mesma função, separarPorPermissao
  // (regrasMover.js), com motivoParaNaoMover injetável. 'arrastaveis' é o cartão que a coluna deixa
  // arrastar (ColunaKanban → podeMoverTarefa).
  arrastar(caso, cadastro, regras) {
    if (caso.entao && 'servidor' in caso.entao) {
      throw new Error('arrastar ainda não usa entao.servidor como entrada no frontend (M01d); o recorte é o implícito do dado.');
    }
    const { por, tarefas: chaves = [], para } = caso.quando;
    const pessoa = exigirColaborador(cadastro, por);
    let etapaDestinoId = null;
    if (para !== null && para !== undefined) {
      etapaDestinoId = cadastro.etapas[para]?.id;
      if (etapaDestinoId === undefined) throw new Error(`quando.para cita a etapa "${para}", que não está no cadastro.`);
    }

    const contexto = { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id };
    const pacote = chaves.map((chave) => exigirTarefa(cadastro, chave));
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    const arrastaveis = pacote.filter((tarefa) => regras.podeMoverTarefa(tarefa, contexto)).map(chave);

    const { liberadas, bloqueadas, paraConfirmarAtendimento } = regras.separarPorPermissao(
      pacote,
      { ...contexto, etapaDestinoId },
      regras.motivoParaNaoMover,
    );
    return {
      arrastaveis,
      liberadas: liberadas.map(chave),
      bloqueadas: bloqueadas.map(({ tarefa, motivo }) => ({ tarefa: chave(tarefa), motivo })),
      paraConfirmarAtendimento: paraConfirmarAtendimento.map(chave),
    };
  },

  // ETP-09: o Kanban carregado. Cada coluna recebe as tarefas da etapa dela (QuadroKanban agrupa pelo
  // etapaId, Atendimento = null) e o ColunaKanban separa as faixas com faixasDaColuna
  // (situacaoTarefa.js), a mesma função que este executor chama. 'reservadas' são as tarefas da
  // faixa "Reservado", na ordem das chaves do cadastro e das tarefas. O `elaboracaoJaIniciada` vem de
  // entao.servidor (D8), conferido pelo backend contra GET api/projetos/kanban.
  //
  // Com quando.filtros (M02-23), o quadro é lido com os filtros que a página monta (filtrosDoQuadroNoCaso
  // e parametrosDoKanban, parte 'pedido'), as tarefas vêm como no abrirResumo (entao.servidor ou o
  // recorte implícito com o pedido) e 'cartoes' conta os cartões de cada coluna. Sem quando.filtros,
  // como no M01: todas as tarefas do `dado`, com o `elaboracaoJaIniciada` declarado.
  carregarKanban(caso, cadastro, regras) {
    const comFiltros = caso.quando.filtros !== undefined;
    exigirPedidoComFiltros(caso);
    let tarefas;
    let params = null;
    if (comFiltros) {
      const pessoa = exigirColaborador(cadastro, caso.quando.por ?? 'adm');
      params = regras.parametrosDoKanban(filtrosDoQuadroNoCaso(caso, cadastro, pessoa, regras));
      tarefas = tarefasDoQuadro(caso, cadastro, params).map((tarefa) => comElaboracaoIniciada(caso, cadastro, tarefa));
    } else {
      tarefas = tarefasDoServidor(caso, cadastro, ['elaboracaoJaIniciada']);
    }
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    // Como o QuadroKanban: Atendimento e as etapas do quadro, com as tarefas de cada coluna
    // (colunasDoQuadro.js).
    const colunas = [{ id: null, nome: 'Atendimento' }, ...regras.etapasDoQuadro(Object.values(cadastro.etapas))];
    const porColuna = regras.tarefasPorColuna(tarefas, colunas);
    const reservadas = colunas.flatMap((coluna) => {
      const daColuna = porColuna.get(coluna.id) ?? [];
      const faixas = regras.faixasDaColuna({ titulo: coluna.nome, tarefas: daColuna, isAtendimento: coluna.id === null });
      return (faixas?.find((faixa) => faixa.chave === 'reservado')?.tarefas ?? []).map(chave);
    });
    const cartoes = Object.fromEntries(
      colunas.map((coluna) => [coluna.id === null ? ATENDIMENTO : chaveDaEtapa(cadastro, coluna.id), (porColuna.get(coluna.id) ?? []).length]),
    );
    return { reservadas, cartoes, ...(params ? { pedido: pedidoComChaves(cadastro, params) } : {}) };
  },

  // ETP-06, ETP-07 (e ETP-16 com várias): o diálogo de mover ao abrir com quando.tarefas para
  // quando.para. O último responsável pelo teste e pela elaboração vem de entao.servidor (D8),
  // obrigatório para cada tarefa do caso, conferido pelo backend contra GET api/projetos/kanban.
  abrirDialogoMover(caso, cadastro, regras) {
    const etapaDestino = etapaDestinoDe(cadastro, caso.quando.para);
    const tarefas = pacoteDoServidor(caso, cadastro, CAMPOS_DO_DIALOGO);
    const { resultado } = abrirDialogo(tarefas, etapaDestino, cadastro, regras);
    return {
      sugeridos: resultado.sugeridos,
      seletor: resultado.seletor,
      opcoes: resultado.opcoes,
      aviso: resultado.aviso,
    };
  },

  // ETP-16: arrastar as tarefas marcadas para uma etapa e confirmar o diálogo. Como o quadro:
  // separarPorPermissao (QuadroKanban.handleDragEnd), o diálogo com as liberadas e as bloqueadas
  // (DialogoMoverTarefa), responsaveisEscolhidos ao confirmar e moverEmSequencia com o aviso final
  // (page.handleMoverVarias). O pedido de mover é falso: anota o que seria enviado e recusa as
  // tarefas de recusasDoLote, com a mensagem de cada uma. quando.antes não entra: o quadro está
  // desatualizado, e o que a pessoa vê é o `dado`.
  async moverVarias(caso, cadastro, regras) {
    const { por, para } = caso.quando;
    const recusadas = recusasDoLote(caso, cadastro);
    if (para === null || para === undefined) {
      throw new Error('moverVarias para o Atendimento passa pela confirmação do quadro, que o executor não implementa.');
    }
    const pessoa = exigirColaborador(cadastro, por);
    const etapaDestino = etapaDestinoDe(cadastro, para);
    const pacote = pacoteDoServidor(caso, cadastro, CAMPOS_DO_DIALOGO);
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];

    const { liberadas, bloqueadas } = regras.separarPorPermissao(
      pacote,
      { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id, etapaDestinoId: etapaDestino.id },
      regras.motivoParaNaoMover,
    );
    // Sem nenhuma liberada o quadro não abre o diálogo.
    if (liberadas.length === 0) return { dialogo: null, enviadas: [], movidas: [], aviso: null };
    if (liberadas.length === 1 && bloqueadas.length === 0) {
      throw new Error('Com uma tarefa só e nenhuma bloqueada o quadro move uma (handleConfirmarMover): use a ação mover.');
    }

    const { sugestoes, inicial, resultado } = abrirDialogo(liberadas, etapaDestino, cadastro, regras);
    const escolhido = 'responsavel' in caso.quando
      ? idDoColaborador(cadastro, caso.quando.responsavel, 'quando.responsavel')
      : inicial.colaboradorId;
    const lista = regras.responsaveisEscolhidos(sugestoes, escolhido);

    const enviadas = [];
    const { movidas, falhas } = await regras.moverEmSequencia(lista, async ({ tarefa, colaboradorResponsavelId }) => {
      enviadas.push({ tarefa: chave(tarefa), responsavel: chaveDoColaborador(cadastro, colaboradorResponsavelId) });
      if (chave(tarefa) in recusadas) throw new Error(recusadas[chave(tarefa)]);
    });
    const aviso = regras.avisoFinalDeMoverVarias({ total: lista.length, falhas, nomeDestino: etapaDestino.nome });

    return {
      dialogo: {
        tarefas: resultado.tarefas,
        bloqueadas: bloqueadas.map(({ tarefa, motivo }) => ({ tarefa: chave(tarefa), motivo })),
        seletor: resultado.seletor,
      },
      enviadas,
      movidas: movidas.map(({ tarefa }) => chave(tarefa)),
      aviso,
    };
  },

  // ETP-19 (com ETP-03, ETP-04, ETP-07 e ETP-08): o diálogo de trocar o responsável das marcadas, ao
  // abrir ou depois de escolher quando.responsavel (dialogoDaTrocaNoCaso).
  abrirDialogoTrocarVarias(caso, cadastro, regras) {
    return dialogoDaTrocaNoCaso(caso, cadastro, regras).resultado;
  },

  // ETP-19: escolher quando.responsavel no diálogo e confirmar. Como a página (handleTrocarVarias):
  // moverEmSequencia com as tarefas de `aEnviar` (sem as riscadas e sem as que já estão com o
  // escolhido), um pedido de troca por tarefa, e avisoFinalDaTroca. O pedido é falso: anota o que seria
  // enviado e recusa as tarefas de recusasDoLote, com a mensagem de cada uma. Com o confirmar desabilitado nada é enviado. 'linhaDoTempo' sai de
  // entao.servidor.historicos (linhaDoTempoDoCaso).
  async trocarVarias(caso, cadastro, regras) {
    if (!('responsavel' in caso.quando) || caso.quando.responsavel == null) {
      throw new Error('quando.responsavel (o escolhido no seletor) é obrigatório em trocarVarias: no lote não há "Sem responsável".');
    }
    const recusadas = recusasDoLote(caso, cadastro);
    const { dialogo, escolhido, resultado } = dialogoDaTrocaNoCaso(caso, cadastro, regras);
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    const linhaDoTempo = linhaDoTempoDoCaso(caso, cadastro, regras);
    if (!dialogo.confirmarHabilitado) {
      return { dialogo: resultado, enviadas: [], trocadas: [], aviso: null, linhaDoTempo };
    }

    const enviadas = [];
    const { movidas, falhas } = await regras.moverEmSequencia(dialogo.aEnviar, async (tarefa) => {
      enviadas.push({ tarefa: chave(tarefa), responsavel: chaveDoColaborador(cadastro, escolhido.id) });
      if (chave(tarefa) in recusadas) throw new Error(recusadas[chave(tarefa)]);
    });
    return {
      dialogo: resultado,
      enviadas,
      trocadas: movidas.map(chave),
      aviso: regras.avisoFinalDaTroca({ total: dialogo.aEnviar.length, falhas, nomeEscolhido: escolhido.nome }),
      linhaDoTempo,
    };
  },
};

export const ACOES_DO_FRONTEND = Object.keys(ACOES);

/**
 * As camadas de uma parte no camadas.json: um texto ou, enquanto a regra está nos dois lados, a lista das
 * duas (ADR 0003, item 6). Vazia quando a parte não está lá. Igual a Casos.CamadasDaParte, no backend.
 */
export const camadasDaParte = (valor) => (valor === undefined ? [] : [valor].flat());

/** Partes do `entao` do caso que a camada confere (camadas.json). */
export function partesDaCamada(caso, camadas, camada) {
  const daAcao = camadas.acoes?.[caso.quando?.acao] ?? {};
  return Object.keys(caso.entao ?? {}).filter((parte) => camadasDaParte(daAcao[parte]).includes(camada));
}

/**
 * Executa a ação do caso e devolve (numa Promise) o resultado, com as chaves do caso. É assíncrona
 * porque moverVarias espera cada pedido (moverEmSequencia).
 */
export async function executarCaso(caso, { regras = REGRAS_DO_FRONTEND } = {}) {
  const acao = ACOES[caso.quando.acao];
  if (!acao) throw new Error(`A ação "${caso.quando.acao}" não tem executor no frontend.`);
  const cadastro = montarCadastro(caso.dado);
  return acao(caso, cadastro, { ...REGRAS_DO_FRONTEND, ...regras });
}

/** Diferenças entre o `entao` (só as partes do frontend) e o resultado; vazia quando o caso passa. */
export async function verificarCaso(caso, camadas, opcoes) {
  const partes = partesDaCamada(caso, camadas, 'frontend');
  const resultado = await executarCaso(caso, opcoes);
  const porIgualdade = PARTES_POR_IGUALDADE[caso.quando.acao] ?? [];
  return partes.flatMap((parte) =>
    porIgualdade.includes(parte)
      ? diferencasDeIgualdade(caso.entao[parte], resultado[parte], `entao.${parte}`)
      : diferencasDeSubconjunto(caso.entao[parte], resultado[parte], `entao.${parte}`),
  );
}
