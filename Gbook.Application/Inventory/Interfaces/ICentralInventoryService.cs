using PooshakAhmadi.Application.Inventory.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Interfaces
{
    public interface ICentralInventoryService
    {
        // ==========================================
        // Read Inventory Balance
        // ==========================================

        Task<InventoryBalanceResult> GetBalanceAsync(
            int warehouseInventoryId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<InventoryBalanceResult>>
            GetProductInventoryAsync(
                int productVariantId,
                CancellationToken cancellationToken = default);


        // ==========================================
        // Stock Operations
        // ==========================================

        Task<StockOperationResult> IncreaseStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<StockOperationResult> DecreaseStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<StockOperationResult> AdjustStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Bulk Stock Operations
        // ==========================================

        Task<IReadOnlyList<StockOperationResult>>
            ExecuteBulkStockOperationAsync(
                BulkStockOperationRequest request,
                int actorUserId,
                CancellationToken cancellationToken = default);


        // ==========================================
        // Inventory Reservation
        // ==========================================

        Task<InventoryReservationResult> ReserveAsync(
            InventoryReservationRequest request,
            int? actorUserId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<InventoryReservationResult>>
            ReserveGroupAsync(
                ReservationGroupRequest request,
                int? actorUserId = null,
                CancellationToken cancellationToken = default);


        // ==========================================
        // Reservation Completion
        // ==========================================

        Task<InventoryReservationResult> ReleaseReservationAsync(
            ReservationCompletionRequest request,
            int? actorUserId = null,
            CancellationToken cancellationToken = default);

        Task<InventoryReservationResult> CancelReservationAsync(
            ReservationCompletionRequest request,
            int? actorUserId = null,
            CancellationToken cancellationToken = default);

        Task<InventoryReservationResult> CommitReservationAsync(
            ReservationCompletionRequest request,
            int? actorUserId = null,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Atomic Order Reservation Completion
        // ==========================================

        Task<IReadOnlyList<InventoryReservationResult>>
            CommitReservationGroupAsync(
                Guid reservationGroupId,
                Guid operationGroupId,
                CancellationToken cancellationToken = default);


        // ==========================================
        // Reservation Expiration
        // ==========================================

        Task<int> ExpireReservationsAsync(
            CancellationToken cancellationToken = default);

        // ==========================================
        // Central Pricing Operations
        // ==========================================

        Task<PriceChangeResult> ChangePriceAsync(
            PriceChangeRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Bulk Pricing Operations
        // ==========================================

        Task<IReadOnlyList<PriceChangeResult>>
            ExecuteBulkPriceChangeAsync(
                BulkPriceChangeRequest request,
                int actorUserId,
                CancellationToken cancellationToken = default);

        // ==========================================
        // Warehouse Inventory Initialization
        // ==========================================

        Task<InventoryBalanceResult> InitializeInventoryAsync(
            InitializeInventoryRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Default Warehouse Management
        // ==========================================

        Task SetDefaultWarehouseAsync(
            SetDefaultWarehouseRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Online Order Fulfillment
        // ==========================================

        Task<FulfillmentResult> SelectFulfillmentWarehouseAsync(
            FulfillmentRequest request,
            CancellationToken cancellationToken = default);
    }
}
