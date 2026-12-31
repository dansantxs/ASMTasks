using API.Regras;
using API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace API.Testes.Infra
{
    /// <summary>
    /// A API em processo (ADR 0002, item 5). O Program.cs lê StringConexao e Jwt:Key no topo, antes
    /// de qualquer ajuste do factory; por isso os dois vêm de variável de ambiente do processo,
    /// definida antes de criar o host. Os serviços em segundo plano (notificação de atendimento e
    /// sessão expirada) são removidos.
    /// </summary>
    public sealed class ApiDeTeste : WebApplicationFactory<Program>
    {
        /// <summary>O dia de hoje para a API; o teste o fixa com quando.hoje.</summary>
        public RelogioDeTeste Relogio { get; } = new();

        private static readonly Type[] _servicosEmSegundoPlano =
        [
            typeof(AtendimentoNotificacaoBackgroundService),
            typeof(PausaAutomaticaBackgroundService)
        ];

        public ApiDeTeste(string stringConexao)
        {
            Environment.SetEnvironmentVariable("StringConexao", stringConexao);
            Environment.SetEnvironmentVariable("Jwt__Key", ConfiguracaoDeTeste.ChaveJwt);
            Environment.SetEnvironmentVariable("Jwt__Issuer", ConfiguracaoDeTeste.EmissorJwt);
            Environment.SetEnvironmentVariable("Jwt__Audience", ConfiguracaoDeTeste.AudienciaJwt);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Ambiente próprio: sem appsettings.Development.json nem user-secrets de quem desenvolve.
            builder.UseEnvironment("Testes");
            builder.ConfigureTestServices(servicos =>
            {
                var remover = servicos
                    .Where(d => d.ServiceType == typeof(IHostedService)
                                && d.ImplementationType != null
                                && _servicosEmSegundoPlano.Contains(d.ImplementationType))
                    .ToList();
                foreach (var descritor in remover)
                    servicos.Remove(descritor);
                servicos.AddSingleton<IRelogio>(Relogio);
            });
        }
    }
}
