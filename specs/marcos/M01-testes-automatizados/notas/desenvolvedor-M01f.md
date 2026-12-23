# Notas do desenvolvedor: M01f (Comissão, montagem de cada item e crédito)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador, o testador e o revisor. Cenários: M01-22 a M01-42. Entregues 20 casos, de M01-22 a
M01-42, sem o M01-38, que precisa de decisão (seção "Divergência").

## Extrações (D6), para o orquestrador registrar no design

Nenhuma muda comportamento, e nenhum valor da Comissão muda.

- **`temposDoItem(grupo)`** em `Frontend/src/app/relatorios/comissao/regrasComissao.js` (COM-09): o
  corpo de `buildTemposGrupo` de `comissao/page.js`, que é a linha "Execução: … · Teste: …" abaixo do
  cabeçalho do item, no PDF e na planilha. A página continua conferindo se a coluna "Tempos" está
  ligada e chama a função. Sem ela, "o previsto … não aparece no item" (M01-27) e "não tem tempo"
  (M01-30) ficariam sem teste, porque só os minutos seriam conferidos. `formatarTempoComPrevisto`
  continua em `useItensAgrupados.js`, e a página deixou de importá-la (só a função nova a usa).
- `specs/dominio/comissao.md`, "Onde está no código", cita a função nova.

## Mudanças nos executores e no formato

1. **Parte `itens.<chave>.tempos`** (frontend): o texto de `temposDoItem`, ou null. Documentada em
   `caso.schema.json` (`entao.$comment`, `gerarComissao`). Nenhuma ação nova, nenhuma camada nova.
2. **Ordem dos atribuídos no montador do frontend** (`montadorDoRelatorio.js`): `colaboradoresIds`
   sai em ordem de id, como `GET api/atendimentos` devolve (`ObterColaboradoresIdsAsync`, `ORDER BY
   ColaboradorId`). Antes saía na ordem do `dado`, e o frontend recebia uma entrada que o servidor não
   devolve (D8). Nenhum caso anterior tinha mais de um atribuído, então nada mudou neles (os 53 testes
   do frontend passaram iguais, inclusive a igualdade completa do M01-104).
3. O executor do backend não mudou: os 20 casos usam o `gerarComissao` do M01e, e o backend confere o
   recorte (declarado ou implícito) por igualdade.

## Premissas

1. **Histórico como o sistema grava (ETP-05).** Mover com troca de responsável grava `A` (o novo) e
   `E` (com o de antes) no mesmo instante; mover mantendo o responsável grava só o `E`; mover com o
   cronômetro aberto grava `F`, `A` e `E`. Os casos seguem isso.
2. **Tempos realizados (COM-09).** Todo caso com `I` declara em `entao.servidor` os minutos e o
   `elaboracaoIniciadaDesde`, calculados à mão pela consulta de `ProjetosDAO.ObterRelatorioHistoricoAsync`
   (do `I` até o próximo `I`, `P`, `F` ou `E`; teste é a parte disso dentro de uma passagem pela etapa
   com a flag de teste). O backend confere contra a API.
   - M01-24 e M01-35: 360 (I 04/11 10:00 a F 16:00); M01-25: 120 + 240; M01-27: 90; M01-28: 120 (outubro)
     + 60 (novembro); M01-29: 120 + 60 de execução e 60 de teste.
   - **`GETDATE()`:** nenhum caso tem passagem pela etapa de teste ainda aberta com cronômetro. Em
     M01-29 a passagem pela Aprovação termina com a ida ao Concluído, e o `I` da Aprovação fecha com um
     `P`. Nenhum caso muda de resultado com a data em que roda.
   - O `I` que fecha no mesmo instante em que a tarefa entra na Aprovação (M01-24, M01-29) não conta como
     teste: a consulta exige `ex.Fim > te.Inicio`.
3. **M01-35, a etapa renomeada.** O histórico grava o nome da etapa no evento (`EtapaNome`), e é por
   ele que a tela reconhece a elaboração. O caso representa a tarefa que passou pela etapa **depois**
   da renomeação (o montador grava o nome do cadastro). Uma tarefa que passou pela "Elaboração" antes
   de a etapa ser renomeada continuaria creditada pela elaboração, porque o evento guarda o nome antigo.
   Sem etapa com "elabora" ou "desenvolv" no nome, a linha deduzida leva o nome genérico "Elaboração" e
   fica no começo do fluxo (ordem 0, depois do "Atendimento"), ainda antes da final, como COM-11 pede.
   O caso confere essa posição.
4. **Dados a mais para o caso discriminar.** Cada um só acrescenta o que o cenário deixa em aberto:
   - M01-36: o atendimento está atribuído a Caio, para quem concluiu (Bia) valer antes do atribuído.
   - M01-37: atribuído a Caio, para o evento (Beto) valer antes do atribuído.
   - M01-27: 1h30 de cronômetro, para a linha de tempos aparecer e mostrar que o previsto zero não entra
     nela. Sem cronômetro a linha some inteira e o caso não distinguiria nada.
   - M01-41: duas tarefas, uma testada por Beto e outra por Bia, para as seções saírem por aprovador.
