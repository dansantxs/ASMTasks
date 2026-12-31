namespace API.Services
{
    public class PausaAutomaticaBackgroundService : BackgroundService
    {
        private static readonly TimeSpan IntervaloExecucao = TimeSpan.FromSeconds(60);

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PausaAutomaticaBackgroundService> _logger;

        public PausaAutomaticaBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<PausaAutomaticaBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<PausaAutomaticaProcessor>();
                    var tarefasPausadas = await processor.ProcessarAsync(DateTime.Now, stoppingToken);

                    if (tarefasPausadas > 0)
                    {
                        _logger.LogInformation(
                            "A pausa automatica pausou {Quantidade} tarefa(s).",
                            tarefasPausadas);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro durante a pausa automatica periodica.");
                }

                try
                {
                    await Task.Delay(IntervaloExecucao, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
