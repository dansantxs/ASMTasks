'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Button } from '../../components/ui/base/button';
import { ChevronLeft, ChevronRight, Plus, CalendarDays } from 'lucide-react';
import { Toaster, toast } from 'sonner';
import CalendarioAtendimentos from './components/CalendarioAtendimentos';
import FormularioAtendimento from './components/FormularioAtendimento';
import TourGuia from '../../components/TourGuia';
import DialogoVisualizarAtendimento from './components/DialogoVisualizarAtendimento';
import DialogoConcluirAtendimento from './components/DialogoConcluirAtendimento';
import {
  atualizarAtendimento,
  criarAtendimento,
  getAtendimentos,
  getClientes,
  getColaboradores,
  excluirAtendimento,
  marcarAtendimentoComoAgendado,
  marcarAtendimentoComoRealizado,
} from './api/atendimentos';
import { useUsuarioAtual } from '../../hooks/useUsuarioAtual';
import { configuracoesPadrao, useConfiguracoesSistema } from '../../services/configuracoes/api';
import { nomeClienteDoCadastro } from '../../utils/nomeCliente';
import { fimDaSemana, inicioDaSemana, periodoDaSemana } from './utils/semana';

function formatarPeriodo(inicio, fim) {
  const formatter = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
  return `${formatter.format(inicio)} - ${formatter.format(fim)}`;
}

