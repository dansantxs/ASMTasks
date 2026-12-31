// ETP-18: resumo do Kanban por colaborador e etapa. Função pura, chamada pelo painel
// (components/ResumoKanban.js, via kanban/page.js) e pelo executor dos casos
// (Frontend/testes/casos/executor.js), sem cópia da regra (ADR 0002, item 6; design do M02, D1 (a)).
import { faixasDaColuna } from '../../../../utils/situacaoTarefa';
import { etapasDoQuadro, tarefasPorColuna } from './colunasDoQuadro';
import { ID_SEM_RESPONSAVEL, alterarFiltros } from './filtrosKanban';

/** ETP-18 (decisão P3): o que o painel mostra quando não há tarefa nas colunas do resumo. */
export const MENSAGEM_SEM_TAREFAS = 'Nenhuma tarefa em aberto.';

/** ETP-18: nome da linha das tarefas sem responsável fora do Atendimento. */
export const ROTULO_SEM_RESPONSAVEL = 'Sem responsável';

/** ETP-18: zero aparece como "—", e não como "0". */
const TRACO = '—';

const porNome = (a, b) =>
  (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }) || a.colaboradorId - b.colaboradorId;

/**
 * ETP-18 e ETP-09 (decisão P1): uma célula do resumo. `texto` é o número, ou "—" para zero. Na etapa
 * de elaboração (a coluna que o quadro divide em faixas, ETP-22), a célula com tarefa
 * traz `divisao`, as faixas da coluna com quantas tarefas cada uma tem ("Reservado": nunca iniciada;
 * "Em elaboração": já iniciada, qualquer que seja o status), as duas sempre listadas, para somarem o
 * número. Nas outras colunas, e na célula vazia, `divisao` é null.
 */
function celula(coluna, tarefas) {
  const quantidade = tarefas.length;
  const faixas = quantidade > 0 ? faixasDaColuna({ ehEtapaElaboracao: coluna.ehEtapaElaboracao, tarefas }) : null;
  return {
    quantidade,
    texto: quantidade > 0 ? String(quantidade) : TRACO,
    divisao: faixas ? faixas.map((faixa) => ({ titulo: faixa.titulo, quantidade: faixa.tarefas.length })) : null,
  };
}

/** ETP-18: o total de uma linha (ou o geral), sem divisão. */
const total = (quantidade) => ({ quantidade, texto: quantidade > 0 ? String(quantidade) : TRACO });

/**
 * ETP-18: a tabela do resumo, a partir das tarefas que o quadro recebe de GET api/projetos/kanban
 * (sem o filtro de colaborador) e das etapas do cadastro.
 *
 * - `colunas`: as etapas do quadro, na ordem do quadro (etapasDoQuadro: ativas, por ordem), sem a
 *   etapa final. Não há coluna de Atendimento.
 * - `linhas`: uma por colaborador com ao menos uma tarefa nessas colunas, em ordem alfabética, com o
 *   nome que vem na própria tarefa (o inativo aparece), e por último a linha "Sem responsável"
 *   (`colaboradorId` 0, o mesmo id do filtro de colaborador), se houver tarefa sem responsável fora do
 *   Atendimento. Cada linha tem `celulas` (uma por coluna, na ordem) e `total`.
 * - `totais`: a linha de totais, com uma célula por coluna e o total geral; null sem linhas.
 * - `mensagem`: "Nenhuma tarefa em aberto." quando não há tarefa nas colunas (decisão P3); senão null.
 *
 * Tarefa no Atendimento (sem etapa, ETP-04), na etapa final ou numa etapa que não virou coluna
 * (inativa) não entra em nenhuma linha nem total.
 */
