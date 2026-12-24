/**
 * O que a tela mostra e exporta a partir do relatório pronto de GET api/relatorios/comissao: colunas,
 * textos e as linhas do PDF e do Excel. Funções puras, sem React; nenhuma regra de comissão mora aqui
 * (ADR 0003): itens, ordem, créditos e totais vêm do servidor. O caso M03-05 confere as exportações
 * contra as linhas guardadas do cálculo antigo.
 */

export const TITULO_DO_RELATORIO = 'Relatório de Comissão';

// Colunas que formam o cabeçalho de cada item (cliente / projeto / tarefa / descrição)
const colunasGrupo = [
  { id: 'clienteNome', label: 'Cliente' },
  { id: 'projetoTitulo', label: 'Projeto' },
  { id: 'tarefaTitulo', label: 'Tarefa/Atendimento' },
  { id: 'descricao', label: 'Descrição' },
  // Não é uma coluna da tabela: é a linha de tempos abaixo do cabeçalho do item. Fica aqui para
  // poder ser desligada junto com as outras, na tela e nas exportações.
  { id: 'tempos', label: 'Tempos (execução/teste)' },
];

// Colunas exibidas em cada linha de passagem de etapa, dentro do item
const colunasLinha = [
  { id: 'etapaNome', label: 'Etapa' },
  { id: 'colaboradorNome', label: 'Colaborador' },
  { id: 'dataHoraAcao', label: 'Data/Hora' },
  { id: 'observacao', label: 'Observação' },
];

export const todasColunas = [...colunasGrupo, ...colunasLinha];

/** As colunas da tabela que estão ligadas, na ordem da tela. */
export const colunasDaTabela = (colunas) => colunasLinha.filter((c) => colunas.includes(c.id));

const formatarDataHora = (valor) =>
  valor
    ? new Intl.DateTimeFormat('pt-BR', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      }).format(new Date(valor))
    : ' ';

// Total de horas do Resumo. Não vira dias: "30h" de trabalho não são "1d 6h", e quem confere a
// comissão lê em horas.
export function formatarHoras(minutos) {
  const horas = Math.floor(minutos / 60);
  const restoMin = minutos % 60;
  return restoMin ? `${horas}h ${String(restoMin).padStart(2, '0')}min` : `${horas}h`;
}

/** O texto de uma coluna numa linha de passagem de etapa. */
export function textoDaCelula(linha, coluna) {
  if (coluna === 'dataHoraAcao') return formatarDataHora(linha.dataHora);
  if (coluna === 'observacao') return linha.observacao ?? ' ';
  return linha[coluna] ?? '';
}

export function cabecalhoDoItem(item, colunas) {
  const partes = [];
  if (colunas.includes('clienteNome')) partes.push(item.clienteNome);
  if (colunas.includes('projetoTitulo')) partes.push(item.projetoTitulo);
  if (colunas.includes('tarefaTitulo')) partes.push(item.titulo);
  if (colunas.includes('descricao') && item.descricao?.trim()) partes.push(item.descricao.trim());
  // Quem aprovou não vai no cabeçalho: aparece na linha da etapa de teste, dentro do item.
  const titulo =
    partes.length > 0
      ? partes.join(' — ')
      : `Tarefa #${item.tipo === 'atendimento' ? 'atendimento-' : ''}${item.id}`;
  return `${item.numero} - ${titulo}`;
}

/** COM-09: a linha de tempos do item, ou null quando ele não tem tempo nenhum ou a coluna está desligada. */
export const temposDoItem = (item, colunas) => (colunas.includes('tempos') ? item.tempos : null);

export const tituloDaSecao = (secao) => `${secao.colaboradorNome} — ${secao.itens.length} item(ns)`;

/** COM-20: o título da coluna de total do Resumo, conforme o crédito somado. */
export function rotuloTotalResumo({ tipo, totalizarPor }) {
  if (tipo === 'teste' || totalizarPor === 'teste') return 'Total (aprovação)';
  if (tipo === 'tarefa') return 'Total (elaboração)';
  if (tipo === 'atendimento') return 'Total (atendimentos concluídos)';
  return 'Total (elaboração + atendimentos)';
}

