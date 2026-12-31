import { CheckCircle2, FlaskConical, PencilRuler } from 'lucide-react';

const MARCACOES = [
  { campo: 'isFinalStage', texto: 'Final', Icone: CheckCircle2, cor: 'bg-green-100 text-green-700' },
  { campo: 'isTestStage', texto: 'Teste', Icone: FlaskConical, cor: 'bg-blue-100 text-blue-700' },
  { campo: 'isElaborationStage', texto: 'Elaboração', Icone: PencilRuler, cor: 'bg-purple-100 text-purple-700' },
];

/** As marcações da etapa (ETP-02, ETP-22), iguais nos cards, na tabela e no detalhe. */
export default function MarcacoesDaEtapa({ etapa }) {
  return MARCACOES.filter(({ campo }) => etapa[campo]).map(({ campo, texto, Icone, cor }) => (
    <span key={campo} className={`inline-flex items-center gap-1 px-1.5 py-0.5 rounded text-xs font-medium flex-shrink-0 ${cor}`}>
      <Icone className="h-3 w-3" />
      {texto}
    </span>
  ));
}
