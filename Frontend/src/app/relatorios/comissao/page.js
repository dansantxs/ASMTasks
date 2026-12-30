'use client';

import { Fragment, useCallback, useMemo, useState } from 'react';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/layout/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '../../../components/ui/layout/table';
import { Label } from '../../../components/ui/form/label';
import { Button } from '../../../components/ui/base/button';
import { Input } from '../../../components/ui/form/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/form/select';
import { Combobox } from '../../../components/ui/form/combobox';
import { Alert, AlertDescription, AlertTitle } from '../../../components/ui/feedback/alert/alert';
import { AlertCircle, DollarSign, FileSpreadsheet, FileText, Filter, ListChecks } from 'lucide-react';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import XLSX from '@/utils/exceljs-compat';
import { configuracoesPadrao, useConfiguracoesSistema } from '../../../services/configuracoes/api';
import { obterRodapeRelatorio, obterLogotipo } from '../../../services/configuracoes/reportBranding';
import TourGuia from '../../../components/TourGuia';
import { getColaboradoresKanban, getClientesKanban } from '../../projetos/kanban/api/kanban';
import { useDebouncedValue } from '../../../hooks/useDebouncedValue';
import { getPeriodoPadrao, getRelatorioComissao } from './api/comissao';
import { compararTexto, periodoParaBuscar, toIsoEndOfDay, toIsoStartOfDay } from './regrasComissao';
import {
  TITULO_DO_RELATORIO,
  cabecalhoDoItem,
  colunasDaTabela,
  contagem,
  formatarHoras,
  planilhaDoExcel,
  rotuloTotalResumo,
  tabelaDoPdf,
  temposDoItem,
  textoDaCelula,
  tituloDaSecao,
  todasColunas,
} from './apresentacaoComissao';
import { opcaoDeCliente } from '../../../utils/nomeCliente';

// Ordenação dos itens (tarefas/atendimentos) DENTRO de cada colaborador. A ordem entre
// colaboradores é sempre alfabética; aqui só se escolhe a chave principal (a outra vira desempate).
const ordensSecundarias = [
  { id: 'cliente', label: 'Cliente' },
  { id: 'data', label: 'Data' },
];

