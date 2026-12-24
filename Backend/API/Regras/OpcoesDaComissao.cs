using System.ComponentModel.DataAnnotations;
using System.Globalization;
using API.DTOs.Relatorios;

namespace API.Regras
{
    /// <summary>COM-16. Teste é o tipo "Aprovação": as mesmas tarefas, com o crédito de quem testou (COM-15).</summary>
    public enum TipoDoRelatorio { Todos, Tarefa, Atendimento, Teste }

    /// <summary>As opções do Relatório de Comissão, já conferidas. Data null = sem limite.</summary>
    public sealed record OpcoesDaComissao(
        DateTime? DataInicio = null,
        DateTime? DataFim = null,
        TipoDoRelatorio Tipo = TipoDoRelatorio.Todos,
        int? ColaboradorId = null,
        int? ClienteId = null,
        bool OrdenarPorData = false,
        bool Decrescente = false,
        bool TotalizarPorTeste = false)
    {
        private const string FormatoDaData = "yyyy-MM-dd'T'HH:mm:ss";

        /// <summary>O menor ano da coluna datetime do SQL Server; antes dele a consulta daria erro.</summary>
        private const int PrimeiroAno = 1753;

        /// <summary>
        /// O limite exclusivo da consulta: um segundo depois de <c>DataFim</c>, para o último segundo do período
        /// entrar inteiro (COM-02; M03-11, decisão P5 do M03). Null = sem limite, também no fim do calendário.
        /// </summary>
        public DateTime? AntesDe => DataFim is { } fim && fim < DateTime.MaxValue.AddSeconds(-1) ? fim.AddSeconds(1) : null;

        /// <summary>
        /// Lê os parâmetros da URL. Em branco vale o padrão da tela; valor inválido lança
        /// ValidationException com a mensagem que o controller devolve com 400.
        /// </summary>
        public static OpcoesDaComissao Ler(RelatorioComissaoRequest pedido) => new(
            Data(pedido.DataInicio, "dataInicio"),
            Data(pedido.DataFim, "dataFim"),
            Escolha(pedido.Tipo, "tipo", ("todos", TipoDoRelatorio.Todos), ("tarefa", TipoDoRelatorio.Tarefa),
                ("atendimento", TipoDoRelatorio.Atendimento), ("teste", TipoDoRelatorio.Teste)),
            Id(pedido.ColaboradorId, "colaboradorId"),
            Id(pedido.ClienteId, "clienteId"),
            Escolha(pedido.Ordem, "ordem", ("cliente", false), ("data", true)),
            Escolha(pedido.Direcao, "direcao", ("asc", false), ("desc", true)),
            Escolha(pedido.TotalizarPor, "totalizarPor", ("elaboracao", false), ("teste", true)));

        /// <summary>COM-02: hora local e sem fuso, como o banco grava (issue #52).</summary>
        private static DateTime? Data(string? valor, string parametro)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            if (!DateTime.TryParseExact(valor, FormatoDaData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
                || data.Year < PrimeiroAno)
                throw new ValidationException(
                    $"O parâmetro '{parametro}' deve ser uma data no formato AAAA-MM-DDTHH:mm:ss, em hora local e sem fuso, a partir do ano {PrimeiroAno}.");
            return data;
        }

        private static int? Id(string? valor, string parametro)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            if (!int.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                throw new ValidationException($"O parâmetro '{parametro}' deve ser um número inteiro maior que zero.");
            return id;
        }

        /// <summary>O valor da opção escolhida; em branco, a primeira.</summary>
        private static T Escolha<T>(string? valor, string parametro, params (string Texto, T Valor)[] opcoes)
        {
            if (string.IsNullOrWhiteSpace(valor)) return opcoes[0].Valor;
            foreach (var opcao in opcoes)
                if (opcao.Texto == valor) return opcao.Valor;
            throw new ValidationException(
                $"O parâmetro '{parametro}' deve ser {string.Join(", ", opcoes[..^1].Select(o => $"'{o.Texto}'"))} ou '{opcoes[^1].Texto}'.");
        }
    }
}
