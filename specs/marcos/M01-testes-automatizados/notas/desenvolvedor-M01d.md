# Notas do desenvolvedor: M01d (Kanban, sugestão, seletor e mover várias)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador e o testador. Cenários: M01-70 a M01-84.

## Extrações (D6), para o orquestrador registrar no design

Nenhuma muda comportamento; o componente ou a página passa a chamar a função, e o executor chama a
mesma (injetável em `REGRAS_DO_FRONTEND`), sem cópia da regra.

Em `Frontend/src/app/projetos/kanban/utils/regrasMover.js` (de `DialogoMoverTarefa`):

- **`valorInicialDoSeletor(sugestoes)`** (ETP-06, ETP-16): o `useEffect` que escolhia o padrão
  ("Manter o sugerido" quando as sugestões diferem). Devolve `{ colaboradorId, mostrarTodosSetores,
  sugestoesIguais }`; o componente a chama num `useMemo` e o efeito só aplica o resultado, com as
  mesmas dependências (`open`, `sugestoes`).
- **`avisoSuporteVazio(etapaDestino, colaboradores)`** (ETP-07): "Nenhum colaborador ativo no setor
  Suporte." ou `null`. O texto "Etapa de teste: só colaboradores do setor Suporte." (tema da issue de
  texto pendente) **continua no componente**, sem mudança: o JSX mostra o aviso ou, sem ele, esse texto.
- Extrações a mais que o design não listava, para o executor não copiar regra (a lição do M01b):
  - `MANTER_SUGERIDO` (a constante saiu do componente);
  - `sugestoesDoDialogo(tarefas, etapaDestino, colaboradores)`: o `map` de `responsavelSugerido`;
  - `setorComumDasTarefas(tarefas)`: o setor das opções;
  - `opcoesDoSeletor({ etapaDestino, colaboradores, setorComum, mostrarTodosSetores, sugestoesIguais })`
    (ETP-07, ETP-08, ETP-16): só o Suporte no teste, o setor da tarefa nas outras e a opção "Manter o
    sugerido de cada tarefa"; reaproveita `montarOpcoesSuporte` e `montarOpcoesColaboradores`;
  - `responsaveisEscolhidos(sugestoes, colaboradorId)` (ETP-16): o que o `handleConfirmar` envia.

Em `Frontend/src/app/projetos/kanban/utils/opcoesResponsavel.js` (de `kanban/page.js`):

- **`colaboradoresAtivos(colaboradores)`** (ETP-07, "sem ninguém **ativo**"): o `useMemo`
  `colaboradoresAtivos` da página (filtro dos ativos e ordem por nome). O `GET api/colaboradores`
  devolve também os inativos, e é a página que os tira antes de passar ao quadro e ao diálogo; sem a
  extração, o M01-79 não pegaria a regra. Extração a mais que o design não listava.

Em `Frontend/src/app/projetos/kanban/utils/moverVarias.js` (novo, de `kanban/page.js handleMoverVarias`):

- **`moverEmSequencia(lista, moverUma, aoAvancar)`** (ETP-16): um pedido por tarefa, em ordem; a
  falha não interrompe. `aoAvancar(feitas, total)` é opcional e é o `setProgressoLote` da página
  (chamado depois de cada tarefa, como antes). Devolve `{ movidas, falhas: [{ item, erro }] }`.
- **`avisoFinalDeMoverVarias({ total, falhas, nomeDestino })`** (ETP-16): `{ tipo, texto }` com os
  mesmos três textos de antes; a página troca `tipo` por `toast.success`, `toast.error` ou
  `toast.warning` (este com `duration: 10000`, como antes).

`separarPorPermissao` não foi refeita (M01b).

## Premissas

