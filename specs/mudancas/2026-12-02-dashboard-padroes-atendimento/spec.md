# Dashboard: padrões de atendimento

- **Status:** aprovada (2026-12-02)
- **Pedido por:** Daniel, 2026-10-09
- **Branch:** `feat/dashboard-padroes-atendimento`
- **Versão:** <!-- preencher ao implementar -->
- **Specs de domínio afetadas:** `dashboard.md` (a escrever)

## Contexto

O pedido: "alguma forma de analisar quando ocorrem mais atendimentos (épocas do mês, do dia, da
semana), para planejar quando não marcar muito compromisso, e talvez quais são os motivos mais
frequentes".

A parte do dia da semana já tem spec aprovada:
[dashboard-dia-semana-atendimentos](../2026-10-30-dashboard-dia-semana-atendimentos/spec.md).
Esta spec cobre o resto: o horário, o dia do mês e os motivos.

## Comportamento esperado

Uma seção "Padrões de Atendimento" no Início, abaixo da de Atendimentos, que mostra quando os
atendimentos se concentram e quais são os assuntos mais comuns.

## Critérios de aceite

- **CA-1. Dia da semana × horário.** Um mapa de calor com os dias da semana nas linhas e as horas
  do expediente nas colunas (de "Início da agenda" até "Fim da agenda", da configuração). Quanto
  mais atendimentos, mais forte a cor. Passando o mouse sobre uma célula, aparecem a quantidade e
  a média por semana.
- **CA-2. Dia do mês.** Um gráfico de barras com os dias 1 a 31 e a média de atendimentos por mês
  em cada dia. Mostra se há concentração no começo do mês, no fechamento etc.
- **CA-3. Resumo.** Três cards: o dia da semana mais cheio, a faixa de horário mais cheia e o
  período do mês mais cheio (1–10, 11–20, 21–31), cada um com o percentual sobre o total.
- **CA-4. Motivos mais frequentes.** Um top 10 dos assuntos, com quantidade e percentual (ver
  pergunta 2).
- **CA-5.** O atendimento conta pela data e hora **marcadas** (início), esteja ele concluído ou não.
  É a mesma decisão da spec do dia da semana (CA-5 de lá): o que interessa é a demanda.
- **CA-6.** Atendimento marcado fora do expediente aparece numa coluna "fora do horário", para não
  sumir da conta.
- **CA-7.** O filtro de colaborador do Início vale para a seção toda.
- **CA-8.** Sem nenhum atendimento no período, a seção mostra "Sem atendimentos no período", em
  vez de gráficos vazios.

## Fora de escopo

- Um cadastro de "motivo" ou "tipo de atendimento" (ver pergunta 2).
- Previsão ou sugestão automática de horários livres na agenda.

## Perguntas em aberto

1. **Qual período a seção olha?** O período do Início (mês atual) tem poucos atendimentos para
   mostrar padrão.
   *Recomendação:* uma janela própria na seção (últimos 3, 6 ou 12 meses; padrão 6), independente do
   período do Início. Nesse caso, o gráfico do dia da semana (spec de 2026-10-30) deveria vir para
   esta seção e usar a mesma janela, para os padrões serem comparáveis.
2. **De onde vem o "motivo"?** O atendimento não tem campo de motivo.
   - Agrupar pelo título, ignorando maiúsculas, acentos e espaços. Sai sem mudar o banco, mas
     títulos escritos de jeitos diferentes contam separado ("treinamento ( Produção )" ×
     "treinamento produção").
   - Criar um cadastro de tipo de atendimento, com um campo novo e obrigatório no atendimento. Fica
     preciso, mas só para os atendimentos lançados depois, e muda o banco.

   *Recomendação:* agrupar pelo título agora e avaliar o cadastro na versão das mudanças de banco.
3. **Domingo entra?** A spec do dia da semana mostra de segunda a domingo.
   *Recomendação:* seguir a mesma, de segunda a domingo, mesmo que domingo fique quase sempre vazio.

## Decisões

- **2026-12-02 (Daniel):** a seção tem janela própria (3, 6 ou 12 meses; padrão 6), e o gráfico
  do dia da semana ([spec de 2026-10-30](../2026-10-30-dashboard-dia-semana-atendimentos/spec.md))
  vem para esta seção, usando a mesma janela (pergunta 1).
- **2026-12-02 (Daniel):** o motivo é o título agrupado, ignorando maiúsculas, acentos e espaços.
  O cadastro de tipo de atendimento fica para avaliar na versão das mudanças de banco (pergunta 2).
- **2026-12-02 (Daniel):** de segunda a domingo, como na spec do dia da semana (pergunta 3).
