# Etapas e fluxo do Kanban

- **Prefixo das regras:** `ETP`
- **Telas:** Projetos › Kanban; Cadastros › Etapas
- **Última revisão:** 2026-10-30, versão 1.13.0

## Propósito

Como uma tarefa anda pelo fluxo: as colunas, quem pode movê-la, quem fica responsável em cada
etapa e o que fica gravado no histórico. O histórico gravado aqui é a matéria-prima dos
relatórios de histórico e de comissão.

## Glossário

| Termo | Significado |
|---|---|
| **Atendimento** | Primeira coluna do Kanban. **Não** é uma etapa cadastrada: é a tarefa sem etapa. |
| **Etapa final** | A etapa marcada com "Etapa Final". Chegar nela conclui a tarefa. |
| **Etapa de teste** | A etapa marcada com "Etapa de Teste". |
| **Etapa de elaboração** | A etapa cujo **nome** contém "elabora" ou "desenvolv". Não há flag no cadastro (ver [mudança proposta](../mudancas/2026-10-30-flag-etapa-elaboracao/spec.md)). |
| **Setor Suporte** | O setor cujo **nome** contém "suporte". |
| **Reservado** | Faixa dentro da etapa de elaboração (ETP-09). Não é etapa nem coluna. |

### Eventos do histórico da tarefa

| Tipo | Quando é gravado | Colaborador gravado |
|---|---|---|
| `E` | Mudança de etapa | O responsável **de antes** da mudança, ou seja, quem fez a etapa que está sendo deixada |
| `A` | Troca de responsável | O novo responsável |
| `I` | Início (cronômetro aberto) | O responsável da tarefa no momento, mesmo quando um administrador inicia por ele |
| `P` | Pausa | O responsável da tarefa no momento, mesmo quando um administrador pausa por ele (o `P` da troca de responsável segue ETP-05 e ETP-17) |
| `F` | Fim da elaboração por mudança de etapa com cronômetro aberto | — |

### Como o histórico é mostrado

No detalhe da tarefa, os eventos não aparecem um por linha: os gravados no mesmo instante pela
mesma pessoa (`F`, `P` de troca, `A` e `E`, ver ETP-05) formam **uma ação**, mostrada como frase
("Fulano moveu de Elaboração para Aprovação e passou para Beltrano"). A etapa de origem é
reconstruída percorrendo os `E` em ordem. `I` e `P` avulsos viram "começou a trabalhar" e "pausou
o trabalho". Detalhes e exemplos em
[linha-do-tempo-legivel](../mudancas/2026-11-03-linha-do-tempo-legivel/spec.md).

## Regras

### Cadastro de etapas

- **ETP-01. Ordem.** As etapas têm uma ordem, que define as colunas do Kanban depois de
  Atendimento. O nome é único.
- **ETP-02. Uma final e uma de teste.** Só pode haver uma etapa final e uma de teste. Marcar
  outra etapa desmarca a anterior.

### Mover a tarefa

- **ETP-03. Quem pode mover.** Se a tarefa tem responsável, só ele ou um administrador pode
  movê-la. Tarefa sem responsável pode ser movida por qualquer pessoa.
- **ETP-04. Voltar para Atendimento** remove o responsável, e o sistema pede confirmação antes.
- **ETP-15. Atendimento é do administrador.** Só um administrador tira uma tarefa do Atendimento
  ou a devolve para lá. Para os demais, os cartões da coluna Atendimento não podem ser arrastados.
- **ETP-16. Mover várias de uma vez.** Tarefas marcadas (Ctrl+clique ou a caixinha do cartão) vão
  juntas ao arrastar uma delas, com um diálogo só. Cada uma é movida como se fosse sozinha, uma
  depois da outra, e segue ETP-03 a ETP-07 e ETP-13. As que a pessoa não pode mover aparecem
  riscadas, com o motivo, e não são enviadas; se uma falhar no servidor, as outras seguem e o
  aviso final diz quais ficaram. Quando a sugestão de responsável (ETP-06) não é a mesma para
  todas, o padrão é "Manter o sugerido de cada tarefa".
- **ETP-05. O que é gravado ao mover.** Nesta ordem:
  1. se o cronômetro estava aberto e a etapa mudou, um `F` encerra a elaboração;
  2. se o responsável mudou, um `A` com o novo responsável (e, se o cronômetro estava aberto e
     a etapa **não** mudou, antes dele um `P` com a observação "Troca de colaborador");
  3. se a etapa mudou, um `E` com o responsável de antes.
- **ETP-06. Responsável sugerido ao mover.** O diálogo de mover já abre com:
  - **teste:** quem fez o teste da última vez, se ainda for do setor Suporte; senão, ninguém;
  - **elaboração:** quem desenvolveu na última passagem por ela; se essa pessoa for de outro
    setor, a lista abre mostrando todos os setores para ela aparecer selecionada;
  - **Atendimento:** ninguém (ETP-04);
  - **demais etapas:** o responsável atual.