1. **Duas ações novas** (`camadas.json`, `caso.schema.json`):
   - `abrirDialogoMover`: o `DialogoMoverTarefa` ao abrir com `quando.tarefas` para `quando.para`,
     com os colaboradores ativos. Partes do frontend: `sugeridos`, `seletor`
     (`{ responsavel, manterSugeridoDeCadaTarefa, mostrarTodosSetores, rotulo }`), `opcoes` (chaves dos
     colaboradores oferecidos, na ordem, sem "Sem responsável" e "Manter o sugerido") e `aviso`. Não
     passa pela permissão (é o `arrastar`), por isso não tem `por`.
   - `moverVarias`: o caminho inteiro do quadro: `separarPorPermissao` → diálogo → `responsaveisEscolhidos`
     → `moverEmSequencia` com um pedido falso → aviso final. Partes do frontend: `dialogo`
     (`{ tarefas, bloqueadas, seletor }`), `enviadas`, `movidas` e `aviso`; do backend: `tarefas` e
     `historicos` (os eventos que a ação gravou em cada tarefa).
2. **D8:** as duas ações têm `servidor` no backend. O recorte do Kanban (`RecorteDoKanbanAsync`)
   passou a trazer `ultimoResponsavelTeste` e `ultimoResponsavelElaboracao` (chaves de colaborador)
   de `GET api/projetos/kanban`; como a conferência é por subconjunto, os casos antigos não mudam. No
   frontend os dois campos são **obrigatórios** em `entao.servidor.tarefas.<chave>` para cada tarefa do
   caso (como o `elaboracaoJaIniciada` no M01c): o frontend não deduz do `dado` o que o servidor
   calcula. O histórico de cada caso está no `dado` para o backend calcular o mesmo valor.
3. **`moverVarias` no backend só envia os pedidos quando o caso tem parte do backend além do
   `servidor`** (só o M01-82). Nos outros (M01-81, M01-83), quem decide o que é enviado é o quadro
   (bloqueadas, "Manter o sugerido", recusa simulada), e o backend só confere o recorte lido antes. Os
   pedidos vão como `moverEmSequencia`: um `PUT .../etapa` por tarefa, em ordem, com
   `quando.responsavel` (ausente = o responsável atual de cada tarefa, como no `mover`).
   `quando.recusadas` com parte do backend é erro do caso.
4. **`moverVarias` no frontend** recusa o destino Atendimento (passa pela confirmação do quadro, que
   não tem cenário no M01d) e o caso de uma tarefa só sem bloqueada (o quadro usa o mover de uma,
   `handleConfirmarMover`).
5. **`verificarCaso` e `executarCaso` ficaram assíncronas** (o `moverEmSequencia` espera cada
   pedido). `Frontend/testes/casos.test.js` e `Frontend/testes/regraQuebrada.test.js` (infraestrutura
   do M01a, não testes do testador) passaram a usar `await`, sem mudar o que conferem.
6. **M01-75 (Atendimento):** no quadro, soltar na coluna Atendimento abre a confirmação "Mover para
   Atendimento?", que envia sem responsável (`QuadroKanban`), e não o `DialogoMoverTarefa`. O caso
   confere a sugestão do diálogo de mover (`responsavelSugerido`, ramo do Atendimento), que é o que o
   cenário descreve e dá o mesmo resultado; o `null` fixo da confirmação não é conferido.
7. **M01-77 e M01-80 citam a regra** (`ETP-06` e `ETP-07`), como o M01-87 (`ETP-09`).
8. **M01-82 cita `ETP-16, ETP-05`**, na ordem da spec. "Como se tivesse sido movida sozinha": cada
   tarefa tem exatamente o `A` (Beto) e o `E` (Aprovação, com o responsável de antes dela).
9. **M01-83:** a recusa é a mensagem "Tarefa não encontrada." (uma das que o `MoverEtapa` devolve), e
   as tarefas têm título ("Tarefa 1"…) para o aviso final ficar legível.

## Conferência por mutação

**Frontend (feita, e desfeita depois; a suíte voltou a 32 de 32):**

