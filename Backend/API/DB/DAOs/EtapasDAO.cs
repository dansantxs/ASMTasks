using API.Models;

namespace API.DB.DAOs
{
    public class EtapasDAO
    {
        public async Task<int> CriarAsync(DBContext dbContext, Etapa etapa)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Etapa (Nome, Descricao, Ativo, Ordem, EhEtapaFinal, EhEtapaTeste, EhEtapaElaboracao)
                VALUES (@Nome, @Descricao, @Ativo, @Ordem, @EhEtapaFinal, @EhEtapaTeste, @EhEtapaElaboracao);
                SELECT CAST(SCOPE_IDENTITY() AS int);
            ";

            cmd.Parameters.AddWithValue("@Nome", etapa.Nome);
            cmd.Parameters.AddWithValue("@Descricao", (object?)etapa.Descricao ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ativo", etapa.Ativo);
            cmd.Parameters.AddWithValue("@Ordem", etapa.Ordem);
            cmd.Parameters.AddWithValue("@EhEtapaFinal", etapa.EhEtapaFinal);
            cmd.Parameters.AddWithValue("@EhEtapaTeste", etapa.EhEtapaTeste);
            cmd.Parameters.AddWithValue("@EhEtapaElaboracao", etapa.EhEtapaElaboracao);

            var result = await cmd.ExecuteScalarAsync();
            etapa.Id = Convert.ToInt32(result);

            return etapa.Id;
        }

        public async Task<bool> AtualizarAsync(DBContext dbContext, Etapa etapa)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"UPDATE Etapa
                                SET Nome = @Nome, Descricao = @Descricao, Ordem = @Ordem, EhEtapaFinal = @EhEtapaFinal, EhEtapaTeste = @EhEtapaTeste, EhEtapaElaboracao = @EhEtapaElaboracao
                                WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", etapa.Id);
            cmd.Parameters.AddWithValue("@Nome", etapa.Nome);
            cmd.Parameters.AddWithValue("@Descricao", (object?)etapa.Descricao ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ordem", etapa.Ordem);
            cmd.Parameters.AddWithValue("@EhEtapaFinal", etapa.EhEtapaFinal);
            cmd.Parameters.AddWithValue("@EhEtapaTeste", etapa.EhEtapaTeste);
            cmd.Parameters.AddWithValue("@EhEtapaElaboracao", etapa.EhEtapaElaboracao);

            int linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task DesmarcarEtapaFinalAsync(DBContext dbContext, int? excluirId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Etapa SET EhEtapaFinal = 0 WHERE EhEtapaFinal = 1 AND (@ExcluirId IS NULL OR Id <> @ExcluirId)";
            cmd.Parameters.AddWithValue("@ExcluirId", (object?)excluirId ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DesmarcarEtapaTesteAsync(DBContext dbContext, int? excluirId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Etapa SET EhEtapaTeste = 0 WHERE EhEtapaTeste = 1 AND (@ExcluirId IS NULL OR Id <> @ExcluirId)";
            cmd.Parameters.AddWithValue("@ExcluirId", (object?)excluirId ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DesmarcarEtapaElaboracaoAsync(DBContext dbContext, int? excluirId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Etapa SET EhEtapaElaboracao = 0 WHERE EhEtapaElaboracao = 1 AND (@ExcluirId IS NULL OR Id <> @ExcluirId)";
            cmd.Parameters.AddWithValue("@ExcluirId", (object?)excluirId ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> InativarAsync(DBContext dbContext, int id)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Etapa SET Ativo = 0 WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", id);

            int linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task<bool> ReativarAsync(DBContext dbContext, int id)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Etapa SET Ativo = 1 WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", id);

            int linhas = await cmd.ExecuteNonQueryAsync();
            return linhas > 0;
        }

        public async Task<bool> VerificarExistenciaPorNomeAsync(DBContext dbContext, string nome, int? id = null)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"SELECT COUNT(1) FROM Etapa 
                                WHERE Nome = @Nome AND (@Id IS NULL OR Id <> @Id)";
            cmd.Parameters.AddWithValue("@Nome", nome);
            cmd.Parameters.AddWithValue("@Id", (object?)id ?? DBNull.Value);

            var result = await cmd.ExecuteScalarAsync();
            int count = Convert.ToInt32(result);

            return count > 0;
        }

        public async Task<IEnumerable<Etapa>> ObterTodosAsync(DBContext dbContext)
        {
            var etapaes = new List<Etapa>();

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id, Nome, Descricao, Ativo, Ordem, EhEtapaFinal, EhEtapaTeste, EhEtapaElaboracao FROM Etapa ORDER BY EhEtapaFinal, Ordem, Id";

            await using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                var etapa = new Etapa
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    Nome = dr["Nome"].ToString()!,
                    Descricao = dr["Descricao"]?.ToString(),
                    Ativo = Convert.ToBoolean(dr["Ativo"]),
                    Ordem = Convert.ToInt32(dr["Ordem"]),
                    EhEtapaFinal = Convert.ToBoolean(dr["EhEtapaFinal"]),
                    EhEtapaTeste = Convert.ToBoolean(dr["EhEtapaTeste"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"])
                };
                etapaes.Add(etapa);
            }

            return etapaes;
        }

        public async Task<Etapa?> ObterPorIdAsync(DBContext dbContext, int id)
        {
            Etapa? etapa = null;

            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id, Nome, Descricao, Ativo, Ordem, EhEtapaFinal, EhEtapaTeste, EhEtapaElaboracao FROM Etapa WHERE Id = @Id";
            cmd.Parameters.AddWithValue("@Id", id);

            await using var dr = await cmd.ExecuteReaderAsync();
            if (await dr.ReadAsync())
            {
                etapa = new Etapa
                {
                    Id = Convert.ToInt32(dr["Id"]),
                    Nome = dr["Nome"].ToString()!,
                    Descricao = dr["Descricao"]?.ToString(),
                    Ativo = Convert.ToBoolean(dr["Ativo"]),
                    Ordem = Convert.ToInt32(dr["Ordem"]),
                    EhEtapaFinal = Convert.ToBoolean(dr["EhEtapaFinal"]),
                    EhEtapaTeste = Convert.ToBoolean(dr["EhEtapaTeste"]),
                    EhEtapaElaboracao = Convert.ToBoolean(dr["EhEtapaElaboracao"])
                };
            }

            return etapa;
        }

        public async Task ReordenarAsync(DBContext dbContext, IEnumerable<(int Id, int Ordem)> itens)
        {
            await using var con = await dbContext.GetConnectionAsync();
            foreach (var (id, ordem) in itens)
            {
                await using var cmd = con.CreateCommand();
                cmd.CommandText = "UPDATE Etapa SET Ordem = @Ordem WHERE Id = @Id";
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Ordem", ordem);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task<bool> VerificarTarefasAtivasAsync(DBContext dbContext, int etapaId)
        {
            await using var con = await dbContext.GetConnectionAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(1)
                FROM ProjetoTarefa pt
                INNER JOIN Projeto p ON p.Id = pt.ProjetoId
                WHERE pt.EtapaId = @EtapaId AND p.Ativo = 1";
            cmd.Parameters.AddWithValue("@EtapaId", etapaId);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }
    }
}