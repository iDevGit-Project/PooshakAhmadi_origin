using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Infrastructure.Pricing;

namespace PooshakAhmadi.Web.Services
{
    public sealed class SmartPricingReconciliationWorker
        : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly SmartPricingOptions _options;

        private readonly ILogger<SmartPricingReconciliationWorker>
            _logger;

        // ==========================================
        // Constructor
        // ==========================================

        public SmartPricingReconciliationWorker(
            IServiceScopeFactory scopeFactory,
            SmartPricingOptions options,
            ILogger<SmartPricingReconciliationWorker> logger)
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
            if (!_options.EnableBackgroundReconciliation)
            {
                return;
            }

            TimeSpan interval =
                _options.ReconciliationInterval <
                    TimeSpan.FromSeconds(30)

                    ? TimeSpan.FromSeconds(30)

                    : _options.ReconciliationInterval;

            int pageSize = Math.Clamp(
                _options.PageSize,
                1,
                500);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SweepAsync(
                        pageSize,
                        stoppingToken);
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
                        "Smart pricing reconciliation sweep failed.");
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

        // ==========================================
        // Process Products In Batches
        // ==========================================

        private async Task SweepAsync(
            int pageSize,
            CancellationToken ct)
        {
            int lastId = 0;

            while (!ct.IsCancellationRequested)
            {
                int[] productIds;

                await using (
                    var scope = _scopeFactory.CreateAsyncScope())
                {
                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    productIds = await db.ProductVariants
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .Where(v => v.ProductId > lastId)
                        .Select(v => v.ProductId)
                        .Distinct()
                        .OrderBy(id => id)
                        .Take(pageSize)
                        .ToArrayAsync(ct);
                }

                if (productIds.Length == 0)
                {
                    return;
                }

                foreach (int productId in productIds)
                {
                    ct.ThrowIfCancellationRequested();

                    try
                    {
                        await using var scope =
                            _scopeFactory.CreateAsyncScope();

                        var engine = scope.ServiceProvider
                            .GetRequiredService<
                                IInventoryBasedPricingEngine>();

                        await engine.EvaluateProductAsync(
                            productId,
                            ct);
                    }
                    catch (OperationCanceledException)
                        when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Smart pricing reconciliation failed " +
                            "for ProductId={ProductId}.",
                            productId);
                    }

                    lastId = productId;
                }
            }
        }
    }
}
