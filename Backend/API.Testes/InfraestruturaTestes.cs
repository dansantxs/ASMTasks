using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using API.Testes.Infra;

namespace API.Testes
{
    /// <summary>Infraestrutura dos testes que dá para conferir sem banco (ADR 0002, item 7, último parágrafo).</summary>
    public class InfraestruturaTestes
    {
        [Fact(DisplayName = "M01-01 · o schema.sql vira lotes sem o preâmbulo do CREATE DATABASE e sem o USE [master]")]
        public void SchemaSemPreambulo()
        {
            var lotes = EsquemaDoBanco.LerLotes();

            Assert.NotEmpty(lotes);
            Assert.DoesNotContain(lotes, l => l.Contains("CREATE DATABASE", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(lotes, l => l.Contains("ALTER DATABASE", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(lotes, l => l.Contains("USE [", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(lotes, l => l.Contains("MSSQL17", StringComparison.OrdinalIgnoreCase));
            var tabelas = EsquemaDoBanco.Tabelas(lotes);
            Assert.Contains("ProjetoTarefa", tabelas);
            Assert.Contains("ProjetoTarefaHistorico", tabelas);
            Assert.Contains("Etapa", tabelas);
        }

        [Fact(DisplayName = "M01-01 · o token de teste traz as claims do login e vale com os parâmetros da API")]
        public void TokenDeTesteValido()
        {
            var token = TokenDeTeste.Gerar(usuarioId: 7, colaboradorId: 3, colaboradorNome: "Caio", ehAdministrador: false, login: "caio");

            var principal = new JwtSecurityTokenHandler().ValidateToken(token, TokenDeTeste.ParametrosDaApi(), out _);

            Assert.Equal("7", principal.FindFirstValue(ClaimTypes.NameIdentifier));
            Assert.Equal("3", principal.FindFirstValue("colaboradorId"));
            Assert.Equal("false", principal.FindFirstValue("ehAdministrador"));
            Assert.Equal("Caio", principal.FindFirstValue("colaboradorNome"));
        }

        [Fact(DisplayName = "M01-02 · o CI do backend roda dotnet test depois do build e dispara em todo PR")]
        public void CiDoBackendRodaOsTestes()
        {
            var workflow = File.ReadAllText(Caminhos.NoRepositorio(".github", "workflows", "backend-ci.yml"));

            var build = workflow.IndexOf("run: dotnet build Backend/ASMTasks-Backend.sln", StringComparison.Ordinal);
            var teste = workflow.IndexOf("run: dotnet test Backend/ASMTasks-Backend.sln", StringComparison.Ordinal);
            Assert.True(build >= 0, "o workflow não tem o passo de build");
            Assert.True(teste > build, "o workflow não roda dotnet test depois do build");
            Assert.DoesNotContain("--filter", workflow);
            // Todo PR dispara o check (o ruleset da main o exige): o pull_request não tem filtro de
            // pastas. O push continua filtrado por Backend/** e Testes/**.
            Assert.Matches(new System.Text.RegularExpressions.Regex(@"^  pull_request:\s*$", System.Text.RegularExpressions.RegexOptions.Multiline), workflow);
            Assert.DoesNotMatch(@"pull_request:\s*\n\s+paths:", workflow);
            Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(workflow, @"- 'Testes/\*\*'").Count);
            Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(workflow, @"- 'Backend/\*\*'").Count);
            Assert.DoesNotContain("continue-on-error", workflow);
        }
    }
}
