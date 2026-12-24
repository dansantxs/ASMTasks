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
    public class RelatoriosController(DBContext dbContext, ILogger<RelatoriosController> logger) : ControllerBase
    {
        private static readonly ProjetosDAO _projetosDAO = new();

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

                // Primeiro a lista de atendimentos: a leitura dela conclui os agendamentos vencidos, e as
                // conclusões que ela grava têm de entrar na consulta seguinte.
                var atendimentos = await Atendimento.ObterTodosAsync(dbContext);

                // COM-02, COM-04: período e cliente escolhem as tarefas e as conclusões. Colaborador e tipo não
                // restringem a busca: o crédito depende de todas as reatribuições da tarefa. O fim é inclusivo até
                // o segundo exato, como na tela; a decisão P5 faz o último segundo entrar inteiro no M03d (M03-11).
                var conclusoes = await Atendimento.ObterHistoricoStatusRelatorioAsync(
                    dbContext, opcoes.DataInicio, opcoes.DataFim, tipo: 'C', clienteId: opcoes.ClienteId);
                var (eventos, _) = await _projetosDAO.ObterRelatorioHistoricoAsync(
                    dbContext, tipo: null, colaboradorId: null, projetoId: null, clienteId: opcoes.ClienteId, etapaId: null,
                    opcoes.DataInicio, opcoes.DataFim, historicoCompleto: true);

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
