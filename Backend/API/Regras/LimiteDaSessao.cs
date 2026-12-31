namespace API.Regras
{
    /// <summary>ETP-24: até quando uma tarefa pode ficar em andamento. Sem banco nem HTTP.</summary>
    public static class LimiteDaSessao
    {
        private const int MinutosPadrao = 720;

        /// <summary>Quanto dura a sessão (Jwt:ExpirationMinutes).</summary>
        public static TimeSpan Duracao(IConfiguration configuracao) => TimeSpan.FromMinutes(
            int.TryParse(configuracao["Jwt:ExpirationMinutes"], out var minutos) ? minutos : MinutosPadrao);

        /// <summary>
        /// O fim da sessão mais recente do responsável. Se ela não cobre o início da tarefa (o responsável não entrou,
        /// ou outra pessoa iniciou por ele depois do fim da sessão), conta a mesma duração a partir do início.
        /// </summary>
        public static DateTime DaTarefa(DateTime inicio, DateTime? sessaoExpiraEm, TimeSpan duracao) =>
            sessaoExpiraEm is { } fim && fim > inicio ? fim : inicio + duracao;
    }
}
