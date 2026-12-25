using System.Globalization;
using API.DTOs.Relatorios;

namespace API.Regras
{
    /// <summary>
    /// O Relatório de Comissão: o filtro de colaborador, as seções da Detalhada e o Resumo, sobre os itens de
    /// MontagemDeItens. Função pura (ADR 0003, item 1; design do M03, D1 e D2).
    /// A tela (Frontend/src/app/relatorios/comissao) só exibe e exporta o que sai daqui.
    /// </summary>
    public static class RelatorioDeComissao
    {
        /// <summary>
        /// Ordem alfabética do português, sem diferenciar maiúsculas nem acentos, como o localeCompare('pt-BR',
        /// { sensitivity: 'base' }) do navegador.
        /// </summary>
        private static readonly StringComparer _ordemAlfabetica = StringComparer.Create(
            CultureInfo.GetCultureInfo("pt-BR"), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

        public static RelatorioComissaoResponse Gerar(DadosDoRelatorio dados, OpcoesDaComissao opcoes)
        {
            var itens = MontagemDeItens.Montar(dados, opcoes.Tipo, opcoes.DataInicio);

            // COM-17: o filtro escolhe pelo crédito de elaboração, e não pela participação, também no tipo
            // "Aprovação". As passagens das outras pessoas continuam dentro de cada item.
            var visiveis = opcoes.ColaboradorId == null
                ? itens
                : itens.Where(i => i.Desenvolvedor?.ColaboradorId == opcoes.ColaboradorId).ToList();

            return new RelatorioComissaoResponse
            {
                Secoes = Secoes(visiveis, opcoes),
                Resumo = Resumo(itens, visiveis, opcoes)
            };
        }

        /// <summary>
        /// COM-19: seções por quem recebe o crédito, em ordem alfabética, com os itens numerados a partir de 1 e
        /// ordenados por cliente ou por data de conclusão; a outra chave desempata, no mesmo sentido.
        /// </summary>
        private static List<SecaoComissaoResponse> Secoes(List<ItemDoRelatorio> visiveis, OpcoesDaComissao opcoes) =>
            visiveis
                .GroupBy(i => i.CreditoNoTipo(opcoes.Tipo)!.ColaboradorId)
                .Select(daPessoa => new SecaoComissaoResponse
                {
                    ColaboradorId = daPessoa.Key,
                    ColaboradorNome = daPessoa.First().CreditoNoTipo(opcoes.Tipo)!.Nome,
                    Itens = Ordenar(daPessoa, opcoes).Select((item, i) => RespostaDoItem.Preencher(new ItemComissaoResponse { Numero = i + 1 }, item)).ToList()
                })
                .OrderBy(s => s.ColaboradorNome, _ordemAlfabetica)
                .ToList();

        private static IEnumerable<ItemDoRelatorio> Ordenar(IEnumerable<ItemDoRelatorio> itens, OpcoesDaComissao opcoes) =>
            (opcoes.OrdenarPorData, opcoes.Decrescente) switch
            {
                (false, false) => itens.OrderBy(i => i.ClienteNome, _ordemAlfabetica).ThenBy(i => i.DataConclusao),
                (false, true) => itens.OrderByDescending(i => i.ClienteNome, _ordemAlfabetica).ThenByDescending(i => i.DataConclusao),
                (true, false) => itens.OrderBy(i => i.DataConclusao).ThenBy(i => i.ClienteNome, _ordemAlfabetica),
                (true, true) => itens.OrderByDescending(i => i.DataConclusao).ThenByDescending(i => i.ClienteNome, _ordemAlfabetica)
            };

        /// <summary>
        /// COM-20, COM-21: itens e horas por colaborador, do maior total para o menor, com empate por nome. Por
        /// teste só contam as tarefas. O filtro de colaborador escolhe a linha; no tipo "Aprovação" ele já
        /// escolheu os itens pela elaboração (COM-17), e o total sai por quem testou.
        /// </summary>
        private static ResumoComissaoResponse Resumo(List<ItemDoRelatorio> itens, List<ItemDoRelatorio> visiveis, OpcoesDaComissao opcoes)
        {
            var tipoAprovacao = opcoes.Tipo == TipoDoRelatorio.Teste;
            var porTeste = tipoAprovacao || opcoes.TotalizarPorTeste;

            var linhas = (tipoAprovacao ? visiveis : itens)
                .Select(item => (Item: item, Credito: porTeste ? item.Aprovador : item.Desenvolvedor))
                .Where(x => x.Credito != null)
                .GroupBy(x => x.Credito!.ColaboradorId)
                .Where(daPessoa => tipoAprovacao || opcoes.ColaboradorId == null || daPessoa.Key == opcoes.ColaboradorId)
                .Select(daPessoa => new LinhaResumoComissaoResponse
                {
                    ColaboradorId = daPessoa.Key,
                    ColaboradorNome = daPessoa.First().Credito!.Nome,
                    Total = daPessoa.Count(),
                    Minutos = daPessoa.Sum(x => MinutosDoCredito(x.Item, porTeste))
                })
                .OrderByDescending(l => l.Total)
                .ThenBy(l => l.ColaboradorNome, _ordemAlfabetica)
                .ToList();

            return new ResumoComissaoResponse
            {
                Linhas = linhas,
                Total = new TotalResumoComissaoResponse { Total = linhas.Sum(l => l.Total), Minutos = linhas.Sum(l => l.Minutos) }
            };
        }

        /// <summary>COM-21: só o realizado: o teste, a execução ou, no atendimento, a duração agendada.</summary>
        private static int MinutosDoCredito(ItemDoRelatorio item, bool porTeste) =>
            porTeste ? item.TesteRealizadoMin
            : item.EhTarefa ? item.ExecucaoRealizadaMin
            : item.DuracaoAgendadaMin;
    }
}
