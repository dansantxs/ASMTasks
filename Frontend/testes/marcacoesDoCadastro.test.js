// Marcações do cadastro (ETP-22, ETP-23) nas telas de Etapas e de Setores.
import { expect, it } from 'vitest';
import { conflitoDeMarcacoes, etapaDaApi, etapaParaApi, faltaEtapaDeElaboracao } from '@/app/cadastros/etapas/utils/marcacoesDaEtapa';
import { setorDaApi, setorParaApi } from '@/app/cadastros/setores/utils/setorDaApi';

const etapa = (ativo, ehEtapaElaboracao) => etapaDaApi({ id: 1, nome: 'E', ativo, ehEtapaElaboracao });

it('ETP-22 · M04-08 · a tela avisa quando nenhuma etapa ativa está marcada como de elaboração', () => {
  expect(faltaEtapaDeElaboracao([])).toBe(true);
  expect(faltaEtapaDeElaboracao([etapa(true, false)])).toBe(true);
  expect(faltaEtapaDeElaboracao([etapa(true, false), etapa(false, true)])).toBe(true);
  expect(faltaEtapaDeElaboracao([etapa(true, false), etapa(true, true)])).toBe(false);
});

it('ETP-22 · M04-06 · o formulário recusa a elaboração junto com a final ou com a de teste', () => {
  const marcar = (dados) => conflitoDeMarcacoes({ isElaborationStage: true, ...dados });
  expect(marcar({ isFinalStage: true })).toBe('A etapa de elaboração não pode ser também a etapa final.');
  expect(marcar({ isTestStage: true })).toBe('A etapa de elaboração não pode ser também a etapa de teste.');
  expect(marcar({})).toBeNull();
  expect(conflitoDeMarcacoes({ isFinalStage: true })).toBeNull();
});

it('M04-09 · abrir e salvar sem mexer mantém as marcações da etapa e do setor', () => {
  for (const marca of ['ehEtapaFinal', 'ehEtapaTeste', 'ehEtapaElaboracao']) {
    const enviado = etapaParaApi(etapaDaApi({ id: 1, nome: 'E', descricao: 'd', ativo: true, [marca]: true }));
    expect(enviado).toEqual({ nome: 'E', descricao: 'd', ehEtapaFinal: false, ehEtapaTeste: false, ehEtapaElaboracao: false, [marca]: true });
  }
  for (const ehSetorTeste of [true, false])
    expect(setorParaApi(setorDaApi({ id: 1, nome: 'S', descricao: 'd', ativo: true, ehSetorTeste }))).toEqual({ nome: 'S', descricao: 'd', ehSetorTeste });
});
