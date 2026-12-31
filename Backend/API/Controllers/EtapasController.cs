using API.DB;
using API.Erros;
using API.DB.DAOs;
using API.DTOs.Cargos;
using API.DTOs.Etapas;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace API.Controllers
{
    /// <summary>
    /// Controlador responsável por gerenciar as etapas de desenvolvimento do sistema.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class EtapasController(DBContext dbContext, ILogger<EtapasController> logger) : ControllerBase
    {
        private static readonly EtapasDAO _etapasDAO = new EtapasDAO();

        /// <summary>
        /// Cria uma nova etapa de desenvolvimento.
        /// </summary>
        /// <param name="request">Dados da etapa a ser criada.</param>
        /// <returns>O ID da etapa criada.</returns>
        /// <response code="201">Etapa criada com sucesso.</response>
        /// <response code="400">Erro de validação nos dados enviados.</response>
        /// <response code="500">Erro interno ao criar a etapa.</response>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Criar([FromBody] EtapaCriarRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var etapa = new Etapa
                {
                    Nome = request.Nome,
                    Descricao = request.Descricao,
                    Ordem = request.Ordem,
                    EhEtapaFinal = request.EhEtapaFinal,
                    EhEtapaTeste = request.EhEtapaTeste,
                    EhEtapaElaboracao = request.EhEtapaElaboracao ?? false
                };

                var id = await etapa.CriarAsync(dbContext);
                return CreatedAtAction(nameof(ObterPorId), new { id }, new { id, mensagem = "Etapa criada com sucesso." });
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "criar a etapa");
            }
        }

        /// <summary>
        /// Atualiza os dados de uma etapa existente.
        /// </summary>
        /// <param name="id">ID da etapa a ser atualizada.</param>
        /// <param name="request">Dados atualizados da etapa.</param>
        /// <response code="204">Etapa atualizada com sucesso.</response>
        /// <response code="400">Erro de validação nos dados enviados.</response>
        /// <response code="404">Etapa não encontrada.</response>
        /// <response code="500">Erro interno ao atualizar a etapa.</response>
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Atualizar(int id, [FromBody] EtapaAtualizarRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var etapa = await Etapa.ObterPorIdAsync(dbContext, id);
                if (etapa == null)
                    return NotFound(new { erro = "Etapa não encontrada." });

                etapa.Nome = request.Nome;
                etapa.Descricao = request.Descricao;
                etapa.Ordem = request.Ordem;
                etapa.EhEtapaFinal = request.EhEtapaFinal;
                etapa.EhEtapaTeste = request.EhEtapaTeste;
                etapa.EhEtapaElaboracao = request.EhEtapaElaboracao ?? etapa.EhEtapaElaboracao;

                await etapa.AtualizarAsync(dbContext);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "atualizar a etapa");
            }
        }

        /// <summary>
        /// Inativa uma etapa.
        /// </summary>
        /// <param name="id">ID da etapa a ser inativada.</param>
        /// <response code="204">Etapa inativada com sucesso.</response>
        /// <response code="404">Etapa não encontrada.</response>
        /// <response code="500">Erro interno ao inativar a etapa.</response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Inativar(int id)
        {
            try
            {
                var etapa = await Etapa.ObterPorIdAsync(dbContext, id);
                if (etapa == null)
                    return NotFound(new { erro = "Etapa não encontrada." });

                await etapa.InativarAsync(dbContext);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "inativar a etapa");
            }
        }

        /// <summary>
        /// Reativa uma etapa previamente inativada.
        /// </summary>
        /// <param name="id">ID da etapa a ser reativada.</param>
        /// <response code="204">Etapa reativada com sucesso.</response>
        /// <response code="404">Etapa não encontrada.</response>
        /// <response code="500">Erro interno ao reativar a etapa.</response>
        [HttpPut("{id}/reativar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Reativar(int id)
        {
            try
            {
                var etapa = await Etapa.ObterPorIdAsync(dbContext, id);
                if (etapa == null)
                    return NotFound(new { erro = "Etapa não encontrada." });

                await etapa.ReativarAsync(dbContext);
                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "reativar a etapa");
            }
        }

        /// <summary>
        /// Reordena as etapas conforme a nova sequência informada.
        /// </summary>
        [HttpPost("reordenar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Reordenar([FromBody] List<EtapaOrdemItem> request)
        {
            try
            {
                var itens = request.Select(r => (r.Id, r.Ordem));
                await _etapasDAO.ReordenarAsync(dbContext, itens);
                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "reordenar as etapas");
            }
        }

        /// <summary>
        /// Retorna todas as etapas cadastradas.
        /// </summary>
        /// <returns>Lista de etapas cadastradas.</returns>
        /// <response code="200">Lista retornada com sucesso.</response>
        /// <response code="204">Nenhuma etapa encontrada.</response>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ObterTodos()
        {
            var etapas = await Etapa.ObterTodosAsync(dbContext);
            if (etapas == null || !etapas.Any())
                return NoContent();

            var response = etapas.Select(etapa => new EtapaResponse
            {
                Id = etapa.Id,
                Nome = etapa.Nome,
                Descricao = etapa.Descricao,
                Ativo = etapa.Ativo,
                PossuiTarefasAtivas = false,
                Ordem = etapa.Ordem,
                EhEtapaFinal = etapa.EhEtapaFinal,
                EhEtapaTeste = etapa.EhEtapaTeste,
                EhEtapaElaboracao = etapa.EhEtapaElaboracao
            });

            return Ok(response);
        }

        /// <summary>
        /// Busca uma etapa específica pelo ID.
        /// </summary>
        /// <param name="id">ID da etapa.</param>
        /// <returns>Dados da etapa correspondente.</returns>
        /// <response code="200">Etapa encontrada.</response>
        /// <response code="404">Etapa não encontrada.</response>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObterPorId(int id)
        {
            var etapa = await Etapa.ObterPorIdAsync(dbContext, id);
            if (etapa == null)
                return NotFound(new { erro = "Etapa não encontrada." });

            var response = new EtapaResponse
            {
                Id = etapa.Id,
                Nome = etapa.Nome,
                Descricao = etapa.Descricao,
                Ativo = etapa.Ativo,
                PossuiTarefasAtivas = false,
                Ordem = etapa.Ordem,
                EhEtapaFinal = etapa.EhEtapaFinal,
                EhEtapaTeste = etapa.EhEtapaTeste,
                EhEtapaElaboracao = etapa.EhEtapaElaboracao
            };

            return Ok(response);
        }
    }
}
