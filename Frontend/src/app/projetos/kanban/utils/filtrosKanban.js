// ETP-20: filtros do quadro do Kanban (Colaborador e Cliente; o de Projeto saiu, #38). Funções
// puras, chamadas por kanban/page.js e FiltrosKanban.js e pelo executor dos casos
// (Frontend/testes/casos/executor.js), sem cópia da regra (ADR 0002, item 6).
import { nomeClienteDoCadastro, nomesDeBuscaDoCliente } from '../../../../utils/nomeCliente';

/** Id do item sintético "Sem responsável" do filtro de colaborador (nunca existe em Colaborador). */
export const ID_SEM_RESPONSAVEL = 0;

const porNome = (a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' });

/** ETP-20: o quadro abre filtrado pelo colaborador logado, para todos, inclusive o administrador. */
export function filtrosIniciais(colaboradorLogadoId) {
  return {
    colaboradorIds: colaboradorLogadoId ? [colaboradorLogadoId] : [],
    clienteIds: [],
  };
}

/**
 * ETP-20: os filtros depois de "Limpar filtros". O de cliente fica vazio; o de colaborador volta,
 * para quem não é administrador, a só ele mesmo, e, para o administrador, fica sem ninguém
 * escolhido ("Todos", as tarefas de todos).
 */
export function filtrosPadrao({ ehAdmin, colaboradorLogadoId }) {
  return {
    colaboradorIds: ehAdmin ? [] : colaboradorLogadoId ? [colaboradorLogadoId] : [],
    clienteIds: [],
  };
}

/**
 * ETP-20: os filtros com a mudança que a barra pediu. Só Colaborador e Cliente: qualquer outra
 * chave (o filtro de projeto de antes da #38, por exemplo) é descartada.
 */
export function alterarFiltros(atuais, novos) {
  const juntos = { ...atuais, ...novos };
  return {
    colaboradorIds: juntos.colaboradorIds ?? [],
    clienteIds: juntos.clienteIds ?? [],
  };
}

/**
 * ETP-20: o botão "Limpar filtros" só aparece quando o filtro de cliente ou o de colaborador sai
 * do padrão. Para quem não é administrador, o colaborador está no padrão quando é só ele mesmo;
 * para o administrador, quando não há ninguém escolhido.
 */
export function temFiltroAtivo(filtros, { ehAdmin, colaboradorLogadoId }) {
  const { colaboradorIds = [], clienteIds = [] } = filtros;
  const colaboradorFiltroAtivo = ehAdmin
    ? colaboradorIds.length > 0
    : !(colaboradorIds.length === 1 && colaboradorIds[0] === colaboradorLogadoId);
  return clienteIds.length > 0 || colaboradorFiltroAtivo;
}

/** ETP-20: projetos que o Kanban mostra (ativos e não concluídos), de GET api/projetos, por nome. */
export function projetosAtivosDoKanban(projetos) {
  return (projetos ?? [])
    .filter((p) => p.ativo !== false && !p.concluido)
    .map((p) => ({ ...p, nome: p.titulo }))
    .sort(porNome);
}

/**
 * ETP-20: clientes do filtro: os que têm ao menos um projeto ativo, com o nome conforme a
 * configuração "Exibição do nome do cliente" (utils/nomeCliente.js), em ordem alfabética.
 * A busca do filtro acha pela razão social e pelo nome fantasia (`busca`, issue #39).
 */
export function clientesParaFiltro(clientes, projetosAtivos, exibicao) {
  const clienteIdsComProjeto = new Set((projetosAtivos ?? []).map((p) => p.clienteId));
  return (clientes ?? [])
    .filter((c) => clienteIdsComProjeto.has(c.id))
    .map((c) => ({ ...c, nome: nomeClienteDoCadastro(c, exibicao), busca: nomesDeBuscaDoCliente(c) }))
    .sort(porNome);
}

/**
 * ETP-20: a cascata cliente → colaborador. Sem cliente escolhido, o filtro de colaborador lista os
 * ativos e os inativos que ainda têm tarefa no quadro (`tarefas`, o que GET api/projetos/kanban
 * devolveu), e sempre "Sem responsável". Com um ou mais clientes, só os responsáveis por alguma
 * tarefa dos projetos ativos desses clientes (`projetosAtivos[].tarefas`, de GET api/projetos), e
 * "Sem responsável" só se houver tarefa sem responsável nesse recorte.
 */
export function colaboradoresParaFiltro({ colaboradores, tarefas, projetosAtivos, clienteIds }) {
  const escopado = (clienteIds ?? []).length > 0;

  let idsComTarefas;
  let temSemResponsavel;
  if (escopado) {
    const tarefasEscopo = (projetosAtivos ?? [])
      .filter((p) => clienteIds.includes(p.clienteId))
      .flatMap((p) => p.tarefas ?? []);
    idsComTarefas = new Set(tarefasEscopo.map((t) => t.colaboradorResponsavelId).filter(Boolean));
    temSemResponsavel = tarefasEscopo.some((t) => !t.colaboradorResponsavelId);
  } else {
    idsComTarefas = new Set((tarefas ?? []).map((t) => t.colaboradorResponsavelId).filter(Boolean));
    temSemResponsavel = true;
  }

  const base = (colaboradores ?? [])
    .filter((c) => (escopado ? idsComTarefas.has(c.id) : c.ativo !== false || idsComTarefas.has(c.id)))
    .sort(porNome);

  return temSemResponsavel ? [{ id: ID_SEM_RESPONSAVEL, nome: 'Sem responsável' }, ...base] : base;
}

/**
 * ETP-20: os parâmetros de GET api/projetos/kanban para os filtros do quadro: colaboradorIds (id 0 =
 * "Sem responsável") e clienteIds. Não há filtro de projeto (#38), nem na tela nem na API.
 */
export function parametrosDoKanban(filtros) {
  const { colaboradorIds = [], clienteIds = [] } = filtros ?? {};
  const params = new URLSearchParams();
  colaboradorIds.forEach((id) => params.append('colaboradorIds', id));
  clienteIds.forEach((id) => params.append('clienteIds', id));
  return params;
}
