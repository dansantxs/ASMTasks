# Notas do arquiteto: M01 (etapa 3)

Data: 23/12/2026. Leitura do código, dos workflows, do `schema.sql` e do ambiente da sessão.

## Ambiente desta sessão

- Tem Node 22 e o cliente do Docker, mas **não** o daemon do Docker (`/var/run/docker.sock`
  ausente) nem o SDK do .NET (`dotnet` não existe). Nesta sessão nem o `dotnet build` de hoje roda.
  O design trata isso como risco (sessão sem Docker depende do CI para o backend).
- Atualização (devolução do `/fabrica:plano`): o setup da nuvem passou a instalar o SDK do .NET 10
  (só o runtime 10). Conferido com um projeto xUnit `net9.0` de rascunho: `dotnet test` aborta
  sem o runtime 9 e passa com `DOTNET_ROLL_FORWARD=Major`.

## `schema.sql`

- Está em UTF-16 e começa com `CREATE DATABASE [ASMTasks]` com `FILENAME = N'C:\Program Files\...\MSSQL17...'`
  e `COMPATIBILITY_LEVEL = 170` (SQL Server 2025). A imagem do `docker-compose.yml` é a
  `mssql/server:2022-latest` (Linux, nível máximo 160). Por isso os testes descartam o preâmbulo e
  criam o banco eles mesmos (design, decisões de implementação); o arquivo não muda.
- A conferir no M01a: a "Alternativa sem backup" do `GUIA-POWERSHELL.md` (seção 5) roda esse
  mesmo arquivo no container Linux. Pelo preâmbulo, o `CREATE DATABASE` deve falhar ali, e as
  tabelas iriam para o `master`. Não deu para confirmar sem Docker. Se confirmar, vira issue
  `bug` (fora do M01); não corrigir em silêncio.

## Pontos do código que o design usa

- `Program.cs` lê `StringConexao` e `Jwt:Key` no topo e falha sem eles; o `DBContext` lê
  `STRING_CONEXAO`, que o `Program.cs` define. Dois `IHostedService` sobem com a API.
- Claims do token (`AuthController`): `colaboradorId`, `ehAdministrador` e o id do usuário.
- `useItensAgrupados` lê do servidor, além dos eventos, `minutosElaboracao`, `minutosTeste` e
  `elaboracaoJaIniciadaNoEvento`: é o que o `entao.servidor` do relatório precisa declarar (D8).
- A sugestão de ETP-06 usa `ultimoResponsavelTesteId` e `ultimoResponsavelElaboracaoId`, que
  vêm do SQL do Kanban (`TarefaKanbanResponse`), e não só de `regrasMover.js`.
- A volta para o Atendimento (ETP-04) envia etapa e responsável nulos direto no JSX do
  `QuadroKanban` (sem função a extrair); o M01-62 testa o resultado no servidor com esse pedido.
