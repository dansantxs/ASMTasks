// Executor dos casos no frontend (ADR 0002, itens 6 e 7): cada ação chama a função pura da regra,
// com a entrada montada do `dado`, e devolve o resultado com as chaves do caso. As funções da regra
// são injetáveis: o teste de M01-03 troca uma delas por uma versão quebrada e confere que um caso falha.
import { motivoParaNaoMover, podeMoverTarefa, separarPorPermissao } from '@/app/projetos/kanban/utils/regrasMover';
import { faixasDaColuna } from '@/utils/situacaoTarefa';
import { montarCadastro } from './montador';
import { diferencasDeSubconjunto } from './conferir';

export const REGRAS_DO_FRONTEND = { motivoParaNaoMover, podeMoverTarefa, separarPorPermissao, faixasDaColuna };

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

// D8 (ADR 0002, item 8): campos que o servidor calcula e o caso declara em entao.servidor.tarefas;
// o frontend os recebe como vieram, no lugar do que o montador deduz do `dado`.
const CAMPOS_DO_SERVIDOR = ['elaboracaoJaIniciada', 'statusAtual'];

/** Tarefas do Kanban como o servidor as devolve: as do `dado`, com os campos declarados em entao.servidor. */
function tarefasDoServidor(caso, cadastro, exigidos) {
  const doServidor = caso.entao?.servidor?.tarefas ?? {};
  for (const chave of Object.keys(doServidor)) exigirTarefa(cadastro, chave);
  return Object.entries(cadastro.tarefas).map(([chave, tarefa]) => {
    const declarado = doServidor[chave] ?? {};
    for (const campo of exigidos) {
      if (!(campo in declarado)) {
        throw new Error(`entao.servidor.tarefas.${chave}.${campo} é obrigatório: é o servidor que o calcula (D8).`);
      }
    }
    const extra = Object.fromEntries(CAMPOS_DO_SERVIDOR.filter((campo) => campo in declarado).map((campo) => [campo, declarado[campo]]));
    return { ...tarefa, ...extra };
  });
}

const ACOES = {
  // ETP-03, ETP-15 (e ETP-16 com várias): o que o quadro faz ao soltar as tarefas arrastadas numa
  // coluna. QuadroKanban.handleDragEnd e este executor chamam a mesma função, separarPorPermissao
  // (regrasMover.js), com motivoParaNaoMover injetável. 'arrastaveis' é o cartão que a coluna deixa
  // arrastar (ColunaKanban → podeMoverTarefa).
  arrastar(caso, cadastro, regras) {
    if (caso.entao && 'servidor' in caso.entao) {
      throw new Error('arrastar ainda não usa entao.servidor como entrada no frontend (M01d); o recorte é o implícito do dado.');
    }
    const { por, tarefas: chaves = [], para } = caso.quando;
    const pessoa = exigirColaborador(cadastro, por);
    let etapaDestinoId = null;
    if (para !== null && para !== undefined) {
      etapaDestinoId = cadastro.etapas[para]?.id;
      if (etapaDestinoId === undefined) throw new Error(`quando.para cita a etapa "${para}", que não está no cadastro.`);
    }

    const contexto = { ehAdmin: pessoa.ehAdministrador, colaboradorLogadoId: pessoa.id };
    const pacote = chaves.map((chave) => exigirTarefa(cadastro, chave));
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    const arrastaveis = pacote.filter((tarefa) => regras.podeMoverTarefa(tarefa, contexto)).map(chave);

    const { liberadas, bloqueadas, paraConfirmarAtendimento } = regras.separarPorPermissao(
      pacote,
      { ...contexto, etapaDestinoId },
      regras.motivoParaNaoMover,
    );
    return {
      arrastaveis,
      liberadas: liberadas.map(chave),
      bloqueadas: bloqueadas.map(({ tarefa, motivo }) => ({ tarefa: chave(tarefa), motivo })),
      paraConfirmarAtendimento: paraConfirmarAtendimento.map(chave),
    };
  },

  // ETP-09: o Kanban carregado. Cada coluna recebe as tarefas da etapa dela (QuadroKanban agrupa pelo
  // etapaId, Atendimento = null) e o ColunaKanban separa as faixas com faixasDaColuna
  // (situacaoTarefa.js), a mesma função que este executor chama. 'reservadas' são as tarefas da
  // faixa "Reservado", na ordem das chaves do cadastro e das tarefas. O `elaboracaoJaIniciada` vem de
  // entao.servidor (D8), conferido pelo backend contra GET api/projetos/kanban.
  carregarKanban(caso, cadastro, regras) {
    const tarefas = tarefasDoServidor(caso, cadastro, ['elaboracaoJaIniciada']);
    const chave = (tarefa) => cadastro.chaveDaTarefa[tarefa.id];
    // Como o QuadroKanban: Atendimento e as etapas ativas.
    const colunas = [{ id: null, nome: 'Atendimento' }, ...Object.values(cadastro.etapas).filter((e) => e.ativo)];
    const reservadas = colunas.flatMap((coluna) => {
      const daColuna = tarefas.filter((t) => (t.etapaId ?? null) === coluna.id);
      const faixas = regras.faixasDaColuna({ titulo: coluna.nome, tarefas: daColuna, isAtendimento: coluna.id === null });
      return (faixas?.find((faixa) => faixa.chave === 'reservado')?.tarefas ?? []).map(chave);
    });
    return { reservadas };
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
