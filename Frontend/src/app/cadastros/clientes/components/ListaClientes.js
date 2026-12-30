'use client';

import { useMemo, useState } from 'react';
import { Button } from '../../../../components/ui/base/button';
import { Input } from '../../../../components/ui/form/input';
import { Badge } from '../../../../components/ui/base/badge';
import { Card, CardContent, CardHeader, CardTitle } from '../../../../components/ui/layout/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '../../../../components/ui/layout/table';
import { cn } from '../../../../components/ui/form/utils';
import Paginacao from '../../../../components/Paginacao';
import { clientesDaBusca, paginar, prepararClientes } from '../utils/listaDeClientes';
import { Search, Edit, Trash2, Eye, RefreshCw } from 'lucide-react';

const formatDate = (value) => (value ? new Date(value).toLocaleDateString('pt-BR') : '—');

function resolverNomeMatriz(cliente, exibicao) {
  if (exibicao === 'nomeFantasia' && cliente.nomeFantasiaMatriz) return cliente.nomeFantasiaMatriz;
  return cliente.nomeMatriz;
}

function ClienteCard({ cliente, exibicaoNomeCliente, aoVisualizar, aoEditar, aoExcluir, aoReativar }) {
  return (
    <Card className="hover:shadow-md transition-shadow border-l-4 border-l-brand-blue">
      <CardHeader className="pb-3">
        <div className="flex items-center justify-between">
          <div>
            <CardTitle className="text-lg">{cliente.name}</CardTitle>
            {cliente.nomeFantasia && (
              <p className="text-xs text-muted-foreground mt-0.5">{cliente.nomeFantasia}</p>
            )}
            {cliente.nomeMatriz && (
              <p className="text-xs text-muted-foreground mt-0.5">
                Filial de <span className="font-medium">{resolverNomeMatriz(cliente, exibicaoNomeCliente)}</span>
              </p>
            )}
          </div>
          <Badge
            variant={cliente.active ? 'default' : 'secondary'}
            className={cliente.active ? 'bg-brand-blue hover:bg-brand-blue-dark' : ''}
          >
            {cliente.active ? 'Ativo' : 'Inativo'}
          </Badge>
        </div>
      </CardHeader>
      <CardContent className="pt-0">
        <div className="space-y-2 text-sm text-muted-foreground">
          <p>
            <span className="font-medium">{cliente.tipoPessoa === 'J' ? 'CNPJ' : 'CPF'}:</span>{' '}
            {cliente.documento}
          </p>
          {cliente.tipoPessoa === 'F' && cliente.rg && (
            <p>
              <span className="font-medium">RG:</span> {cliente.rg}
            </p>
          )}
          {cliente.tipoPessoa === 'J' && cliente.inscricaoEstadual && (
            <p>
              <span className="font-medium">Inscrição Estadual:</span> {cliente.inscricaoEstadual}
            </p>
          )}
          {cliente.email && (
            <p className="break-words">
              <span className="font-medium">Email:</span> {cliente.email}
            </p>
          )}
          {cliente.site && (
            <p>
              <span className="font-medium">Site:</span> {cliente.site}
            </p>
          )}
          {cliente.dataReferencia && (
            <p>
              <span className="font-medium">
                {cliente.tipoPessoa === 'J' ? 'Inauguração:' : 'Nascimento:'}
              </span>{' '}
              {formatDate(cliente.dataReferencia)}
            </p>
          )}
        </div>

        <div className="flex gap-2 mt-4">
          <Button
            variant="outline"
            size="sm"
            onClick={() => aoVisualizar(cliente)}
            className="flex items-center gap-1 border-brand-blue text-brand-blue hover:bg-brand-blue hover:text-white"
          >
            <Eye className="h-4 w-4" />
            Visualizar
          </Button>
          <Button variant="outline" size="sm" onClick={() => aoEditar(cliente)} className="flex items-center gap-1">
            <Edit className="h-4 w-4" />
            Editar
          </Button>
          {cliente.active ? (
            <Button
              variant="outline"
              size="sm"
              onClick={() => aoExcluir(cliente)}
              className="flex items-center gap-1 text-destructive hover:text-destructive"
            >
              <Trash2 className="h-4 w-4" />
              Excluir
            </Button>
          ) : (
            <Button
              variant="outline"
              size="sm"
              onClick={() => aoReativar(cliente)}
              className="flex items-center gap-1 text-green-600 border-green-600 hover:bg-green-600 hover:text-white"
            >
              <RefreshCw className="h-4 w-4" />
              Reativar
            </Button>
          )}
        </div>
      </CardContent>
    </Card>
  );
}

