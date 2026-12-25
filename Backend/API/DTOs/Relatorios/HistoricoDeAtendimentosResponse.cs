using API.DTOs.Atendimentos;

namespace API.DTOs.Relatorios
{
    /// <summary>O Histórico de Atendimentos: as duas visões da tela, da mesma leitura do banco.</summary>
    public class HistoricoDeAtendimentosResponse
    {
        /// <summary>Visão Detalhada: os eventos, do mais recente para o mais antigo.</summary>
        public List<AtendimentoHistoricoRelatorioResponse> Registros { get; set; } = [];

        /// <summary>Visão Agrupada: os atendimentos concluídos, com as linhas de cada um.</summary>
        public List<ItemDoRelatorioResponse> Itens { get; set; } = [];
    }
}
