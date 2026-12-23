'use client';

import { Fragment, useCallback, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/layout/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '../../../components/ui/layout/table';
import { Label } from '../../../components/ui/form/label';
import { Button } from '../../../components/ui/base/button';
import { Input } from '../../../components/ui/form/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/form/select';
import { Combobox } from '../../../components/ui/form/combobox';
import { DollarSign, FileSpreadsheet, FileText, Filter, ListChecks } from 'lucide-react';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import XLSX from '@/utils/exceljs-compat';
import { configuracoesPadrao, useConfiguracoesSistema } from '../../../services/configuracoes/api';
import { obterRodapeRelatorio, obterLogotipo } from '../../../services/configuracoes/reportBranding';
import TourGuia from '../../../components/TourGuia';
import { getHistoricoTarefas } from '../projetos-historico/api/historicoTarefas';
import { getColaboradoresKanban, getClientesKanban, getEtapasKanban } from '../../projetos/kanban/api/kanban';
import { getHistoricoAtendimentos } from '../atendimentos-historico/api/historicoAtendimentos';
import { getAtendimentos } from '../../atendimentos/api/atendimentos';
import { useDebouncedValue } from '../../../hooks/useDebouncedValue';
import { useItensAgrupados, formatarTempoComPrevisto, formatarHoras } from '../useItensAgrupados';

// Colunas que formam o cabeçalho de cada grupo (cliente / projeto / tarefa / descrição)
const colunasGrupo = [
  { id: 'clienteNome', label: 'Cliente' },
  { id: 'projetoTitulo', label: 'Projeto' },
  { id: 'tarefaTitulo', label: 'Tarefa/Atendimento' },
  { id: 'descricao', label: 'Descrição' },
  // Não é uma coluna da tabela: é a linha de tempos abaixo do cabeçalho do item. Fica aqui para
  // poder ser desligada junto com as outras, na tela e nas exportações.
  { id: 'tempos', label: 'Tempos (execução/teste)' },
];

// Colunas exibidas em cada linha de passagem de etapa, dentro do grupo
const colunasLinha = [
  { id: 'etapaNome', label: 'Etapa' },
  { id: 'colaboradorNome', label: 'Colaborador' },
  { id: 'dataHoraAcao', label: 'Data/Hora' },
  { id: 'observacao', label: 'Observação' },
];

const todasColunas = [...colunasGrupo, ...colunasLinha];
const reportTitle = 'Relatório de Comissão';

// Ordenação dos itens (tarefas/atendimentos) DENTRO de cada colaborador. A ordem entre
// colaboradores é sempre alfabética; aqui só se escolhe a chave principal (a outra vira desempate).
const ordensSecundarias = [
  { id: 'cliente', label: 'Cliente' },
  { id: 'data', label: 'Data' },
];

function paraInputDate(data) {
  const ano = data.getFullYear();
  const mes = String(data.getMonth() + 1).padStart(2, '0');
  const dia = String(data.getDate()).padStart(2, '0');
  return `${ano}-${mes}-${dia}`;
}

// Período padrão do relatório: o último mês COMPLETO (o anterior ao atual). Logo depois da virada
// do mês, o que interessa pra comissão é o mês que fechou, não o que mal começou.
function ultimoMesCompleto(data) {
  return {
    inicio: new Date(data.getFullYear(), data.getMonth() - 1, 1),
    fim: new Date(data.getFullYear(), data.getMonth(), 0), // dia 0 do mês atual = último dia do anterior
  };
}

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

const compararTexto = (a, b) =>
  (a ?? '').localeCompare(b ?? '', 'pt-BR', { sensitivity: 'base' });

export default function RelatorioComissaoPage() {
  const hoje = new Date();
  const periodoPadrao = ultimoMesCompleto(hoje);
  const [dataInicioFilter, setDataInicioFilter] = useState(() => paraInputDate(periodoPadrao.inicio));
  const [dataFimFilter, setDataFimFilter] = useState(() => paraInputDate(periodoPadrao.fim));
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

  // Não filtra por tipo nem por colaborador no servidor: para saber quem ficou com uma etapa
  // é preciso ver TODAS as reatribuições da tarefa (mudanças de etapa e de colaborador), mesmo
  // as de outros colaboradores — filtrar por colaborador aqui perderia justamente os eventos
  // necessários pra reconstruir a atribuição correta (ver useItensAgrupados).
  // O período escolhe as tarefas, mas cada uma vem com o histórico inteiro até o fim dele
  // (COM-02): a tarefa elaborada num mês e concluída no outro precisa da elaboração e do teste
  // do mês anterior para o crédito sair certo.
  const queryParams = useMemo(
    () => ({
      clienteId: clienteFilter,
      dataInicio: toIsoStartOfDay(dataInicioFilter),
      dataFim: toIsoEndOfDay(dataFimFilter),
      historicoCompleto: true,
    }),
    [clienteFilter, dataInicioFilter, dataFimFilter]
  );
  // Espera o filtro parar de mudar por um instante antes de buscar — evita disparar uma busca a
  // cada tecla digitada (nas datas, isso também dava tempo pro ano ficar completo antes de valer).
  const queryParamsDebounced = useDebouncedValue(queryParams, 400);

  const { data: historicoApi = { registros: [], totalTarefas: 0 }, isLoading: isLoadingTarefas } = useQuery({
    queryKey: ['relatorio-comissao', queryParamsDebounced],
    queryFn: () => getHistoricoTarefas(queryParamsDebounced),
  });

  // Atendimentos também contam pra comissão. Diferente de tarefa, não têm etapas — só um evento
  // de conclusão ('C' = marcado como Realizado). Busca só as conclusões do período; a lista de
  // colaboradores atribuídos de cada uma vem de `atendimentosTodos` logo abaixo.
  const atendimentosQueryParams = useMemo(
    () => ({
      tipo: 'C',
      clienteId: queryParamsDebounced.clienteId,
      dataInicio: queryParamsDebounced.dataInicio,
      dataFim: queryParamsDebounced.dataFim,
    }),
    [queryParamsDebounced]
  );

  const { data: historicoAtendimentosApi = [], isLoading: isLoadingAtendimentos } = useQuery({
    queryKey: ['relatorio-comissao-atendimentos-historico', atendimentosQueryParams],
    queryFn: () => getHistoricoAtendimentos(atendimentosQueryParams),
  });

  // Lista completa de atendimentos (sem filtro de período — o filtro de período já foi aplicado
  // acima, no histórico de conclusões) só pra pegar colaboradoresIds, já que o evento de conclusão
  // registra apenas quem clicou em "concluir", não todos os atribuídos ao atendimento.
  const { data: atendimentosTodos = [] } = useQuery({
    queryKey: ['relatorio-comissao-atendimentos-todos'],
    queryFn: () => getAtendimentos(),
  });

  const isLoading = isLoadingTarefas || isLoadingAtendimentos;

  const { data: colaboradoresRaw = [] } = useQuery({
    queryKey: ['relatorio-comissao-colaboradores'],
    queryFn: getColaboradoresKanban,
  });

  const { data: clientesRaw = [] } = useQuery({
    queryKey: ['relatorio-comissao-clientes'],
    queryFn: getClientesKanban,
  });

  const { data: etapasRaw = [] } = useQuery({
    queryKey: ['relatorio-comissao-etapas'],
    queryFn: getEtapasKanban,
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

  // O motor que monta os itens é compartilhado com os relatórios de histórico (ver
  // useItensAgrupados). Aqui ele roda com o recorte da comissão: só o que chegou na etapa final.
  const {
    grupos,
    creditoDoGrupo,
    creditoPorTeste,
    tipoItemBase,
    colaboradorNomePorId,
  } = useItensAgrupados({
    registrosTarefa: historicoApi.registros ?? [],
    eventosAtendimento: historicoAtendimentosApi,
    atendimentos: atendimentosTodos,
    colaboradores: colaboradoresRaw,
    clientes: clientesRaw,
    etapas: etapasRaw,
    exibicaoNomeCliente,
    somenteConcluidas: true,
    inicioPeriodo: queryParamsDebounced.dataInicio,
    tipoItem: tipoItemFilter,
  });

  const colaboradorIdFiltro = colaboradorFilter === 'todos' ? null : Number(colaboradorFilter);

  // O filtro de colaborador seleciona os itens pelo CRÉDITO, não pela participação: entra a tarefa
  // que a pessoa elaborou e o atendimento que ela concluiu. Ter só lançado, testado ou feito uma
  // etapa de atualização não traz o item para a lista dela — é o mesmo critério do Resumo, então a
  // Detalhada e o Resumo mostram sempre o mesmo número. As etapas das outras pessoas continuam
  // visíveis dentro de cada item; muda só quais itens entram.
  const gruposVisiveis = useMemo(() => {
    if (colaboradorIdFiltro == null) return grupos;
    return grupos.filter((grupo) => grupo.desenvolvedorId === colaboradorIdFiltro);
  }, [grupos, colaboradorIdFiltro]);

  // Itens 1 e 2: relatório dividido em seções por quem recebe o crédito do item, cada item numerado
  // dentro da sua seção.
  const secoes = useMemo(() => {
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
  }, [gruposVisiveis, sortConfig, creditoPorTeste, colaboradorNomePorId]);

  const totalGrupos = useMemo(
    () => secoes.reduce((acc, secao) => acc + secao.grupos.length, 0),
    [secoes]
  );

  // Item 4: contagem por colaborador. Por elaboração: quem fez o desenvolvimento (tarefa) ou
  // concluiu o atendimento. Por teste: quem fez a etapa de teste — só tarefa, atendimento não
  // passa por teste. Respeita período/cliente/tipo; o filtro de colaborador só
  // restringe a linha exibida — menos em "Teste", onde ele escolhe as tarefas (ver abaixo).
  const resumoColaboradores = useMemo(() => {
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
      // Horas realizadas sobre os mesmos itens da contagem: execução da tarefa elaborada, teste da
      // tarefa aprovada, ou a duração agendada do atendimento (que não tem cronômetro).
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
  }, [grupos, gruposVisiveis, tipoItemBase, creditoPorTeste, colaboradorIdFiltro, totalizarPor]);

  const rotuloTotalResumo =
    creditoPorTeste || totalizarPor === 'teste'
      ? 'Total (aprovação)'
      : tipoItemFilter === 'tarefa'
        ? 'Total (elaboração)'
        : tipoItemFilter === 'atendimento'
          ? 'Total (atendimentos concluídos)'
          : 'Total (elaboração + atendimentos)';

  // Linha final do Resumo: soma das duas colunas.
  const totaisResumo = useMemo(
    () =>
      resumoColaboradores.reduce(
        (acc, r) => ({ total: acc.total + r.total, minutos: acc.minutos + r.minutos }),
        { total: 0, minutos: 0 }
      ),
    [resumoColaboradores]
  );

  const colunasLinhaAtivas = colunasLinha.filter((c) => selectedColumns.includes(c.id));
  const numColunasLinha = Math.max(colunasLinhaAtivas.length, 1);

  function buildGroupHeader(grupo) {
    const partes = [];
    if (selectedColumns.includes('clienteNome')) partes.push(grupo.clienteNome);
    if (selectedColumns.includes('projetoTitulo')) partes.push(grupo.projetoTitulo);
    if (selectedColumns.includes('tarefaTitulo')) partes.push(grupo.tarefaTitulo);
    if (selectedColumns.includes('descricao') && grupo.descricao?.trim()) partes.push(grupo.descricao.trim());
    const titulo = partes.length > 0 ? partes.join(' — ') : `Tarefa #${grupo.tarefaId}`;
    // Quem aprovou não vai no cabeçalho: aparece na linha da etapa de teste, dentro do item.
    return grupo.numero ? `${grupo.numero} - ${titulo}` : titulo;
  }

  /**
   * Tempo de execução e de teste do item: realizado e, entre parênteses, o previsto na tarefa.
   * Fica em linha separada — junto do cabeçalho, se perdia no fim da descrição da tarefa.
   * Devolve null quando o item não tem tempo nenhum (atendimento, por exemplo).
   */
  function buildTemposGrupo(grupo) {
    if (!selectedColumns.includes('tempos')) return null;

    const tempos = [];
    const execucao = formatarTempoComPrevisto(grupo.execucaoRealizadaMin, grupo.execucaoPrevistaMin);
    const teste = formatarTempoComPrevisto(grupo.testeRealizadoMin, grupo.testePrevistoMin);
    if (execucao) tempos.push(`Execução: ${execucao}`);
    if (teste) tempos.push(`Teste: ${teste}`);
    return tempos.length > 0 ? tempos.join(' · ') : null;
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
    const countLine =
      viewMode === 'resumo'
        ? `Total: ${resumoColaboradores.length} colaborador(es)`
        : `Total: ${totalGrupos} item(ns) (tarefas e atendimentos)`;
    const filtersLines = doc.splitTextToSize(`Filtros: ${filtersSummary}`, pageWidth - 70);
    const headerEndY = 30 + 6 + filtersLines.length * 6;

    let head;
    const body = [];
    if (viewMode === 'resumo') {
      head = [['Colaborador', rotuloTotalResumo, 'Horas']];
      resumoColaboradores.forEach((r) => body.push([r.nome, String(r.total), formatarHoras(r.minutos)]));
      body.push([
        { content: 'Total', styles: { fontStyle: 'bold' } },
        { content: String(totaisResumo.total), styles: { fontStyle: 'bold' } },
        { content: formatarHoras(totaisResumo.minutos), styles: { fontStyle: 'bold' } },
      ]);
    } else {
      head = [colunasLinhaAtivas.map((c) => c.label)];
      secoes.forEach((secao) => {
        body.push([
          {
            content: `${secao.nome} — ${secao.grupos.length} item(ns)`,
            colSpan: numColunasLinha,
            styles: { fontStyle: 'bold', fillColor: [210, 224, 240] },
          },
        ]);
        secao.grupos.forEach((grupo) => {
          body.push([
            {
              content: buildGroupHeader(grupo),
              colSpan: numColunasLinha,
              styles: { fontStyle: 'bold', fillColor: [230, 240, 250] },
            },
          ]);
          const tempos = buildTemposGrupo(grupo);
          if (tempos) {
            body.push([
              {
                content: tempos,
                colSpan: numColunasLinha,
                styles: { fontStyle: 'italic', fillColor: [243, 248, 253] },
              },
            ]);
          }
          grupo.itens.forEach((item) => {
            body.push(colunasLinhaAtivas.map((col) => item[col.id] ?? ''));
          });
        });
      });
    }

    autoTable(doc, {
      head,
      body,
      styles: { fontSize: 8 },
      headStyles: { overflow: 'ellipsize' },
      margin: { top: headerEndY + 8, bottom: 28, left: 14, right: 14 },
      didDrawPage: () => {
        doc.setFontSize(12);
        doc.text(reportTitle, 14, 16);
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
    const filtersSummary = buildFiltersSummary();
    const emissionDate = new Date().toLocaleString('pt-BR');
    const footerLines = obterRodapeRelatorio(systemSettings);

    const countLine =
      viewMode === 'resumo'
        ? `Total: ${resumoColaboradores.length} colaborador(es)`
        : `Total: ${totalGrupos} item(ns) (tarefas e atendimentos)`;

    const merges = [];
    const dataRows = [];
    let colunasCabecalho;

    if (viewMode === 'resumo') {
      colunasCabecalho = ['Colaborador', rotuloTotalResumo, 'Horas'];
      resumoColaboradores.forEach((r) => dataRows.push([r.nome, r.total, formatarHoras(r.minutos)]));
      dataRows.push(['Total', totaisResumo.total, formatarHoras(totaisResumo.minutos)]);
    } else {
      colunasCabecalho = colunasLinhaAtivas.map((c) => c.label);
      const larguraLinha = Math.max(colunasCabecalho.length, 1);
      secoes.forEach((secao) => {
        dataRows.push([`${secao.nome} — ${secao.grupos.length} item(ns)`]);
        if (larguraLinha > 1) {
          merges.push({ s: { r: 0, c: 0 }, e: { r: 0, c: larguraLinha - 1 }, __rel: dataRows.length - 1 });
        }
        secao.grupos.forEach((grupo) => {
          dataRows.push([buildGroupHeader(grupo)]);
          if (larguraLinha > 1) {
            merges.push({ s: { r: 0, c: 0 }, e: { r: 0, c: larguraLinha - 1 }, __rel: dataRows.length - 1 });
          }
          const temposGrupo = buildTemposGrupo(grupo);
          if (temposGrupo) {
            dataRows.push([temposGrupo]);
            if (larguraLinha > 1) {
              merges.push({ s: { r: 0, c: 0 }, e: { r: 0, c: larguraLinha - 1 }, __rel: dataRows.length - 1 });
            }
          }
          grupo.itens.forEach((item) => {
            dataRows.push(colunasLinhaAtivas.map((col) => item[col.id] ?? ''));
          });
        });
      });
    }

    const headerRows = [
      [reportTitle],
      [`Data de emissão: ${emissionDate}`],
      [countLine],
      [`Filtros: ${filtersSummary}`],
      [],
      colunasCabecalho,
    ];

    const larguraLinha = Math.max(colunasCabecalho.length, 1);
    const finalMerges = [];
    if (larguraLinha > 1) {
      for (let r = 0; r < 4; r += 1) finalMerges.push({ s: { r, c: 0 }, e: { r, c: larguraLinha - 1 } });
    }
    merges.forEach((m) => {
      const r = headerRows.length + m.__rel;
      finalMerges.push({ s: { r, c: 0 }, e: { r, c: larguraLinha - 1 } });
    });

    const footerRows = [[], ...footerLines.map((line) => [line])];
    const worksheet = XLSX.utils.aoa_to_sheet([...headerRows, ...dataRows, ...footerRows]);
    worksheet['!merges'] = finalMerges;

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

  // Não retorna cedo em isLoading: isso desmontaria os campos de filtro (incluindo os de data) a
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
                {creditoPorTeste
                  ? 'Tarefas concluídas no período, agrupadas por quem fez a etapa de teste, com as etapas percorridas e os responsáveis'
                  : 'Tarefas e atendimentos concluídos no período, agrupados por Colaborador(Desenvolvedor), com as etapas percorridas e os responsáveis'}
              </p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <TourGuia aoIniciar={iniciarTour} />
            <div id="tour-comissao-exportar" className="flex items-center gap-3">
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
          <Card className="lg:col-span-2">
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Filter className="h-5 w-5" /> Filtros
              </CardTitle>
            </CardHeader>
            <CardContent>
              <div id="tour-comissao-filtros" className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <Label>Data início</Label>
                  <Input type="date" value={dataInicioFilter} onChange={(e) => setDataInicioFilter(e.target.value)} />
                </div>
                <div>
                  <Label>Data fim</Label>
                  <Input type="date" value={dataFimFilter} onChange={(e) => setDataFimFilter(e.target.value)} />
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
                      ...clientes.map((c) => ({ value: String(c.id), label: resolverNomeClienteCadastro(c) })),
                    ]}
                  />
                </div>
              </div>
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
                {viewMode === 'resumo'
                  ? `${resumoColaboradores.length} colaborador(es)`
                  : `${totalGrupos} item(ns) (tarefas e atendimentos)`}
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
                {viewMode === 'resumo' && !creditoPorTeste && (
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
            <div id="tour-comissao-tabela" className="overflow-x-auto">
              {viewMode === 'resumo' ? (
                <Table>
                  <TableHeader>
                    <TableRow className="bg-brand-blue/5">
                      <TableHead className="font-semibold text-brand-blue">Colaborador</TableHead>
                      <TableHead className="font-semibold text-brand-blue text-right">
                        {rotuloTotalResumo}
                      </TableHead>
                      <TableHead className="font-semibold text-brand-blue text-right">Horas</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {isLoading && (
                      <TableRow>
                        <TableCell colSpan={3} className="text-center text-muted-foreground">Carregando...</TableCell>
                      </TableRow>
                    )}
                    {!isLoading && resumoColaboradores.map((r) => (
                      <TableRow key={r.colaboradorId} className="hover:bg-muted/40">
                        <TableCell>{r.nome}</TableCell>
                        <TableCell className="text-right font-semibold">{r.total}</TableCell>
                        <TableCell className="text-right">{formatarHoras(r.minutos)}</TableCell>
                      </TableRow>
                    ))}
                    {!isLoading && resumoColaboradores.length > 0 && (
                      <TableRow className="border-t-2 bg-muted/30">
                        <TableCell className="font-semibold">Total</TableCell>
                        <TableCell className="text-right font-semibold">{totaisResumo.total}</TableCell>
                        <TableCell className="text-right font-semibold">{formatarHoras(totaisResumo.minutos)}</TableCell>
                      </TableRow>
                    )}
                    {!isLoading && resumoColaboradores.length === 0 && (
                      <TableRow>
                        <TableCell colSpan={3} className="text-center text-muted-foreground">
                          Nenhum registro encontrado com os filtros selecionados.
                        </TableCell>
                      </TableRow>
                    )}
                  </TableBody>
                </Table>
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow className="bg-brand-blue/5">
                      {colunasLinhaAtivas.map((col) => (
                        <TableHead key={col.id} className="font-semibold text-brand-blue">{col.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {isLoading && (
                      <TableRow>
                        <TableCell colSpan={numColunasLinha} className="text-center text-muted-foreground">
                          Carregando...
                        </TableCell>
                      </TableRow>
                    )}
                    {!isLoading && secoes.map((secao) => (
                      <Fragment key={secao.chave}>
                        <TableRow className="bg-brand-blue/20 hover:bg-brand-blue/20">
                          <TableCell colSpan={numColunasLinha} className="font-bold text-brand-blue">
                            {secao.nome} — {secao.grupos.length} item(ns)
                          </TableCell>
                        </TableRow>
                        {secao.grupos.map((grupo) => (
                          <Fragment key={grupo.tarefaId}>
                            <TableRow className="bg-brand-blue/10 hover:bg-brand-blue/10">
                              <TableCell colSpan={numColunasLinha} className="font-semibold text-brand-blue">
                                {buildGroupHeader(grupo)}
                              </TableCell>
                            </TableRow>
                            {buildTemposGrupo(grupo) && (
                              <TableRow className="bg-brand-blue/5 hover:bg-brand-blue/5">
                                <TableCell colSpan={numColunasLinha} className="text-xs text-muted-foreground">
                                  {buildTemposGrupo(grupo)}
                                </TableCell>
                              </TableRow>
                            )}
                            {grupo.itens.map((item) => (
                              <TableRow key={item.id} className="hover:bg-muted/40">
                                {colunasLinhaAtivas.map((col) => (
                                  <TableCell key={col.id}>{item[col.id]}</TableCell>
                                ))}
                              </TableRow>
                            ))}
                          </Fragment>
                        ))}
                      </Fragment>
                    ))}
                    {!isLoading && secoes.length === 0 && (
                      <TableRow>
                        <TableCell colSpan={numColunasLinha} className="text-center text-muted-foreground">
                          Nenhum registro encontrado com os filtros selecionados.
                        </TableCell>
                      </TableRow>
                    )}
                  </TableBody>
                </Table>
              )}
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
