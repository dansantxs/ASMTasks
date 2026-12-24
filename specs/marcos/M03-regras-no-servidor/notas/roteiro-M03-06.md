# Roteiro de M03-06: a Comissão na versão anterior e na nova, com dados reais

Quem faz: Daniel, na máquina local, com um backup de produção que já exista. Nada roda contra a produção.
Os comandos do Docker e do restore estão no [GUIA-POWERSHELL.md](../../../../GUIA-POWERSHELL.md), seções 2
e 5. Rode tudo na raiz do repositório, com o Docker Desktop aberto.

- **Versão anterior:** a 1.15.0, commit `982f44f` (merge do PR #70; o repositório não tem tags).
- **Versão nova:** a branch `feat/M03d-tela-da-comissao`.
- As duas mostram "v1.15.0" no menu, porque a versão só muda no fim. Confira qual está aberta com
  `git log -1 --oneline` antes de cada build.

## 1. A cópia dos dados

O backup tem de ser posterior ao fim do último dos três meses. O restore **substitui** o banco `ASMTasks`
da sua máquina.

```powershell
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev stop
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d sqlserver
docker inspect --format="{{.State.Health.Status}}" asmtasks-sqlserver-1
# repita o último até aparecer: healthy

cd Backend\Database
.\restore-local.ps1 -BakPath "C:\Users\voce\Downloads\backup_prod.bak"
cd ..\..
```

**Antes de subir o sistema, desligue o e-mail da cópia.** O backup traz o servidor de e-mail de produção, e
o backend mandaria os lembretes de atendimento aos colaboradores de verdade. Troque `SUA_SENHA` pela
`DB_PASSWORD` do `.env.dev`; o resultado tem de ser zero:

```powershell
docker exec asmtasks-sqlserver-1 /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "SUA_SENHA" -d ASMTasks -No -Q "UPDATE ConfiguracaoSistema SET SmtpServidor = NULL; SELECT COUNT(*) AS ComEmail FROM ConfiguracaoSistema WHERE SmtpServidor IS NOT NULL;"
```

## 2. A versão anterior

O repositório tem de estar sem mudanças pendentes (`git status`).

```powershell
git fetch origin
git switch --detach 982f44f
git log -1 --oneline
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d --build
```

Abra `http://localhost:3000`, entre com o seu usuário de produção e vá em Relatórios › Comissão. Para cada
um dos **três últimos meses fechados** (primeiro ao último dia):

1. Deixe "Elaborado por" e "Cliente" em "Todos", todas as colunas marcadas e "Ordenar por" em "Cliente", ▲.
2. Em "Tipo", escolha **Elaboração**. Na visão **Detalhada**, espere a tabela e clique em "Exportar Excel".
3. Mude a visão para **Resumo (total)**, com "Totalizar por" em "Elaboração", e exporte de novo.
4. Repita 2 e 3 com o tipo **Atendimentos** e com o tipo **Aprovação** (neste, "Totalizar por" não aparece).

São 18 arquivos. O nome é sempre `relatorio-comissao.xlsx`: renomeie cada um, por exemplo
`2026-11 elaboracao resumo ANTES.xlsx`.

## 3. A versão nova, sobre a mesma cópia

Não restaure de novo: o banco fica no volume do Docker.

```powershell
git switch feat/M03d-tela-da-comissao
git log -1 --oneline
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d --build
```

Recarregue a página com Ctrl+F5 e repita os passos da seção 2, com `DEPOIS` no nome.

## 4. A comparação

Para cada par, copie as duas planilhas para uma pasta de trabalho só, nas abas `ANTES` e `DEPOIS`. Numa
terceira aba, em A1, escreva a fórmula abaixo e arraste até a coluna D e a última linha:

```
=SE(ANTES!A1=DEPOIS!A1;"";"DIFERENTE")
```

- A linha 2 (data de emissão) é sempre diferente. O resto tem de sair em branco.
- Comece pelo **Resumo**: total e horas por colaborador. Depois veja a **Detalhada**, que mostra qual item
  mudou. Um item a mais ou a menos desloca as linhas de baixo: ache a primeira diferença e alinhe.

## 5. As diferenças esperadas

Só estas duas. Anote o cliente, a tarefa e o mês de cada uma.

**P4 (M03-09): a volta ao Atendimento não dá crédito.** Só no tipo Elaboração do Resumo; na Detalhada,
também na linha deduzida do tipo Aprovação.

No Excel da Detalhada, procure o item que tem **estas duas linhas**. Exemplo: a tarefa passou pela Análise
com Caio e voltou ao Atendimento, onde ficou com Bia.

| Linha do item | Etapa | Colaborador | Observação na ANTES | O que muda na DEPOIS |
|---|---|---|---|---|
| A volta ao Atendimento | `—` | Bia | em geral vazia | nada: a linha continua igual |
| A elaboração deduzida | `Elaboração` | Bia | `Sem passagem pela elaboração — creditado pela etapa —` | colaborador Caio, data da passagem dele e observação `Sem passagem pela elaboração — creditado pela etapa Análise` |

- O sinal de P4 é a observação da linha `Elaboração` terminar em "creditado pela etapa —" na ANTES. Só a
  linha `—` não basta: sem aquela observação, o item não muda.
- No tipo Elaboração, se a outra etapa foi de outra pessoa, o item vai para a seção dela: no Resumo, 1 a
  menos para Bia e 1 a mais para Caio, com as horas junto. Se foi da mesma pessoa, só a linha deduzida muda.
- Se nenhuma outra passagem teve responsável, a tarefa sai do relatório no tipo Elaboração.

**P5 (M03-11): o último segundo do mês entra inteiro.** Nos tipos Elaboração e Aprovação.

- Uma tarefa só na versão nova, levada à etapa final no último dia do mês às 23:59 (no último segundo). Na
  anterior ela não aparecia em mês nenhum.
- Muito raro: uma tarefa já concluída que saiu da etapa final nesse mesmo segundo deixa de contar no mês.

No tipo **Atendimentos** não se espera diferença nenhuma.

Qualquer outra diferença é erro: mande o par de arquivos e o nome da tarefa ou do atendimento no PR.

## 6. No fim

```powershell
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev stop
```

Escreva o resultado na coluna Teste de M03-06: a data do backup, os três meses, "sem diferença" ou a lista
das diferenças de P4 e P5. A cópia serve também para medir o tempo do Início no M03e.
