using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Infrastructure.Inventory;

namespace PooshakAhmadi.Web.Services
{
    public sealed class InventoryReservationExpirationWorker
        : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly InventoryReservationOptions _options;

        private readonly ILogger<
            InventoryReservationExpirationWorker> _logger;


        // ==========================================
        // Constructor
        // ==========================================

        public InventoryReservationExpirationWorker(
            IServiceScopeFactory scopeFactory,
            InventoryReservationOptions options,
            ILogger<InventoryReservationExpirationWorker> logger)
        {
            _scopeFactory = scopeFactory;

            _options = options;

            _logger = logger;
        }


        // ==========================================
        // Background Execution
        // ==========================================

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            if (!_options.EnableBackgroundExpiration)
                return;

            TimeSpan interval =
                _options.ExpirationCheckInterval <
                    TimeSpan.FromSeconds(30)

                    ? TimeSpan.FromSeconds(30)

                    : _options.ExpirationCheckInterval;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var service = scope.ServiceProvider
                        .GetRequiredService<
                            ICentralInventoryService>();

                    int count =
                        await service.ExpireReservationsAsync(
                            stoppingToken);

                    if (count > 0)
                    {
                        _logger.LogInformation(
                            "{Count} inventory reservations expired.",
                            count);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Inventory reservation expiration failed.");
                }

                try
                {
                    await Task.Delay(
                        interval,
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }
}
