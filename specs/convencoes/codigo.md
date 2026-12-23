# Convenções de código

## Geral

- Texto de interface, comentários e mensagens de erro em português.
- Regra de negócio implementada cita o ID da regra num comentário (`// COM-10: ...`). Quando
  houver testes, o ID vai também no nome do teste.
- Antes de mexer numa regra, ler a spec de domínio da área (`specs/dominio/`). Se o código
  divergir dela, apontar a divergência em vez de corrigir em silêncio para um dos lados.
- Etapa e setor reconhecidos pelo nome são frágeis: não crie dependência nova de nome. Se for
  inevitável, registre em "Dependências do cadastro" da spec de domínio.

## Backend (`Backend/API`)

- ASP.NET (.NET 9), sem ORM: Controller → DAO em `DB/DAOs` (ADO.NET, SQL sempre parametrizado)
  → DTO em `DTOs`. Modelos e validação de cadastro em `Models`.
- Erro inesperado responde por `RespostaDeErro.Inesperado`, com a ação em português.
- Permissão conferida no controller (responsável ou administrador), com 403 e mensagem que explica.
- Mudança de banco: script de migração em `Backend/Database` e `schema.sql` atualizado no mesmo PR.

## Frontend (`Frontend/src`)

- Next.js (App Router). Cada tela em `app/<tela>/`, com as chamadas à API em `app/<tela>/api/`.
- Dados do servidor com React Query (`useQuery`/`useMutation`), chaves de query nomeadas pela tela.
- Nome do cliente sempre pelos utilitários de `utils/nomeCliente.js`, conforme a configuração.
- Componentes de formulário em `components/ui/form/` (por exemplo, `combobox`).
- Preferência guardada no navegador (`localStorage`) sempre com valor padrão quando não existir.

## Build

Os dois builds precisam passar antes do PR (é o que o CI roda):

```bash
dotnet build Backend/ASMTasks-Backend.sln
```

```bash
npm --prefix Frontend run build
```
