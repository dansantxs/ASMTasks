using System.ComponentModel.DataAnnotations;
using API.DB;
using API.DB.DAOs;
using API.DTOs.Relatorios;
using API.Erros;
using API.Models;
using API.Regras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// Relatórios calculados no servidor (ADR 0003).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public class RelatoriosController(DBContext dbContext, IRelogio relogio, ILogger<RelatoriosController> logger) : ControllerBase
    {
        private static readonly ProjetosDAO _projetosDAO = new();

        /// <summary>
        /// O período em que o Relatório de Comissão abre: o último mês fechado (COM-01).
        /// </summary>
        [HttpGet("comissao/periodo-padrao")]
        [ProducesResponseType(typeof(PeriodoPadraoResponse), StatusCodes.Status200OK)]
        public IActionResult ObterPeriodoPadraoDaComissao()
        {
            var (inicio, fim) = PeriodoPadrao.DaComissao(relogio.Hoje);
            return Ok(new PeriodoPadraoResponse { Inicio = inicio, Fim = fim });
        }

        /// <summary>
        /// O Relatório de Comissão pronto: as seções da visão Detalhada e o Resumo (specs/dominio/comissao.md).
        /// </summary>
        /// <response code="200">O relatório; sem nada concluído no período, seções e Resumo vazios.</response>
        /// <response code="400">Parâmetro inválido.</response>
        [HttpGet("comissao")]
        [ProducesResponseType(typeof(RelatorioComissaoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObterComissao([FromQuery] RelatorioComissaoRequest pedido)
        {
            try
            {
                var opcoes = OpcoesDaComissao.Ler(pedido);

                // Primeiro os agendamentos vencidos: a conclusão que o sistema grava neles tem de entrar nas
                // consultas seguintes.
                await Atendimento.ConcluirVencidosAsync(dbContext);

                // COM-02, COM-04: período e cliente escolhem as tarefas e as conclusões. Colaborador e tipo não
                // restringem a busca: o crédito depende de todas as reatribuições da tarefa. O último segundo
                // do período entra inteiro (M03-11, decisão P5 do M03).
                var conclusoes = await Atendimento.ObterHistoricoStatusRelatorioAsync(
                    dbContext, opcoes.DataInicio, antesDe: opcoes.AntesDe, tipo: 'C', clienteId: opcoes.ClienteId);
                var atendimentos = await Atendimento.ObterDasConclusoesAsync(
                    dbContext, opcoes.DataInicio, opcoes.AntesDe, opcoes.ClienteId);
                var (eventos, _) = await _projetosDAO.ObterRelatorioHistoricoAsync(
                    dbContext, tipo: null, colaboradorId: null, projetoId: null, clienteId: opcoes.ClienteId, etapaId: null,
                    opcoes.DataInicio, dataFim: null, historicoCompleto: true, antesDe: opcoes.AntesDe);

                var colaboradores = await Colaborador.ObterTodosAsync(dbContext);
                var etapas = await Etapa.ObterTodosAsync(dbContext);
                var configuracao = await ConfiguracaoSistema.ObterAsync(dbContext);

                var dados = new DadosDoRelatorio(eventos, conclusoes, atendimentos, colaboradores, etapas,
                    UsarNomeFantasia: configuracao.ExibicaoNomeCliente == "nomeFantasia");
                return Ok(RelatorioDeComissao.Gerar(dados, opcoes));
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "gerar o relatório de comissão");
            }
        }
    }
}
