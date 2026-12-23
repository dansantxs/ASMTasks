'use client';

import { Fragment, useMemo, useState, useCallback } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/layout/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '../../../components/ui/layout/table';
import { Input } from '../../../components/ui/form/input';
import { Label } from '../../../components/ui/form/label';
import { Button } from '../../../components/ui/base/button';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/form/select';
import { Combobox } from '../../../components/ui/form/combobox';
import { FileSpreadsheet, FileText, Filter, History, ListChecks } from 'lucide-react';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import XLSX from '@/utils/exceljs-compat';
import { configuracoesPadrao, useConfiguracoesSistema } from '../../../services/configuracoes/api';
import { obterRodapeRelatorio, obterLogotipo } from '../../../services/configuracoes/reportBranding';
import TourGuia from '../../../components/TourGuia';
import { getHistoricoAtendimentos } from './api/historicoAtendimentos';
import { getAtendimentos, getClientes, getColaboradores } from '../../atendimentos/api/atendimentos';
import { useItensAgrupados, ETAPA_LANCAMENTO } from '../useItensAgrupados';
import { useDebouncedValue } from '../../../hooks/useDebouncedValue';
import { usePreferenciaLocal } from '../../../hooks/usePreferenciaLocal';
import { mesAtualParaInputs } from '../../../utils/periodoRelatorio';

const columns = [
  { id: 'dataHoraAcao', label: 'Data/Hora' },
  { id: 'tipoLabel', label: 'Ação' },
  { id: 'atendimentoId', label: 'ID' },
  { id: 'atendimentoTitulo', label: 'Título do Atendimento' },
  { id: 'atendimentoDescricao', label: 'Descrição do Atendimento' },
  { id: 'clienteNome', label: 'Cliente' },
  { id: 'colaboradorNome', label: 'Colaborador' },
  { id: 'statusAtualLabel', label: 'Status Atual' },
  { id: 'observacao', label: 'Observação' },
];

const reportTitle = 'Relatório de Histórico de Atendimentos';

const formatDateTime = (value) =>
  value
    ? new Intl.DateTimeFormat('pt-BR', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      }).format(new Date(value))
    : ' ';

// 'A' e o agendamento, gravado quando o atendimento e criado: sem ele, atendimento que ainda
// nao foi concluido nem cancelado nao apareceria neste relatorio. A data da linha e a data
// agendada do atendimento.
const getTipoLabel = (tipo) =>
  tipo === 'C' ? 'Conclusão' : tipo === 'R' ? 'Reabertura' : tipo === 'A' ? 'Agendamento' : ' ';
const getStatusLabel = (status) => (status === 'R' ? 'Concluído' : status === 'A' ? 'Agendado' : status ?? ' ');

// Enquanto o usuário ainda está digitando o ano no <input type="date">, o navegador já reporta
// um valor "completo" com o ano truncado (ex.: 0020-08-26 depois de digitar só "20") — sem essa
// checagem, isso vira uma busca com uma data absurda a cada tecla, derrubando o backend com
// "SqlDateTime overflow" antes do usuário terminar de digitar o ano.
function anoCompleto(dateValue) {
  const ano = Number(dateValue?.slice(0, 4));
  return Number.isFinite(ano) && ano >= 1753;
}

function toIsoStartOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  // COM-02: o período vai em hora local, sem fuso, como o banco grava (DateTime.Now); com
  // toISOString() ele chegava em UTC e o recorte do servidor andava 3 horas (issue #52).
  return `${dateValue}T00:00:00`;
}

function toIsoEndOfDay(dateValue) {
  if (!dateValue || !anoCompleto(dateValue)) return null;
  return `${dateValue}T23:59:59`;
}

