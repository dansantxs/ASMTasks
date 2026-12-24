'use client';

import { useState, useEffect, useMemo } from 'react';
import * as Dialog from '@radix-ui/react-dialog';
import { Button } from '../../../../components/ui/base/button';
import { Label } from '../../../../components/ui/form/label';
import { Combobox } from '../../../../components/ui/form/combobox';
import { dialogoDaTroca } from '../utils/trocarVarias';

/**
 * Diálogo de trocar o responsável das tarefas marcadas, sem mudar a etapa (ETP-19). As regras ficam em
 * utils/trocarVarias.js (dialogoDaTroca): quais ficam riscadas e por quê, o seletor (ETP-07, ETP-08,
 * sem "Sem responsável") e quando o confirmar habilita.
 *
 * @param {array} tarefas       as marcadas, na ordem do quadro
 * @param {array} etapas        as do cadastro (a etapa de teste pela flag)
 * @param {array} colaboradores os ativos (colaboradoresAtivos)
 * @param {func}  onConfirmar   recebe { aEnviar, escolhido }: as tarefas a enviar e o colaborador escolhido
 */
export default function DialogoTrocarResponsavelVarias({ open, onOpenChange, tarefas = [], etapas = [], colaboradores = [], ehAdmin, colaboradorLogadoId, onConfirmar, isTrocando }) {
  // O seletor começa vazio a cada abertura (M02-33).
  const [escolhidoId, setEscolhidoId] = useState(null);
  const [mostrarTodosSetores, setMostrarTodosSetores] = useState(false);

  useEffect(() => {
    if (!open) return;
    setEscolhidoId(null);
    setMostrarTodosSetores(false);
  }, [open]);

  const dialogo = useMemo(
    () => dialogoDaTroca({ tarefas, ehAdmin, colaboradorLogadoId, etapas, colaboradores, escolhidoId, mostrarTodosSetores }),
    [tarefas, ehAdmin, colaboradorLogadoId, etapas, colaboradores, escolhidoId, mostrarTodosSetores]
  );
  const { seletor, riscadas, ignoradas, confirmarHabilitado } = dialogo;

  if (tarefas.length === 0) return null;

  const motivoPorId = new Map(riscadas.map(({ tarefa, motivo }) => [tarefa.id, motivo]));
  const ignoradaPorId = new Set(ignoradas.map((t) => t.id));
  const escolhido = colaboradores.find((c) => c.id === dialogo.escolhidoId) ?? null;

  const handleConfirmar = () => {
    if (!confirmarHabilitado || !escolhido) return;
    onConfirmar({ aEnviar: dialogo.aEnviar, escolhido });
  };

  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 bg-black/50 z-50" />
        <Dialog.Content aria-describedby={undefined} className="fixed z-50 top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 bg-white rounded-xl shadow-xl p-6 w-full max-w-md">
          <Dialog.Title className="text-base font-semibold text-gray-900 mb-1">
            {tarefas.length === 1 ? 'Trocar o responsável de 1 tarefa' : `Trocar o responsável de ${tarefas.length} tarefas`}
          </Dialog.Title>
          <Dialog.Description className="text-sm text-gray-500 mb-5">
            As tarefas passam para o responsável escolhido e continuam na etapa em que estão.
          </Dialog.Description>

          <ul className="mb-4 max-h-40 overflow-y-auto rounded-lg border bg-gray-50 px-3 py-2 space-y-1 text-xs">
            {tarefas.map((t) =>
              motivoPorId.has(t.id) ? (
                <li key={t.id} className="text-gray-400" title={`${t.titulo}: ${motivoPorId.get(t.id)}`}>
                  <span className="line-through">{t.titulo}</span> — não será alterada: {motivoPorId.get(t.id)}
                </li>
              ) : (
                <li key={t.id} className="text-gray-700 truncate" title={t.titulo}>
                  {t.titulo}
                  {ignoradaPorId.has(t.id) && <span className="text-gray-400"> — já está com {escolhido?.nome}</span>}
                </li>
              )
            )}
          </ul>

          <div>
            <div className="flex items-center justify-between mb-1.5">
              <Label>Novo responsável</Label>
              {seletor.podeMostrarTodosSetores && (
                <label className="flex items-center gap-1.5 text-xs text-gray-500 cursor-pointer select-none">
                  <input
                    type="checkbox"
                    checked={mostrarTodosSetores}
                    onChange={(e) => setMostrarTodosSetores(e.target.checked)}
                    className="rounded"
                  />
                  Mostrar todos os setores
                </label>
              )}
            </div>
            <Combobox
              value={dialogo.escolhidoId != null ? String(dialogo.escolhidoId) : ''}
              onValueChange={(v) => setEscolhidoId(v ? Number(v) : null)}
              placeholder="Escolha o responsável"
              searchPlaceholder="Buscar colaborador..."
              options={seletor.opcoes}
            />
            {seletor.aviso && <p className="text-xs text-gray-500 mt-1">{seletor.aviso}</p>}
          </div>

          <div className="flex justify-end gap-3 mt-6">
            <Button variant="outline" tabIndex={-1} onClick={() => onOpenChange(false)} disabled={isTrocando}>
              Cancelar
            </Button>
            <Button
              className="bg-brand-blue hover:bg-brand-blue-dark"
              onClick={handleConfirmar}
              disabled={isTrocando || !confirmarHabilitado}
            >
              {isTrocando ? 'Trocando...' : 'Confirmar'}
            </Button>
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
