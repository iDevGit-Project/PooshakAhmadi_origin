#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record ReservationCompletionRequest
    {
        // ==========================================
        // Reservation Identification
        // ==========================================

        public int ReservationId { get; init; }


        // ==========================================
        // Operation Identification
        // ==========================================

        public Guid OperationId { get; init; }


        // ==========================================
        // Concurrency
        // ==========================================

        public byte[] ExpectedRowVersion { get; init; }
            = Array.Empty<byte>();


        // ==========================================
        // Completion Information
        // ==========================================

        public string? Reason { get; init; }
    }
}
