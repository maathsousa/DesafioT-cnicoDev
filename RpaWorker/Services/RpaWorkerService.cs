using RpaWorker.Data;
using RpaWorker.Services;

namespace RpaWorker.Services;

public class RpaWorkerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CotacaoService _cotacaoService;
    private readonly ILogger<RpaWorkerService> _logger;

    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(5);

    public RpaWorkerService(
        IServiceScopeFactory scopeFactory,
        CotacaoService cotacaoService,
        ILogger<RpaWorkerService> logger)
    {
        _scopeFactory = scopeFactory;
        _cotacaoService = cotacaoService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RPA Worker iniciado. Coleta a cada {Intervalo}.", Intervalo);

        while (!stoppingToken.IsCancellationRequested)
        {
            await ColetarEPersistirAsync();
            await Task.Delay(Intervalo, stoppingToken);
        }
    }

    private async Task ColetarEPersistirAsync()
    {
        var cotacoes = await _cotacaoService.ObterCotacoesAsync();

        if (!cotacoes.Any()) return;

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Cotacoes.AddRangeAsync(cotacoes);
        await db.SaveChangesAsync();

        _logger.LogInformation("{Count} cotações salvas em {Hora}.", cotacoes.Count, DateTime.UtcNow);
    }
}
