'use client';

import { BarChart3 } from 'lucide-react';
import {
  Table,
  TableBody,
  TableCell,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from '../../../../components/ui/layout/table';
import { Tooltip, TooltipContent, TooltipTrigger } from '../../../../components/ui/feedback/tooltip/tooltip';
import { cn } from '../../../../components/ui/form/utils';

/**
 * ETP-18: o número da célula; na etapa de elaboração, ao passar o mouse, a divisão pelas faixas da
 * coluna ("Reservado" e "Em elaboração", decisão P1), que vem pronta de montarResumoDoKanban.
 */
function NumeroDaCelula({ celula }) {
  const vazio = celula.quantidade === 0;
  const numero = (
    <span className={cn(vazio ? 'text-gray-300' : 'text-gray-700', celula.divisao && 'cursor-help underline decoration-dotted underline-offset-2')}>
      {celula.texto}
    </span>
  );
  if (!celula.divisao) return numero;
  return (
    <Tooltip>
      <TooltipTrigger asChild>{numero}</TooltipTrigger>
      <TooltipContent>
        {celula.divisao.map((faixa) => (
          <div key={faixa.titulo}>
            {faixa.titulo}: {faixa.quantidade}
          </div>
        ))}
      </TooltipContent>
    </Tooltip>
  );
}

/**
 * ETP-18: painel do resumo por colaborador e etapa, acima do quadro. Só mostra o que
 * utils/resumoKanban.js (montarResumoDoKanban) monta; a regra fica lá. Clicar no nome de uma linha
 * (inclusive "Sem responsável", decisão P4) chama `aoEscolher` com o id da linha; quem filtra o quadro
 * e fecha o painel é kanban/page.js (escolherNoResumo).
 */
export default function ResumoKanban({ resumo, carregando = false, erro = false, aoEscolher }) {
  return (
    <div id="tour-kanban-resumo" className="mb-4 p-4 bg-white border border-gray-200 rounded-xl">
      <div className="flex items-center gap-1.5 mb-3 text-sm font-medium text-gray-600">
        <BarChart3 className="h-4 w-4" />
        <span>Resumo por colaborador e etapa</span>
      </div>

      {carregando ? (
        <p className="py-4 text-sm text-center text-muted-foreground">Carregando resumo...</p>
      ) : erro ? (
        // Falha na primeira leitura: não afirmar "Nenhuma tarefa em aberto." (M02-27) sem ter lido.
        // Se só uma releitura falhar, a tabela anterior continua.
        <p className="py-4 text-sm text-center text-red-600">Não foi possível carregar o resumo.</p>
      ) : resumo.mensagem ? (
        <p className="py-4 text-sm text-center text-muted-foreground">{resumo.mensagem}</p>
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Colaborador</TableHead>
              {resumo.colunas.map((coluna) => (
                <TableHead key={coluna.id} className="text-center">{coluna.nome}</TableHead>
              ))}
              <TableHead className="text-center">Total</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {resumo.linhas.map((linha) => (
              <TableRow key={linha.colaboradorId}>
                <TableCell className={cn('font-medium', linha.colaboradorId === 0 && 'italic text-gray-500')}>
                  {aoEscolher ? (
                    <button
                      type="button"
                      onClick={() => aoEscolher(linha.colaboradorId)}
                      title={`Filtrar o quadro por ${linha.nome}`}
                      className="text-left hover:text-brand-blue hover:underline underline-offset-2"
                    >
                      {linha.nome}
                    </button>
                  ) : (
                    linha.nome
                  )}
                </TableCell>
                {linha.celulas.map((celula, i) => (
                  <TableCell key={resumo.colunas[i].id} className="text-center">
                    <NumeroDaCelula celula={celula} />
                  </TableCell>
                ))}
                <TableCell className="text-center font-semibold">{linha.total.texto}</TableCell>
              </TableRow>
            ))}
          </TableBody>
          <TableFooter>
            <TableRow>
              <TableCell>Total</TableCell>
              {resumo.totais.celulas.map((celula, i) => (
                <TableCell key={resumo.colunas[i].id} className="text-center">
                  <NumeroDaCelula celula={celula} />
                </TableCell>
              ))}
              <TableCell className="text-center font-semibold">{resumo.totais.total.texto}</TableCell>
            </TableRow>
          </TableFooter>
        </Table>
      )}
    </div>
  );
}
