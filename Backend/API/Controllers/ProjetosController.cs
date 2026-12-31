using API.DB;
using API.Erros;
using API.DB.DAOs;
using API.DTOs.Projetos;
using API.DTOs.Relatorios;
using API.Models;
using API.Regras;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public class ProjetosController(DBContext dbContext, ILogger<ProjetosController> logger) : ControllerBase
    {
        private readonly DBContext _dbContext = dbContext;
        private static readonly ProjetosDAO _projetosDAO = new();

        private static readonly string[] _tiposArquivoPermitidos =
        [
            "image/jpeg", "image/png", "image/gif", "image/webp",
            "application/pdf",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", // .xlsx
            "application/vnd.ms-excel"                                            // .xls
        ];

        // Arquivos de texto (XML, OFX, REM e RET) não têm Content-Type
        // confiável no navegador (costuma vir vazio ou application/octet-stream),
        // então são identificados pela extensão, não pelo que o navegador declarou.
        private static readonly Dictionary<string, string> _extensoesTextoPermitidas = new()
        {
            [".xml"] = "text/xml",
            [".ofx"] = "application/x-ofx",
            [".ret"] = "text/plain", // RET (CNAB)
            [".rem"] = "text/plain", // REM (CNAB)
        };

        // Assinaturas de magic bytes por tipo MIME: cada entrada é uma lista de prefixos válidos.
        private static readonly Dictionary<string, byte[][]> _magicBytes = new()
        {
            ["image/jpeg"] = [[0xFF, 0xD8, 0xFF]],
            ["image/png"]  = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
            ["image/gif"]  = [[0x47, 0x49, 0x46, 0x38]], // GIF8
            ["image/webp"] = [[0x52, 0x49, 0x46, 0x46]], // RIFF (cabeçalho WebP)
            ["application/pdf"] = [[0x25, 0x50, 0x44, 0x46]], // %PDF
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = [[0x50, 0x4B, 0x03, 0x04]], // PK (ZIP/OOXML)
            ["application/vnd.ms-excel"] = [[0xD0, 0xCF, 0x11, 0xE0]], // Compound Document (OLE2)
        };

        private static bool ValidarMagicBytes(byte[] cabecalho, string contentType)
        {
            if (!_magicBytes.TryGetValue(contentType, out var assinaturas))
                return false;
            return assinaturas.Any(sig => cabecalho.Length >= sig.Length && sig.SequenceEqual(cabecalho[..sig.Length]));
        }

        // Para arquivos de texto não há magic bytes binários: valida só que o
        // conteúdo não é binário (sem byte nulo), rejeitando disfarces de .exe/.zip etc.
        private static bool ValidarConteudoTexto(byte[] conteudo)
        {
            return conteudo.Length > 0 && !conteudo.Contains((byte)0);
        }

        private static long ObterLimiteTamanhoBytes(ConfiguracaoSistema config, string contentType, bool ehArquivoTexto)
        {
            int? limiteMb = ehArquivoTexto
                ? config.AnexoLimiteDocumentoMB
                : contentType.StartsWith("image/")
                    ? config.AnexoLimiteImagemMB
                    : contentType == "application/pdf"
                        ? config.AnexoLimitePdfMB
                        : (contentType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                           || contentType == "application/vnd.ms-excel")
                            ? config.AnexoLimiteExcelMB
                            : null;

            var mb = limiteMb is > 0 ? limiteMb.Value
                   : config.AnexoTamanhoMaximoMB > 0 ? config.AnexoTamanhoMaximoMB
                   : 20;
            return mb * 1024L * 1024L;
        }

[HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Criar([FromBody] ProjetoCriarRequest request)
        {
            if (request.Tarefas.Count == 0)
                return BadRequest(new { erro = "O projeto deve ter ao menos uma tarefa." });

            try
            {
                var projeto = new Projeto
                {
                    Titulo = request.Titulo,
                    Descricao = request.Descricao,
                    ClienteId = request.ClienteId,
                    CadastradoPorColaboradorId = ObterColaboradorIdLogado(),
                    Tarefas = [.. request.Tarefas.Select(t => new ProjetoTarefa
                    {
                        Titulo = t.Titulo,
                        Descricao = t.Descricao,
                        PrioridadeId = t.PrioridadeId,
                        ColaboradorResponsavelId = t.ColaboradorResponsavelId,
                        DataHoraAtribuicao = t.DataHoraAtribuicao,
                        EtapaId = t.EtapaId,
                        SetorId = t.SetorId,
                        TempoExecucaoValor = t.TempoExecucaoValor,
                        TempoExecucaoUnidade = t.TempoExecucaoUnidade,
                        TempoTesteValor = t.TempoTesteValor,
                        TempoTesteUnidade = t.TempoTesteUnidade
                    })]
                };

                var id = await projeto.CriarAsync(_dbContext);
                return CreatedAtAction(nameof(ObterPorId), new { id }, new { id, mensagem = "Projeto criado com sucesso." });
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "criar o projeto");
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Inativar(int id)
        {
            try
            {
                var projeto = await Projeto.ObterPorIdAsync(_dbContext, id);
                if (projeto == null)
                    return NotFound(new { erro = "Projeto nao encontrado." });

                await projeto.InativarAsync(_dbContext);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "inativar o projeto");
            }
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Atualizar(int id, [FromBody] ProjetoAtualizarRequest request)
        {
            if (request.Tarefas.Count == 0)
                return BadRequest(new { erro = "O projeto deve ter ao menos uma tarefa." });

            try
            {
                var projeto = await Projeto.ObterPorIdAsync(_dbContext, id);
                if (projeto == null)
                    return NotFound(new { erro = "Projeto nao encontrado." });

                // Tarefas novas adicionadas nesta edicao (inclusive via mesclagem) ficam
                // atribuidas a quem esta editando; tarefas ja existentes preservam quem as lancou.
                var colaboradorIdLogado = ObterColaboradorIdLogado();

                projeto.Titulo = request.Titulo;
                projeto.Descricao = request.Descricao;
                projeto.ClienteId = request.ClienteId;
                projeto.AlteradoPorColaboradorId = ObterColaboradorIdLogado();
                projeto.DataAlteracao = DateTime.Now;
                projeto.Tarefas = [.. request.Tarefas.Select(t => new ProjetoTarefa
                {
                    Id = t.Id ?? 0,
                    Titulo = t.Titulo,
                    Descricao = t.Descricao,
                    PrioridadeId = t.PrioridadeId,
                    SetorId = t.SetorId,
                    CadastradoPorColaboradorId = colaboradorIdLogado,
                    TempoExecucaoValor = t.TempoExecucaoValor,
                    TempoExecucaoUnidade = t.TempoExecucaoUnidade,
                    TempoTesteValor = t.TempoTesteValor,
                    TempoTesteUnidade = t.TempoTesteUnidade
                })];

                await projeto.AtualizarAsync(_dbContext);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "atualizar o projeto");
            }
        }

        [HttpPut("{id}/reativar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Reativar(int id)
        {
            try
            {
                var projeto = await Projeto.ObterPorIdAsync(_dbContext, id);
                if (projeto == null)
                    return NotFound(new { erro = "Projeto nao encontrado." });

                await projeto.ReativarAsync(_dbContext);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "reativar o projeto");
            }
        }

        [HttpPut("{id}/desmarcar-conclusao")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DesmarcarConclusao(int id)
        {
            try
            {
                var projeto = await Projeto.ObterPorIdAsync(_dbContext, id);
                if (projeto == null)
                    return NotFound(new { erro = "Projeto nao encontrado." });

                await _projetosDAO.DesmarcarConclusaoProjetoAsync(_dbContext, id);

                var colaboradorLogado = ObterColaboradorIdLogado();
                await _projetosDAO.InserirHistoricoProjetoAsync(_dbContext, new ProjetoHistorico
                {
                    ProjetoId = id,
                    Tipo = 'R',
                    RealizadoPorColaboradorId = colaboradorLogado,
                    DataHoraAcao = DateTime.Now
                });

                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "desmarcar conclusão do projeto");
            }
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ObterTodos()
        {
            var projetos = await Projeto.ObterTodosAsync(_dbContext);
            if (projetos == null || !projetos.Any())
                return NoContent();

            return Ok(projetos.Select(MapearProjetoResponse));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObterPorId(int id)
        {
            var projeto = await Projeto.ObterPorIdAsync(_dbContext, id);
            if (projeto == null)
                return NotFound(new { erro = "Projeto nao encontrado." });

            return Ok(MapearProjetoResponse(projeto));
        }

        [HttpGet("{id}/documento")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObterDocumento(int id)
        {
            try
            {
                var doc = await _projetosDAO.ObterDocumentoAsync(_dbContext, id);
                if (doc == null)
                    return NotFound(new { erro = "Projeto não encontrado." });

                return Ok(doc);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter documento do projeto");
            }
        }

        [HttpPost("{id}/duplicar")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Duplicar(int id, [FromBody] ProjetoDuplicarRequest request)
        {
            if (request.ClienteIds == null || request.ClienteIds.Count == 0)
                return BadRequest(new { erro = "Selecione ao menos um cliente." });

            try
            {
                var original = await Projeto.ObterPorIdAsync(_dbContext, id);
                if (original == null)
                    return NotFound(new { erro = "Projeto nao encontrado." });

                var colaboradorId = ObterColaboradorIdLogado();
                var idsGerados = new List<int>();

                foreach (var clienteId in request.ClienteIds)
                {
                    var tarefasOriginais = original.Tarefas.ToList();
                    var copia = new Projeto
                    {
                        Titulo = original.Titulo,
                        Descricao = original.Descricao,
                        ClienteId = clienteId,
                        CadastradoPorColaboradorId = colaboradorId,
                        Tarefas = [.. tarefasOriginais.Select(t => new ProjetoTarefa
                        {
                            Titulo = t.Titulo,
                            Descricao = t.Descricao,
                            PrioridadeId = t.PrioridadeId,
                            SetorId = t.SetorId,
                            ColaboradorResponsavelId = null,
                            DataHoraAtribuicao = null,
                            EtapaId = null,
                            DataHoraInicio = null
                        })]
                    };

                    var novoId = await copia.CriarAsync(_dbContext);

                    foreach (var (tarefaOriginal, tarefaCopia) in tarefasOriginais.Zip(copia.Tarefas))
                        await _projetosDAO.CopiarAnexosTarefaAsync(_dbContext, tarefaOriginal.Id, tarefaCopia.Id);

                    idsGerados.Add(novoId);
                }

                return Ok(new { ids = idsGerados, mensagem = $"{idsGerados.Count} projeto(s) duplicado(s) com sucesso." });
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "duplicar o projeto");
            }
        }

        [HttpGet("kanban")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObterKanban(
            [FromQuery] int[] colaboradorIds,
            [FromQuery] int[] clienteIds)
        {
            try
            {
                var ehAdmClaim = User.FindFirstValue("ehAdministrador");
                var ehAdministrador = string.Equals(ehAdmClaim, "true", StringComparison.OrdinalIgnoreCase);

                var tarefas = (await _projetosDAO.ObterTarefasKanbanAsync(
                    _dbContext,
                    colaboradorIds: colaboradorIds ?? [],
                    clienteIds: clienteIds ?? [],
                    incluirAtendimento: true)).ToList();

                // ETP-21: sai da mesma conta da Comissão, para o quadro e o relatório nunca divergirem.
                var eventos = await _projetosDAO.ObterEventosDasPassagensAsync(_dbContext, tarefas.Select(t => t.Id));
                foreach (var tarefa in tarefas)
                {
                    var elaborou = MontagemDeItens.QuemElaborou(eventos[tarefa.Id]);
                    tarefa.ElaboradoPorId = elaborou?.ColaboradorId;
                    tarefa.ElaboradoPorNome = elaborou?.Nome;
                }

                return Ok(tarefas);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter tarefas do kanban");
            }
        }

        [HttpPut("tarefas/{id}/etapa")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> MoverEtapa(int id, [FromBody] TarefaMoverEtapaRequest request)
        {
            try
            {
                var ehAdmClaim = User.FindFirstValue("ehAdministrador");
                var ehAdministrador = string.Equals(ehAdmClaim, "true", StringComparison.OrdinalIgnoreCase);
                var quem = new QuemPede(ObterColaboradorIdLogado(), ehAdministrador);

                var (recusa, projetoAConferir, agora) = await MoverEmTransacaoAsync(id, request, quem);
                if (recusa != null)
                    return RespostaDaRecusa(recusa);

                // ETP-13: depois da transação, que já soltou a tarefa. Dentro dela, duas tarefas do mesmo projeto
                // movidas ao mesmo tempo poderiam travar uma à outra (design do M03, D6).
                if (projetoAConferir is { } projetoId)
                {
                    var projetoConcluido = await _projetosDAO.AtualizarStatusConclusaoProjetoAsync(_dbContext, id);
                    if (projetoConcluido)
                    {
                        await _projetosDAO.InserirHistoricoProjetoAsync(_dbContext, new ProjetoHistorico
                        {
                            ProjetoId = projetoId,
                            Tipo = 'C',
                            RealizadoPorColaboradorId = quem.ColaboradorId,
                            DataHoraAcao = agora
                        });
                    }
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "mover tarefa de etapa");
            }
        }

        /// <summary>
        /// Lê a tarefa com trava, confere o pedido (RegrasDeMover: ETP-03, ETP-04, ETP-07 e ETP-15) e grava a
        /// tarefa e o histórico (ETP-05), tudo numa transação (ADR 0003, item 5). Na recusa ou no erro, sair sem o
        /// Commit desfaz a transação. Devolve a recusa, ou o projeto cuja conclusão precisa ser conferida (null se a
        /// etapa não mudou) e a hora gravada.
        /// </summary>
        private async Task<(Recusa? Recusa, int? ProjetoAConferir, DateTime Agora)> MoverEmTransacaoAsync(
            int id, TarefaMoverEtapaRequest request, QuemPede quem)
        {
            await using var con = await _dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            var tarefa = await _projetosDAO.ObterTarefaComTravaAsync(con, transaction, id);
            // Depois da trava: quem esperou a vez grava uma hora posterior à do pedido anterior.
            var agora = DateTime.Now;

            var pedido = new PedidoDeMover(
                request.EtapaId,
                request.EtapaId is { } etapaId && await _projetosDAO.EhEtapaTesteAsync(con, transaction, etapaId),
                request.ColaboradorResponsavelId,
                request.ColaboradorResponsavelId is { } escolhidoId
                    ? await _projetosDAO.ObterColaboradorEscolhidoAsync(con, transaction, escolhidoId)
                    : null);

            var decisao = RegrasDeMover.Mover(
                tarefa == null ? null : new TarefaAtual(tarefa.EtapaId, tarefa.ColaboradorResponsavelId, tarefa.DataHoraInicio.HasValue),
                pedido, quem);
            if (decisao.Recusa != null || tarefa == null)
                return (decisao.Recusa, null, agora);

            await _projetosDAO.AtualizarEtapaTarefaAsync(con, transaction, id, request.EtapaId, decisao.ResponsavelId,
                decisao.ResponsavelId.HasValue ? agora : null);

            await GravarEventosAsync(con, transaction, id, decisao.Eventos, agora, quem);

            await transaction.CommitAsync();
            return (null, decisao.EtapaMudou ? tarefa.ProjetoId : null, agora);
        }

        /// <summary>Grava no histórico da tarefa os eventos que as regras decidiram, na ordem, com a mesma hora.</summary>
        private async Task GravarEventosAsync(SqlConnection con, SqlTransaction transaction, int tarefaId,
            IReadOnlyList<EventoDeMover> eventos, DateTime agora, QuemPede quem)
        {
            foreach (var evento in eventos)
            {
                await _projetosDAO.InserirHistoricoAsync(con, transaction, new ProjetoTarefaHistorico
                {
                    TarefaId = tarefaId,
                    Tipo = evento.Tipo,
                    ColaboradorId = evento.ColaboradorId,
                    EtapaId = evento.EtapaId,
                    Observacao = evento.Observacao,
                    DataHoraAcao = agora,
                    RealizadoPorColaboradorId = quem.ColaboradorId
                });
            }
        }

        /// <summary>Código HTTP de cada recusa das regras (ADR 0003, item 4), com a mensagem em `erro`.</summary>
        private ObjectResult RespostaDaRecusa(Recusa recusa) =>
            StatusCode(recusa.Motivo switch
            {
                MotivoDaRecusa.NaoEncontrada => StatusCodes.Status404NotFound,
                MotivoDaRecusa.SemPermissao => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status400BadRequest
            }, new { erro = recusa.Mensagem });

        [HttpPut("tarefas/{id}/colaborador")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> TrocarColaborador(int id, [FromBody] TarefaTrocarColaboradorRequest request)
        {
            try
            {
                var ehAdmClaim = User.FindFirstValue("ehAdministrador");
                var ehAdministrador = string.Equals(ehAdmClaim, "true", StringComparison.OrdinalIgnoreCase);
                var quem = new QuemPede(ObterColaboradorIdLogado(), ehAdministrador);

                var recusa = await TrocarEmTransacaoAsync(id, request.ColaboradorResponsavelId, quem);
                if (recusa != null)
                    return RespostaDaRecusa(recusa);

                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "trocar responsável");
            }
        }

        /// <summary>
        /// Lê a tarefa com trava, confere a troca (RegrasDeMover: ETP-03, ETP-04 e ETP-07) e grava a tarefa e o
        /// histórico (ETP-17), tudo numa transação, como em MoverEmTransacaoAsync (ADR 0003, item 5). Devolve a
        /// recusa, ou null quando a troca foi aceita (mesmo sem nada a gravar).
        /// </summary>
        private async Task<Recusa?> TrocarEmTransacaoAsync(int id, int? responsavelId, QuemPede quem)
        {
            await using var con = await _dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            var tarefa = await _projetosDAO.ObterTarefaComTravaAsync(con, transaction, id);
            // Depois da trava: quem esperou a vez grava uma hora posterior à do pedido anterior.
            var agora = DateTime.Now;

            var pedido = new PedidoDeTrocar(
                tarefa?.EtapaId is { } etapaId && await _projetosDAO.EhEtapaTesteAsync(con, transaction, etapaId),
                responsavelId,
                responsavelId is { } escolhidoId
                    ? await _projetosDAO.ObterColaboradorEscolhidoAsync(con, transaction, escolhidoId)
                    : null);

            var decisao = RegrasDeMover.Trocar(
                tarefa == null ? null : new TarefaAtual(tarefa.EtapaId, tarefa.ColaboradorResponsavelId, tarefa.DataHoraInicio.HasValue),
                pedido, quem);
            // Sem eventos, o responsável já é o escolhido: nada a gravar.
            if (decisao.Recusa != null || decisao.Eventos.Count == 0)
                return decisao.Recusa;

            await _projetosDAO.AtualizarColaboradorTarefaAsync(con, transaction, id, responsavelId,
                responsavelId.HasValue ? agora : null);
            await GravarEventosAsync(con, transaction, id, decisao.Eventos, agora, quem);

            await transaction.CommitAsync();
            return null;
        }

        [HttpPost("tarefas/{id}/iniciar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> IniciarTarefa(int id)
        {
            try
            {
                var estadoAtual = await _projetosDAO.ObterEstadoAtualTarefaAsync(_dbContext, id);
                if (estadoAtual == null)
                    return NotFound(new { erro = "Tarefa não encontrada." });

                if (!estadoAtual.EtapaId.HasValue)
                    return BadRequest(new { erro = "Não é possível iniciar uma tarefa que está em Atendimento." });

                if (!estadoAtual.ColaboradorResponsavelId.HasValue)
                    return BadRequest(new { erro = "Não é possível iniciar uma tarefa sem responsável." });

                if (estadoAtual.DataHoraInicio.HasValue)
                    return BadRequest(new { erro = "Esta tarefa já foi iniciada." });

                var ehAdmClaim = User.FindFirstValue("ehAdministrador");
                var ehAdministrador = string.Equals(ehAdmClaim, "true", StringComparison.OrdinalIgnoreCase);
                var colaboradorLogado = ObterColaboradorIdLogado();

                if (!ehAdministrador && estadoAtual.ColaboradorResponsavelId.Value != colaboradorLogado)
                    return StatusCode(StatusCodes.Status403Forbidden,
                        new { erro = "Apenas o responsável ou um administrador pode iniciar esta tarefa." });

                var iniciado = await _projetosDAO.IniciarTarefaAsync(_dbContext, id, DateTime.Now);
                if (!iniciado)
                    return BadRequest(new { erro = "Não foi possível iniciar a tarefa. Ela pode já ter sido iniciada." });

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "iniciar tarefa");
            }
        }

        [HttpPost("tarefas/{id}/pausar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PausarTarefa(int id, [FromBody] TarefaPausarRequest? request)
        {
            try
            {
                var estadoAtual = await _projetosDAO.ObterEstadoAtualTarefaAsync(_dbContext, id);
                if (estadoAtual == null)
                    return NotFound(new { erro = "Tarefa não encontrada." });

                if (!estadoAtual.DataHoraInicio.HasValue)
                    return BadRequest(new { erro = "Esta tarefa não está em andamento." });

                var ehAdmClaim = User.FindFirstValue("ehAdministrador");
                var ehAdministrador = string.Equals(ehAdmClaim, "true", StringComparison.OrdinalIgnoreCase);
                var colaboradorLogado = ObterColaboradorIdLogado();

                if (!ehAdministrador && estadoAtual.ColaboradorResponsavelId.GetValueOrDefault() != colaboradorLogado)
                    return StatusCode(StatusCodes.Status403Forbidden,
                        new { erro = "Apenas o responsável ou um administrador pode pausar esta tarefa." });

                var pausado = await _projetosDAO.PausarTarefaAsync(_dbContext, id, DateTime.Now, request?.Observacao);
                if (!pausado)
                    return BadRequest(new { erro = "Não foi possível pausar a tarefa. Ela pode não estar em andamento." });

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "pausar tarefa");
            }
        }

        [HttpGet("tarefas/minha-atual")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObterMinhaTarefaEmAndamento([FromServices] PausaAutomaticaProcessor pausaAutomatica)
        {
            try
            {
                var colaboradorLogado = ObterColaboradorIdLogado();
                var tarefa = await _projetosDAO.ObterTarefaEmAndamentoDetalhadaAsync(_dbContext, colaboradorLogado);
                if (tarefa != null)
                {
                    var (hora, motivo) = await pausaAutomatica.ObterLimiteAsync(tarefa.DataHoraInicio, tarefa.SessaoExpiraEm);
                    tarefa.PausaAutomaticaEm = hora;
                    tarefa.PausaAutomaticaMotivo = motivo == MotivoDoLimite.FimDoExpediente ? "expediente" : "sessao";
                }
                return Ok(tarefa);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter tarefa em andamento");
            }
        }

        [HttpGet("historico-relatorio")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObterRelatorioHistoricoProjeto(
            [FromQuery] string? tipo,
            [FromQuery] int? projetoId,
            [FromQuery] int? clienteId,
            [FromQuery] int? colaboradorId,
            [FromQuery] DateTime? dataInicio,
            [FromQuery] DateTime? dataFim)
        {
            try
            {
                char? tipoChar = null;
                if (!string.IsNullOrEmpty(tipo) && tipo.Length == 1)
                    tipoChar = tipo[0];

                var resultado = await _projetosDAO.ObterRelatorioHistoricoProjetoAsync(
                    _dbContext,
                    tipoChar,
                    projetoId,
                    clienteId,
                    colaboradorId,
                    dataInicio,
                    dataFim);

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter relatório de histórico de projetos");
            }
        }

        [HttpGet("{id}/historico")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObterHistoricoProjeto(int id)
        {
            try
            {
                var historico = await _projetosDAO.ObterHistoricoProjetoAsync(_dbContext, id);
                return Ok(historico);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter histórico do projeto");
            }
        }

        [HttpGet("tarefas/{id}/historico")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObterHistoricoTarefa(int id)
        {
            try
            {
                var historico = await _projetosDAO.ObterHistoricoTarefaAsync(_dbContext, id);
                return Ok(historico);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter histórico da tarefa");
            }
        }

        [HttpGet("tarefas/relatorio-historico")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObterRelatorioHistorico(
            [FromQuery] string? tipo,
            [FromQuery] int? colaboradorId,
            [FromQuery] int? projetoId,
            [FromQuery] int? clienteId,
            [FromQuery] int? etapaId,
            [FromQuery] DateTime? dataInicio,
            [FromQuery] DateTime? dataFim,
            [FromQuery] bool ultimaOcorrencia = false,
            [FromQuery] bool historicoCompleto = false)
        {
            try
            {
                char? tipoChar = null;
                if (!string.IsNullOrEmpty(tipo) && tipo.Length == 1)
                    tipoChar = tipo[0];

                var (registros, totalTarefas) = await _projetosDAO.ObterRelatorioHistoricoAsync(
                    _dbContext,
                    tipoChar,
                    colaboradorId,
                    projetoId,
                    clienteId,
                    etapaId,
                    dataInicio,
                    dataFim,
                    ultimaOcorrencia,
                    historicoCompleto);

                // M03-04: a visão Agrupada. Só com o histórico completo a tarefa vem inteira para ser montada.
                List<ItemDoRelatorioResponse> itens = [];
                if (historicoCompleto && !ultimaOcorrencia)
                {
                    var etapas = await Etapa.ObterTodosAsync(_dbContext);
                    var configuracao = await ConfiguracaoSistema.ObterAsync(_dbContext);
                    itens = ItensDosHistoricos.DasTarefas(registros, etapas, configuracao.MostraNomeFantasia);
                }

                return Ok(new { registros, totalTarefas, itens });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter relatório de histórico");
            }
        }

        [HttpPost("tarefas/{id}/anexos")]
        [RequestSizeLimit(500 * 1024 * 1024)] // teto absoluto de 500 MB; limite real vem da configuração
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UploadAnexo(int id, IFormFile arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
                return BadRequest(new { erro = "Nenhum arquivo enviado." });

            var extensao = Path.GetExtension(arquivo.FileName ?? string.Empty).ToLowerInvariant();
            var ehArquivoTexto = _extensoesTextoPermitidas.TryGetValue(extensao, out var contentTypeTexto);
            var contentType = ehArquivoTexto ? contentTypeTexto! : arquivo.ContentType.ToLower();

            if (!ehArquivoTexto && !_tiposArquivoPermitidos.Contains(contentType))
                return BadRequest(new { erro = "Tipo de arquivo não permitido. São aceitos: JPEG, PNG, GIF, WebP, PDF, Excel (XLS/XLSX), XML, OFX, REM e RET." });

            try
            {
                var config = await ConfiguracaoSistema.ObterAsync(_dbContext);
                var tamanhoMaximo = ObterLimiteTamanhoBytes(config, contentType, ehArquivoTexto);

                if (arquivo.Length > tamanhoMaximo)
                    return BadRequest(new { erro = $"O arquivo excede o tamanho máximo de {tamanhoMaximo / (1024 * 1024)} MB para este tipo." });

                // Carrega em memória para validar magic bytes antes de gravar em disco
                using var memStream = new MemoryStream();
                await arquivo.CopyToAsync(memStream);
                memStream.Position = 0;

                var cabecalho = new byte[Math.Min(12, (int)memStream.Length)];
                _ = await memStream.ReadAsync(cabecalho);

                if (ehArquivoTexto ? !ValidarConteudoTexto(memStream.ToArray()) : !ValidarMagicBytes(cabecalho, contentType))
                    return BadRequest(new { erro = "O conteúdo do arquivo não corresponde ao tipo declarado." });

                var existe = await _projetosDAO.TarefaExisteAsync(_dbContext, id);
                if (!existe)
                    return NotFound(new { erro = "Tarefa não encontrada." });

                memStream.Position = 0;
                var anexo = new ProjetoTarefaAnexo
                {
                    TarefaId = id,
                    NomeOriginal = arquivo.FileName,
                    ContentType = contentType,
                    Tamanho = arquivo.Length,
                    DataUpload = DateTime.Now,
                    EnviadoPorColaboradorId = ObterColaboradorIdLogado(),
                    Conteudo = memStream.ToArray()
                };

                var novoId = await _projetosDAO.InserirAnexoAsync(_dbContext, anexo);
                anexo.Id = novoId;

                return StatusCode(StatusCodes.Status201Created, new
                {
                    id = novoId,
                    tarefaId = id,
                    nomeOriginal = anexo.NomeOriginal,
                    contentType = anexo.ContentType,
                    tamanho = anexo.Tamanho,
                    dataUpload = anexo.DataUpload
                });
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "fazer upload do anexo");
            }
        }

        [HttpGet("tarefas/{id}/anexos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObterAnexos(int id)
        {
            try
            {
                var existe = await _projetosDAO.TarefaExisteAsync(_dbContext, id);
                if (!existe)
                    return NotFound(new { erro = "Tarefa não encontrada." });

                var anexos = await _projetosDAO.ObterAnexosTarefaAsync(_dbContext, id);
                return Ok(anexos.Select(a => new
                {
                    id = a.Id,
                    tarefaId = a.TarefaId,
                    nomeOriginal = a.NomeOriginal,
                    contentType = a.ContentType,
                    tamanho = a.Tamanho,
                    dataUpload = a.DataUpload
                }));
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter anexos");
            }
        }

        [HttpGet("tarefas/anexos/{anexoId}/arquivo")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObterArquivoAnexo(int anexoId)
        {
            try
            {
                var anexo = await _projetosDAO.ObterAnexoPorIdAsync(_dbContext, anexoId);
                if (anexo == null)
                    return NotFound(new { erro = "Anexo não encontrado." });

                var ehAdmin = string.Equals(User.FindFirstValue("ehAdministrador"), "true", StringComparison.OrdinalIgnoreCase);
                if (!ehAdmin)
                {
                    var colaboradorId = ObterColaboradorIdLogado();
                    var temAcesso = await _projetosDAO.AnexoAcessivelParaColaboradorAsync(_dbContext, anexoId, colaboradorId);
                    if (!temAcesso)
                        return Forbid();
                }

                var bytes = await _projetosDAO.ObterConteudoAnexoAsync(_dbContext, anexoId);
                if (bytes == null)
                    return NotFound(new { erro = "Arquivo não encontrado." });

                return File(bytes, anexo.ContentType, anexo.NomeOriginal);
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "obter arquivo");
            }
        }

        [HttpDelete("tarefas/anexos/{anexoId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeletarAnexo(int anexoId)
        {
            try
            {
                var anexo = await _projetosDAO.ObterAnexoPorIdAsync(_dbContext, anexoId);
                if (anexo == null)
                    return NotFound(new { erro = "Anexo não encontrado." });

                var ehAdmin = string.Equals(User.FindFirstValue("ehAdministrador"), "true", StringComparison.OrdinalIgnoreCase);
                if (!ehAdmin)
                {
                    var colaboradorId = ObterColaboradorIdLogado();
                    var temAcesso = await _projetosDAO.AnexoAcessivelParaColaboradorAsync(_dbContext, anexoId, colaboradorId);
                    if (!temAcesso)
                        return Forbid();
                }

                var deletado = await _projetosDAO.DeletarAnexoAsync(_dbContext, anexoId);
                if (!deletado)
                    return NotFound(new { erro = "Anexo não encontrado." });

                return NoContent();
            }
            catch (Exception ex)
            {
                return RespostaDeErro.Inesperado(this, logger, ex, "deletar anexo");
            }
        }

        private int ObterColaboradorIdLogado()
        {
            var claim = User.FindFirstValue("colaboradorId");
            if (!int.TryParse(claim, out var colaboradorId) || colaboradorId <= 0)
                throw new ValidationException("Token invalido para identificar colaborador.");

            return colaboradorId;
        }

        private static ProjetoResponse MapearProjetoResponse(Projeto projeto)
        {
            return new ProjetoResponse
            {
                Id = projeto.Id,
                Titulo = projeto.Titulo,
                Descricao = projeto.Descricao,
                ClienteId = projeto.ClienteId,
                CadastradoPorColaboradorId = projeto.CadastradoPorColaboradorId,
                DataCadastro = projeto.DataCadastro,
                AlteradoPorColaboradorId = projeto.AlteradoPorColaboradorId,
                DataAlteracao = projeto.DataAlteracao,
                Ativo = projeto.Ativo,
                Concluido = projeto.Concluido,
                Tarefas = [.. projeto.Tarefas.Select(t => new ProjetoTarefaResponse
                {
                    Id = t.Id,
                    ProjetoId = t.ProjetoId,
                    Titulo = t.Titulo,
                    Descricao = t.Descricao,
                    PrioridadeId = t.PrioridadeId,
                    SetorId = t.SetorId,
                    ColaboradorResponsavelId = t.ColaboradorResponsavelId,
                    DataHoraAtribuicao = t.DataHoraAtribuicao,
                    EtapaId = t.EtapaId,
                    QuantidadeAnexos = t.QuantidadeAnexos,
                    TempoExecucaoValor = t.TempoExecucaoValor,
                    TempoExecucaoUnidade = t.TempoExecucaoUnidade,
                    TempoTesteValor = t.TempoTesteValor,
                    TempoTesteUnidade = t.TempoTesteUnidade,
                    StatusAtual = t.StatusAtual,
                    ElaboracaoJaIniciada = t.ElaboracaoJaIniciada,
                    EhEtapaElaboracao = t.EhEtapaElaboracao
                })]
            };
        }
    }
}
