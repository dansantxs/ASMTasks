# Apelido do colaborador

- **Status:** aprovada (2026-12-02)
- **Pedido por:** Daniel, 2026-12-02
- **Branch:** `feat/colaborador-apelido`
- **Versão:** <!-- preencher ao implementar -->
- **Specs de domínio afetadas:** nenhuma escrita trata do nome exibido; `dominio/comissao.md` só
  é citada (os relatórios mostram o nome)

## Contexto

As telas mostram o nome completo do colaborador, como está no cadastro. Nomes longos ocupam espaço
nos cartões do Kanban, nas listas e nos relatórios, e nem sempre são como as pessoas se chamam no
dia a dia.

## Comportamento esperado

O cadastro de colaborador ganha o campo **Apelido**. Onde o sistema mostra quem é o colaborador,
mostra o apelido; sem apelido, mostra o nome, como hoje.

## Critérios de aceite

### Cadastro

- **CA-1.** O cadastro de colaborador tem o campo **Apelido**, opcional, com até 50 caracteres.
- **CA-2.** Espaços no começo e no fim são removidos; um apelido só de espaços é tratado como vazio.
- **CA-3.** Dois colaboradores não podem ter o mesmo apelido (sem diferenciar maiúsculas e acentos),
  para ninguém ser confundido nas listas. Também não pode ser igual ao nome de **outro**
  colaborador. O sistema recusa com uma mensagem que diz com quem conflita.
- **CA-4.** A lista e os cartões do cadastro de colaboradores mostram o nome completo e, abaixo, o
  apelido, para dar para achar a pessoa pelos dois. A busca encontra por nome e por apelido.

### Onde o apelido aparece

- **CA-5.** Em todas as telas que mostram o colaborador, aparece o apelido; sem apelido, o nome.
  Inclui: Kanban (cartão, filtros, diálogos de mover, de pausar e da tarefa), linha do tempo da
  tarefa, Início (indicadores, rankings, carga, listas ao passar o mouse), Projetos, Atendimentos e
  agenda, relatórios (Comissão e Histórico, na tela e nas exportações) e o nome no topo da tela.
- **CA-6.** Os seletores de colaborador mostram o apelido, ordenam por ele e buscam por apelido e
  por nome. Exemplo: Daniel dos Santos com apelido "Dani" aparece como "Dani" e é achado digitando
  "dani" ou "santos".
- **CA-7.** Mudar o apelido muda a exibição em todo lugar, inclusive no histórico antigo: o
  histórico guarda quem fez, não o nome escrito.
- **CA-8.** Os relatórios ordenados por colaborador ordenam pelo nome exibido (apelido ou nome).

## Fora de escopo

- Login com o apelido.
- Apelido para clientes.
- Documentos que exigem o nome completo, se vierem a existir (contrato, recibo).

## Perguntas em aberto

1. **Nas exportações (PDF e Excel) da Comissão vai o apelido ou o nome completo?** A Comissão pode
   servir de base para pagamento, e aí o nome completo é mais seguro.
   *Recomendação:* apelido na tela e nome completo nas exportações da Comissão. As exportações do
   Histórico usam o apelido, como a tela.
2. **Precisa de coluna nova no banco.** *Recomendação:* não esperar a versão das mudanças de banco.
   É só uma coluna opcional, sem dado a migrar, e o script vem junto da mudança.

## Decisões

- **2026-12-02 (Daniel):** as exportações da Comissão usam o nome completo; a tela da Comissão,
  o Histórico (tela e exportações) e o resto do sistema usam o apelido (pergunta 1).
- **2026-12-02 (Daniel):** não espera a versão das mudanças de banco; o script da coluna vem junto
  da mudança (pergunta 2).
