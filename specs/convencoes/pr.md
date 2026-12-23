# Convenções de PR

**Título:** como um commit (`<tipo>: <resumo>`), com o marco na frente quando houver:
`feat(M01a): projeto de testes do backend`.

**Descrição**, nesta ordem:

```markdown
<Uma ou duas frases: o que muda para quem usa.>

**Marco:** M01 · PR a da divisão · issue #N
**Cenários:** M01-01, M01-02, M01-03

## O que mudou
- <item, por camada: banco, backend, frontend>

## Como foi verificado
- <builds; testes; ou a verificação manual de cada cenário: tela, passos>

## Ressalvas do revisor
- <ou "nenhuma">

## Banco
- <script de migração a rodar, ou "sem mudança no banco">

Closes #N   <!-- só no último PR do marco -->
```

- Nada inventado: cada item está no diff, na spec, no design ou no parecer do revisor.
- PR de spec e design (G2): título `docs(M01): spec e design de <nome>`, descrição com o objetivo,
  os cenários e cada D com a recomendação.
- Merge só pelo Daniel.
