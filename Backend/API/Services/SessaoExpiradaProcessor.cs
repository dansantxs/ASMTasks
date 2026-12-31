using API.DB;
using API.DB.DAOs;
using API.Regras;

namespace API.Services
{
    /// <summary>
    /// ETP-24: pausa a tarefa que passou do limite da sessão do responsável, com a hora do limite. O fim da sessão fica
    /// no banco (Usuario.SessaoExpiraEm), então a pausa não depende de a API ter ficado no ar desde o login.
    /// </summary>
    public class SessaoExpiradaProcessor(
        DBContext dbContext,
        UsuariosDAO usuariosDAO,
        ProjetosDAO projetosDAO,
        IConfiguration configuracao,
        ILogger<SessaoExpiradaProcessor> logger)
    {
        public const string ObservacaoPausaAutomatica = "Pausada automaticamente: sessão expirada.";

        /// <summary>A rotina: todas as tarefas em andamento. Devolve quantas pausou.</summary>
        public async Task<int> ProcessarAsync(DateTime agora, CancellationToken cancellationToken) =>
            (await PausarVencidasAsync(agora, colaboradorId: null, cancellationToken)).Pausadas;

        /// <summary>
        /// O login renova o limite. Antes, pausa o que já tinha vencido: sem isso, o limite antigo se perderia, e o tempo
        /// entre ele e o login entraria na tarefa. Se a pausa ou a gravação falhar, o limite antigo fica, a rotina tenta de
        /// novo, e o login segue.
        /// </summary>
        public async Task RenovarSessaoAsync(int usuarioId, int colaboradorId, DateTime agora, CancellationToken cancellationToken)
        {
            try
            {
                var (_, falhas) = await PausarVencidasAsync(agora, colaboradorId, cancellationToken);
                if (falhas == 0)
                    await usuariosDAO.AtualizarFimDaSessaoAsync(dbContext, usuarioId, agora + LimiteDaSessao.Duracao(configuracao));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro ao renovar o fim da sessao do usuario {UsuarioId}.", usuarioId);
            }
        }

        private async Task<(int Pausadas, int Falhas)> PausarVencidasAsync(DateTime agora, int? colaboradorId, CancellationToken cancellationToken)
        {
            var duracao = LimiteDaSessao.Duracao(configuracao);
            var (pausadas, falhas) = (0, 0);

            foreach (var tarefa in await projetosDAO.ObterTarefasEmAndamentoAsync(dbContext, colaboradorId))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var limite = LimiteDaSessao.DaTarefa(tarefa.Inicio, tarefa.SessaoExpiraEm, duracao);
                if (limite > agora) continue;

                try
                {
                    // Só o cronômetro lido acima: quem pausou e reiniciou neste meio-tempo não é pausado.
                    if (!await projetosDAO.PausarTarefaAsync(dbContext, tarefa.TarefaId, limite, ObservacaoPausaAutomatica, tarefa.Inicio))
                        continue;
                    pausadas++;
                    logger.LogInformation("Tarefa {TarefaId} pausada automaticamente no limite da sessao, {Limite}.", tarefa.TarefaId, limite);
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