- **ETP-07. Teste só com o Suporte.** Na etapa de teste, o seletor de responsável oferece apenas
  os colaboradores do setor Suporte. Sem ninguém ativo no setor, o diálogo avisa.
- **ETP-17. Trocar o responsável sem mover.** Fora do diálogo de mover, a troca de responsável
  segue a mesma permissão de ETP-03 (com responsável, só ele ou um administrador). Trocar para o
  mesmo responsável não grava nada. Com o cronômetro aberto, a troca o fecha e grava um `P` com a
  observação "Troca de colaborador" antes do `A` com o novo responsável. *Registrada no M01, a
  partir do código, para poder ser testada; não muda o comportamento.*
- **ETP-08. Responsáveis por setor.** Nas outras etapas, o seletor mostra os colaboradores do
  setor da tarefa, com a opção de mostrar todos os setores.

### Situação da tarefa

- **ETP-09. Reservado.** A tarefa está "Reservada" quando está na etapa de elaboração e **nunca**
  foi iniciada (não há nenhum `I` no histórico dela). Se voltar do teste para a elaboração, ela
  não volta a ser reservada, porque já foi elaborada. *Por quê:* separa o que alguém vai fazer
  do que já está sendo feito, como o status "Reservado" do sistema antigo.
- **ETP-10. Status.** "Em andamento" com o cronômetro aberto; "Pausada" se houve pausa depois da
  última mudança de etapa; senão, "Ociosa".
- **ETP-11. Iniciar.** Só é possível iniciar uma tarefa que está numa etapa (não em Atendimento),
  tem responsável e não está em andamento. Só o responsável ou um administrador pode iniciar. O
  início é permitido em qualquer etapa, e o evento `I` grava a etapa em que aconteceu.
- **ETP-14. Uma tarefa em andamento por pessoa.** O responsável não pode iniciar uma tarefa se
  já tiver outra em andamento: o sistema pede que ele pause a outra antes.
- **ETP-12. Pausar.** Só é possível pausar uma tarefa em andamento, e só o responsável ou um
  administrador pode fazê-lo.

### Projeto

- **ETP-13. Conclusão automática.** O projeto fica concluído quando todas as tarefas dele estão
  na etapa final, e volta a ficar em aberto se alguma sair dela. A conclusão é registrada no
  histórico do projeto.

## Dependências do cadastro

| Depende de | Como é reconhecido | Se mudar |
|---|---|---|
| Etapa final | flag | Seguro contra renomeação. |
| Etapa de teste | flag | Seguro contra renomeação. |
| Etapa de elaboração | nome contém "elabora" ou "desenvolv" | A faixa Reservado some, a sugestão de ETP-06 deixa de funcionar, o crédito da comissão muda e a divisão Reservado / Em elaboração do resumo do Kanban (ETP-18 do M02) some. Nenhum erro aparece. |
| Setor Suporte | nome contém "suporte" | O seletor da etapa de teste fica vazio. |

## Problemas conhecidos

- **Início fora da elaboração esconde o Reservado.** Hoje, um início em qualquer etapa conta para
  ETP-09, e uma tarefa iniciada na análise nunca aparece como Reservada. Daniel confirmou em
  2026-10-30 que isso não é o desejado. Correção em
  [reservado-so-inicio-na-elaboracao](../mudancas/2026-10-30-reservado-so-inicio-na-elaboracao/spec.md).

## Perguntas em aberto

- **ETP-15, ETP-04 e ETP-07 só no frontend.** O servidor confere só ETP-03 ao mover: pela API, um
  não administrador tira do Atendimento uma tarefa sem responsável ou devolve para lá uma dele, e
  o servidor não força "sem responsável" ao voltar para o Atendimento nem "só Suporte" no teste.
  Levantado no M01 (decisão P2 da [spec](../marcos/M01-testes-automatizados/spec.md)); correção na
  issue #41.
- **`P` da troca de responsável (ETP-17).** Sai sem colaborador e sem etapa, enquanto o `P` da
  troca pelo diálogo de mover (ETP-05) sai com o responsável de antes e a etapa. Decisão P3 do M01; correção na issue #42.

## Divergências conhecidas do código

- **Colaborador do `I` e do `P`.** O código (`ProjetosController.IniciarTarefa` e `PausarTarefa`)
  grava quem está logado, e não o responsável. Daniel decidiu em 23/12 que vale o responsável
  (tabela acima); correção na issue #48.

## Onde está no código

- Mover, trocar responsável, iniciar e pausar: `ProjetosController` (`MoverEtapa`, `TrocarColaborador`, `IniciarTarefa`, `PausarTarefa`)
- Status e Reservado: `Backend/API/DB/DAOs/TarefaSql.cs` (`StatusAtual`, `ElaboracaoJaIniciada`),
  `Frontend/src/utils/situacaoTarefa.js` (faixa "Reservado" da coluna em `faixasDaColuna`, chamada por `ColunaKanban`)
