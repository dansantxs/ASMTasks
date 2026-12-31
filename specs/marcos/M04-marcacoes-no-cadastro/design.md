# Design — M04: Marcações da etapa de elaboração e do setor de teste no cadastro

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #23.

## 1. Decisões

O G2 (merge deste PR) registra a escolha de cada D.

1. **D1 — Como saber se uma passagem antiga foi pela elaboração**
   - (a) Pelo `EtapaId` gravado no evento, comparado com a etapa marcada hoje — **escolhida** por Daniel em 31/12/2026
     ("Pode mudar o passado"). É como a etapa final e a de teste já funcionam, não mexe no histórico, e uma marcação esquecida se corrige
     marcando a etapa. Custo: trocar a marcação para outra etapa muda o crédito de meses fechados.
   - (b) Gravar em cada evento se a etapa era a de elaboração naquele momento, com o histórico atual preenchido pela
     regra do nome. Nenhum mês fechado muda, nem na instalação nem ao trocar a marcação. Custo: uma coluna em
     `ProjetoTarefaHistorico`, os três `INSERT` do histórico, e uma marcação esquecida deixa o período errado até ser
     corrigido à mão no banco.

2. **D2 — Onde fica o script de banco**
   - (a) `Backend/Database/migration_M04.sql`, rodado com `db.ps1 -File`, e o `schema.sql` já com as colunas —
     **recomendado**: é o que o `.claude/fabrica.json` pede, e o teste roda o mesmo arquivo que vai para o servidor.
   - (b) Só os comandos no guia, digitados à mão, como o guia descreve hoje. Sem arquivo não há o que testar.

3. **D3 — Quando há mais de uma candidata na instalação**
   - (a) O script marca a ativa com mais passagens no histórico (no setor, o ativo com mais colaboradores ativos) e
     lista as outras na saída — **recomendado**: a instalação termina, e quem instala confere.
   - (b) O script não marca nenhuma e pede para marcar na tela. Até lá, o Reservado some e o crédito muda.

### Decisões de implementação (sem portão)

- **Colunas:** `Etapa.EhEtapaElaboracao` e `Setor.EhSetorTeste`, `bit NOT NULL` com padrão 0. Com o padrão, a versão
  1.14 continua gravando nas duas tabelas depois do script.
- **Script:** só preenche a marcação quando acabou de criar a coluna (M04-02). A etapa final e a de teste não são
  candidatas. No fim, mostra a etapa e o setor marcados.
- **Só uma marcada:** como na etapa final e na de teste, salvar desmarca as outras (`DesmarcarEtapa...Async`). A recusa
  de M04-06 vem antes de desmarcar.
- **Servidor:** `TarefaSql.EhEtapaElaboracao` passa a ler a coluna. A consulta do histórico e `MontagemDeItens` usam o
  `EtapaId` da passagem. `LinhaDoItem` ganha a informação de que a linha é da elaboração, e a ordem das linhas deixa de
  comparar nomes. `ColaboradorEscolhido` leva se o setor é o de teste no lugar do nome.
- **Contrato com a tela:** a API devolve `ehEtapaElaboracao` onde hoje a tela olha o nome (etapas, linhas dos relatórios
  e dos Históricos, itens e faixas do Início, tarefas do projeto) e `ehSetorTeste` no colaborador. Nenhuma tela passa a
  procurar por nome.
- **Textos:** "Nenhum colaborador ativo no setor de teste.", "Na etapa de teste, só o setor de teste" e, no servidor,
  "Na etapa de teste, o responsável tem de ser um colaborador ativo do setor de teste.".
- **Casos de teste:** o `cadastro-padrao.json` ganha as duas marcações, e o montador as grava. Os casos que registram a
  quebra ao renomear (M01-35, M01-77, M01-80, M01-87, M03-37, M03-38 e M03-51) passam a esperar que nada quebre. O M03-08
  muda pela P1. Os outros não mudam (M04-10).
- **M04-01 a M04-04:** teste com banco que tira as colunas do banco de teste, roda o arquivo do script e confere, num
  banco próprio, para não atrapalhar os outros testes.

