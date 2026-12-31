import { describe, expect, test } from 'vitest';
import {
  avisoAntesDaPausa,
  avisoDaPausaFeita,
  pausaEstaProxima,
  reservarAviso,
  textoDaPausaProxima,
} from '@/utils/avisoDePausa';

const TAREFA = {
  id: 7,
  titulo: 'Boleto',
  dataHoraInicio: '2026-11-03T14:00:00',
  pausaAutomaticaEm: '2026-11-03T18:00:00',
  pausaAutomaticaMotivo: 'expediente',
};
const as = (hora) => new Date(`2026-11-03T${hora}`).getTime();
const evento = (id, tipo, hora, observacao = null) => ({ id, tipo, dataHoraAcao: `2026-11-03T${hora}`, observacao });
const FIM = 'Pausada automaticamente: fim do expediente.';

function armazenamento(inicial) {
  const dados = new Map(inicial ? [['asm_avisos_de_pausa', inicial]] : []);
  return { getItem: (c) => dados.get(c) ?? null, setItem: (c, v) => dados.set(c, v) };
}

describe('aviso da pausa automática', () => {
  test.each([
    ['17:49:59', false],
    ['17:50:00', true],
    ['17:59:59', true],
    ['18:00:00', false],
  ])('ETP-26 · M08-02 · avisa nos 10 minutos antes da pausa, às %s: %s', (hora, avisa) => {
    expect(pausaEstaProxima(TAREFA, as(hora))).toBe(avisa);
  });

  test('ETP-26 · M08-02 · sem tarefa, ou com o servidor anterior, não avisa', () => {
    expect(pausaEstaProxima(null, as('17:55:00'))).toBe(false);
    expect(pausaEstaProxima({ ...TAREFA, pausaAutomaticaEm: undefined }, as('17:55:00'))).toBe(false);
  });

  test('ETP-26 · M08-03 · o texto diz a hora, o motivo e como continuar', () => {
    expect(textoDaPausaProxima(TAREFA)).toBe('Pausa automática às 18:00');
    const doExpediente = avisoAntesDaPausa(TAREFA);
    expect(doExpediente.titulo).toBe('Sua tarefa será pausada às 18:00, no fim do expediente');
    expect(doExpediente.descricao).toContain('inicie-a de novo');
    const daSessao = avisoAntesDaPausa({ ...TAREFA, pausaAutomaticaMotivo: 'sessao' });
    expect(daSessao.titulo).toBe('Sua tarefa será pausada às 18:00, no fim da sua sessão');
    expect(daSessao.descricao).toContain('entre de novo');
  });

  test('ETP-26 · M08-04 · cada aviso sai uma vez, e outro início ou outro horário avisa de novo', () => {
    const { chave } = avisoAntesDaPausa(TAREFA);
    const comum = armazenamento();
    expect(reservarAviso(chave, comum)).toBe(true);
    expect(reservarAviso(chave, comum)).toBe(false);
    // Outra aba, ou a página recarregada: só o armazenamento é comum.
    expect(reservarAviso('outra-aba', armazenamento('["outra-aba"]'))).toBe(false);
    expect(reservarAviso(avisoAntesDaPausa({ ...TAREFA, dataHoraInicio: '2026-11-03T15:00:00' }).chave, comum)).toBe(true);
    expect(reservarAviso(avisoAntesDaPausa({ ...TAREFA, pausaAutomaticaEm: '2026-11-03T19:00:00' }).chave, comum)).toBe(true);
    expect(reservarAviso('corrompido', armazenamento('{'))).toBe(true);
  });

  test('ETP-26 · M08-05 · avisa a pausa do expediente com a hora gravada, mesmo se a tarefa já foi iniciada de novo', () => {
    const historico = [evento(3, 'I', '18:01:00'), evento(2, 'P', '18:00:00', FIM), evento(1, 'I', '14:00:00')];
    expect(avisoDaPausaFeita(TAREFA, historico).titulo).toBe('Tarefa pausada às 18:00, no fim do expediente');
  });

  test.each([
    ['pausa manual', [evento(2, 'P', '17:58:00')]],
    ['pausa manual depois do horário', [evento(2, 'P', '18:00:20', 'almoço')]],
    ['fim da sessão', [evento(2, 'P', '18:00:00', 'Pausada automaticamente: sessão expirada.')]],
    ['pausa do expediente anterior ao início', [evento(1, 'P', '13:00:00', FIM)]],
    ['sem histórico', null],
  ])('ETP-26 · M08-05 · não avisa: %s', (_, historico) => {
    expect(avisoDaPausaFeita(TAREFA, historico)).toBeNull();
  });
});
