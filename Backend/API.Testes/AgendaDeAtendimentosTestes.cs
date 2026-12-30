using System.Text.Json.Nodes;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>
    /// A busca da agenda de Atendimentos pela API (issue #55), com o período que a tela manda (periodoDaSemana, em
    /// Frontend/src/app/atendimentos/utils/semana.js). Precisa do Docker (ou de ASMTASKS_TESTES_SQL).
    /// </summary>
    [Collection(ColecaoDoBanco.Nome)]
    [Trait(ConfiguracaoDeTeste.Categoria, ConfiguracaoDeTeste.Banco)]
    public class AgendaDeAtendimentosTestes(BancoDeTeste banco) : TesteDeBanco(banco)
    {
        [Fact(DisplayName = "M01-111 · o atendimento de segunda à 01:00 vem na semana dessa segunda, e não na anterior")]
        public async Task SegundaDeMadrugada()
        {
            var cadastro = await MontarAsync(JsonNode.Parse("""
                { "atendimentos": {
                    "domingo": { "colaboradores": ["bia"], "status": "A", "inicio": "2026-11-08T23:00:00", "fim": "2026-11-08T23:30:00" },
                    "segunda": { "colaboradores": ["bia"], "status": "A", "inicio": "2026-11-09T01:00:00", "fim": "2026-11-09T01:30:00" } } }
                """)!.AsObject());

            Assert.Equal(["domingo"], await LerAsync(cadastro, "2026-11-02T00:00:00", "2026-11-08T23:59:59"));
            Assert.Equal(["segunda"], await LerAsync(cadastro, "2026-11-09T00:00:00", "2026-11-15T23:59:59"));
        }

        private async Task<IEnumerable<string?>> LerAsync(CadastroMontado cadastro, string inicio, string fim)
        {
            var texto = await ClientePara(cadastro, "adm").GetStringAsync(
                $"/api/atendimentos?dataInicio={inicio}&dataFim={fim}", TestContext.Current.CancellationToken);
            return JsonNode.Parse(texto)!.AsArray().Select(a => cadastro.ChaveDoAtendimento(a!["id"]!.GetValue<int>()));
        }
    }
}
