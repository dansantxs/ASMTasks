using System.Globalization;
using API.Regras;

namespace API.Testes.Infra
{
    /// <summary>O relógio da API de teste: o dia de quando.hoje ou, sem ele, o de verdade.</summary>
    public sealed class RelogioDeTeste : IRelogio
    {
        private DateTime? _dia;

        public DateTime Hoje => _dia ?? DateTime.Today;

        /// <summary>'AAAA-MM-DD'; null volta ao dia de verdade.</summary>
        public void Fixar(string? dia) => _dia = dia == null ? null : Dia(dia);

        public static DateTime Dia(string dia) => DateTime.ParseExact(dia, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