5. **IDs nos casos de "Dependências do cadastro"**: M01-35 leva `COM-11, COM-08` (o cenário cita a
   COM-11, e a linha "Reservado" que some é da COM-08); M01-42 leva `COM-14` (o aprovador), como os
   casos de renomeação do Kanban (M01-77, M01-80, M01-87) levam a regra que exercitam.
6. **M01-39 sem minutos no Resumo:** a tarefa não tem cronômetro. O caso confere só a contagem
   (`total`), que é o que o cenário pede.

## Conferência por mutação

**Frontend** (script que aplica cada mutação, roda a suíte inteira e restaura o arquivo; no fim a
suíte voltou a 73 de 73 e `git diff` mostrou só as mudanças deste PR):

| Mutação | Casos que falharam |
|---|---|
| COM-06: sem reduzir a etapa repetida | M01-22, M01-32 |
| COM-06: a primeira passagem no lugar da última | M01-22, M01-31, M01-32, M01-40 |
| COM-07: sem a linha "Atendimento" | M01-23 e mais 13 |
| COM-07: lançamento com o colaborador do evento | M01-22, M01-24, M01-33 e mais 8 |
| COM-07: lançamento com a data do primeiro evento | M01-23 e mais 11 |
| COM-08: sem a linha "Reservado" | M01-24, M01-25 |
| COM-08: reinício conta como novo início | M01-25 |
| COM-08: elaboração conta da entrada, não do início | M01-24, M01-25 |
| COM-09: hora vale 1 minuto no previsto | M01-26 |
| COM-09: previsto de teste ignorado | M01-26 |
| COM-09: sem o realizado de execução | M01-27, M01-28, M01-29 |
| COM-09: sem o realizado de teste | M01-29 |
| COM-09: atendimento com previsto | M01-30 |
| COM-09: previsto zero aparece na linha de tempos | M01-27, M01-28, M01-29 |
| COM-09: linha de tempos só com o previsto | M01-27, M01-28, M01-29 |
| COM-10: passagem sem responsável vira linha | M01-14, M01-19, M01-32 |
| COM-11: sem o passo 1 (passagem que não é a final) | M01-33, M01-35 |
| COM-11: sem o passo 2 (a final) | M01-34 |
| COM-11: passo 1 pela passagem mais antiga | M01-35 |
| COM-11: sem a linha deduzida | M01-33, M01-34, M01-35 |
| COM-11: observação sem o nome da etapa | M01-33, M01-34, M01-35 |
| COM-11: linha deduzida depois da final | M01-33, M01-34, M01-35 |
| COM-12: atribuído antes de quem concluiu | M01-36, M01-37 |
| COM-12: sem o evento de conclusão | M01-37 |
| COM-13: testar conta como elaborar | M01-39 e mais 8 |
| COM-13: Resumo por elaboração conta também o aprovador | M01-39 |
| COM-13: lançar dá crédito | M01-39 e mais 10 |
| COM-14: etapa de teste reconhecida pelo nome | M01-42 |
| COM-15: Aprovação creditando quem elaborou | M01-20, M01-40, M01-41, M01-42 |
| COM-15: Aprovação com atendimentos (tipo e crédito) | M01-41 |
| Dependências: "Programação" reconhecida como elaboração | M01-35 |
| Dependências: "Programação" reconhecida no "Reservado" (`situacaoTarefa.js`) | M01-35, M01-87 |

**Não é pego** (cada um é equivalente ao código de hoje, com os dados que o sistema produz):

- **COM-10 e COM-14, a primeira passagem no lugar da última** (`etapaDev` e `etapaAprovacao` sem o
  `reverse`): a COM-06 já deixa uma linha por etapa, então só sobra uma elaboração e uma aprovação. A
  diferença apareceria só com duas etapas diferentes reconhecidas como elaboração (ou com a flag de
  teste), que nenhum cenário traz. A mutação da COM-06 que guarda a primeira passagem é pega.
- **COM-10, elaboração sem exigir responsável:** a passagem sem responsável já não vira linha
  (`fecharEtapa`). A regra está nas duas camadas, e tirar a primeira é pego (M01-32).
- **COM-12, sem quem concluiu (só o evento):** o sistema grava o mesmo colaborador no
  `ConcluidoPorColaboradorId` e no evento `C` (`AtualizarComoRealizadoAsync` e a varredura de
  vencidos). Os dois só divergem quando o atendimento é reaberto e concluído de novo por outra pessoa
  depois do período, que não é o dado de M01-36.
- **COM-15, Aprovação com atendimentos só pelo tipo:** o atendimento não tem aprovador e sai pela COM-05.
  Tirar as duas é pego (M01-41).

**Backend (por leitura, sem Docker).** Os 20 casos são `Categoria=Banco` e valem pelo check de CI do
PR. Aparecem no `[Theory]` da Comissão (`dotnet test --list-tests`, 98 testes com "M01-").

