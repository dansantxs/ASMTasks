# ADR 0003: Regras de negócio no servidor, em funções puras

- **Status:** Aceito (pelo merge do PR #75, de spec e design do M03, G2, em 24/12/2026)
- **Data:** 2026-12-24
- **Decisor:** Daniel (aceito no G2 do M03)
- **Origem:** [design do M03](../marcos/M03-regras-no-servidor/design.md), D1, D2, D5, D6, D7 e D8

## Contexto

Até o M02 a mesma regra podia estar em três lugares: SQL nos DAOs, controllers e JavaScript. O
crédito da comissão tem dois cálculos (tela e SQL do ranking), com resultados diferentes em alguns
dados, e parte das regras de mover só existe na tela. O decisor pediu uma implementação só, no
backend, com o frontend só exibindo (issue #43). O ADR 0002 já previu que os casos de teste
sobrevivem a essa mudança.

## Decisão

1. **Regra de negócio nova ou alterada fica no servidor, em função pura em C#**, em
   `Backend/API/Regras/`: recebe dados já lidos e devolve o resultado, sem banco, HTTP ou relógio.
   O DAO lê e grava; o controller junta os dois e monta a resposta.
2. **O SQL seleciona e soma, não decide.** Recorte por período, ordenação e limite de lista
   continuam nos DAOs. As regras que já estão em SQL (`TarefaSql`: status, Reservado; tempos
   realizados) ficam onde estão até um marco precisar mexer nelas.
3. **A tela exibe o que o servidor calculou.** Regra que decide o que é gravado, quem pode fazer ou
   quanto se paga é sempre do servidor, inclusive valor padrão que muda o resultado, como o período da
   Comissão (COM-01). Só pode ficar na tela, em função pura e com casos (ADR 0002, item 6):
   - **antecipar uma recusa** do servidor (ETP-03, ETP-04, ETP-07 e ETP-15 no quadro): o comentário aponta
     a função do servidor, e um teste confere que o servidor recusa o que a tela barra;
   - **sugerir ou organizar uma escolha** que a pessoa ainda pode mudar: responsável sugerido (ETP-06),
     listas dos seletores (ETP-07, ETP-08) e filtros do quadro (ETP-20);
   - **conduzir o lote**: separar, enviar uma tarefa por vez e montar o aviso (ETP-16, ETP-19);
   - **reunir para exibir** dados que o servidor já devolveu, sem gravar nada nem entrar na comissão, como
     o resumo do Kanban (ETP-18; design do M02, D1).
4. **Recusa de regra:** 403 para falta de permissão, 400 para dado que a regra não aceita e 404 para
   registro que não existe, sempre com `{ erro }` em português. A permissão é conferida primeiro.
5. **Conferir e gravar na mesma transação**, com a linha travada na leitura, quando a decisão depende
   do estado do registro. O histórico entra nessa transação.
6. **Testes** (complementa o ADR 0002, itens 5 e 7): o teste que vale para o cenário continua sendo o
   da API, com banco. O mesmo caso pode rodar também direto na função pura, sem banco, para dar
   resposta onde não há Docker. Enquanto uma regra está nos dois lados, a parte do `entao` pode ter as
   duas camadas em `camadas.json` (`["backend", "frontend"]`), e as duas são conferidas.

## Consequências

- Uma pasta nova no backend (`Regras/`), entre controller e DAO. Continua sem ORM.
- Mais dados saem do banco para a memória da API nos relatórios.
- A cópia que antecipa uma recusa (item 3) é mais um lugar para mudar junto com a regra. O teste só acusa o
  esquecimento se um caso cobre a mudança.
- Não altera os ADRs 0001 e 0002.
