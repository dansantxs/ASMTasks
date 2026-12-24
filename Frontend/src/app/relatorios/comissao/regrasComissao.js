/**
 * Regras do Relatório de Comissão que ficam na tela (specs/dominio/comissao.md): o período padrão,
 * os limites do período enviados ao servidor, o filtro de colaborador, as seções da visão Detalhada
 * e o Resumo. Funções puras, sem React: a página (comissao/page.js) as chama nos useMemo dela e os
 * testes (Frontend/testes, ADR 0002, item 6) as chamam direto. Saíram da página no M01e sem mudar
 * comportamento. A montagem de cada item e o crédito estão em ../useItensAgrupados.js.
 *
 * O servidor já tem a mesma conta (Backend/API/Regras/RelatorioDeComissao.cs, M03c), que a tela passa a
 * usar no M03d. Até lá os casos conferem as duas: mudou uma, mude a outra.
 */

import { formatarTempoComPrevisto } from '../useItensAgrupados';

export function paraInputDate(data) {
  const ano = data.getFullYear();
  const mes = String(data.getMonth() + 1).padStart(2, '0');
  const dia = String(data.getDate()).padStart(2, '0');
  return `${ano}-${mes}-${dia}`;
}

// COM-01: período padrão do relatório: o último mês COMPLETO (o anterior ao atual). Logo depois da
// virada do mês, o que interessa pra comissão é o mês que fechou, não o que mal começou.
export function ultimoMesCompleto(data) {
  return {
    inicio: new Date(data.getFullYear(), data.getMonth() - 1, 1),
    fim: new Date(data.getFullYear(), data.getMonth(), 0), // dia 0 do mês atual = último dia do anterior
  };
}

/** COM-01: o período com que o relatório abre, no formato dos campos de data ('AAAA-MM-DD'). */
export function periodoPadrao(hoje) {
  const { inicio, fim } = ultimoMesCompleto(hoje);
  return { inicio: paraInputDate(inicio), fim: paraInputDate(fim) };
}

// Enquanto o usuário ainda está digitando o ano no <input type="date">, o navegador já reporta
// um valor "completo" com o ano truncado (ex.: 0020-08-26 depois de digitar só "20") — sem essa
// checagem, isso vira uma busca com uma data absurda a cada tecla, derrubando o backend com
// "SqlDateTime overflow" antes do usuário terminar de digitar o ano.
export function anoCompleto(dateValue) {
  const ano = Number(dateValue?.slice(0, 4));
  return Number.isFinite(ano) && ano >= 1753;
}

// COM-02: o período vai do início do primeiro dia (00:00:00) ao fim do último (23:59:59), e os
// dois limites são inclusivos no servidor.
export function toIsoStartOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  // COM-02: o período vai em hora local, sem fuso, como o banco grava (DateTime.Now); com
  // toISOString() ele chegava em UTC e o recorte do servidor andava 3 horas (issue #52).
  return `${dateValue}T00:00:00`;
}

export function toIsoEndOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  return `${dateValue}T23:59:59`;
}

/**
 * COM-09: a linha de tempos do item, abaixo do cabeçalho: o realizado de execução e de teste e,
 * entre parênteses, o previsto cadastrado na tarefa. A parte que é zero não aparece, e o item sem
 * tempo nenhum (o atendimento, por exemplo) fica sem a linha (null). Saiu de comissao/page.js
 * (buildTemposGrupo) no M01f sem mudar comportamento; a página só confere se a coluna está ligada.
 */
export function temposDoItem(grupo) {
  const tempos = [];
  const execucao = formatarTempoComPrevisto(grupo.execucaoRealizadaMin, grupo.execucaoPrevistaMin);
  const teste = formatarTempoComPrevisto(grupo.testeRealizadoMin, grupo.testePrevistoMin);
  if (execucao) tempos.push(`Execução: ${execucao}`);
  if (teste) tempos.push(`Teste: ${teste}`);
  return tempos.length > 0 ? tempos.join(' · ') : null;
}

export const compararTexto = (a, b) =>
  (a ?? '').localeCompare(b ?? '', 'pt-BR', { sensitivity: 'base' });

/**
 * COM-17: o filtro de colaborador seleciona os itens pelo CRÉDITO, não pela participação: entra a
 * tarefa que a pessoa elaborou e o atendimento que ela concluiu. Ter só lançado, testado ou feito
 * uma etapa de atualização não traz o item para a lista dela — é o mesmo critério do Resumo, então
 * a Detalhada e o Resumo mostram sempre o mesmo número. As etapas das outras pessoas continuam
 * visíveis dentro de cada item; muda só quais itens entram.
 */
export function filtrarPorColaborador(grupos, colaboradorIdFiltro) {
  if (colaboradorIdFiltro == null) return grupos;
  return grupos.filter((grupo) => grupo.desenvolvedorId === colaboradorIdFiltro);
}

