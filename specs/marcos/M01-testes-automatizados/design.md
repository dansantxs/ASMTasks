# Design — M01: Testes automatizados das regras de Comissão e do fluxo do Kanban

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #28.

As decisões D1 a D10 valem além do marco e estão consolidadas no
[ADR 0002](../../adr/0002-testes-automatizados.md) (Proposto; aceito no G2). Aqui ficam as
opções e o porquê de cada recomendação; o ADR é a referência para os marcos seguintes.

## 1. Decisões

O G2 (merge deste PR) registra a escolha. Já decidido por Daniel em 2026-12-23: P1 (a), P2 (a) e
P3 da spec, e o "caminho 1" (testar cada regra onde ela está hoje; levar ao servidor é a issue
#43). A escolha de cada D abaixo fica para o G2.

1. **D1 — Ferramenta de testes do backend** (→ ADR 0002, item 1)
   - (a) xUnit — **recomendado**, porque é o padrão dos projetos ASP.NET recentes, é o que o
     `Microsoft.AspNetCore.Mvc.Testing` e o Testcontainers documentam, e o `[Theory]` com os
     casos como dados dá um teste por caso, com o nome do caso.
   - (b) NUnit: equivalente em recursos (`TestCaseSource`), menos usado nos exemplos atuais.
   - (c) MSTest: o mais verboso para casos gerados a partir de arquivos.

2. **D2 — Ferramenta de testes do frontend** (→ ADR 0002, item 2)
   - (a) Vitest em ambiente `node` — **recomendado**, porque o código usa `import`/`export` em
     arquivos `.js` sem `"type": "module"` e sem Babel; o Vitest lê isso direto, com o alias `@/`
     numa linha de configuração. Sem navegador, como pede P1.
   - (b) Jest pelo `next/jest`: funciona, mas o suporte a ESM ainda é experimental e traz a
     configuração do Next para dentro dos testes.
   - (c) `node:test`, sem dependência: não resolve o alias `@/` e, no Node 20 do CI, trata `.js`
     como CommonJS.

3. **D3 — Banco nos testes do backend** (→ ADR 0002, item 3). COM-02, COM-04, COM-09 (realizado),
   ETP-09, ETP-10, ETP-13 e parte do Kanban estão em SQL; testar sem o SQL Server não testa a regra.
   - (a) SQL Server real em container pelo Testcontainers, com a imagem do `docker-compose.yml`
     (`mssql/server:2022-latest`), e a variável `ASMTASKS_TESTES_SQL` para usar um servidor já
     rodando — **recomendado**, porque o mesmo `dotnet test` funciona na máquina (Docker Desktop,
     que o projeto já usa) e no CI (o runner do GitHub tem Docker), sem passo manual (M01-01).
   - (b) Container de serviço do GitHub Actions e, na máquina, o SQL do `docker compose`: dois
     procedimentos, e na máquina depende de subir o banco antes.
   - (c) LocalDB: só Windows; o CI é Linux.
   - (d) SQLite, banco em memória ou DAO simulado: o T-SQL das consultas (`LAG`, `TOP`, `GETDATE`)
     não roda, e as regras em SQL ficariam sem teste.

4. **D4 — Isolamento e limpeza dos dados** (→ ADR 0002, item 4)
   - (a) Um banco por execução, criado do `schema.sql`; dados zerados (Respawn) antes de cada
     caso; testes de banco em série — **recomendado**, porque vários cenários mexem no cadastro
     global (sem etapa final em M01-15, renomear etapa ou setor em M01-35, M01-42, M01-77, M01-80,
     M01-87) e o relatório lê todas as tarefas do período: só começar do zero garante M01-04.
   - (b) Transação por teste desfeita no fim: a API abre uma conexão por chamada, e juntar várias
     conexões numa transação vira transação distribuída, sem suporte no Linux.
   - (c) Dados com nomes únicos e sem limpeza: quebra os cenários de cadastro global e deixa o
     relatório ver dado de outro teste.
   - (d) Banco novo por caso: isolado, mas lento (uns segundos por caso, e perto de cem casos passam pelo backend).

5. **D5 — Por onde o backend é testado** (→ ADR 0002, item 5)
   - (a) Pela API HTTP, em processo (`WebApplicationFactory`), com JWT de teste — **recomendado**,
     porque a permissão (ETP-03, ETP-11, ETP-12, ETP-17) está no controller e o histórico é gravado
     por ele; e o contrato HTTP é o que continua igual quando a regra for para o servidor (#41,
     #43). Exige `public partial class Program;` no fim do `Program.cs`.
   - (b) Chamando o controller direto, com usuário montado à mão: pula rota, binding e
     autenticação, e o teste fica preso à assinatura do método.
   - (c) Só os DAOs: deixa de fora a permissão e a ordem dos eventos, que estão no controller.

6. **D6 — Como testar a lógica do frontend sem navegador** (→ ADR 0002, item 6)
   - (a) Extrair a regra para função pura e testar a função; o hook ou componente passa a só
     chamá-la — **recomendado**, porque roda em ambiente `node`, sem depender do markup do Radix, e
     a função pura é exatamente o que vai para o servidor no #43. A extração não muda
     comportamento e vai no mesmo PR do teste.
   - (b) Testes de componente com jsdom e Testing Library: testa o código como está, mas depende de
     portal, diálogo e texto da tela, é mais lento e quebra com ajuste visual.
   - (c) Misto, componente só onde a extração for grande: adia a decisão para cada PR.

7. **D7 — Formato dos casos, para reaproveitar na migração ao servidor** (→ ADR 0002, item 7)
   - (a) Casos de dados em JSON, neutros, em `Testes/casos/<área>/<cenário>.json`, lidos por
     executores dos dois lados, com `Testes/casos/camadas.json` dizendo qual camada confere cada
     parte do `entao` — **recomendado**, porque é o que o "caminho 1" pede: no #43 a migração troca
     a camada no `camadas.json` e implementa a ação no executor do backend, e os casos (o dado e o
     esperado de cada cenário) não são reescritos. JSON é lido sem dependência em C# e em JS.
   - (b) Casos escritos em código em cada lado (C# e JS): mais simples hoje; no #43 os casos de
     frontend são reescritos em C#, com risco de divergir.
   - (c) Gherkin (Reqnroll e cucumber-js): os cenários já são dado/quando/então, mas cada frase vira
     um passo implementado duas vezes, e o texto livre fica frágil.

8. **D8 — Dado que o servidor calcula e a tela usa** (→ ADR 0002, item 8). Várias regras
   começam no servidor e terminam na tela: o relatório recebe do servidor o recorte (COM-02) e os
   tempos realizados (COM-09) e monta crédito e seções na tela; a sugestão de responsável (ETP-06)
   usa o último responsável pelo teste e pela elaboração que o Kanban devolve; o "Reservada"
   (ETP-09) usa a flag `elaboracaoJaIniciada` do servidor.
   - (a) O caso declara em `entao.servidor` a parte da resposta da API que importa; o backend
     confere essa parte contra a resposta real, e o frontend a usa como entrada; sem declaração,
     vale o recorte implícito (todas as tarefas e eventos do `dado`, tempos zero), conferido do
     mesmo jeito — **recomendado**, porque um caso só cobre o cenário de ponta a ponta, sem
     arquivo gerado, e a entrada do frontend é provadamente a que o servidor devolve.
   - (b) Gravar a resposta real da API em arquivo (snapshot) e usá-la no frontend: exato, mas
     criar ou mudar um caso de frontend exige rodar o backend com Docker e regerar os arquivos.
   - (c) Entradas do frontend escritas à mão, separadas: sem garantia de que batem com o servidor,
     e sem reaproveitamento no #43.

9. **D9 — Nome dos testes com o ID da regra** (→ ADR 0002, item 9)
   - (a) `<regras> · <cenário> · <descrição>`, gerado do caso (ex.:
     `ETP-03 · M01-56 · Caio não move a tarefa de Ana`), com um teste que confere o padrão em toda
     a suíte — **recomendado**, porque cumpre a convenção do projeto (ID da regra no nome do
     teste) e o M01-03 sem depender de disciplina: o nome sai do caso.
   - (b) Só o ID do cenário: a spec liga cenário a regra, mas a saída do teste não mostra a regra.
   - (c) Nome do método C# com os IDs (`ETP03_M01_56_...`): sem hífen, difícil de ler, e escrito à mão.

10. **D10 — Testes no CI e no `testes` da fábrica** (→ ADR 0002, item 10)
    - (a) Um passo a mais em cada workflow existente (`dotnet test` no `backend-ci.yml`, `npm test`
      no `frontend-ci.yml`), os dois disparando também com `Testes/**`; `testes` com
      `dotnet test Backend/ASMTasks-Backend.sln`, `npm --prefix Frontend run build` e
      `npm --prefix Frontend test` — **recomendado**, porque o check do PR já é o desses workflows
      (M01-02) e o `dotnet test` compila a solução, substituindo o `dotnet build`. Na sessão da
      nuvem (sem Docker e só com o .NET 10), o orquestrador roda a variante descrita em "Decisões
      de implementação" (filtro sem os testes de banco e `DOTNET_ROLL_FORWARD=Major`), e os testes
      de banco valem pelo check de CI do PR. O `testes` do `.claude/fabrica.json` não muda por isso.
    - (b) Workflow novo só de testes: repete instalação e cache, e o PR passa a ter mais checks.
    - (c) Testes só na máquina: não cumpre o M01-02.

11. **D11 — Divisão em PRs** (só deste marco)
    - (a) Sete PRs, um por grupo de cenários da spec (seção 3) — **recomendado**, porque cada PR de
      regra fica entre 12 e 21 cenários do mesmo assunto (o M01e, com os dois de não regressão, fica em 18), revisável numa sentada, e cada grupo está
      inteiro num PR, com o backend e o frontend do cenário juntos.
    - (b) Três PRs, como no roadmap (infraestrutura, Comissão, Kanban): 49 e 48 cenários nos dois
      últimos, grandes demais para revisar e para o limite de 5 rodadas por PR.
    - (c) Por camada (backend e frontend separados): cenários como M01-07, M01-71 e M01-85 têm a
      parte do servidor e a da tela e ficariam em dois PRs, contra a regra de um cenário por PR.

Decisões de implementação (sem portão):

- **Projeto do backend:** `Backend/API.Testes/API.Testes.csproj` (`net9.0`), na solução, com
  referência ao `API`. Pacotes: xUnit, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing`
  9.0.x, `Testcontainers.MsSql`, `Respawn`. Dados de teste inseridos com ADO.NET e SQL
  parametrizado, como nos DAOs (sem ORM).
- **Subida da API nos testes:** `StringConexao` e `Jwt:Key` vêm de variável de ambiente do
  processo, definida antes de criar o host (o `Program.cs` lê as duas no topo e o `DBContext` lê
  `STRING_CONEXAO`); os `IHostedService` (notificação de atendimento, sessão expirada) são
  removidos. O token traz `colaboradorId`, `ehAdministrador` e o id do usuário, como o
  `AuthController`.
- **Criação do banco:** o `schema.sql` (UTF-16) é lido pelo teste, que descarta o preâmbulo até o
  primeiro `USE [ASMTasks]` e o fechamento (`USE [master]`, `SET READ_WRITE`), cria um banco
  próprio e roda os lotes separados por `GO`. O preâmbulo tem caminho de arquivo do Windows e nível
  de compatibilidade 170 (SQL Server 2025), que a imagem 2022 do container não aceita. O
  `schema.sql` não muda.
- **Fuso:** container com `TZ=America/Sao_Paulo` (igual ao compose) e processo de teste também
  (variável no CI), porque o controller grava `DateTime.Now` e as consultas usam `GETDATE()`. No
  Vitest, `test.env.TZ` com o mesmo fuso, porque o relatório formata datas no fuso local.
- **Respawn** ignora `NivelAcesso` e `NivelAcessoPermissao`, que a API sincroniza ao subir.
- **Casos:** `Testes/casos/caso.schema.json` (formato e recorte implícito), `Testes/casos/camadas.json`,
  e uma pasta por área (`kanban/`, `comissao/`). O montador de cada lado traduz as chaves do
  caso em ids.
- **Executores:** no backend, um `[Theory]` por área com os casos como dados e o nome de
  exibição do caso; no frontend, `describe`/`it` gerados dos casos, com as funções da regra
  injetáveis. A injeção é o que verifica o M01-03 de forma automática: o teste troca
  `motivoParaNaoMover` por uma versão que deixa qualquer pessoa mover e confere que um caso de
  ETP-03 falha com o ID no nome.
- **Vitest:** `Frontend/vitest.config.mjs` com `environment: 'node'` e alias `@` → `src`;
  script `"test": "vitest run"`; `vitest` em `devDependencies`. Os testes ficam em
  `Frontend/testes/`, fora de `src/`, para não entrarem no build do Next.
- **Extrações no frontend** (sem mudar comportamento; cada função com o comentário do ID):
  - M01d: em `kanban/utils/regrasMover.js`, `separarPorPermissao` (feita no M01b; hoje em
    `QuadroKanban.handleDragEnd`), `valorInicialDoSeletor` (hoje em `DialogoMoverTarefa`, o
    "Manter o sugerido") e o aviso de Suporte vazio; em `kanban/utils/moverVarias.js`,
    `moverEmSequencia(lista, moverUma)` e o texto do aviso final (hoje em
    `kanban/page.js handleMoverVarias`).
  - M01e: `useItensAgrupados.js` ganha a função pura `montarItensAgrupados(opcoes)` e o hook passa
    a ser um `useMemo` dela; `relatorios/comissao/regrasComissao.js` recebe de `comissao/page.js`
    o período padrão (COM-01), o filtro de colaborador (COM-17), as seções (COM-19) e o Resumo
    (COM-20, COM-21). Os relatórios de histórico usam o mesmo hook e não podem mudar.
- **M01-62:** o teste envia o que o quadro envia ao confirmar a volta para o Atendimento (etapa e
  responsável nulos), porque o servidor não força ETP-04 (issue #41). O diálogo de confirmação
  está fora do escopo (spec, seção 3).
- **M01-83:** `moverEmSequencia` com uma função de mover falsa que recusa a segunda tarefa.
- **Testes de banco marcados:** todo teste do backend que usa o SQL Server leva o trait
  `Categoria=Banco`. Os demais (verificação dos casos e dos nomes, montagem do token) rodam sem
  Docker.
- **.NET 10 sem o runtime 9 (sessão da nuvem):** o projeto `API` e o `API.Testes` continuam em
  `net9.0`. O SDK 10 compila os dois, mas o host de testes aborta sem o runtime 9; com
  `DOTNET_ROLL_FORWARD=Major` o mesmo assembly roda no runtime 10 (conferido nesta sessão com um
  projeto xUnit `net9.0`: sem a variável, "Test Run Aborted"; com ela, passou). A variável vale
  **só na nuvem**, no comando do orquestrador; não vai para o `.csproj` (`<RollForward>`), para o
  CI e a máquina de quem desenvolve continuarem testando no runtime 9 de produção. O projeto de
  testes não é multi-alvo: um alvo `net10.0` exigiria o SDK 10 no CI sem ganho. Comando na nuvem:
  `DOTNET_ROLL_FORWARD=Major dotnet test Backend/ASMTasks-Backend.sln --filter "Categoria!=Banco"`,
  mais `npm --prefix Frontend run build` e `npm --prefix Frontend test`. Na máquina e no CI, os
  três comandos de D10, sem filtro.
- **Saída de referência dos históricos (M01-103, M01-104):** antes de qualquer mudança em
  `useItensAgrupados.js`, o M01e gera a saída do código atual (o da `main`) para os eventos fixos
  dos dois cenários. Os eventos ficam em `Testes/casos/historico/M01-103.json` e `M01-104.json`
  (ação `montarHistoricoTarefas` e `montarHistoricoAtendimentos`, camada `frontend`). Um script de
  teste (`Frontend/testes/referencias/gerar.mjs`) roda o hook sem navegador, dentro de um componente
  mínimo renderizado por `react-dom/server`, com as mesmas opções das telas de Histórico
  (`somenteConcluidas: false`) e o fuso fixo, e grava o resultado no `entao.saida` do caso. Esse
  passo é o primeiro do PR, antes da extração, e o registro do design anota o commit da `main` usado.
  Depois da extração, o teste compara a saída do código novo com a guardada por **igualdade
  completa**, e não por subconjunto (exceção ao item 7 do ADR 0002, porque o cenário é "sai igual").
  O script não é rodado de novo depois disso: regerar a referência apagaria a não regressão.
- **Coluna Teste:** `<camada> · Testes/casos/<área>/<cenário>.json` (camada `backend`, `frontend`
  ou `backend + frontend`); infraestrutura: `Backend/API.Testes/<Arquivo>.cs › <Método>` ou
  `Frontend/testes/<arquivo>.test.js › <nome>`.

Riscos:

- **Sessão na nuvem:** o script de setup instala o SDK do .NET 10 (pacote do apt do Ubuntu; o
  instalador da Microsoft é bloqueado pela rede) e roda o `npm ci` do frontend. Ali passam o
  `dotnet build`, o `npm run build` e os testes do frontend. Não há o runtime do .NET 9 nem o
  daemon do Docker: os testes de backend sem banco rodam com `DOTNET_ROLL_FORWARD=Major` (no
  runtime 10, não no de produção), e os testes de banco (Testcontainers) **valem pelo check de CI
  do PR**. É a exceção documentada em "Limites do ambiente na nuvem" do `specs/processo.md`: o
  orquestrador na nuvem só avança da etapa 4 e 5 com os comandos da nuvem saindo 0, e só pede o
  G3 com o check do backend verde.
- **Tempo do CI:** baixar a imagem do SQL Server (cerca de 1,5 GB) e subir o banco soma alguns
  minutos ao check do backend.
- **Refatoração compartilhada:** `useItensAgrupados` também monta os relatórios de Histórico de
  Tarefas e de Atendimentos; a extração do M01e não pode mudar o que eles mostram. M01-103 e
  M01-104 conferem isso com a saída de referência guardada antes da extração.

## 2. Impacto nos documentos

- `specs/README.md`: nenhum.
- `Backend/Database/schema.sql`: nenhum. Os testes o leem; nenhuma mudança de banco no marco.
- `GUIA-POWERSHELL.md`: M01a acrescenta "Rodar os testes": pré-requisitos (Docker Desktop aberto,
  .NET 9, Node 20), os comandos e a variável `ASMTASKS_TESTES_SQL`.
- `README.md`: M01a acrescenta a seção de testes (aponta para o guia) e as pastas novas em
  "Estrutura do projeto".
- `CLAUDE.md` (`regrasDoProjeto`): M01a troca "Ainda não há testes automatizados" pelos comandos
  de teste. É o arquivo de instruções do projeto: a mudança precisa do aval do Daniel no G2.
- `specs/processo.md`: M01a reescreve a seção Testes (M01-05: como rodar, formato da coluna Teste,
  fim do "não há testes") e, em "Limites do ambiente na nuvem", a exceção: a sessão da nuvem tem
  o SDK do .NET 10 e o `npm ci` pelo script de setup, mas não o runtime 9 nem o Docker; o
  orquestrador roda ali `DOTNET_ROLL_FORWARD=Major dotnet test Backend/ASMTasks-Backend.sln
  --filter "Categoria!=Banco"`, `npm --prefix Frontend run build` e `npm --prefix Frontend test`,
  e os testes de banco valem pelo check de CI do PR (o G3 só é pedido com ele verde).
- `.claude/fabrica.json`: M01a troca `testes` pelos três comandos de D10 e o texto de
  `papeis.testador` (escrever o caso em `Testes/casos/` e apontar a coluna Teste para ele).
- `specs/convencoes/codigo.md`: M01a acrescenta a seção "Testes" (onde ficam, nome, casos, regra
  em função pura), apontando para o ADR 0002, e os comandos de teste em "Build".
- `specs/convencoes/commit.md` e `specs/convencoes/pr.md`: nenhum.
- `specs/dominio/etapas-e-fluxo.md`: regras sem mudança (ETP-17 já entrou com a spec). M01b
  acrescenta "Casos de teste: `Testes/casos/kanban/`" em "Onde está no código"; M01d cita as
  funções extraídas (`regrasMover.js`, `moverVarias.js`).
- `specs/dominio/comissao.md`: regras sem mudança. M01e atualiza "Onde está no código"
  (`montarItensAgrupados`, `regrasComissao.js`, casos em `Testes/casos/comissao/`).
- ADR novo: [0002](../../adr/0002-testes-automatizados.md), Proposto; passa a Aceito no G2. Não
  altera o ADR 0001 (complementa a consequência sobre a falta de testes).
- `.github/workflows/backend-ci.yml` e `frontend-ci.yml`: M01a (D10).
- `Frontend/src/versao.js`: nenhum (regra do projeto).

## 3. Divisão em PRs

Cada PR contra a `main`, sem empilhar, com testes e CI verde. Todos dependem do M01a. Dentro de
cada área a ordem é obrigatória (b → c → d e e → f → g), porque cada PR reaproveita o executor e
as extrações do anterior; as duas áreas não dependem uma da outra. Ordem sugerida: a, b, c, d,
e, f, g (o Kanban primeiro, por ser quase todo backend e firmar a infraestrutura antes da
Comissão, que tem a extração maior).

| PR | Entrega | Cenários |
|---|---|---|
| M01a | Infraestrutura: `Backend/API.Testes` (xUnit, Testcontainers, `WebApplicationFactory`, criação do banco, Respawn, montador do cadastro básico), Vitest no frontend, formato dos casos (`caso.schema.json`, `camadas.json`, teste de verificação dos casos e dos nomes), ação `arrastar` no executor do frontend (`motivoParaNaoMover`, já pura; usada pelo M01-03), `public partial class Program`, CI, `testes` e documentos (seção 2) | M01-01, M01-02, M01-03, M01-04, M01-05 |
| M01b | Kanban, mover e gravar: ações `mover` e `trocarResponsavel` no executor do backend, histórico da tarefa e do projeto; casos de `arrastar` (M01-59, M01-60) no frontend | M01-55 a M01-69, M01-100 a M01-102 |
| M01c | Kanban, situação da tarefa: ações `carregarKanban`, `iniciar` e `pausar` no backend; rótulo "Reservado" (`situacaoTarefa.js`) no frontend, com `entao.servidor` | M01-85 a M01-99 |
| M01d | Kanban, sugestão, seletor e mover várias: `abrirDialogoMover` e `moverVarias` no frontend, extrações de `regrasMover.js` e `moverVarias.js`; no backend, o `entao.servidor` do Kanban (último responsável pelo teste e pela elaboração) e o M01-82 | M01-70 a M01-84 |
| M01e | Comissão, período e o que entra: `gerarComissao` nos dois executores (recorte e tempos no backend, D8), montador de atendimentos, `montarItensAgrupados` e `regrasComissao.js`; antes da extração, a saída de referência dos Históricos de Tarefas e de Atendimentos | M01-06 a M01-21, M01-103, M01-104, M01-105 (Kanban, ETP-16, aprovado depois do M01d) |
| M01f | Comissão, montagem de cada item e crédito | M01-22 a M01-42, sem o M01-38 (P7, issue #58) |
| M01g | Comissão, filtros e visões | M01-43 a M01-54 |

O último PR da divisão é o **M01g** (ordem a → g). É ele que marca a spec `Concluída`, roda
`aoConcluirMarco` e fecha a issue #28 (`Closes #28` na descrição).

## 4. Registro

Uma linha por PR: o que entrou e as decisões não óbvias que surgiram na implementação.

- 23/12 — rascunho (arquiteto). Títulos das tabelas da spec passaram a nomear o PR de cada grupo.
- 23/12 — devolução do `/fabrica:plano` (decisor: "pode seguir as recomendações"): sessão da
  nuvem com .NET 10 e sem Docker (comando da nuvem com `DOTNET_ROLL_FORWARD=Major` e filtro
  `Categoria!=Banco`; testes de banco pelo check de CI), M01-103 e M01-104 no M01e com a saída de
  referência guardada antes da extração, e o M01g como último PR.
- 23/12 — **M01a** (infraestrutura; M01-01 a M01-05). Desvios de implementação, sem mudar D:
  `xunit.v3.mtp-off` no lugar do `xunit.v3` (o normal faz o `dotnet test` abortar no SDK 10 da
  nuvem); Vitest 4 (o 5 exige Node 22.12+, e o CI usa Node 20); `package-lock.json` gerado com o
  npm 11 (o npm 10 deu erro interno; o `npm ci` do npm 10 instala o arquivo). Novo
  `Testes/casos/cadastro-padrao.json`: o cadastro básico que vale antes do `dado` de cada caso,
  complementando o "cada caso monta o próprio cadastro" do ADR 0002, item 4. O `CLAUDE.md` foi
  trocado pelo orquestrador com o aval dado no merge do PR #44. Testes de banco (3) só pelo CI.
- 23/12 — **M01b** (Kanban, mover e gravar; M01-55 a M01-69, M01-100 a M01-102). A extração de
  `separarPorPermissao` para `kanban/utils/regrasMover.js`, prevista no M01d, veio para este PR
  (D6: a extração vai no PR do teste): sem ela, o M01-60 (ETP-15) passaria mesmo com o quadro
  deixando quem não é administrador devolver ao Atendimento (devolução do testador). O
  `handleDragEnd` chama a função, sem mudança de comportamento. A ação `arrastar` passou a rodar
  também no backend, que confere o recorte implícito (ADR 0002, item 8).
- 23/12 — **M01c** (Kanban, situação da tarefa; M01-85 a M01-99). Extração de `faixasDaColuna`
  (ETP-09) de `ColunaKanban` para `Frontend/src/utils/situacaoTarefa.js`, sem mudar comportamento
  (D6). Novidades no formato dos casos: o `dado` pode trazer o histórico já gravado da tarefa
  (`dado.tarefas.<chave>.historico`), e a parte `tarefas` do `entao` confere o estado de todas as
  tarefas do caso depois da ação. ETP-10 é conferida só no servidor (o cartão exibe o texto da API).
  Divergência achada: o `I` e o `P` gravam quem está logado; registrada em "Perguntas em aberto" de
  `etapas-e-fluxo.md`, sem mudar regra nem código.
- 23/12 — **M01d** (Kanban, sugestão, seletor e mover várias; M01-70 a M01-84). Extrações (D6), sem
  mudar comportamento: em `regrasMover.js`, as previstas `valorInicialDoSeletor` e
  `avisoSuporteVazio`, e a mais `MANTER_SUGERIDO`, `sugestoesDoDialogo`, `setorComumDasTarefas`,
  `opcoesDoSeletor` e `responsaveisEscolhidos` (sem elas o executor copiaria a regra); em
  `moverVarias.js` (novo), `moverEmSequencia(lista, moverUma, aoAvancar)` e
  `avisoFinalDeMoverVarias`; em `opcoesResponsavel.js`, `colaboradoresAtivos`, tirada de
  `kanban/page.js` (a única que mexe no que a página passa aos diálogos; sem ela o M01-79 não pegaria
  a regra). `executarCaso` e `verificarCaso` do frontend ficaram assíncronas. O M01-75 é conferido
  num ramo de `responsavelSugerido` que a tela não usa (o quadro confirma o Atendimento no JSX).
  O filtro de tarefa já na coluna de destino (ETP-16) continua sem caso: proposto o M01-105, que
  pede spec e G2. Spec de domínio: o `I` e o `P` passam a gravar o responsável (decisão do Daniel;
  correção do código na #48).
- 23/12 — **M01-105** acrescentado à spec (P4) depois do M01d: tarefa já na coluna de destino fica
  fora de `separarPorPermissao` (ETP-16). Usa a ação `arrastar` do M01b, sem extração nova; entra
  no M01e.
- 23/12 — **M01e** (Comissão, período e o que entra; M01-06 a M01-21, M01-103 a M01-105).
  Referência dos Históricos gerada uma única vez com o `useItensAgrupados.js` da `main` (commit
  `9c5e879be83164d5a0131f2e047939e28e10bdc8`, blob `5ce815f`), antes da extração; registro em
  `Frontend/testes/referencias/origem.json`. Extrações (D6): `montarItensAgrupados` (o hook vira
  um `useMemo` dela, com lista vazia fixa nos padrões) e `comissao/regrasComissao.js` com
  `periodoPadrao`, `filtrarPorColaborador`, `montarSecoes`, `montarResumo` e `totaisDoResumo`, e a
  mais `toIsoStartOfDay`/`toIsoEndOfDay` (COM-02, de que o M01-08 depende). **Desvio do ADR 0002,
  item 7:** o recorte do servidor em `gerarComissao` é conferido por igualdade, não por subconjunto
  (uma tarefa a mais muda o relatório); está em `specs/convencoes/codigo.md` e no schema, e vai ao
  Daniel no PR. O M01-08 achou o fuso (#52): corrigido no PR #53, trazido para esta branch (P6).
  M01-104 ajustado (P5).
- 23/12 — **M01f** (Comissão, montagem de cada item e crédito; M01-22 a M01-42, sem o M01-38).
  20 casos. Extração D6 de `temposDoItem` (COM-09) para `regrasComissao.js`, sem mudar
  comportamento; parte `tempos` nos itens do `entao` (executor e `caso.schema.json`); o montador
  entrega `colaboradoresIds` em ordem de id, como a API. M01-38 fora (P7, #58). Reforços do testador
  em M01-24, M01-25, M01-31 e M01-42. Sem cobertura: COM-14 com várias etapas de teste (o cadastro
  só permite uma). Pergunta nova em `comissao.md`: atendimento reaberto em outro mês (#59).
- 23/12 — **M01g** (Comissão, filtros e visões; M01-43 a M01-54). Sem extração: as regras já
  estavam em funções puras desde o M01e. Executor do frontend: `quando.variacoes` (o mesmo
  relatório gerado de novo com outra opção da tela; trocar o período é recusado), `itens.<chave>.cliente`
  e `secoes[].numeros`. Reforços do testador em M01-48, M01-50 e M01-51 e o teste das variações.
  Fecha o marco: spec Concluída, issue #28.

