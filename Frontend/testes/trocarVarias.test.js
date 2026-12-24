// Reforços do lote de troca de responsável (ETP-19) que um caso só não exprime: o diálogo ao abrir,
// antes de escolher alguém (os casos M02-37, M02-38 e M02-42 conferem depois da escolha), e o
// escolhido que deixa de ser oferecido quando a caixinha é desmarcada.
import { describe, expect, it } from 'vitest';
import { carregarCasos } from './casos/carregar';
import { executarCaso } from './casos/executor';
import { dialogoDaTroca } from '@/app/projetos/kanban/utils/trocarVarias';

async function aoAbrir(cenario) {
  const { caso } = carregarCasos().find((c) => c.caso.cenario === cenario);
  const { responsavel, ...quando } = caso.quando;
  const resultado = await executarCaso({ ...caso, quando: { ...quando, acao: 'abrirDialogoTrocarVarias' } });
  const riscadas = (caso.entao.dialogo ?? caso.entao).riscadas;
  return { resultado, riscadas };
}

async function conferirAoAbrir(cenario) {
  const { resultado, riscadas } = await aoAbrir(cenario);
  expect(riscadas.length).toBeGreaterThan(0);
  expect(resultado.riscadas).toEqual(riscadas);
  expect(resultado.responsavel).toBeNull();
  expect(resultado.confirmarHabilitado).toBe(false);
}

describe('diálogo de trocar o responsável (ETP-19)', () => {
  it('M02-37 · ao abrir, antes de escolher, a tarefa do Atendimento já vem riscada', async () => {
    await conferirAoAbrir('M02-37');
  });

  it('M02-38 · ao abrir, antes de escolher, a tarefa de outra pessoa já vem riscada', async () => {
    await conferirAoAbrir('M02-38');
  });

  it('M02-42 · ao abrir, antes de escolher, todas vêm riscadas com o motivo', async () => {
    await conferirAoAbrir('M02-42');
  });

  it('M02-45 · desmarcar "Mostrar todos os setores" com alguém de outro setor volta o seletor a vazio', () => {
    const contexto = {
      tarefas: [{ id: 1, titulo: 't1', etapaId: 10, setorId: 100, colaboradorResponsavelId: 1 }],
      ehAdmin: true,
      colaboradorLogadoId: 9,
      etapas: [{ id: 10, nome: 'Análise', ehEtapaTeste: false }],
      colaboradores: [
        { id: 1, nome: 'Ana', setorId: 100, setorNome: 'Desenvolvimento' },
        { id: 2, nome: 'Beto', setorId: 200, setorNome: 'Suporte' },
      ],
      escolhidoId: 2,
    };

    const marcada = dialogoDaTroca({ ...contexto, mostrarTodosSetores: true });
    expect(marcada.escolhidoId).toBe(2);
    expect(marcada.confirmarHabilitado).toBe(true);

    const desmarcada = dialogoDaTroca({ ...contexto, mostrarTodosSetores: false });
    expect(desmarcada.escolhidoId).toBeNull();
    expect(desmarcada.confirmarHabilitado).toBe(false);
  });
});
