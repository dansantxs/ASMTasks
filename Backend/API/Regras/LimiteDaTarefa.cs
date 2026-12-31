namespace API.Regras
{
    public enum MotivoDoLimite { SessaoExpirada, FimDoExpediente }

    /// <summary>ETP-24 e ETP-25: até quando uma tarefa pode ficar em andamento. Sem banco nem HTTP.</summary>
    public static class LimiteDaTarefa
    {
        private const int MinutosPadrao = 720;

        /// <summary>Quanto dura a sessão (Jwt:ExpirationMinutes).</summary>
        public static TimeSpan Duracao(IConfiguration configuracao) => TimeSpan.FromMinutes(
            int.TryParse(configuracao["Jwt:ExpirationMinutes"], out var minutos) ? minutos : MinutosPadrao);

        /// <summary>O que vier primeiro: o limite da sessão ou o fim do expediente. No empate, o do expediente.</summary>
        public static (DateTime Hora, MotivoDoLimite Motivo) Da(DateTime inicio, DateTime? sessaoExpiraEm, TimeSpan duracao, TimeSpan fimDoExpediente)
        {
            var sessao = DaSessao(inicio, sessaoExpiraEm, duracao);
            var expediente = DoExpediente(inicio, fimDoExpediente);
            return sessao < expediente ? (sessao, MotivoDoLimite.SessaoExpirada) : (expediente, MotivoDoLimite.FimDoExpediente);
        }

        /// <summary>
        /// ETP-24: o fim da sessão mais recente do responsável. Se ela não cobre o início da tarefa (o responsável não
        /// entrou, ou outra pessoa iniciou por ele depois do fim da sessão), conta a mesma duração a partir do início.
        /// </summary>
        public static DateTime DaSessao(DateTime inicio, DateTime? sessaoExpiraEm, TimeSpan duracao) =>
            sessaoExpiraEm is { } fim && fim > inicio ? fim : inicio + duracao;

        /// <summary>ETP-25: o primeiro fim de expediente depois do início. Quem inicia depois dele só para no do dia seguinte.</summary>
        public static DateTime DoExpediente(DateTime inicio, TimeSpan fimDoExpediente)
        {
            var doDia = inicio.Date + fimDoExpediente;
            return doDia > inicio ? doDia : doDia.AddDays(1);
        }
    }
}
