# Notas do desenvolvedor: M03a (mover conferido no servidor)

Data: 24/12/2026. Branch `feat/M03a-mover-no-servidor`. Cenários: M03-26 a M03-45.

## Premissas e decisões técnicas

- **Quem abre a transação:** o controller (`ProjetosController.MoverEmTransacaoAsync`), que lê pelo DAO, chama
  a função pura e grava pelo DAO (ADR 0003, item 1). Sair sem `CommitAsync` (recusa ou exceção) desfaz tudo.
- **Trava:** `WITH (UPDLOCK, ROWLOCK)` na leitura de `ProjetoTarefa`, com o isolamento padrão (READ COMMITTED).
  O segundo pedido espera e é conferido contra o que o primeiro gravou. A hora gravada é lida depois da trava.
- **Eventos do histórico (ETP-05) na função pura.** A `RegrasDeMover.Mover` devolve também a lista de eventos,
  que antes era montada no controller. A ordem e o conteúdo não mudam; assim M03-30 é conferido sem banco.
- **Recusa sem HTTP:** a função devolve um motivo (`NaoEncontrada`, `SemPermissao`, `EscolhaInvalida`), e o
  controller traduz para 404, 403 e 400.
- **Atendimento para Atendimento por quem não é administrador:** ETP-15 não se aplica, porque a tarefa não sai
  nem é devolvida (tabela da D5). ETP-03 continua valendo e ETP-04 tira o responsável, se houver. A tela não
  envia esse pedido.
- **Fora do teste, responsável que não existe** continua dando o erro inesperado de hoje (chave estrangeira):
  a spec só trata dele em ETP-07 (M03-36).
- **Mesma etapa, mesmo responsável e cronômetro aberto** continua fechando o cronômetro sem gravar nada
  (achado do arquiteto, fora do escopo).
- **Casos:** parte `codigo` no `mover` (a do `trocarResponsavel` fica para o M03b) e a palavra `inexistente`
  em `quando.responsavel`, para M03-36. No caso M01-62 só o `$comentario` mudou, porque dizia que o servidor
  não força ETP-04.

## Para o M03b

- `TrocarColaborador` pode usar `ObterTarefaComTravaAsync`, `ObterColaboradorEscolhidoAsync`, `EhEtapaTesteAsync`,
  `RespostaDaRecusa` e as funções privadas de `RegrasDeMover` (`PodeAlterar`, `PodeFicarNoTeste`).
- O comentário do topo de `trocarVarias.js` e "A troca de responsável ainda confere só ETP-03", em
  "Onde está no código" de `etapas-e-fluxo.md`, deixam de valer lá.

## Não verificado na nuvem

Sem Docker, os casos pela API com banco não rodaram: o SQL novo, a transação, a trava e os códigos HTTP só são
conferidos no CI do PR. Não há teste automatizado de dois pedidos ao mesmo tempo (a spec não tem esse cenário
neste PR).
