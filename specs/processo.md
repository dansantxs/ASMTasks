# Processo do ASMTasks com a fábrica agêntica

O **como** da fábrica (papéis, etapas, portões, contrato com os subagentes) está na skill
`fabrica:processo` do plugin. Este documento diz o que é próprio do ASMTasks. A configuração
fica em [`.claude/fabrica.json`](../.claude/fabrica.json).

**Decisor:** Daniel. Ele escolhe o marco (G1), aprova spec e design pelo merge do PR (G2), faz o
merge de cada PR (G3) e autoriza cada deploy (G4).

## Onde fica cada coisa

| O quê | Onde |
|---|---|
| Como o sistema funciona hoje, por área (regras com ID) | `specs/dominio/` (são os "requisitos" da fábrica) |
| O quê e como de cada marco novo | `specs/marcos/<marco>-<nome>/` (`spec.md`, `design.md`, `estado.json`, `notas/`) |
| Mudanças feitas antes da fábrica (histórico) | `specs/mudancas/`, no formato antigo (spec + plano) |
| Decisão que vale além de um marco | `specs/adr/` |
| Convenções de código, commit e PR | `specs/convencoes/` |
| Em revisão, marco atual, próximos passos | [`specs/estado.md`](estado.md) |
| Backlog | GitHub Issues, com os rótulos abaixo |
| Comandos de ambiente, deploy e backup | [`GUIA-POWERSHELL.md`](../GUIA-POWERSHELL.md) |

Marcos são numerados em sequência: `M01`, `M02`… A pasta é `specs/marcos/M01-<nome>/`, a branch
da spec é `docs/M01-spec` e a de cada PR da divisão é `feat/M01a-<nome>`, `feat/M01b-<nome>`.

## Transição do fluxo antigo

- As specs em `specs/mudancas/` que já estavam aprovadas viraram issues com o rótulo `marco`, com
  link para a spec antiga. Quando uma delas é escolhida no G1, o analista reescreve a spec no
  formato da fábrica **reaproveitando** os critérios de aceite e as decisões da antiga; a antiga é
  marcada como implementada no fim do marco (`aoConcluirMarco`).
- **Exceção:** os ajustes no Início e no Histórico (`2026-11-17-ajustes-inicio-e-historico`,
  issue #14) terminam pelo fluxo antigo, porque o plano já está pronto.
- As specs de domínio continuam sendo a fonte da verdade. Cada marco termina incorporando nelas
  as regras novas.

## Backlog

Rótulos padrão da fábrica (`marco`, `bug`, `melhoria`, `sugestao`, `producao`, `triagem`) e um
do projeto:

| Rótulo | Uso |
|---|---|
| `banco` | Depende da versão das mudanças de banco ou servidor; essas issues saem juntas |

## Testes

Os testes automatizados seguem o [ADR 0002](adr/0002-testes-automatizados.md) e entram em
`testes` no `.claude/fabrica.json`. Na raiz do repositório:

```bash
dotnet test Backend/ASMTasks-Backend.sln
npm --prefix Frontend run build
npm --prefix Frontend test
```

- **Pré-requisitos:** .NET 9 SDK, Node.js 20.19+ ou 22.12+ (exigência do Vite dos testes) com o `npm ci` em `Frontend`, e o **Docker em
  execução** para os testes de banco (trait `Categoria=Banco`), que sobem sozinhos um SQL Server
  em container e criam um banco novo a partir do `schema.sql`. Não usam o banco de produção nem
  dado pré-existente. Detalhes e a variável `ASMTASKS_TESTES_SQL`: `GUIA-POWERSHELL.md`, seção 8.
- **Onde ficam:** casos das regras em `Testes/casos/<área>/<cenário>.json` (formato em
  `Testes/casos/caso.schema.json`; camada de cada parte do `entao` em `Testes/casos/camadas.json`);
  executor e testes do backend em `Backend/API.Testes/`; do frontend em `Frontend/testes/`.
  Convenções: `specs/convencoes/codigo.md`, seção Testes.
- **CI:** os workflows `backend-ci.yml` e `frontend-ci.yml` rodam os testes depois do build e
  disparam também quando muda `Testes/**`; o check do PR fica vermelho se um teste falha.
- **Coluna Teste dos cenários:** `<camada> · Testes/casos/<área>/<cenário>.json` (camada `backend`,
  `frontend` ou `backend + frontend`); teste de infraestrutura, fora dos casos:
  `Backend/API.Testes/<Arquivo>.cs › <Método>` ou `Frontend/testes/<arquivo>.test.js › <nome>`.
  A verificação manual (tela, passos e data) fica só para o que não tem teste automatizado.

## Versão

A versão (`Frontend/src/versao.js`: `VERSAO_ATUAL` + `CHANGELOG`) **não** muda nos PRs dos
marcos. Cada marco anota a linha de changelog em `specs/estado.md`, e a mudança de versão vai
numa branch própria (`chore/versao-X.Y.Z`), por último, seguindo a regra do topo do arquivo.

## Implantação

O deploy é manual, pelo `GUIA-POWERSHELL.md`, no servidor da empresa. Por isso `deploy` está
vazio no `.claude/fabrica.json` e o `/fabrica:deploy` não é usado por enquanto. O G4 continua
valendo: nada vai para produção sem o Daniel.

## Limites do ambiente na nuvem

Nas sessões do Claude Code na nuvem, `gh issue` e `gh pr` são recusados (só `gh api` funciona).
Os comandos da fábrica que usam esses dois (`/fabrica:roadmap`, `/fabrica:marco`, `/fabrica:pr`)
rodam melhor numa sessão local (VS Code ou terminal). Na nuvem, o orquestrador usa o `gh api`
para a mesma operação.

**Testes na nuvem (exceção ao `testes`).** O script de setup da sessão instala o SDK do .NET 10
(pelo apt; sem o runtime 9) e roda o `npm ci` do frontend; não há daemon do Docker. Ali o
orquestrador roda, no lugar dos comandos de `testes`:

```bash
DOTNET_ROLL_FORWARD=Major dotnet test Backend/ASMTasks-Backend.sln --filter "Categoria!=Banco"
npm --prefix Frontend run build
npm --prefix Frontend test
```

O `DOTNET_ROLL_FORWARD=Major` faz o assembly `net9.0` rodar no runtime 10 e vale **só** nesse
comando (não vai para o `.csproj` nem para o CI). Os testes de banco valem pelo check de CI do
PR: o orquestrador avança das etapas 4 e 5 com esses comandos saindo 0 e só pede o G3 com o
check do backend verde.