export default function HistoricoAtendimentosReportPage() {
  const [search, setSearch] = useState('');
  const [tipoFilter, setTipoFilter] = useState('todos');
  const [clienteFilter, setClienteFilter] = useState('todos');
  const [colaboradorFilter, setColaboradorFilter] = useState('todos');
  // O periodo ja abre no mes corrente (dia 1 ate hoje) - ver utils/periodoRelatorio.
  const [dataInicioFilter, setDataInicioFilter] = useState(() => mesAtualParaInputs().inicio);
  const [dataFimFilter, setDataFimFilter] = useState(() => mesAtualParaInputs().fim);
  const [sortConfig, setSortConfig] = useState({ column: 'dataHoraAcao', direction: 'asc' });
  const [selectedColumns, setSelectedColumns] = useState(columns.map((c) => c.id));
  // Guardada por pessoa: a tela volta do jeito que ela deixou.
  const [visao, definirVisao] = usePreferenciaLocal('asm_relatorio_atendimentos_visao', 'agrupada');
  const { data: systemSettings = configuracoesPadrao } = useConfiguracoesSistema();

  const historicoQueryParams = useMemo(
    () => ({
      tipo: tipoFilter,
      clienteId: clienteFilter,
      colaboradorId: colaboradorFilter,
      dataInicio: toIsoStartOfDay(dataInicioFilter),
      dataFim: toIsoEndOfDay(dataFimFilter),
    }),
    [tipoFilter, clienteFilter, colaboradorFilter, dataInicioFilter, dataFimFilter]
  );
  // Espera o filtro parar de mudar por um instante antes de buscar — evita disparar uma busca a
  // cada tecla digitada (nas datas, isso também dava tempo pro ano ficar completo antes de valer).
  const historicoQueryParamsDebounced = useDebouncedValue(historicoQueryParams, 400);

  const { data: historicoApi = [], isLoading } = useQuery({
    queryKey: ['relatorio-historico-atendimentos', historicoQueryParamsDebounced],
    queryFn: () => getHistoricoAtendimentos(historicoQueryParamsDebounced),
  });

  const { data: clientesApi = [] } = useQuery({
    queryKey: ['relatorio-historico-clientes'],
    queryFn: getClientes,
  });

  // Serve para o cadastro (nome/nomeFantasia) e para a linha do relatório
  // (clienteNome/clienteNomeFantasia), que vêm com nomes de campo diferentes.
  const porFantasia = systemSettings.exibicaoNomeCliente === 'nomeFantasia';
  const resolverNomeCliente = (c) => {
    if (porFantasia && c.nomeFantasia) return c.nomeFantasia;
    return c.nome;
  };
  const resolverNomeClienteDaLinha = (item) => {
    if (porFantasia && item.clienteNomeFantasia) return item.clienteNomeFantasia;
    return item.clienteNome;
  };

  const clientes = useMemo(
    () =>
      clientesApi
        .filter((c) => c.ativo && c.matrizId == null)
        .sort((a, b) =>
          resolverNomeCliente(a).localeCompare(resolverNomeCliente(b), 'pt-BR', { sensitivity: 'base' })
        ),
    [clientesApi, porFantasia]
  );

  // Lista completa: o evento do histórico não traz quem lançou nem a observação de conclusão.
  const { data: atendimentosTodos = [] } = useQuery({
    queryKey: ['relatorio-historico-atendimentos-todos'],
    queryFn: getAtendimentos,
  });

  const { data: colaboradores = [] } = useQuery({
    queryKey: ['relatorio-historico-colaboradores'],
    queryFn: getColaboradores,
  });

  const data = useMemo(
    () =>
      historicoApi.map((item) => ({
        id: item.id,
        dataHoraAcao: formatDateTime(item.dataHoraAcao),
        rawDataHoraAcao: item.dataHoraAcao ? new Date(item.dataHoraAcao) : null,
        tipo: item.tipo,
        tipoLabel: getTipoLabel(item.tipo),
        atendimentoId: item.atendimentoId,
        atendimentoTitulo: item.atendimentoTitulo ?? ' ',
        atendimentoDescricao: item.atendimentoDescricao ?? ' ',
        clienteNome: resolverNomeClienteDaLinha(item) ?? ' ',
        colaboradorNome: item.colaboradorNome ?? ' ',
        statusAtual: item.atendimentoStatusAtual,
        statusAtualLabel: getStatusLabel(item.atendimentoStatusAtual),
        observacao: item.observacao ?? ' ',
      })),
    [historicoApi]
  );

  const filteredData = useMemo(
    () =>
      data.filter((item) => {
        const term = search.toLowerCase();
        if (!term) return true;

        return (
          item.atendimentoTitulo.toLowerCase().includes(term) ||
          item.atendimentoDescricao.toLowerCase().includes(term) ||
          item.observacao.toLowerCase().includes(term)
        );
      }),
    [data, search]
  );

  const sortedData = useMemo(() => {
    const dataToSort = [...filteredData];

    const compareStrings = (a = '', b = '') => a.localeCompare(b, 'pt-BR', { sensitivity: 'base' });
    const compareNumbers = (a, b) => a - b;
    const compareDates = (a, b) => {
      if (!a && !b) return 0;
      if (!a) return -1;
      if (!b) return 1;
      return a - b;
    };

    const sorters = {
      dataHoraAcao: (a, b) => compareDates(a.rawDataHoraAcao, b.rawDataHoraAcao),
      tipoLabel: (a, b) => compareStrings(a.tipoLabel, b.tipoLabel),
      atendimentoId: (a, b) => compareNumbers(a.atendimentoId, b.atendimentoId),
      atendimentoTitulo: (a, b) => compareStrings(a.atendimentoTitulo, b.atendimentoTitulo),
      atendimentoDescricao: (a, b) => compareStrings(a.atendimentoDescricao, b.atendimentoDescricao),
      clienteNome: (a, b) => compareStrings(a.clienteNome, b.clienteNome),
      colaboradorNome: (a, b) => compareStrings(a.colaboradorNome, b.colaboradorNome),
      statusAtualLabel: (a, b) => compareStrings(a.statusAtualLabel, b.statusAtualLabel),
      observacao: (a, b) => compareStrings(a.observacao, b.observacao),
    };

    const sorter = sorters[sortConfig.column];
    if (sorter) {
      dataToSort.sort((a, b) => (sortConfig.direction === 'asc' ? sorter(a, b) : sorter(b, a)));
    }

    return dataToSort;
  }, [filteredData, sortConfig]);

  // Os blocos vem do mesmo motor do Relatorio de Comissao: a linha de lancamento ("Atendimento")
  // e a de conclusao, montadas a partir do cadastro do atendimento e nao do evento cru.
  const { grupos } = useItensAgrupados({
    eventosAtendimento: historicoApi,
    atendimentos: atendimentosTodos,
    colaboradores,
    clientes: clientesApi,
    exibicaoNomeCliente: systemSettings.exibicaoNomeCliente,
    somenteConcluidas: false,
    tipoItem: 'atendimento',
  });

  // O motor devolve os itens na ordem em que os encontrou, que e a da consulta. Aqui a ordem
  // e explicita: pela linha de Atendimento, que e quando a demanda entrou, do mais antigo para
  // o mais recente.
  const dataDoAtendimento = (grupo) => {
    const lancamento = grupo.itens.find((item) => item.etapaNome === ETAPA_LANCAMENTO);
    if (lancamento?.rawDataHoraAcao) return lancamento.rawDataHoraAcao;
    // Item sem a linha de lancamento: vale a passagem mais antiga que ele tiver.
    return grupo.itens.reduce(
      (menor, item) =>
        item.rawDataHoraAcao && (!menor || item.rawDataHoraAcao < menor) ? item.rawDataHoraAcao : menor,
      null
    );
  };

  // A linha de Atendimento nao e um evento do historico: o motor a monta com a data de
  // cadastro do item, que nao passa pelo filtro de periodo. Num relatorio filtrado por data,
  // ela aparecia fora da janela escolhida - entao aqui ela so entra se couber no periodo.
  const inicioPeriodo = dataInicioFilter ? new Date(`${dataInicioFilter}T00:00:00`) : null;
  const fimPeriodo = dataFimFilter ? new Date(`${dataFimFilter}T23:59:59`) : null;
  const dentroDoPeriodo = (data) => {
    if (!data) return false;
    if (inicioPeriodo && data < inicioPeriodo) return false;
    if (fimPeriodo && data > fimPeriodo) return false;
    return true;
  };

  const gruposOrdenados = useMemo(
    () =>
      [...grupos]
        .map((grupo) => ({
          ...grupo,
          itens: grupo.itens.filter(
            (item) => item.etapaNome !== ETAPA_LANCAMENTO || dentroDoPeriodo(item.rawDataHoraAcao)
          ),
        }))
        .sort((a, b) => (dataDoAtendimento(a) ?? 0) - (dataDoAtendimento(b) ?? 0)),
    [grupos, dataInicioFilter, dataFimFilter]
  );

  const toggleColumn = (id) => {
    setSelectedColumns((prev) => (prev.includes(id) ? prev.filter((col) => col !== id) : [...prev, id]));
  };

  const handleSort = (columnId) => {
    setSortConfig((prev) =>
      prev.column === columnId
        ? { column: columnId, direction: prev.direction === 'asc' ? 'desc' : 'asc' }
        : { column: columnId, direction: 'asc' }
    );
  };

  const buildFiltersSummary = (activeColumns) => {
    const clienteNome = clienteFilter === 'todos'
      ? null
      : (() => {
          const achado = clientes.find((c) => c.id === Number(clienteFilter));
          return achado ? resolverNomeCliente(achado) : `#${clienteFilter}`;
        })();
    const colaboradorNome = colaboradorFilter === 'todos'
      ? null
      : colaboradores.find((c) => c.id === Number(colaboradorFilter))?.nome ?? `#${colaboradorFilter}`;

    const filters = [
      search ? `Busca: ${search}` : null,
      tipoFilter !== 'todos' ? `Ação: ${getTipoLabel(tipoFilter)}` : null,
      clienteNome ? `Cliente: ${clienteNome}` : null,
      colaboradorNome ? `Colaborador: ${colaboradorNome}` : null,
      dataInicioFilter ? `Data início: ${new Date(`${dataInicioFilter}T00:00:00`).toLocaleDateString('pt-BR')}` : null,
      dataFimFilter ? `Data fim: ${new Date(`${dataFimFilter}T00:00:00`).toLocaleDateString('pt-BR')}` : null,
    ].filter(Boolean);

    const columnsSummary =
      activeColumns.length > 0
        ? `Colunas: ${activeColumns.map((c) => c.label).join(', ')}`
        : 'Nenhuma coluna selecionada';

    const filtersSummary = filters.length > 0 ? filters.join(' | ') : 'Nenhum filtro aplicado';
    return { filtersSummary, columnsSummary };
  };

  const exportToPDF = async () => {
    const doc = new jsPDF();
    const activeColumns = columns.filter((c) => selectedColumns.includes(c.id));
    const { filtersSummary, columnsSummary } = buildFiltersSummary(activeColumns);
    // As exportações seguem a visão escolhida na tela.
    const colunasDaLinha = visao === 'agrupada' ? colunasVisiveis : activeColumns;
    const body = [];
    if (visao === 'agrupada') {
      gruposOrdenados.forEach((grupo, indice) => {
        body.push([
          {
            content: buildCabecalhoGrupo(grupo, indice + 1),
            colSpan: colunasDaLinha.length,
            styles: { fontStyle: 'bold', fillColor: [230, 240, 250] },
          },
        ]);
        grupo.itens.forEach((item) => body.push(colunasDaLinha.map((col) => valorDaLinha(item, col) ?? '')));
      });
    } else {
      sortedData.forEach((row) => body.push(colunasDaLinha.map((col) => row[col.id] ?? '')));
    }
    const emissionDate = new Date().toLocaleString('pt-BR');
    const logoDataUrl = await obterLogotipo(systemSettings);
    const footerLines = obterRodapeRelatorio(systemSettings);
    const pageWidth = doc.internal.pageSize.getWidth();
    const pageHeight = doc.internal.pageSize.getHeight();
    const filtersLines = doc.splitTextToSize(`Filtros: ${filtersSummary}`, pageWidth - 70);
    const columnsLines = doc.splitTextToSize(columnsSummary, pageWidth - 70);
    const headerEndY = 30 + (filtersLines.length * 6) + (columnsLines.length * 6);

    autoTable(doc, {
      head: [colunasDaLinha.map((c) => c.label)],
      body,
      styles: { fontSize: 8 },
      headStyles: { overflow: 'ellipsize' },
      margin: { top: headerEndY + 8, bottom: 28, left: 14, right: 14 },
      didDrawPage: () => {
        doc.setFontSize(12);
        doc.text(reportTitle, 14, 16);

        if (logoDataUrl) {
          doc.addImage(logoDataUrl, 'PNG', pageWidth - 50, 10, 36, 28);
        }

        doc.setFontSize(9);
        doc.text(`Data de emissão: ${emissionDate}`, 14, 24);
        doc.text(filtersLines, 14, 30);
        doc.text(columnsLines, 14, 30 + filtersLines.length * 6);

        doc.setDrawColor(200);
        doc.line(14, pageHeight - 18, pageWidth - 14, pageHeight - 18);

        doc.setFontSize(8);
        const visibleFooterLines = footerLines.slice(0, 4);
        const footerStartY = pageHeight - 8 - ((visibleFooterLines.length - 1) * 4);
        visibleFooterLines.forEach((line, index) => {
          doc.text(line, 14, footerStartY + (index * 4));
        });
        doc.text(`Pagina ${doc.internal.getNumberOfPages()}`, pageWidth - 14, pageHeight - 8, { align: 'right' });
      },
    });

    doc.save('relatorio-historico-atendimentos.pdf');
  };

  const exportToExcel = async () => {
    const activeColumns = columns.filter((c) => selectedColumns.includes(c.id));
    const { filtersSummary, columnsSummary } = buildFiltersSummary(activeColumns);
    const emissionDate = new Date().toLocaleString('pt-BR');
    const footerLines = obterRodapeRelatorio(systemSettings);

    const headerRows = [
      [reportTitle],
      [`Data de emissão: ${emissionDate}`],
      [`Filtros: ${filtersSummary}`],
      [columnsSummary],
      [],
      colunasDaLinha.map((c) => c.label),
    ];

    const colunasDaLinha = visao === 'agrupada' ? colunasVisiveis : activeColumns;
    const dataRows = [];
    if (visao === 'agrupada') {
      gruposOrdenados.forEach((grupo, indice) => {
        dataRows.push([buildCabecalhoGrupo(grupo, indice + 1)]);
        grupo.itens.forEach((item) => dataRows.push(colunasDaLinha.map((col) => valorDaLinha(item, col) ?? '')));
      });
    } else {
      sortedData.forEach((row) => dataRows.push(colunasDaLinha.map((col) => row[col.id] ?? '')));
    }
    const footerRows = [[], ...footerLines.map((line) => [line])];
    const worksheet = XLSX.utils.aoa_to_sheet([...headerRows, ...dataRows, ...footerRows]);

    if (colunasDaLinha.length > 1) {
      const lastColumnIndex = colunasDaLinha.length - 1;
      worksheet['!merges'] = [
        { s: { r: 0, c: 0 }, e: { r: 0, c: lastColumnIndex } },
        { s: { r: 1, c: 0 }, e: { r: 1, c: lastColumnIndex } },
        { s: { r: 2, c: 0 }, e: { r: 2, c: lastColumnIndex } },
        { s: { r: 3, c: 0 }, e: { r: 3, c: lastColumnIndex } },
      ];
    }

    const workbook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(workbook, worksheet, 'Histórico');
    await XLSX.writeFile(workbook, 'relatorio-historico-atendimentos.xlsx');
  };

  const iniciarTour = useCallback(() => {
    import('driver.js').then(({ driver }) => {
      const tour = driver({
        showProgress: true,
        progressText: '{{current}} de {{total}}',
        nextBtnText: 'Próximo →',
        prevBtnText: '← Anterior',
        doneBtnText: '✓ Concluir',
        overlayOpacity: 0.6,
        smoothScroll: true,
        steps: [
          {
            element: '#tour-relatorio-cabecalho',
            popover: { title: 'Histórico de Atendimentos', description: 'Acompanhe todas as conclusões e reaberturas de atendimentos num período, filtrando por cliente ou colaborador.', side: 'bottom', align: 'start' },
          },
          {
            element: '#tour-relatorio-exportar',
            popover: { title: 'Exportar Dados', description: 'Exporte em <strong>Excel (.xlsx)</strong> ou <strong>PDF</strong> com filtros e colunas selecionados.', side: 'bottom', align: 'end' },
          },
          {
            element: '#tour-relatorio-filtros',
            popover: { title: 'Filtros', description: 'Filtre por <strong>tipo de ação</strong>, <strong>cliente</strong>, <strong>colaborador</strong> e <strong>período</strong> (data início/fim). Os filtros de período são consultados diretamente no servidor.', side: 'bottom', align: 'start' },
          },
          {
            element: '#tour-relatorio-colunas',
            popover: { title: 'Seleção de Colunas', description: 'Escolha quais colunas serão exibidas e exportadas.', side: 'bottom', align: 'end' },
          },
          {
            element: '#tour-relatorio-tabela',
            popover: { title: 'Tabela de Resultados', description: 'Clique no cabeçalho de uma coluna para <strong>ordenar</strong>. Por padrão, em ordem cronológica: do mais antigo para o mais recente.', side: 'top', align: 'center' },
          },
          {
            element: '#tour-relatorio-filtros',
            popover: {
              title: 'Possíveis Erros e Dicas',
              description: '⚠️ <strong>Sem resultados:</strong> nenhum registro corresponde aos filtros aplicados — amplie os critérios ou limpe os filtros.<br>⛔ <strong>Sem colunas selecionadas:</strong> selecione ao menos uma coluna antes de exportar.<br>⛔ <strong>Erro ao exportar:</strong> verifique sua conexão e tente novamente. Se persistir, reduza os registros usando os filtros.',
              side: 'bottom',
              align: 'start',
            },
          },
        ],
      });
      tour.drive();
    });
  }, []);

  const activeColumns = columns.filter((c) => selectedColumns.includes(c.id));

  // Na visão agrupada estas sobem para o cabeçalho do bloco: identificam o atendimento e se
  // repetiriam em toda linha dele.
  // Na visão agrupada o bloco é o mesmo do Relatório de Comissão: o que identifica o atendimento
  // sobe para o cabeçalho e as linhas ficam só com a ação. As demais colunas do relatório não
  // existem nessas linhas, que são reconstruídas do cadastro e não do evento cru.
  const COLUNAS_DA_PASSAGEM = ['tipoLabel', 'colaboradorNome', 'dataHoraAcao', 'observacao'];

  // A linha do motor chama de `etapaNome` o que aqui é a coluna "Ação".
  const valorDaLinha = (item, col) => (col.id === 'tipoLabel' ? item.etapaNome : item[col.id]);
  const colunasVisiveis =
    visao === 'agrupada'
      ? activeColumns.filter((c) => COLUNAS_DA_PASSAGEM.includes(c.id))
      : activeColumns;

  const buildCabecalhoGrupo = (grupo, numero) => {
    const partes = [];
    if (selectedColumns.includes('clienteNome')) partes.push(grupo.clienteNome);
    if (selectedColumns.includes('atendimentoTitulo')) partes.push(grupo.tarefaTitulo);
    if (grupo.descricao?.trim()) partes.push(grupo.descricao.trim());
    const titulo = partes.length > 0 ? partes.join(' — ') : `Atendimento ${grupo.tarefaId}`;
    return numero ? `${numero} - ${titulo}` : titulo;
  };

  // Não retorna cedo em isLoading: isso desmontaria os campos de filtro (incluindo os de data) a
  // cada busca — inclusive as disparadas por cada tecla digitada — fazendo o campo perder o foco.
  // O carregamento é sinalizado dentro da tabela de resultados, mantendo os filtros montados.

  return (
    <div className="min-h-screen bg-background">
      <div className="container mx-auto py-8 px-4 space-y-4">
        <div className="flex items-center justify-between">
          <div id="tour-relatorio-cabecalho" className="flex items-center gap-3">
            <div className="p-2 bg-brand-blue/10 rounded-lg">
              <History className="h-6 w-6 text-brand-blue" />
            </div>
            <div>
              <h1>Relatório de Histórico de Atendimentos</h1>
              <p className="text-muted-foreground">Visualize, filtre e exporte conclusões e reaberturas</p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <TourGuia aoIniciar={iniciarTour} />
            <div id="tour-relatorio-exportar" className="flex gap-3">
              <Button variant="outline" className="flex items-center gap-2" onClick={exportToExcel}>
                <FileSpreadsheet className="h-4 w-4" /> Exportar Excel
              </Button>
              <Button className="bg-brand-blue hover:bg-brand-blue-dark flex items-center gap-2" onClick={exportToPDF}>
                <FileText className="h-4 w-4" /> Exportar PDF
              </Button>
            </div>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
          <Card id="tour-relatorio-filtros" className="lg:col-span-2">
            <CardHeader>
              <CardTitle className="flex items-center gap-2"><Filter className="h-5 w-5" /> Filtros</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div className="md:col-span-2">
                  <Label>Busca</Label>
                  <Input placeholder="Título, descrição ou observação" value={search} onChange={(e) => setSearch(e.target.value)} />
                </div>
                <div>
                  <Label>Ação</Label>
                  <Select value={tipoFilter} onValueChange={setTipoFilter}>
                    <SelectTrigger>
                      <SelectValue placeholder="Ação" />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="todos">Todos</SelectItem>
                      <SelectItem value="A">Agendamento</SelectItem>
                      <SelectItem value="C">Conclusão</SelectItem>
                      <SelectItem value="R">Reabertura</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
              </div>

              {/* Mesmo arranjo do Relatório de Comissão: três filtros por linha. */}
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <Label>Data início</Label>
                  <Input type="date" value={dataInicioFilter} onChange={(e) => setDataInicioFilter(e.target.value)} />
                </div>
                <div>
                  <Label>Data fim</Label>
                  <Input type="date" value={dataFimFilter} onChange={(e) => setDataFimFilter(e.target.value)} />
                </div>
                <div>
                  <Label>Cliente</Label>
                  <Combobox
                    value={clienteFilter}
                    onValueChange={setClienteFilter}
                    placeholder="Cliente"
                    searchPlaceholder="Buscar cliente..."
                    options={[
                      { value: 'todos', label: 'Todos' },
                      ...clientes.map((cliente) => ({ value: String(cliente.id), label: resolverNomeCliente(cliente) })),
                    ]}
                  />
                </div>
                <div>
                  <Label>Colaborador</Label>
                  <Combobox
                    value={colaboradorFilter}
                    onValueChange={setColaboradorFilter}
                    placeholder="Colaborador"
                    searchPlaceholder="Buscar colaborador..."
                    options={[
                      { value: 'todos', label: 'Todos' },
                      ...colaboradores
                        .slice()
                        .sort((a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }))
                        .map((colaborador) => ({ value: String(colaborador.id), label: colaborador.nome })),
                    ]}
                  />
                </div>
              </div>
            </CardContent>
          </Card>

          <Card id="tour-relatorio-colunas">
            <CardHeader>
              <CardTitle className="flex items-center gap-2"><ListChecks className="h-5 w-5" /> Colunas</CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-2 gap-2">
              {columns.map((col) => (
                <label key={col.id} className="flex items-center gap-2 text-sm">
                  <input
                    type="checkbox"
                    checked={selectedColumns.includes(col.id)}
                    onChange={() => toggleColumn(col.id)}
                  />
                  <span>{col.label}</span>
                </label>
              ))}
            </CardContent>
          </Card>
        </div>

        <Card id="tour-relatorio-tabela">
          <CardHeader>
            <CardTitle className="flex items-center justify-between flex-wrap gap-2">
              <span>
                {visao === 'agrupada'
                  ? `${gruposOrdenados.length} atendimento(s)`
                  : `${filteredData.length} resultado(s)`}
              </span>
              <div className="flex items-center gap-2">
                <span className="text-sm font-normal text-muted-foreground whitespace-nowrap">Visão</span>
                <Select value={visao} onValueChange={definirVisao}>
                  <SelectTrigger className="w-56"><SelectValue /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="agrupada">Agrupada por atendimento</SelectItem>
                    <SelectItem value="detalhada">Detalhada (log)</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </CardTitle>
          </CardHeader>
          <CardContent>
            <div className="overflow-x-auto">
              <Table>
                <TableHeader>
                  <TableRow className="bg-brand-blue/5">
                    {colunasVisiveis.map((col) => (
                      <TableHead key={col.id} className="font-semibold text-brand-blue">
                        {visao === 'agrupada' ? (
                          col.label
                        ) : (
                          <button
                            type="button"
                            onClick={() => handleSort(col.id)}
                            className="flex items-center gap-2 w-full text-left focus:outline-none"
                          >
                            <span>{col.label}</span>
                            {sortConfig.column === col.id && (
                              <span className="text-xs">{sortConfig.direction === 'asc' ? '▲' : '▼'}</span>
                            )}
                          </button>
                        )}
                      </TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {isLoading && (
                    <TableRow>
                      <TableCell colSpan={colunasVisiveis.length} className="text-center text-muted-foreground">
                        Carregando...
                      </TableCell>
                    </TableRow>
                  )}

                  {!isLoading && visao === 'detalhada' && sortedData.map((row) => (
                    <TableRow key={row.id} className="hover:bg-muted/40">
                      {activeColumns.map((col) => (
                        <TableCell key={col.id}>{row[col.id]}</TableCell>
                      ))}
                    </TableRow>
                  ))}

                  {!isLoading && visao === 'agrupada' && gruposOrdenados.map((grupo, indice) => (
                    <Fragment key={grupo.tarefaId}>
                      <TableRow className="bg-brand-blue/10 hover:bg-brand-blue/10">
                        <TableCell colSpan={colunasVisiveis.length} className="font-semibold text-brand-blue">
                          {buildCabecalhoGrupo(grupo, indice + 1)}
                        </TableCell>
                      </TableRow>
                      {grupo.itens.map((item) => (
                        <TableRow key={item.id} className="hover:bg-muted/40">
                          {colunasVisiveis.map((col) => (
                            <TableCell key={col.id}>{valorDaLinha(item, col)}</TableCell>
                          ))}
                        </TableRow>
                      ))}
                    </Fragment>
                  ))}

                  {!isLoading && visao === 'detalhada' && filteredData.length === 0 && (
                    <TableRow>
                      <TableCell colSpan={colunasVisiveis.length} className="text-center text-muted-foreground">
                        Nenhum registro encontrado com os filtros selecionados.
                      </TableCell>
                    </TableRow>
                  )}
                  {!isLoading && visao === 'agrupada' && gruposOrdenados.length === 0 && (
                    <TableRow>
                      <TableCell colSpan={colunasVisiveis.length} className="text-center text-muted-foreground">
                        Nenhum atendimento encontrado com os filtros selecionados.
                      </TableCell>
                    </TableRow>
                  )}
                </TableBody>
              </Table>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