export default function RelatorioComissaoPage() {
  // COM-01: abre no último mês completo, que vem do servidor. Até a pessoa mexer nas datas, vale ele.
  const {
    data: periodoPadrao,
    isPending: carregandoPeriodo,
    error: erroDoPeriodo,
  } = useQuery({ queryKey: ['relatorio-comissao-periodo-padrao'], queryFn: getPeriodoPadrao });
  const [periodoEscolhido, setPeriodoEscolhido] = useState(null); // { inicio, fim } | null
  const { inicio: dataInicioFilter, fim: dataFimFilter } = periodoEscolhido ?? periodoPadrao ?? { inicio: '', fim: '' };
  const escolherData = (campo, valor) =>
    setPeriodoEscolhido({ inicio: dataInicioFilter, fim: dataFimFilter, [campo]: valor });
  const [colaboradorFilter, setColaboradorFilter] = useState('todos');
  const [clienteFilter, setClienteFilter] = useState('todos');
  const [tipoItemFilter, setTipoItemFilter] = useState('todos'); // todos | tarefa | atendimento | teste
  const [selectedColumns, setSelectedColumns] = useState(todasColunas.map((c) => c.id));
  // Agrupamento: por Colaborador(Desenvolvedor), ou por quem testou quando o Tipo é "Teste";
  // só a ordenação secundária dos itens é ajustável.
  const [sortConfig, setSortConfig] = useState({ ordem: 'cliente', direction: 'asc' });
  const [viewMode, setViewMode] = useState('detalhado'); // detalhado | resumo
  const [totalizarPor, setTotalizarPor] = useState('elaboracao'); // elaboracao | teste — só no Resumo
  const { data: systemSettings = configuracoesPadrao } = useConfiguracoesSistema();

  // Espera a data parar de mudar por um instante antes de buscar: evita disparar uma busca a cada
  // tecla digitada, e dá tempo de o ano ficar completo.
  const periodoEscolhidoAtrasado = useDebouncedValue(periodoEscolhido, 400);
  const periodoDaBusca = periodoParaBuscar(periodoEscolhidoAtrasado, periodoPadrao);

  const tipoAprovacao = tipoItemFilter === 'teste';
  // A visão (Detalhada ou Resumo) fica fora: as duas vêm na mesma resposta.
  const opcoes = {
    dataInicio: toIsoStartOfDay(periodoDaBusca?.inicio),
    dataFim: toIsoEndOfDay(periodoDaBusca?.fim),
    tipo: tipoItemFilter,
    colaboradorId: colaboradorFilter === 'todos' ? null : colaboradorFilter,
    clienteId: clienteFilter === 'todos' ? null : clienteFilter,
    ordem: sortConfig.ordem,
    direcao: sortConfig.direction,
    totalizarPor,
  };
  const {
    data: resposta,
    error: erroDoRelatorio,
    isPlaceholderData: mostrandoAnterior,
  } = useQuery({
    queryKey: ['relatorio-comissao', opcoes],
    // As opções vão junto com o relatório para os textos da tela acompanharem o que está nela
    // enquanto o próximo não chega.
    queryFn: async () => ({ opcoes, relatorio: await getRelatorioComissao(opcoes) }),
    enabled: periodoDaBusca !== null,
    placeholderData: keepPreviousData,
  });
  // Sem período a buscar, o relatório anterior sai da tela: nenhum outro está a caminho.
  const relatorio = periodoDaBusca ? resposta?.relatorio : undefined;
  const opcoesDoRelatorio = resposta?.opcoes ?? opcoes;
  // O que está na tela ainda não é o que os filtros pedem.
  const atualizando = mostrandoAnterior || periodoEscolhido !== periodoEscolhidoAtrasado;
  const podeExportar = Boolean(relatorio) && !atualizando;

  const { data: colaboradoresRaw = [] } = useQuery({
    queryKey: ['relatorio-comissao-colaboradores'],
    queryFn: getColaboradoresKanban,
  });

  const { data: clientesRaw = [] } = useQuery({
    queryKey: ['relatorio-comissao-clientes'],
    queryFn: getClientesKanban,
  });

  const exibicaoNomeCliente = systemSettings?.exibicaoNomeCliente ?? 'razaoSocial';

  // Cliente vindo do cadastro (id, nome, nomeFantasia) — usado no filtro
  function resolverNomeClienteCadastro(cliente) {
    if (exibicaoNomeCliente === 'nomeFantasia' && cliente.nomeFantasia) return cliente.nomeFantasia;
    return cliente.nome ?? '';
  }

  const colaboradores = useMemo(
    () =>
      colaboradoresRaw
        .filter((c) => c.ativo !== false)
        .sort((a, b) => compararTexto(a.nome, b.nome)),
    [colaboradoresRaw]
  );
  const clientes = useMemo(
    () =>
      clientesRaw
        .filter((c) => c.ativo !== false)
        .sort((a, b) => compararTexto(resolverNomeClienteCadastro(a), resolverNomeClienteCadastro(b))),
    [clientesRaw, exibicaoNomeCliente]
  );

  const colunasDaDetalhada = colunasDaTabela(selectedColumns);
  const numColunas = viewMode === 'resumo' ? 3 : Math.max(colunasDaDetalhada.length, 1);

  // No lugar das linhas, quando não há relatório para mostrar. O erro aparece acima da tabela.
  const temLinhas = Boolean(relatorio) && (viewMode === 'resumo' ? relatorio.resumo.linhas : relatorio.secoes).length > 0;
  let mensagemDaTabela = null;
  if (relatorio) {
    if (!temLinhas) mensagemDaTabela = 'Nenhum registro encontrado com os filtros selecionados.';
  } else if (erroDoRelatorio) {
    mensagemDaTabela = 'O relatório não foi carregado.';
  } else if (carregandoPeriodo || periodoParaBuscar(periodoEscolhido, periodoPadrao)) {
    mensagemDaTabela = 'Carregando...';
  } else {
    mensagemDaTabela = 'Preencha as duas datas, com o ano completo, para gerar o relatório.';
  }

  const toggleColumn = (id) => {
    setSelectedColumns((prev) => (prev.includes(id) ? prev.filter((col) => col !== id) : [...prev, id]));
  };

  const buildFiltersSummary = () => {
    const colaboradorNome =
      colaboradorFilter === 'todos'
        ? null
        : colaboradores.find((c) => c.id === Number(colaboradorFilter))?.nome ?? `#${colaboradorFilter}`;
    const clienteEncontrado = clienteFilter === 'todos' ? null : clientes.find((c) => c.id === Number(clienteFilter));
    const clienteNome =
      clienteFilter === 'todos'
        ? null
        : clienteEncontrado
          ? resolverNomeClienteCadastro(clienteEncontrado)
          : `#${clienteFilter}`;

    const tipoLabel =
      tipoItemFilter === 'tarefa'
        ? 'Elaboração'
        : tipoItemFilter === 'atendimento'
          ? 'Atendimentos'
          : tipoItemFilter === 'teste'
            ? 'Aprovação (tarefas, por quem testou)'
            : null;

    const filters = [
      dataInicioFilter ? `Data início: ${new Date(`${dataInicioFilter}T00:00:00`).toLocaleDateString('pt-BR')}` : null,
      dataFimFilter ? `Data fim: ${new Date(`${dataFimFilter}T00:00:00`).toLocaleDateString('pt-BR')}` : null,
      tipoLabel ? `Tipo: ${tipoLabel}` : null,
      colaboradorNome ? `Elaborado por: ${colaboradorNome}` : null,
      clienteNome ? `Cliente: ${clienteNome}` : null,
      viewMode === 'resumo'
        ? `Visão: Resumo (total e horas por colaborador, por ${totalizarPor === 'teste' ? 'aprovação' : 'elaboração'})`
        : null,
    ].filter(Boolean);

    return filters.length > 0 ? filters.join(' | ') : 'Nenhum filtro aplicado';
  };

  const exportToPDF = async () => {
    const doc = new jsPDF();
    const filtersSummary = buildFiltersSummary();
    const emissionDate = new Date().toLocaleString('pt-BR');
    const logoDataUrl = await obterLogotipo(systemSettings);
    const footerLines = obterRodapeRelatorio(systemSettings);
    const pageWidth = doc.internal.pageSize.getWidth();
    const pageHeight = doc.internal.pageSize.getHeight();
    const countLine = `Total: ${contagem(relatorio, viewMode)}`;
    const filtersLines = doc.splitTextToSize(`Filtros: ${filtersSummary}`, pageWidth - 70);
    const headerEndY = 30 + 6 + filtersLines.length * 6;

    autoTable(doc, {
      ...tabelaDoPdf({ relatorio, opcoes: opcoesDoRelatorio, visao: viewMode, colunas: selectedColumns }),
      styles: { fontSize: 8 },
      headStyles: { overflow: 'ellipsize' },
      margin: { top: headerEndY + 8, bottom: 28, left: 14, right: 14 },
      didDrawPage: () => {
        doc.setFontSize(12);
        doc.text(TITULO_DO_RELATORIO, 14, 16);
        if (logoDataUrl) doc.addImage(logoDataUrl, 'PNG', pageWidth - 50, 10, 36, 28);
        doc.setFontSize(9);
        doc.text(`Data de emissão: ${emissionDate}`, 14, 24);
        doc.text(countLine, 14, 30);
        doc.text(filtersLines, 14, 36);
        doc.setDrawColor(200);
        doc.line(14, pageHeight - 18, pageWidth - 14, pageHeight - 18);
        doc.setFontSize(8);
        const visibleFooterLines = footerLines.slice(0, 4);
        const footerStartY = pageHeight - 8 - (visibleFooterLines.length - 1) * 4;
        visibleFooterLines.forEach((line, index) => {
          doc.text(line, 14, footerStartY + index * 4);
        });
        doc.text(`Pagina ${doc.internal.getNumberOfPages()}`, pageWidth - 14, pageHeight - 8, { align: 'right' });
      },
    });

    doc.save('relatorio-comissao.pdf');
  };

  const exportToExcel = async () => {
    const { linhas, mesclas } = planilhaDoExcel({
      relatorio,
      opcoes: opcoesDoRelatorio,
      visao: viewMode,
      colunas: selectedColumns,
      filtros: buildFiltersSummary(),
      emissao: new Date().toLocaleString('pt-BR'),
      rodape: obterRodapeRelatorio(systemSettings),
    });
    const worksheet = XLSX.utils.aoa_to_sheet(linhas);
    worksheet['!merges'] = mesclas;

    const workbook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(workbook, worksheet, 'Comissão');
    await XLSX.writeFile(workbook, 'relatorio-comissao.xlsx');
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
            element: '#tour-comissao-cabecalho',
            popover: {
              title: 'Relatório de Comissão',
              description:
                'Base de cálculo da comissão: tarefas que chegaram na etapa final e atendimentos concluídos no período. Cada item aparece sob o <strong>Colaborador(Desenvolvedor)</strong> — quem fez a etapa de desenvolvimento (ou concluiu o atendimento). Em <strong>Tipo: Aprovação</strong>, as mesmas tarefas aparecem sob quem fez a <strong>etapa de teste</strong>.',
              side: 'bottom',
              align: 'start',
            },
          },
          {
            element: '#tour-comissao-exportar',
            popover: { title: 'Exportar Dados', description: 'Exporte em <strong>Excel (.xlsx)</strong> ou <strong>PDF</strong> respeitando os filtros, colunas e a visão (Detalhada ou Resumo).', side: 'bottom', align: 'end' },
          },
          {
            element: '#tour-comissao-filtros',
            popover: { title: 'Filtros', description: 'Filtre por <strong>período</strong>, <strong>tipo</strong> (Elaboração, Atendimentos ou Aprovação — esta última traz só tarefas, agrupadas e somadas por quem as aprovou na etapa de teste, deixando de fora as que não passaram por ela), <strong>elaborado por</strong> e <strong>cliente</strong>. <strong>Elaborado por</strong> traz os itens <strong>creditados</strong> à pessoa — a tarefa que ela elaborou e o atendimento que ela concluiu; ter só lançado ou testado não traz o item. Dentro de cada item, as etapas das outras pessoas continuam visíveis. Quem fez o teste aparece na linha da etapa de teste, dentro de cada item.', side: 'bottom', align: 'start' },
          },
          {
            element: '#tour-comissao-colunas',
            popover: { title: 'Seleção de Colunas', description: 'Escolha quais colunas aparecem nas linhas de etapa e no cabeçalho de cada item.', side: 'bottom', align: 'end' },
          },
          {
            element: '#tour-comissao-visao',
            popover: { title: 'Visão e Ordenação', description: '<strong>Detalhada</strong>: todas as etapas de cada item, numeradas por colaborador.<br><strong>Resumo</strong>: a quantidade de itens e as <strong>horas realizadas</strong> por colaborador, totalizadas por <strong>Elaboração</strong> (desenvolvimento e atendimentos concluídos) ou por <strong>Aprovação</strong> (quem fez a etapa de teste) — com <strong>Tipo: Aprovação</strong> o total já sai por quem aprovou e esse seletor não aparece. As horas são o tempo de execução (elaboração), o tempo de teste (aprovação) ou a duração agendada (atendimento, que não tem cronômetro); o tempo da tarefa é o do histórico inteiro dela, inclusive de meses anteriores.<br>A ordem dos itens dentro do colaborador pode ser <strong>Cliente → Data</strong> ou <strong>Data → Cliente</strong>.', side: 'bottom', align: 'end' },
          },
          {
            element: '#tour-comissao-tabela',
            popover: { title: 'Resultados', description: 'Seções por colaborador, cada item numerado (1, 2, 3…). A linha <strong>Atendimento</strong> (quem lançou) abre cada tarefa. Etapas repetidas aparecem só na ocorrência mais recente.', side: 'top', align: 'center' },
          },
        ].filter((p) => !p.element || document.querySelector(p.element)),
      });
      tour.drive();
    });
  }, []);

  // Não retorna cedo enquanto carrega: isso desmontaria os campos de filtro (incluindo os de data) a
  // cada busca — inclusive as disparadas por cada tecla digitada — fazendo o campo perder o foco.
  // O carregamento é sinalizado dentro da tabela de resultados, mantendo os filtros montados.
  return (
    <div className="min-h-screen bg-background">
      <div className="container mx-auto py-8 px-4 space-y-4">
        <div className="flex items-center justify-between">
          <div id="tour-comissao-cabecalho" className="flex items-center gap-3">
            <div className="p-2 bg-brand-blue/10 rounded-lg">
              <DollarSign className="h-6 w-6 text-brand-blue" />
            </div>
            <div>
              <h1>Relatório de Comissão</h1>
              <p className="text-muted-foreground">
                {tipoAprovacao
                  ? 'Tarefas concluídas no período, agrupadas por quem fez a etapa de teste, com as etapas percorridas e os responsáveis'
                  : 'Tarefas e atendimentos concluídos no período, agrupados por Colaborador(Desenvolvedor), com as etapas percorridas e os responsáveis'}
              </p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <TourGuia aoIniciar={iniciarTour} />
            <div id="tour-comissao-exportar" className="flex items-center gap-3">
              <Button variant="outline" className="flex items-center gap-2" disabled={!podeExportar} onClick={exportToExcel}>
                <FileSpreadsheet className="h-4 w-4" /> Exportar Excel
              </Button>
              <Button className="bg-brand-blue hover:bg-brand-blue-dark flex items-center gap-2" disabled={!podeExportar} onClick={exportToPDF}>
                <FileText className="h-4 w-4" /> Exportar PDF
              </Button>
            </div>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
          <Card className="lg:col-span-2">
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Filter className="h-5 w-5" /> Filtros
              </CardTitle>
            </CardHeader>
            <CardContent>
              <div id="tour-comissao-filtros" className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <Label htmlFor="comissao-data-inicio">Data início</Label>
                  <Input
                    id="comissao-data-inicio"
                    type="date"
                    value={dataInicioFilter}
                    disabled={carregandoPeriodo}
                    onChange={(e) => escolherData('inicio', e.target.value)}
                  />
                </div>
                <div>
                  <Label htmlFor="comissao-data-fim">Data fim</Label>
                  <Input
                    id="comissao-data-fim"
                    type="date"
                    value={dataFimFilter}
                    disabled={carregandoPeriodo}
                    onChange={(e) => escolherData('fim', e.target.value)}
                  />
                </div>
                <div>
                  <Label>Tipo</Label>
                  <Select value={tipoItemFilter} onValueChange={setTipoItemFilter}>
                    <SelectTrigger><SelectValue placeholder="Tipo" /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="todos">Todos</SelectItem>
                      <SelectItem value="tarefa">Elaboração</SelectItem>
                      <SelectItem value="atendimento">Atendimentos</SelectItem>
                      <SelectItem value="teste">Aprovação</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label>Elaborado por</Label>
                  <Combobox
                    value={colaboradorFilter}
                    onValueChange={setColaboradorFilter}
                    placeholder="Elaborado por"
                    searchPlaceholder="Buscar colaborador..."
                    options={[
                      { value: 'todos', label: 'Todos' },
                      ...colaboradores.map((c) => ({ value: String(c.id), label: c.nome })),
                    ]}
                  />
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
                      ...clientes.map((c) => opcaoDeCliente(c, exibicaoNomeCliente)),
                    ]}
                  />
                </div>
              </div>
              {erroDoPeriodo && !periodoDaBusca && (
                <Alert variant="destructive" className="mt-4">
                  <AlertCircle />
                  <AlertTitle>O período padrão não foi carregado</AlertTitle>
                  <AlertDescription>
                    {erroDoPeriodo.message} Preencha as duas datas nos campos acima.
                  </AlertDescription>
                </Alert>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2"><ListChecks className="h-5 w-5" /> Colunas</CardTitle>
            </CardHeader>
            <CardContent id="tour-comissao-colunas" className="grid grid-cols-2 gap-2">
              {todasColunas.map((col) => (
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

        <Card>
          <CardHeader>
            <CardTitle className="flex items-center justify-between flex-wrap gap-3">
              <span>
                {relatorio ? contagem(relatorio, viewMode) : 'Relatório'}
                {relatorio && atualizando && (
                  <span role="status" className="ml-2 text-sm font-normal text-muted-foreground">Atualizando...</span>
                )}
              </span>
              <div id="tour-comissao-visao" className="flex items-center gap-2 text-sm font-normal flex-wrap">
                <Label className="whitespace-nowrap">Visão</Label>
                <Select value={viewMode} onValueChange={setViewMode}>
                  <SelectTrigger className="w-40"><SelectValue /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="detalhado">Detalhada</SelectItem>
                    <SelectItem value="resumo">Resumo (total)</SelectItem>
                  </SelectContent>
                </Select>
                {/* Com Tipo = Teste o total já sai por testador; o seletor seria outra forma de
                    dizer o mesmo, e permitiria a combinação sem sentido "Teste / por Elaboração". */}
                {viewMode === 'resumo' && !tipoAprovacao && (
                  <>
                    <Label className="whitespace-nowrap">Totalizar por</Label>
                    <Select value={totalizarPor} onValueChange={setTotalizarPor}>
                      <SelectTrigger className="w-36"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        <SelectItem value="elaboracao">Elaboração</SelectItem>
                        <SelectItem value="teste">Aprovação</SelectItem>
                      </SelectContent>
                    </Select>
                  </>
                )}
                {viewMode === 'detalhado' && (
                  <>
                    <Label className="whitespace-nowrap">Ordenar por</Label>
                    <Select
                      value={sortConfig.ordem}
                      onValueChange={(ordem) => setSortConfig((prev) => ({ ...prev, ordem }))}
                    >
                      <SelectTrigger className="w-32"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        {ordensSecundarias.map((o) => (
                          <SelectItem key={o.id} value={o.id}>{o.label}</SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={() => setSortConfig((prev) => ({ ...prev, direction: prev.direction === 'asc' ? 'desc' : 'asc' }))}
                      title={sortConfig.direction === 'asc' ? 'Crescente' : 'Decrescente'}
                    >
                      {sortConfig.direction === 'asc' ? '▲' : '▼'}
                    </Button>
                  </>
                )}
              </div>
            </CardTitle>
          </CardHeader>
          <CardContent>
            {erroDoRelatorio && (
              <Alert variant="destructive" className="mb-4">
                <AlertCircle />
                <AlertTitle>Não foi possível gerar o relatório</AlertTitle>
                <AlertDescription>{erroDoRelatorio.message}</AlertDescription>
              </Alert>
            )}
            <div id="tour-comissao-tabela" className={`overflow-x-auto ${relatorio && atualizando ? 'opacity-60' : ''}`}>
              <Table>
                <TableHeader>
                  {viewMode === 'resumo' ? (
                    <TableRow className="bg-brand-blue/5">
                      <TableHead className="font-semibold text-brand-blue">Colaborador</TableHead>
                      <TableHead className="font-semibold text-brand-blue text-right">
                        {rotuloTotalResumo(opcoesDoRelatorio)}
                      </TableHead>
                      <TableHead className="font-semibold text-brand-blue text-right">Horas</TableHead>
                    </TableRow>
                  ) : (
                    <TableRow className="bg-brand-blue/5">
                      {colunasDaDetalhada.map((col) => (
                        <TableHead key={col.id} className="font-semibold text-brand-blue">{col.label}</TableHead>
                      ))}
                    </TableRow>
                  )}
                </TableHeader>
                <TableBody>
                  {mensagemDaTabela && (
                    <TableRow>
                      <TableCell colSpan={numColunas} className="text-center text-muted-foreground">
                        {mensagemDaTabela}
                      </TableCell>
                    </TableRow>
                  )}
                  {temLinhas && viewMode === 'resumo' && (
                    <>
                      {relatorio.resumo.linhas.map((r) => (
                        <TableRow key={r.colaboradorId} className="hover:bg-muted/40">
                          <TableCell>{r.colaboradorNome}</TableCell>
                          <TableCell className="text-right font-semibold">{r.total}</TableCell>
                          <TableCell className="text-right">{formatarHoras(r.minutos)}</TableCell>
                        </TableRow>
                      ))}
                      <TableRow className="border-t-2 bg-muted/30">
                        <TableCell className="font-semibold">Total</TableCell>
                        <TableCell className="text-right font-semibold">{relatorio.resumo.total.total}</TableCell>
                        <TableCell className="text-right font-semibold">
                          {formatarHoras(relatorio.resumo.total.minutos)}
                        </TableCell>
                      </TableRow>
                    </>
                  )}
                  {temLinhas && viewMode !== 'resumo' && relatorio.secoes.map((secao) => (
                    <Fragment key={secao.colaboradorId}>
                      <TableRow className="bg-brand-blue/20 hover:bg-brand-blue/20">
                        <TableCell colSpan={numColunas} className="font-bold text-brand-blue">
                          {tituloDaSecao(secao)}
                        </TableCell>
                      </TableRow>
                      {secao.itens.map((item) => {
                        const tempos = temposDoItem(item, selectedColumns);
                        return (
                          <Fragment key={`${item.tipo}-${item.id}`}>
                            <TableRow className="bg-brand-blue/10 hover:bg-brand-blue/10">
                              <TableCell colSpan={numColunas} className="font-semibold text-brand-blue">
                                {cabecalhoDoItem(item, selectedColumns)}
                              </TableCell>
                            </TableRow>
                            {tempos && (
                              <TableRow className="bg-brand-blue/5 hover:bg-brand-blue/5">
                                <TableCell colSpan={numColunas} className="text-xs text-muted-foreground">
                                  {tempos}
                                </TableCell>
                              </TableRow>
                            )}
                            {item.linhas.map((linha, i) => (
                              <TableRow key={i} className="hover:bg-muted/40">
                                {colunasDaDetalhada.map((col) => (
                                  <TableCell key={col.id}>{textoDaCelula(linha, col.id)}</TableCell>
                                ))}
                              </TableRow>
                            ))}
                          </Fragment>
                        );
                      })}
                    </Fragment>
                  ))}
                </TableBody>
              </Table>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
