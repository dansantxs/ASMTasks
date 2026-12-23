'use client';

import { useState, useMemo, useCallback, useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Kanban } from 'lucide-react';
import { Toaster, toast } from 'sonner';
import { useUsuarioAtual } from '../../../hooks/useUsuarioAtual';
import {
  getTarefasKanban,
  moverTarefaEtapa,
  trocarColaboradorTarefa,
  reordenarEtapas,
  getEtapasKanban,
  getColaboradoresKanban,
  getProjetosKanban,
  getClientesKanban,
  iniciarTarefa,
  pausarTarefa,
} from './api/kanban';
import FiltrosKanban from './components/FiltrosKanban';
import QuadroKanban from './components/QuadroKanban';
import TourGuia from '../../../components/TourGuia';
import DialogoVisualizarTarefa from './components/DialogoVisualizarTarefa';
import { moverEmSequencia, avisoFinalDeMoverVarias } from './utils/moverVarias';
import { colaboradoresAtivos as filtrarColaboradoresAtivos } from './utils/opcoesResponsavel';
import { configuracoesPadrao, useConfiguracoesSistema } from '../../../services/configuracoes/api';

const CHAVE_ORDENACAO = 'asm_kanban_ordenacao';
// Mais recentes primeiro. Quem já escolheu outra ordenação continua com a sua (localStorage).
const ORDENACAO_PADRAO = { ordenacao: 'lancamento', direcao: 'desc' };

