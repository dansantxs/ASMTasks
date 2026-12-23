// Mover várias tarefas de uma vez (ETP-16), em funções puras: a sequência dos pedidos e o aviso
// final. Chamadas por kanban/page.js (handleMoverVarias) e pelos testes
// (Frontend/testes/casos/executor.js).

/**
 * ETP-16: cada tarefa é movida como se fosse sozinha, uma depois da outra, pelo mesmo pedido de
 * mover uma (moverUma). Uma falha não interrompe as outras.
 * `aoAvancar(feitas, total)`, opcional, é chamado depois de cada tarefa (com falha ou não).
 * Devolve { movidas: [item], falhas: [{ item, erro }] }, na ordem da lista.
 */
export async function moverEmSequencia(lista, moverUma, aoAvancar) {
  const movidas = [];
  const falhas = [];
  for (let i = 0; i < lista.length; i++) {
    const item = lista[i];
    try {
      await moverUma(item);
      movidas.push(item);
    } catch (erro) {
      falhas.push({ item, erro });
    }
    aoAvancar?.(i + 1, lista.length);
  }
  return { movidas, falhas };
}

/**
 * ETP-16: o aviso final diz quais tarefas ficaram. `falhas` vem de moverEmSequencia (cada item
 * com a `tarefa`). Devolve { tipo, texto }, com `tipo` 'sucesso', 'erro' (nenhuma movida) ou
 * 'aviso' (parte movida).
 */
export function avisoFinalDeMoverVarias({ total, falhas, nomeDestino }) {
  const textos = falhas.map(({ item, erro }) => `${item.tarefa.titulo} (${erro?.message ?? 'erro ao mover'})`);
  const movidas = total - falhas.length;
  if (falhas.length === 0) {
    return { tipo: 'sucesso', texto: `${movidas} tarefas movidas para ${nomeDestino}.` };
  }
  if (movidas === 0) {
    return { tipo: 'erro', texto: `Nenhuma tarefa foi movida. ${textos.join('; ')}` };
  }
  return {
    tipo: 'aviso',
    texto: `${movidas} de ${total} movidas para ${nomeDestino}. Não foi possível mover: ${textos.join('; ')}`,
  };
}
