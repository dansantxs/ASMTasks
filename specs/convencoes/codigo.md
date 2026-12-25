# Convenções de código

## Geral

- Texto de interface, comentários e mensagens de erro em português.
- Regra de negócio implementada cita o ID da regra num comentário (`// COM-10: ...`). Quando
  houver testes, o ID vai também no nome do teste.
- Antes de mexer numa regra, ler a spec de domínio da área (`specs/dominio/`). Se o código
  divergir dela, apontar a divergência em vez de corrigir em silêncio para um dos lados.
- Etapa e setor reconhecidos pelo nome são frágeis: não crie dependência nova de nome. Se for
  inevitável, registre em "Dependências do cadastro" da spec de domínio.

## Backend (`Backend/API`)

- ASP.NET (.NET 9), sem ORM: Controller → DAO em `DB/DAOs` (ADO.NET, SQL sempre parametrizado)
  → DTO em `DTOs`. Modelos e validação de cadastro em `Models`.
- Erro inesperado responde por `RespostaDeErro.Inesperado`, com a ação em português.
- Regra de negócio em função pura em `Regras/`, sem banco nem HTTP; o DAO lê e grava, o controller
  junta ([ADR 0003](../adr/0003-regras-no-servidor.md)). Vale para regra nova ou alterada; a que já
  está num controller ou em SQL muda de lugar quando um marco mexe nela. O que pode ficar na tela está
  no item 3 do ADR.
- Permissão conferida antes das outras regras (responsável ou administrador), com 403 e mensagem que
  explica. Dado que a regra não aceita: 400, com `{ erro }`.
- Mudança de banco: script de migração em `Backend/Database` e `schema.sql` atualizado no mesmo PR.

## Frontend (`Frontend/src`)

- Next.js (App Router). Cada tela em `app/<tela>/`, com as chamadas à API em `app/<tela>/api/`.
- Dados do servidor com React Query (`useQuery`/`useMutation`), chaves de query nomeadas pela tela.
- Nome do cliente sempre pelos utilitários de `utils/nomeCliente.js`, conforme a configuração.
- Componentes de formulário em `components/ui/form/` (por exemplo, `combobox`).
- Preferência guardada no navegador (`localStorage`) sempre com valor padrão quando não existir.
- **Ação em lote** (várias tarefas marcadas de uma vez): a tela chama o endpoint de uma tarefa
  só, uma vez por tarefa e em sequência (`moverEmSequencia`, `kanban/utils/moverVarias.js`), sem
  endpoint de lote. Cada tarefa passa pelas mesmas regras e pelo mesmo histórico de quando é
  alterada sozinha, uma recusa não interrompe as outras, e o aviso final diz quais ficaram, com a
  mensagem do servidor. Quem confere cada tarefa é o servidor (`RegrasDeMover.cs`); o que fica de fora
  antes de enviar (riscado, com o motivo) só antecipa a recusa dele (ADR 0003, item 3) e, como o aviso
  final, é função pura ao lado (`moverVarias.js`, ETP-16; `trocarVarias.js`, ETP-19). Origem: [design do M02](../marcos/M02-kanban-diretor/design.md), D2.

## Testes

Decisão: [ADR 0002](../adr/0002-testes-automatizados.md). Como rodar: `specs/processo.md`, seção Testes.

- **Onde ficam:** casos das regras em `Testes/casos/<área>/<cenário>.json` (um arquivo por
  cenário); backend em `Backend/API.Testes/` (xUnit, infraestrutura em `Infra/`); frontend em
  `Frontend/testes/` (Vitest, ambiente `node`, fora de `src/`).