- Diálogo de mover e seletor de responsável: `Frontend/src/app/projetos/kanban/components/DialogoMoverTarefa.js`,
  que chama `Frontend/src/app/projetos/kanban/utils/regrasMover.js` (ETP-06: `responsavelSugerido`,
  `sugestoesDoDialogo`, `valorInicialDoSeletor`; ETP-07 e ETP-08: `opcoesDoSeletor`, `avisoSuporteVazio`;
  ETP-16: `responsaveisEscolhidos` e o "Manter o sugerido de cada tarefa") e
  `Frontend/src/app/projetos/kanban/utils/opcoesResponsavel.js` (`colaboradoresAtivos`, chamado por
  `kanban/page.js`, e as opções por setor); o último responsável pelo teste e pela elaboração vem de
  `ProjetosDAO.ObterTarefasKanbanAsync` (`UltimoResponsavelTesteId`, `UltimoResponsavelElaboracaoId`)
- Quem pode mover no quadro (ETP-03, ETP-15, ETP-16): `Frontend/src/app/projetos/kanban/utils/regrasMover.js`
  (`motivoParaNaoMover`, `separarPorPermissao`), chamado por `QuadroKanban.handleDragEnd`
- Mover várias em sequência e o aviso final (ETP-16): `Frontend/src/app/projetos/kanban/utils/moverVarias.js`
  (`moverEmSequencia`, `avisoFinalDeMoverVarias`), chamado por `kanban/page.js handleMoverVarias`
- Filtros do quadro (Colaborador e Cliente, sem Projeto; ETP-20 do M02, que entra nesta spec no
  fechamento do marco): `Frontend/src/app/projetos/kanban/utils/filtrosKanban.js` (`filtrosIniciais`,
  `filtrosPadrao`, `alterarFiltros`, `temFiltroAtivo`, `projetosAtivosDoKanban`, `clientesParaFiltro`
  com `utils/nomeCliente.js`, `colaboradoresParaFiltro` e `parametrosDoKanban`), chamado por
  `kanban/page.js`, `components/FiltrosKanban.js` e `api/kanban.js getTarefasKanban`. O
  `GET api/projetos/kanban` ainda aceita `projetoIds`, sem uso (design do M02, D5 (a))
- Ordem das colunas do quadro e tarefas por coluna (ETP-01): `Frontend/src/app/projetos/kanban/utils/colunasDoQuadro.js`
  (`etapasDoQuadro`, `tarefasPorColuna`), chamado por `QuadroKanban` e pelo resumo
- Resumo por colaborador e etapa (ETP-18 do M02, que entra nesta spec no fechamento do marco):
  `Frontend/src/app/projetos/kanban/utils/resumoKanban.js` (`montarResumoDoKanban`, com a divisão da
  elaboração por `faixasDaColuna`; `filtrosDoResumo`, que segue o filtro de cliente e ignora o de
  colaborador; `filtrosAoEscolherNoResumo` e `escolherNoResumo`, o clique num nome ou em "Sem
  responsável"; `painelResumoInicial` e `gravarPainelResumo`, o painel lembrado no navegador, chave
  `asm_kanban_resumo_aberto`), mostrado por `kanban/components/ResumoKanban.js`; o botão "Resumo" fica
  em `components/FiltrosKanban.js`, e `kanban/page.js` lê `GET api/projetos/kanban` com
  `filtrosDoResumo(filtros)` (chave `['kanban-tarefas', { colaboradorIds: [], clienteIds }]`, que mover,
  trocar, iniciar e pausar invalidam), só com o painel aberto
- Cadastro de etapas: `Backend/API/Models/Etapa.cs`, `EtapasController`
- Conclusão do projeto: `ProjetosDAO.AtualizarStatusConclusaoProjetoAsync`
- Casos de teste: `Testes/casos/kanban/` (um por cenário do M01 e do M02; os filtros do quadro,
  `abrirKanban` e `filtrarQuadro`, a partir do M02-60; o resumo, `abrirResumo`, de M02-03 a M02-20 e de
  M02-27 a M02-30; o clique no resumo, `escolherNoResumo`, em M02-21 e M02-22; o painel lembrado,
  `abrirKanban`, em M02-01, M02-25 e M02-26; os cartões por coluna, `carregarKanban`, em M02-23; mover, trocar responsável,
  iniciar, pausar, mover várias, conclusão do projeto e o status, o Reservado e o último responsável
  pelo teste e pela elaboração que o Kanban devolve pela API em
  `Backend/API.Testes/CasosDoKanbanTestes.cs`; arrastar, a faixa Reservado, o diálogo de mover e
  mover várias no quadro em `Frontend/testes/casos/executor.js`)
