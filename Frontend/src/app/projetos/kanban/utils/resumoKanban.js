// ETP-18: resumo do Kanban por colaborador e etapa. Função pura, chamada pelo painel
// (components/ResumoKanban.js, via kanban/page.js) e pelo executor dos casos
// (Frontend/testes/casos/executor.js), sem cópia da regra (ADR 0002, item 6; design do M02, D1 (a)).
import { faixasDaColuna } from '../../../../utils/situacaoTarefa';
import { etapasDoQuadro, tarefasPorColuna } from './colunasDoQuadro';
import { ID_SEM_RESPONSAVEL } from './filtrosKanban';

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
 * de elaboração (a coluna que o quadro divide em faixas, reconhecida pelo nome), a célula com tarefa
 * traz `divisao`, as faixas da coluna com quantas tarefas cada uma tem ("Reservado": nunca iniciada;
 * "Em elaboração": já iniciada, qualquer que seja o status), as duas sempre listadas, para somarem o
 * número. Nas outras colunas, e na célula vazia, `divisao` é null.
 */
function celula(coluna, tarefas) {
  const quantidade = tarefas.length;
  const faixas = quantidade > 0 ? faixasDaColuna({ titulo: coluna.nome, tarefas }) : null;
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
