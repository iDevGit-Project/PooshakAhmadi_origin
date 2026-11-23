using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.Orders.Interfaces;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace PooshakAhmadi.Infrastructure.Orders
{
    public sealed partial class OrderService: IOrderService
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly IServiceScopeFactory _scopeFactory;


        // ==========================================
        // Constructor
        // ==========================================

        public OrderService(
            IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory
                ?? throw new ArgumentNullException(
                    nameof(scopeFactory));
        }

        // ==========================================
        // Execute Atomic Database Operation
        // ==========================================

        private async Task<T> ExecuteWriteAsync<T>(
            Func<ApplicationDbContext,
                 CancellationToken,
                 Task<T>> operation,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operation);

            await using var strategyScope =
                _scopeFactory.CreateAsyncScope();

            var strategyDb = strategyScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var strategy =
                strategyDb.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync<T>(
                async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    await using var transaction =
                        await db.Database.BeginTransactionAsync(
                            IsolationLevel.Serializable,
                            cancellationToken);

                    var result = await operation(
                        db,
                        cancellationToken);

                    await transaction.CommitAsync(
                        cancellationToken);

                    return result;
                });
        }
    }
}
