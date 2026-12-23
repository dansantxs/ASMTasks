// Forma em JSON dos itens que montarItensAgrupados devolve (os `grupos`), usada pela saída de
// referência dos Históricos (M01-103, M01-104) e pelo teste que a compara. Datas viram o texto ISO
// (o fuso dos testes é fixo, America/Sao_Paulo) e conjuntos viram listas, na ordem de inserção.
// Gerador (gerar.mjs) e teste usam esta mesma função: mudá-la muda os dois lados.
export function serializarGrupos(grupos) {
  return JSON.parse(
    JSON.stringify(grupos, (_chave, valor) => (valor instanceof Set ? [...valor] : valor)),
  );
}
