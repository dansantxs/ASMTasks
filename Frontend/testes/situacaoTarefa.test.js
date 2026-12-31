// ETP-09 e ETP-22: a tela mostra "Reservado" pelo que o servidor devolve em `ehEtapaElaboracao`, nunca pelo nome.
import { describe, expect, it } from 'vitest';
import { ehReservado, rotuloEtapa } from '@/utils/situacaoTarefa';

describe('Reservado no Início e no projeto', () => {
  it('ETP-09, ETP-22 · M04-14 · vale a marcação da etapa, com qualquer nome, até o primeiro início', () => {
    const naElaboracao = { ehEtapaElaboracao: true, elaboracaoJaIniciada: false };
    expect(ehReservado(naElaboracao)).toBe(true);
    expect(rotuloEtapa('Programação', naElaboracao)).toBe('Reservado');
    expect(rotuloEtapa('Programação', { ...naElaboracao, elaboracaoJaIniciada: true })).toBe('Programação');
  });

  it('ETP-22 · M04-15 · a etapa sem a marcação não fica reservada, mesmo chamada Desenvolvimento de testes', () => {
    const emOutra = { ehEtapaElaboracao: false, elaboracaoJaIniciada: false };
    expect(ehReservado(emOutra)).toBe(false);
    expect(rotuloEtapa('Desenvolvimento de testes', emOutra)).toBe('Desenvolvimento de testes');
    // Atendimento: sem etapa e sem a marcação.
    expect(ehReservado({})).toBe(false);
  });
});
