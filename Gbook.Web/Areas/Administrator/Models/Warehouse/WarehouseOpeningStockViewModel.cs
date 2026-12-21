using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// مدل ثبت موجودی افتتاحیه یک SKU در انبار.
    ///
    /// عملیات افتتاحیه فقط یک بار برای هر رکورد
    /// WarehouseInventory مجاز است.
    ///
    /// ثبت نهایی از طریق ICentralInventoryService
    /// و متد IncreaseStockAsync انجام می‌شود.
    /// </summary>
    public sealed class WarehouseOpeningStockViewModel : IValidatableObject
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        [Display(Name = "رکورد موجودی انبار")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "انتخاب رکورد موجودی انبار الزامی است.")]
        public int WarehouseInventoryId { get; set; }


        // ==========================================
        // Operation Identification
        // ==========================================

        [Required(ErrorMessage = "شناسه عملیات الزامی است.")]
        public Guid OperationId { get; set; } = Guid.NewGuid();


        // ==========================================
        // Opening Stock Quantity
        // ==========================================

        [Display(Name = "تعداد موجودی افتتاحیه")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "تعداد موجودی افتتاحیه باید بیشتر از صفر باشد.")]
        public int Quantity { get; set; }


        // ==========================================
        // Unit Cost
        // ==========================================

        [Display(Name = "بهای تأمین هر واحد (تومان)")]
        [Range(
            typeof(decimal),
            "0",
            "9999999999999999.99",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "بهای تأمین واردشده نامعتبر است.")]
        public decimal? UnitCost { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        [Display(Name = "شماره سند افتتاحیه")]
        [StringLength(
            150,
            ErrorMessage = "شماره سند نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? ReferenceNumber { get; set; }
#nullable restore annotations


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        [Required(ErrorMessage = "نسخه اطلاعات موجودی الزامی است.")]
        [Display(Name = "نسخه رکورد موجودی")]
        public string ExpectedRowVersion { get; set; }
            = string.Empty;


        // ==========================================
        // Additional Information
        // ==========================================

        [Display(Name = "شرح عملیات")]
        [StringLength(
            2000,
            ErrorMessage = "شرح عملیات نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        [Display(Name = "یادداشت داخلی")]
        [StringLength(
            2000,
            ErrorMessage = "یادداشت داخلی نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Cross-Field Validation
        // ==========================================

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            // ======================================
            // OperationId
            // ======================================

            if (OperationId == Guid.Empty)
            {
                yield return new ValidationResult(
                    "شناسه عملیات افتتاحیه معتبر نیست.",
                    new[] { nameof(OperationId) });
            }


            // ======================================
            // UnitCost Precision
            // ======================================

            if (UnitCost.HasValue)
            {
                decimal cost = UnitCost.Value;

                if (decimal.Round(cost, 2) != cost)
                {
                    yield return new ValidationResult(
                        "بهای تأمین حداکثر می‌تواند دو رقم اعشار داشته باشد.",
                        new[] { nameof(UnitCost) });
                }
            }


            // ======================================
            // RowVersion
            // ======================================

            if (string.IsNullOrWhiteSpace(ExpectedRowVersion))
            {
                yield return new ValidationResult(
                    "نسخه رکورد موجودی الزامی است.",
                    new[] { nameof(ExpectedRowVersion) });

                yield break;
            }

            // ======================================
            // Decode RowVersion
            // ======================================

#nullable enable annotations
            byte[]? rowVersion = null;
#nullable restore annotations

            bool isValidBase64 = true;

            try
            {
                rowVersion = Convert.FromBase64String(
                    ExpectedRowVersion);
            }
            catch (FormatException)
            {
                isValidBase64 = false;
            }

            // ======================================
            // Validate Base64 Format
            // ======================================

            if (!isValidBase64)
            {
                yield return new ValidationResult(
                    "نسخه رکورد موجودی معتبر نیست.",
                    new[] { nameof(ExpectedRowVersion) });

                yield break;
            }

            // ======================================
            // Validate RowVersion Length
            // ======================================

            if (rowVersion == null || rowVersion.Length != 8)
            {
                yield return new ValidationResult(
                    "نسخه رکورد موجودی معتبر نیست؛ صفحه را مجدداً بارگذاری کنید.",
                    new[] { nameof(ExpectedRowVersion) });
            }
        }
    }
}
