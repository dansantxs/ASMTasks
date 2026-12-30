'use client';

import { memo } from 'react';
import { useDraggable } from '@dnd-kit/core';
import { CSS } from '@dnd-kit/utilities';
import { GripVertical, User, PencilLine, Folder, Building2, Eye, Paperclip, CalendarDays } from 'lucide-react';
import { cn } from '../../../../components/ui/form/utils';
import { textoDoResponsavel } from '../utils/textoDoResponsavel';

const formatarLancamento = (valor) =>
  new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' }).format(new Date(valor));

function CartaoTarefa({ tarefa, podeMover, onVisualizar, nomeCliente, ehEtapaTeste = false, selecionada = false, onAlternarSelecao }) {
  const { attributes, listeners, setNodeRef, transform, isDragging } = useDraggable({
    id: `tarefa-${tarefa.id}`,
    data: { type: 'tarefa', tarefa },
    disabled: !podeMover,
  });

  const style = {
    transform: CSS.Translate.toString(transform),
  };

  const corBorda = tarefa.prioridadeCor ?? '#e5e7eb';

  return (
    <div
      ref={setNodeRef}
      style={{ ...style, borderLeftColor: corBorda }}
      className={cn(
        'group bg-white border border-l-4 border-gray-200 rounded-lg p-3 shadow-sm select-none',
        isDragging ? 'opacity-50 shadow-lg ring-2 ring-brand-blue' : 'hover:shadow-md',
        selecionada && !isDragging && 'ring-2 ring-brand-blue bg-brand-blue/5',
        podeMover ? 'cursor-grab active:cursor-grabbing' : 'cursor-default'
      )}
      {...attributes}
      {...listeners}
      // Ctrl+clique (Cmd no Mac) marca a tarefa para mover junto com outras. O clique simples não
      // faz nada no cartão (a tarefa abre pelo olho), então não há conflito.
      onClick={(e) => {
        if (!onAlternarSelecao || !(e.ctrlKey || e.metaKey)) return;
        e.preventDefault();
        onAlternarSelecao(tarefa.id);
      }}
    >
      <div className="flex items-start gap-2">
        {onAlternarSelecao && (
          <input
            type="checkbox"
            checked={selecionada}
            onChange={() => onAlternarSelecao(tarefa.id)}
            onPointerDown={(e) => e.stopPropagation()}
            onClick={(e) => e.stopPropagation()}
            className={cn(
              'mt-0.5 h-3.5 w-3.5 flex-shrink-0 cursor-pointer rounded accent-brand-blue',
              selecionada ? 'opacity-100' : 'opacity-0 group-hover:opacity-100 focus:opacity-100'
            )}
            aria-label={selecionada ? 'Desmarcar tarefa' : 'Marcar tarefa para mover junto'}
            title="Marcar para mover junto com outras (ou Ctrl+clique no cartão)"
          />
        )}
        {podeMover && (
          <GripVertical className="h-4 w-4 text-gray-300 flex-shrink-0 mt-0.5" />
        )}
        <div className="flex-1 min-w-0">
          <div className="flex items-start justify-between gap-1">
            <p className="text-sm font-medium text-gray-900 leading-snug break-words flex-1">{tarefa.titulo}</p>
            <button
              type="button"
              onClick={(e) => { e.stopPropagation(); onVisualizar?.(tarefa); }}
              className="flex-shrink-0 text-gray-300 hover:text-gray-500 transition-colors p-0.5 -mt-0.5 -mr-0.5"
              title="Visualizar detalhes"
            >
              <Eye className="h-3.5 w-3.5" />
            </button>
          </div>

          <div className="mt-1.5 flex flex-wrap items-center gap-1">
            {tarefa.prioridadeNome && (
              <span
                className="inline-flex items-center px-1.5 py-0.5 rounded text-xs font-medium text-white"
                style={{ backgroundColor: corBorda }}
              >
                {tarefa.prioridadeNome}
              </span>
            )}
            {tarefa.statusAtual === 'Em andamento' && (
              <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded text-xs font-medium bg-green-100 text-green-700">
                <span className="h-1.5 w-1.5 rounded-full bg-green-500 flex-shrink-0" />
                Em andamento
              </span>
            )}
            {tarefa.statusAtual === 'Pausada' && (
              <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded text-xs font-medium bg-amber-100 text-amber-700">
                <span className="h-1.5 w-1.5 rounded-full bg-amber-500 flex-shrink-0" />
                Pausada
              </span>
            )}
            {tarefa.statusAtual === 'Ociosa' && (
              <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded text-xs font-medium bg-gray-100 text-gray-500">
                <span className="h-1.5 w-1.5 rounded-full bg-gray-400 flex-shrink-0" />
                Ociosa
              </span>
            )}
          </div>

          <div className="mt-2 space-y-1">
            <p className="text-xs text-gray-500 truncate flex items-center gap-1" title={tarefa.projetoTitulo}>
              <Folder className="h-3 w-3 flex-shrink-0" />
              {tarefa.projetoTitulo}
            </p>
            {/* Cliente em negrito quebra linha em vez de cortar: é por ele que a equipe acha o pedido. */}
            <p className="text-xs font-semibold text-gray-600 flex items-start gap-1" title={nomeCliente ?? tarefa.clienteNome}>
              <Building2 className="h-3 w-3 flex-shrink-0 mt-0.5" />
              <span className="min-w-0 break-words">{nomeCliente ?? tarefa.clienteNome}</span>
            </p>
          </div>

          {tarefa.dataCadastro && (
            <p className="mt-2 text-xs text-gray-400 flex items-center gap-1" title="Data de lançamento da tarefa">
              <CalendarDays className="h-3 w-3 flex-shrink-0" />
              Lançada em {formatarLancamento(tarefa.dataCadastro)}
            </p>
          )}
          {/* ETP-21: no teste, o responsável é quem testa; sem esta linha ele era lido como quem fez. */}
          {ehEtapaTeste && tarefa.elaboradoPorNome && (
            <p className="mt-2 text-xs text-gray-500 flex items-center gap-1" title={`Elaborado por ${tarefa.elaboradoPorNome}`}>
              <PencilLine className="h-3 w-3 text-gray-400 flex-shrink-0" />
              <span className="truncate">Elaborado por {tarefa.elaboradoPorNome}</span>
            </p>
          )}
          <div className={cn('flex items-center justify-between gap-1', ehEtapaTeste && tarefa.elaboradoPorNome ? 'mt-1' : 'mt-2')}>
            <div className="flex items-center gap-1 min-w-0">
              <User className="h-3 w-3 text-gray-400 flex-shrink-0" />
              <span className="text-xs text-gray-500 truncate">
                {textoDoResponsavel(tarefa, ehEtapaTeste)}
              </span>
            </div>
            {tarefa.quantidadeAnexos > 0 && (
              <div className="flex items-center gap-0.5 flex-shrink-0 text-gray-400" title={`${tarefa.quantidadeAnexos} anexo(s)`}>
                <Paperclip className="h-3 w-3" />
                <span className="text-xs">{tarefa.quantidadeAnexos}</span>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

// memo: durante o arraste (e outras mudancas de estado no quadro) so re-renderiza
// o cartao cujas props realmente mudaram, em vez de todos os cartoes de uma vez.
export default memo(CartaoTarefa);
