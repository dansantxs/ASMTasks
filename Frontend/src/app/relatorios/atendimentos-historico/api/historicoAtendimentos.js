import { requisicaoApi } from '../../../../api/http';

const HISTORICO_API_URL = '/relatorios/historico-atendimentos';

async function handleResponse(res) {
  const text = await res.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {}

  if (!res.ok) {
    let msg = 'Erro inesperado.';
    if (data) {
      if (data.erro) msg = data.erro;
      else if (data.message) msg = data.message;
      else if (data.errors) {
        const flat = Object.values(data.errors).flat();
        if (flat.length) msg = flat.join('\n');
      }
    } else {
      msg = 'Ocorreu um erro. Tente novamente.';
    }
    const error = new Error(msg);
    error.status = res.status;
    error.data = data;
    throw error;
  }

  return { registros: data?.registros ?? [], itens: data?.itens ?? [] };
}

/** Os eventos (visão Detalhada) e os atendimentos montados pelo servidor (visão Agrupada, M03-04). */
export async function getHistoricoAtendimentos(params = {}) {
  const query = new URLSearchParams();

  if (params.dataInicio) query.set('dataInicio', params.dataInicio);
  if (params.dataFim) query.set('dataFim', params.dataFim);
  if (params.tipo && params.tipo !== 'todos') query.set('tipo', params.tipo);
  if (params.colaboradorId && params.colaboradorId !== 'todos') query.set('colaboradorId', params.colaboradorId);
  if (params.clienteId && params.clienteId !== 'todos') query.set('clienteId', params.clienteId);

  const suffix = query.toString();
  const url = suffix ? `${HISTORICO_API_URL}?${suffix}` : HISTORICO_API_URL;
  const res = await requisicaoApi(url, { cache: 'no-store' });
  return handleResponse(res);
}
