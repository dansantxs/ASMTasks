// Infraestrutura dos testes que dá para conferir em código (ADR 0002, item 7, último parágrafo):
// o CI roda a suíte (M01-02) e o comando dela está na fábrica e no processo (M01-05).
import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { RAIZ_REPOSITORIO } from './casos/caminhos';

const ler = (...partes) => fs.readFileSync(path.join(RAIZ_REPOSITORIO, ...partes), 'utf8');

describe('infraestrutura dos testes', () => {
  it('M01-02 · o CI do frontend roda npm test depois do build e dispara em todo PR', () => {
    const workflow = ler('.github', 'workflows', 'frontend-ci.yml');
    expect(workflow).toMatch(/run: npm test/);
    expect(workflow.indexOf('run: npm run build')).toBeLessThan(workflow.indexOf('run: npm test'));
    // Todo PR dispara o check (o ruleset da main o exige): o pull_request não tem filtro de pastas.
    // O push continua filtrado por Frontend/** e Testes/**.
    expect(workflow).toMatch(/^ {2}pull_request:\s*$/m);
    expect(workflow).not.toMatch(/pull_request:\s*\n\s+paths:/);
    expect(workflow.match(/- 'Testes\/\*\*'/g)?.length).toBe(1);
    expect(workflow.match(/- 'Frontend\/\*\*'/g)?.length).toBe(1);
    expect(workflow).not.toContain('continue-on-error');
  });

  it('M01-05 · o comando da suíte está em testes do .claude/fabrica.json', () => {
    const fabrica = JSON.parse(ler('.claude', 'fabrica.json'));
    expect(fabrica.testes).toEqual([
      'dotnet test Backend/ASMTasks-Backend.sln',
      'npm --prefix Frontend run build',
      'npm --prefix Frontend test',
    ]);
  });

  it('M01-05 · a seção Testes do specs/processo.md diz como rodar a suíte e não diz mais que não há testes', () => {
    const processo = ler('specs', 'processo.md');
    const secao = processo.split(/^## /m).find((trecho) => trecho.startsWith('Testes'));
    expect(secao).toBeDefined();
    expect(secao).toContain('dotnet test Backend/ASMTasks-Backend.sln');
    expect(secao).toContain('npm --prefix Frontend test');
    expect(processo).not.toMatch(/não há projeto de testes/i);
  });
});
