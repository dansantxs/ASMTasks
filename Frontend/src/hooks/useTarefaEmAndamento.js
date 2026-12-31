'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { getMinhaTarefaEmAndamento } from '../app/projetos/kanban/api/kanban';

export function useTarefaEmAndamento({ enabled = true } = {}) {
  const queryClient = useQueryClient();
  const { data } = useQuery({
    queryKey: ['tarefa-em-andamento'],
    queryFn: getMinhaTarefaEmAndamento,
    enabled,
    refetchInterval: 20000,
    // ETP-26: com tarefa em andamento, o aviso da pausa precisa sair também com a aba em segundo plano.
    refetchIntervalInBackground: Boolean(queryClient.getQueryData(['tarefa-em-andamento'])),
    staleTime: 10000,
    retry: false,
  });

  return { tarefa: data ?? null };
}
