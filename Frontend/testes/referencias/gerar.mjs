// Gera, UMA VEZ, a saída de referência dos Históricos de Tarefas e de Atendimentos (M01-103 e
// M01-104; design do M01, "Saída de referência dos históricos"). Roda o hook useItensAgrupados da
// forma como as telas o chamam, sem navegador: um componente mínimo renderizado por
// react-dom/server, com as entradas montadas dos eventos fixos de Testes/casos/historico/ e o fuso
// fixo. Grava o resultado em `entao.saida` de cada caso e a origem em origem.json.
//
// Só roda com o hook igual ao da main e com os casos ainda sem `entao.saida`: depois da extração
// (montarItensAgrupados) regerar apagaria a não regressão, e o script recusa.
//
// Uso, em Frontend/: node testes/referencias/gerar.mjs
process.env.TZ = 'America/Sao_Paulo';

import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createElement } from 'react';
import { renderToString } from 'react-dom/server';
import { createServer } from 'vite';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const raizFrontend = path.resolve(aqui, '..', '..');
const raizRepositorio = path.resolve(raizFrontend, '..');
const HOOK = 'Frontend/src/app/relatorios/useItensAgrupados.js';

const git = (...args) => execFileSync('git', args, { cwd: raizRepositorio, encoding: 'utf8' }).trim();

// 1. O hook tem de ser o da main, sem nenhuma mudança.
const commitDaMain = git('rev-parse', 'origin/main');
const blobDaMain = git('rev-parse', `${commitDaMain}:${HOOK}`);
const blobAtual = git('hash-object', HOOK);
if (blobAtual !== blobDaMain) {
  console.error(`${HOOK} não é o da main (${blobAtual} ≠ ${blobDaMain}). A referência só pode ser gerada antes da extração.`);
  process.exit(1);
}

const CASOS = [
  {
    arquivo: 'Testes/casos/historico/M01-103.json',
    // Como Frontend/src/app/relatorios/projetos-historico/page.js chama o hook.
    opcoes: (e, quando) => ({
      registrosTarefa: e.registrosTarefa,
      colaboradores: e.colaboradores,
      clientes: e.clientes,
      etapas: e.etapas,
      exibicaoNomeCliente: quando.exibicaoNomeCliente ?? 'razaoSocial',
      somenteConcluidas: false,
      tipoItem: 'tarefa',
    }),
    tiposDeAtendimento: null,
  },
  {
    arquivo: 'Testes/casos/historico/M01-104.json',
    // Como Frontend/src/app/relatorios/atendimentos-historico/page.js chama o hook.
    opcoes: (e, quando) => ({
      eventosAtendimento: e.eventosAtendimento,
      atendimentos: e.atendimentos,
      colaboradores: e.colaboradores,
      clientes: e.clientes,
      exibicaoNomeCliente: quando.exibicaoNomeCliente ?? 'razaoSocial',
      somenteConcluidas: false,
      tipoItem: 'atendimento',
    }),
    tiposDeAtendimento: null,
  },
];

// 2. Os casos ainda não têm a referência.
const lidos = CASOS.map((c) => {
  const caminho = path.join(raizRepositorio, c.arquivo);
  const caso = JSON.parse(fs.readFileSync(caminho, 'utf8'));
  if (caso.entao && 'saida' in caso.entao) {
    console.error(`${c.arquivo} já tem entao.saida: a referência foi gerada e não pode ser regerada.`);
    process.exit(1);
  }
  return { ...c, caminho, caso };
});

const vite = await createServer({
  root: raizFrontend,
  configFile: false,
  logLevel: 'error',
  appType: 'custom',
  server: { middlewareMode: true, hmr: false, watch: null },
  resolve: { alias: { '@': path.join(raizFrontend, 'src') } },
});

try {
  const { useItensAgrupados } = await vite.ssrLoadModule('/src/app/relatorios/useItensAgrupados.js');
  const { montarCadastro } = await vite.ssrLoadModule('/testes/casos/montador.js');
  const { expandirRecorte, montarEntradasDoRelatorio } = await vite.ssrLoadModule('/testes/casos/montadorDoRelatorio.js');
  const { serializarGrupos } = await vite.ssrLoadModule('/testes/referencias/serializar.js');

  const gerados = [];
  for (const item of lidos) {
    const cadastro = montarCadastro(item.caso.dado);
    const recorte = expandirRecorte(cadastro.efetivo, item.caso.quando.servidor ?? {});
    const entradas = montarEntradasDoRelatorio(cadastro, recorte, { tiposDeAtendimento: item.tiposDeAtendimento });
    const opcoes = item.opcoes(entradas, item.caso.quando);

    let resultado = null;
    function Componente() {
      resultado = useItensAgrupados(opcoes);
      return null;
    }
    renderToString(createElement(Componente));
    if (!resultado) throw new Error(`${item.arquivo}: o hook não rodou.`);

    item.caso.entao = { saida: serializarGrupos(resultado.grupos) };
    fs.writeFileSync(item.caminho, `${JSON.stringify(item.caso, null, 2)}\n`);
    gerados.push({ caso: item.arquivo, itens: item.caso.entao.saida.length });
    console.log(`${item.arquivo}: ${item.caso.entao.saida.length} itens gravados em entao.saida.`);
  }

  const origem = {
    $comentario:
      'Origem da saída de referência de M01-103 e M01-104 (design do M01). Gerada uma vez, antes da extração de montarItensAgrupados; não regerar.',
    geradoEm: new Date().toISOString(),
    commitDaMain,
    hook: HOOK,
    blobDoHook: blobDaMain,
    fuso: process.env.TZ,
    node: process.version,
    casos: gerados,
  };
  fs.writeFileSync(path.join(aqui, 'origem.json'), `${JSON.stringify(origem, null, 2)}\n`);
} finally {
  await vite.close();
}
