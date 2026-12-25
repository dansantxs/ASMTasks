/**
 * O que os dois Históricos fazem na visão Agrupada com os itens que o servidor monta (M03-04): quais aparecem, em
 * que ordem, e o cabeçalho de cada bloco. Funções puras, sem React; nenhuma regra de comissão mora aqui (ADR 0003).
 */
import { ehEtapaElaboracao } from '../../utils/situacaoTarefa';

// A primeira linha de todo item: quem lançou a tarefa ou o atendimento. O nome vem do servidor
// (MontagemDeItens.EtapaLancamento).
const ETAPA_LANCAMENTO = 'Atendimento';

const instante = (valor) => (valor ? new Date(valor) : null);

/** Quando a demanda entrou: a linha "Atendimento" ou, sem ela, a mais antiga que o item tiver. */
function dataDoLancamento(item) {
  const lancamento = item.linhas.find((linha) => linha.etapaNome === ETAPA_LANCAMENTO);
  if (lancamento?.dataHora) return instante(lancamento.dataHora);
  return item.linhas.reduce((menor, linha) => {
    const data = instante(linha.dataHora);
    return data && (!menor || data < menor) ? data : menor;
  }, null);
}

/** A primeira linha de elaboração do item, inclusive a deduzida. */
const dataDaElaboracao = (item) =>
  instante(item.linhas.find((linha) => ehEtapaElaboracao(linha.etapaNome))?.dataHora);

/**
 * Histórico de Tarefas: os itens das tarefas de `registros` (os que passaram pelo filtro de situação), pela data
 * da elaboração, do mais antigo para o mais recente. Tarefa sem linha de elaboração vai para o fim, pela linha de
 * Atendimento. A tarefa aparece inteira: o período escolhe quais entram, não corta a história delas.
 */
export function tarefasDaVisaoAgrupada(itens, registros) {
  const tarefas = new Set(registros.map((registro) => registro.tarefaId));
  return itens
    .filter((item) => tarefas.has(item.id))
    .sort((a, b) => {
      const elaboracaoA = dataDaElaboracao(a);
      const elaboracaoB = dataDaElaboracao(b);
      if (elaboracaoA && elaboracaoB) return elaboracaoA - elaboracaoB;
      if (elaboracaoA || elaboracaoB) return elaboracaoA ? -1 : 1;
      return (dataDoLancamento(a) ?? 0) - (dataDoLancamento(b) ?? 0);
    });
}

/**
 * Histórico de Atendimentos: os itens pela data da linha "Atendimento", do mais antigo para o mais recente. Essa
 * linha é a data de cadastro, que não passa pelo filtro de período: só entra se couber nele.
 * `inicio` e `fim`: 'AAAA-MM-DD', os campos da tela; em branco, sem limite.
 */
export function atendimentosDaVisaoAgrupada(itens, { inicio, fim }) {
  const de = inicio ? new Date(`${inicio}T00:00:00`) : null;
  const ate = fim ? new Date(`${fim}T23:59:59`) : null;
  const dentroDoPeriodo = (data) => Boolean(data) && !(de && data < de) && !(ate && data > ate);
  return itens
    .map((item) => ({
      ...item,
      linhas: item.linhas.filter(
        (linha) => linha.etapaNome !== ETAPA_LANCAMENTO || dentroDoPeriodo(instante(linha.dataHora))
      ),
    }))
    .sort((a, b) => (dataDoLancamento(a) ?? 0) - (dataDoLancamento(b) ?? 0));
}

/** "1 - Cliente — Projeto — Tarefa — descrição", só com as colunas ligadas. */
export function cabecalhoDaTarefa(item, colunas, numero) {
  const partes = [];
  if (colunas.includes('clienteNome')) partes.push(item.clienteNome);
  if (colunas.includes('projetoTitulo')) partes.push(item.projetoTitulo);
  if (colunas.includes('tarefaTitulo')) partes.push(item.titulo);
  return montarCabecalho(partes, item, numero, `Tarefa #${item.id}`);
}

/** "1 - Cliente — Atendimento — descrição", só com as colunas ligadas. */
export function cabecalhoDoAtendimento(item, colunas, numero) {
  const partes = [];
  if (colunas.includes('clienteNome')) partes.push(item.clienteNome);
  if (colunas.includes('atendimentoTitulo')) partes.push(item.titulo);
  return montarCabecalho(partes, item, numero, `Atendimento atendimento-${item.id}`);
}

function montarCabecalho(partes, item, numero, semColunas) {
  if (item.descricao?.trim()) partes.push(item.descricao.trim());
  return `${numero} - ${partes.length > 0 ? partes.join(' — ') : semColunas}`;
}
