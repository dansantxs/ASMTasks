'use client';

import { requisicaoApi } from '../../../../api/http';

/** GET que devolve o JSON da resposta, ou lança um erro com uma mensagem em português para a tela. */
async function ler(caminho) {
  let res;
  try {
    res = await requisicaoApi(caminho, { cache: 'no-store' });
  } catch {
    throw new Error('Não foi possível falar com o servidor. Verifique a conexão e tente novamente.');
  }
  const dados = await res.json().catch(() => null);
  if (!res.ok || !dados) {
    const erro = new Error(dados?.erro ?? 'Ocorreu um erro. Tente novamente.');
    erro.status = res.status;
    throw erro;
  }
  return dados;
}

/** COM-01: { inicio, fim } ('AAAA-MM-DD'), o último mês fechado pelo relógio do servidor. */
export const getPeriodoPadrao = () => ler('/relatorios/comissao/periodo-padrao');

/**
 * O relatório pronto, { secoes, resumo }. Opção null ou undefined não vai na URL: o servidor usa o padrão
 * dela, e data sem valor é sem limite (COM-02).
 */
export function getRelatorioComissao(opcoes) {
  const query = new URLSearchParams(Object.entries(opcoes).filter(([, valor]) => valor != null));
  return ler(`/relatorios/comissao?${query}`);
}
