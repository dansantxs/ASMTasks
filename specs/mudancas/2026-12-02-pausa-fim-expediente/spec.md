# Pausa automática no fim do expediente

- **Status:** implementada (2026-12-31) no marco [M07](../../marcos/M07-pausa-no-fim-do-expediente/spec.md), que muda o CA-5
- **Pedido por:** Daniel, 2026-12-02
- **Branch:** `feat/pausa-fim-expediente`
- **Versão:** <!-- preencher ao implementar -->
- **Specs de domínio afetadas:** `dominio/etapas-e-fluxo.md` (ETP-10, ETP-12; regra nova)

## Contexto

Quem esquece de pausar a tarefa no fim do dia deixa o cronômetro rodando até a sessão expirar, o
que pode levar horas (ver [pausa-automatica-sessao](../2026-12-02-pausa-automatica-sessao/spec.md)).
O tempo a mais entra na tarefa e distorce o tempo de elaboração e a comissão.

A configuração do sistema já tem **Fim da agenda** (hoje 18:00), usado pela agenda de atendimentos.

## Comportamento esperado

No horário de fim do expediente, o sistema pausa todas as tarefas que estiverem em andamento, como
se cada responsável tivesse clicado em pausar naquele horário.

## Critérios de aceite

- **CA-1.** Dado uma tarefa em andamento às 18:00 (fim do expediente configurado), então ela é
  pausada, com a observação "Pausada automaticamente: fim do expediente.".
- **CA-2.** A pausa é gravada com o horário do fim do expediente, e não com a hora em que o
  sistema percebeu. Exemplo: a API estava fora do ar das 17:50 às 08:00 do dia seguinte → a pausa
  fica com 18:00 do dia anterior.
- **CA-3.** Vale para todas as tarefas em andamento, de qualquer pessoa e em qualquer etapa.
- **CA-4.** Tarefa iniciada **depois** do fim do expediente (quem ficou trabalhando até mais tarde)
  não é pausada por esta regra naquele dia. Ela segue o limite da sessão.
- **CA-5.** Mudar o horário na configuração muda o horário da pausa a partir do dia seguinte,
  sem reiniciar o sistema.
- **CA-6.** A pausa aparece na linha do tempo da tarefa como uma pausa comum do responsável, com a
  observação, igual à pausa por sessão expirada.
- **CA-7.** Se gravar a pausa falhar, a tarefa continua elegível e o sistema tenta de novo.

## Fora de escopo

- Avisar a pessoa minutos antes do fim do expediente.
- Retomar a tarefa automaticamente no dia seguinte.
- Expediente diferente por colaborador ou por setor.

## Perguntas em aberto

1. **Qual horário vale?** O único horário de fim que existe na configuração é o **Fim da agenda**,
   dos atendimentos.
   - Reaproveitar o Fim da agenda: não muda o banco, mas a agenda e a pausa ficam presas ao mesmo
     horário.
   - Criar o campo **Fim do expediente** na configuração: dá para separar os dois (a agenda pode ir
     até 17:30 e o expediente até 18:00), mas muda o banco.

   *Recomendação:* reaproveitar o Fim da agenda e renomear o rótulo na tela para "Fim do expediente
   (agenda e pausa automática)", para ficar claro que ele faz as duas coisas.
2. **Fim de semana e feriados?** *Recomendação:* a pausa vale todos os dias, inclusive sábado e
   domingo. Quem trabalha no fim de semana e passa do horário cai em CA-4 se iniciou depois, ou é
   pausado se iniciou antes, como num dia comum.
3. **Ligar e desligar?** *Recomendação:* sem opção por enquanto; a pausa vale sempre. Uma opção
   na configuração exigiria mudar o banco e só faz sentido se aparecer um caso real de precisar
   desligar.

## Decisões

- **2026-12-02 (Daniel):** vale o **Fim da agenda** da configuração, com o rótulo renomeado para
  "Fim do expediente (agenda e pausa automática)". Não muda o banco (pergunta 1).
- **2026-12-02 (Daniel):** a pausa vale todos os dias, inclusive sábado e domingo (pergunta 2).
- **2026-12-02 (Daniel):** sem opção de ligar e desligar por enquanto (pergunta 3).
