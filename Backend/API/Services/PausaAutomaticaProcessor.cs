using API.DB;
using API.DB.DAOs;
using API.Regras;

namespace API.Services
{
    /// <summary>
    /// Pausa a tarefa que passou do limite da sessão do responsável (ETP-24) ou do fim do expediente (ETP-25), com a hora
    /// do limite. Tudo é lido do banco, então a pausa não depende de a API ter ficado no ar.
    /// </summary>
    public class PausaAutomaticaProcessor(
        DBContext dbContext,
        UsuariosDAO usuariosDAO,
        ProjetosDAO projetosDAO,
        ConfiguracoesSistemaDAO configuracoesDAO,
        IConfiguration configuracao,
        ILogger<PausaAutomaticaProcessor> logger)
    {
        public const string ObservacaoSessaoExpirada = "Pausada automaticamente: sessão expirada.";
        public const string ObservacaoFimDoExpediente = "Pausada automaticamente: fim do expediente.";

        /// <summary>A rotina: todas as tarefas em andamento. Devolve quantas pausou.</summary>
        public async Task<int> ProcessarAsync(DateTime agora, CancellationToken cancellationToken) =>
            (await PausarVencidasAsync(agora, colaboradorId: null, novoFimDoExpediente: null, cancellationToken)).Pausadas;

        /// <summary>ETP-26: quando a tarefa em andamento será pausada, e por quê, para a tela avisar antes.</summary>
        public async Task<(DateTime Hora, MotivoDoLimite Motivo)> ObterLimiteAsync(DateTime inicio, DateTime? sessaoExpiraEm) =>
            LimiteDaTarefa.Da(inicio, sessaoExpiraEm, LimiteDaTarefa.Duracao(configuracao), await configuracoesDAO.ObterHoraFimAgendaAsync(dbContext));

        /// <summary>
        /// O login renova o limite. Antes, pausa o que já tinha vencido: sem isso, o limite antigo se perderia, e o tempo
        /// entre ele e o login entraria na tarefa. Se a pausa ou a gravação falhar, o limite antigo fica, a rotina tenta de
        /// novo, e o login segue.
        /// </summary>
        public async Task RenovarSessaoAsync(int usuarioId, int colaboradorId, DateTime agora, CancellationToken cancellationToken)
        {
            try
            {
                var (_, falhas) = await PausarVencidasAsync(agora, colaboradorId, novoFimDoExpediente: null, cancellationToken);
                if (falhas == 0)
                    await usuariosDAO.AtualizarFimDaSessaoAsync(dbContext, usuarioId, agora + LimiteDaTarefa.Duracao(configuracao));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro ao renovar o fim da sessao do usuario {UsuarioId}.", usuarioId);
            }
        }

        /// <summary>
        /// ETP-25: chamado antes de gravar outro fim de expediente. A tarefa que ainda não venceu pelo horário atual, mas já
        /// teria vencido pelo novo, é pausada agora: com a hora nova, perderia o tempo trabalhado desde ela.
        /// </summary>
        public Task MudarFimDoExpedienteAsync(TimeSpan novoFim, DateTime agora, CancellationToken cancellationToken) =>
            PausarVencidasAsync(agora, colaboradorId: null, novoFim, cancellationToken);

        private async Task<(int Pausadas, int Falhas)> PausarVencidasAsync(DateTime agora, int? colaboradorId, TimeSpan? novoFimDoExpediente, CancellationToken cancellationToken)
        {
            var duracao = LimiteDaTarefa.Duracao(configuracao);
            var fimDoExpediente = await configuracoesDAO.ObterHoraFimAgendaAsync(dbContext);
            var (pausadas, falhas) = (0, 0);

            foreach (var tarefa in await projetosDAO.ObterTarefasEmAndamentoAsync(dbContext, colaboradorId))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var (limite, motivo) = LimiteDaTarefa.Da(tarefa.Inicio, tarefa.SessaoExpiraEm, duracao, fimDoExpediente);
                if (limite > agora)
                {
                    if (novoFimDoExpediente is not { } novo || LimiteDaTarefa.DoExpediente(tarefa.Inicio, novo) > agora) continue;
                    (limite, motivo) = (agora, MotivoDoLimite.FimDoExpediente);
                }

                try
                {
                    var observacao = motivo == MotivoDoLimite.FimDoExpediente ? ObservacaoFimDoExpediente : ObservacaoSessaoExpirada;
                    // Só o cronômetro lido acima: quem pausou e reiniciou neste meio-tempo não é pausado.
                    if (!await projetosDAO.PausarTarefaAsync(dbContext, tarefa.TarefaId, limite, observacao, tarefa.Inicio))
                        continue;
                    pausadas++;
                    logger.LogInformation("Tarefa {TarefaId} pausada automaticamente, {Motivo}, {Limite}.", tarefa.TarefaId, motivo, limite);
                }
                catch (Exception ex)
                {
                    // A tarefa continua em andamento, e a próxima execução tenta de novo. As outras seguem.
                    falhas++;
                    logger.LogError(ex, "Erro ao pausar automaticamente a tarefa {TarefaId}.", tarefa.TarefaId);
                }
            }

            return (pausadas, falhas);
        }
    }
}