export default function AgendaAtendimentosPage() {
  const [formularioAberto, setFormularioAberto] = useState(false);
  const [visualizacaoAberta, setVisualizacaoAberta] = useState(false);
  const [dialogoConclusaoAberto, setDialogoConclusaoAberto] = useState(false);
  const [atendimentoSelecionado, setAtendimentoSelecionado] = useState(null);
  const [inicioSemana, setInicioSemana] = useState(() => inicioDaSemana(new Date()));
  const [idsColaboradoresFiltrados, setIdsColaboradoresFiltrados] = useState([]);
  const [painelFiltroAberto, setPainelFiltroAberto] = useState(false);
  const queryClient = useQueryClient();
  const { usuario } = useUsuarioAtual();
  const colaboradorLogadoId = Number(usuario?.colaboradorId ?? 0);
  const colaboradorLogadoNome = usuario?.colaboradorNome ?? '';
  const { data: configuracoes = configuracoesPadrao } = useConfiguracoesSistema();

  const fimSemana = useMemo(() => fimDaSemana(inicioSemana), [inicioSemana]);
  const periodo = periodoDaSemana(inicioSemana);
  const diasSemana = useMemo(() => {
    return Array.from({ length: 7 }, (_, i) => {
      const d = new Date(inicioSemana);
      d.setDate(d.getDate() + i);
      return d;
    });
  }, [inicioSemana]);

  const { data: clientes = [] } = useQuery({
    queryKey: ['clientes-atendimento'],
    queryFn: getClientes,
  });

  const { data: colaboradores = [] } = useQuery({
    queryKey: ['colaboradores-atendimento'],
    queryFn: getColaboradores,
  });

  const { data: atendimentosApi = [], isLoading: carregandoAtendimentos } = useQuery({
    queryKey: ['atendimentos', periodo.dataInicio, periodo.dataFim],
    queryFn: () => getAtendimentos(periodo.dataInicio, periodo.dataFim),
    refetchOnWindowFocus: false,
  });

  const clientesPorId = useMemo(() => {
    const mapa = new Map();
    // Nome já resolvido pela configuração (razão social ou nome fantasia), para a lista, o
    // calendário e o detalhe mostrarem o mesmo nome que o resto do sistema.
    clientes.forEach((c) => mapa.set(c.id, nomeClienteDoCadastro(c, configuracoes.exibicaoNomeCliente)));
    return mapa;
  }, [clientes, configuracoes.exibicaoNomeCliente]);

  const colaboradoresPorId = useMemo(() => {
    const mapa = new Map();
    colaboradores.forEach((c) => mapa.set(c.id, c.nome));
    return mapa;
  }, [colaboradores]);

  const atendimentos = useMemo(() => {
    return atendimentosApi
      .map((item) => ({
        id: item.id,
        titulo: item.titulo,
        descricao: item.descricao,
        clienteId: item.clienteId,
        cadastradoPorColaboradorId: item.cadastradoPorColaboradorId,
        cadastradoPorNome: colaboradoresPorId.get(item.cadastradoPorColaboradorId) ?? null,
        clienteNome: clientesPorId.get(item.clienteId) ?? null,
        dataHoraInicio: new Date(item.dataHoraInicio),
        dataHoraFim: item.dataHoraFim ? new Date(item.dataHoraFim) : null,
        status: item.status,
        observacaoConclusao: item.observacaoConclusao ?? null,
        concluidoPorColaboradorId: item.concluidoPorColaboradorId ?? null,
        dataHoraConclusao: item.dataHoraConclusao ? new Date(item.dataHoraConclusao) : null,
        concluidoPorNome: item.concluidoPorColaboradorId
          ? colaboradoresPorId.get(item.concluidoPorColaboradorId) ?? null
          : null,
        colaboradoresIds: item.colaboradoresIds ?? [],
        notificacoesMinutosAntecedencia: item.notificacoesMinutosAntecedencia ?? [],
        colaboradoresNomes: (item.colaboradoresIds ?? [])
          .map((id) => colaboradoresPorId.get(id))
          .filter(Boolean),
      }));
  }, [atendimentosApi, clientesPorId, colaboradoresPorId]);

  const atendimentosFiltrados = useMemo(() => {
    if (idsColaboradoresFiltrados.length === 0) return atendimentos;

    return atendimentos.filter((atendimento) =>
      atendimento.colaboradoresIds?.some((id) => idsColaboradoresFiltrados.includes(id))
    );
  }, [atendimentos, idsColaboradoresFiltrados]);

  const toggleFiltroColaborador = (colaboradorId) => {
    setIdsColaboradoresFiltrados((prev) =>
      prev.includes(colaboradorId)
        ? prev.filter((id) => id !== colaboradorId)
        : [...prev, colaboradorId]
    );
  };

  useEffect(() => {
    if (colaboradorLogadoId > 0 && idsColaboradoresFiltrados.length === 0) {
      setIdsColaboradoresFiltrados([colaboradorLogadoId]);
    }
  }, [colaboradorLogadoId, idsColaboradoresFiltrados.length]);

  const criar = useMutation({
    mutationFn: criarAtendimento,
    onSuccess: () => {
      queryClient.invalidateQueries(['atendimentos']);
      setFormularioAberto(false);
      toast.success('Atendimento agendado com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao agendar atendimento.'),
  });

  const atualizar = useMutation({
    mutationFn: ({ id, payload }) => atualizarAtendimento(id, payload),
    onSuccess: () => {
      queryClient.invalidateQueries(['atendimentos']);
      setFormularioAberto(false);
      setAtendimentoSelecionado(null);
      toast.success('Atendimento alterado com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao alterar atendimento.'),
  });

  const concluir = useMutation({
    mutationFn: ({ id, observacaoConclusao }) =>
      marcarAtendimentoComoRealizado(id, observacaoConclusao),
    onSuccess: () => {
      queryClient.invalidateQueries(['atendimentos']);
      setDialogoConclusaoAberto(false);
      setVisualizacaoAberta(false);
      setAtendimentoSelecionado(null);
      toast.success('Atendimento marcado como concluído.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao concluir atendimento.'),
  });

  const desmarcarConclusao = useMutation({
    mutationFn: marcarAtendimentoComoAgendado,
    onSuccess: () => {
      queryClient.invalidateQueries(['atendimentos']);
      setVisualizacaoAberta(false);
      setAtendimentoSelecionado(null);
      toast.success('Atendimento retornou para agendado.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao desmarcar atendimento concluído.'),
  });

  const excluir = useMutation({
    mutationFn: excluirAtendimento,
    onSuccess: () => {
      queryClient.invalidateQueries(['atendimentos']);
      setVisualizacaoAberta(false);
      setAtendimentoSelecionado(null);
      toast.success('Atendimento excluído com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao excluir atendimento.'),
  });

  const handleSalvar = (payload) => {
    if (atendimentoSelecionado?.id) {
      atualizar.mutate({ id: atendimentoSelecionado.id, payload });
      return;
    }

    criar.mutate(payload);
  };

  const handleAbrirNovo = () => {
    setAtendimentoSelecionado(null);
    setFormularioAberto(true);
  };

  const handleAbrirVisualizacao = (atendimento) => {
    setAtendimentoSelecionado(atendimento);
    setVisualizacaoAberta(true);
  };

  const handleEditarDaVisualizacao = () => {
    if (atendimentoSelecionado?.status === 'R') return;
    setVisualizacaoAberta(false);
    setFormularioAberto(true);
  };

  const handleAlternarConclusao = () => {
    if (!atendimentoSelecionado?.id) return;

    if (atendimentoSelecionado.status === 'R') {
      desmarcarConclusao.mutate(atendimentoSelecionado.id);
      return;
    }

    setVisualizacaoAberta(false);
    setDialogoConclusaoAberto(true);
  };

  const handleConfirmarConclusao = (observacaoConclusao) => {
    if (!atendimentoSelecionado?.id) return;

    concluir.mutate({
      id: atendimentoSelecionado.id,
      observacaoConclusao: observacaoConclusao?.trim() ? observacaoConclusao.trim() : null,
    });
  };

  const iniciarTour = useCallback(() => {
    import('driver.js').then(({ driver }) => {
      let tour;

      const primeiroAtendimento = atendimentos[0] ?? null;

      const passos = [
        {
          element: '#tour-cabecalho',
          popover: {
            title: 'Agenda de Atendimentos',
            description: 'Esta tela exibe os atendimentos agendados e realizados em formato de calendário semanal. Aqui você visualiza, cria e gerencia reuniões com clientes.',
            side: 'bottom',
            align: 'start',
          },
        },
        {
          element: '#tour-navegacao-semana',
          popover: {
            title: 'Navegação entre Semanas',
            description: 'Use as setas para avançar ou voltar semanas. O botão <strong>Hoje</strong> retorna à semana atual.',
            side: 'bottom',
            align: 'center',
          },
        },
        {
          element: '#tour-painel-filtro',
          popover: {
            title: 'Filtro por Colaborador',
            description: 'Clique em <strong>Mostrar filtro de colaboradores</strong> para exibir ou ocultar os atendimentos de colaboradores específicos. Por padrão, apenas os seus atendimentos são exibidos.',
            side: 'bottom',
            align: 'start',
          },
        },
        {
          element: '#tour-calendario',
          popover: {
            title: 'Calendário Semanal',
            description: 'Cada coluna representa um dia da semana. Os blocos coloridos são atendimentos — <strong>verde</strong> para agendados e <strong>cinza</strong> para concluídos. Clique em qualquer bloco para ver os detalhes.',
            side: 'top',
            align: 'center',
          },
        },
        {
          element: '#tour-btn-novo-atendimento',
          popover: {
            title: 'Novo Atendimento',
            description: 'Clique aqui para agendar um atendimento. Clique em <strong>Próximo</strong> para ver o formulário em ação.',
            side: 'bottom',
            align: 'end',
            onNextClick: () => {
              setAtendimentoSelecionado(null);
              setFormularioAberto(true);
              setTimeout(() => tour.moveNext(), 350);
            },
          },
        },
        {
          element: '#tour-form-titulo',
          popover: {
            title: 'Título do Atendimento',
            description: 'Campo <strong>obrigatório</strong>. Informe um nome descritivo para identificar o atendimento (ex.: "Reunião de alinhamento").',
            side: 'bottom',
          },
        },
        {
          element: '#tour-form-cliente',
          popover: {
            title: 'Cliente',
            description: 'Selecione o cliente ao qual este atendimento está vinculado. Apenas clientes ativos aparecem na lista.',
            side: 'bottom',
          },
        },
        {
          element: '#tour-form-datas',
          popover: {
            title: 'Data e Hora de Início',
            description: 'Informe quando o atendimento começa. O horário deve estar dentro do intervalo configurado para a agenda.',
            side: 'bottom',
          },
        },
        {
          element: '#tour-form-colaboradores',
          popover: {
            title: 'Colaboradores',
            description: 'Selecione ao menos um colaborador participante. O calendário filtra os atendimentos com base nos colaboradores selecionados.',
            side: 'top',
          },
        },
        {
          element: '#tour-form-notificacoes',
          popover: {
            title: 'Notificações',
            description: 'Configure lembretes antes do atendimento (ex.: 30 minutos ou 1 dia antes). Adicione quantas notificações precisar.',
            side: 'top',
          },
        },
        {
          element: '#tour-form-botoes',
          popover: {
            title: 'Possíveis Erros ao Agendar',
            description: '⛔ <strong>Título obrigatório:</strong> o campo Título não pode estar em branco.<br>⛔ <strong>Sem colaborador:</strong> selecione ao menos um colaborador participante.<br>⛔ <strong>Horário fora da agenda:</strong> o horário informado está fora do intervalo configurado em Configurações do Sistema.<br>⛔ <strong>Data inválida:</strong> informe uma data e hora válidas.<br>⛔ <strong>Erro de conexão:</strong> verifique sua conexão e tente novamente.',
            side: 'top',
          },
        },
        {
          element: '#tour-form-botoes',
          popover: {
            title: 'Agendar ou Cancelar',
            description: 'Clique em <strong>Agendar Atendimento</strong> para salvar ou em <strong>Cancelar</strong> para fechar sem salvar.',
            side: 'top',
            onNextClick: () => {
              setFormularioAberto(false);
              if (primeiroAtendimento) {
                setAtendimentoSelecionado(primeiroAtendimento);
                setVisualizacaoAberta(true);
                setTimeout(() => tour.moveNext(), 350);
              } else {
                tour.destroy();
              }
            },
          },
        },
        ...(primeiroAtendimento ? [
          {
            element: '#tour-view-atendimento',
            popover: {
              title: 'Detalhes do Atendimento',
              description: 'Exibe título, cliente, colaboradores, horário e descrição. Atendimentos concluídos mostram também quem concluiu e o resumo da reunião.',
              side: 'right',
            },
          },
          {
            element: '#tour-view-acoes',
            popover: {
              title: 'Ações do Atendimento',
              description: '<strong>Excluir</strong> remove permanentemente o agendamento. <strong>Alterar</strong> reabre o formulário com os dados preenchidos. <strong>Marcar como concluído</strong> registra a conclusão e permite informar um resumo da reunião.<br><br>⚠️ Atendimentos <strong>já concluídos</strong> não podem ser alterados ou excluídos — apenas reabertos.<br><br>Clique em <strong>Próximo</strong> para ver o formulário de alteração pré-preenchido em ação.',
              side: 'top',
              onNextClick: () => {
                setAtendimentoSelecionado(primeiroAtendimento);
                setVisualizacaoAberta(false);
                setFormularioAberto(true);
                setTimeout(() => tour.moveNext(), 350);
              },
            },
          },
          {
            element: '#tour-form-titulo',
            popover: {
              title: 'Formulário de Alteração',
              description: 'O formulário abre com os dados do atendimento já preenchidos — título, cliente, data e colaboradores. Faça as alterações necessárias e clique em <strong>Salvar Alterações</strong> para confirmar.',
              side: 'bottom',
            },
          },
        ] : []),
      ];

      tour = driver({
        showProgress: true,
        progressText: '{{current}} de {{total}}',
        nextBtnText: 'Próximo →',
        prevBtnText: '← Anterior',
        doneBtnText: '✓ Concluir',
        overlayOpacity: 0.6,
        smoothScroll: true,
        onDestroyed: () => {
          setFormularioAberto(false);
          setVisualizacaoAberta(false);
          setAtendimentoSelecionado(null);
        },
        steps: passos,
      });

      tour.drive();
    });
  }, [atendimentos]);

  return (
    <div className="min-h-screen bg-background">
      <div className="container mx-auto py-8 px-4">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between mb-6">
          <div id="tour-cabecalho" className="flex items-center gap-3">
            <div className="p-2 bg-brand-blue/10 rounded-lg">
              <CalendarDays className="h-6 w-6 text-brand-blue" />
            </div>
            <div>
              <h1>Agenda de Atendimentos</h1>
              <p className="text-muted-foreground">
                Visualize e agende atendimentos por data e hora
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <TourGuia aoIniciar={iniciarTour} />
            <div id="tour-navegacao-semana" className="flex items-center gap-2">
              <Button variant="outline" onClick={() => {
                const anterior = new Date(inicioSemana);
                anterior.setDate(anterior.getDate() - 7);
                setInicioSemana(inicioDaSemana(anterior));
              }}>
                <ChevronLeft className="h-4 w-4" />
              </Button>
              <span className="text-sm font-medium min-w-[120px] text-center">
                {formatarPeriodo(inicioSemana, fimSemana)}
              </span>
              <Button variant="outline" onClick={() => {
                const proximo = new Date(inicioSemana);
                proximo.setDate(proximo.getDate() + 7);
                setInicioSemana(inicioDaSemana(proximo));
              }}>
                <ChevronRight className="h-4 w-4" />
              </Button>
              <Button onClick={() => setInicioSemana(inicioDaSemana(new Date()))} variant="outline">
                Hoje
              </Button>
            </div>
            <Button
              id="tour-btn-novo-atendimento"
              onClick={handleAbrirNovo}
              className="flex items-center gap-2 bg-brand-blue hover:bg-brand-blue-dark"
            >
              <Plus className="h-4 w-4" />
              Novo Atendimento
            </Button>
          </div>
        </div>

        {carregandoAtendimentos ? (
          <div className="p-6">Carregando agenda...</div>
        ) : (
          <div className="space-y-4">
            <div id="tour-painel-filtro" className="rounded-lg border bg-card p-4 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setPainelFiltroAberto((prev) => !prev)}
                >
                  {painelFiltroAberto ? 'Ocultar filtro de colaboradores' : 'Mostrar filtro de colaboradores'}
                </Button>
                {idsColaboradoresFiltrados.length > 0 && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => setIdsColaboradoresFiltrados([])}
                  >
                    Limpar filtro
                  </Button>
                )}
              </div>

              {painelFiltroAberto && (
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2">
                  {colaboradores
                    .filter((colaborador) => colaborador.ativo)
                    .sort((a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }))
                    .map((colaborador) => (
                      <label
                        key={colaborador.id}
                        className="flex items-center gap-2 rounded-md border px-3 py-2 text-sm hover:bg-muted/40 cursor-pointer"
                      >
                        <input
                          type="checkbox"
                          checked={idsColaboradoresFiltrados.includes(colaborador.id)}
                          onChange={() => toggleFiltroColaborador(colaborador.id)}
                        />
                        <span>{colaborador.nome}</span>
                      </label>
                    ))}
                </div>
              )}
            </div>

            <div id="tour-calendario">
            <CalendarioAtendimentos
              dias={diasSemana}
              atendimentos={atendimentosFiltrados}
              horaInicioAgenda={configuracoes.horaInicioAgenda}
              horaFimAgenda={configuracoes.horaFimAgenda}
              aoSelecionarAtendimento={handleAbrirVisualizacao}
            />
            </div>
          </div>
        )}

        <FormularioAtendimento
          open={formularioAberto}
          onOpenChange={setFormularioAberto}
          clientes={clientes}
          colaboradores={colaboradores}
          atendimento={atendimentoSelecionado}
          colaboradorLogadoId={colaboradorLogadoId}
          colaboradorLogadoNome={colaboradorLogadoNome}
          horaInicioAgenda={configuracoes.horaInicioAgenda}
          horaFimAgenda={configuracoes.horaFimAgenda}
          aoSalvar={handleSalvar}
          salvando={criar.isPending || atualizar.isPending}
        />

        <DialogoVisualizarAtendimento
          open={visualizacaoAberta}
          onOpenChange={setVisualizacaoAberta}
          atendimento={atendimentoSelecionado}
          aoEditar={handleEditarDaVisualizacao}
          aoAlternarConclusao={handleAlternarConclusao}
          aoExcluir={() =>
            atendimentoSelecionado?.id &&
            atendimentoSelecionado?.status !== 'R' &&
            excluir.mutate(atendimentoSelecionado.id)
          }
          alternandoConclusao={concluir.isPending || desmarcarConclusao.isPending}
          excluindo={excluir.isPending}
        />

        <DialogoConcluirAtendimento
          open={dialogoConclusaoAberto}
          onOpenChange={setDialogoConclusaoAberto}
          atendimento={atendimentoSelecionado}
          aoConfirmar={handleConfirmarConclusao}
          salvando={concluir.isPending}
        />

        <Toaster position="top-right" />
      </div>
    </div>
  );
}
