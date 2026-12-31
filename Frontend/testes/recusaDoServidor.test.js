// M03-57: a parte automatizável do aviso de recusa ao arrastar uma tarefa: a mensagem que o servidor
// manda em `erro` chega inteira ao erro que kanban/page.js mostra no aviso (onError do mover). O aviso
// na tela é conferido à mão (coluna Teste da spec do M03).
import { afterEach, describe, expect, it, vi } from 'vitest';
import { moverTarefaEtapa, trocarColaboradorTarefa } from '@/app/projetos/kanban/api/kanban';

const responder = (status, corpo) => {
  const fetchFalso = vi.fn(async () => new Response(JSON.stringify(corpo), { status }));
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
};

afterEach(() => vi.unstubAllGlobals());

describe('recusa do servidor no Kanban', () => {
  it('ETP-15 · M03-57 · mover uma tarefa recusada dá um erro com a mensagem do servidor', async () => {
    const mensagem = 'Apenas um administrador pode tirar uma tarefa do Atendimento.';
    const fetchFalso = responder(403, { erro: mensagem });

    await expect(moverTarefaEtapa(7, 2, 5)).rejects.toMatchObject({ message: mensagem, status: 403 });

    const [url, opcoes] = fetchFalso.mock.calls[0];
    expect(url).toMatch(/\/projetos\/tarefas\/7\/etapa$/);
    expect(JSON.parse(opcoes.body)).toEqual({ etapaId: 2, colaboradorResponsavelId: 5 });
  });

  it('ETP-07 · M03-56 · trocar o responsável de uma tarefa recusada dá um erro com a mensagem do servidor', async () => {
    const mensagem = 'Na etapa de teste, o responsável tem de ser um colaborador ativo do setor de teste.';
    responder(400, { erro: mensagem });

    await expect(trocarColaboradorTarefa(7, 5)).rejects.toMatchObject({ message: mensagem, status: 400 });
  });
});
