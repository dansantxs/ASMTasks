using API.DB;
using API.DB.DAOs;
using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class Etapa
    {
        private static readonly EtapasDAO _etapasDAO = new EtapasDAO();

        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public bool Ativo { get; set; } = true;
        public int Ordem { get; set; } = 0;
        public bool EhEtapaFinal { get; set; } = false;
        public bool EhEtapaTeste { get; set; } = false;
        /// <summary>ETP-22: a etapa de elaboração é a que tem esta marcação.</summary>
        public bool EhEtapaElaboracao { get; set; } = false;

        public async Task<int> CriarAsync(DBContext dbContext)
        {
            if (string.IsNullOrWhiteSpace(Nome))
                throw new ValidationException("O nome da etapa é obrigatório.");

            if (await _etapasDAO.VerificarExistenciaPorNomeAsync(dbContext, Nome))
                throw new ValidationException("Já existe uma etapa com esse nome.");

            ConferirMarcacoes();

            Ativo = true;

            if (EhEtapaFinal)
                await _etapasDAO.DesmarcarEtapaFinalAsync(dbContext, null);

            if (EhEtapaTeste)
                await _etapasDAO.DesmarcarEtapaTesteAsync(dbContext, null);

            if (EhEtapaElaboracao)
                await _etapasDAO.DesmarcarEtapaElaboracaoAsync(dbContext, null);

            return await _etapasDAO.CriarAsync(dbContext, this);
        }

        public async Task AtualizarAsync(DBContext dbContext)
        {
            if (string.IsNullOrWhiteSpace(Nome))
                throw new ValidationException("O nome da etapa é obrigatório.");

            if (await _etapasDAO.VerificarExistenciaPorNomeAsync(dbContext, Nome, Id))
                throw new ValidationException("Já existe outra etapa com esse nome.");

            ConferirMarcacoes();

            if (EhEtapaFinal)
                await _etapasDAO.DesmarcarEtapaFinalAsync(dbContext, Id);

            if (EhEtapaTeste)
                await _etapasDAO.DesmarcarEtapaTesteAsync(dbContext, Id);

            if (EhEtapaElaboracao)
                await _etapasDAO.DesmarcarEtapaElaboracaoAsync(dbContext, Id);

            var atualizado = await _etapasDAO.AtualizarAsync(dbContext, this);
            if (!atualizado)
                throw new ValidationException("Etapa não encontrada.");
        }

        // ETP-22. Vem antes de desmarcar as outras etapas: na recusa, nada muda.
        private void ConferirMarcacoes()
        {
            if (EhEtapaElaboracao && EhEtapaFinal)
                throw new ValidationException("A etapa de elaboração não pode ser também a etapa final.");

            if (EhEtapaElaboracao && EhEtapaTeste)
                throw new ValidationException("A etapa de elaboração não pode ser também a etapa de teste.");
        }

        public async Task InativarAsync(DBContext dbContext)
        {
            var inativado = await _etapasDAO.InativarAsync(dbContext, Id);
            if (!inativado)
                throw new ValidationException("Etapa não encontrada.");
        }

        public async Task ReativarAsync(DBContext dbContext)
        {
            var reativado = await _etapasDAO.ReativarAsync(dbContext, Id);
            if (!reativado)
                throw new ValidationException("Etapa não encontrada.");
        }

        public static async Task<IEnumerable<Etapa>> ObterTodosAsync(DBContext dbContext)
        {
            return await _etapasDAO.ObterTodosAsync(dbContext);
        }

        public static async Task<Etapa?> ObterPorIdAsync(DBContext dbContext, int id)
        {
            return await _etapasDAO.ObterPorIdAsync(dbContext, id);
        }
    }
}