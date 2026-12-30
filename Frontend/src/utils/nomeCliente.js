import { filtrarOpcoes } from './busca';

// Nome do cliente conforme a configuração "Exibição do nome do cliente": o nome fantasia quando
// ela pede e ele existe; senão, a razão social. Uma regra só para o sistema inteiro, para as
// telas não divergirem (como já aconteceu no Kanban, no Dashboard e nos Atendimentos).

/** Itens que trazem o cliente "achatado" (tarefa do Kanban, linhas de relatório). */
export function nomeClienteDaTarefa(item, exibicao) {
  if (exibicao === 'nomeFantasia' && item?.clienteNomeFantasia) return item.clienteNomeFantasia;
  return item?.clienteNome;
}

/** O próprio cadastro de cliente (`nome` e `nomeFantasia`). */
export function nomeClienteDoCadastro(cliente, exibicao) {
  if (exibicao === 'nomeFantasia' && cliente?.nomeFantasia) return cliente.nomeFantasia;
  return cliente?.nome;
}

/** Os nomes pelos quais o cliente do cadastro é achado, qualquer que seja o exibido (issue #39). */
export const nomesDeBuscaDoCliente = (cliente) => [cliente?.nome, cliente?.nomeFantasia].filter(Boolean);

/** Opção de Combobox do cliente: mostra o nome conforme a configuração e é achada pelos dois nomes. */
export function opcaoDeCliente(cliente, exibicao) {
  return {
    value: String(cliente.id),
    label: nomeClienteDoCadastro(cliente, exibicao) ?? '',
    busca: nomesDeBuscaDoCliente(cliente),
  };
}

/** Clientes achados numa janela de busca: por qualquer um dos nomes ou pelo CNPJ/CPF, com ou sem pontuação. */
export function buscarClientes(clientes, digitado) {
  const documento = /^[\d\s./-]+$/.test(digitado) ? digitado.replace(/\D/g, '') : '';
  return clientes.filter(
    (c) =>
      filtrarOpcoes([{ busca: nomesDeBuscaDoCliente(c) }], digitado).length > 0 ||
      (documento !== '' && (c.documento ?? '').replace(/\D/g, '').includes(documento))
  );
}
