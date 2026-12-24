# Roteiro do M03e: o tempo do Início antes e depois, com dados reais

Quem faz: Daniel, na máquina local, sobre a cópia já restaurada em M03-06. Nada roda contra a produção. Os
comandos do Docker estão no [GUIA-POWERSHELL.md](../../../../GUIA-POWERSHELL.md), seções 2 e 5. Rode tudo na raiz
do repositório, com o Docker Desktop aberto.

- **Antes:** a `main` antes deste PR, commit `cb1e576` (merge do PR #79).
- **Depois:** a branch `feat/M03e-ranking-do-inicio`.

Por que medir: o ranking passou a ler o histórico das tarefas com movimento no período, e
`ProjetoTarefaHistorico` não tem índice por tarefa (design, D4).

## 1. A cópia dos dados

O `stop` do fim de M03-06 mantém os dados. Suba só o banco:

```powershell
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d sqlserver
docker inspect --format="{{.State.Health.Status}}" asmtasks-sqlserver-1
# repita o último até aparecer: healthy
```

Se a cópia não existe mais, restaure de novo pela seção 1 do [roteiro de M03-06](roteiro-M03-06.md).

**Antes de subir o sistema, confira que o e-mail da cópia está desligado.** O comando desliga e confere. Troque
`SUA_SENHA` pela `DB_PASSWORD` do `.env.dev`:

```powershell
docker exec asmtasks-sqlserver-1 /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "SUA_SENHA" -d ASMTasks -No -Q "UPDATE ConfiguracaoSistema SET SmtpServidor = NULL; SELECT COUNT(*) AS ComEmail FROM ConfiguracaoSistema WHERE SmtpServidor IS NOT NULL; SELECT compatibility_level FROM sys.databases WHERE name = 'ASMTasks';"
```

- `ComEmail` tem de ser zero.
- `compatibility_level` tem de ser 130 ou mais. Se for menor, pare e avise no PR: a consulta nova não roda.

## 2. Antes

**Deixe este roteiro aberto antes de continuar, ou leia-o no GitHub, na branch `feat/M03e-ranking-do-inicio`.** Ele
não existe no commit `cb1e576`: some da pasta com o `git switch` abaixo e volta na seção 3. O roteiro de M03-06
continua lá.

O repositório tem de estar sem mudanças pendentes (`git status`).

```powershell
git fetch origin
git switch --detach cb1e576
git log -1 --oneline
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d --build
```

1. Abra `http://localhost:3000` e entre com um usuário administrador.
2. Abra o Início, sem filtro de colaborador. Aperte F12, vá na aba **Rede** (Network) e filtre por `dashboard?`.
3. Recarregue com F5. Anote o tempo da linha `dashboard?periodo=mesAtual`.
4. Mude o período para **Mês anterior**. Anote o tempo da linha `dashboard?periodo=mesAnterior`.
5. Repita 3 e 4 até ter seis medidas de cada. Descarte a primeira de cada uma, porque o banco ainda está
   carregando os dados, e fique com a do meio das outras cinco.
6. Se aparecer "Erro ao carregar o dashboard. Tente novamente.", ou uma linha `dashboard?` ficar em vermelho ou com
   código 500, anote o período, o código e o tempo até o erro. Cada consulta ao banco tem 30 segundos, e a tela
   tenta de novo sozinha antes de avisar: conte cada linha. Vale também para a primeira medida, a que se descarta.

## 3. Depois, sobre a mesma cópia

Não restaure de novo.

```powershell
git switch feat/M03e-ranking-do-inicio
git log -1 --oneline
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up -d --build
```

Recarregue com Ctrl+F5 e repita os passos da seção 2, com os mesmos programas abertos na máquina.

Aproveite para conferir a regra: com o Início em **Mês anterior**, o ranking "Tarefas Concluídas por Colaborador" tem
de ter os mesmos totais do Resumo da Comissão do mesmo mês, com o tipo **Elaboração** e sem filtros.

## 4. O resultado

| Período | Antes (cb1e576) | Depois (M03e) |
|---|---|---|
| Mês atual | | |
| Mês anterior | | |

Escreva a tabela no PR, com os erros anotados, mesmo que só tenham acontecido uma vez. **Se houver
erro ou tempo estourado no "depois", avise antes de fazer o merge:** se a leitura do histórico do ranking falha, o Início inteiro do
administrador deixa de abrir, e não só o ranking.

Se o Início ficou mais lento a ponto de incomodar, o índice em `ProjetoTarefaHistorico`
vira issue com o rótulo `banco` (design, seção 2); ele não entra neste marco.

## 5. No fim

```powershell
docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev stop
```
