/**
 * A planilha do "Exportar Excel" dos dois Históricos (issue #82), em função pura, sem React.
 *
 * `cabecalho`: os textos do topo (título, emissão, filtros...), cada um mesclado na largura das colunas.
 * `colunas`: { id, label } das colunas visíveis. `celula(linha, coluna)`: o texto de uma célula.
 * `blocos`: { titulos, linhas }, um por tarefa ou atendimento na visão Agrupada; na Detalhada, um só, sem título.
 * Devolve `linhas`, para o aoa_to_sheet, e `mesclas`, para o '!merges'.
 */
export function planilhaDoHistorico({ cabecalho, colunas, blocos, celula, rodape }) {
  const linhas = [
    ...cabecalho.map((texto) => [texto]),
    [],
    colunas.map((coluna) => coluna.label),
    ...blocos.flatMap(({ titulos = [], linhas: doBloco }) => [
      ...titulos.map((titulo) => [titulo]),
      ...doBloco.map((linha) => colunas.map((coluna) => celula(linha, coluna) ?? '')),
    ]),
    [],
    ...rodape.map((texto) => [texto]),
  ];
  const ultima = colunas.length - 1;
  const mesclas = ultima > 0 ? cabecalho.map((_, r) => ({ s: { r, c: 0 }, e: { r, c: ultima } })) : [];
  return { linhas, mesclas };
}
