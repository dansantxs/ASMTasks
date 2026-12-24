using API.DB;
using API.Erros;
using API.DB.DAOs;
using API.DTOs.Dashboard;
using API.Models;
using API.Regras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    [Authorize]
    public class DashboardController(DBContext dbContext, IRelogio relogio, ILogger<DashboardController> logger) : ControllerBase
    {
        private static readonly ProjetosDAO _projetosDAO = new();

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Obter([FromQuery] int? colaboradorId, [FromQuery] string? periodo, [FromQuery] string? ordem)
        {
            try
            {
                var colaboradorIdLogado = ObterColaboradorIdLogado();
                var ehAdministrador = ObterEhAdministrador();

                // Usuários comuns só veem os próprios dados
                if (!ehAdministrador)
                    colaboradorId = null;

                var config = await new ConfiguracoesSistemaDAO().ObterAsync(dbContext);
                var hoje = relogio.Hoje;
                var janela = DashboardDAO.ResolverPeriodo(periodo, hoje);

                // O ranking só aparece na visão geral do administrador; fora dela o histórico nem é lido.
                IReadOnlyCollection<CreditoDeTarefa> creditos = DashboardDAO.EhVisaoGlobal(ehAdministrador, colaboradorId)
                    ? await ObterCreditosAsync(janela)
                    : [];

                var dao = new DashboardDAO();
                var dashboard = await dao.ObterDashboardAsync(dbContext, colaboradorIdLogado, ehAdministrador, colaboradorId, hoje, janela, creditos, config.ExibicaoNomeCliente, ordem);

                return Ok(dashboard);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao obter o dashboard (colaboradorId={ColaboradorId}, periodo={Periodo})", colaboradorId, periodo);
                return RespostaDeErro.Inesperado(this, logger, ex, "carregar o dashboard");
            }
        }

        /// <summary>
        /// COM-22: os eventos vêm da mesma consulta do Relatório de Comissão (COM-02), sem as somas de tempo, que o
        /// ranking não usa. O fim da janela já é exclusivo, então o último segundo do período entra inteiro.
        /// </summary>
        private async Task<IReadOnlyCollection<CreditoDeTarefa>> ObterCreditosAsync(DashboardPeriodoDTO janela)
        {
            var (eventos, _) = await _projetosDAO.ObterRelatorioHistoricoAsync(
                dbContext, tipo: null, colaboradorId: null, projetoId: null, clienteId: null, etapaId: null,
                dataInicio: janela.Inicio, dataFim: null, historicoCompleto: true, antesDe: janela.Fim, comTemposRealizados: false);
            var etapas = await Etapa.ObterTodosAsync(dbContext);
            return RankingDeTarefas.Creditos(eventos, etapas, janela.Inicio);
        }

        private int ObterColaboradorIdLogado()
        {
            var claim = User.FindFirstValue("colaboradorId");
            if (!int.TryParse(claim, out var colaboradorId) || colaboradorId <= 0)
                throw new ValidationException("Token inválido.");
            return colaboradorId;
        }

        private bool ObterEhAdministrador()
        {
            var claim = User.FindFirstValue("ehAdministrador");
            return bool.TryParse(claim, out var ehAdmin) && ehAdmin;
        }
    }
}
