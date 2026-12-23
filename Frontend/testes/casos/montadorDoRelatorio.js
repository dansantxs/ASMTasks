// Montador das entradas dos relatórios (Comissão e Históricos) no frontend: a partir do `dado` do
// caso e do recorte que o servidor devolve (D8, ADR 0002, item 8), monta o que as telas recebem da
// API: os eventos de GET api/projetos/tarefas/relatorio-historico, os de GET
// api/atendimentos/historico-acoes, a lista de GET api/atendimentos e os cadastros. O backend grava
// o mesmo `dado` no banco (Backend/API.Testes/Infra/MontadorDeCadastro.cs) e confere o recorte
// contra a resposta real (ExecutorDoBackend.RecorteDaComissaoAsync).
//
// O recorte NÃO é deduzido aqui: quais tarefas e eventos vêm (COM-02), se a elaboração já tinha
// sido iniciada em cada evento e os tempos realizados (COM-09) são do servidor e vêm declarados no
// caso (entao.servidor); sem a declaração vale o recorte implícito de caso.schema.json.

const exigir = (mapa, chave, oQue) => {
  if (!(chave in mapa)) throw new Error(`O caso cita ${oQue} "${chave}", que não está no cadastro.`);
  return mapa[chave];
};

const ehConclusao = (evento) => evento.tipo === 'C';

function exigirOrdemCronologica(historico, onde) {
  for (let i = 1; i < historico.length; i += 1) {
    if (historico[i].dataHora < historico[i - 1].dataHora) {
      throw new Error(`${onde}: o histórico precisa estar em ordem cronológica (evento ${i}).`);
    }
  }
}

/**
 * Recorte do servidor por extenso: o declarado no caso, com os valores implícitos no que falta.
 * Por seção: sem `tarefas` declarado, vêm todas as tarefas do `dado` com histórico; sem
 * `atendimentos`, todos os atendimentos com alguma conclusão ('C') no histórico.
 *   tarefas.<chave>: { eventos, minutosElaboracao, minutosTeste, elaboracaoIniciadaDesde }
 *   atendimentos.<chave>: { conclusoes, status }
 * O backend expande do mesmo jeito (ExecutorDoBackend.RecorteEsperadoDaComissao).
 */
export function expandirRecorte(efetivo, declarado = {}) {
  const tarefas = {};
  const chavesDasTarefas = declarado.tarefas
    ? Object.keys(declarado.tarefas)
    : Object.keys(efetivo.tarefas).filter((chave) => (efetivo.tarefas[chave].historico ?? []).length > 0);
  for (const chave of chavesDasTarefas) {
    const historico = exigir(efetivo.tarefas, chave, 'a tarefa').historico ?? [];
    exigirOrdemCronologica(historico, `dado.tarefas.${chave}`);
    const d = declarado.tarefas?.[chave] ?? {};
    const eventos = d.eventos ?? historico.length;
    if (!Number.isInteger(eventos) || eventos < 0 || eventos > historico.length) {
      throw new Error(`entao.servidor.tarefas.${chave}.eventos: o histórico do dado tem ${historico.length} eventos.`);
    }
    const desde = d.elaboracaoIniciadaDesde ?? null;
    if (desde !== null && (!Number.isInteger(desde) || desde < 0 || desde >= eventos)) {
      throw new Error(`entao.servidor.tarefas.${chave}.elaboracaoIniciadaDesde fora dos ${eventos} eventos que vêm.`);
    }
    tarefas[chave] = {
      eventos,
      minutosElaboracao: d.minutosElaboracao ?? 0,
      minutosTeste: d.minutosTeste ?? 0,
      elaboracaoIniciadaDesde: desde,
    };
  }

  const atendimentos = {};
  const chavesDosAtendimentos = declarado.atendimentos
    ? Object.keys(declarado.atendimentos)
    : Object.keys(efetivo.atendimentos).filter((chave) => (efetivo.atendimentos[chave].historico ?? []).some(ehConclusao));
  for (const chave of chavesDosAtendimentos) {
    const historico = exigir(efetivo.atendimentos, chave, 'o atendimento').historico ?? [];
    exigirOrdemCronologica(historico, `dado.atendimentos.${chave}`);
    const todas = historico.filter(ehConclusao).map((evento) => evento.dataHora);
    const d = declarado.atendimentos?.[chave] ?? {};
    const conclusoes = d.conclusoes ?? todas;
    for (const dataHora of conclusoes) {
      if (!todas.includes(dataHora)) {
        throw new Error(`entao.servidor.atendimentos.${chave}.conclusoes cita ${dataHora}, que não é uma conclusão do dado.`);
      }
    }
    // COM-04: o status de hoje, que o servidor devolve em cada evento (AtendimentoStatusAtual).
    atendimentos[chave] = { conclusoes, status: d.status ?? efetivo.atendimentos[chave].status ?? 'A' };
  }
  return { tarefas, atendimentos };
}

