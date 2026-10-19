using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ofertownia.Offers.Expiration;

/// <summary>Runs <see cref="OfferExpiration"/> right after start and then every <c>Expiration:IntervalSeconds</c>.</summary>
public sealed class OfferExpirationJob(
    IServiceScopeFactory scopeFactory,
    IOptions<ExpirationOptions> options,
    TimeProvider time,
    ILogger<OfferExpirationJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalSeconds), time);

        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<OfferExpiration>().ExpireDueOffersAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Offer expiration run failed");
        }
    }
}
