# Notas do desenvolvedor: M01g (Comissão, filtros e visões)

Data: 23/12/2026. Premissas técnicas tomadas na implementação (processo §3.4) e o que fica para
o orquestrador, o testador e o revisor. Cenários: M01-43 a M01-54, um caso cada em
`Testes/casos/comissao/`. Nenhum valor da Comissão muda: nada em `Frontend/src` nem em `Backend/API`
foi alterado.

## Extrações (D6)

Nenhuma. As regras dos filtros e das visões já estavam em funções puras desde o M01e
(`filtrarPorColaborador`, `montarSecoes`, `montarResumo`, `totaisDoResumo` em `regrasComissao.js`, e o
tipo em `montarItensAgrupados`). O executor chama essas funções, sem cópia. "Onde está no código" de
`specs/dominio/comissao.md` não muda.

## Mudanças nos executores e no formato (só frontend)

`Frontend/testes/casos/executor.js`, `Testes/casos/camadas.json` e `Testes/casos/caso.schema.json`
(os dois `$comment`):

1. **`quando.variacoes` e parte `variacoes`** (`gerarComissao`, camada `frontend`). M01-49 (crescente
   e decrescente), M01-50 (razão social e nome fantasia) e M01-53 (por elaboração e por aprovação)
   pedem o mesmo relatório gerado duas vezes, e a convenção é um arquivo por cenário. A ação continua
   a mesma: `quando.variacoes` é uma lista de trocas das opções da tela (`tipo`, `colaborador`,
   `ordem`, `direcao`, `totalizarPor`, `exibicaoNomeCliente`). O executor gera o relatório de novo com
   cada troca, e a parte `variacoes` traz um resultado por troca, na ordem, conferido por subconjunto
   como as outras partes. O período não pode ser trocado (o executor recusa): nenhuma dessas opções
   muda o que o servidor devolve (COM-02), então o recorte é um só e o backend o confere uma vez, como
   antes. O corpo da ação foi para `relatorioDaComissao`, sem mudar o que ela devolve.
2. **`itens.<chave>.cliente`**: o `clienteNome` do grupo, o nome que a tela mostra no cabeçalho do item
   e pelo qual a ordem por Cliente compara. É a parte que confere o caso obrigatório "nome do cliente
   conforme a configuração" (M01-50).
3. **`secoes[].numeros`**: o `numero` de cada item da seção, o que a tela mostra antes do título
   (`buildGroupHeader`). Sem ele, "numerados a partir de 1" (M01-48) ficaria sem conferência.
4. O executor do backend não mudou. Os 12 casos usam o `gerarComissao` do M01e, e o backend confere o
   recorte por igualdade.

## Premissas

1. **Dados a mais para o caso discriminar.** Cada um só acrescenta o que o cenário deixa em aberto:
   - M01-43 e M01-44: o mesmo dado, com duas tarefas (Ana/Beto e Caio/Bia) e dois atendimentos (Bia e
     Caio). Caio tem tarefa e atendimento, para o Resumo mostrar que o tipo também vale nele.
   - M01-45 e M01-46: no M01-46 só as tarefas x e y ("As tarefas X e Y de M01-45"), sem o atendimento.
   - M01-47: o colaborador sem crédito é Bia, que lançou a tarefa, fez a Análise e está atribuída a um
     atendimento concluído por Caio. Participação sem crédito, para "vazio" não ser trivial.
   - M01-48: Ana com dois itens (para a numeração 1, 2) e Caio com um, o mais recente, que chega primeiro
     na montagem: sem a ordem alfabética, Caio sairia antes.
   - M01-49: três tarefas, e não duas. As duas primeiras mostram a ordem por data nos dois sentidos; a
     terceira tem a mesma data de conclusão de uma delas, para o desempate pelo cliente. A tarefa que
     entrou primeiro na Elaboração é a concluída por último: conta a passagem mais recente.
   - M01-50: uma tarefa (Ana) e um atendimento (Caio) para cada cliente. A tarefa resolve o nome pelo que
     vem no histórico (`clienteNomeFantasia`) e o atendimento pelo cadastro de clientes: são dois caminhos
     no código. As datas vão contra a ordem esperada numa seção em cada configuração.
   - M01-51: Caio com duas tarefas e um atendimento, Beto com um atendimento. A tarefa de Caio é a mais
     recente, então o empate Ana/Caio só sai por nome se a regra desempatar; por ordem alfabética seria
     Ana, Beto, Caio. O caso confere `resumo` e `secoes` (com os mesmos filtros), que é o "mesmo número
     da visão Detalhada".
   - M01-52: Bia testou uma tarefa e concluiu um atendimento, para o atendimento não somar na linha dela.
   - M01-53: o histórico de M01-29, com previsto de 5h de execução e 2h de teste no cadastro.
2. **Desempate pelo cliente no sentido decrescente (M01-49).** `montarSecoes` inverte a comparação
   inteira (`-base`), então no decrescente o cliente também desempata ao contrário (Zeta antes de Beta).
   O cenário não diz o sentido do desempate; o caso guarda o comportamento de hoje.
3. **M01-49 com `ordem: 'data'`**, e não "Data de conclusão": é o valor do seletor da tela.

## Valores do servidor calculados à mão

Só no M01-53: `minutosElaboracao` 180, `minutosTeste` 60 e `elaboracaoIniciadaDesde` 2. São os mesmos de
M01-29, com o mesmo histórico (a conta está nas notas do M01f, "Premissas", item 2). Os outros 11 casos
usam o recorte implícito: todas as tarefas e conclusões estão em novembro, nenhuma tarefa tem
cronômetro, e os tempos e o `elaboracaoIniciadaDesde` são zero e null. Os 12 casos são `Categoria=Banco`
e valem pelo check de CI do PR (`dotnet test --list-tests` lista os 12 no `[Theory]` da Comissão).