| Regra quebrada no servidor | Caso que falha | Por quê |
|---|---|---|
| tempos só com os eventos do período | M01-28 | vêm 60 minutos, declarados 180 |
| minutos de teste sem a flag de teste | M01-24, M01-25, M01-27, M01-28, M01-29, M01-35 | o teste viria igual à execução |
| `ElaboracaoJaIniciadaNoEvento` sempre 0 | M01-24, M01-25, M01-27, M01-28, M01-29, M01-35 | `elaboracaoIniciadaDesde` esperado 2, vem null |
| `hi.Id <= h.Id` trocado por `<` | os mesmos | o próprio `I` deixa de contar: vem 3 |

Não é pego no servidor: a etapa de teste reconhecida pelo nome nos minutos de teste (o M01-42 não tem
cronômetro; o cenário fala só do aprovador).

## Divergência (precisa do Daniel; nada foi corrigido)

**M01-38 não pode ser testado como está escrito (COM-12, item 3).**

- O cenário pede um atendimento "sem registro de quem concluiu **nem de quem disparou a conclusão**".
  `AtendimentoHistoricoStatus.ColaboradorId` é NOT NULL, e `historico-acoes` faz INNER JOIN com
  `Colaborador`: o servidor nunca devolve um evento de conclusão sem colaborador. Na tela,
  `concluidoPorId = atendimento.concluidoPorColaboradorId ?? evento.colaboradorId`. Por isso o
  terceiro passo (o primeiro atribuído) só é usado com uma entrada que o servidor não produz.
- O "primeiro atribuído" é o de menor id, não o primeiro a ser atribuído. `AtendimentoColaborador`
  (chave `AtendimentoId, ColaboradorId`) não guarda a ordem, e `ObterColaboradoresIdsAsync` ordena por
  `ColaboradorId`. No cadastro padrão, Ana tem id menor que Caio. "Atribuído a Caio e depois a Ana" daria
  Ana, e não Caio, mesmo se o passo fosse alcançável.
- Por que o caso não entrou só no frontend: precisaria de um evento sem colaborador e da ordem do
  `dado` no lugar da do servidor, as duas coisas contra a D8 (a entrada do frontend é a que o servidor
  devolve). Com a ordem do servidor, o "então" (Caio) falharia.
- Registrado em "Perguntas em aberto" de `specs/dominio/comissao.md`.
- Propostas:
  - **(a) Recomendada:** tirar o M01-38 do marco e manter a pergunta aberta em `comissao.md`. O
    terceiro passo vira assunto de um `bug` ou de uma `melhoria`: tirar o passo da regra, ou passar
    a guardar a ordem de atribuição. A Comissão não muda.
  - **(b)** Reescrever o M01-38 para o que o sistema produz, por exemplo: "Atendimento Realizado sem
    registro de quem concluiu, atribuído a Caio e a Ana, com a conclusão disparada por Beto. Então o
    desenvolvedor é Beto, e os atribuídos não contam (COM-12)". O M01-37 já cobre quase isso, porque
    tem Caio atribuído.
  - **(c)** Testar só o frontend com uma entrada feita à mão (evento sem colaborador, ordem do `dado`).
    Não recomendada: fere a D8, e o caso passaria a testar algo que o servidor não produz.

## Observações para o M01g

- A parte `itens` já tem `tempos`, e o executor aceita `tipo`, `colaborador`, `ordem`, `direcao`,
  `totalizarPor` e `exibicaoNomeCliente` (M01e). O M01-50 (nome do cliente) usa `exibicaoNomeCliente` e
  os clientes do `dado` (`nome` e `nomeFantasia`). A ordem por cliente usa o `clienteNome` do grupo, que
  vem de `resolverNomeCliente` (tarefa) ou `resolverNomeClienteCadastro` (atendimento).
- M01-53 e M01-54 (horas do Resumo): os minutos de execução e de teste vêm de `entao.servidor`, calculados
  como na seção "Premissas", item 2. A duração agendada do atendimento é calculada na tela (`inicio` e
  `fim` do `dado`), sem recorte. Cuidado: `GET api/atendimentos` conclui sozinho o atendimento `A` com
  `fim` já passado e sem histórico (ver `caso.schema.json`).
- M01-51 pede "cada número é o mesmo da visão Detalhada": dá para conferir `secoes` e `resumo` no
  mesmo caso.
- Com mais de um colaborador atribuído, o frontend agora recebe os ids em ordem crescente, como o
  servidor devolve.

## Atualização do orquestrador (23/12)

- **M01-38:** saiu do marco por decisão do Daniel (P7, issue #58).
- **Reforços do testador:**
  - M01-31: duas etapas de elaboração. Pega o COM-10 quando a primeira passagem é usada no lugar da última.
  - M01-24 e M01-25: troca de responsável e volta do teste depois do início (COM-08).
  - M01-42: cronômetro na etapa de teste renomeada, que confere a soma de minutos de teste no servidor pelo nome.
  - Os trechos "não é pego" sobre COM-10 e sobre o servidor ficaram superados.
- **Lacuna que fica:** COM-14, primeira ou última passagem de teste. Não fecha porque `EtapasDAO` só permite uma etapa de teste.
