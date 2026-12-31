using API.DTOs.Projetos;
using API.Models;
using API.Regras;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

namespace API.DB.DAOs
{
    public class ProjetosDAO
    {
        public async Task<int> CriarAsync(DBContext dbContext, Projeto projeto)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            try
            {
                await using var cmd = con.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = @"
                    INSERT INTO Projeto
                    (Titulo, Descricao, ClienteId, CadastradoPorColaboradorId, DataCadastro, Ativo, Concluido)
                    VALUES
                    (@Titulo, @Descricao, @ClienteId, @CadastradoPorColaboradorId, @DataCadastro, @Ativo, 0);
                    SELECT CAST(SCOPE_IDENTITY() AS int);
                ";

                cmd.Parameters.AddWithValue("@Titulo", projeto.Titulo);
                cmd.Parameters.AddWithValue("@Descricao", (object?)projeto.Descricao ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ClienteId", projeto.ClienteId);
                cmd.Parameters.AddWithValue("@CadastradoPorColaboradorId", projeto.CadastradoPorColaboradorId);
                cmd.Parameters.AddWithValue("@DataCadastro", projeto.DataCadastro);
                cmd.Parameters.AddWithValue("@Ativo", projeto.Ativo);

                var result = await cmd.ExecuteScalarAsync();
                projeto.Id = Convert.ToInt32(result);

                await InserirTarefasAsync(con, transaction, projeto.Id, projeto.Tarefas, projeto.CadastradoPorColaboradorId);
                await transaction.CommitAsync();

                return projeto.Id;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> InativarAsync(DBContext dbContext, int id)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Projeto SET Ativo = 0 WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", id);

            var linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task<bool> AtualizarAsync(DBContext dbContext, Projeto projeto)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            try
            {
                await using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                        UPDATE Projeto SET
                            Titulo = @Titulo,
                            Descricao = @Descricao,
                            ClienteId = @ClienteId,
                            AlteradoPorColaboradorId = @AlteradoPorColaboradorId,
                            DataAlteracao = @DataAlteracao
                        WHERE Id = @Id;
                    ";

                    cmd.Parameters.AddWithValue("@Id", projeto.Id);
                    cmd.Parameters.AddWithValue("@Titulo", projeto.Titulo);
                    cmd.Parameters.AddWithValue("@Descricao", (object?)projeto.Descricao ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ClienteId", projeto.ClienteId);
                    cmd.Parameters.AddWithValue("@AlteradoPorColaboradorId", (object?)projeto.AlteradoPorColaboradorId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DataAlteracao", (object?)projeto.DataAlteracao ?? DBNull.Value);

                    var linhasProjeto = await cmd.ExecuteNonQueryAsync();
                    if (linhasProjeto == 0)
                    {
                        await transaction.RollbackAsync();
                        return false;
                    }
                }

                // Obtém IDs das tarefas existentes no banco
                var existingIds = new List<int>();
                await using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = "SELECT Id FROM ProjetoTarefa WHERE ProjetoId = @ProjetoId";
                    cmd.Parameters.AddWithValue("@ProjetoId", projeto.Id);
                    await using var dr = await cmd.ExecuteReaderAsync();
                    while (await dr.ReadAsync())
                        existingIds.Add(Convert.ToInt32(dr["Id"]));
                }

                var requestedIds = projeto.Tarefas
                    .Where(t => t.Id > 0)
                    .Select(t => t.Id)
                    .ToHashSet();

                // Remove tarefas que foram excluídas do formulário.
                //
                // O histórico (ProjetoTarefaHistorico) tem FK sem cascata: sem apagá-lo antes, o
                // DELETE falhava e a tela mostrava só "Erro ao atualizar o projeto". Tarefa que já
                // chegou na etapa final é base do Relatório de Comissão e não pode ser apagada; as
                // demais vão junto com o histórico delas, que sozinho não diz mais nada.
                var toDeleteIds = existingIds.Except(requestedIds).ToList();
                if (toDeleteIds.Count > 0)
                {
                    var idsSql = string.Join(",", toDeleteIds);
                    var concluidas = new List<string>();

                    await using (var checagem = con.CreateCommand())
                    {
                        checagem.Transaction = transaction;
                        checagem.CommandText = $@"
                            SELECT t.Titulo
                            FROM ProjetoTarefa t
                            WHERE t.Id IN ({idsSql})
                              AND EXISTS (
                                  SELECT 1
                                  FROM ProjetoTarefaHistorico h
                                  INNER JOIN Etapa e ON e.Id = h.EtapaId AND e.EhEtapaFinal = 1
                                  WHERE h.TarefaId = t.Id AND h.Tipo = 'E'
                              );
                        ";
                        await using var dr = await checagem.ExecuteReaderAsync();
                        while (await dr.ReadAsync())
                            concluidas.Add(dr["Titulo"]?.ToString() ?? string.Empty);
                    }

                    if (concluidas.Count > 0)
                    {
                        throw new ValidationException(
                            "Não é possível excluir uma tarefa que já chegou na etapa final, porque ela entra no Relatório de Comissão: "
                            + string.Join(", ", concluidas) + ".");
                    }

                    await using (var deleteHistorico = con.CreateCommand())
                    {
                        deleteHistorico.Transaction = transaction;
                        deleteHistorico.CommandText = $"DELETE FROM ProjetoTarefaHistorico WHERE TarefaId IN ({idsSql})";
                        await deleteHistorico.ExecuteNonQueryAsync();
                    }

                    await using (var deleteCmd = con.CreateCommand())
                    {
                        deleteCmd.Transaction = transaction;
                        deleteCmd.CommandText = $"DELETE FROM ProjetoTarefa WHERE Id IN ({idsSql})";
                        await deleteCmd.ExecuteNonQueryAsync();
                    }
                }

                // Atualiza apenas Titulo/Descricao/PrioridadeId das tarefas existentes (preserva estado do Kanban)
                foreach (var tarefa in projeto.Tarefas.Where(t => t.Id > 0))
                {
                    await using var updateCmd = con.CreateCommand();
                    updateCmd.Transaction = transaction;
                    updateCmd.CommandText = @"
                        UPDATE ProjetoTarefa SET
                            Titulo = @Titulo,
                            Descricao = @Descricao,
                            PrioridadeId = @PrioridadeId,
                            SetorId = @SetorId,
                            TempoExecucaoValor = @TempoExecucaoValor,
                            TempoExecucaoUnidade = @TempoExecucaoUnidade,
                            TempoTesteValor = @TempoTesteValor,
                            TempoTesteUnidade = @TempoTesteUnidade
                        WHERE Id = @Id AND ProjetoId = @ProjetoId;
                    ";
                    updateCmd.Parameters.AddWithValue("@Id", tarefa.Id);
                    updateCmd.Parameters.AddWithValue("@ProjetoId", projeto.Id);
                    updateCmd.Parameters.AddWithValue("@Titulo", tarefa.Titulo);
                    updateCmd.Parameters.AddWithValue("@Descricao", (object?)tarefa.Descricao ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@PrioridadeId", tarefa.PrioridadeId);
                    updateCmd.Parameters.AddWithValue("@SetorId", (object?)tarefa.SetorId ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@TempoExecucaoValor", (object?)tarefa.TempoExecucaoValor ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@TempoExecucaoUnidade", (object?)tarefa.TempoExecucaoUnidade ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@TempoTesteValor", (object?)tarefa.TempoTesteValor ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@TempoTesteUnidade", (object?)tarefa.TempoTesteUnidade ?? DBNull.Value);
                    await updateCmd.ExecuteNonQueryAsync();
                }

                // Insere novas tarefas (sem Id) — o controller preenche CadastradoPorColaboradorId
                // com o usuario logado; o padrao aqui e apenas um fallback defensivo.
                var newTarefas = projeto.Tarefas.Where(t => t.Id <= 0).ToList();
                await InserirTarefasAsync(con, transaction, projeto.Id, newTarefas, projeto.CadastradoPorColaboradorId);

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> ReativarAsync(DBContext dbContext, int id)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Projeto SET Ativo = 1 WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", id);

            var linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task<IEnumerable<Projeto>> ObterTodosAsync(DBContext dbContext)
        {
            var lista = new List<Projeto>();

            await using var con = await dbContext.GetConnectionAsync();
            await using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT Id, Titulo, Descricao, ClienteId, CadastradoPorColaboradorId, DataCadastro, AlteradoPorColaboradorId, DataAlteracao, Ativo, Concluido
                    FROM Projeto
                    ORDER BY DataCadastro DESC, Id DESC;
                ";

                await using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    lista.Add(new Projeto
                    {
                        Id = Convert.ToInt32(dr["Id"]),
                        Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                        Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                        ClienteId = Convert.ToInt32(dr["ClienteId"]),
                        CadastradoPorColaboradorId = Convert.ToInt32(dr["CadastradoPorColaboradorId"]),
                        DataCadastro = Convert.ToDateTime(dr["DataCadastro"]),
                        AlteradoPorColaboradorId = dr["AlteradoPorColaboradorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["AlteradoPorColaboradorId"]),
                        DataAlteracao = dr["DataAlteracao"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(dr["DataAlteracao"]),
                        Ativo = Convert.ToBoolean(dr["Ativo"]),
                        Concluido = Convert.ToBoolean(dr["Concluido"])
                    });
                }
            }

            // Carrega as tarefas de TODOS os projetos em uma unica consulta e agrupa
            // em memoria, em vez de disparar uma consulta por projeto (N+1). Isso
            // reduz drasticamente o tempo do endpoint de listagem para clientes com
            // muitos projetos/lancamentos. O resultado e identico ao anterior.
            var tarefasPorProjeto = await ObterTarefasAgrupadasPorProjetoAsync(con);
            foreach (var projeto in lista)
                projeto.Tarefas = tarefasPorProjeto.TryGetValue(projeto.Id, out var tarefas)
                    ? tarefas
                    : new List<ProjetoTarefa>();

            return lista;
        }

        public async Task<Projeto?> ObterPorIdAsync(DBContext dbContext, int id)
        {
            Projeto? projeto = null;

            await using var con = await dbContext.GetConnectionAsync();
            await using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT Id, Titulo, Descricao, ClienteId, CadastradoPorColaboradorId, DataCadastro, AlteradoPorColaboradorId, DataAlteracao, Ativo, Concluido
                    FROM Projeto
                    WHERE Id = @Id;
                ";
                cmd.Parameters.AddWithValue("@Id", id);

                await using var dr = await cmd.ExecuteReaderAsync();
                if (await dr.ReadAsync())
                {
                    projeto = new Projeto
                    {
                        Id = Convert.ToInt32(dr["Id"]),
                        Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                        Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                        ClienteId = Convert.ToInt32(dr["ClienteId"]),
                        CadastradoPorColaboradorId = Convert.ToInt32(dr["CadastradoPorColaboradorId"]),
                        DataCadastro = Convert.ToDateTime(dr["DataCadastro"]),
                        AlteradoPorColaboradorId = dr["AlteradoPorColaboradorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["AlteradoPorColaboradorId"]),
                        DataAlteracao = dr["DataAlteracao"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(dr["DataAlteracao"]),
                        Ativo = Convert.ToBoolean(dr["Ativo"]),
                        Concluido = Convert.ToBoolean(dr["Concluido"])
                    };
                }
            }

            if (projeto != null)
                projeto.Tarefas = (await ObterTarefasPorProjetoIdAsync(con, projeto.Id)).ToList();

            return projeto;
        }

        /// <summary>
        /// Lê a tarefa travando a linha até o fim da transação (UPDLOCK), para conferir e gravar sobre o mesmo
        /// estado: um segundo pedido na mesma tarefa espera aqui e lê o que o primeiro gravou (ADR 0003, item 5).
        /// </summary>
        public async Task<ProjetoTarefa?> ObterTarefaComTravaAsync(SqlConnection con, SqlTransaction transaction, int tarefaId)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                SELECT Id, ProjetoId, EtapaId, ColaboradorResponsavelId, DataHoraInicio
                FROM ProjetoTarefa WITH (UPDLOCK, ROWLOCK)
                WHERE Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", tarefaId);

            await using var dr = await cmd.ExecuteReaderAsync();
            if (!await dr.ReadAsync()) return null;

            return new ProjetoTarefa
            {
                Id = Convert.ToInt32(dr["Id"]),
                ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                EtapaId = dr["EtapaId"] == DBNull.Value ? null : Convert.ToInt32(dr["EtapaId"]),
                ColaboradorResponsavelId = dr["ColaboradorResponsavelId"] == DBNull.Value ? null : Convert.ToInt32(dr["ColaboradorResponsavelId"]),
                DataHoraInicio = dr["DataHoraInicio"] == DBNull.Value ? null : Convert.ToDateTime(dr["DataHoraInicio"]),
            };
        }

        /// <summary>A etapa tem a flag "Etapa de Teste" (ETP-02); false se ela não existe.</summary>
        public async Task<bool> EhEtapaTesteAsync(SqlConnection con, SqlTransaction transaction, int etapaId)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "SELECT EhEtapaTeste FROM Etapa WHERE Id = @Id;";
            cmd.Parameters.AddWithValue("@Id", etapaId);
            return await cmd.ExecuteScalarAsync() is true;
        }

        /// <summary>Situação e setor do colaborador escolhido como responsável (ETP-07); null se ele não existe.</summary>
        public async Task<ColaboradorEscolhido?> ObterColaboradorEscolhidoAsync(SqlConnection con, SqlTransaction transaction, int colaboradorId)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                SELECT col.Ativo, COALESCE(s.EhSetorTeste, 0) AS EhSetorTeste
                FROM Colaborador col
                LEFT JOIN Setor s ON col.SetorId = s.Id
                WHERE col.Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", colaboradorId);

            await using var dr = await cmd.ExecuteReaderAsync();
            if (!await dr.ReadAsync()) return null;

            return new ColaboradorEscolhido(Convert.ToBoolean(dr["Ativo"]), Convert.ToBoolean(dr["EhSetorTeste"]));
        }

        /// <summary>Grava a etapa e o responsável e fecha o cronômetro, na transação de quem conferiu o pedido.</summary>
        public async Task AtualizarEtapaTarefaAsync(
            SqlConnection con,
            SqlTransaction transaction,
            int tarefaId,
            int? etapaId,
            int? colaboradorResponsavelId,
            DateTime? dataHoraAtribuicao)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                UPDATE ProjetoTarefa
                SET EtapaId = @EtapaId,
                    ColaboradorResponsavelId = @ColaboradorResponsavelId,
                    DataHoraAtribuicao = @DataHoraAtribuicao,
                    DataHoraInicio = NULL
                WHERE Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", tarefaId);
            cmd.Parameters.AddWithValue("@EtapaId", (object?)etapaId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ColaboradorResponsavelId", (object?)colaboradorResponsavelId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DataHoraAtribuicao", (object?)dataHoraAtribuicao ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>Grava o responsável e fecha o cronômetro (ETP-17), na transação de quem conferiu o pedido.</summary>
        public async Task AtualizarColaboradorTarefaAsync(
            SqlConnection con,
            SqlTransaction transaction,
            int tarefaId,
            int? colaboradorResponsavelId,
            DateTime? dataHoraAtribuicao)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                UPDATE ProjetoTarefa
                SET ColaboradorResponsavelId = @ColaboradorResponsavelId,
                    DataHoraAtribuicao = @DataHoraAtribuicao,
                    DataHoraInicio = NULL
                WHERE Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", tarefaId);
            cmd.Parameters.AddWithValue("@ColaboradorResponsavelId", (object?)colaboradorResponsavelId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DataHoraAtribuicao", (object?)dataHoraAtribuicao ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<ProjetoTarefa?> ObterEstadoAtualTarefaAsync(DBContext dbContext, int tarefaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT pt.Id, pt.ProjetoId, pt.EtapaId, pt.ColaboradorResponsavelId, pt.DataHoraInicio,
                       col.Nome AS ColaboradorNome, e.Nome AS EtapaNome
                FROM ProjetoTarefa pt
                LEFT JOIN Colaborador col ON pt.ColaboradorResponsavelId = col.Id
                LEFT JOIN Etapa e ON pt.EtapaId = e.Id
                WHERE pt.Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", tarefaId);

            await using var dr = await cmd.ExecuteReaderAsync();
            if (!await dr.ReadAsync()) return null;

            return new ProjetoTarefa
            {
                Id = Convert.ToInt32(dr["Id"]),
                ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                EtapaId = dr["EtapaId"] == DBNull.Value ? null : Convert.ToInt32(dr["EtapaId"]),
                ColaboradorResponsavelId = dr["ColaboradorResponsavelId"] == DBNull.Value ? null : Convert.ToInt32(dr["ColaboradorResponsavelId"]),
                DataHoraInicio = dr["DataHoraInicio"] == DBNull.Value ? null : Convert.ToDateTime(dr["DataHoraInicio"]),
            };
        }

        /// <summary>Grava o evento na transação de quem alterou a tarefa (ADR 0003, item 5).</summary>
        public async Task InserirHistoricoAsync(SqlConnection con, SqlTransaction transaction, ProjetoTarefaHistorico historico)
        {
            await using var cmd = con.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                INSERT INTO ProjetoTarefaHistorico
                (TarefaId, Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome, Observacao, DataHoraAcao,
                 RealizadoPorColaboradorId, RealizadoPorColaboradorNome)
                VALUES
                (@TarefaId, @Tipo, @ColaboradorId,
                 ISNULL(@ColaboradorNome, (SELECT Nome FROM Colaborador WHERE Id = @ColaboradorId)),
                 @EtapaId,
                 ISNULL(@EtapaNome, (SELECT Nome FROM Etapa WHERE Id = @EtapaId)),
                 @Observacao,
                 @DataHoraAcao,
                 @RealizadoPorColaboradorId,
                 ISNULL(@RealizadoPorColaboradorNome, (SELECT Nome FROM Colaborador WHERE Id = @RealizadoPorColaboradorId)));
            ";
            cmd.Parameters.AddWithValue("@TarefaId", historico.TarefaId);
            cmd.Parameters.AddWithValue("@Tipo", historico.Tipo.ToString());
            cmd.Parameters.AddWithValue("@ColaboradorId", (object?)historico.ColaboradorId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ColaboradorNome", (object?)historico.ColaboradorNome ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@EtapaId", (object?)historico.EtapaId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@EtapaNome", (object?)historico.EtapaNome ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Observacao", (object?)historico.Observacao ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DataHoraAcao", historico.DataHoraAcao);
            cmd.Parameters.AddWithValue("@RealizadoPorColaboradorId", (object?)historico.RealizadoPorColaboradorId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@RealizadoPorColaboradorNome", (object?)historico.RealizadoPorColaboradorNome ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task InserirHistoricoProjetoAsync(DBContext dbContext, ProjetoHistorico historico)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ProjetoHistorico
                (ProjetoId, Tipo, RealizadoPorColaboradorId, RealizadoPorColaboradorNome, DataHoraAcao)
                VALUES
                (@ProjetoId, @Tipo, @RealizadoPorColaboradorId,
                 ISNULL(@RealizadoPorColaboradorNome, (SELECT Nome FROM Colaborador WHERE Id = @RealizadoPorColaboradorId)),
                 @DataHoraAcao);
            ";
            cmd.Parameters.AddWithValue("@ProjetoId", historico.ProjetoId);
            cmd.Parameters.AddWithValue("@Tipo", historico.Tipo.ToString());
            cmd.Parameters.AddWithValue("@RealizadoPorColaboradorId", (object?)historico.RealizadoPorColaboradorId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@RealizadoPorColaboradorNome", (object?)historico.RealizadoPorColaboradorNome ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DataHoraAcao", historico.DataHoraAcao);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> IniciarTarefaAsync(DBContext dbContext, int tarefaId, DateTime dataHoraInicio)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            try
            {
                await using (var checkCmd = con.CreateCommand())
                {
                    checkCmd.Transaction = transaction;
                    checkCmd.CommandText = @"
                        SELECT COUNT(*) FROM ProjetoTarefa
                        WHERE ColaboradorResponsavelId = (
                            SELECT ColaboradorResponsavelId FROM ProjetoTarefa WHERE Id = @TarefaId
                        )
                        AND DataHoraInicio IS NOT NULL
                        AND Id != @TarefaId;
                    ";
                    checkCmd.Parameters.AddWithValue("@TarefaId", tarefaId);
                    var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    if (count > 0)
                        throw new System.ComponentModel.DataAnnotations.ValidationException(
                            "O responsável já possui outra tarefa em andamento. Pause-a antes de iniciar esta.");
                }

                await using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                        UPDATE ProjetoTarefa SET DataHoraInicio = @DataHoraInicio
                        WHERE Id = @Id AND DataHoraInicio IS NULL;
                    ";
                    cmd.Parameters.AddWithValue("@Id", tarefaId);
                    cmd.Parameters.AddWithValue("@DataHoraInicio", dataHoraInicio);

                    var linhas = await cmd.ExecuteNonQueryAsync();
                    if (linhas == 0)
                    {
                        await transaction.RollbackAsync();
                        return false;
                    }
                }

                // O evento é do responsável da tarefa, e não de quem clicou (issue #48).
                await using (var histCmd = con.CreateCommand())
                {
                    histCmd.Transaction = transaction;
                    histCmd.CommandText = @"
                        INSERT INTO ProjetoTarefaHistorico
                        (TarefaId, Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome, DataHoraAcao)
                        SELECT pt.Id, 'I', pt.ColaboradorResponsavelId, c.Nome, pt.EtapaId, e.Nome, @DataHoraAcao
                        FROM ProjetoTarefa pt
                        LEFT JOIN Colaborador c ON c.Id = pt.ColaboradorResponsavelId
                        LEFT JOIN Etapa e ON e.Id = pt.EtapaId
                        WHERE pt.Id = @TarefaId;
                    ";
                    histCmd.Parameters.AddWithValue("@TarefaId", tarefaId);
                    histCmd.Parameters.AddWithValue("@DataHoraAcao", dataHoraInicio);

                    await histCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary><paramref name="inicioEsperado"/>: só pausa se o cronômetro ainda for o que começou nessa hora.</summary>
        public async Task<bool> PausarTarefaAsync(DBContext dbContext, int tarefaId, DateTime dataHoraPausa, string? observacao = null,
            DateTime? inicioEsperado = null)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

            try
            {
                await using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                        UPDATE ProjetoTarefa SET DataHoraInicio = NULL
                        WHERE Id = @Id AND DataHoraInicio IS NOT NULL
                          AND (@InicioEsperado IS NULL OR DataHoraInicio = @InicioEsperado);
                    ";
                    cmd.Parameters.AddWithValue("@Id", tarefaId);
                    cmd.Parameters.Add("@InicioEsperado", System.Data.SqlDbType.DateTime).Value = (object?)inicioEsperado ?? DBNull.Value;

                    var linhas = await cmd.ExecuteNonQueryAsync();
                    if (linhas == 0)
                    {
                        await transaction.RollbackAsync();
                        return false;
                    }
                }

                // O evento é do responsável da tarefa, e não de quem clicou (issue #48).
                await using (var histCmd = con.CreateCommand())
                {
                    histCmd.Transaction = transaction;
                    histCmd.CommandText = @"
                        INSERT INTO ProjetoTarefaHistorico
                        (TarefaId, Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome, Observacao, DataHoraAcao)
                        SELECT pt.Id, 'P', pt.ColaboradorResponsavelId, c.Nome, pt.EtapaId, e.Nome, @Observacao, @DataHoraAcao
                        FROM ProjetoTarefa pt
                        LEFT JOIN Colaborador c ON c.Id = pt.ColaboradorResponsavelId
                        LEFT JOIN Etapa e ON e.Id = pt.EtapaId
                        WHERE pt.Id = @TarefaId;
                    ";
                    histCmd.Parameters.AddWithValue("@TarefaId", tarefaId);
                    histCmd.Parameters.AddWithValue("@Observacao", (object?)observacao ?? DBNull.Value);
                    histCmd.Parameters.AddWithValue("@DataHoraAcao", dataHoraPausa);

                    await histCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// ETP-24: as tarefas com o cronômetro aberto, com o fim da sessão mais recente do responsável (null se ele nunca
        /// entrou). <paramref name="colaboradorId"/>: só as desse responsável.
        /// </summary>
        public async Task<List<(int TarefaId, DateTime Inicio, DateTime? SessaoExpiraEm)>> ObterTarefasEmAndamentoAsync(DBContext dbContext, int? colaboradorId = null)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT pt.Id, pt.DataHoraInicio, u.SessaoExpiraEm
                FROM ProjetoTarefa pt
                LEFT JOIN Usuario u ON u.ColaboradorId = pt.ColaboradorResponsavelId
                WHERE pt.DataHoraInicio IS NOT NULL
                  AND (@ColaboradorId IS NULL OR pt.ColaboradorResponsavelId = @ColaboradorId);
            ";
            cmd.Parameters.Add("@ColaboradorId", System.Data.SqlDbType.Int).Value = (object?)colaboradorId ?? DBNull.Value;

            var tarefas = new List<(int, DateTime, DateTime?)>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                tarefas.Add((reader.GetInt32(0), reader.GetDateTime(1), reader.IsDBNull(2) ? null : reader.GetDateTime(2)));
            return tarefas;
        }

        public async Task<TarefaEmAndamentoResponse?> ObterTarefaEmAndamentoDetalhadaAsync(DBContext dbContext, int colaboradorId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT TOP 1 pt.Id, pt.Titulo, p.Titulo AS ProjetoTitulo, pt.DataHoraInicio, u.SessaoExpiraEm
                FROM ProjetoTarefa pt
                INNER JOIN Projeto p ON pt.ProjetoId = p.Id
                LEFT JOIN Usuario u ON u.ColaboradorId = pt.ColaboradorResponsavelId
                WHERE pt.ColaboradorResponsavelId = @ColaboradorId
                AND pt.DataHoraInicio IS NOT NULL
                ORDER BY pt.DataHoraInicio DESC;
            ";
            cmd.Parameters.AddWithValue("@ColaboradorId", colaboradorId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            return new TarefaEmAndamentoResponse
            {
                Id = reader.GetInt32(0),
                Titulo = reader.GetString(1),
                ProjetoTitulo = reader.GetString(2),
                DataHoraInicio = reader.GetDateTime(3),
                SessaoExpiraEm = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
            };
        }

        public async Task<IEnumerable<ProjetoTarefaHistoricoResponse>> ObterHistoricoTarefaAsync(DBContext dbContext, int tarefaId)
        {
            var lista = new List<ProjetoTarefaHistoricoResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome, Observacao, DataHoraAcao,
                       RealizadoPorColaboradorId, RealizadoPorColaboradorNome
                FROM ProjetoTarefaHistorico
                WHERE TarefaId = @TarefaId
                ORDER BY DataHoraAcao DESC, Id DESC;
            ";
            cmd.Parameters.AddWithValue("@TarefaId", tarefaId);

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new ProjetoTarefaHistoricoResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    Tipo = Convert.ToString(dr["Tipo"])![0],
                    ColaboradorId = dr["ColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["ColaboradorId"]),
                    ColaboradorNome = dr["ColaboradorNome"] == DBNull.Value ? null : dr["ColaboradorNome"].ToString(),
                    EtapaId = dr["EtapaId"] == DBNull.Value ? null : Convert.ToInt32(dr["EtapaId"]),
                    EtapaNome = dr["EtapaNome"] == DBNull.Value ? null : dr["EtapaNome"].ToString(),
                    Observacao = dr["Observacao"] == DBNull.Value ? null : dr["Observacao"].ToString(),
                    DataHoraAcao = Convert.ToDateTime(dr["DataHoraAcao"]),
                    RealizadoPorColaboradorId = dr["RealizadoPorColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["RealizadoPorColaboradorId"]),
                    RealizadoPorColaboradorNome = dr["RealizadoPorColaboradorNome"] == DBNull.Value ? null : dr["RealizadoPorColaboradorNome"].ToString()
                });
            }

            return lista;
        }

        public async Task<(IEnumerable<TarefaHistoricoRelatorioResponse> Registros, int TotalTarefas)> ObterRelatorioHistoricoAsync(
            DBContext dbContext,
            char? tipo,
            int? colaboradorId,
            int? projetoId,
            int? clienteId,
            int? etapaId,
            DateTime? dataInicio,
            DateTime? dataFim,
            bool ultimaOcorrencia = false,
            bool historicoCompleto = false,
            DateTime? antesDe = null,
            bool comTemposRealizados = true)
        {
            var lista = new List<TarefaHistoricoRelatorioResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();

            // Uma linha vira "Reservada" no relatório quando é a entrada na elaboração antes de
            // qualquer início dela (ETP-09). O responsável gravado nela é o de ANTES da troca de etapa, então
            // quem está com a reserva vem da atribuição do próprio movimento (OUTER APPLY assumiu).
            // A regra fica numa expressão só para a tela e o filtro não discordarem.
            string condicaoReservada = $@"h.Tipo = 'E'
                AND {TarefaSql.PassagemPelaElaboracao("h.EtapaId")}
                AND NOT {TarefaSql.ElaboracaoIniciadaAte("h")}";
            // ETP-22: vale para todos os eventos, e não só para o 'E'; a tela e MontagemDeItens leem daqui.
            string colunaElaboracao = $@",
                    CASE WHEN {TarefaSql.PassagemPelaElaboracao("h.EtapaId")} THEN 1 ELSE 0 END AS EhEtapaElaboracao";
            string colaboradorEfetivoId = $"CASE WHEN {condicaoReservada} THEN COALESCE(assumiu.ColaboradorId, h.ColaboradorId) ELSE h.ColaboradorId END";
            string colaboradorEfetivoNome = $"CASE WHEN {condicaoReservada} THEN COALESCE(assumiu.ColaboradorNome, h.ColaboradorNome) ELSE h.ColaboradorNome END";

            var filtros = new System.Text.StringBuilder("WHERE 1 = 1");
            if (tipo.HasValue)
            {
                filtros.Append(" AND h.Tipo = @Tipo");
                cmd.Parameters.AddWithValue("@Tipo", tipo.Value.ToString());
            }
            if (colaboradorId.HasValue)
            {
                // Inclui a linha Reservada da pessoa, cujo responsável gravado é o da etapa anterior.
                filtros.Append($" AND {colaboradorEfetivoId} = @ColaboradorId");
                cmd.Parameters.AddWithValue("@ColaboradorId", colaboradorId.Value);
            }
            if (projetoId.HasValue)
            {
                filtros.Append(" AND p.Id = @ProjetoId");
                cmd.Parameters.AddWithValue("@ProjetoId", projetoId.Value);
            }
            if (clienteId.HasValue)
            {
                filtros.Append(" AND c.Id = @ClienteId");
                cmd.Parameters.AddWithValue("@ClienteId", clienteId.Value);
            }
            if (etapaId.HasValue)
            {
                // HIS-01: a etapa em que a tarefa está hoje, não a do evento. No Atendimento ela é nula e não entra.
                filtros.Append(" AND pt.EtapaId = @EtapaId");
                cmd.Parameters.AddWithValue("@EtapaId", etapaId.Value);
            }
            if (dataInicio.HasValue)
            {
                filtros.Append(" AND h.DataHoraAcao >= @DataInicio");
                cmd.Parameters.AddWithValue("@DataInicio", dataInicio.Value);
            }
            if (dataFim.HasValue)
            {
                filtros.Append(" AND h.DataHoraAcao <= @DataFim");
                cmd.Parameters.AddWithValue("@DataFim", dataFim.Value);
            }
            // Limite exclusivo, no lugar de dataFim, para o último segundo entrar inteiro (COM-02, M03-11).
            if (antesDe.HasValue)
            {
                filtros.Append(" AND h.DataHoraAcao < @AntesDe");
                cmd.Parameters.AddWithValue("@AntesDe", antesDe.Value);
            }

            // Tempo REALIZADO por tarefa: minutos de elaboração (de um 'I' até o evento que a
            // encerra — pausa, fim da elaboração ou troca de etapa) e a parte desses minutos que
            // caiu dentro de uma passagem pela etapa de teste. Fica de fora do filtro de período
            // de propósito: a tarefa pode ter começado antes da janela consultada, e o relatório
            // quer o tempo inteiro dela. O LEAD é calculado ANTES de filtrar a etapa de teste,
            // senão o fim de uma passagem seria a próxima ida ao teste, não a saída dele.
            // Quem só quer o crédito (o ranking do Início, COM-22) pula as somas: elas leem o histórico inteiro.
            string temposRealizados = !comTemposRealizados ? "" : @"
                LEFT JOIN (
                    SELECT ex.TarefaId, SUM(DATEDIFF(MINUTE, ex.Inicio, ex.Fim)) AS MinutosElaboracao
                    FROM (
                        SELECT he.TarefaId, he.Tipo, he.DataHoraAcao AS Inicio,
                               LEAD(he.DataHoraAcao) OVER (PARTITION BY he.TarefaId ORDER BY he.DataHoraAcao, he.Id) AS Fim
                        FROM ProjetoTarefaHistorico he
                        WHERE he.Tipo IN ('I', 'P', 'F', 'E')
                    ) ex
                    WHERE ex.Tipo = 'I' AND ex.Fim IS NOT NULL
                    GROUP BY ex.TarefaId
                ) elab ON elab.TarefaId = pt.Id
                LEFT JOIN (
                    SELECT ex.TarefaId,
                           SUM(DATEDIFF(MINUTE,
                               CASE WHEN ex.Inicio > te.Inicio THEN ex.Inicio ELSE te.Inicio END,
                               CASE WHEN ex.Fim < COALESCE(te.Fim, GETDATE()) THEN ex.Fim ELSE COALESCE(te.Fim, GETDATE()) END
                           )) AS MinutosTeste
                    FROM (
                        SELECT he.TarefaId, he.Tipo, he.DataHoraAcao AS Inicio,
                               LEAD(he.DataHoraAcao) OVER (PARTITION BY he.TarefaId ORDER BY he.DataHoraAcao, he.Id) AS Fim
                        FROM ProjetoTarefaHistorico he
                        WHERE he.Tipo IN ('I', 'P', 'F', 'E')
                    ) ex
                    INNER JOIN (
                        SELECT etapas.TarefaId, etapas.Inicio, etapas.Fim
                        FROM (
                            SELECT hs.TarefaId, hs.EtapaId, hs.DataHoraAcao AS Inicio,
                                   LEAD(hs.DataHoraAcao) OVER (PARTITION BY hs.TarefaId ORDER BY hs.DataHoraAcao, hs.Id) AS Fim
                            FROM ProjetoTarefaHistorico hs
                            WHERE hs.Tipo = 'E'
                        ) etapas
                        INNER JOIN Etapa et ON et.Id = etapas.EtapaId AND et.EhEtapaTeste = 1
                    ) te ON te.TarefaId = ex.TarefaId
                        AND ex.Inicio < COALESCE(te.Fim, GETDATE())
                        AND ex.Fim > te.Inicio
                    WHERE ex.Tipo = 'I' AND ex.Fim IS NOT NULL
                    GROUP BY ex.TarefaId
                ) teste ON teste.TarefaId = pt.Id
            ";

            // Tempo PREVISTO (o que está cadastrado na tarefa) + o realizado calculado acima.
            string colunasRealizados = comTemposRealizados
                ? "elab.MinutosElaboracao, teste.MinutosTeste"
                : "CAST(NULL AS int) AS MinutosElaboracao, CAST(NULL AS int) AS MinutosTeste";
            string colunasTempos = @",
                    pt.TempoExecucaoValor,
                    pt.TempoExecucaoUnidade,
                    pt.TempoTesteValor,
                    pt.TempoTesteUnidade,
                    " + colunasRealizados;

            // Histórico completo (COM-02): os filtros só escolhem as TAREFAS (CTE Selecionados), e
            // cada tarefa vem com todos os eventos até o fim do período. Sem isso, a tarefa que
            // atravessa a virada do mês chega pela metade, e o crédito sai errado. DentroDoFiltro
            // marca os eventos que casam com os filtros, para quem quer só o log do período.
            bool usarHistoricoCompleto = historicoCompleto && !ultimaOcorrencia;
            string colunaDentroDoFiltro = usarHistoricoCompleto
                ? @",
                    CASE WHEN EXISTS (SELECT 1 FROM Selecionados s WHERE s.Id = h.Id) THEN 1 ELSE 0 END AS DentroDoFiltro"
                : @",
                    CAST(1 AS bit) AS DentroDoFiltro";

            // A tarefa está HOJE na etapa final, qualquer que seja o período consultado. É o que o
            // filtro "Situação" do Histórico de Tarefas usa; a Comissão tem critério próprio (COM-03).
            const string colunaTarefaConcluida = @",
                    CASE WHEN EXISTS (SELECT 1 FROM Etapa ef WHERE ef.Id = pt.EtapaId AND ef.EhEtapaFinal = 1)
                         THEN 1 ELSE 0 END AS TarefaConcluida";

            string baseSelect = @"
                SELECT
                    h.Id,
                    h.TarefaId,
                    pt.Titulo AS TarefaTitulo,
                    pt.Descricao AS TarefaDescricao,
                    p.Id AS ProjetoId,
                    p.Titulo AS ProjetoTitulo,
                    c.Id AS ClienteId,
                    c.Nome AS ClienteNome,
                    c.NomeFantasia AS ClienteNomeFantasia,
                    h.Tipo,
                    h.ColaboradorId,
                    h.ColaboradorNome,
                    h.EtapaId,
                    h.EtapaNome,
                    h.Observacao,
                    h.DataHoraAcao,
                    h.RealizadoPorColaboradorId,
                    h.RealizadoPorColaboradorNome,
                    COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId) AS CadastradoPorColaboradorId,
                    colCad.Nome AS CadastradoPorNome,
                    COALESCE(pt.DataCadastro, p.DataCadastro) AS TarefaDataCadastro,
                    -- A elaboração já tinha sido iniciada ATÉ este evento? É o que diz se, naquele
                    -- instante, a tarefa estava reservada. Vem do banco porque o filtro de período
                    -- do relatório pode esconder o início anterior.
                    CASE WHEN " + TarefaSql.ElaboracaoIniciadaAte("h") + @" THEN 1 ELSE 0 END AS ElaboracaoJaIniciadaNoEvento,
                    " + colaboradorEfetivoId + @" AS ResponsavelReservaId,
                    " + colaboradorEfetivoNome + @" AS ResponsavelReservaNome" + colunaElaboracao + colunasTempos + colunaDentroDoFiltro + colunaTarefaConcluida + @"
                FROM ProjetoTarefaHistorico h
                INNER JOIN ProjetoTarefa pt ON h.TarefaId = pt.Id
                INNER JOIN Projeto p ON pt.ProjetoId = p.Id
                INNER JOIN Cliente c ON p.ClienteId = c.Id
                LEFT JOIN Colaborador colCad ON colCad.Id = COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId)
                -- Quem ficou com a tarefa ao entrar na etapa: a atribuicao gravada no MESMO instante do
                -- movimento, que e como o sistema registra a escolha do responsavel ao mover a tarefa.
                -- Atribuicao posterior e outra troca e nao vale para este momento.
                OUTER APPLY (
                    SELECT TOP 1 ha.ColaboradorId, ha.ColaboradorNome
                    FROM ProjetoTarefaHistorico ha
                    WHERE ha.TarefaId = h.TarefaId AND ha.Tipo = 'A' AND ha.DataHoraAcao = h.DataHoraAcao
                    ORDER BY ha.Id
                ) assumiu
            " + temposRealizados;

            string sqlQuery;
            if (ultimaOcorrencia)
            {
                sqlQuery = $@"
                    WITH Ranked AS (
                        SELECT h.Id, h.TarefaId, pt.Titulo AS TarefaTitulo, pt.Descricao AS TarefaDescricao,
                               p.Id AS ProjetoId, p.Titulo AS ProjetoTitulo,
                               c.Id AS ClienteId, c.Nome AS ClienteNome, c.NomeFantasia AS ClienteNomeFantasia,
                               h.Tipo, h.ColaboradorId, h.ColaboradorNome,
                               h.EtapaId, h.EtapaNome, h.Observacao, h.DataHoraAcao,
                               h.RealizadoPorColaboradorId, h.RealizadoPorColaboradorNome,
                               COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId) AS CadastradoPorColaboradorId,
                               colCad.Nome AS CadastradoPorNome,
                               COALESCE(pt.DataCadastro, p.DataCadastro) AS TarefaDataCadastro,
                               CASE WHEN {TarefaSql.ElaboracaoIniciadaAte("h")} THEN 1 ELSE 0 END AS ElaboracaoJaIniciadaNoEvento,
                               {colaboradorEfetivoId} AS ResponsavelReservaId,
                               {colaboradorEfetivoNome} AS ResponsavelReservaNome{colunaElaboracao},
                               pt.TempoExecucaoValor, pt.TempoExecucaoUnidade,
                               pt.TempoTesteValor, pt.TempoTesteUnidade,
                               {colunasRealizados}{colunaTarefaConcluida},
                               ROW_NUMBER() OVER (PARTITION BY h.TarefaId, h.EtapaId ORDER BY h.DataHoraAcao DESC) AS rn
                        FROM ProjetoTarefaHistorico h
                        INNER JOIN ProjetoTarefa pt ON h.TarefaId = pt.Id
                        INNER JOIN Projeto p ON pt.ProjetoId = p.Id
                        INNER JOIN Cliente c ON p.ClienteId = c.Id
                        LEFT JOIN Colaborador colCad ON colCad.Id = COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId)
                        -- Quem ficou com a tarefa ao entrar na etapa: a atribuicao gravada no MESMO instante do
                        -- movimento, que e como o sistema registra a escolha do responsavel ao mover a tarefa.
                        -- Atribuicao posterior e outra troca e nao vale para este momento.
                        OUTER APPLY (
                            SELECT TOP 1 ha.ColaboradorId, ha.ColaboradorNome
                            FROM ProjetoTarefaHistorico ha
                            WHERE ha.TarefaId = h.TarefaId AND ha.Tipo = 'A' AND ha.DataHoraAcao = h.DataHoraAcao
                            ORDER BY ha.Id
                        ) assumiu
                        {temposRealizados}
                        {filtros}
                    )
                    SELECT Id, TarefaId, TarefaTitulo, TarefaDescricao, ProjetoId, ProjetoTitulo, ClienteId, ClienteNome, ClienteNomeFantasia,
                           Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome, Observacao, DataHoraAcao,
                           RealizadoPorColaboradorId, RealizadoPorColaboradorNome,
                           CadastradoPorColaboradorId, CadastradoPorNome, TarefaDataCadastro,
                           ElaboracaoJaIniciadaNoEvento, ResponsavelReservaId, ResponsavelReservaNome, EhEtapaElaboracao,
                           TempoExecucaoValor, TempoExecucaoUnidade, TempoTesteValor, TempoTesteUnidade,
                           MinutosElaboracao, MinutosTeste, TarefaConcluida,
                           CAST(1 AS bit) AS DentroDoFiltro
                    FROM Ranked WHERE rn = 1
                    ORDER BY DataHoraAcao DESC;
                ";
            }
            else if (usarHistoricoCompleto)
            {
                // Eventos depois do fim do período ficam de fora: o que aconteceu depois (uma
                // reabertura, por exemplo) não muda o retrato do período consultado.
                string ateOFim = (dataFim.HasValue ? " AND h.DataHoraAcao <= @DataFim" : "")
                    + (antesDe.HasValue ? " AND h.DataHoraAcao < @AntesDe" : "");
                sqlQuery = $@"
                    WITH Selecionados AS (
                        SELECT h.Id, h.TarefaId
                        FROM ProjetoTarefaHistorico h
                        INNER JOIN ProjetoTarefa pt ON h.TarefaId = pt.Id
                        INNER JOIN Projeto p ON pt.ProjetoId = p.Id
                        INNER JOIN Cliente c ON p.ClienteId = c.Id
                        OUTER APPLY (
                            SELECT TOP 1 ha.ColaboradorId, ha.ColaboradorNome
                            FROM ProjetoTarefaHistorico ha
                            WHERE ha.TarefaId = h.TarefaId AND ha.Tipo = 'A' AND ha.DataHoraAcao = h.DataHoraAcao
                            ORDER BY ha.Id
                        ) assumiu
                        {filtros}
                    )"
                    + baseSelect
                    + " WHERE h.TarefaId IN (SELECT TarefaId FROM Selecionados)" + ateOFim
                    + " ORDER BY h.DataHoraAcao DESC;";
            }
            else
            {
                sqlQuery = baseSelect + filtros + " ORDER BY h.DataHoraAcao DESC;";
            }

            cmd.CommandText = sqlQuery;

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new TarefaHistoricoRelatorioResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    TarefaId = Convert.ToInt32(dr["TarefaId"]),
                    TarefaTitulo = dr["TarefaTitulo"]?.ToString() ?? string.Empty,
                    TarefaDescricao = dr["TarefaDescricao"] == DBNull.Value ? null : dr["TarefaDescricao"].ToString(),
                    ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                    ProjetoTitulo = dr["ProjetoTitulo"]?.ToString() ?? string.Empty,
                    ClienteId = Convert.ToInt32(dr["ClienteId"]),
                    ClienteNome = dr["ClienteNome"]?.ToString() ?? string.Empty,
                    Tipo = Convert.ToString(dr["Tipo"])![0],
                    ColaboradorId = dr["ColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["ColaboradorId"]),
                    ColaboradorNome = dr["ColaboradorNome"] == DBNull.Value ? null : dr["ColaboradorNome"].ToString(),
                    EtapaId = dr["EtapaId"] == DBNull.Value ? null : Convert.ToInt32(dr["EtapaId"]),
                    EtapaNome = dr["EtapaNome"] == DBNull.Value ? null : dr["EtapaNome"].ToString(),
                    DataHoraAcao = Convert.ToDateTime(dr["DataHoraAcao"]),
                    RealizadoPorColaboradorId = dr["RealizadoPorColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["RealizadoPorColaboradorId"]),
                    RealizadoPorColaboradorNome = dr["RealizadoPorColaboradorNome"] == DBNull.Value ? null : dr["RealizadoPorColaboradorNome"].ToString(),
                    Observacao = dr["Observacao"] == DBNull.Value ? null : dr["Observacao"].ToString(),
                    ClienteNomeFantasia = dr["ClienteNomeFantasia"] == DBNull.Value ? null : dr["ClienteNomeFantasia"].ToString(),
                    CadastradoPorColaboradorId = dr["CadastradoPorColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["CadastradoPorColaboradorId"]),
                    CadastradoPorNome = dr["CadastradoPorNome"] == DBNull.Value ? null : dr["CadastradoPorNome"].ToString(),
                    TarefaDataCadastro = dr["TarefaDataCadastro"] == DBNull.Value ? null : Convert.ToDateTime(dr["TarefaDataCadastro"]),
                    ElaboracaoJaIniciadaNoEvento = Convert.ToBoolean(dr["ElaboracaoJaIniciadaNoEvento"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"]),
                    ResponsavelReservaId = dr["ResponsavelReservaId"] == DBNull.Value ? null : Convert.ToInt32(dr["ResponsavelReservaId"]),
                    ResponsavelReservaNome = dr["ResponsavelReservaNome"] == DBNull.Value ? null : dr["ResponsavelReservaNome"].ToString(),
                    TempoExecucaoValor = dr["TempoExecucaoValor"] == DBNull.Value ? null : Convert.ToInt32(dr["TempoExecucaoValor"]),
                    TempoExecucaoUnidade = dr["TempoExecucaoUnidade"] == DBNull.Value ? null : dr["TempoExecucaoUnidade"].ToString(),
                    TempoTesteValor = dr["TempoTesteValor"] == DBNull.Value ? null : Convert.ToInt32(dr["TempoTesteValor"]),
                    TempoTesteUnidade = dr["TempoTesteUnidade"] == DBNull.Value ? null : dr["TempoTesteUnidade"].ToString(),
                    MinutosElaboracao = dr["MinutosElaboracao"] == DBNull.Value ? null : Convert.ToInt32(dr["MinutosElaboracao"]),
                    MinutosTeste = dr["MinutosTeste"] == DBNull.Value ? null : Convert.ToInt32(dr["MinutosTeste"]),
                    DentroDoFiltro = Convert.ToBoolean(dr["DentroDoFiltro"]),
                    TarefaConcluida = Convert.ToBoolean(dr["TarefaConcluida"]),
                });
            }

            int totalTarefas = lista.Select(r => r.TarefaId).Distinct().Count();
            return (lista, totalTarefas);
        }

        /// <summary>
        /// Os eventos que dizem quem elaborou cada tarefa (ETP-21, MontagemDeItens.QuemElaborou): 'E', 'A' e 'I', só com
        /// os campos que essa conta usa. É uma leitura só para o quadro inteiro, que se atualiza a cada 30 segundos.
        /// </summary>
        public async Task<ILookup<int, TarefaHistoricoRelatorioResponse>> ObterEventosDasPassagensAsync(
            DBContext dbContext, IEnumerable<int> tarefaIds)
        {
            var lista = new List<TarefaHistoricoRelatorioResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = $@"
                SELECT h.Id, h.TarefaId, h.Tipo, h.ColaboradorId, h.ColaboradorNome, h.EtapaId, h.EtapaNome, h.DataHoraAcao,
                       CASE WHEN {TarefaSql.PassagemPelaElaboracao("h.EtapaId")} THEN 1 ELSE 0 END AS EhEtapaElaboracao,
                       MAX(inicio.DaElaboracao) OVER (
                           PARTITION BY h.TarefaId ORDER BY h.DataHoraAcao, h.Id ROWS UNBOUNDED PRECEDING) AS JaIniciada
                FROM ProjetoTarefaHistorico h
                CROSS APPLY (SELECT CASE WHEN {TarefaSql.EhInicioDaElaboracao("h")} THEN 1 ELSE 0 END AS DaElaboracao) inicio
                WHERE h.Tipo IN ('E', 'A', 'I')
                  AND h.TarefaId IN (SELECT CAST([value] AS int) FROM OPENJSON(@Ids));";
            cmd.Parameters.AddWithValue("@Ids", System.Text.Json.JsonSerializer.Serialize(tarefaIds));

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new TarefaHistoricoRelatorioResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    TarefaId = Convert.ToInt32(dr["TarefaId"]),
                    Tipo = Convert.ToString(dr["Tipo"])![0],
                    ColaboradorId = dr["ColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["ColaboradorId"]),
                    ColaboradorNome = dr["ColaboradorNome"] == DBNull.Value ? null : dr["ColaboradorNome"].ToString(),
                    EtapaId = dr["EtapaId"] == DBNull.Value ? null : Convert.ToInt32(dr["EtapaId"]),
                    EtapaNome = dr["EtapaNome"] == DBNull.Value ? null : dr["EtapaNome"].ToString(),
                    DataHoraAcao = Convert.ToDateTime(dr["DataHoraAcao"]),
                    ElaboracaoJaIniciadaNoEvento = Convert.ToBoolean(dr["JaIniciada"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"]),
                });
            }

            return lista.ToLookup(e => e.TarefaId);
        }

        public async Task<IEnumerable<TarefaKanbanResponse>> ObterTarefasKanbanAsync(
            DBContext dbContext,
            int[] colaboradorIds,
            int[] clienteIds,
            bool incluirAtendimento = false)
        {
            var lista = new List<TarefaKanbanResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();

            var sql = new System.Text.StringBuilder($@"
                SELECT
                    pt.Id,
                    pt.ProjetoId,
                    p.Titulo AS ProjetoTitulo,
                    p.ClienteId,
                    c.Nome AS ClienteNome,
                    pt.Titulo,
                    pt.Descricao,
                    pt.PrioridadeId,
                    pr.Nome AS PrioridadeNome,
                    pr.Cor AS PrioridadeCor,
                    pr.Ordem AS PrioridadeOrdem,
                    pt.ColaboradorResponsavelId,
                    col.Nome AS ColaboradorResponsavelNome,
                    pt.DataHoraAtribuicao,
                    pt.EtapaId,
                    pt.DataHoraInicio,
                    pt.SetorId,
                    COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId) AS CadastradoPorColaboradorId,
                    colCad.Nome AS CadastradoPorNome,
                    COALESCE(pt.DataCadastro, p.DataCadastro) AS DataCadastro,
                    c.NomeFantasia AS ClienteNomeFantasia,
                    (SELECT COUNT(*) FROM ProjetoTarefaAnexo WHERE TarefaId = pt.Id) AS QuantidadeAnexos,
                    pt.TempoExecucaoValor,
                    pt.TempoExecucaoUnidade,
                    pt.TempoTesteValor,
                    pt.TempoTesteUnidade,
                    {TarefaSql.StatusAtual("pt")} AS StatusAtual,
                    -- Responsavel da ultima passagem pela etapa de teste. O evento 'E' grava o
                    -- responsavel da etapa que esta sendo DEIXADA; entao e o ColaboradorId do 'E'
                    -- que vem logo depois de um 'E' com destino a etapa de teste.
                    (SELECT TOP 1 saida.ColaboradorId
                       FROM {TarefaSql.SaidasDeEtapa("pt.Id")} saida
                       INNER JOIN Etapa et ON et.Id = saida.EtapaDeixadaId AND et.EhEtapaTeste = 1
                      ORDER BY saida.DataHoraAcao DESC, saida.Id DESC) AS UltimoResponsavelTesteId,
                    -- Mesma ideia para a elaboracao: quem desenvolveu na ultima passagem por ela.
                    (SELECT TOP 1 saida.ColaboradorId
                       FROM {TarefaSql.SaidasDeEtapa("pt.Id")} saida
                       INNER JOIN Etapa ee ON ee.Id = saida.EtapaDeixadaId AND {TarefaSql.EhEtapaElaboracao("ee")}
                      ORDER BY saida.DataHoraAcao DESC, saida.Id DESC) AS UltimoResponsavelElaboracaoId,
                    {TarefaSql.ElaboracaoJaIniciada("pt")} AS ElaboracaoJaIniciada
                FROM ProjetoTarefa pt
                INNER JOIN Projeto p ON pt.ProjetoId = p.Id
                INNER JOIN Cliente c ON p.ClienteId = c.Id
                INNER JOIN Prioridade pr ON pt.PrioridadeId = pr.Id
                LEFT JOIN Colaborador col ON pt.ColaboradorResponsavelId = col.Id
                LEFT JOIN Colaborador colCad ON colCad.Id = COALESCE(pt.CadastradoPorColaboradorId, p.CadastradoPorColaboradorId)
                WHERE p.Ativo = 1
                AND p.Concluido = 0
            ");

            if (!incluirAtendimento)
                sql.Append(" AND pt.EtapaId IS NOT NULL");

            if (colaboradorIds != null && colaboradorIds.Length > 0)
            {
                // Id 0 é o sentinela do filtro "Sem responsável" (nunca existe em Colaborador,
                // que é IDENTITY a partir de 1) e vira IS NULL, já que IN (...) nunca casa com NULL
                var idsReais = colaboradorIds.Where(id => id != 0).ToArray();
                var incluirSemResponsavel = colaboradorIds.Contains(0);
                var condicoes = new List<string>();

                if (idsReais.Length > 0)
                {
                    var colParams = idsReais.Select((_, i) => $"@ColId{i}").ToList();
                    condicoes.Add($"pt.ColaboradorResponsavelId IN ({string.Join(",", colParams)})");
                    for (int i = 0; i < idsReais.Length; i++)
                        cmd.Parameters.AddWithValue($"@ColId{i}", idsReais[i]);
                }
                if (incluirSemResponsavel)
                    condicoes.Add("pt.ColaboradorResponsavelId IS NULL");

                if (condicoes.Count > 0)
                    sql.Append($" AND ({string.Join(" OR ", condicoes)})");
            }

            if (clienteIds != null && clienteIds.Length > 0)
            {
                var cliParams = clienteIds.Select((_, i) => $"@CliId{i}").ToList();
                sql.Append($" AND p.ClienteId IN ({string.Join(",", cliParams)})");
                for (int i = 0; i < clienteIds.Length; i++)
                    cmd.Parameters.AddWithValue($"@CliId{i}", clienteIds[i]);
            }

            sql.Append(" ORDER BY pr.Ordem, pt.Id;");
            cmd.CommandText = sql.ToString();

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new TarefaKanbanResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                    ProjetoTitulo = dr["ProjetoTitulo"]?.ToString() ?? string.Empty,
                    ClienteId = Convert.ToInt32(dr["ClienteId"]),
                    ClienteNome = dr["ClienteNome"]?.ToString() ?? string.Empty,
                    Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                    Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                    PrioridadeId = Convert.ToInt32(dr["PrioridadeId"]),
                    PrioridadeNome = dr["PrioridadeNome"]?.ToString() ?? string.Empty,
                    PrioridadeCor = dr["PrioridadeCor"] == DBNull.Value ? null : dr["PrioridadeCor"].ToString(),
                    PrioridadeOrdem = Convert.ToInt32(dr["PrioridadeOrdem"]),
                    ColaboradorResponsavelId = dr["ColaboradorResponsavelId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["ColaboradorResponsavelId"]),
                    ColaboradorResponsavelNome = dr["ColaboradorResponsavelNome"] == DBNull.Value
                        ? null
                        : dr["ColaboradorResponsavelNome"].ToString(),
                    DataHoraAtribuicao = dr["DataHoraAtribuicao"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraAtribuicao"]),
                    EtapaId = dr["EtapaId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["EtapaId"]),
                    DataHoraInicio = dr["DataHoraInicio"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraInicio"]),
                    SetorId = dr["SetorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["SetorId"]),
                    CadastradoPorColaboradorId = dr["CadastradoPorColaboradorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["CadastradoPorColaboradorId"]),
                    CadastradoPorNome = dr["CadastradoPorNome"] == DBNull.Value ? null : dr["CadastradoPorNome"].ToString(),
                    DataCadastro = dr["DataCadastro"] == DBNull.Value ? null : Convert.ToDateTime(dr["DataCadastro"]),
                    QuantidadeAnexos = Convert.ToInt32(dr["QuantidadeAnexos"]),
                    ClienteNomeFantasia = dr["ClienteNomeFantasia"] == DBNull.Value ? null : dr["ClienteNomeFantasia"].ToString(),
                    TempoExecucaoValor = dr["TempoExecucaoValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoExecucaoValor"]),
                    TempoExecucaoUnidade = dr["TempoExecucaoUnidade"] == DBNull.Value ? null : dr["TempoExecucaoUnidade"].ToString(),
                    TempoTesteValor = dr["TempoTesteValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoTesteValor"]),
                    TempoTesteUnidade = dr["TempoTesteUnidade"] == DBNull.Value ? null : dr["TempoTesteUnidade"].ToString(),
                    StatusAtual = dr["StatusAtual"].ToString() ?? "Ociosa",
                    UltimoResponsavelTesteId = dr["UltimoResponsavelTesteId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["UltimoResponsavelTesteId"]),
                    UltimoResponsavelElaboracaoId = dr["UltimoResponsavelElaboracaoId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["UltimoResponsavelElaboracaoId"]),
                    ElaboracaoJaIniciada = Convert.ToBoolean(dr["ElaboracaoJaIniciada"]),
                });
            }

            return lista;
        }

        /// <summary>
        /// Atualiza o status de conclusão do projeto com base nas etapas das tarefas.
        /// Retorna true se o projeto acabou de ser marcado como concluído (transição 0 → 1).
        /// </summary>
        public async Task<bool> AtualizarStatusConclusaoProjetoAsync(DBContext dbContext, int tarefaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                DECLARE @ProjetoId INT = (SELECT ProjetoId FROM ProjetoTarefa WHERE Id = @TarefaId);
                DECLARE @ConcluidoAntes BIT = (SELECT Concluido FROM Projeto WHERE Id = @ProjetoId);
                DECLARE @NovoStatus BIT = (
                    CASE WHEN (
                        SELECT COUNT(*) FROM ProjetoTarefa pt
                        WHERE pt.ProjetoId = @ProjetoId
                        AND (pt.EtapaId IS NULL OR NOT EXISTS (
                            SELECT 1 FROM Etapa e WHERE e.Id = pt.EtapaId AND e.EhEtapaFinal = 1
                        ))
                    ) = 0 THEN 1 ELSE 0 END
                );

                UPDATE Projeto SET Concluido = @NovoStatus WHERE Id = @ProjetoId;

                SELECT CASE WHEN @ConcluidoAntes = 0 AND @NovoStatus = 1 THEN 1 ELSE 0 END;
            ";
            cmd.Parameters.AddWithValue("@TarefaId", tarefaId);
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) == 1;
        }

        public async Task DesmarcarConclusaoProjetoAsync(DBContext dbContext, int projetoId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Projeto SET Concluido = 0 WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", projetoId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int?> ObterResponsavelTarefaAsync(DBContext dbContext, int tarefaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT ColaboradorResponsavelId FROM ProjetoTarefa WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", tarefaId);

            var result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
                return null;
            return Convert.ToInt32(result);
        }

        public async Task<IEnumerable<ProjetoHistoricoResponse>> ObterHistoricoProjetoAsync(DBContext dbContext, int projetoId)
        {
            var lista = new List<ProjetoHistoricoResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, Tipo, RealizadoPorColaboradorId, RealizadoPorColaboradorNome, DataHoraAcao
                FROM ProjetoHistorico
                WHERE ProjetoId = @ProjetoId
                ORDER BY DataHoraAcao DESC;
            ";
            cmd.Parameters.AddWithValue("@ProjetoId", projetoId);

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new ProjetoHistoricoResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    Tipo = Convert.ToString(dr["Tipo"])![0],
                    RealizadoPorColaboradorId = dr["RealizadoPorColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["RealizadoPorColaboradorId"]),
                    RealizadoPorColaboradorNome = dr["RealizadoPorColaboradorNome"] == DBNull.Value ? null : dr["RealizadoPorColaboradorNome"].ToString(),
                    DataHoraAcao = Convert.ToDateTime(dr["DataHoraAcao"]),
                });
            }

            return lista;
        }

        public async Task<IEnumerable<ProjetoHistoricoRelatorioResponse>> ObterRelatorioHistoricoProjetoAsync(
            DBContext dbContext,
            char? tipo,
            int? projetoId,
            int? clienteId,
            int? colaboradorId,
            DateTime? dataInicio,
            DateTime? dataFim)
        {
            var lista = new List<ProjetoHistoricoRelatorioResponse>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();

            var sql = new System.Text.StringBuilder(@"
                SELECT
                    h.Id,
                    h.ProjetoId,
                    p.Titulo AS ProjetoTitulo,
                    c.Id AS ClienteId,
                    c.Nome AS ClienteNome,
                    c.NomeFantasia AS ClienteNomeFantasia,
                    h.Tipo,
                    h.RealizadoPorColaboradorId,
                    h.RealizadoPorColaboradorNome,
                    h.DataHoraAcao
                FROM ProjetoHistorico h
                INNER JOIN Projeto p ON h.ProjetoId = p.Id
                INNER JOIN Cliente c ON p.ClienteId = c.Id
                WHERE 1 = 1
            ");

            if (tipo.HasValue)
            {
                sql.Append(" AND h.Tipo = @Tipo");
                cmd.Parameters.AddWithValue("@Tipo", tipo.Value.ToString());
            }

            if (projetoId.HasValue)
            {
                sql.Append(" AND h.ProjetoId = @ProjetoId");
                cmd.Parameters.AddWithValue("@ProjetoId", projetoId.Value);
            }

            if (clienteId.HasValue)
            {
                sql.Append(" AND c.Id = @ClienteId");
                cmd.Parameters.AddWithValue("@ClienteId", clienteId.Value);
            }

            if (colaboradorId.HasValue)
            {
                sql.Append(" AND h.RealizadoPorColaboradorId = @ColaboradorId");
                cmd.Parameters.AddWithValue("@ColaboradorId", colaboradorId.Value);
            }

            if (dataInicio.HasValue)
            {
                sql.Append(" AND h.DataHoraAcao >= @DataInicio");
                cmd.Parameters.AddWithValue("@DataInicio", dataInicio.Value);
            }

            if (dataFim.HasValue)
            {
                sql.Append(" AND h.DataHoraAcao <= @DataFim");
                cmd.Parameters.AddWithValue("@DataFim", dataFim.Value);
            }

            sql.Append(" ORDER BY h.DataHoraAcao DESC;");
            cmd.CommandText = sql.ToString();

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new ProjetoHistoricoRelatorioResponse
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                    ProjetoTitulo = dr["ProjetoTitulo"]?.ToString() ?? string.Empty,
                    ClienteId = Convert.ToInt32(dr["ClienteId"]),
                    ClienteNome = dr["ClienteNome"]?.ToString() ?? string.Empty,
                    Tipo = Convert.ToString(dr["Tipo"])![0],
                    RealizadoPorColaboradorId = dr["RealizadoPorColaboradorId"] == DBNull.Value ? null : Convert.ToInt32(dr["RealizadoPorColaboradorId"]),
                    RealizadoPorColaboradorNome = dr["RealizadoPorColaboradorNome"] == DBNull.Value ? null : dr["RealizadoPorColaboradorNome"].ToString(),
                    DataHoraAcao = Convert.ToDateTime(dr["DataHoraAcao"]),
                    ClienteNomeFantasia = dr["ClienteNomeFantasia"] == DBNull.Value ? null : dr["ClienteNomeFantasia"].ToString(),
                });
            }

            return lista;
        }

        private static async Task InserirTarefasAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            int projetoId,
            IEnumerable<ProjetoTarefa> tarefas,
            int cadastradoPorColaboradorIdPadrao)
        {
            foreach (var tarefa in tarefas)
            {
                await using var cmd = connection.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = @"
                    INSERT INTO ProjetoTarefa
                    (ProjetoId, Titulo, Descricao, PrioridadeId, ColaboradorResponsavelId, DataHoraAtribuicao, EtapaId, SetorId, CadastradoPorColaboradorId, DataCadastro, TempoExecucaoValor, TempoExecucaoUnidade, TempoTesteValor, TempoTesteUnidade)
                    VALUES
                    (@ProjetoId, @Titulo, @Descricao, @PrioridadeId, @ColaboradorResponsavelId, @DataHoraAtribuicao, @EtapaId, @SetorId, @CadastradoPorColaboradorId, SYSDATETIME(), @TempoExecucaoValor, @TempoExecucaoUnidade, @TempoTesteValor, @TempoTesteUnidade);
                    SELECT CAST(SCOPE_IDENTITY() AS int);
                ";

                cmd.Parameters.AddWithValue("@ProjetoId", projetoId);
                cmd.Parameters.AddWithValue("@CadastradoPorColaboradorId", (object?)(tarefa.CadastradoPorColaboradorId ?? cadastradoPorColaboradorIdPadrao) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Titulo", tarefa.Titulo);
                cmd.Parameters.AddWithValue("@Descricao", (object?)tarefa.Descricao ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PrioridadeId", tarefa.PrioridadeId);
                cmd.Parameters.AddWithValue("@ColaboradorResponsavelId", (object?)tarefa.ColaboradorResponsavelId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@DataHoraAtribuicao", (object?)tarefa.DataHoraAtribuicao ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@EtapaId", (object?)tarefa.EtapaId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@SetorId", (object?)tarefa.SetorId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TempoExecucaoValor", (object?)tarefa.TempoExecucaoValor ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TempoExecucaoUnidade", (object?)tarefa.TempoExecucaoUnidade ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TempoTesteValor", (object?)tarefa.TempoTesteValor ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TempoTesteUnidade", (object?)tarefa.TempoTesteUnidade ?? DBNull.Value);

                var result = await cmd.ExecuteScalarAsync();
                tarefa.Id = Convert.ToInt32(result);
                tarefa.ProjetoId = projetoId;
            }
        }

        // Versao em lote: retorna as tarefas de todos os projetos agrupadas por
        // ProjetoId, com uma unica ida ao banco (evita o N+1 em ObterTodosAsync).
        private static async Task<Dictionary<int, List<ProjetoTarefa>>> ObterTarefasAgrupadasPorProjetoAsync(SqlConnection connection)
        {
            var mapa = new Dictionary<int, List<ProjetoTarefa>>();

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = $@"
                SELECT Id, ProjetoId, Titulo, Descricao, PrioridadeId, ColaboradorResponsavelId, DataHoraAtribuicao, EtapaId, DataHoraInicio, SetorId,
                       TempoExecucaoValor, TempoExecucaoUnidade, TempoTesteValor, TempoTesteUnidade,
                       (SELECT COUNT(*) FROM ProjetoTarefaAnexo WHERE TarefaId = pt.Id) AS QuantidadeAnexos,
                       {TarefaSql.StatusAtual("pt")} AS StatusAtual,
                       {TarefaSql.ElaboracaoJaIniciada("pt")} AS ElaboracaoJaIniciada,
                       CASE WHEN {TarefaSql.PassagemPelaElaboracao("pt.EtapaId")} THEN 1 ELSE 0 END AS EhEtapaElaboracao
                FROM ProjetoTarefa pt
                ORDER BY pt.ProjetoId, pt.Id;
            ";

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                var tarefa = new ProjetoTarefa
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                    Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                    Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                    PrioridadeId = Convert.ToInt32(dr["PrioridadeId"]),
                    ColaboradorResponsavelId = dr["ColaboradorResponsavelId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["ColaboradorResponsavelId"]),
                    DataHoraAtribuicao = dr["DataHoraAtribuicao"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraAtribuicao"]),
                    EtapaId = dr["EtapaId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["EtapaId"]),
                    DataHoraInicio = dr["DataHoraInicio"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraInicio"]),
                    SetorId = dr["SetorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["SetorId"]),
                    QuantidadeAnexos = Convert.ToInt32(dr["QuantidadeAnexos"]),
                    TempoExecucaoValor = dr["TempoExecucaoValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoExecucaoValor"]),
                    TempoExecucaoUnidade = dr["TempoExecucaoUnidade"] == DBNull.Value ? null : dr["TempoExecucaoUnidade"].ToString(),
                    TempoTesteValor = dr["TempoTesteValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoTesteValor"]),
                    TempoTesteUnidade = dr["TempoTesteUnidade"] == DBNull.Value ? null : dr["TempoTesteUnidade"].ToString(),
                    StatusAtual = dr["StatusAtual"].ToString() ?? "Ociosa",
                    ElaboracaoJaIniciada = Convert.ToBoolean(dr["ElaboracaoJaIniciada"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"])
                };

                if (!mapa.TryGetValue(tarefa.ProjetoId, out var bucket))
                {
                    bucket = new List<ProjetoTarefa>();
                    mapa[tarefa.ProjetoId] = bucket;
                }
                bucket.Add(tarefa);
            }

            return mapa;
        }

        private static async Task<IEnumerable<ProjetoTarefa>> ObterTarefasPorProjetoIdAsync(SqlConnection connection, int projetoId)
        {
            var tarefas = new List<ProjetoTarefa>();

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = $@"
                SELECT Id, ProjetoId, Titulo, Descricao, PrioridadeId, ColaboradorResponsavelId, DataHoraAtribuicao, EtapaId, DataHoraInicio, SetorId,
                       TempoExecucaoValor, TempoExecucaoUnidade, TempoTesteValor, TempoTesteUnidade,
                       (SELECT COUNT(*) FROM ProjetoTarefaAnexo WHERE TarefaId = pt.Id) AS QuantidadeAnexos,
                       {TarefaSql.StatusAtual("pt")} AS StatusAtual,
                       {TarefaSql.ElaboracaoJaIniciada("pt")} AS ElaboracaoJaIniciada,
                       CASE WHEN {TarefaSql.PassagemPelaElaboracao("pt.EtapaId")} THEN 1 ELSE 0 END AS EhEtapaElaboracao
                FROM ProjetoTarefa pt
                WHERE ProjetoId = @ProjetoId
                ORDER BY pt.Id;
            ";
            cmd.Parameters.AddWithValue("@ProjetoId", projetoId);

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                tarefas.Add(new ProjetoTarefa
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    ProjetoId = Convert.ToInt32(dr["ProjetoId"]),
                    Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                    Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                    PrioridadeId = Convert.ToInt32(dr["PrioridadeId"]),
                    ColaboradorResponsavelId = dr["ColaboradorResponsavelId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["ColaboradorResponsavelId"]),
                    DataHoraAtribuicao = dr["DataHoraAtribuicao"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraAtribuicao"]),
                    EtapaId = dr["EtapaId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(dr["EtapaId"]),
                    DataHoraInicio = dr["DataHoraInicio"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(dr["DataHoraInicio"]),
                    SetorId = dr["SetorId"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["SetorId"]),
                    QuantidadeAnexos = Convert.ToInt32(dr["QuantidadeAnexos"]),
                    TempoExecucaoValor = dr["TempoExecucaoValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoExecucaoValor"]),
                    TempoExecucaoUnidade = dr["TempoExecucaoUnidade"] == DBNull.Value ? null : dr["TempoExecucaoUnidade"].ToString(),
                    TempoTesteValor = dr["TempoTesteValor"] == DBNull.Value ? null : (int?)Convert.ToInt32(dr["TempoTesteValor"]),
                    TempoTesteUnidade = dr["TempoTesteUnidade"] == DBNull.Value ? null : dr["TempoTesteUnidade"].ToString(),
                    StatusAtual = dr["StatusAtual"].ToString() ?? "Ociosa",
                    ElaboracaoJaIniciada = Convert.ToBoolean(dr["ElaboracaoJaIniciada"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"])
                });
            }

            return tarefas;
        }

        public async Task<int> InserirAnexoAsync(DBContext dbContext, ProjetoTarefaAnexo anexo)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ProjetoTarefaAnexo
                (TarefaId, NomeOriginal, ContentType, Tamanho, DataUpload, EnviadoPorColaboradorId, Conteudo)
                VALUES
                (@TarefaId, @NomeOriginal, @ContentType, @Tamanho, @DataUpload, @EnviadoPorColaboradorId, @Conteudo);
                SELECT CAST(SCOPE_IDENTITY() AS int);
            ";
            cmd.Parameters.AddWithValue("@TarefaId", anexo.TarefaId);
            cmd.Parameters.AddWithValue("@NomeOriginal", anexo.NomeOriginal);
            cmd.Parameters.AddWithValue("@ContentType", anexo.ContentType);
            cmd.Parameters.AddWithValue("@Tamanho", anexo.Tamanho);
            cmd.Parameters.AddWithValue("@DataUpload", anexo.DataUpload);
            cmd.Parameters.AddWithValue("@EnviadoPorColaboradorId", anexo.EnviadoPorColaboradorId);
            cmd.Parameters.AddWithValue("@Conteudo", anexo.Conteudo);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<IEnumerable<ProjetoTarefaAnexo>> ObterAnexosTarefaAsync(DBContext dbContext, int tarefaId)
        {
            var lista = new List<ProjetoTarefaAnexo>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, TarefaId, NomeOriginal, ContentType, Tamanho, DataUpload, EnviadoPorColaboradorId
                FROM ProjetoTarefaAnexo
                WHERE TarefaId = @TarefaId
                ORDER BY DataUpload ASC;
            ";
            cmd.Parameters.AddWithValue("@TarefaId", tarefaId);

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                lista.Add(new ProjetoTarefaAnexo
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    TarefaId = Convert.ToInt32(dr["TarefaId"]),
                    NomeOriginal = dr["NomeOriginal"].ToString()!,
                    ContentType = dr["ContentType"].ToString()!,
                    Tamanho = Convert.ToInt64(dr["Tamanho"]),
                    DataUpload = Convert.ToDateTime(dr["DataUpload"]),
                    EnviadoPorColaboradorId = Convert.ToInt32(dr["EnviadoPorColaboradorId"])
                });
            }

            return lista;
        }

        public async Task<ProjetoTarefaAnexo?> ObterAnexoPorIdAsync(DBContext dbContext, int anexoId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, TarefaId, NomeOriginal, ContentType, Tamanho, DataUpload, EnviadoPorColaboradorId
                FROM ProjetoTarefaAnexo
                WHERE Id = @Id;
            ";
            cmd.Parameters.AddWithValue("@Id", anexoId);

            await using var dr = await cmd.ExecuteReaderAsync();
            if (!await dr.ReadAsync()) return null;

            return new ProjetoTarefaAnexo
            {
                Id = Convert.ToInt32(dr["Id"]),
                TarefaId = Convert.ToInt32(dr["TarefaId"]),
                NomeOriginal = dr["NomeOriginal"].ToString()!,
                ContentType = dr["ContentType"].ToString()!,
                Tamanho = Convert.ToInt64(dr["Tamanho"]),
                DataUpload = Convert.ToDateTime(dr["DataUpload"]),
                EnviadoPorColaboradorId = Convert.ToInt32(dr["EnviadoPorColaboradorId"])
            };
        }

        public async Task<byte[]?> ObterConteudoAnexoAsync(DBContext dbContext, int anexoId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Conteudo FROM ProjetoTarefaAnexo WHERE Id = @Id;";
            cmd.Parameters.AddWithValue("@Id", anexoId);

            var result = await cmd.ExecuteScalarAsync();
            return result is DBNull || result is null ? null : (byte[])result;
        }

        public async Task CopiarAnexosTarefaAsync(DBContext dbContext, int tarefaIdOriginal, int novaTarefaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ProjetoTarefaAnexo
                (TarefaId, NomeOriginal, ContentType, Tamanho, DataUpload, EnviadoPorColaboradorId, Conteudo)
                SELECT @NovaTarefaId, NomeOriginal, ContentType, Tamanho, DataUpload, EnviadoPorColaboradorId, Conteudo
                FROM ProjetoTarefaAnexo
                WHERE TarefaId = @TarefaIdOriginal;
            ";
            cmd.Parameters.AddWithValue("@NovaTarefaId", novaTarefaId);
            cmd.Parameters.AddWithValue("@TarefaIdOriginal", tarefaIdOriginal);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> DeletarAnexoAsync(DBContext dbContext, int anexoId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM ProjetoTarefaAnexo WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", anexoId);

            var linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task<bool> TarefaExisteAsync(DBContext dbContext, int tarefaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM ProjetoTarefa WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", tarefaId);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }

        public async Task<bool> AnexoAcessivelParaColaboradorAsync(DBContext dbContext, int anexoId, int colaboradorId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(1)
                FROM ProjetoTarefaAnexo a
                JOIN ProjetoTarefa t ON a.TarefaId = t.Id
                WHERE a.Id = @AnexoId
                AND (a.EnviadoPorColaboradorId = @ColaboradorId OR t.ColaboradorResponsavelId = @ColaboradorId);
            ";
            cmd.Parameters.AddWithValue("@AnexoId", anexoId);
            cmd.Parameters.AddWithValue("@ColaboradorId", colaboradorId);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }

        public async Task<ProjetoDocumentoResponse?> ObterDocumentoAsync(DBContext dbContext, int projetoId)
        {
            ProjetoDocumentoResponse? doc = null;

            await using var con = await dbContext.GetConnectionAsync();

            await using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT
                        p.Id,
                        p.Titulo,
                        p.Descricao,
                        p.DataCadastro,
                        p.Ativo,
                        p.Concluido,
                        col.Nome AS CadastradoPorNome,
                        c.Id    AS ClienteId,
                        c.Nome  AS ClienteNome,
                        c.Documento AS ClienteDocumento,
                        c.TipoPessoa AS ClienteTipoPessoa,
                        c.Email AS ClienteEmail,
                        c.Telefone AS ClienteTelefone,
                        c.Cidade AS ClienteCidade,
                        c.UF AS ClienteUf,
                        c.Logradouro AS ClienteLogradouro,
                        c.Bairro AS ClienteBairro,
                        c.Numero AS ClienteNumero,
                        c.CEP AS ClienteCep
                    FROM Projeto p
                    INNER JOIN Colaborador col ON p.CadastradoPorColaboradorId = col.Id
                    INNER JOIN Cliente c ON p.ClienteId = c.Id
                    WHERE p.Id = @ProjetoId;
                ";
                cmd.Parameters.AddWithValue("@ProjetoId", projetoId);

                await using var dr = await cmd.ExecuteReaderAsync();
                if (await dr.ReadAsync())
                {
                    doc = new ProjetoDocumentoResponse
                    {
                        Id = Convert.ToInt32(dr["Id"]),
                        Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                        Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                        DataCadastro = Convert.ToDateTime(dr["DataCadastro"]),
                        Ativo = Convert.ToBoolean(dr["Ativo"]),
                        Concluido = Convert.ToBoolean(dr["Concluido"]),
                        CadastradoPorNome = dr["CadastradoPorNome"]?.ToString() ?? string.Empty,
                        ClienteId = Convert.ToInt32(dr["ClienteId"]),
                        ClienteNome = dr["ClienteNome"]?.ToString() ?? string.Empty,
                        ClienteDocumento = dr["ClienteDocumento"]?.ToString() ?? string.Empty,
                        ClienteTipoPessoa = dr["ClienteTipoPessoa"]?.ToString() ?? string.Empty,
                        ClienteEmail = dr["ClienteEmail"] == DBNull.Value ? null : dr["ClienteEmail"].ToString(),
                        ClienteTelefone = dr["ClienteTelefone"] == DBNull.Value ? null : dr["ClienteTelefone"].ToString(),
                        ClienteCidade = dr["ClienteCidade"] == DBNull.Value ? null : dr["ClienteCidade"].ToString(),
                        ClienteUf = dr["ClienteUf"] == DBNull.Value ? null : dr["ClienteUf"].ToString(),
                        ClienteLogradouro = dr["ClienteLogradouro"] == DBNull.Value ? null : dr["ClienteLogradouro"].ToString(),
                        ClienteBairro = dr["ClienteBairro"] == DBNull.Value ? null : dr["ClienteBairro"].ToString(),
                        ClienteNumero = dr["ClienteNumero"] == DBNull.Value ? null : Convert.ToInt32(dr["ClienteNumero"]),
                        ClienteCep = dr["ClienteCep"] == DBNull.Value ? null : dr["ClienteCep"].ToString(),
                    };
                }
            }

            if (doc == null) return null;

            await using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT
                        pt.Id,
                        pt.Titulo,
                        pt.Descricao,
                        pr.Nome AS PrioridadeNome,
                        pr.Cor  AS PrioridadeCor,
                        col.Nome AS ColaboradorResponsavelNome,
                        e.Nome AS EtapaNome,
                        s.Nome AS SetorNome
                    FROM ProjetoTarefa pt
                    INNER JOIN Prioridade pr ON pt.PrioridadeId = pr.Id
                    LEFT JOIN Colaborador col ON pt.ColaboradorResponsavelId = col.Id
                    LEFT JOIN Etapa e ON pt.EtapaId = e.Id
                    LEFT JOIN Setor s ON pt.SetorId = s.Id
                    WHERE pt.ProjetoId = @ProjetoId
                    ORDER BY pr.Ordem, pt.Id;
                ";
                cmd.Parameters.AddWithValue("@ProjetoId", projetoId);

                await using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    doc.Tarefas.Add(new ProjetoDocumentoTarefaResponse
                    {
                        Id = Convert.ToInt32(dr["Id"]),
                        Titulo = dr["Titulo"]?.ToString() ?? string.Empty,
                        Descricao = dr["Descricao"] == DBNull.Value ? null : dr["Descricao"].ToString(),
                        PrioridadeNome = dr["PrioridadeNome"]?.ToString() ?? string.Empty,
                        PrioridadeCor = dr["PrioridadeCor"] == DBNull.Value ? null : dr["PrioridadeCor"].ToString(),
                        ColaboradorResponsavelNome = dr["ColaboradorResponsavelNome"] == DBNull.Value ? null : dr["ColaboradorResponsavelNome"].ToString(),
                        EtapaNome = dr["EtapaNome"] == DBNull.Value ? null : dr["EtapaNome"].ToString(),
                        SetorNome = dr["SetorNome"] == DBNull.Value ? null : dr["SetorNome"].ToString(),
                    });
                }
            }

            return doc;
        }
    }
}
