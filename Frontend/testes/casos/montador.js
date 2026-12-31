// Montador do cadastro no frontend: junta o cadastro-padrao.json com o `dado` do caso e troca as
// chaves legíveis por ids, no formato que a API devolve ao Kanban. O backend faz o mesmo no banco
// (Backend/API.Testes/Infra/MontadorDeCadastro.cs).
import { carregarCadastroPadrao } from './carregar';

export const SECOES_DO_CADASTRO = ['setores', 'colaboradores', 'etapas', 'clientes', 'projetos'];

/** Cadastro efetivo do caso: padrão + `dado` (chave nova acrescenta, existente altera, null remove). */
export function juntarCadastro(dado = {}, padrao = carregarCadastroPadrao()) {
  const base = dado.cadastroPadrao === false ? {} : padrao;
  const cadastro = {};
  for (const secao of SECOES_DO_CADASTRO) {
    const itens = { ...(base[secao] ?? {}) };
    for (const [chave, valor] of Object.entries(dado[secao] ?? {})) {
      if (valor === null) delete itens[chave];
      else itens[chave] = { ...(itens[chave] ?? {}), ...valor };
    }
    cadastro[secao] = itens;
  }
  cadastro.tarefas = { ...(dado.tarefas ?? {}) };
  cadastro.atendimentos = { ...(dado.atendimentos ?? {}) };
  return cadastro;
}

function exigir(mapa, chave, oQue) {
  if (!(chave in mapa)) throw new Error(`O caso cita ${oQue} "${chave}", que não está no cadastro.`);
  return mapa[chave];
}

/** Ids sequenciais por seção (na ordem do cadastro) e os objetos que as funções da tela recebem. */
export function montarCadastro(dado, padrao) {
  const efetivo = juntarCadastro(dado, padrao);
  const ids = {};
  for (const secao of [...SECOES_DO_CADASTRO, 'tarefas', 'atendimentos']) {
    ids[secao] = Object.fromEntries(Object.keys(efetivo[secao]).map((chave, i) => [chave, i + 1]));
  }
  const idOuNulo = (secao, chave, oQue) => (chave == null ? null : exigir(ids[secao], chave, oQue));

  const colaboradores = Object.fromEntries(
    Object.entries(efetivo.colaboradores).map(([chave, col]) => {
      const setorId = idOuNulo('setores', col.setor, 'o setor');
      return [
        chave,
        {
          id: ids.colaboradores[chave],
          nome: col.nome ?? chave,
          setorId,
          setorNome: setorId == null ? null : efetivo.setores[col.setor].nome,
          ehSetorTeste: setorId == null ? false : efetivo.setores[col.setor].teste ?? false,
          ativo: col.ativo ?? true,
          ehAdministrador: col.administrador ?? false,
        },
      ];
    }),
  );

  const etapas = Object.fromEntries(
    Object.entries(efetivo.etapas).map(([chave, et]) => [
      chave,
      {
        id: ids.etapas[chave],
        nome: et.nome ?? chave,
        ordem: et.ordem ?? 0,
        ehEtapaTeste: et.teste ?? false,
        ehEtapaElaboracao: et.elaboracao ?? false,
        ehEtapaFinal: et.final ?? false,
        ativo: et.ativo ?? true,
      },
    ]),
  );

  // Formato de TarefaKanbanResponse (o que GET api/projetos/kanban devolve).
  const tarefas = Object.fromEntries(
    Object.entries(efetivo.tarefas).map(([chave, t]) => {
      const responsavel = t.responsavel == null ? null : exigir(colaboradores, t.responsavel, 'o colaborador');
      return [
        chave,
        {
          id: ids.tarefas[chave],
          titulo: t.titulo ?? chave,
          projetoId: exigir(ids.projetos, t.projeto ?? 'projeto', 'o projeto'),
          etapaId: idOuNulo('etapas', t.etapa, 'a etapa'),
          colaboradorResponsavelId: responsavel?.id ?? null,
          colaboradorResponsavelNome: responsavel?.nome ?? null,
          setorId: idOuNulo('setores', t.setor, 'o setor'),
          // Cronômetro aberto (ETP-10): o Kanban devolve a DataHoraInicio; a hora em si não importa aqui.
          dataHoraInicio: t.cronometroAberto ? '2026-11-01T08:00:00' : null,
        },
      ];
    }),
  );

  const chaveDaTarefa = Object.fromEntries(Object.entries(tarefas).map(([chave, t]) => [t.id, chave]));

  // Formato de GET api/clientes (o que o filtro de Cliente do Kanban recebe, ETP-20).
  const clientes = Object.fromEntries(
    Object.entries(efetivo.clientes).map(([chave, c]) => [
      chave,
      { id: ids.clientes[chave], nome: c.nome ?? chave, nomeFantasia: c.nomeFantasia ?? null },
    ]),
  );

  // Formato de GET api/projetos (ProjetoResponse, com as tarefas do projeto): a fonte da cascata
  // cliente → colaborador do Kanban (ETP-20). Todas as tarefas do `dado`, inclusive as do Atendimento
  // e as da etapa final, como o servidor devolve.
  const projetos = Object.fromEntries(
    Object.entries(efetivo.projetos).map(([chave, p]) => [
      chave,
      {
        id: ids.projetos[chave],
        titulo: p.titulo ?? chave,
        // Lido só pelas ações do filtro: um projeto sem cliente no cadastro fica sem cliente.
        clienteId: ids.clientes[p.cliente ?? 'cliente'] ?? null,
        ativo: p.ativo ?? true,
        concluido: p.concluido ?? false,
        tarefas: Object.values(tarefas)
          .filter((t) => t.projetoId === ids.projetos[chave])
          .map((t) => ({
            id: t.id,
            projetoId: t.projetoId,
            titulo: t.titulo,
            colaboradorResponsavelId: t.colaboradorResponsavelId,
            etapaId: t.etapaId,
            setorId: t.setorId,
          })),
      },
    ]),
  );

  return { efetivo, ids, colaboradores, etapas, tarefas, chaveDaTarefa, clientes, projetos };
}
