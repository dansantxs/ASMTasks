# Notas do desenvolvedor: M03d (a tela da Comissão usa o servidor; período padrão, P4 e P5)

Data: 24/12/2026. Branch `feat/M03d-tela-da-comissao`. Cenários: M03-02, 03, 05, 06, 09, 11 e 12.

## Premissas e decisões técnicas

- **P5:** parâmetro novo `antesDe`, exclusivo, nas duas consultas de histórico (`ObterRelatorioHistoricoAsync` e
  `ObterHistoricoStatusRelatorioAsync`). A Comissão passa `OpcoesDaComissao.AntesDe`, um segundo depois do fim;
  quem não o passa mantém `<= dataFim`. O M03e pode passar o fim do ranking, que já é exclusivo.
- **P5 só muda as tarefas.** `ProjetoTarefaHistorico.DataHoraAcao` é `datetime` e guarda a fração.
  `AtendimentoHistoricoStatus.DataHoraAcao` é `datetime2(0)` e arredonda ao gravar: o atendimento concluído em
  30/11 às 23:59:59,5 é gravado como 01/12 às 00:00:00 e conta em dezembro, antes e depois deste PR.
- **P4:** a passagem sem etapa só dá crédito se for o "Reservado". Vale nos dois passos de COM-11: a tarefa cuja
  única passagem com responsável foi o Atendimento sai do relatório (COM-05). `EtapaId` do histórico não tem
  chave estrangeira, então apagar uma etapa não o deixa nulo.
- **Leitura dos atendimentos:** `ConcluirVencidosAsync` e depois `ObterDasConclusoesAsync`, uma consulta com só os
  atendimentos que têm conclusão no período. `ObterTodosAsync` e `ObterPorIdAsync` não mudaram de comportamento:
  só passaram a usar o mesmo `LerAtendimento`.
- **`IRelogio`** (`Regras/Relogio.cs`) dá só o dia, e quem o lê é o controller. No Início ele vale para o período e
  a tendência; os indicadores "de hoje" continuam com o `GETDATE()` do SQL.
- **Tela:**
  - as opções vão junto com a resposta, para os títulos acompanharem o relatório mostrado enquanto o próximo não
    chega. Nesse intervalo aparece "Atualizando..." e as exportações ficam desabilitadas: o arquivo sairia com os
    filtros novos no cabeçalho e os dados antigos;
  - só as datas esperam 400 ms; os outros filtros buscam na hora;
  - se o período padrão falha, a tela só busca com as duas datas válidas (`periodoParaBuscar`, em
    `regrasComissao.js`) e avisa isso na tabela. Uma data só, ou com o ano incompleto, iria como "sem limite". Com o
    padrão carregado, apagar uma data continua sendo "sem limite" (devolução 1);
  - com erro, os dados anteriores saem da tela, para não serem lidos como o resultado dos filtros novos.
- **`apresentacaoComissao.js`** tem as colunas, os textos e as linhas do PDF e do Excel, em funções puras.
  `formatarHoras` veio de `useItensAgrupados.js`, onde só a Comissão a usava.
- **M01-49:** `Frontend/testes/variacoesDoRelatorio.test.js` conferia o executor que gerava o relatório no
  frontend. Os três testes foram para `RelatorioDeComissaoTestes.cs`.
- **Recorte (`servidor`) dos casos:** continua lido pelos endpoints dos Históricos. Nas tarefas o fim vai em `.997`,
  o último valor da coluna `datetime` antes do segundo seguinte, a mesma janela da Comissão. Nos atendimentos, sem
  fração na coluna, vai o fim da tela (devolução 1).
- **`compararCredito`** (M03-09, M03-11 e M03-12) lê também `GET api/dashboard?periodo=mesAnterior`: o cenário
  fala dos dois lugares, e o ranking em SQL já dá o esperado nos três.

## Comparação com o cálculo antigo (M03-05)

Antes de mexer na página, uma cópia do frontend foi guardada fora do repositório, e dela saíram as linhas do PDF e
do Excel de todos os casos `gerarComissao` e do M03-05, com as opções combinadas. As mesmas gerações passaram pelo
cálculo do servidor e por `apresentacaoComissao.js`: 3.850 comparações, sem diferença. Foi descontada a data da
linha "Atendimento" nos casos sem `dataCadastro`, que só o montador do backend preenche. As do M03-05 estão em
`entao.exportacoes`; não regere.

No Chromium, com a API simulada e o relógio fixo, a página antiga e a nova exportaram cinco situações: Detalhada,
Detalhada por data decrescente, Resumo, Resumo por aprovação e tipo Aprovação. O texto da tabela, a planilha do
`.xlsx` e o PDF (sem o identificador e a data de criação) saíram iguais.

## Achado no roteiro de M03-06

O backup de produção traz o servidor de e-mail, e o backend local mandaria lembretes aos colaboradores. O roteiro
desliga o e-mail da cópia antes de subir o sistema. O GUIA-POWERSHELL.md, seção 5, não avisa disso.

## Não verificado na nuvem

Sem Docker, os testes com banco não rodaram: o SQL novo, o ranking de M03-09, M03-11 e M03-12, os 401 e o período
padrão pela API ficam para o CI do PR. M03-06 é do decisor (`roteiro-M03-06.md`).
