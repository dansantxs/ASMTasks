using API.DTOs.Relatorios;

namespace API.Regras
{
    /// <summary>
    /// O item de MontagemDeItens no formato que as telas recebem: o mesmo na Comissão e nos Históricos.
    /// </summary>
    public static class RespostaDoItem
    {
        /// <summary>Preenche e devolve <paramref name="resposta"/>, que pode já ter os campos próprios do relatório.</summary>
        public static T Preencher<T>(T resposta, ItemDoRelatorio item) where T : ItemDoRelatorioResponse
        {
            resposta.Tipo = item.EhTarefa ? "tarefa" : "atendimento";
            resposta.Id = item.Id;
            resposta.ClienteNome = item.ClienteNome;
            resposta.ProjetoTitulo = item.ProjetoTitulo;
            resposta.Titulo = item.Titulo;
            resposta.Descricao = item.Descricao;
            resposta.DesenvolvedorId = item.Desenvolvedor?.ColaboradorId;
            resposta.DesenvolvedorNome = item.Desenvolvedor?.Nome;
            resposta.AprovadorId = item.Aprovador?.ColaboradorId;
            resposta.AprovadorNome = item.Aprovador?.Nome;
            resposta.DataConclusao = item.DataConclusao;
            resposta.ExecucaoPrevistaMin = item.ExecucaoPrevistaMin;
            resposta.TestePrevistoMin = item.TestePrevistoMin;
            resposta.ExecucaoRealizadaMin = item.ExecucaoRealizadaMin;
            resposta.TesteRealizadoMin = item.TesteRealizadoMin;
            resposta.DuracaoAgendadaMin = item.DuracaoAgendadaMin;
            resposta.Tempos = Tempos(item);
            resposta.Linhas = item.Linhas.Select(l => new LinhaDoItemResponse
            {
                EtapaId = l.EtapaId,
                EtapaNome = l.EtapaNome,
                EhEtapaElaboracao = l.EhElaboracao,
                ColaboradorId = l.ColaboradorId,
                ColaboradorNome = l.ColaboradorNome,
                DataHora = l.DataHora,
                Observacao = l.Observacao
            }).ToList();
            return resposta;
        }

        /// <summary>COM-09: a linha de tempos do item. A parte que é zero não aparece; sem nenhuma, null.</summary>
        private static string? Tempos(ItemDoRelatorio item)
        {
            var partes = new List<string>();
            if (ComPrevisto(item.ExecucaoRealizadaMin, item.ExecucaoPrevistaMin) is { } execucao) partes.Add($"Execução: {execucao}");
            if (ComPrevisto(item.TesteRealizadoMin, item.TestePrevistoMin) is { } teste) partes.Add($"Teste: {teste}");
            return partes.Count > 0 ? string.Join(" · ", partes) : null;
        }

        /// <summary>'2h 15min (prev. 3h)', sem a parte que não existe.</summary>
        private static string? ComPrevisto(int realizado, int previsto) =>
            (EmTexto(realizado), EmTexto(previsto)) switch
            {
                (null, null) => null,
                (null, { } p) => $"prev. {p}",
                ({ } r, null) => r,
                ({ } r, { } p) => $"{r} (prev. {p})"
            };

        /// <summary>'45min', '2h 15min' ou, a partir de 24h, '1d 6h'.</summary>
        private static string? EmTexto(int minutos)
        {
            if (minutos == 0) return null;
            if (minutos < 60) return $"{minutos}min";
            var (horas, restoMin) = (minutos / 60, minutos % 60);
            if (horas < 24) return restoMin > 0 ? $"{horas}h {restoMin}min" : $"{horas}h";
            var (dias, restoHoras) = (horas / 24, horas % 24);
            return restoHoras > 0 ? $"{dias}d {restoHoras}h" : $"{dias}d";
        }
    }
}
