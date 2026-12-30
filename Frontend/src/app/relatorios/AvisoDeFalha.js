import { AlertCircle } from 'lucide-react';
import { Alert, AlertDescription, AlertTitle } from '../../components/ui/feedback/alert/alert';
import { mensagemDaFalha } from './itensDosHistoricos';

/** O aviso dos Históricos quando a busca falha (issue #84). Sem erro, nada. */
export default function AvisoDeFalha({ erro }) {
  if (!erro) return null;
  return (
    <Alert variant="destructive" className="mb-4">
      <AlertCircle />
      <AlertTitle>Não foi possível carregar o histórico</AlertTitle>
      <AlertDescription>{mensagemDaFalha(erro)}</AlertDescription>
    </Alert>
  );
}
