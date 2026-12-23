# ADR 0002: Testes automatizados (ferramentas, banco de teste e casos compartilhados)

- **Status:** Aceito (pelo merge do PR de spec e design do M01, G2)
- **Data:** 2026-12-23
- **Decisor:** Daniel (aceito no G2 do M01, com o merge do PR de spec e design)
- **Origem:** [design do M01](../marcos/M01-testes-automatizados/design.md), D1 a D10

## Contexto

Até o M01 o projeto não tinha testes automatizados: o CI só compila, e o testador da fábrica
registra conferência manual (ADR 0001, Consequências). As regras cobertas pelo M01 estão em três
lugares: em SQL nos DAOs, nos controllers e em funções JavaScript do frontend (ver
`specs/marcos/M01-testes-automatizados/notas/analise-requisitos.md`).

O decisor escolheu o "caminho 1": testar cada regra onde ela está hoje e, num marco seguinte,
levar ao servidor as que estão só na tela (issues #41 e #43). Por isso os casos de teste precisam
sobreviver a essa mudança sem ser reescritos.

## Decisão

1. **Backend: xUnit.** Projeto `Backend/API.Testes` dentro de `Backend/ASMTasks-Backend.sln`.
   Asserções com o `Assert` do próprio xUnit (sem FluentAssertions, que passou a ter licença
   comercial na versão 8).
2. **Frontend: Vitest, em ambiente `node`.** Sem navegador e sem jsdom. Testes em
   `Frontend/testes/`, rodados por `npm test` (`vitest run`).
3. **Banco dos testes do backend: SQL Server real em container, pelo Testcontainers**, com a mesma
   imagem do `docker-compose.yml`. O banco é criado a partir do `Backend/Database/schema.sql` a cada
   execução. A variável `ASMTASKS_TESTES_SQL` permite usar um servidor que já está rodando: os
   testes criam nele um banco próprio, com nome de teste, e o apagam no fim; nunca usam o banco
   `ASMTasks`. Sem Docker e sem a variável, os testes do backend **falham** com uma mensagem que
   explica o pré-requisito; não são pulados.
4. **Isolamento:** os dados são zerados antes de cada caso (Respawn), e os testes que usam o banco
   rodam em série. Cada caso monta o próprio cadastro, inclusive etapas e setores. Nenhum teste
   depende de dado deixado por outro.
5. **O backend é testado pela API HTTP, em processo** (`WebApplicationFactory`), com token JWT
   gerado pelo teste com as mesmas claims do login. Os serviços em segundo plano ficam desligados
   nos testes.
6. **Regra do frontend fica em função pura**, sem React. O hook ou o componente só chama a
   função, e o teste chama a função. Extrair a função de um componente é refatoração sem mudança
   de comportamento, feita no PR que traz o teste.
7. **Casos compartilhados.** Toda regra de negócio é testada por **casos de dados em JSON** em
   `Testes/casos/<área>/<cenário>.json`, lidos pelos dois lados. Cada caso tem:
   - `cenario` e `regras` (ex.: `"M01-56"`, `["ETP-03"]`) e uma `descricao`;
   - `dado`: o cadastro e o histórico em termos do domínio, com chaves legíveis (`ana`,
     `elaboracao`, `t1`) no lugar de ids, e datas locais sem fuso, como a API devolve;
   - `quando`: uma ação (`mover`, `trocarResponsavel`, `iniciar`, `pausar`, `carregarKanban`,
     `arrastar`, `abrirDialogoMover`, `moverVarias`, `gerarComissao`…) e seus parâmetros;
   - `entao`: o resultado esperado, conferido **por subconjunto** (só o que o caso escreve é
     conferido). Duas exceções, conferidas **por igualdade**: o recorte do servidor no Relatório
     de Comissão (`gerarComissao`), porque uma tarefa ou um evento a mais muda o valor pago; e a
     `saida` dos Históricos (M01-103, M01-104), comparada com a saída guardada antes da extração.
     Emenda de 23/12, aprovada pelo Daniel (PR #54, ressalva do revisor).

   `Testes/casos/camadas.json` diz qual camada confere cada parte do `entao` de cada ação
   (`backend` ou `frontend`). Um teste de verificação falha se algum caso tem uma parte do `entao`
   sem camada ou uma ação que nenhum lado executa. Levar uma regra ao servidor (#41, #43) é trocar
   a camada no `camadas.json` e implementar a ação no lado do backend: os casos não mudam.
   Testes da infraestrutura dos testes (subir o banco, CI) ficam em código, fora dos casos.
8. **O que o servidor calcula e a tela usa** fica declarado no caso, em `entao.servidor` (por
   exemplo, as tarefas e os eventos que o relatório de histórico devolve, os tempos realizados, o
   último responsável pelo teste que o Kanban devolve). O backend confere essa parte contra a
   resposta real da API; o frontend a usa como entrada da função pura. Quando o caso não declara,
   vale o recorte implícito descrito no `Testes/casos/caso.schema.json` (para o relatório: todas as
   tarefas e eventos do `dado`, tempos zero), e o backend confere o implícito do mesmo jeito. Assim
   a entrada que o frontend testa é a que o servidor de fato devolve.
9. **Nome do teste:** `<regras> · <cenário> · <descrição>`, gerado a partir do caso. Exemplo:
   `ETP-03 · M01-56 · Caio não move a tarefa de Ana`. Teste sem regra (infraestrutura) começa pelo
   cenário: `M01-04 · a segunda execução dá o mesmo resultado`. Um teste de verificação confere o
   padrão em toda a suíte.
10. **CI:** os dois workflows existentes rodam os testes depois do build
    (`backend-ci.yml`: `dotnet test`; `frontend-ci.yml`: `npm test`), e os dois também disparam
    quando muda `Testes/**`. O campo `testes` do `.claude/fabrica.json` passa a ser:
    `dotnet test Backend/ASMTasks-Backend.sln`, `npm --prefix Frontend run build` e
    `npm --prefix Frontend test`.

## Consequências

- Docker em execução passa a ser pré-requisito para rodar os testes de banco do backend (trait
  `Categoria=Banco`), na máquina de quem desenvolve e na sessão do orquestrador. A sessão da
  nuvem (SDK do .NET 10, sem o runtime 9 e sem o daemon do Docker) roda os outros testes do
  backend com `DOTNET_ROLL_FORWARD=Major` e o filtro `Categoria!=Banco`, e os de banco valem pelo
  check de CI do PR (exceção registrada em `specs/processo.md`). Os projetos continuam em `net9.0`.
- O testador da fábrica escreve casos em `Testes/casos/` e a coluna Teste dos cenários aponta para
  eles (`backend · Testes/casos/kanban/M01-56.json`). A verificação manual fica para o que não
  tem teste automatizado.
- O `schema.sql` passa a ser executado em todo CI do backend: um script que não roda num banco
  vazio quebra o CI.
- Pequenas mudanças no código de produção, sem mudar comportamento: `public partial class Program`
  (para o `WebApplicationFactory`) e a extração de funções puras do frontend.
- Complementa o ADR 0001: a limitação "sem testes automatizados" daquele ADR deixa de valer para
  as regras cobertas.