export function montarResumoDoKanban({ tarefas, etapas }) {
  const colunas = etapasDoQuadro(etapas).filter((e) => !e.ehEtapaFinal);
  const porColuna = tarefasPorColuna(tarefas, colunas);
  const consideradas = colunas.flatMap((coluna) => porColuna.get(coluna.id) ?? []);

  const porResponsavel = new Map();
  for (const tarefa of consideradas) {
    const id = tarefa.colaboradorResponsavelId ?? ID_SEM_RESPONSAVEL;
    if (!porResponsavel.has(id)) {
      porResponsavel.set(id, {
        colaboradorId: id,
        nome: id === ID_SEM_RESPONSAVEL ? ROTULO_SEM_RESPONSAVEL : tarefa.colaboradorResponsavelNome ?? '',
        tarefas: [],
      });
    }
    porResponsavel.get(id).tarefas.push(tarefa);
  }

  const grupos = [...porResponsavel.values()];
  const colaboradores = grupos.filter((g) => g.colaboradorId !== ID_SEM_RESPONSAVEL).sort(porNome);
  const semResponsavel = grupos.filter((g) => g.colaboradorId === ID_SEM_RESPONSAVEL);

  const linhaDe = ({ colaboradorId, nome, tarefas: daLinha }) => ({
    colaboradorId,
    nome,
    celulas: colunas.map((coluna) => celula(coluna, daLinha.filter((t) => t.etapaId === coluna.id))),
    total: total(daLinha.length),
  });
  const linhas = [...colaboradores, ...semResponsavel].map(linhaDe);

  if (linhas.length === 0) {
    return { colunas, linhas: [], totais: null, mensagem: MENSAGEM_SEM_TAREFAS };
  }
  return {
    colunas,
    linhas,
    totais: {
      celulas: colunas.map((coluna) => celula(coluna, porColuna.get(coluna.id) ?? [])),
      total: total(consideradas.length),
    },
    mensagem: null,
  };
}

/**
 * ETP-18 e ETP-20: os filtros com que o resumo lê GET api/projetos/kanban, a partir dos filtros do
 * quadro: segue o de cliente (um ou mais clientes, todos contam) e ignora o de colaborador (M02-16 a
 * M02-19). Chamada por kanban/page.js (a chave e o pedido da leitura do resumo) e pelo executor dos
 * casos, sem cópia da regra. Tem a forma dos filtros do quadro ({ colaboradorIds, clienteIds }), para o
 * React Query reaproveitar a leitura quando o quadro também está sem filtro de colaborador.
 */
export function filtrosDoResumo(filtros) {
  return { colaboradorIds: [], clienteIds: [...(filtros?.clienteIds ?? [])] };
}

/**
 * ETP-18 (decisão P4): os filtros do quadro depois de clicar no nome de um colaborador do resumo, ou
 * em "Sem responsável" (`colaboradorId` 0, a mesma opção do filtro de colaborador): o de colaborador
 * passa a ser só ele, e os outros continuam como estavam (M02-21, M02-22).
 */
export function filtrosAoEscolherNoResumo(filtros, colaboradorId) {
  return alterarFiltros(filtros, { colaboradorIds: [colaboradorId ?? ID_SEM_RESPONSAVEL] });
}

/**
 * ETP-18: o que acontece ao clicar num nome do resumo: o quadro passa a ser filtrado por ele
 * (filtrosAoEscolherNoResumo) e o painel fecha (M02-21, M02-22). kanban/page.js aplica os dois.
 */
export function escolherNoResumo(filtros, colaboradorId) {
  return { filtros: filtrosAoEscolherNoResumo(filtros, colaboradorId), painelAberto: false };
}

/** ETP-18: chave do localStorage em que o navegador lembra se o painel do resumo ficou aberto. */
export const CHAVE_PAINEL_RESUMO = 'asm_kanban_resumo_aberto';

/**
 * ETP-18: o painel do resumo ao abrir o Kanban: aberto só se o navegador guardou que ele ficou aberto
 * (M02-25); fechado sem valor guardado, com o valor de fechado (M02-26), com valor corrompido ou sem
 * acesso ao armazenamento (M02-01; convenção de localStorage). `armazenamento` é o localStorage,
 * injetado (o executor dos casos passa um falso).
 */
export function painelResumoInicial(armazenamento) {
  try {
    return JSON.parse(armazenamento?.getItem(CHAVE_PAINEL_RESUMO) ?? 'false') === true;
  } catch {
    return false;
  }
}

/**
 * ETP-18: guarda no navegador se o painel do resumo ficou aberto, a cada vez que ele abre ou fecha
 * (pelo botão "Resumo" ou ao clicar num nome do resumo). Sem acesso ao armazenamento (navegação
 * anônima, por exemplo), só não guarda.
 */
export function gravarPainelResumo(armazenamento, aberto) {
  try {
    armazenamento?.setItem(CHAVE_PAINEL_RESUMO, JSON.stringify(aberto === true));
  } catch {
    // armazenamento bloqueado: segue sem lembrar
  }
}
