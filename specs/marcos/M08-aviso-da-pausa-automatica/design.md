# Design — M08: Aviso da pausa automática

Spec: [spec.md](spec.md). Processo: skill `fabrica:processo`, §3.3. Issue #30.

## 1. Decisões

- **Servidor:** `GET projetos/tarefas/minha-atual` devolve `pausaAutomaticaEm` e `pausaAutomaticaMotivo` ("expediente" ou
  "sessao"), pela mesma conta da rotina (`LimiteDaTarefa`). Banco: nada muda.
- **Tela:** `useAvisoDePausa`, no cronômetro, que existe em todas as telas; as regras ficam em `utils/avisoDePausa.js`, sem
  navegador. Com tarefa em andamento, a consulta de 20 segundos continua com a aba em segundo plano.
- **Uma vez só:** a chave do aviso fica no `localStorage`. A aba visível avisa primeiro; a oculta espera 5 segundos.
- **Pausa feita:** a tela lê o histórico da tarefa que saiu de andamento, para não confundir com a pausa manual. O texto da
  observação é o mesmo dos dois lados, e o M08-01 quebra se ele mudar no servidor.
- **Toaster próprio no layout** (`avisos`): o Início e os relatórios não têm o das outras telas.
- **Notificação do navegador:** a que já existe para os atendimentos. O navegador só a permite em HTTPS (#26).

## 2. Divisão em PRs

| PR | Entrega | Cenários |
|---|---|---|
| M08a | Spec, consulta, avisos, testes e spec de domínio | M08-01 a M08-05 |

O servidor sobe antes da tela, como sempre. Com o servidor anterior, a tela só não avisa.
