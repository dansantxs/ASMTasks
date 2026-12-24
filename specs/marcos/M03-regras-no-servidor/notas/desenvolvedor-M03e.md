# Notas do desenvolvedor: M03e (o ranking do Início usa o cálculo da Comissão)

Data: 24/12/2026. Branch `feat/M03e-ranking-do-inicio`. Cenários: M03-07, 08, 10 e 13 a 25.

## Premissas e decisões técnicas

- **Onde fica cada parte:** `DashboardController` lê os eventos e as etapas e chama `RankingDeTarefas.Creditos`, que só
  usa `MontagemDeItens` no tipo Elaboração. O `DashboardDAO` recebe os pares tarefa e colaborador e conta, ordena e
  limita. Para isso, `ResolverPeriodo` e `EhVisaoGlobal` ficaram públicos nele, e o período passou a vir do controller.
- **Leitura:** a consulta da Comissão, com `antesDe` no fim da janela (já exclusivo) e o parâmetro novo
  `comTemposRealizados: false`. Os outros usos continuam com as somas. Fora da visão geral, nada disso é lido.
- **Ordem, limite e formato:** os de antes (total, nome, 100 tarefas por pessoa, a ordem de tarefas escolhida no
  Início). Só o desempate mudou: depois do nome vem o id do colaborador, porque dois homônimos com o mesmo total não
  tinham ordem definida entre si.
- **`ColaboradorId` no DTO** vem preenchido só no ranking de tarefas. O de atendimentos continua juntando por nome (fora
  de escopo) e vem com null, porque a linha pode ser de mais de uma pessoa; a tela usa o nome como `key` nele.
- **Nome na linha:** o do cadastro, como antes. A Comissão mostra o nome gravado na passagem. Se alguém for renomeado,
  o total é o mesmo e o nome pode diferir.
- **`OPENJSON`** exige nível de compatibilidade 130 ou mais no banco. O `schema.sql` usa 170; o roteiro da medição
  confere o da cópia de produção.
- **`SaidasDeEtapa`** perdeu o parâmetro `condicaoFim`, que só `CreditoElaboracao` usava. O SQL do Kanban é o mesmo.

## O que muda nos números do ranking

- Diminui: tarefa concluída e devolvida da etapa final no período (P1) e tarefa em que só o Atendimento teve
  responsável (o achado do testador no M03d).
- Muda de pessoa: tarefa que passou por etapa renomeada de ou para um nome de elaboração (P2).
- Aumenta: concluída de novo sem responsável, com alguém na passagem anterior (COM-11, item 2). Sem etapa final no
  cadastro, o ranking deixa de sair vazio e conta as tarefas com movimento no período (P3).
- Homônimos: de uma linha, com o total de um e as tarefas dos dois, para uma linha de cada.

## Testes

- Área nova `Testes/casos/inicio/`, ação `abrirInicio`. `compararCredito` passou a exigir que o Resumo e o ranking
  tenham as mesmas pessoas e os mesmos totais, também em M03-09, M03-11 e M03-12, e o ranking roda também sem banco.
- `historico[].etapaNome` nos casos: o nome da etapa na passagem.
- Nenhum `entao` do M01, do M02 ou dos PRs anteriores mudou.
- Na função pura a contagem e a ordem são refeitas pelo executor; as do SQL só a API confere.

## Achado, sem mudança

- `specs/mudancas/2026-11-17-ajustes-inicio-e-historico/spec.md` (#14, item B) ainda aponta para
  `TarefaSql.CreditoElaboracao`. Quem retomar a #14 deve ler `Regras/RankingDeTarefas.cs`.

## Não verificado na nuvem

- Sem Docker, nenhum teste com `Categoria=Banco` rodou. O SQL das duas consultas foi montado fora do repositório e
  passou no analisador de sintaxe do T-SQL (ScriptDom), e os tipos foram conferidos no `schema.sql`. Isso não prova o
  resultado: M03-19, M03-24, a contagem, a ordem, o limite e a janela do período ficam para o CI do PR.
- O tempo do Início não foi medido (`roteiro-medicao-M03e.md`).