| Mutação | Casos que falharam |
|---|---|
| `responsavelSugerido`, teste sem conferir se é do Suporte | M01-72 |
| teste sugerindo o responsável atual no lugar do último do teste | M01-71 |
| sem o ramo da etapa de teste | M01-70, M01-71, M01-72, M01-80 |
| sem o ramo do Atendimento | M01-75 |
| elaboração sem abrir todos os setores | M01-74 |
| elaboração sem o último responsável pela elaboração | M01-73, M01-74, M01-84 |
| demais etapas sem o responsável atual | M01-76, M01-77, M01-81, M01-83 |
| `valorInicialDoSeletor` sempre na primeira sugestão | M01-81, M01-84 |
| `opcoesDoSeletor` sem o filtro do Suporte no teste | M01-71, M01-78, M01-79, M01-80 |
| `opcoesDoSeletor` sem a opção "Manter o sugerido" | M01-84 |
| `setorComumDasTarefas` sempre `null` | M01-73, M01-74 |
| `avisoSuporteVazio` sempre `null` | M01-79 |
| `responsaveisEscolhidos` ignorando "Manter o sugerido" | M01-81 |
| `separarPorPermissao` mandando as bloqueadas | M01-03, M01-59, M01-81 |
| `colaboradoresAtivos` com os inativos | M01-79 |
| `ehSetorSuporte` aceitando qualquer nome | M01-72, M01-78, M01-79, M01-80 |
| `moverEmSequencia` parando na primeira falha | M01-83 |
| aviso final sem dizer qual ficou | M01-83 |
| aviso final sempre de sucesso | M01-83 |

**Ressalva herdada do M01b (filtro "tarefa já na coluna de destino" em `separarPorPermissao`):
não coube.** Tirar o filtro (`const aMover = tarefas;`) não derruba nenhum caso (0 falhas, conferido).
Nenhum cenário do M01d tem, no "dado", uma tarefa que já está na coluna de destino (M01-81: as três
na Análise, arrastadas para a Elaboração), e acrescentar uma mudaria o "dado" do cenário. Para cobrir,
o analista precisaria de um cenário próprio (por exemplo, "Tarefas marcadas em colunas diferentes,
uma já na de destino → o diálogo não a traz", ETP-16).

**Backend (por leitura, sem Docker):** os 15 casos são `Categoria=Banco` e valem pelo check de CI do
PR. O `[Theory]` lista os 15 (`dotnet test --list-tests`). Conferi por leitura o
`ProjetosDAO.ObterTarefasKanbanAsync` (as duas subconsultas de último responsável), o
`TarefaSql.SaidasDeEtapa` e `EhEtapaElaboracao`, o `ProjetosController.ObterKanban` e `MoverEtapa`, e o
histórico do `dado` de cada caso contra o `LAG` das saídas:

| Regra quebrada | Caso que falha | Por quê |
|---|---|---|
| último do teste sem o filtro `EhEtapaTeste` | M01-73 | a última saída é a da Elaboração (Ana); esperado `null` |
| saídas sem o `LAG` (etapa de destino no lugar da deixada) | M01-71 | o `E` para a Aprovação grava Ana; esperado Beto |
| último da elaboração sem o filtro pelo nome | M01-71, M01-77 | sai Beto (M01-71) e Ana (M01-77, etapa "Programação"); esperados Ana e `null` |
| `EhEtapaElaboracao` nunca casando | M01-73, M01-74, M01-84 | esperado Ana (e Caio) |
| `MoverEtapa` gravando o `E` com o novo responsável | M01-82 | esperados Ana e Caio no `E` |
| `MoverEtapa` sem o `A` ou sem o `E` | M01-82 | dois eventos por tarefa |

Não é pego: o `ORDER BY ... DESC` das duas subconsultas trocado por `ASC` (nenhum caso tem duas saídas
da mesma etapa).

## Observações para o testador e o revisor (sem mudar regra)

- **M01-77 no frontend:** o servidor já devolve o último responsável pela elaboração vazio quando a
  etapa não tem "elabora" no nome; por isso trocar o `ehEtapaElaboracao` do `responsavelSugerido` por
  "qualquer nome" não muda o resultado do caso. A dependência do nome é conferida pelo backend
  (`servidor.ultimoResponsavelElaboracao: null`).
- **Responsável atual de outro setor:** nas "demais etapas" o diálogo sugere o responsável atual, mas a
  lista abre só no setor da tarefa; se ele for de outro setor, a opção não aparece (o `rotulo` sai
  `null`). Nenhum cenário trata disso; não mudei nada.
- Os 15 casos de backend não rodaram nesta sessão (sem Docker).