/** Quantos itens (Detalhada) ou colaboradores (Resumo) o relatório tem. */
export function contagem(relatorio, visao) {
  if (visao === 'resumo') return `${relatorio.resumo.linhas.length} colaborador(es)`;
  const itens = relatorio.secoes.reduce((total, secao) => total + secao.itens.length, 0);
  return `${itens} item(ns) (tarefas e atendimentos)`;
}

const cabecalhoDaTabela = ({ opcoes, visao, colunas }) =>
  visao === 'resumo'
    ? ['Colaborador', rotuloTotalResumo(opcoes), 'Horas']
    : colunasDaTabela(colunas).map((c) => c.label);

/**
 * As linhas da Detalhada, na ordem da tela: { tipo: 'secao' | 'item' | 'tempos', texto } para as que
 * ocupam a largura toda e { tipo: 'passagem', celulas } para as passagens de etapa.
 */
function linhasDaDetalhada(relatorio, colunas) {
  const daTabela = colunasDaTabela(colunas);
  return relatorio.secoes.flatMap((secao) => [
    { tipo: 'secao', texto: tituloDaSecao(secao) },
    ...secao.itens.flatMap((item) => {
      const tempos = temposDoItem(item, colunas);
      return [
        { tipo: 'item', texto: cabecalhoDoItem(item, colunas) },
        ...(tempos ? [{ tipo: 'tempos', texto: tempos }] : []),
        ...item.linhas.map((linha) => ({ tipo: 'passagem', celulas: daTabela.map((c) => textoDaCelula(linha, c.id)) })),
      ];
    }),
  ]);
}

const ESTILOS_DO_PDF = {
  secao: { fontStyle: 'bold', fillColor: [210, 224, 240] },
  item: { fontStyle: 'bold', fillColor: [230, 240, 250] },
  tempos: { fontStyle: 'italic', fillColor: [243, 248, 253] },
};

/** `head` e `body` da tabela do PDF (jspdf-autotable). */
export function tabelaDoPdf({ relatorio, opcoes, visao, colunas }) {
  const cabecalho = cabecalhoDaTabela({ opcoes, visao, colunas });
  if (visao === 'resumo') {
    const { linhas, total } = relatorio.resumo;
    const negrito = (content) => ({ content, styles: { fontStyle: 'bold' } });
    return {
      head: [cabecalho],
      body: [
        ...linhas.map((l) => [l.colaboradorNome, String(l.total), formatarHoras(l.minutos)]),
        [negrito('Total'), negrito(String(total.total)), negrito(formatarHoras(total.minutos))],
      ],
    };
  }
  const colSpan = Math.max(cabecalho.length, 1);
  return {
    head: [cabecalho],
    body: linhasDaDetalhada(relatorio, colunas).map((linha) =>
      linha.tipo === 'passagem' ? linha.celulas : [{ content: linha.texto, colSpan, styles: ESTILOS_DO_PDF[linha.tipo] }]
    ),
  };
}

/** As linhas da planilha do Excel e as células mescladas (uma linha de texto na largura da tabela). */
export function planilhaDoExcel({ relatorio, opcoes, visao, colunas, filtros, emissao, rodape }) {
  const cabecalho = cabecalhoDaTabela({ opcoes, visao, colunas });
  const topo = [
    [TITULO_DO_RELATORIO],
    [`Data de emissão: ${emissao}`],
    [`Total: ${contagem(relatorio, visao)}`],
    [`Filtros: ${filtros}`],
    [],
    cabecalho,
  ];
  const mescladas = [0, 1, 2, 3];
  const linhas = [];
  if (visao === 'resumo') {
    const { linhas: doResumo, total } = relatorio.resumo;
    linhas.push(...doResumo.map((l) => [l.colaboradorNome, l.total, formatarHoras(l.minutos)]));
    linhas.push(['Total', total.total, formatarHoras(total.minutos)]);
  } else {
    linhasDaDetalhada(relatorio, colunas).forEach((linha, i) => {
      if (linha.tipo !== 'passagem') mescladas.push(topo.length + i);
      linhas.push(linha.tipo === 'passagem' ? linha.celulas : [linha.texto]);
    });
  }

  const ultimaColuna = cabecalho.length - 1;
  return {
    linhas: [...topo, ...linhas, [], ...rodape.map((texto) => [texto])],
    mesclas: ultimaColuna > 0 ? mescladas.map((r) => ({ s: { r, c: 0 }, e: { r, c: ultimaColuna } })) : [],
  };
}
