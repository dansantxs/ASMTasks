// Um teste por caso de Testes/casos que tem parte do `entao` conferida pelo frontend (camadas.json).
// O nome do teste sai do caso (ADR 0002, item 9).
import { describe, expect, it } from 'vitest';
import { carregarCamadas, carregarCasos } from './casos/carregar';
import { nomeDoTeste } from './casos/nome';
import { partesDaCamada, verificarCaso } from './casos/executor';

const camadas = carregarCamadas();
const doFrontend = carregarCasos().filter(({ caso }) => partesDaCamada(caso, camadas, 'frontend').length > 0);
const areas = [...new Set(doFrontend.map(({ area }) => area))];

for (const area of areas) {
  describe(`Testes/casos/${area}`, () => {
    for (const { caso, area: daArea } of doFrontend) {
      if (daArea !== area) continue;
      it(nomeDoTeste(caso), async () => {
        expect(await verificarCaso(caso, camadas)).toEqual([]);
      });
    }
  });
}