- **Regra de negócio se testa por caso**, não por teste escrito à mão: o caso traz `cenario`,
  `regras`, `descricao`, `dado` (chaves legíveis; o `Testes/casos/cadastro-padrao.json` vale antes
  dele), `quando` (a ação) e `entao`, conferido por subconjunto. Formato em
  `Testes/casos/caso.schema.json`. Cada parte do `entao` tem a camada que a confere em
  `Testes/casos/camadas.json` (a lista das duas, `["backend", "frontend"]`, enquanto a regra está nos
  dois lados; ADR 0003, item 6); ação nova entra lá e no executor da camada
  (`Backend/API.Testes/Infra/ExecutorDoBackend.cs` ou `Frontend/testes/casos/executor.js`).
  Ação com a parte `servidor` no backend (ADR 0002, item 8) roda também no backend, que confere
  o recorte da API (o declarado no caso ou, sem ele, o implícito), mesmo quando as outras partes
  são do frontend.
  Três exceções ao subconjunto: o recorte do Relatório de Comissão (`gerarComissao`) é conferido
  por igualdade, com os padrões de `caso.schema.json`, porque uma tarefa a mais muda o relatório;
  a `saida` dos Históricos (M01-103, M01-104) é comparada no backend, por igualdade, com a saída guardada de
  quando a tela montava os itens (origem em `Frontend/testes/referencias/`), que não se regera; e as `exportacoes` da
  Comissão (M03-05), com as linhas guardadas do cálculo antigo da tela, que também não se regeram.
- **Variações do mesmo resultado:** quando o cenário pede o mesmo relatório com outra opção da
  tela (ordem, nome do cliente, tipo do Resumo), o caso usa `quando.variacoes` e confere cada
  resultado na parte `variacoes`, num arquivo só. Trocar o período numa variação é recusado, porque
  ele muda o que o servidor devolve; aí é outro caso. O filtro de Cliente do Kanban (`filtrarQuadro`)
  segue o mesmo formato, só com a troca de `exibicaoNomeCliente` (M02-65). O `abrirKanban` usa
  `variacoes` para o valor que o navegador guardou (`painelGuardado`, M02-01).
- **Nome do teste:** `<regras> · <cenário> · <descrição>` (ex.: `ETP-03 · M01-56 · Caio não move a
  tarefa de Ana`), gerado do caso. Teste de infraestrutura, escrito em código, começa pelo
  cenário (`M01-04 · ...`): no backend, no `DisplayName` do `[Fact]`; no frontend, no `it`
  (aspas, crase ou `it.each`; nome calculado só pelo caso). Um teste de verificação de cada lado
  confere o padrão.
- **Regra do frontend em função pura**, sem React, chamada pelo hook ou componente; o executor
  chama a função. A extração vai no PR do teste e não muda comportamento.
- **Regra de `Backend/API/Regras/` também sem banco:** o mesmo caso roda direto na função pura
  (`RegrasDeMoverTestes.cs`, `RelatorioDeComissaoTestes.cs`, `RankingDeTarefasTestes.cs`, `ItensDosHistoricosTestes.cs`), para dar resposta onde não há Docker. O teste que vale para o cenário
  continua sendo o da API (ADR 0003, item 6).
- **Regra copiada na tela para antecipar a recusa:** todo caso do quadro com tarefa riscada ou barrada
  vira também um pedido direto ao servidor, que tem de recusar (`Infra/BarradasNoQuadro.cs`, M03-54). O
  caso novo entra sozinho.
- **Regra que depende do dia:** o controller lê `IRelogio` e passa o dia à regra; o caso o fixa em
  `quando.hoje` (`Infra/RelogioDeTeste.cs`, M03-02).
- **Quadro desatualizado:** `quando.antes` traz o que outra pessoa fez depois da leitura do quadro, e
  `entao.servidor.recusas`, as mensagens do servidor, que o backend confere e o frontend usa no aviso
  final (M03-55, M03-56).
- **Backend pela API HTTP** (`WebApplicationFactory`, token de `Infra/TokenDeTeste.cs`), com o
  cadastro gravado pelo `Infra/MontadorDeCadastro.cs` (ADO.NET, SQL parametrizado). Teste que usa
  o SQL Server herda de `TesteDeBanco`, leva `[Collection(ColecaoDoBanco.Nome)]` e
  `[Trait("Categoria", "Banco")]`, e não depende de dado de outro teste (os dados são zerados
  antes de cada um).

## Build e testes

Antes do PR (é o que o CI roda; o `dotnet test` também compila a solução):

```bash
dotnet test Backend/ASMTasks-Backend.sln
```

```bash
npm --prefix Frontend run build
```

```bash
npm --prefix Frontend test
```
