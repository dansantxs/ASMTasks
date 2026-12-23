// Leitura dos casos compartilhados (ADR 0002, item 7): Testes/casos/<área>/<cenário>.json,
// o camadas.json e o cadastro-padrao.json.
import fs from 'node:fs';
import path from 'node:path';
import { PASTA_CASOS } from './caminhos';

const lerJson = (arquivo) => JSON.parse(fs.readFileSync(arquivo, 'utf8'));

export const carregarCamadas = () => lerJson(path.join(PASTA_CASOS, 'camadas.json'));

export const carregarCadastroPadrao = () => lerJson(path.join(PASTA_CASOS, 'cadastro-padrao.json'));

/** Todos os casos, em ordem de área e de arquivo, com `area` e `arquivo` (relativo a Testes/casos). */
export function carregarCasos() {
  const areas = fs
    .readdirSync(PASTA_CASOS, { withFileTypes: true })
    .filter((item) => item.isDirectory())
    .map((item) => item.name)
    .sort();

  return areas.flatMap((area) =>
    fs
      .readdirSync(path.join(PASTA_CASOS, area))
      .filter((nome) => nome.endsWith('.json'))
      .sort()
      .map((nome) => ({
        area,
        arquivo: `${area}/${nome}`,
        caso: lerJson(path.join(PASTA_CASOS, area, nome)),
      })),
  );
}