// Quem cadastrou o que o caso não diz: o adm ou, sem ele, o primeiro colaborador (como o
// MontadorDeCadastro.cs).
const chaveDoCadastrante = (cadastro, chave) => chave ?? ('adm' in cadastro.colaboradores ? 'adm' : Object.keys(cadastro.colaboradores)[0]);

const colaboradorOuNulo = (cadastro, chave, onde) => {
  if (chave === null || chave === undefined) return null;
  const col = cadastro.colaboradores[chave];
  if (!col) throw new Error(`${onde} cita o colaborador "${chave}", que não está no cadastro.`);
  return col;
};

const clienteDo = (cadastro, chaveCliente, onde) => {
  const id = cadastro.ids.clientes[chaveCliente];
  if (id === undefined) throw new Error(`${onde} cita o cliente "${chaveCliente}", que não está no cadastro.`);
  const cliente = cadastro.efetivo.clientes[chaveCliente];
  return { id, nome: cliente.nome ?? chaveCliente, nomeFantasia: cliente.nomeFantasia ?? null };
};

// Ordem em que a API devolve os eventos: do mais recente para o mais antigo (ORDER BY DataHoraAcao
// DESC), com o Id desempatando.
const ordemDaApi = (a, b) => (a.dataHoraAcao < b.dataHoraAcao ? 1 : a.dataHoraAcao > b.dataHoraAcao ? -1 : b.id - a.id);

/**
 * Entradas de montarItensAgrupados como as telas as recebem da API, para o recorte já expandido.
 * Ids dos eventos em sequência, na ordem do `dado` (tarefa a tarefa, como o montador do backend grava).
 */