function ClienteRow({ cliente, exibicaoNomeCliente, aoVisualizar, aoEditar, aoExcluir, aoReativar }) {
  return (
    <TableRow className="hover:bg-muted/50">
      <TableCell className="font-medium">
        <div>{cliente.name}</div>
        {cliente.nomeFantasia && <div className="text-xs text-muted-foreground">{cliente.nomeFantasia}</div>}
        {cliente.nomeMatriz && <div className="text-xs text-muted-foreground">Filial de {resolverNomeMatriz(cliente, exibicaoNomeCliente)}</div>}
      </TableCell>
      <TableCell>{cliente.documento}</TableCell>
      <TableCell>{cliente.tipoPessoa === 'J' ? 'Jurídica' : 'Física'}</TableCell>
      <TableCell>
        <Badge
          variant={cliente.active ? 'default' : 'secondary'}
          className={cliente.active ? 'bg-brand-blue hover:bg-brand-blue-dark' : ''}
        >
          {cliente.active ? 'Ativo' : 'Inativo'}
        </Badge>
      </TableCell>
      <TableCell className="text-right">
        <div className="flex gap-1 justify-end">
          <Button
            variant="ghost"
            size="sm"
            onClick={() => aoVisualizar(cliente)}
            className="h-8 w-8 p-0 text-brand-blue hover:bg-brand-blue hover:text-white"
          >
            <Eye className="h-4 w-4" />
          </Button>
          <Button variant="ghost" size="sm" onClick={() => aoEditar(cliente)} className="h-8 w-8 p-0">
            <Edit className="h-4 w-4" />
          </Button>
          {cliente.active ? (
            <Button
              variant="ghost"
              size="sm"
              onClick={() => aoExcluir(cliente)}
              className="h-8 w-8 p-0 text-destructive hover:bg-destructive hover:text-destructive-foreground"
            >
              <Trash2 className="h-4 w-4" />
            </Button>
          ) : (
            <Button
              variant="ghost"
              size="sm"
              onClick={() => aoReativar(cliente)}
              className="h-8 w-8 p-0 text-green-600 hover:bg-green-600 hover:text-white"
            >
              <RefreshCw className="h-4 w-4" />
            </Button>
          )}
        </div>
      </TableCell>
    </TableRow>
  );
}

const CABECALHOS = ['Nome/Razão Social', 'Documento', 'Tipo', 'Status', 'Ações'];

function SecaoDeClientes({ titulo, ativos, clientes, pagina, aoMudarPagina, modoVisualizacao, ...acoes }) {
  if (clientes.length === 0) return null;
  const { itens, ...paginacao } = paginar(clientes, pagina);

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h3>{titulo}</h3>
        <Badge variant="outline" className={ativos ? 'border-brand-blue text-brand-blue' : ''}>
          {clientes.length}
        </Badge>
      </div>
      {modoVisualizacao === 'cards' ? (
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {itens.map((c) => (<ClienteCard key={c.id} cliente={c} {...acoes} />))}
        </div>
      ) : (
        <div className="border rounded-lg">
          <Table>
            <TableHeader>
              <TableRow className={ativos ? 'bg-brand-blue/5' : 'bg-muted/30'}>
                {CABECALHOS.map((cabecalho) => (
                  <TableHead
                    key={cabecalho}
                    className={cn(cabecalho === 'Ações' && 'text-right', ativos && 'font-medium text-brand-blue')}
                  >
                    {cabecalho}
                  </TableHead>
                ))}
              </TableRow>
            </TableHeader>
            <TableBody>
              {itens.map((c) => (<ClienteRow key={c.id} cliente={c} {...acoes} />))}
            </TableBody>
          </Table>
        </div>
      )}
      <Paginacao {...paginacao} aoMudarPagina={aoMudarPagina} />
    </div>
  );
}

export default function ListaClientes({
  clientes,
  aoEditar,
  aoExcluir,
  aoVisualizar,
  aoReativar,
  modoVisualizacao,
  exibicaoNomeCliente = 'razaoSocial',
}) {
  const [searchTerm, setSearchTerm] = useState('');
  const [paginas, setPaginas] = useState({ ativos: 1, inativos: 1 });

  const preparados = useMemo(() => prepararClientes(clientes, exibicaoNomeCliente), [clientes, exibicaoNomeCliente]);
  const { ativos, inativos } = useMemo(() => clientesDaBusca(preparados, searchTerm), [preparados, searchTerm]);

  const comum = { modoVisualizacao, exibicaoNomeCliente, aoVisualizar, aoEditar, aoExcluir, aoReativar };

  return (
    <div id="tour-lista-ativos" className="space-y-6">
      <div id="tour-busca" className="relative">
        <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
        <Input
          placeholder="Buscar clientes por nome ou CPF/CNPJ..."
          value={searchTerm}
          onChange={(e) => { setSearchTerm(e.target.value); setPaginas({ ativos: 1, inativos: 1 }); }}
          className="pl-10"
        />
      </div>

      <SecaoDeClientes
        titulo="Clientes Ativos"
        ativos
        clientes={ativos}
        pagina={paginas.ativos}
        aoMudarPagina={(pagina) => setPaginas((atual) => ({ ...atual, ativos: pagina }))}
        {...comum}
      />
      <SecaoDeClientes
        titulo="Clientes Inativos"
        clientes={inativos}
        pagina={paginas.inativos}
        aoMudarPagina={(pagina) => setPaginas((atual) => ({ ...atual, inativos: pagina }))}
        {...comum}
      />

      {ativos.length + inativos.length === 0 && (
        <div className="text-center py-12">
          <div className="space-y-3">
            <div className="mx-auto w-16 h-16 bg-muted rounded-full flex items-center justify-center">
              <Search className="h-6 w-6 text-muted-foreground" />
            </div>
            <h3>Nenhum cliente encontrado</h3>
            <p className="text-muted-foreground max-w-md mx-auto">
              {searchTerm
                ? `Não encontramos clientes que correspondam à busca "${searchTerm}".`
                : 'Ainda não há clientes cadastrados no sistema.'}
            </p>
          </div>
        </div>
      )}
    </div>
  );
}
