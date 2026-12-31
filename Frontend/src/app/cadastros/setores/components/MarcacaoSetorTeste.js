import { FlaskConical } from 'lucide-react';

/** A marcação "Setor de Teste" (ETP-23), igual nos cards, na tabela e no detalhe. */
export default function MarcacaoSetorTeste({ setor }) {
  if (!setor.isTestSector) return null;
  return (
    <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded text-xs font-medium flex-shrink-0 bg-blue-100 text-blue-700">
      <FlaskConical className="h-3 w-3" />
      Teste
    </span>
  );
}
