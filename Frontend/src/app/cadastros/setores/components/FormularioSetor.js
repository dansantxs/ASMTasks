'use client';

import React, { useState, useEffect } from 'react';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from '../../../../components/ui/base/dialog';
import { Button } from '../../../../components/ui/base/button';
import { Input } from '../../../../components/ui/form/input';
import { Label } from '../../../../components/ui/form/label';
import { Textarea } from '../../../../components/ui/form/textarea';
import { Switch } from '../../../../components/ui/form/switch';

export default function FormularioSetor({
  open,
  onOpenChange,
  setor,
  aoSalvar,
  setoresExistentes,
}) {
  const [formData, setFormData] = useState({
    name: '',
    description: '',
    active: true,
    isTestSector: false,
  });
  const [errors, setErrors] = useState({});

  useEffect(() => {
    if (setor) {
      setFormData({
        name: setor.name,
        description: setor.description || '',
        active: setor.active,
        isTestSector: setor.isTestSector ?? false,
      });
    } else {
      setFormData({
        name: '',
        description: '',
        active: true,
        isTestSector: false,
      });
    }
    setErrors({});
  }, [setor, open]);

  const validateForm = () => {
    const newErrors = {};

    if (!formData.name.trim()) {
      newErrors.name = 'Nome e obrigatorio';
    } else {
      const nameExists = setoresExistentes.some(s =>
        s.name.toLowerCase() === formData.name.toLowerCase() &&
        s.id !== (setor && setor.id)
      );
      if (nameExists) {
        newErrors.name = 'Ja existe um setor com este nome';
      }
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = (e) => {
    e.preventDefault();
    if (!validateForm()) return;
    aoSalvar(formData);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[425px]">
        <DialogHeader>
          <DialogTitle>
            {setor ? 'Editar Setor' : 'Cadastrar Novo Setor'}
          </DialogTitle>
          <DialogDescription>
            {setor
              ? 'Edite as informações do setor selecionado'
              : 'Preencha os dados para criar um novo setor'
            }
          </DialogDescription>
        </DialogHeader>
        <form onSubmit={handleSubmit} className="space-y-4">
          <div id="tour-setor-form-nome" className="space-y-2">
            <Label htmlFor="name">Nome do Setor <span className="text-destructive">*</span></Label>
            <Input
              id="name"
              value={formData.name}
              onChange={(e) => setFormData(prev => ({ ...prev, name: e.target.value }))}
              placeholder="Digite o nome do setor"
              className={errors.name ? 'border-destructive' : ''}
            />
            {errors.name && (
              <p className="text-sm text-destructive">{errors.name}</p>
            )}
          </div>

          <div id="tour-setor-form-descricao" className="space-y-2">
            <Label htmlFor="description">Descrição</Label>
            <Textarea
              id="description"
              value={formData.description}
              onChange={(e) => setFormData(prev => ({ ...prev, description: e.target.value }))}
              placeholder="Digite uma descrição para o setor (opcional)"
              rows={3}
            />
          </div>

          {(() => {
            const atual = setoresExistentes.find(
              (s) => s.isTestSector && s.id !== (setor?.id ?? null)
            );
            return (
              <div id="tour-setor-form-teste" className="rounded-lg border p-3 bg-blue-50 border-blue-200">
                <div className="flex items-center justify-between">
                  <Label htmlFor="isTestSector" className="text-sm font-medium cursor-pointer text-blue-800">
                    Setor de Teste
                  </Label>
                  <Switch
                    id="isTestSector"
                    checked={formData.isTestSector}
                    onCheckedChange={(v) => setFormData(prev => ({ ...prev, isTestSector: v }))}
                  />
                </div>
                {atual && formData.isTestSector && (
                  <p className="mt-2 text-xs text-blue-800">
                    Ao salvar, o setor &quot;{atual.name}&quot; deixa de ser o de teste.
                  </p>
                )}
              </div>
            );
          })()}

          <div id="tour-setor-form-botoes" className="flex justify-end gap-3 pt-4">
            <Button
              type="button"
              variant="outline"
              tabIndex={-1}
              onClick={() => onOpenChange(false)}
            >
              Cancelar
            </Button>
            <Button
              type="submit"
              className="bg-brand-blue hover:bg-brand-blue-dark"
            >
              {setor ? 'Salvar Alterações' : 'Cadastrar Setor'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
