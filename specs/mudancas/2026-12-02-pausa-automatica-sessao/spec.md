# Pausa automática da tarefa quando a sessão expira

- **Status:** implementada (2026-12-31) no marco [M06](../../marcos/M06-pausa-automatica-no-banco/spec.md)
- **Pedido por:** Daniel, 2026-09-29 (tarefa esquecida ficou 14h rodando; a sessão dura 12h)
- **Branch:** `fix/pausa-automatica-sessao`
- **Versão:** <!-- preencher ao implementar -->
- **Specs de domínio afetadas:** nenhuma escrita ainda; as regras entram numa spec de domínio
  de tarefas (a escrever) ao concluir

## Contexto

A sessão dura 12h (`Jwt:ExpirationMinutes` = 720). Quando ela expira sem logout, o sistema deveria
pausar a tarefa que a pessoa deixou rodando. Em 2026-09-28 uma tarefa ficou 14h em andamento.

O motivo provável: a lista de sessões e de quando cada uma expira fica **só na memória da API**.
Se a API reinicia entre o login e a expiração (restart do container, deploy, servidor desligado ou
suspenso à noite), a lista se perde e ninguém pausa a tarefa. O cronômetro está no banco e
continua correndo.

Outros pontos frágeis do comportamento atual:

- A sessão sai da lista **antes** de a pausa ser gravada. Se o banco falhar nesse momento, a pausa
  se perde e não é tentada de novo.
- A pausa é gravada com a hora em que a rotina rodou, e não com a hora em que a sessão expirou.
  Se a rotina atrasa (API fora do ar, por exemplo), o tempo a mais entra na tarefa.
- No logout explícito a sessão sai da lista **sem pausar nada**. A tarefa que ficou rodando não é
  mais pausada por ninguém (ver pergunta 2).

## Comportamento esperado

Nenhuma tarefa fica em andamento além do limite da sessão, mesmo que a API tenha reiniciado ou
ficado fora do ar. O tempo apurado na tarefa termina no limite, não na hora em que o sistema
percebeu.

## Critérios de aceite

- **CA-1.** Dado uma tarefa em andamento cujo limite já passou, quando a rotina de pausa roda, então
  a tarefa é pausada, com a observação "Pausada automaticamente: sessão expirada.".
- **CA-2.** Dado que a API reiniciou depois do login (ou ficou desligada durante a noite), quando
  ela volta, então as tarefas cujo limite passou nesse intervalo são pausadas na primeira execução
  da rotina.
- **CA-3.** A pausa automática é gravada com a **hora do limite**, e não com a hora em que a rotina
  rodou. Exemplo: limite às 20:00, API fora do ar até 07:00 do dia seguinte → a pausa fica com
  20:00, e o tempo apurado da tarefa não inclui a noite.
- **CA-4.** Se gravar a pausa falhar, a tarefa continua elegível e a rotina tenta de novo na
  execução seguinte.
- **CA-5.** Tarefa pausada ou concluída antes do limite não é tocada.
- **CA-6.** O limite continua vindo de `Jwt:ExpirationMinutes`; mudar a configuração muda o limite,
  sem mexer no código.

## Fora de escopo

- Corrigir os registros antigos que já ficaram com tempo a mais. Para o caso de 2026-09-28, a
  sessão original sugeriu ajustar à mão a última pausa da tarefa no `ProjetoTarefaHistorico`.
- Avisar a pessoa antes de a sessão expirar.

## Perguntas em aberto

1. **O limite conta a partir de quê?**
   - **Do login.** É o que o sistema tenta fazer hoje: a tarefa para quando a sessão de quem a
     iniciou expira. Precisa guardar no banco quando a sessão expira (uma coluna no usuário), então
     entra junto da versão das mudanças de banco.
   - **Do início da tarefa.** Não precisa de mudança no banco, só olha quando a tarefa foi
     iniciada. Mas a regra muda: quem faz login às 08:00 e inicia uma tarefa às 17:00 tem a tarefa
     pausada só às 05:00 do dia seguinte, embora a sessão tenha expirado às 20:00.

   *Recomendação:* **do login**, porque é a regra que o pedido descreve ("o token deveria ser
   mantido por 12h") e evita o caso acima. Se não der para esperar a versão de banco, dá para fazer
   primeiro "do início da tarefa" e trocar depois, mas seriam duas entregas.
2. **E no logout explícito?** Hoje o logout tira a pessoa da lista e a tarefa que ficou rodando
   nunca mais é pausada.
   - Pausar a tarefa no logout.
   - Manter o limite da sessão: a tarefa continua até o limite e é pausada nele.

   *Recomendação:* manter o limite. Quem sai e entra em outra máquina não perde o cronômetro, e
   ninguém passa do limite.
3. **Novo login com a tarefa rodando renova o limite?** Hoje, sim: vale a sessão mais recente.
   *Recomendação:* manter assim. Se a pessoa entrou de novo, ela está trabalhando.

## Decisões

- **2026-12-02 (Daniel):** o limite conta a partir do **login** (pergunta 1). Precisa guardar a
  expiração da sessão no banco, então entra na versão das mudanças de banco.
- **2026-12-02 (Daniel):** no logout explícito a tarefa não é pausada na hora; ela continua até o
  limite da sessão e é pausada nele (pergunta 2).
- **2026-12-02 (Daniel):** um novo login renova o limite; vale a sessão mais recente (pergunta 3).
