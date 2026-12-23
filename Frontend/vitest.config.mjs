// Testes do frontend (ADR 0002, item 2): Vitest em ambiente node, sem navegador.
// Os testes ficam em testes/, fora de src/, para não entrarem no build do Next.
import { fileURLToPath } from 'node:url';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  test: {
    environment: 'node',
    include: ['testes/**/*.test.js'],
    // O relatório formata datas no fuso local; o servidor e o banco rodam neste fuso.
    env: { TZ: 'America/Sao_Paulo' },
  },
});