export function montarEntradasDoRelatorio(cadastro, recorte, { tiposDeAtendimento = null } = {}) {
  const { efetivo } = cadastro;

  // Eventos de tarefa (TarefaHistoricoRelatorioResponse).
  const registrosTarefa = [];
  let idEvento = 0;
  for (const [chave, tarefa] of Object.entries(efetivo.tarefas)) {
    const historico = tarefa.historico ?? [];
    const doRecorte = recorte.tarefas[chave];
    const projetoChave = tarefa.projeto ?? 'projeto';
    const projeto = exigir(efetivo.projetos, projetoChave, 'o projeto');
    const cliente = clienteDo(cadastro, projeto.cliente ?? 'cliente', `O projeto "${projetoChave}"`);
    const cadastrante = colaboradorOuNulo(cadastro, chaveDoCadastrante(cadastro, tarefa.cadastradoPor), `dado.tarefas.${chave}.cadastradoPor`);
    historico.forEach((evento, i) => {
      idEvento += 1;
      if (!doRecorte || i >= doRecorte.eventos) return;
      const colaborador = colaboradorOuNulo(cadastro, evento.colaborador, `O histórico de "${chave}"`);
      const etapa = evento.etapa == null ? null : exigir(cadastro.etapas, evento.etapa, 'a etapa');
      registrosTarefa.push({
        id: idEvento,
        tarefaId: cadastro.ids.tarefas[chave],
        tarefaTitulo: tarefa.titulo ?? chave,
        tarefaDescricao: tarefa.descricao ?? null,
        projetoId: cadastro.ids.projetos[projetoChave],
        projetoTitulo: projeto.titulo ?? projetoChave,
        clienteId: cliente.id,
        clienteNome: cliente.nome,
        clienteNomeFantasia: cliente.nomeFantasia,
        tipo: evento.tipo,
        colaboradorId: colaborador?.id ?? null,
        colaboradorNome: colaborador?.nome ?? null,
        etapaId: etapa?.id ?? null,
        etapaNome: etapa?.nome ?? null,
        observacao: evento.observacao ?? null,
        dataHoraAcao: evento.dataHora,
        realizadoPorColaboradorId: null,
        realizadoPorColaboradorNome: null,
        cadastradoPorColaboradorId: cadastrante?.id ?? null,
        cadastradoPorNome: cadastrante?.nome ?? null,
        tarefaDataCadastro: tarefa.dataCadastro ?? null,
        elaboracaoJaIniciadaNoEvento: doRecorte.elaboracaoIniciadaDesde !== null && i >= doRecorte.elaboracaoIniciadaDesde,
        tempoExecucaoValor: tarefa.tempoExecucao?.valor ?? null,
        tempoExecucaoUnidade: tarefa.tempoExecucao?.unidade ?? null,
        tempoTesteValor: tarefa.tempoTeste?.valor ?? null,
        tempoTesteUnidade: tarefa.tempoTeste?.unidade ?? null,
        minutosElaboracao: doRecorte.minutosElaboracao,
        minutosTeste: doRecorte.minutosTeste,
      });
    });
  }
  registrosTarefa.sort(ordemDaApi);

  // Atendimentos: os eventos (AtendimentoHistoricoRelatorioResponse) e a lista completa (AtendimentoResponse).
  const eventosAtendimento = [];
  const atendimentos = [];
  idEvento = 0;
  for (const [chave, atendimento] of Object.entries(efetivo.atendimentos)) {
    const id = cadastro.ids.atendimentos[chave];
    const cliente = clienteDo(cadastro, atendimento.cliente ?? 'cliente', `O atendimento "${chave}"`);
    const status = atendimento.status ?? 'A';
    if (!atendimento.inicio) throw new Error(`dado.atendimentos.${chave}.inicio é obrigatório (DataHoraInicio).`);
    const cadastrante = colaboradorOuNulo(cadastro, chaveDoCadastrante(cadastro, atendimento.cadastradoPor), `dado.atendimentos.${chave}.cadastradoPor`);
    const concluidoPor = colaboradorOuNulo(cadastro, atendimento.concluidoPor, `dado.atendimentos.${chave}.concluidoPor`);
    atendimentos.push({
      id,
      titulo: atendimento.titulo ?? chave,
      descricao: atendimento.descricao ?? null,
      clienteId: cliente.id,
      cadastradoPorColaboradorId: cadastrante?.id ?? null,
      dataHoraInicio: atendimento.inicio,
      dataHoraFim: atendimento.fim ?? null,
      status,
      observacaoConclusao: atendimento.observacaoConclusao ?? null,
      concluidoPorColaboradorId: concluidoPor?.id ?? null,
      dataHoraConclusao: atendimento.dataHoraConclusao ?? null,
      dataCadastro: atendimento.dataCadastro ?? atendimento.inicio,
      // Como GET api/atendimentos devolve (AtendimentosDAO.ObterColaboradoresIdsAsync, ORDER BY
      // ColaboradorId): a tabela AtendimentoColaborador não guarda a ordem em que foram atribuídos.
      colaboradoresIds: (atendimento.colaboradores ?? [])
        .map((c) => colaboradorOuNulo(cadastro, c, `dado.atendimentos.${chave}.colaboradores`).id)
        .sort((a, b) => a - b),
    });

    const conclusoes = recorte.atendimentos[chave]?.conclusoes;
    (atendimento.historico ?? []).forEach((evento) => {
      idEvento += 1;
      const vem = tiposDeAtendimento === null
        ? true
        : tiposDeAtendimento.includes(evento.tipo) && (conclusoes ?? []).includes(evento.dataHora);
      if (!vem) return;
      const colaborador = colaboradorOuNulo(cadastro, evento.colaborador, `O histórico de "${chave}"`);
      eventosAtendimento.push({
        id: idEvento,
        atendimentoId: id,
        atendimentoTitulo: atendimento.titulo ?? chave,
        atendimentoDescricao: atendimento.descricao ?? null,
        clienteId: cliente.id,
        clienteNome: cliente.nome,
        clienteNomeFantasia: cliente.nomeFantasia,
        tipo: evento.tipo,
        colaboradorId: colaborador?.id ?? null,
        colaboradorNome: colaborador?.nome ?? null,
        dataHoraAcao: evento.dataHora,
        observacao: evento.observacao ?? null,
        // O status de hoje vem do recorte (D8); fora dele (Históricos), o do cadastro.
        atendimentoStatusAtual: recorte.atendimentos[chave]?.status ?? status,
      });
    });
  }
  eventosAtendimento.sort(ordemDaApi);
  // GET api/atendimentos devolve em ordem de DataHoraInicio.
  atendimentos.sort((a, b) => (a.dataHoraInicio < b.dataHoraInicio ? -1 : a.dataHoraInicio > b.dataHoraInicio ? 1 : a.id - b.id));

  // Cadastros como as telas os recebem (o hook usa id e nome; etapas com as flags e a ordem).
  const colaboradores = Object.values(cadastro.colaboradores).map((c) => ({
    id: c.id,
    nome: c.nome,
    ativo: c.ativo,
    setorId: c.setorId,
  }));
  const clientes = Object.keys(efetivo.clientes).map((chave) => {
    const cliente = clienteDo(cadastro, chave, 'O cadastro');
    return { ...cliente, ativo: true };
  });
  const etapas = Object.values(cadastro.etapas);

  return { registrosTarefa, eventosAtendimento, atendimentos, colaboradores, clientes, etapas };
}