export default function KanbanPage() {
  const { usuario } = useUsuarioAtual();
  const colaboradorLogadoId = usuario?.colaboradorId ?? null;
  const ehAdmin = usuario?.ehAdministrador ?? false;
  const { data: systemSettings = configuracoesPadrao } = useConfiguracoesSistema();
  const exibicaoNomeCliente = systemSettings?.exibicaoNomeCliente ?? 'razaoSocial';

  const [filtros, setFiltros] = useState({
    colaboradorIds: colaboradorLogadoId ? [colaboradorLogadoId] : [],
    projetoIds: [],
    clienteIds: [],
  });


  // Ordenacao dos cartoes dentro de cada coluna. Preferencia por usuario, lida so depois da
  // montagem: no SSR do Next nao existe localStorage.
  const [ordenacao, setOrdenacao] = useState(ORDENACAO_PADRAO);

  useEffect(() => {
    try {
      const salvo = JSON.parse(localStorage.getItem(CHAVE_ORDENACAO) ?? 'null');
      if (salvo?.ordenacao) setOrdenacao({ ordenacao: salvo.ordenacao, direcao: salvo.direcao ?? 'asc' });
    } catch {
      // preferencia corrompida: segue com o padrao
    }
  }, []);

  const alterarOrdenacao = useCallback((nova) => {
    setOrdenacao(nova);
    try {
      localStorage.setItem(CHAVE_ORDENACAO, JSON.stringify(nova));
    } catch {
      // navegacao anonima / storage bloqueado: so nao persiste
    }
  }, []);

  const queryClient = useQueryClient();

  const { data: etapas = [] } = useQuery({
    queryKey: ['kanban-etapas'],
    queryFn: getEtapasKanban,
  });

  const { data: colaboradores = [] } = useQuery({
    queryKey: ['kanban-colaboradores'],
    queryFn: getColaboradoresKanban,
  });

  const { data: projetosRaw = [] } = useQuery({
    queryKey: ['kanban-projetos'],
    queryFn: getProjetosKanban,
  });

  const { data: clientesRaw = [] } = useQuery({
    queryKey: ['kanban-clientes'],
    queryFn: getClientesKanban,
  });

  const { data: tarefas = [], isLoading } = useQuery({
    queryKey: ['kanban-tarefas', filtros],
    queryFn: () => getTarefasKanban(filtros),
    refetchInterval: 30_000,
  });
  // Apenas projetos ativos e não concluídos — normaliza titulo → nome para o filtro
  const projetosAtivos = useMemo(
    () =>
      projetosRaw
        .filter((p) => p.ativo !== false && !p.concluido)
        .map((p) => ({ ...p, nome: p.titulo }))
        .sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR', { sensitivity: 'base' })),
    [projetosRaw]
  );

  // Filtros combinados: o filtro de Projeto só lista projetos do(s) cliente(s) selecionado(s)
  const projetosParaFiltro = useMemo(() => {
    if (filtros.clienteIds.length === 0) return projetosAtivos;
    return projetosAtivos.filter((p) => filtros.clienteIds.includes(p.clienteId));
  }, [projetosAtivos, filtros.clienteIds]);

  // Clientes que possuem ao menos um projeto ativo — nome exibido conforme parametrização
  const clientesFiltrados = useMemo(() => {
    const clienteIdsComProjeto = new Set(projetosAtivos.map((p) => p.clienteId));
    return clientesRaw
      .filter((c) => clienteIdsComProjeto.has(c.id))
      .map((c) => ({
        ...c,
        nome: exibicaoNomeCliente === 'nomeFantasia' && c.nomeFantasia ? c.nomeFantasia : c.nome,
      }))
      .sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR', { sensitivity: 'base' }));
  }, [clientesRaw, projetosAtivos, exibicaoNomeCliente]);

  // Só os ativos, por nome (ETP-07; utils/opcoesResponsavel.js).
  const colaboradoresAtivos = useMemo(() => filtrarColaboradoresAtivos(colaboradores), [colaboradores]);

  // Colaboradores para o filtro: por padrão, ativos + inativos que ainda têm tarefas no quadro.
  // Quando há cliente e/ou projeto filtrado, restringe aos colaboradores responsáveis por
  // alguma tarefa desse escopo. Item sintético "Sem responsável" (id 0, nunca existe em
  // Colaborador) para filtrar tarefas sem responsável atribuído.
  const colaboradoresParaFiltro = useMemo(() => {
    const { clienteIds, projetoIds } = filtros;
    const escopado = clienteIds.length > 0 || projetoIds.length > 0;

    let idsComTarefas;
    let temSemResponsavel;
    if (escopado) {
      const tarefasEscopo = projetosAtivos
        .filter(
          (p) =>
            (clienteIds.length === 0 || clienteIds.includes(p.clienteId)) &&
            (projetoIds.length === 0 || projetoIds.includes(p.id))
        )
        .flatMap((p) => p.tarefas ?? []);
      idsComTarefas = new Set(tarefasEscopo.map((t) => t.colaboradorResponsavelId).filter(Boolean));
      temSemResponsavel = tarefasEscopo.some((t) => !t.colaboradorResponsavelId);
    } else {
      idsComTarefas = new Set(tarefas.map((t) => t.colaboradorResponsavelId).filter(Boolean));
      temSemResponsavel = true;
    }

    const base = colaboradores
      .filter((c) => (escopado ? idsComTarefas.has(c.id) : c.ativo !== false || idsComTarefas.has(c.id)))
      .sort((a, b) => (a.nome ?? '').localeCompare(b.nome ?? '', 'pt-BR', { sensitivity: 'base' }));

    return temSemResponsavel ? [{ id: 0, nome: 'Sem responsável' }, ...base] : base;
  }, [colaboradores, tarefas, projetosAtivos, filtros]);

  // Ao restringir o filtro de cliente, descarta seleções de projeto que saíram do escopo
  // (o filtro de colaborador é preservado para não afetar a visibilidade padrão do usuário)
  const handleAlterarFiltros = useCallback(
    (novos) => {
      setFiltros((prev) => {
        const next = { ...prev, ...novos };
        if (next.clienteIds.length > 0 && next.projetoIds.length > 0) {
          const projetosValidos = new Set(
            projetosAtivos.filter((p) => next.clienteIds.includes(p.clienteId)).map((p) => p.id)
          );
          next.projetoIds = next.projetoIds.filter((id) => projetosValidos.has(id));
        }
        return next;
      });
    },
    [projetosAtivos]
  );

  const mover = useMutation({
    mutationFn: ({ tarefaId, etapaId, colaboradorResponsavelId }) =>
      moverTarefaEtapa(tarefaId, etapaId, colaboradorResponsavelId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['kanban-tarefas'] });
      toast.success('Tarefa movida com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao mover tarefa.'),
  });

  const reordenar = useMutation({
    mutationFn: (itens) => reordenarEtapas(itens),
    onError: (error) => {
      toast.error(error?.message ?? 'Erro ao reordenar colunas.');
      queryClient.invalidateQueries({ queryKey: ['kanban-etapas'] });
    },
  });

  const iniciar = useMutation({
    mutationFn: (tarefa) => iniciarTarefa(tarefa.id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['kanban-tarefas'] });
      queryClient.invalidateQueries({ queryKey: ['tarefa-historico'] });
      queryClient.invalidateQueries({ queryKey: ['tarefa-em-andamento'] });
      toast.success('Tarefa iniciada com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao iniciar tarefa.'),
  });

  const pausar = useMutation({
    mutationFn: ({ tarefa, observacao }) => pausarTarefa(tarefa.id, observacao),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['kanban-tarefas'] });
      queryClient.invalidateQueries({ queryKey: ['tarefa-historico'] });
      queryClient.invalidateQueries({ queryKey: ['tarefa-em-andamento'] });
      toast.success('Tarefa pausada com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao pausar tarefa.'),
  });

  const trocarColaborador = useMutation({
    mutationFn: ({ tarefaId, colaboradorResponsavelId }) =>
      trocarColaboradorTarefa(tarefaId, colaboradorResponsavelId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['kanban-tarefas'] });
      queryClient.invalidateQueries({ queryKey: ['tarefa-historico'] });
      toast.success('Responsável alterado com sucesso.');
    },
    onError: (error) => toast.error(error?.message ?? 'Erro ao trocar responsável.'),
  });

  const [tarefaVisualizando, setTarefaVisualizando] = useState(null);

  useEffect(() => {
    if (!tarefaVisualizando) return;
    const atualizada = tarefas.find((t) => t.id === tarefaVisualizando.id);
    if (atualizada) setTarefaVisualizando(atualizada);
  }, [tarefas]);

  // Várias tarefas de uma vez: o mesmo endpoint de mover uma, chamado uma vez por tarefa e em
  // sequência, para cada uma passar pelas mesmas regras (permissão, histórico, conclusão do
  // projeto). Uma falha não interrompe as outras; o aviso no fim diz quais ficaram.
  const [progressoLote, setProgressoLote] = useState(null); // { feitas, total }
  // ETP-16: a sequência e o aviso final em utils/moverVarias.js.
  const handleMoverVarias = async (lista, etapaIdDestino) => {
    const nomeDestino = etapas.find((e) => e.id === etapaIdDestino)?.nome ?? 'Atendimento';
    setProgressoLote({ feitas: 0, total: lista.length });
    const { falhas } = await moverEmSequencia(
      lista,
      ({ tarefa, colaboradorResponsavelId }) => moverTarefaEtapa(tarefa.id, etapaIdDestino, colaboradorResponsavelId),
      (feitas, total) => setProgressoLote({ feitas, total }),
    );
    setProgressoLote(null);
    queryClient.invalidateQueries({ queryKey: ['kanban-tarefas'] });

    const aviso = avisoFinalDeMoverVarias({ total: lista.length, falhas, nomeDestino });
    if (aviso.tipo === 'sucesso') toast.success(aviso.texto);
    else if (aviso.tipo === 'erro') toast.error(aviso.texto);
    else toast.warning(aviso.texto, { duration: 10000 });
  };

  const handleMoverTarefa = (tarefa, etapaIdDestino, colaboradorResponsavelId) => {
    mover.mutate({
      tarefaId: tarefa.id,
      etapaId: etapaIdDestino,
      colaboradorResponsavelId,
    });
  };

  const handleReordenarColunas = (fromEtapaId, toEtapaId) => {
    const etapasAtivas = [...etapas.filter((e) => e.ativo)].sort((a, b) => a.ordem - b.ordem);
    const fromIdx = etapasAtivas.findIndex((e) => e.id === fromEtapaId);
    const toIdx = etapasAtivas.findIndex((e) => e.id === toEtapaId);

    // Etapa final não pode ser reordenada (proteção extra no backend)
    if (etapasAtivas[fromIdx]?.ehEtapaFinal || etapasAtivas[toIdx]?.ehEtapaFinal) return;

    if (fromIdx < 0 || toIdx < 0 || fromIdx === toIdx) return;

    const reordenadas = [...etapasAtivas];
    const [moved] = reordenadas.splice(fromIdx, 1);
    reordenadas.splice(toIdx, 0, moved);

    const comNovaOrdem = reordenadas.map((e, i) => ({ ...e, ordem: i + 1 }));

    // Atualiza cache otimisticamente
    queryClient.setQueryData(['kanban-etapas'], (old) => {
      if (!old) return old;
      const mapa = new Map(comNovaOrdem.map((e) => [e.id, e]));
      return old.map((e) => mapa.has(e.id) ? mapa.get(e.id) : e);
    });

    reordenar.mutate(comNovaOrdem.map((e) => ({ id: e.id, ordem: e.ordem })));
  };

  const iniciarTour = useCallback(() => {
    import('driver.js').then(({ driver }) => {
      let tour;
      const primeiraIdeal =
        tarefas.find((t) => t.etapaId && t.colaboradorResponsavelId) ??
        tarefas.find((t) => t.etapaId) ??
        tarefas[0] ??
        null;

      const passosDialogo = primeiraIdeal
        ? [
            {
              element: '#tour-kanban-view-info',
              popover: {
                title: 'Detalhes da Tarefa',
                description:
                  'Visualize todas as informações da tarefa: <strong>título</strong>, <strong>descrição</strong>, <strong>prioridade</strong>, <strong>projeto</strong>, <strong>cliente</strong> e <strong>responsável atual</strong>.',
                side: 'left',
              },
            },
            {
              element: '#tour-kanban-view-responsavel',
              popover: {
                title: 'Trocar Responsável',
                description:
                  'Clique em <strong>Trocar</strong> para alterar o colaborador responsável pela tarefa. Selecione o novo responsável na lista e confirme com <strong>Salvar</strong>.',
                side: 'left',
              },
            },
            {
              element: '#tour-kanban-view-elaboracao',
              popover: {
                title: 'Status de Elaboração',
                description:
                  'Indica se a tarefa já foi <strong>iniciada</strong> e registra a data/hora do início. Todas as ações da tarefa ficam no histórico logo abaixo.',
                side: 'left',
              },
            },
            {
              element: '#tour-kanban-view-acoes',
              popover: {
                title: 'Iniciar e Pausar Tarefa',
                description:
                  '▶ <strong>Iniciar Tarefa</strong>: registra o início da elaboração (disponível quando há responsável e a tarefa ainda não foi iniciada).<br>⏸ <strong>Pausar Tarefa</strong>: interrompe a elaboração com uma observação opcional.<br>📎 <strong>Arquivos</strong>: acesse e gerencie os anexos da tarefa.',
                side: 'top',
                onNextClick: () => {
                  setTarefaVisualizando(null);
                  setTimeout(() => tour.moveNext(), 200);
                },
              },
            },
          ]
        : [];

      tour = driver({
        showProgress: true,
        progressText: '{{current}} de {{total}}',
        nextBtnText: 'Próximo →',
        prevBtnText: '← Anterior',
        doneBtnText: '✓ Concluir',
        overlayOpacity: 0.6,
        smoothScroll: true,
        onDestroyed: () => {
          setTarefaVisualizando(null);
        },
        steps: [
          {
            element: '#tour-kanban-cabecalho',
            popover: {
              title: 'Quadro Kanban',
              description:
                'Acompanhe o progresso das tarefas de todos os projetos organizadas por etapa. As colunas representam as etapas do fluxo de trabalho.',
              side: 'bottom',
              align: 'start',
            },
          },
          {
            element: '#tour-kanban-filtros',
            popover: {
              title: 'Filtros',
              description:
                'Filtre as tarefas por <strong>colaborador</strong>, <strong>projeto</strong> ou <strong>cliente</strong>. Use múltiplos filtros simultaneamente. Por padrão, exibe as tarefas do colaborador logado.<br>Em <strong>Ordenar por</strong>, alterne entre <strong>Prioridade</strong> e <strong>Lançamento</strong> (data em que a tarefa foi lançada) e use a seta para inverter a ordem.',
              side: 'bottom',
              align: 'start',
            },
          },
          {
            element: '#tour-kanban-quadro',
            popover: {
              title: 'Quadro de Tarefas',
              description:
                '<strong>Arraste os cards</strong> entre colunas para mover uma tarefa de etapa. Clique no ícone 👁 de um card para abrir os detalhes, trocar o responsável, iniciar ou pausar a elaboração.<br>Na coluna de <strong>Elaboração</strong>, as tarefas ficam em duas faixas: <strong>Reservado</strong> (ainda não iniciadas) e <strong>Em elaboração</strong> (já começaram). Ao iniciar, a tarefa passa sozinha para a segunda faixa.',
              side: 'top',
              align: 'center',
              onNextClick: () => {
                if (primeiraIdeal) {
                  setTarefaVisualizando(primeiraIdeal);
                  setTimeout(() => tour.moveNext(), 350);
                } else {
                  tour.moveNext();
                }
              },
            },
          },
          ...passosDialogo,
          {
            element: '#tour-kanban-quadro',
            popover: {
              title: 'Possíveis Erros no Kanban',
              description:
                '⛔ <strong>Erro ao mover tarefa:</strong> pode ocorrer por problema de conexão — tente novamente.<br>⛔ <strong>Tarefa já nesta etapa:</strong> a tarefa já está na etapa de destino — nenhuma ação é necessária.<br>⛔ <strong>Nenhuma tarefa exibida:</strong> verifique se os filtros estão muito restritivos — tente limpá-los.<br>⛔ <strong>Colunas sem etapas:</strong> certifique-se de que há etapas ativas cadastradas.',
              side: 'top',
              align: 'center',
            },
          },
        ],
      });
      tour.drive();
    });
  }, [tarefas]);

  return (
    <div className="min-h-screen bg-background">
      <div className="py-6 px-4">
        <div className="flex items-center justify-between mb-6">
          <div id="tour-kanban-cabecalho" className="flex items-center gap-3">
            <div className="p-2 bg-brand-blue/10 rounded-lg">
              <Kanban className="h-6 w-6 text-brand-blue" />
            </div>
            <div>
              <h1>Quadro Kanban</h1>
              <p className="text-muted-foreground">
                Acompanhe o andamento das tarefas por etapa de desenvolvimento
              </p>
            </div>
          </div>
          <TourGuia aoIniciar={iniciarTour} />
        </div>

        <div className="mb-4">
          <FiltrosKanban
            filtros={filtros}
            aoAlterarFiltros={handleAlterarFiltros}
            colaboradorLogadoId={colaboradorLogadoId}
            colaboradores={colaboradoresParaFiltro}
            projetos={projetosParaFiltro}
            clientes={clientesFiltrados}
            ehAdmin={ehAdmin}
            ordenacao={ordenacao}
            aoAlterarOrdenacao={alterarOrdenacao}
          />
        </div>

        {isLoading ? (
          <div className="flex items-center justify-center h-48 text-muted-foreground">
            Carregando tarefas...
          </div>
        ) : (
          <div id="tour-kanban-quadro">
          {progressoLote && (
            <p className="mb-2 text-sm text-brand-blue">
              Movendo {progressoLote.feitas} de {progressoLote.total}…
            </p>
          )}
          <QuadroKanban
            tarefas={tarefas}
            etapas={etapas}
            colaboradores={colaboradoresAtivos}
            colaboradorLogadoId={colaboradorLogadoId}
            onMoverTarefa={handleMoverTarefa}
            onMoverVarias={handleMoverVarias}
            isMovendo={mover.isPending || !!progressoLote}
            chaveFiltros={JSON.stringify(filtros)}
            ehAdmin={ehAdmin}
            onReordenarColunas={handleReordenarColunas}
            onVisualizarTarefa={setTarefaVisualizando}
            exibicaoNomeCliente={exibicaoNomeCliente}
            ordenacao={ordenacao.ordenacao}
            direcao={ordenacao.direcao}
          />
          </div>
        )}
      </div>

      <DialogoVisualizarTarefa
        open={!!tarefaVisualizando}
        onOpenChange={(v) => { if (!v) setTarefaVisualizando(null); }}
        tarefa={tarefaVisualizando}
        colaboradorLogadoId={colaboradorLogadoId}
        ehAdmin={ehAdmin}
        colaboradores={colaboradoresAtivos}
        ehEtapaTeste={etapas.find((e) => e.id === tarefaVisualizando?.etapaId)?.ehEtapaTeste ?? false}
        onIniciarTarefa={(tarefa) => iniciar.mutate(tarefa)}
        isIniciando={iniciar.isPending}
        onPausarTarefa={(tarefa, observacao) => pausar.mutate({ tarefa, observacao })}
        isPausando={pausar.isPending}
        onTrocarColaborador={(tarefaId, colaboradorResponsavelId) =>
          trocarColaborador.mutate({ tarefaId, colaboradorResponsavelId })
        }
        isTrocando={trocarColaborador.isPending}
        exibicaoNomeCliente={exibicaoNomeCliente}
      />
      <Toaster position="top-right" />
    </div>
  );
}
