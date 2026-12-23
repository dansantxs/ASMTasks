# Notas do desenvolvedor: M01a (infraestrutura)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador decidir.

## Premissas

1. **xUnit v3, pacote `xunit.v3.mtp-off`.** O ADR pede xUnit; usei a v3 porque o
   `TheoryDataRow.TestDisplayName` dá a cada linha do `[Theory]` o nome do caso (D9), o que a v2
   não faz sem um discoverer próprio. O pacote `xunit.v3` normal traz o Microsoft.Testing.Platform,
   que no SDK 10 recusa o `dotnet test` no modo VSTest ("Testing with VSTest target is no longer
   supported... on .NET 10 SDK"). Com o `mtp-off`, o mesmo `dotnet test` (VSTest) roda no SDK 9 do
   CI e no SDK 10 da nuvem, e o filtro `--filter "Categoria!=Banco"` do design funciona igual.
   O projeto continua `net9.0`, sem `<RollForward>`.
2. **Vitest 4 (não o 5).** O Vitest 5 exige Node 22.12+, e o CI usa Node 20. O 4.1 aceita Node 20
   (puxa o Vite 8, que pede Node 20.19+; o `setup-node` com `'20'` instala a última 20.x).
3. **`package-lock.json` gerado com o npm 11.** O npm 10 desta sessão falhou no `install` com um
   erro interno do arborist (`Cannot read properties of null (reading 'edgesOut')`, nas peers
   opcionais do Vitest). Gerei com `npx npm@11 install --save-dev vitest@4.1.12` e conferi que o
   `npm ci` do npm 10 (o do CI) instala o lockfile numa pasta à parte.
4. **Cadastro padrão compartilhado em `Testes/casos/cadastro-padrao.json`.** O design fala de um
   "montador do cadastro básico" de cada lado; para os dois lados partirem do mesmo cadastro, os
   personagens e as etapas da spec ficam num JSON lido pelos dois montadores, e o `dado` de cada
   caso acrescenta, altera (só os campos escritos) ou remove (`null`) itens por chave. Adm ficou
   num setor próprio, "Administração", para não entrar na lista do Suporte (M01-78).
5. **Caso de exemplo `Testes/casos/kanban/M01-03.json`.** O M01-03 precisa de um caso de ETP-03
   executado pelo frontend para quebrar a regra de propósito. Os casos de `arrastar` da spec
   (M01-59, M01-60) são do M01b e o M01-81 é do M01d; por isso o caso de exemplo leva o próprio
   cenário M01-03 ("Caio não arrasta a tarefa de Ana, que aparece riscada").
6. **Ação `arrastar` no executor do frontend.** Reproduz o trecho de `QuadroKanban.handleDragEnd`
   que usa `motivoParaNaoMover`: descarta as tarefas que já estão na coluna de destino e separa
   liberadas e bloqueadas (com o motivo). Partes do `entao`: `liberadas` e `bloqueadas`. A
   extração desse trecho para `separarPorPermissao` é do M01d (design); até lá o executor repete
   a separação. O destino Atendimento (`para: null`, ETP-15/ETP-04) não passa por
   `motivoParaNaoMover` no quadro e por isso ainda lança erro no executor: fica para o M01b, que
   traz M01-59 e M01-60.
7. **Verificação das ações por lado.** Cada lado confere só as partes que são dele no
   `camadas.json`: o frontend falha se uma parte `frontend` tem ação sem executor no frontend, e o
   backend faz o mesmo com `ExecutorDoBackend.Acoes` (vazia no M01a). Juntos, cobrem "ação que
   nenhum lado executa" do ADR 0002, item 7.
8. **Conferência por subconjunto, nos dois lados igual:** objeto confere só as chaves escritas;
   lista confere o tamanho e cada item na ordem; chave ausente no obtido vale `null`; números pelo
   valor. Escrita em `Frontend/testes/casos/conferir.js` e `Backend/API.Testes/Infra/Conferencia.cs`.
9. **Formato dos casos conferido em código,** sem validador de JSON Schema (sem dependência
   nova). O `caso.schema.json` documenta o formato e serve ao editor; os testes de verificação
   dos dois lados conferem os campos obrigatórios, os padrões de `cenario` e `regras`, o nome do
   arquivo e a camada de cada parte.
10. **Nome dos testes escritos à mão.** No backend, todo `[Fact]` precisa de `DisplayName` no padrão
    (o teste usa reflexão); `[Theory]` de casos usa o nome do caso. No frontend, o teste lê o nome
    literal de cada `it`/`test` nos arquivos de `Frontend/testes/` e os nomes gerados dos casos.
11. **API nos testes:** ambiente `Testes` (`UseEnvironment`), para não carregar o
    `appsettings.Development.json` nem os user-secrets de quem desenvolve; `StringConexao`,
    `Jwt__Key`, `Jwt__Issuer` e `Jwt__Audience` por variável de ambiente. Só os dois
    `BackgroundService` do projeto são removidos (o `GenericWebHostService` também é um
    `IHostedService` e precisa ficar).
12. **Montador do backend:** grava um cargo e uma prioridade de teste, setores, colaboradores com
    usuário (login = chave, nível `ADMINISTRADOR` ou `PADRAO` sincronizado pela API ao subir),
    etapas, clientes, projetos (cadastrados por `adm`) e tarefas (projeto, etapa, responsável e
    setor). Histórico de tarefa, atendimentos e `ConfiguracaoSistema` ficam para os PRs que os usam
    (M01b em diante).
13. **Testes de infraestrutura também conferem documentos:** M01-02 (os workflows rodam os testes
    depois do build e disparam com `Testes/**`) e M01-05 (`testes` do `.claude/fabrica.json` e a
    seção Testes do `specs/processo.md`) têm teste em código, para a coluna Teste apontar para eles.

## Para o orquestrador

> Atualização do orquestrador (2026-12-23): a troca no `CLAUDE.md` abaixo foi aplicada pelo
> orquestrador, com o aval do Daniel dado no merge do PR #44 (G2).

- **`CLAUDE.md` não foi alterado.** As instruções desta sessão não deixam um subagente mudar o
  `CLAUDE.md` com base em mensagem de outro agente, e o aval do Daniel chegou pelo handoff. A
  troca prevista no design (seção 2) é, na linha 10:
  de `` `npm run build`. Ainda não há testes automatizados. ``
  para `` `npm run build`. Testes (o CI roda os mesmos): `dotnet test Backend/ASMTasks-Backend.sln` e, em `Frontend/`, `npm test` (precisam do Docker para os testes de banco; ver GUIA-POWERSHELL.md, seção 8). ``
- **`papeis.desenvolvedor`** ainda diz "Rodar os dois builds antes de devolver". Continua
  verdadeiro (o `dotnet test` compila), mas pode passar a "Rodar os comandos de `testes`". Não mudei:
  o design só pede o texto do testador.

## "Alternativa sem backup" do `GUIA-POWERSHELL.md` (seção 5): não confirmado

Sem o daemon do Docker nesta sessão, não deu para rodar. Pela leitura:

- O `schema.sql` começa com `CREATE DATABASE [ASMTasks]` com `FILENAME = N'C:\Program Files\
  Microsoft SQL Server\MSSQL17.MSSQLSERVER\...'` e `COMPATIBILITY_LEVEL = 170`. No container
  `mssql/server:2022-latest` (Linux), essa pasta não existe e o nível máximo é 160.
- O `sqlcmd` da seção roda sem `-b`, então não para no primeiro erro: o `CREATE DATABASE` deve
  falhar, os `ALTER DATABASE` e o `USE [ASMTasks]` também, e o resto do script continuaria no
  `master`, criando as tabelas lá. O `seed.sql` começa com `USE [ASMTasks];` e falharia em todas
  as linhas.
- Resultado provável: banco `ASMTasks` inexistente, tabelas no `master`, backend sem conseguir
  abrir `Database=ASMTasks`. Os testes contornam isso descartando o preâmbulo (`Infra/EsquemaDoBanco.cs`);
  o guia não foi mudado. Sugestão: o orquestrador abre uma issue `bug` para conferir com o Docker
  e corrigir o guia (por exemplo, criar o banco antes e rodar o script sem o preâmbulo), fora do M01.
