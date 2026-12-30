'use client';

import React, { useState, useEffect, useRef, useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Search } from 'lucide-react';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription
} from '../../../../components/ui/base/dialog';
import { Button } from '../../../../components/ui/base/button';
import { Input } from '../../../../components/ui/form/input';
import { Label } from '../../../../components/ui/form/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from '../../../../components/ui/form/select';
import { Combobox } from '../../../../components/ui/form/combobox';
import { buscarEnderecoPorCep } from '../../../../api/viacep';
import { getClientesMatrizes } from '../api/cliente';
import ModalBuscaMatriz from './ModalBuscaMatriz';
import { opcaoDeCliente } from '../../../../utils/nomeCliente';

const validarCPF = (cpf) => {
  cpf = cpf.replace(/\D/g, '');
  if (cpf.length !== 11 || /^(\d)\1+$/.test(cpf)) return false;
  let soma = 0;
  for (let i = 0; i < 9; i++) soma += parseInt(cpf.charAt(i)) * (10 - i);
  let resto = 11 - (soma % 11);
  let digito1 = resto >= 10 ? 0 : resto;
  soma = 0;
  for (let i = 0; i < 10; i++) soma += parseInt(cpf.charAt(i)) * (11 - i);
  resto = 11 - (soma % 11);
  let digito2 = resto >= 10 ? 0 : resto;
  return parseInt(cpf.charAt(9)) === digito1 && parseInt(cpf.charAt(10)) === digito2;
};

const validarCNPJ = (cnpj) => {
  cnpj = cnpj.replace(/\D/g, '');
  if (cnpj.length !== 14 || /^(\d)\1+$/.test(cnpj)) return false;

  let tamanho = cnpj.length - 2;
  let numeros = cnpj.substring(0, tamanho);
  let digitos = cnpj.substring(tamanho);
  let soma = 0;
  let pos = tamanho - 7;

  for (let i = tamanho; i >= 1; i--) {
    soma += numeros.charAt(tamanho - i) * pos--;
    if (pos < 2) pos = 9;
  }
  let resultado = soma % 11 < 2 ? 0 : 11 - (soma % 11);
  if (resultado !== parseInt(digitos.charAt(0))) return false;

  tamanho = tamanho + 1;
  numeros = cnpj.substring(0, tamanho);
  soma = 0;
  pos = tamanho - 7;
  for (let i = tamanho; i >= 1; i--) {
    soma += numeros.charAt(tamanho - i) * pos--;
    if (pos < 2) pos = 9;
  }
  resultado = soma % 11 < 2 ? 0 : 11 - (soma % 11);
  if (resultado !== parseInt(digitos.charAt(1))) return false;

  return true;
};

const mascararCPF = (value) =>
  value
    .replace(/\D/g, '')
    .replace(/(\d{3})(\d)/, '$1.$2')
    .replace(/(\d{3})(\d)/, '$1.$2')
    .replace(/(\d{3})(\d{1,2})$/, '$1-$2')
    .substring(0, 14);

const mascararCNPJ = (value) =>
  value
    .replace(/\D/g, '')
    .replace(/^(\d{2})(\d)/, '$1.$2')
    .replace(/^(\d{2})\.(\d{3})(\d)/, '$1.$2.$3')
    .replace(/\.(\d{3})(\d)/, '.$1/$2')
    .replace(/(\d{4})(\d)/, '$1-$2')
    .substring(0, 18);

const mascararCEP = (value) =>
  value
    .replace(/\D/g, '')
    .replace(/(\d{5})(\d)/, '$1-$2')
    .substring(0, 9);

const mascararTelefone = (value) =>
  value
    .replace(/\D/g, '')
    .replace(/(\d{2})(\d)/, '($1) $2')
    .replace(/(\d{5})(\d)/, '$1-$2')
    .substring(0, 15);

