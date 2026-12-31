'use client';

import { useEffect, useRef } from 'react';
import { toast } from 'sonner';
import { getHistoricoTarefa } from '../app/projetos/kanban/api/kanban';
import { avisoAntesDaPausa, avisoDaPausaFeita, pausaEstaProxima, reservarAviso } from '../utils/avisoDePausa';
import { exibirNotificacaoNativa } from '../utils/notificacoesNavegador';

/** O Toaster do layout, que existe em todas as telas. O das páginas não existe no Início nem nos relatórios. */
export const TOASTER_DE_AVISOS = 'avisos';

// Um por aviso: o sonner apaga o toast novo que reusa o id de um recém-fechado.
let idNaTela = null;

function fecharAviso() {
  if (idNaTela) toast.dismiss(idNaTela);
  idNaTela = null;
}

// A aba visível avisa primeiro. As outras só avisam se nenhuma avisou neste tempo.
const ESPERA_DA_ABA_OCULTA = 5000;

function avisar({ chave, titulo, descricao }) {
  if (!reservarAviso(chave, window.localStorage)) return;
  fecharAviso();
  idNaTela = chave;
  toast.warning(titulo, {
    id: chave,
    toasterId: TOASTER_DE_AVISOS,
    description: descricao,
    duration: Infinity,
    closeButton: true,
  });
  exibirNotificacaoNativa(titulo, { body: descricao, tag: `asmtasks-pausa-${chave}` });
}

/** ETP-26: avisa 10 minutos antes da pausa automática e quando a do fim do expediente acontece. */
export function useAvisoDePausa(tarefa) {
  const anteriorRef = useRef(null);

  useEffect(() => {
    if (!tarefa?.pausaAutomaticaEm) return;
    let proximaDesde = null;
    const conferir = () => {
      const agora = Date.now();
      if (!pausaEstaProxima(tarefa, agora)) return;
      proximaDesde ??= agora;
      if (document.hidden && agora - proximaDesde < ESPERA_DA_ABA_OCULTA) return;
      avisar(avisoAntesDaPausa(tarefa));
      clearInterval(intervalo);
    };
    const intervalo = setInterval(conferir, 1000);
    conferir();
    return () => clearInterval(intervalo);
  }, [tarefa]);

  useEffect(() => {
    const anterior = anteriorRef.current;
    anteriorRef.current = tarefa;
    if (!anterior || (tarefa?.id === anterior.id && tarefa.dataHoraInicio === anterior.dataHoraInicio)) return;

    fecharAviso();
    getHistoricoTarefa(anterior.id)
      .then((historico) => {
        const aviso = avisoDaPausaFeita(anterior, historico);
        if (aviso) setTimeout(() => avisar(aviso), document.hidden ? ESPERA_DA_ABA_OCULTA : 0);
      })
      .catch(() => {}); // sem o histórico, não há o que avisar
  }, [tarefa]);
}
