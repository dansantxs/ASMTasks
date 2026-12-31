'use client';

import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from '../../../../components/ui/base/dialog';
import { Badge } from '../../../../components/ui/base/badge';
import { Button } from '../../../../components/ui/base/button';
import { Card, CardContent, CardHeader, CardTitle } from '../../../../components/ui/layout/card';
import { Workflow, RefreshCw } from 'lucide-react';
import MarcacoesDaEtapa from './MarcacoesDaEtapa';

export default function DialogoVisualizarEtapa({ open, onOpenChange, etapa, aoReativar }) {
  if (!etapa) return null;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[500px]">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Workflow className="h-5 w-5 text-brand-blue" />
            Detalhes da Etapa
          </DialogTitle>
          <DialogDescription>
            Visualize todas as informações detalhadas da etapa
          </DialogDescription>
        </DialogHeader>
        <div className="space-y-6">
          <Card id="tour-etapa-view-card">
            <CardHeader className="pb-3">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2 min-w-0">
                  <CardTitle className="text-xl">{etapa.name}</CardTitle>
                  <MarcacoesDaEtapa etapa={etapa} />
                </div>
                <Badge
                  variant={etapa.active ? 'default' : 'secondary'}
                  className={etapa.active ? 'bg-brand-blue hover:bg-brand-blue-dark' : ''}
                >
                  {etapa.active ? 'Ativo' : 'Inativo'}
                </Badge>
              </div>
            </CardHeader>
            <CardContent className="space-y-4">
              {etapa.description && (
                <>
                  <div>
                    <p className="text-sm text-muted-foreground mb-1">Descrição</p>
                    <p className="text-sm leading-relaxed">{etapa.description}</p>
                  </div>
                </>
              )}
            </CardContent>
          </Card>
          <Card id="tour-etapa-view-sistema">
            <CardHeader>
              <CardTitle className="text-lg">Informações do Sistema</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="grid grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-muted-foreground">ID da Etapa</p>
                  <p className="font-mono text-xs bg-muted px-2 py-1 rounded">{etapa.id}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">Status</p>
                  <p className={etapa.active ? 'text-green-600' : 'text-amber-600'}>
                    {etapa.active ? 'Etapa ativa no sistema' : 'Etapa inativada (exclusão lógica)'}
                  </p>
                </div>
              </div>
              {!etapa.active && (
                <div className="mt-4 p-3 bg-amber-50 border border-amber-200 rounded-lg">
                  <div className="flex items-start justify-between">
                    <div className="flex-1">
                      <p className="text-sm text-amber-800">
                        <strong>Etapa Inativa:</strong> Esta etapa foi excluída logicamente do sistema. Todas as tarefas
                        associadas foram preservadas para manter o histórico.
                      </p>
                    </div>
                    {aoReativar && (
                      <Button
                        variant="outline"
                        size="sm"
                        onClick={() => {
                          aoReativar(etapa);
                          onOpenChange(false);
                        }}
                        className="ml-3 text-green-600 border-green-600 hover:bg-green-600 hover:text-white"
                      >
                        <RefreshCw className="h-4 w-4 mr-1" />
                        Reativar
                      </Button>
                    )}
                  </div>
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </DialogContent>
    </Dialog>
  );
}