const mascararRG = (value) =>
  value
    .replace(/\D/g, '')
    .replace(/(\d{2})(\d)/, '$1.$2')
    .replace(/(\d{3})(\d)/, '$1.$2')
    .replace(/(\d{3})(\d{1,2})$/, '$1-$2')
    .substring(0, 12);

const mascararInscricaoEstadual = (value) =>
  value.replace(/\D/g, '').substring(0, 20);

function resolverNomeMatriz(m, exibicao) {
  if (exibicao === 'nomeFantasia' && m.nomeFantasia) return m.nomeFantasia;
  return m.nome;
}

export default function FormularioCliente({
  open,
  onOpenChange,
  cliente,
  aoSalvar,
  exibicaoNomeCliente = 'razaoSocial',
}) {
  const [formData, setFormData] = useState({
    nome: '',
    nomeFantasia: '',
    tipoPessoa: 'F',
    documento: '',
    rg: '',
    inscricaoEstadual: '',
    email: '',
    telefone: '',
    cep: '',
    cidade: '',
    uf: '',
    logradouro: '',
    bairro: '',
    numero: '',
    site: '',
    dataReferencia: '',
    ativo: true,
    matrizId: null,
    nomeMatrizSelecionada: ''
  });

  const [errors, setErrors] = useState({});
  const [buscandoCep, setBuscandoCep] = useState(false);
  const [modalMatrizAberto, setModalMatrizAberto] = useState(false);

  const { data: matrizesRaw = [] } = useQuery({
    queryKey: ['clientes-matrizes'],
    queryFn: getClientesMatrizes,
    enabled: open,
    staleTime: 2 * 60 * 1000,
  });

  const matrizes = useMemo(
    () => [...matrizesRaw].sort((a, b) =>
      resolverNomeMatriz(a, exibicaoNomeCliente).localeCompare(
        resolverNomeMatriz(b, exibicaoNomeCliente), 'pt-BR', { sensitivity: 'base' }
      )
    ),
    [matrizesRaw, exibicaoNomeCliente]
  );

  // Usa o matrizId so' se ele existir na lista de matrizes elegiveis.
  // Se apontar para algo invalido (ex.: auto-referencia/duplicado), trata como "Nenhuma"
  // para nao ficar em branco e para o salvamento corrigir o vinculo.
  const matrizIdEfetivo = useMemo(() => {
    if (!formData.matrizId) return null;
    return matrizes.some(m => String(m.id) === String(formData.matrizId))
      ? formData.matrizId
      : null;
  }, [formData.matrizId, matrizes]);

  const documentoRef = useRef(null);
  const rgRef = useRef(null);
  const ieRef = useRef(null);
  const telefoneRef = useRef(null);
  const cepRef = useRef(null);

  const refMap = {
    documento: documentoRef,
    rg: rgRef,
    inscricaoEstadual: ieRef,
    telefone: telefoneRef,
    cep: cepRef
  };

  const handleMaskedInput = (e, fieldName, maskFn) => {
    const inputEl = e.target;
    const raw = inputEl.value;
    const selectionStart = inputEl.selectionStart ?? raw.length;

    const digitsBeforeCaret = raw.slice(0, selectionStart).replace(/\D/g, '').length;

    const masked = maskFn(raw);

    setFormData(prev => ({
      ...prev,
      [fieldName]: masked
    }));

    const ref = refMap[fieldName];
    if (ref && ref.current) {
      requestAnimationFrame(() => {
        let newPos = 0;
        let digitsCount = 0;
        while (newPos < masked.length && digitsCount < digitsBeforeCaret) {
          if (/\d/.test(masked[newPos])) {
            digitsCount++;
          }
          newPos++;
        }
        try {
          ref.current.setSelectionRange(newPos, newPos);
        } catch {
        }
      });
    }
  };

  useEffect(() => {
    if (cliente) {
      setFormData({
        nome: cliente.name || '',
        nomeFantasia: cliente.nomeFantasia || '',
        tipoPessoa: cliente.tipoPessoa || 'F',
        documento:
          (cliente.tipoPessoa === 'J' ? mascararCNPJ : mascararCPF)(cliente.documento || ''),
        rg: cliente.rg ? mascararRG(cliente.rg) : '',
        inscricaoEstadual: cliente.inscricaoEstadual
          ? mascararInscricaoEstadual(cliente.inscricaoEstadual)
          : '',
        email: cliente.email || '',
        telefone: mascararTelefone(cliente.telefone || ''),
        cep: mascararCEP(cliente.cep || ''),
        cidade: cliente.cidade || '',
        uf: cliente.uf || '',
        logradouro: cliente.logradouro || '',
        bairro: cliente.bairro || '',
        numero: cliente.numero ? String(cliente.numero) : '',
        site: cliente.site || '',
        dataReferencia: cliente.dataReferencia
          ? cliente.dataReferencia.split('T')[0]
          : '',
        ativo: cliente.active ?? true,
        matrizId: cliente.matrizId ?? null,
        nomeMatrizSelecionada: cliente.nomeMatriz || ''
      });
    } else {
      setFormData({
        nome: '',
        nomeFantasia: '',
        tipoPessoa: 'F',
        documento: '',
        rg: '',
        inscricaoEstadual: '',
        email: '',
        telefone: '',
        cep: '',
        cidade: '',
        uf: '',
        logradouro: '',
        bairro: '',
        numero: '',
        site: '',
        dataReferencia: '',
        ativo: true,
        matrizId: null,
        nomeMatrizSelecionada: ''
      });
    }
    setErrors({});
  }, [cliente, open]);

  useEffect(() => {
    const controller = new AbortController();
    let ativo = true;

    const carregarEndereco = async () => {
      const cepLimpo = formData.cep.replace(/\D/g, '');
      if (cepLimpo.length === 8) {
        setBuscandoCep(true);
        const endereco = await buscarEnderecoPorCep(cepLimpo, controller.signal);
        if (ativo) setBuscandoCep(false);
        if (ativo && endereco) {
          setFormData((prev) => ({
            ...prev,
            logradouro: endereco.logradouro,
            bairro: endereco.bairro,
            cidade: endereco.cidade,
            uf: endereco.uf
          }));
        }
      }
    };

    carregarEndereco();
    return () => {
      ativo = false;
      controller.abort();
    };
  }, [formData.cep]);

  const validateForm = () => {
    const newErrors = {};

    if (!formData.nome.trim()) newErrors.nome = 'Nome é obrigatório';
    else {
      const partes = formData.nome.trim().split(/\s+/);
      if (partes.length < 2) {
        newErrors.nome = formData.tipoPessoa === 'F'
          ? 'Informe pelo menos nome e sobrenome'
          : 'Informe a razão social completa';
      }
    }

    const docLimpo = formData.documento.replace(/\D/g, '');
    if (!docLimpo) {
      newErrors.documento = 'Documento é obrigatório';
    } else if (formData.tipoPessoa === 'F' && !validarCPF(docLimpo)) {
      newErrors.documento = 'CPF inválido';
    } else if (formData.tipoPessoa === 'J' && !validarCNPJ(docLimpo)) {
      newErrors.documento = 'CNPJ inválido';
    }

    // A data é opcional; quando informada, não pode ser futura.
    if (formData.dataReferencia) {
      const dataSelecionada = new Date(formData.dataReferencia);
      const hoje = new Date();
      hoje.setHours(0, 0, 0, 0);
      if (dataSelecionada > hoje) {
        newErrors.dataReferencia = 'A data informada não pode ser futura';
      }
    }

    if (formData.tipoPessoa === 'J' && formData.rg.trim()) {
      newErrors.rg = 'RG só deve ser informado para pessoa física';
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = (e) => {
    e.preventDefault();
    if (!validateForm()) return;

    const dataToSave = {
      nome: formData.nome,
      nomeFantasia: formData.nomeFantasia || null,
      tipoPessoa: formData.tipoPessoa,
      documento: formData.documento.replace(/\D/g, ''),
      rg:
        formData.tipoPessoa === 'F' && formData.rg
          ? formData.rg.replace(/\D/g, '')
          : null,
      inscricaoEstadual: formData.inscricaoEstadual
        ? formData.inscricaoEstadual.replace(/\D/g, '')
        : null,
      email: formData.email || null,
      telefone: formData.telefone.replace(/\D/g, '') || null,
      cep: formData.cep.replace(/\D/g, '') || null,
      cidade: formData.cidade || null,
      uf: formData.uf || null,
      logradouro: formData.logradouro || null,
      bairro: formData.bairro || null,
      numero: parseInt(formData.numero) || null,
      site: formData.site || null,
      dataReferencia: formData.dataReferencia || null,
      matrizId: matrizIdEfetivo || null
    };

    aoSalvar(dataToSave);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[600px] max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>
            {cliente ? 'Editar Cliente' : 'Cadastrar Novo Cliente'}
          </DialogTitle>
          <DialogDescription>
            {cliente
              ? 'Edite as informações do cliente selecionado'
              : 'Preencha os dados para cadastrar um novo cliente'}
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-6">
          <section id="tour-cli-form-identificacao">
            <h3 className="text-base font-semibold mb-3">Identificação</h3>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="md:col-span-2">
                <Label htmlFor="nome">
                  {formData.tipoPessoa === 'J' ? 'Razão Social' : 'Nome'} <span className="text-destructive">*</span>
                </Label>
                <Input
                  id="nome"
                  value={formData.nome}
                  onChange={(e) => setFormData(prev => ({ ...prev, nome: e.target.value }))}
                  placeholder={formData.tipoPessoa === 'J' ? 'Ex.: Empresa XYZ LTDA' : 'Ex.: Maria Souza'}
                  className={errors.nome ? 'border-destructive' : ''}
                />
                {errors.nome && <p className="text-sm text-destructive">{errors.nome}</p>}
              </div>

              <div className="md:col-span-2">
                <Label htmlFor="nomeFantasia">Nome Fantasia</Label>
                <Input
                  id="nomeFantasia"
                  value={formData.nomeFantasia}
                  onChange={(e) => setFormData(prev => ({ ...prev, nomeFantasia: e.target.value }))}
                  placeholder="Nome comercial (opcional)"
                  maxLength={100}
                />
              </div>

              <div>
                <Label>Tipo de Pessoa <span className="text-destructive">*</span></Label>
                <Select
                  value={formData.tipoPessoa}
                  onValueChange={(value) => {
                    setFormData(prev => ({
                      ...prev,
                      tipoPessoa: value,
                      documento: '',
                      rg: value === 'F' ? prev.rg : '',
                      inscricaoEstadual: value === 'J' ? prev.inscricaoEstadual : '',
                      site: value === 'J' ? prev.site : ''
                    }));
                    setErrors({});
                  }}
                >
                  <SelectTrigger>
                    <SelectValue placeholder="Selecione" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="F">Pessoa Física (CPF)</SelectItem>
                    <SelectItem value="J">Pessoa Jurídica (CNPJ)</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div>
                <Label htmlFor="documento">
                  {formData.tipoPessoa === 'J' ? 'CNPJ' : 'CPF'} <span className="text-destructive">*</span>
                </Label>
                <Input
                  id="documento"
                  ref={documentoRef}
                  value={formData.documento}
                  onInput={(e) =>
                    handleMaskedInput(
                      e,
                      'documento',
                      formData.tipoPessoa === 'J' ? mascararCNPJ : mascararCPF
                    )
                  }
                  placeholder={formData.tipoPessoa === 'J' ? '00.000.000/0000-00' : '000.000.000-00'}
                  maxLength={formData.tipoPessoa === 'J' ? 18 : 14}
                  className={errors.documento ? 'border-destructive' : ''}
                />
                {errors.documento && <p className="text-sm text-destructive">{errors.documento}</p>}
              </div>

              <div>
                <Label htmlFor="dataReferencia">
                  {formData.tipoPessoa === 'J' ? 'Data de Inauguração' : 'Data de Nascimento'}
                </Label>
                <Input
                  id="dataReferencia"
                  type="date"
                  value={formData.dataReferencia}
                  onChange={(e) => setFormData(prev => ({ ...prev, dataReferencia: e.target.value }))}
                  className={errors.dataReferencia ? 'border-destructive' : ''}
                />
                {errors.dataReferencia && <p className="text-sm text-destructive">{errors.dataReferencia}</p>}
              </div>

              {formData.tipoPessoa === 'F' && (
                <div>
                  <Label htmlFor="rg">RG </Label>
                  <Input
                    id="rg"
                    ref={rgRef}
                    value={formData.rg}
                    onInput={(e) => handleMaskedInput(e, 'rg', mascararRG)}
                    placeholder="00.000.000-0"
                    maxLength={12}
                    className={errors.rg ? 'border-destructive' : ''}
                  />
                  {errors.rg && <p className="text-sm text-destructive">{errors.rg}</p>}
                </div>
              )}

              <div>
                <Label htmlFor="inscricaoEstadual">Inscrição Estadual </Label>
                <Input
                  id="inscricaoEstadual"
                  ref={ieRef}
                  value={formData.inscricaoEstadual}
                  onInput={(e) => handleMaskedInput(e, 'inscricaoEstadual', mascararInscricaoEstadual)}
                  placeholder="Somente números"
                  maxLength={20}
                  className={errors.inscricaoEstadual ? 'border-destructive' : ''}
                />
                {errors.inscricaoEstadual && (
                  <p className="text-sm text-destructive">{errors.inscricaoEstadual}</p>
                )}
              </div>
              <div className="md:col-span-2">
                <Label>Empresa Matriz</Label>
                <div className="flex gap-2">
                  <Combobox
                    className="flex-1"
                    value={matrizIdEfetivo ? String(matrizIdEfetivo) : '__none__'}
                    onValueChange={(value) => {
                      if (value === '__none__') {
                        setFormData(prev => ({ ...prev, matrizId: null, nomeMatrizSelecionada: '' }));
                        return;
                      }
                      const m = matrizes.find(x => String(x.id) === value);
                      setFormData(prev => ({
                        ...prev,
                        matrizId: Number(value),
                        nomeMatrizSelecionada: m ? resolverNomeMatriz(m, exibicaoNomeCliente) : prev.nomeMatrizSelecionada,
                      }));
                    }}
                    placeholder="Nenhuma"
                    searchPlaceholder="Buscar matriz..."
                    options={[
                      { value: '__none__', label: 'Nenhuma' },
                      ...matrizes.map((m) => opcaoDeCliente(m, exibicaoNomeCliente)),
                    ]}
                  />
                  <Button
                    type="button"
                    variant="outline"
                    size="icon"
                    onClick={() => setModalMatrizAberto(true)}
                    title="Buscar matriz"
                    tabIndex={-1}
                  >
                    <Search className="h-4 w-4" />
                  </Button>
                </div>
              </div>
            </div>
          </section>

          <ModalBuscaMatriz
            open={modalMatrizAberto}
            onOpenChange={setModalMatrizAberto}
            clienteIdAtual={cliente?.id ? Number(cliente.id) : null}
            matrizes={matrizes}
            exibicaoNomeCliente={exibicaoNomeCliente}
            onSelect={(m) => setFormData(prev => ({
              ...prev,
              matrizId: m.id,
              nomeMatrizSelecionada: resolverNomeMatriz(m, exibicaoNomeCliente)
            }))}
          />

          <section id="tour-cli-form-contato">
            <h3 className="text-base font-semibold mb-3">Contato</h3>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <Label htmlFor="email">E-mail</Label>
                <Input
                  id="email"
                  type="text"
                  inputMode="email"
                  value={formData.email}
                  onChange={(e) => setFormData(prev => ({ ...prev, email: e.target.value }))}
                  placeholder="exemplo@dominio.com; outro@dominio.com"
                  title="Aceita mais de um e-mail, separados por ; ou ,"
                />
              </div>

              <div>
                <Label htmlFor="telefone">Telefone</Label>
                <Input
                  id="telefone"
                  ref={telefoneRef}
                  value={formData.telefone}
                  onInput={(e) => handleMaskedInput(e, 'telefone', mascararTelefone)}
                  placeholder="(00) 00000-0000"
                  maxLength={15}
                />
              </div>

              {formData.tipoPessoa === 'J' && (
                <div className="md:col-span-2">
                  <Label htmlFor="site">Site</Label>
                  <Input
                    id="site"
                    value={formData.site}
                    onChange={(e) => setFormData(prev => ({ ...prev, site: e.target.value }))}
                    placeholder="https://www.exemplo.com.br"
                  />
                </div>
              )}
            </div>
          </section>

          <section id="tour-cli-form-endereco">
            <h3 className="text-base font-semibold mb-3">Endereço</h3>
            <div className="grid grid-cols-12 gap-4">
              <div className="col-span-3">
                <Label htmlFor="cep">CEP {buscandoCep && '(buscando...)'}</Label>
                <Input
                  id="cep"
                  ref={cepRef}
                  value={formData.cep}
                  onInput={(e) => handleMaskedInput(e, 'cep', mascararCEP)}
                  placeholder="00000-000"
                  maxLength={9}
                />
              </div>
              <div className="col-span-7">
                <Label htmlFor="logradouro">Logradouro</Label>
                <Input
                  id="logradouro"
                  value={formData.logradouro}
                  onChange={(e) => setFormData(prev => ({ ...prev, logradouro: e.target.value }))}
                  placeholder="Rua, Avenida, etc."
                />
              </div>
              <div className="col-span-2">
                <Label htmlFor="numero">Nº</Label>
                <Input
                  id="numero"
                  value={formData.numero}
                  onChange={(e) => setFormData(prev => ({ ...prev, numero: e.target.value }))}
                />
              </div>
            </div>

            <div className="grid grid-cols-12 gap-4 mt-3">
              <div className="col-span-12">
                <Label htmlFor="bairro">Bairro</Label>
                <Input
                  id="bairro"
                  value={formData.bairro}
                  onChange={(e) => setFormData(prev => ({ ...prev, bairro: e.target.value }))}
                />
              </div>
            </div>

            <div className="grid grid-cols-12 gap-4 mt-3">
              <div className="col-span-10">
                <Label htmlFor="cidade">Cidade</Label>
                <Input
                  id="cidade"
                  value={formData.cidade}
                  onChange={(e) => setFormData(prev => ({ ...prev, cidade: e.target.value }))}
                  placeholder="Ex: São Paulo"
                />
              </div>
              <div className="col-span-2">
                <Label htmlFor="uf">UF</Label>
                <Input
                  id="uf"
                  value={formData.uf}
                  onChange={(e) =>
                    setFormData(prev => ({ ...prev, uf: e.target.value.toUpperCase() }))
                  }
                  placeholder="SP"
                  maxLength={2}
                />
              </div>
            </div>
          </section>

          <div id="tour-cli-form-botoes" className="flex justify-end gap-3 pt-4">
            <Button type="button" variant="outline" tabIndex={-1} onClick={() => onOpenChange(false)}>
              Cancelar
            </Button>
            <Button type="submit" className="bg-brand-blue hover:bg-brand-blue-dark">
              {cliente ? 'Salvar Alterações' : 'Cadastrar Cliente'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
