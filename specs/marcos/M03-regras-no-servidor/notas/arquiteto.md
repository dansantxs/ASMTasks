# Notas do arquiteto: M03 (etapa 3)

Data: 24/12/2026. Só leitura de código; nada foi rodado contra banco (sem daemon do Docker aqui).

## Títulos das tabelas da spec, por PR

A spec não foi editada (limite do handoff). Sugestão de sufixo em cada título:

| Tabela | PRs |
|---|---|
| Relatório de Comissão calculado no servidor | M03c (01), M03d (02, 03, 05, 06), M03f (04) |
| Um crédito só: Comissão e ranking do Início | M03d (09, 11, 12), M03e (07, 08, 10, 13, 14) |
| Ranking do Início | M03e |
| Mover: Atendimento; Mover: teste só com o Suporte | M03a |
| Trocar o responsável sem mover; Quadro e ações em lote | M03b |

## O que o código mostra

- `montarItensAgrupados` é usada por três telas: Comissão, Histórico de Tarefas e Histórico de
  Atendimentos. `CreditoElaboracao` só pelo ranking (`DashboardDAO.ObterColaboradoresAsync`).
- `LerRankingAsync` junta por nome e serve também ao ranking de atendimentos.
- `ProjetoTarefaHistorico` só tem a chave primária por `Id`; nenhum índice por `TarefaId`.
- `MoverEtapa` e `TrocarColaborador` abrem uma conexão por chamada ao DAO, sem transação: tarefa e
  histórico são gravados separados.
- `READ_COMMITTED_SNAPSHOT` está desligado: por isso a conclusão do projeto, que lê as outras tarefas,
  fica fora da transação (D6).
- `PUT api/projetos/{id}` e a duplicação não gravam etapa nem responsável do pedido. Só o `POST
  api/projetos` contorna as regras de mover (P9).
- `AtendimentoHistoricoStatus.DataHoraAcao` é `datetime2(0)`: a fração de segundo de P5 só existe em
  tarefa.
- Nenhum caso atual tem passagem de volta ao Atendimento no histórico: P4 não muda nenhum deles.
- Na Comissão, data vazia ou com o ano incompleto vai sem o parâmetro, e o servidor não limita o período:
  por isso o período padrão tem endpoint próprio, em vez de valer para o pedido sem datas.
- Nenhum caso atual de `mover` ou `trocarResponsavel` passa a ser recusado.

## Achados fora do escopo (candidatos a issue)

- Mover para a mesma etapa com o mesmo responsável e o cronômetro aberto fecha o cronômetro sem gravar
  nada no histórico. A tela não envia esse pedido. O design mantém como está.
- O ranking "Atendimentos Realizados por Colaborador" junta homônimos numa linha só.
- Os Históricos mantêm o corte em 23:59:59 exato (P5 vale para a Comissão e o ranking).
- P9: `POST api/projetos` com etapa e responsável.
