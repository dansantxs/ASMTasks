# Notas do desenvolvedor: M03c (cálculo e endpoint da Comissão no servidor)

Data: 24/12/2026. Branch `feat/M03c-calculo-da-comissao`. Cenário: M03-01.

## Premissas e decisões técnicas

- **SQL sem mudança.** O endpoint usa as consultas que a tela já usa. Pular as somas de tempo e incluir o último
  segundo ("Decisões de implementação" do design) entram com quem precisa: M03d (P5) e M03e.
- **Onde entram P4 e P5:** comentários em `MontagemDeItens.ItemDaTarefa` (a escolha da `referencia`) e em
  `RelatoriosController.ObterComissao` (o fim do período).
- **Parâmetros como texto** (`RelatorioComissaoRequest`), lidos por `OpcoesDaComissao.Ler`: com `DateTime?` e
  `int?` o ASP.NET responderia em inglês e sem `{ erro }`. Data só em `AAAA-MM-DDTHH:mm:ss`, sem fuso, de 1753 em
  diante. Início depois do fim não é erro: o relatório sai vazio, como hoje.
- **Fora da tradução, por não ter uso no servidor:** `somenteConcluidas` (sempre ligado na Comissão; os Históricos
  pedem no M03f), `participantesIds`, os ids das linhas, a data formatada (é da tela) e o cadastro de clientes (o
  nome já vem nos eventos, do mesmo cadastro). A observação vazia vem null; a tela escreve um espaço no lugar.
- **COM-12, terceiro passo (#58):** o evento sempre tem colaborador, também no tipo do C#. Não foi escrito; um
  comentário aponta a issue.
- **Atendimento reconcluído em outro mês (#59):** reproduzido como está.
- **Data de cadastro nos casos:** sem `dataCadastro`, o montador do banco gravava a hora da montagem, posterior aos
  eventos. Ela virava a data de conclusão do item, que desempata a ordem, e M01-31, M01-48 e M01-51 falhariam pela
  API. Agora vale a data do primeiro evento (`MontadorDeCadastro.DataDeCadastro`). Nenhum `entao` mudou.
- **Exibição do nome do cliente (M01-50):** o teste da API grava a configuração por `PUT api/configuracoessistema`.
- **Ordem no teste da API:** o endpoint novo é chamado antes do recorte antigo, para concluir sozinho os
  agendamentos vencidos.

## Comparação das duas implementações

Dados aleatórios, com script fora do repositório: empates de horário, reaberturas, passagens sem responsável, etapa
sem nome, renomeada ou de mesma ordem, sem etapa final, volta ao Atendimento, homônimos, nomes com acento, espaço e
pontuação, e atendimentos. 7.500 cenários (três
sementes), 5 combinações de opções em cada um: 37.500 relatórios, com cerca de 102 mil itens, e nenhuma diferença.
Com a regra de P4 ou a ordem das linhas alterada de propósito, o script acusa centenas de diferenças.

## Achados, sem mudança

- **Empate completo:** `relatorio-historico` ordena só pela data. Dois itens do mesmo cliente, concluídos no mesmo
  instante, podem trocar de lugar entre duas consultas, na tela e no endpoint.
- **Custo da leitura:** `AtendimentosDAO.ObterTodosAsync` faz três consultas por atendimento, de todos os períodos. A
  tela hoje a chama uma vez ao abrir; com o endpoint, será a cada troca de filtro. Medir ou enxugar no M03d.
- **Horário de verão:** a tela calcula a duração agendada no fuso do navegador, e o servidor pela diferença das horas
  gravadas. Só difere num atendimento que atravesse uma virada, o que não ocorre no Brasil desde 2019.

## Não verificado na nuvem

Sem Docker, não rodaram os casos pela API com banco, a gravação da configuração, o agendamento vencido, o filtro de
cliente e o 400 pela API completa. Ficam para o CI do PR. Só o endpoint, sem banco, foi conferido por HTTP: 400 com
`{ erro }` e parâmetro em branco aceito.
