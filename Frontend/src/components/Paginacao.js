'use client';

import { Button } from './ui/base/button';

/**
 * Rodapé de paginação, igual ao da tela de Projetos: "Mostrando 1–30 de 120", Anterior e Próxima. Com uma
 * página só, não aparece.
 */
export default function Paginacao({ pagina, totalPaginas, primeiro, ultimo, total, aoMudarPagina }) {
  if (totalPaginas <= 1) return null;
  return (
    <div className="flex items-center justify-between gap-4">
      <p className="text-sm text-muted-foreground">
        Mostrando {primeiro}–{ultimo} de {total}
      </p>
      <div className="flex items-center gap-2">
        <Button variant="outline" size="sm" onClick={() => aoMudarPagina(pagina - 1)} disabled={pagina <= 1}>
          Anterior
        </Button>
        <span className="text-sm text-muted-foreground whitespace-nowrap">
          Página {pagina} de {totalPaginas}
        </span>
        <Button variant="outline" size="sm" onClick={() => aoMudarPagina(pagina + 1)} disabled={pagina >= totalPaginas}>
          Próxima
        </Button>
      </div>
    </div>
  );
}
