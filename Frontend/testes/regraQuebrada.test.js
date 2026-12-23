// M01-03: com uma regra coberta quebrada de propósito, pelo menos um teste falha e o nome dele
// mostra o ID da regra e do cenário. A quebra é feita pela injeção do executor (design do M01,
// "Executores"): motivoParaNaoMover passa a deixar qualquer pessoa mover (ETP-03).
import { describe, expect, it } from 'vitest';
import { carregarCamadas, carregarCasos } from './casos/carregar';
import { partesDaCamada, verificarCaso } from './casos/executor';
import { nomeDoTeste } from './casos/nome';

const QUALQUER_UM_MOVE = { motivoParaNaoMover: () => null };

describe('regra quebrada de propósito', () => {
  const camadas = carregarCamadas();
  const casosEtp03 = carregarCasos()
    .map(({ caso }) => caso)
    .filter((caso) => caso.regras.includes('ETP-03') && caso.quando.acao === 'arrastar')
    .filter((caso) => partesDaCamada(caso, camadas, 'frontend').length > 0);

  it('M01-03 · com ETP-03 deixando qualquer pessoa mover, um caso falha com a regra e o cenário no nome', () => {
    expect(casosEtp03.length).toBeGreaterThan(0);
    // Com a regra de verdade, os casos passam.
    expect(casosEtp03.filter((caso) => verificarCaso(caso, camadas).length > 0)).toEqual([]);

    const falham = casosEtp03.filter((caso) => verificarCaso(caso, camadas, { regras: QUALQUER_UM_MOVE }).length > 0);
    expect(falham.length).toBeGreaterThan(0);
    for (const caso of falham) {
      const nome = nomeDoTeste(caso);
      expect(nome).toContain('ETP-03');
      expect(nome).toContain(caso.cenario);
    }
  });
});