/**
 * COM-19: relatório dividido em seções por quem recebe o crédito do item, em ordem alfabética, cada
 * item numerado dentro da sua seção e ordenado por cliente ou por data de conclusão (a outra chave
 * desempata).
 */
export function montarSecoes({ gruposVisiveis, creditoDoGrupo, colaboradorNomePorId, sortConfig }) {
  const comparadorItens = (a, b) => {
    const porCliente = compararTexto(a.clienteNome, b.clienteNome);
    const porData = (a.dataConclusao ?? 0) - (b.dataConclusao ?? 0);
    const base = sortConfig.ordem === 'data' ? porData || porCliente : porCliente || porData;
    return sortConfig.direction === 'asc' ? base : -base;
  };

  const mapa = new Map();
  // Todo item que chega aqui tem crédito — os sem crédito já ficaram de fora em `grupos`. Em
  // "Teste" o crédito é de quem testou, e aí as seções são por testador, mesmo com um colaborador
  // filtrado — o filtro escolhe as tarefas pela elaboração, não pelo agrupamento.
  const chaveSecao = (grupo) => String(creditoDoGrupo(grupo).id);

  gruposVisiveis.forEach((grupo) => {
    const chave = chaveSecao(grupo);
    if (!mapa.has(chave)) {
      const credito = creditoDoGrupo(grupo);
      const nome = credito.nome ?? colaboradorNomePorId.get(credito.id) ?? `#${credito.id}`;
      mapa.set(chave, { chave, colaboradorId: credito.id, nome, grupos: [] });
    }
    mapa.get(chave).grupos.push(grupo);
  });

  const lista = Array.from(mapa.values());
  lista.sort((a, b) => compararTexto(a.nome, b.nome));
  lista.forEach((secao) => {
    secao.grupos.sort(comparadorItens);
    secao.grupos = secao.grupos.map((grupo, idx) => ({ ...grupo, numero: idx + 1 }));
  });
  return lista;
}

/**
 * COM-20, COM-21: contagem por colaborador. Por elaboração: quem fez o desenvolvimento (tarefa) ou
 * concluiu o atendimento. Por teste: quem fez a etapa de teste — só tarefa, atendimento não passa
 * por teste. Respeita período/cliente/tipo; o filtro de colaborador só restringe a linha exibida —
 * menos em "Teste", onde ele escolhe as tarefas (ver abaixo).
 */
export function montarResumo({ grupos, gruposVisiveis, tipoItemBase, creditoPorTeste, colaboradorIdFiltro, totalizarPor }) {
  const porTeste = creditoPorTeste || totalizarPor === 'teste';
  const tally = new Map();
  // Em "Teste" o Resumo soma sobre os mesmos itens da Detalhada: o filtro de colaborador
  // escolhe as tarefas pela elaboração e o total sai por testador, então não dá para filtrar a
  // linha exibida por esse mesmo id — ele é de outra pessoa.
  (creditoPorTeste ? gruposVisiveis : grupos).forEach((grupo) => {
    // Reforça o filtro de tipo aqui (além de `grupos`) pra não sobrar tarefa quando o filtro é
    // "Atendimentos" nem o contrário.
    if (tipoItemBase !== 'todos' && grupo.itemTipo !== tipoItemBase) return;
    if (porTeste && grupo.itemTipo !== 'tarefa') return;
    const id = porTeste ? grupo.aprovadorId : grupo.desenvolvedorId;
    if (id == null) return;
    const nome = porTeste ? grupo.aprovadorNome : grupo.desenvolvedorNome;
    const atual = tally.get(id) ?? { colaboradorId: id, nome, total: 0, minutos: 0 };
    atual.total += 1;
    // COM-21: horas realizadas sobre os mesmos itens da contagem: execução da tarefa elaborada,
    // teste da tarefa aprovada, ou a duração agendada do atendimento (que não tem cronômetro).
    atual.minutos += porTeste
      ? grupo.testeRealizadoMin ?? 0
      : grupo.itemTipo === 'atendimento'
        ? grupo.duracaoAgendadaMin ?? 0
        : grupo.execucaoRealizadaMin ?? 0;
    tally.set(id, atual);
  });
  let lista = Array.from(tally.values());
  if (!creditoPorTeste && colaboradorIdFiltro != null) {
    lista = lista.filter((r) => r.colaboradorId === colaboradorIdFiltro);
  }
  lista.sort((a, b) => b.total - a.total || compararTexto(a.nome, b.nome));
  return lista;
}

/** COM-20: linha final do Resumo, a soma das duas colunas. */
export function totaisDoResumo(resumoColaboradores) {
  return resumoColaboradores.reduce(
    (acc, r) => ({ total: acc.total + r.total, minutos: acc.minutos + r.minutos }),
    { total: 0, minutos: 0 }
  );
}
