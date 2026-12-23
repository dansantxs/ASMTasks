// Caminhos usados pelos testes: a raiz do repositório e a pasta dos casos compartilhados.
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const aqui = path.dirname(fileURLToPath(import.meta.url));

export const RAIZ_REPOSITORIO = path.resolve(aqui, '..', '..', '..');
export const PASTA_CASOS = path.join(RAIZ_REPOSITORIO, 'Testes', 'casos');
export const PASTA_TESTES_FRONTEND = path.resolve(aqui, '..');