## Conferência por mutação

**Frontend.** Um script aplicou cada mutação em `regrasComissao.js` ou `useItensAgrupados.js`, rodou a
suíte inteira e restaurou o arquivo. No fim a suíte voltou a 85 de 85, e `git diff Frontend/src` ficou
vazio.

| Mutação | Casos que falharam |
|---|---|
| COM-16: tipo Elaboração devolve vazio | M01-43, M01-103 |
| COM-16: tipo Atendimentos devolve vazio | M01-44, M01-104 |
| COM-16: tipo ignorado (sempre todos) | M01-43, M01-44 |
| COM-15: tipo Aprovação devolve vazio | M01-40, M01-41, M01-42, M01-46 |
| COM-17: filtro ignorado | M01-45, M01-46, M01-47 |
| COM-17: filtro pela participação | M01-45, M01-46, M01-47 |
| COM-17: filtro também pelo aprovador | M01-45, M01-46 |
| COM-17: seções de Aprovação por quem elaborou | M01-41 |
| COM-17: Resumo de Aprovação sobre todos os itens, sem o filtro | M01-46 |
| COM-17: Resumo sem filtrar a linha do colaborador | M01-45, M01-47 |
| COM-19: seções sem ordem alfabética | M01-41, M01-43, M01-44, M01-48, M01-51 |
| COM-19: seções em ordem alfabética invertida | M01-41, M01-43, M01-44, M01-48, M01-50, M01-51 |
| COM-19: numeração a partir de 0 | M01-48, M01-49 |
| COM-19: numeração contínua entre as seções | M01-48, M01-49 |
| COM-19: direção ignorada | M01-49 |
| COM-19: ordem por data ignorada (sempre cliente) | M01-49 |
| COM-19: ordem por cliente ignorada (sempre data) | M01-50 |
| COM-19: sem o desempate pelo cliente | M01-49 |
| COM-19: sem o desempate pela data | M01-31, M01-48, M01-51 |
| COM-19: data de conclusão pela primeira passagem | M01-31, M01-49, M01-103 |
| Nome do cliente: nome fantasia ignorado na tarefa | M01-50 |
| Nome do cliente: nome fantasia ignorado no atendimento | M01-50 |
| Nome do cliente: sempre o nome fantasia | M01-50 |
| COM-20: Resumo sem ordenar | M01-43, M01-44, M01-51, M01-52, M01-54 |
| COM-20: Resumo só por nome | M01-51 |
| COM-20: Resumo sem o desempate por nome | M01-43, M01-44, M01-51, M01-54 |
| COM-20: Resumo do menor para o maior | M01-51, M01-52 |
| COM-20: "Totalizar por" ignorado | M01-52, M01-53 |
| COM-20: por aprovação, o atendimento conta para quem o concluiu (sem a guarda do tipo) | M01-52 |
| COM-20: total sem somar os itens | M01-45, M01-51, M01-52 |
| COM-21: total sem somar as horas | M01-44, M01-51, M01-53, M01-54 |
| COM-21: horas com o previsto | M01-53 |
| COM-21: por aprovação soma a execução | M01-53 |
| COM-21: por elaboração soma o teste | M01-53 |
| COM-21: atendimento sem a duração agendada | M01-44, M01-51, M01-54 |
| COM-21: atendimento sem fim conta até a conclusão | M01-54 |
| COM-21: duração arredondada para horas | M01-51, M01-54, M01-104 |

**Não é pego** (cada um é equivalente ao código de hoje):

- **COM-16, o reforço do tipo dentro de `montarResumo`:** os `grupos` já chegam filtrados pelo tipo
  (`montarItensAgrupados`). Tirar o tipo nos dois lugares é pego (M01-43, M01-44).
- **COM-20, só a guarda "por aprovação, só tarefa" ou só o crédito do atendimento pelo desenvolvedor:**
  o atendimento não tem aprovador e sai pelo `id == null`. Tirar as duas coisas juntas é pego (M01-52).
- **COM-19, a data de conclusão pela última linha no lugar da maior:** a última passagem é sempre a da
  etapa final (tarefa) ou a conclusão (atendimento), que é também a mais recente. A troca pela primeira
  passagem é pega.
- **COM-19, seções por id no lugar do nome:** no cadastro padrão Ana tem id menor que Caio, então as duas
  ordens coincidem no M01-48. O cenário fixa Ana e Caio; não acrescentei colaborador.

**M01-20 (COM-15) sem controle:** o tipo Aprovação que devolve sempre vazio é pego pelo M01-46 (e já pelo
M01-40, M01-41 e M01-42). O tipo Elaboração vazio é pego pelo M01-43.

**Backend (por leitura, sem Docker):** o servidor não depende de tipo, colaborador, ordem, direção,
"Totalizar por" nem exibição do nome do cliente (COM-02), e os casos não trazem regra nova do servidor. O
recorte implícito dos 11 casos e o declarado do M01-53 são conferidos por igualdade, como no M01e e no
M01f.

## Para o orquestrador

- Coluna Teste da spec preenchida para M01-43 a M01-54 (`backend + frontend`: o servidor confere o
  recorte, a tela confere o resto).
- O fechamento do marco (`aoConcluirMarco`, status da spec, issue #28) ficou com você, como o handoff pede.
