// Executor dos casos no frontend (ADR 0002, itens 6 e 7): cada ação chama a função pura da regra,
// com a entrada montada do `dado`, e devolve o resultado com as chaves do caso. As funções da regra
// são injetáveis: o teste de M01-03 troca uma delas por uma versão quebrada e confere que um caso falha.
import { motivoParaNaoMover, podeMoverTarefa } from '@/app/projetos/kanban/utils/regrasMover';
import { montarCadastro } from './montador';
import { diferencasDeSubconjunto } from './conferir';

export const REGRAS_DO_FRONTEND = { motivoParaNaoMover, podeMoverTarefa };

const exigirColaborador = (cadastro, chave) => {
  const col = cadastro.colaboradores[chave];
  if (!col) throw new Error(`quando.por cita "${chave}", que não está no cadastro.`);
  return col;
};

const exigirTarefa = (cadastro, chave) => {
  const tarefa = cadastro.tarefas[chave];
  if (!tarefa) throw new Error(`quando.tarefas cita "${chave}", que não está em dado.tarefas.`);
  return tarefa;
};

const ACOES = {
  // ETP-03, ETP-15 (e ETP-16 com várias): o que o quadro faz ao soltar as tarefas arrastadas numa
  // coluna (QuadroKanban.handleDragEnd). As que já estão na coluna de destino ficam de fora; as que a
  // pessoa não pode mover aparecem riscadas, com o motivo, e não seguem para o diálogo. Destino
  // Atendimento (ETP-15, ETP-04): o quadro não chama motivoParaNaoMover; só um administrador chega
  // à confirmação, e para os demais nada acontece. 'arrastaveis' é o cartão que a coluna deixa
  // arrastar (ColunaKanban → podeMoverTarefa). A separação repete o handleDragEnd até a extração
  // de separarPorPermissao no M01d.
  arrastar(caso, cadastro, regras) {
    if (caso.entao && 'servidor' in caso.entao) {
      throw new Error('arrastar ainda não usa entao.servidor como entrada no frontend (M01c, M01d); o recorte é o implícito do dado.');
    }
    const { por, tarefas: chaves = [], para } = caso.quando;
    const pessoa = exigirColaborador(cadastro, por);
    let etapaDestinoId = null;
    if (para !== null && para !== undefined) {
      etapaDestinoId = cadastro.etapas[para]?.id;
      if (etapaDestinoId === undefined) throw new Error(`quando.para cita a etapa "${para}", que não está no cadastro.`);
    }

    const contexto = { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id };
    const pacote = chaves.map((chave) => ({ chave, tarefa: exigirTarefa(cadastro, chave) }));
    const arrastaveis = pacote.filter(({ tarefa }) => regras.podeMoverTarefa(tarefa, contexto)).map(({ chave }) => chave);

    const aMover = pacote.filter(({ tarefa }) => (tarefa.etapaId ?? null) !== etapaDestinoId);
    const liberadas = [];
    const bloqueadas = [];
    const paraConfirmarAtendimento = [];
    if (etapaDestinoId === null) {
      if (contexto.ehAdmin) paraConfirmarAtendimento.push(...aMover.map(({ chave }) => chave));
      return { arrastaveis, liberadas, bloqueadas, paraConfirmarAtendimento };
    }

    for (const { chave, tarefa } of aMover) {
      const motivo = regras.motivoParaNaoMover(tarefa, { ...contexto, etapaDestinoId });
      if (motivo) bloqueadas.push({ tarefa: chave, motivo });
      else liberadas.push(chave);
    }
    return { arrastaveis, liberadas, bloqueadas, paraConfirmarAtendimento };
  },
};

export const ACOES_DO_FRONTEND = Object.keys(ACOES);

/** Partes do `entao` do caso que a camada confere (camadas.json). */
export function partesDaCamada(caso, camadas, camada) {
  const daAcao = camadas.acoes?.[caso.quando?.acao] ?? {};
  return Object.keys(caso.entao ?? {}).filter((parte) => daAcao[parte] === camada);
}

/** Executa a ação do caso e devolve o resultado, com as chaves do caso. */
export function executarCaso(caso, { regras = REGRAS_DO_FRONTEND } = {}) {
  const acao = ACOES[caso.quando.acao];
  if (!acao) throw new Error(`A ação "${caso.quando.acao}" não tem executor no frontend.`);
  const cadastro = montarCadastro(caso.dado);
  return acao(caso, cadastro, { ...REGRAS_DO_FRONTEND, ...regras });
}

/** Diferenças entre o `entao` (só as partes do frontend) e o resultado; vazia quando o caso passa. */
export function verificarCaso(caso, camadas, opcoes) {
  const partes = partesDaCamada(caso, camadas, 'frontend');
  const resultado = executarCaso(caso, opcoes);
  const esperado = Object.fromEntries(partes.map((parte) => [parte, caso.entao[parte]]));
  return diferencasDeSubconjunto(esperado, resultado);
}
