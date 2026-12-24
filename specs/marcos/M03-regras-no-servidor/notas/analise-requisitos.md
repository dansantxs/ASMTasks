# Notas do analista: M03 (etapa 2)

Data: 24/12/2026.

## Comparação dos dois cálculos do crédito

`montarItensAgrupados` (`Frontend/src/app/relatorios/useItensAgrupados.js`) × `TarefaSql.CreditoElaboracao`
mais a seleção de tarefas do ranking (`DashboardDAO.ObterColaboradoresAsync`).

**Como foi comparado:** a função do frontend rodou em Node, sem mudança; o SQL foi transcrito para
SQLite (TOP 1 virou LIMIT 1) e rodou sobre os mesmos eventos, fora do repositório. Não rodou em SQL
Server (sem daemon do Docker aqui) nem em dados de produção: a frequência de cada caso é desconhecida.

| Caso | Comissão | Ranking | Causa |
|---|---|---|---|
| Fluxo normal; Análise → final (M01-33); elaboração sem responsável (M01-32); final direto; reaberta e reelaborada | igual | igual | — |
| Devolvida da final no período (M01-13) | fora | Ana | a Comissão olha a última mudança de etapa; o ranking, qualquer entrada na final |
| Etapa renomeada depois da passagem | Ana | Beto | a Comissão usa `EtapaNome` do evento; o SQL, `Etapa.Nome` atual |
| "Produção" renomeada depois para "Elaboração" | Beto | Ana | idem |
| Sem etapa final | Ana | fora | a Comissão deixa de recortar; o ranking faz INNER JOIN com a final |
| Final com Beto, reaberta, final sem responsável | Beto | sem crédito | o terceiro passo do SQL pega a última atribuição, mesmo vazia |
| Conclusão às 23:59:59.500 do último dia | fora | Ana | `<= 23:59:59` × `< dia seguinte`; `DataHoraAcao` é `datetime`, com frações |
| De volta ao Atendimento com responsável | Bia | Caio | a Comissão trata o Atendimento como passagem de nome "—"; o SQL exige etapa cadastrada |

Só por leitura do código:

- Homônimos: `LerRankingAsync` junta as linhas pelo nome (total do primeiro, tarefas dos dois). O
  cadastro só impede CPF repetido.
- Nome exibido: a Comissão usa o nome gravado no evento; o ranking, o do cadastro. Não muda número.
  Sem cenário: cada um continua como está.

## Regras de mover e de trocar no servidor

- `MoverEtapa` e `TrocarColaborador` conferem só ETP-03.
- ETP-04 e ETP-07 valem na troca pelo próprio domínio (ETP-19 e "Perguntas em aberto" de
  `etapas-e-fluxo.md`). Na tela, `DialogoVisualizarTarefa` já não oferece a troca no Atendimento.
- `Colaborador.SetorId` é obrigatório no banco: não existe colaborador sem setor. O caso de borda é o
  setor renomeado.
- "Sem responsável" é opção do seletor da etapa de teste: o servidor tem de aceitar.
- A tela manda só colaboradores ativos no teste. Nas outras etapas ela pode mandar o responsável atual
  inativo (ETP-06), então a conferência de ativo fica só no teste.
- Nenhum caso atual do M01 ou do M02 que grava no servidor depende do que passa a ser recusado (mover
  e trocar conferidos um a um pelo `quando` e pelo `dado`).
- `POST /projetos` aceita `EtapaId` e `ColaboradorResponsavelId`: decisão P9.

## Para o arquiteto

- Quem usa a montagem: Comissão, Histórico de Tarefas (Agrupada) e Histórico de Atendimentos. "Uma
  implementação só" precisa dizer o que acontece com os dois Históricos.
- O quadro mostra o motivo antes de enviar (M03-53) e o servidor recusa (M03-54): decidir de onde a tela
  tira o motivo sem manter duas cópias da regra.
- M03-06 é conferência manual, com cópia de produção, e depende do Daniel.