### Riscos e reversão

- **Ordem do deploy:** script, servidor e tela. O servidor novo sem o script falha ao ler as etapas.
- **Eventos antigos sem `EtapaId`:** hoje são reconhecidos pelo nome e deixariam de ser. A consulta da seção 6 da spec
  mostra se existem.
- **Reversão:** o código se desfaz com `git revert`. As colunas podem ficar, porque a versão anterior não as lê.

## 2. Impacto nos documentos

- `Backend/Database/schema.sql` e `seed.sql`: as colunas e as marcações (M04a).
- `GUIA-POWERSHELL.md`: a seção que diz que não existem scripts de mudança de estrutura, e o passo do script no deploy
  (M04a).
- `CLAUDE.md`: "Pontos frágeis conhecidos" deixa de valer; a seção sai no M04b, com o aval do merge deste PR.
- `.claude/fabrica.json`: o caso obrigatório "regra que depende do nome do cadastro" passa a "cadastro renomeado ou sem
  a marcação" (M04b).
- `specs/dominio/etapas-e-fluxo.md` e `comissao.md`: a seção 4 da spec. ETP-22 e ETP-23 no M04a; o resto no M04b.
- `specs/mudancas/2026-10-30-flag-etapa-elaboracao/spec.md`: marcada como implementada no M04b.
- `Testes/casos/caso.schema.json` e `cadastro-padrao.json`: as marcações (M04a).
- `specs/estado.md`: a cada PR; no M04b, a linha do changelog e a ordem do deploy.
- `README.md`, `specs/README.md`, `specs/convencoes/` e ADR novo: nenhum.

**Conferência contra os ADRs.** 0002: os casos continuam em JSON e conferidos pela API. 0003: a regra continua no
servidor, e a tela só recebe a marcação pronta. Sem conflito.

## 3. Divisão em PRs

Cada PR contra a `main`. O M04b depende do M04a.

| PR | Entrega | Como fica a `main` | Cenários |
|---|---|---|---|
| M04a | colunas, script, cadastro no servidor e nas telas, aviso na tela de Etapas | dá para marcar; as regras ainda usam o nome | M04-01 a M04-09 |
| M04b | todas as regras pela marcação, no servidor e nas telas; fecha o marco | nada mais é reconhecido pelo nome | M04-10 a M04-19 |

Total: 9 + 10 = 19 cenários. O último PR é o **M04b**: marca a spec `Concluída`, roda `aoConcluirMarco` e fecha a #23.

## 4. Registro

Uma linha por PR: o que entrou e as decisões não óbvias que surgiram na implementação.

- 31/12 — rascunho, escrito a partir da spec antiga e do plano aprovado no chat.
- 31/12 — D1 (a) escolhida por Daniel no chat, antes do G2.
- 31/12 — M04a: colunas, `migration_M04.sql`, cadastro e aviso na tela de Etapas. A marcação ausente no pedido mantém a
  que está gravada: uma tela aberta desde antes do deploy não a desmarca sem querer. No formulário, a chave da elaboração
  e a do setor ficam sempre livres, com o aviso de qual deixa de ser a marcada (as da final e da de teste continuam
  bloqueadas quando outra etapa as tem). O script vai sem acentos, aspas duplas e `GO`, porque o `db.ps1` o passa inteiro
  no `-Q` do `sqlcmd`; `MigracaoM04Testes` confere isso.
- 31/12 — M04b: servidor e telas só pela marcação. A marcação chega ao cálculo no próprio evento do histórico
  (`EhEtapaElaboracao`, lido pelo `EtapaId` contra o cadastro de hoje): Comissão, ranking, "Elaborado por" e Históricos
  leem do mesmo lugar. Além dos casos da lista da seção 1, mudaram o M02-28, o M02-50 e o M02-51, que também registravam a
  quebra ao renomear, e o M01-31: nele, a tarefa t2 passava por duas etapas com nome de elaboração, e o crédito era da
  segunda. Agora só a marcada conta (M04-15). O M03-38 continua igual, e o M02-51 saiu da lista do M03-54, porque o quadro
  não barra mais a tarefa.
