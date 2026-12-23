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
import { faixasDaColuna } from '@/utils/situacaoTarefa';
import { montarCadastro } from './montador';
import { diferencasDeSubconjunto } from './conferir';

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

const ACOES = {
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
  carregarKanban(caso, cadastro, regras) {
    const tarefas = tarefasDoServidor(caso, cadastro, ['elaboracaoJaIniciada']);
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    // Como o QuadroKanban: Atendimento e as etapas ativas.
    const colunas = [{ id: null, nome: 'Atendimento' }, ...Object.values(cadastro.etapas).filter((e) => e.ativo)];
    const reservadas = colunas.flatMap((coluna) => {
      const daColuna = tarefas.filter((t) => (t.etapaId ?? null) === coluna.id);
      const faixas = regras.faixasDaColuna({ titulo: coluna.nome, tarefas: daColuna, isAtendimento: coluna.id === null });
      return (faixas?.find((faixa) => faixa.chave === 'reservado')?.tarefas ?? []).map(chave);
    });
    return { reservadas };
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
  // tarefas de quando.recusadas, com a mensagem de cada uma, como o servidor recusaria.
  async moverVarias(caso, cadastro, regras) {
    const { por, para, recusadas = {} } = caso.quando;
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
};

export const ACOES_DO_FRONTEND = Object.keys(ACOES);

/** Partes do `entao` do caso que a camada confere (camadas.json). */
export function partesDaCamada(caso, camadas, camada) {
  const daAcao = camadas.acoes?.[caso.quando?.acao] ?? {};
  return Object.keys(caso.entao ?? {}).filter((parte) => daAcao[parte] === camada);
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
  const esperado = Object.fromEntries(partes.map((parte) => [parte, caso.entao[parte]]));
  return diferencasDeSubconjunto(esperado, resultado);
}
