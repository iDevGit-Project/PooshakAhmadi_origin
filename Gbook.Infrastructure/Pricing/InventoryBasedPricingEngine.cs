#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Infrastructure.Pricing
{
    public sealed class InventoryBasedPricingEngine
        : IInventoryBasedPricingEngine
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly SmartPricingOptions _options;

        // ==========================================
        // Constructor
        // ==========================================

        public InventoryBasedPricingEngine(
            IServiceScopeFactory scopeFactory,
            SmartPricingOptions options)
        {
            _scopeFactory = scopeFactory;
            _options = options;
        }

        // ==========================================
        // Public Evaluation
        // ==========================================

        public async Task<IReadOnlyList<SmartPriceResult>> PreviewOnlineAsync(
            int productId, CancellationToken cancellationToken = default)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await PreviewOnlineAsync(db, productId, cancellationToken);
        }

        internal Task<IReadOnlyList<SmartPriceResult>> PreviewOnlineAsync(
            ApplicationDbContext db, int productId, CancellationToken ct) =>
            EvaluateCoreAsync(db, productId, null, null, ct, previewOnly: true);

        public Task<IReadOnlyList<SmartPriceResult>>
            EvaluateProductAsync(
                int productId,
                CancellationToken cancellationToken = default)
        {
            return RunAsync(
                (db, ct) => EvaluateCoreAsync(
                    db, productId, null, null, ct),
                cancellationToken);
        }

        // ==========================================
        // Transactional Inventory Integration
        // ==========================================

        public Task<IReadOnlyList<SmartPriceResult>>
            EvaluateInTransactionAsync(
                ApplicationDbContext db,
                int productId,
                CancellationToken cancellationToken = default)
        {
            var transaction = db.Database.CurrentTransaction;

            if (transaction == null ||
                transaction.GetDbTransaction().IsolationLevel
                    != IsolationLevel.Serializable)
            {
                throw new InvalidOperationException(
                    "ارزیابی قیمت به تراکنش Serializable نیاز دارد.");
            }

            if (db.ChangeTracker.HasChanges())
            {
                throw new InvalidOperationException(
                    "ابتدا تغییرات موجودی و قیمت را ذخیره کنید.");
            }

            return EvaluateCoreAsync(
                db,
                productId,
                null,
                null,
                cancellationToken);
        }

        // ==========================================
        // Execution Strategy And Transaction
        // ==========================================

        private async Task<T> RunAsync<T>(
            Func<ApplicationDbContext,
                 CancellationToken, Task<T>> work,
            CancellationToken ct)
        {
            await using var strategyScope =
                _scopeFactory.CreateAsyncScope();

            var strategyDb = strategyScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var strategy =
                strategyDb.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                ct.ThrowIfCancellationRequested();

                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await using var transaction =
                    await db.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        ct);

                var result = await work(db, ct);

                await transaction.CommitAsync(ct);

                return result;
            });
        }

        // ==========================================
        // Approve Below-Cost Sales
        // ==========================================

        public async Task ApproveBelowCostAsync(
            int ruleId,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default)
        {
            await RunAsync(async (db, ct) =>
            {
                await RequireManagerAsync(db, actorUserId, ct);

                var rule = await db.AutomaticDiscountRules
                    .SingleAsync(r => r.Id == ruleId, ct);

                CheckVersion(
                    rule.RowVersion,
                    expectedRowVersion);

                rule.AllowBelowCost = true;
                rule.BelowCostApprovedByUserId = actorUserId;
                rule.BelowCostApprovedAt = DateTime.UtcNow;

                rule.BelowCostApprovalFingerprint =
                    TermsFingerprint(rule);

                rule.LastChangedByUserId = actorUserId;

                await db.SaveChangesAsync(ct);

                return true;

            }, cancellationToken);
        }

        // ==========================================
        // Revoke Below-Cost Approval
        // ==========================================

        public async Task RevokeBelowCostAsync(
            int ruleId,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default)
        {
            await RunAsync(async (db, ct) =>
            {
                await RequireManagerAsync(db, actorUserId, ct);

                var rule = await db.AutomaticDiscountRules
                    .SingleAsync(r => r.Id == ruleId, ct);

                CheckVersion(
                    rule.RowVersion,
                    expectedRowVersion);

                rule.AllowBelowCost = false;
                rule.BelowCostApprovedByUserId = null;
                rule.BelowCostApprovedAt = null;
                rule.BelowCostApprovalFingerprint = null;

                rule.LastChangedByUserId = actorUserId;

                await db.SaveChangesAsync(ct);

                return true;

            }, cancellationToken);
        }

        // ==========================================
        // Manual Discount Suppression
        // ==========================================

        public async Task SetSuppressionAsync(
            int stateId,
            bool suppressed,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default)
        {
            await RunAsync(async (db, ct) =>
            {
                var actor = await RequireManagerAsync(
                    db, actorUserId, ct);

                var state = await db.AutomaticDiscountStates
                    .SingleAsync(s => s.Id == stateId, ct);

                CheckVersion(
                    state.RowVersion,
                    expectedRowVersion);

                int productId = await db.ProductVariants
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(v => v.Id == state.ProductVariantId)
                    .Select(v => v.ProductId)
                    .SingleAsync(ct);

                await EvaluateCoreAsync(
                    db,
                    productId,
                    new SuppressionChange(stateId, suppressed),
                    actor,
                    ct);

                return true;

            }, cancellationToken);
        }

        // ==========================================
        // Internal Types
        // ==========================================

        private sealed record Actor(
            int UserId,
            string? UserName);

        private sealed record SuppressionChange(
            int StateId,
            bool Suppressed);

        private sealed record AttributeLink(
            int VariantId,
            int AttributeId,
            int ValueId);

        private sealed record Decision(
            AutomaticDiscountRule Rule,
            decimal Price,
            decimal Trigger,
            decimal Cost,
            bool Approved,
            string Fingerprint,
            string Reason);

        private sealed record PriceInput(
            decimal List,
            decimal? Discount,
            bool? Custom)
        {
            public decimal Manual => Discount ?? List;
        }

        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        private static void CheckVersion(
            byte[]? actual,
            byte[] expected)
        {
            if (actual == null ||
                expected == null ||
                !actual.SequenceEqual(expected))
            {
                throw new DbUpdateConcurrencyException(
                    "اطلاعات تغییر کرده است؛ مجدداً بارگذاری کنید.");
            }
        }

        // ==========================================
        // Manager Authorization
        // ==========================================

        private IQueryable<int> ManagerIds(
            ApplicationDbContext db)
        {
            var names = (_options.ManagerRoles ??
                         Array.Empty<string>())
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim().ToUpperInvariant())
                .Distinct()
                .ToArray();

            return from userRole in db.UserRoles
                   join role in db.Roles
                       on userRole.RoleId equals role.Id
                   join user in db.Users
                       on userRole.UserId equals user.Id
                   where names.Contains(role.NormalizedName!)
                   select user.Id;
        }

        private async Task<Actor> RequireManagerAsync(
            ApplicationDbContext db,
            int actorId,
            CancellationToken ct)
        {
            bool authorized = actorId > 0 &&
                await ManagerIds(db)
                    .AnyAsync(id => id == actorId, ct);

            if (!authorized)
            {
                throw new UnauthorizedAccessException(
                    "مجوز مدیریت تخفیف لازم است.");
            }

            var userName = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == actorId)
                .Select(u => u.UserName)
                .SingleAsync(ct);

            if (userName != null && userName.Length > 250)
            {
                userName = userName.Substring(0, 250);
            }

            return new Actor(actorId, userName);
        }

        // ==========================================
        // SHA-256 Fingerprint
        // ==========================================

        private static string Hash(
            IEnumerable<string> terms)
        {
            string input = string.Join("|", terms);

            byte[] bytes = Encoding.UTF8.GetBytes(input);

            byte[] hash = SHA256.HashData(bytes);

            return Convert.ToHexString(hash);
        }

        private static string Value(object? value)
        {
            if (value == null)
                return "~";

            if (value is decimal number)
                return number.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture);

            if (value is DateTime date)
                return date.Ticks.ToString(
                    CultureInfo.InvariantCulture);

            if (value is IFormattable formattable)
                return formattable.ToString(
                    null,
                    CultureInfo.InvariantCulture) ?? "~";

            return value.ToString() ?? "~";
        }

        private static string TermsFingerprint(
            AutomaticDiscountRule rule)
        {
            return Hash(new object?[]
            {
                rule.Id,
                (int)rule.Target,
                rule.CategoryId,
                rule.BrandId,
                rule.ProductId,
                rule.ProductVariantId,
                (int)rule.InventoryScope,
                rule.WarehouseId,
                (int)rule.Condition,
                rule.ProductAttributeId,
                rule.Threshold,
                rule.BaselineStock,
                (int)rule.Action,
                rule.ActionValue,
                rule.AllowBelowCost,
                (int)rule.ReplenishmentPolicy,
                rule.Priority,
                rule.StartsAt,
                rule.EndsAt

            }.Select(Value));
        }

        private static bool IsApproved(
            AutomaticDiscountRule rule,
            HashSet<int> managers,
            DateTime now)
        {
            return rule.AllowBelowCost &&
                   rule.BelowCostApprovedByUserId.HasValue &&
                   rule.BelowCostApprovedAt.HasValue &&
                   rule.BelowCostApprovedAt.Value <= now &&
                   managers.Contains(
                       rule.BelowCostApprovedByUserId.Value) &&
                   string.Equals(
                       rule.BelowCostApprovalFingerprint,
                       TermsFingerprint(rule),
                       StringComparison.Ordinal);
        }

        private static string DecisionHash(
            AutomaticDiscountRule rule,
            bool approved)
        {
            return Hash(new[]
            {
                TermsFingerprint(rule),
                Value(approved),

                approved
                    ? Value(rule.BelowCostApprovedByUserId)
                    : "~",

                approved
                    ? Value(rule.BelowCostApprovedAt)
                    : "~"
            });
        }

        // ==========================================
        // Entity And Warehouse Validation
        // ==========================================

        private static bool Active(BaseEntity entity)
        {
            return entity.IsActive && !entity.IsDeleted;
        }

        private static bool OnlineEligible(
            WarehouseInventory inventory)
        {
            return Active(inventory) &&
                   Active(inventory.Warehouse) &&
                   inventory.Warehouse.OperationalStatus ==
                       WarehouseOperationalStatus.Operational &&
                   inventory.Warehouse.AllowOnlineSales &&
                   inventory.Warehouse.AllowStockOut &&
                   inventory.Warehouse.AllowReservation &&
                   inventory.AllowOnlineSales &&
                   inventory.AllowReservation;
        }

        private static bool LocalEligible(
            WarehouseInventory inventory)
        {
            return Active(inventory) &&
                   Active(inventory.Warehouse) &&
                   inventory.Warehouse.OperationalStatus ==
                       WarehouseOperationalStatus.Operational &&
                   inventory.Warehouse.AllowStockOut &&

                   ((inventory.Warehouse.AllowInStoreSales &&
                     inventory.AllowInStoreSales) ||
                     OnlineEligible(inventory));
        }

        // ==========================================
        // Global And Warehouse Pricing
        // ==========================================

        private static PriceInput GlobalPrice(
            ProductVariant variant)
        {
            return new PriceInput(
                variant.Price,
                variant.DiscountedPrice,
                null);
        }

        private static PriceInput LocalPrice(
            ProductVariant variant,
            WarehouseProductPrice? customPrice)
        {
            if (customPrice != null &&
                customPrice.IsCustomPriceEnabled)
            {
                return new PriceInput(
                    customPrice.Price,
                    customPrice.DiscountedPrice,
                    true);
            }

            return new PriceInput(
                variant.Price,
                variant.DiscountedPrice,
                false);
        }

        private static void ValidatePrice(PriceInput price)
        {
            if (price.List < 0 ||
                price.Manual < 0 ||
                price.Manual > price.List ||
                (price.Custom == true && price.List <= 0))
            {
                throw new InvalidOperationException(
                    "قیمت پایه یا تخفیف دستی نامعتبر است.");
            }
        }

        // ==========================================
        // Cost Floor Calculation
        // ==========================================

        private static decimal? CostFloor(
            IEnumerable<WarehouseInventory> inventory)
        {
            var rows = inventory
                .Where(i => i.Stock > 0)
                .ToList();

            if (rows.Count == 0)
                return null;

            if (rows.Any(i =>
                !i.AverageCostPrice.HasValue ||
                i.AverageCostPrice.Value < 0))
            {
                return null;
            }

            return rows.Max(i => i.AverageCostPrice!.Value);
        }

        // ==========================================
        // Discount Target Matching
        // ==========================================

        private static bool TargetMatches(
            AutomaticDiscountRule rule,
            Product product,
            ProductVariant variant,
            bool categoryActive,
            bool brandActive)
        {
            switch (rule.Target)
            {
                case AutomaticDiscountTarget.AllProducts:
                    return true;

                case AutomaticDiscountTarget.Category:
                    return categoryActive &&
                        rule.CategoryId == product.CategoryId;

                case AutomaticDiscountTarget.Brand:
                    return brandActive &&
                        rule.BrandId == product.BrandId;

                case AutomaticDiscountTarget.Product:
                    return rule.ProductId == product.Id;

                case AutomaticDiscountTarget.Variant:
                    return rule.ProductVariantId == variant.Id;

                default:
                    return false;
            }
        }

        // ==========================================
        // Inventory Scope Matching
        // ==========================================

        private static bool ScopeMatches(
            AutomaticDiscountRule rule,
            WarehouseInventory? location)
        {
            if (location == null)
            {
                return rule.InventoryScope ==
                    AutomaticDiscountInventoryScope.EligibleWarehouses &&
                    rule.WarehouseId == null;
            }

            return rule.InventoryScope ==
                AutomaticDiscountInventoryScope.SingleWarehouse &&
                rule.WarehouseId == location.WarehouseId;
        }

        // ==========================================
        // Calculate Discount Trigger
        // ==========================================

        private static decimal? Trigger(
            AutomaticDiscountRule rule,
            int variantId,
            IReadOnlyList<WarehouseInventory> eligible,
            IReadOnlyList<AttributeLink> links)
        {
            var stock = eligible
                .Where(i =>
                    rule.Target != AutomaticDiscountTarget.Variant ||
                    i.ProductVariantId == variantId)
                .ToList();

            long quantity = stock.Sum(i => (long)i.Stock);

            if (quantity <= 0)
                return null;

            switch (rule.Condition)
            {
                case AutomaticDiscountCondition.RemainingQuantity:

                    return quantity;

                case AutomaticDiscountCondition.RemainingStockPercentage:

                    if (!rule.BaselineStock.HasValue ||
                        rule.BaselineStock.Value <= 0)
                    {
                        return null;
                    }

                    return quantity * 100m /
                        rule.BaselineStock.Value;

                case AutomaticDiscountCondition.RemainingAttributeValues:

                    if (!rule.ProductAttributeId.HasValue ||
                        rule.Target == AutomaticDiscountTarget.Variant)
                    {
                        return null;
                    }

                    var stockedIds = stock
                        .Where(i => i.Stock > 0)
                        .Select(i => i.ProductVariantId)
                        .Distinct()
                        .ToHashSet();

                    var selected = links
                        .Where(a =>
                            a.AttributeId == rule.ProductAttributeId.Value &&
                            stockedIds.Contains(a.VariantId))
                        .ToList();

                    // جلوگیری از تشخیص اشتباه تک‌سایز یا تک‌رنگ

                    if (stockedIds.Any(id =>
                        selected.Count(a => a.VariantId == id) != 1))
                    {
                        return null;
                    }

                    return selected
                        .Select(a => a.ValueId)
                        .Distinct()
                        .Count();

                default:

                    return null;
            }
        }

        // ==========================================
        // Select Best Valid Rule
        // ==========================================

        private static Decision? ChooseRule(
            IEnumerable<AutomaticDiscountRule> rules,
            Product product,
            ProductVariant variant,
            bool categoryActive,
            bool brandActive,
            WarehouseInventory? location,
            IReadOnlyList<WarehouseInventory> eligible,
            IReadOnlyList<AttributeLink> links,
            HashSet<int> managers,
            DateTime now,
            PriceInput price,
            decimal? cost,
            AutomaticDiscountState? previous,
            bool suppressed)
        {
            if (suppressed ||
                !Active(product) ||
                !Active(variant) ||
                !cost.HasValue ||
                !eligible.Any(i =>
                    i.ProductVariantId == variant.Id &&
                    i.Stock > 0))
            {
                return null;
            }

            var orderedRules = rules
                .OrderBy(r => r.Priority)
                .ThenBy(r => r.Id);

            foreach (var rule in orderedRules)
            {
                if (!Active(rule))
                    continue;

                if (rule.StartsAt.HasValue &&
                    rule.StartsAt.Value > now)
                    continue;

                if (rule.EndsAt.HasValue &&
                    rule.EndsAt.Value <= now)
                    continue;

                if (!ScopeMatches(rule, location))
                    continue;

                if (!TargetMatches(
                    rule, product, variant,
                    categoryActive, brandActive))
                    continue;

                decimal? trigger = Trigger(
                    rule,
                    variant.Id,
                    eligible,
                    links);

                if (!trigger.HasValue)
                    continue;

                bool approved = IsApproved(
                    rule,
                    managers,
                    now);

                string fingerprint =
                    DecisionHash(rule, approved);

                // Replenishment Policy

                bool held =
                    previous != null &&
                    previous.IsApplied &&
                    previous.AutomaticDiscountRuleId == rule.Id &&
                    rule.ReplenishmentPolicy ==
                        AutomaticDiscountReplenishmentPolicy
                            .KeepUntilManagerRelease &&
                    string.Equals(
                        previous.DecisionFingerprint,
                        fingerprint,
                        StringComparison.Ordinal);

                if (trigger.Value > rule.Threshold && !held)
                    continue;

                decimal? automaticPrice =
                    AutomaticMarkdownCalculator.Calculate(
                        price.List,
                        price.Manual,
                        cost,
                        rule.Action,
                        rule.ActionValue,
                        approved);

                if (!automaticPrice.HasValue)
                    continue;

                string reason = trigger.Value > rule.Threshold
                    ? "حفظ تخفیف تا لغو مدیر"
                    : "اعمال تخفیف خودکار بر اساس موجودی";

                return new Decision(
                    rule,
                    automaticPrice.Value,
                    trigger.Value,
                    cost.Value,
                    approved,
                    fingerprint,
                    reason);
            }

            return null;
        }

        // ==========================================
        // Core Pricing Evaluation
        // ==========================================

        private async Task<IReadOnlyList<SmartPriceResult>>
            EvaluateCoreAsync(
                ApplicationDbContext db,
                int productId,
                SuppressionChange? suppression,
                Actor? actor,
                CancellationToken ct, bool previewOnly = false)
        {
            DateTime now = DateTime.UtcNow;

            // --------------------------------------
            // Load Product
            // --------------------------------------

            var product = await db.Products
                .IgnoreQueryFilters()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    p => p.Id == productId, ct);

            if (product == null)
            {
                throw new KeyNotFoundException(
                    "محصول موردنظر یافت نشد.");
            }

            // --------------------------------------
            // Load Product Variants
            // --------------------------------------

            var variants = await db.ProductVariants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(v => v.ProductId == productId)
                .OrderBy(v => v.Id)
                .ToListAsync(ct);

            if (variants.Count == 0)
                return Array.Empty<SmartPriceResult>();

            var variantIds = variants
                .Select(v => v.Id)
                .ToArray();

            // --------------------------------------
            // Load Warehouse Inventory
            // --------------------------------------

            var inventory = await db.WarehouseInventories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(i => i.Warehouse)
                .Where(i =>
                    variantIds.Contains(i.ProductVariantId))
                .OrderBy(i => i.Id)
                .ToListAsync(ct);

            var inventoryIds = inventory
                .Select(i => i.Id)
                .ToArray();

            // --------------------------------------
            // Load Custom Warehouse Prices
            // --------------------------------------

            var customPrices =
                new Dictionary<int, WarehouseProductPrice>();

            if (inventoryIds.Length > 0)
            {
                customPrices = await db.WarehouseProductPrices
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(p =>
                        inventoryIds.Contains(p.WarehouseInventoryId))
                    .ToDictionaryAsync(
                        p => p.WarehouseInventoryId,
                        ct);
            }

            // --------------------------------------
            // Load Existing Discount States
            // --------------------------------------

            var states = await db.AutomaticDiscountStates
                .IgnoreQueryFilters()
                .Where(s =>
                    variantIds.Contains(s.ProductVariantId))
                .ToListAsync(ct);

            var oldRuleIds = states
                .Select(s => s.AutomaticDiscountRuleId)
                .Distinct()
                .ToArray();

            // --------------------------------------
            // Load Automatic Discount Rules
            // --------------------------------------

            var rules = await db.AutomaticDiscountRules
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(r =>
                    r.IsActive &&
                    !r.IsDeleted &&
                    (
                        r.Target == AutomaticDiscountTarget.AllProducts ||

                        (r.Target == AutomaticDiscountTarget.Product &&
                         r.ProductId == product.Id) ||

                        (r.Target == AutomaticDiscountTarget.Brand &&
                         r.BrandId == product.BrandId) ||

                        (r.Target == AutomaticDiscountTarget.Category &&
                         r.CategoryId == product.CategoryId) ||

                        (r.Target == AutomaticDiscountTarget.Variant &&
                         r.ProductVariantId.HasValue &&
                         variantIds.Contains(r.ProductVariantId.Value))
                    ))
                .ToListAsync(ct);

            var missingRuleIds = oldRuleIds
                .Except(rules.Select(r => r.Id))
                .ToArray();

            if (missingRuleIds.Length > 0)
            {
                var historicalRules =
                    await db.AutomaticDiscountRules
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .Where(r => missingRuleIds.Contains(r.Id))
                        .ToListAsync(ct);

                rules.AddRange(historicalRules);
            }

            var ruleById =
                rules.ToDictionary(r => r.Id);

            // --------------------------------------
            // Validate Category And Brand
            // --------------------------------------

            bool categoryActive = await db.Categories
                .AsNoTracking()
                .AnyAsync(c =>
                    c.Id == product.CategoryId &&
                    c.IsActive &&
                    !c.IsDeleted, ct);

            bool brandActive = await db.Brands
                .AsNoTracking()
                .AnyAsync(b =>
                    b.Id == product.BrandId &&
                    b.IsActive &&
                    !b.IsDeleted, ct);

            // --------------------------------------
            // Load Authorized Managers
            // --------------------------------------

            var approvalIds = rules
                .Where(r =>
                    r.BelowCostApprovedByUserId.HasValue)
                .Select(r =>
                    r.BelowCostApprovedByUserId!.Value)
                .Distinct()
                .ToArray();

            var managers = new HashSet<int>();

            if (approvalIds.Length > 0)
            {
                var ids = await ManagerIds(db)
                    .Where(id => approvalIds.Contains(id))
                    .Distinct()
                    .ToListAsync(ct);

                managers = ids.ToHashSet();
            }

            // --------------------------------------
            // Load Dynamic Product Attributes
            // --------------------------------------

            var links = new List<AttributeLink>();

            bool needsAttributes = rules.Any(r =>
                Active(r) &&
                r.Condition ==
                    AutomaticDiscountCondition
                        .RemainingAttributeValues);

            if (needsAttributes)
            {
                links = await db.VariantAttributeValues
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(a =>
                        variantIds.Contains(a.ProductVariantId) &&
                        a.IsActive &&
                        !a.IsDeleted &&

                        a.ProductAttribute.IsActive &&
                        !a.ProductAttribute.IsDeleted &&
                        a.ProductAttribute.IsVariantAttribute &&

                        a.ProductAttributeValue.IsActive &&
                        !a.ProductAttributeValue.IsDeleted)
                    .Select(a => new AttributeLink(
                        a.ProductVariantId,
                        a.ProductAttributeId,
                        a.ProductAttributeValueId))
                    .ToListAsync(ct);
            }

            // --------------------------------------
            // Eligible Warehouse Inventory
            // --------------------------------------

            var activeVariantIds = variants
                .Where(v => Active(v))
                .Select(v => v.Id)
                .ToHashSet();

            var activeInventory = new List<WarehouseInventory>();

            if (Active(product))
            {
                activeInventory = inventory
                    .Where(i =>
                        activeVariantIds.Contains(i.ProductVariantId))
                    .ToList();
            }

            var online = activeInventory
                .Where(OnlineEligible)
                .ToList();

            var localGroups = activeInventory
                .Where(LocalEligible)
                .GroupBy(i => i.WarehouseId)
                .ToDictionary(
                    g => g.Key,
                    g => g.ToList());

            var stateByScope = states
                .ToDictionary(s =>
                    (s.ProductVariantId, s.WarehouseInventoryId));

            var festivalPercentage = previewOnly && Active(product) && !product.IsDigital && product.RetailSaleEnabled
                ? await db.ProductFestivalPeriods.AsNoTracking()
                    .Where(p => p.ProductId == product.Id && p.IsActive && p.StartsAtUtc <= now && now < p.EndsAtUtc)
                    .Select(p => (decimal?)p.Percentage)
                    .SingleOrDefaultAsync(ct)
                : null;

            var result = new List<SmartPriceResult>();

            Guid operationId = Guid.NewGuid();

            // --------------------------------------
            // Evaluate Each Product Variant
            // --------------------------------------

            foreach (var variant in variants)
            {
                EvaluateScope(
                    variant,
                    null,
                    online,
                    GlobalPrice(variant));

                if (previewOnly) continue;

                foreach (var location in inventory.Where(i =>
                    i.ProductVariantId == variant.Id))
                {
                    if (!localGroups.TryGetValue(
                        location.WarehouseId,
                        out var group))
                    {
                        group = new List<WarehouseInventory>();
                    }

                    customPrices.TryGetValue(
                        location.Id,
                        out var customPrice);

                    EvaluateScope(
                        variant,
                        location,
                        group,
                        LocalPrice(variant, customPrice));
                }
            }

            // --------------------------------------
            // Atomic Save
            // --------------------------------------

            if (!previewOnly) await db.SaveChangesAsync(ct);

            return result;

            // ======================================
            // Evaluate Individual Pricing Scope
            // ======================================

            void EvaluateScope(
                ProductVariant variant,
                WarehouseInventory? location,
                IReadOnlyList<WarehouseInventory> eligible,
                PriceInput price)
            {
                ValidatePrice(price);

                int? inventoryId = location?.Id;

                PriceScope scope = location == null
                    ? PriceScope.Global
                    : PriceScope.Warehouse;

                stateByScope.TryGetValue(
                    (variant.Id, inventoryId),
                    out var state);

                if (state != null && !Active(state))
                {
                    throw new InvalidOperationException(
                        "رکورد وضعیت تخفیف نامعتبر است.");
                }

                bool suppressed =
                    suppression != null &&
                    state?.Id == suppression.StateId

                    ? suppression.Suppressed

                    : state?.IsManuallySuppressed ?? false;

                var relevant = eligible
                    .Where(i =>
                        i.ProductVariantId == variant.Id)
                    .ToList();

                long physical = relevant.Sum(
                    i => (long)i.Stock);

                long available = relevant.Sum(
                    i => (long)i.Stock - i.ReservedStock);

                decimal? cost = CostFloor(relevant);

                var next = ChooseRule(
                    rules,
                    product,
                    variant,
                    categoryActive,
                    brandActive,
                    location,
                    eligible,
                    links,
                    managers,
                    now,
                    price,
                    cost,
                    state,
                    suppressed);

                decimal? priorAuto =
                    state != null && state.IsApplied
                        ? state.AutomaticPrice
                        : null;

                string reason = next?.Reason ??
                    (suppressed
                        ? "توقف دستی تخفیف توسط مدیر"
                        : physical <= 0
                            ? "موجودی واجد شرایط وجود ندارد"
                            : !cost.HasValue
                                ? "بهای خرید معتبر موجود نیست"
                                : "قانون معتبر برقرار نیست");

                // ----------------------------------
                // Resolve Final Price
                // ----------------------------------

                bool manualBelowCost =
                    next == null &&
                    cost.HasValue &&
                    price.Manual < cost.Value;

                decimal finalPrice =
                    next?.Price ?? price.Manual;

                bool canSell =
                    Active(product) &&
                    Active(variant) &&
                    available > 0 &&
                    finalPrice > 0 &&
                    !manualBelowCost;

                result.Add(new SmartPriceResult(
                    variant.Id,
                    inventoryId,
                    scope,
                    price.List,
                    price.Manual,
                    next?.Price,
                    finalPrice,
                    physical,
                    available,
                    canSell,
                    manualBelowCost,
                    next?.Rule.Id,
                    manualBelowCost
                        ? "قیمت دستی زیر بهای خرید نیازمند مجوز مستقل است."
                        : reason)
                {
                    CostFloor = cost,

                    AutomaticBelowCostApproved =
                        next?.Approved == true,

                    FestivalPrice = canSell && festivalPercentage.HasValue
                        ? AutomaticMarkdownCalculator.Calculate(price.List, finalPrice, cost,
                            AutomaticDiscountAction.PercentageDiscount, festivalPercentage, belowCostApproved: false)
                        : null
                });

                if (previewOnly) return;

                // ----------------------------------
                // Price History Decision
                // ----------------------------------

                if (priorAuto.HasValue && next == null)
                {
                    WriteHistory(
                        PriceChangeType.AutomaticDiscountReleased,
                        state,
                        null);
                }
                else if (!priorAuto.HasValue && next != null)
                {
                    WriteHistory(
                        PriceChangeType.AutomaticDiscountApplied,
                        state,
                        next);
                }
                else if (
                    priorAuto.HasValue &&
                    next != null &&
                    state != null &&
                    (
                        priorAuto.Value != next.Price ||
                        state.AutomaticDiscountRuleId != next.Rule.Id ||
                        state.DecisionFingerprint != next.Fingerprint ||
                        state.AppliedRuleTitle != next.Rule.Title ||
                        state.BasePriceAtEvaluation != price.List ||
                        state.ManualDiscountedPriceAtEvaluation != price.Discount ||
                        state.UsedCustomPriceAtEvaluation != price.Custom
                    ))
                {
                    WriteHistory(
                        PriceChangeType.AutomaticDiscountUpdated,
                        state,
                        next);
                }

                // ----------------------------------
                // Create Discount State
                // ----------------------------------

                if (state == null && next != null)
                {
                    state = new AutomaticDiscountState
                    {
                        ProductVariantId = variant.Id,
                        WarehouseInventoryId = inventoryId,
                        PriceScope = scope,
                        AutomaticDiscountRuleId = next.Rule.Id
                    };

                    db.AutomaticDiscountStates.Add(state);
                }

                // ----------------------------------
                // Update Discount State
                // ----------------------------------

                if (state != null)
                {
                    bool wasApplied = state.IsApplied;

                    bool changed =
                        db.Entry(state).State == EntityState.Added ||
                        wasApplied != (next != null) ||
                        state.IsManuallySuppressed != suppressed ||
                        state.AutomaticPrice != next?.Price ||
                        state.BasePriceAtEvaluation != price.List ||
                        state.ManualDiscountedPriceAtEvaluation != price.Discount ||
                        state.UsedCustomPriceAtEvaluation != price.Custom ||
                        state.CostPriceAtEvaluation != cost ||
                        state.Reason != reason ||

                        (next != null &&
                         (
                             state.DecisionFingerprint != next.Fingerprint ||
                             state.AutomaticDiscountRuleId != next.Rule.Id ||
                             state.AppliedRuleTitle != next.Rule.Title ||
                             state.TriggerValue != decimal.Round(
                                 next.Trigger,
                                 2,
                                 MidpointRounding.AwayFromZero)
                         ));

                    if (changed)
                    {
                        state.IsApplied = next != null;

                        state.IsManuallySuppressed = suppressed;

                        state.AutomaticPrice = next?.Price;

                        state.BasePriceAtEvaluation = price.List;

                        state.ManualDiscountedPriceAtEvaluation =
                            price.Discount;

                        state.UsedCustomPriceAtEvaluation =
                            price.Custom;

                        state.CostPriceAtEvaluation = cost;

                        state.EvaluatedAt = now;

                        state.Reason = reason;

                        if (next != null)
                        {
                            if (!wasApplied ||
                                state.AutomaticDiscountRuleId !=
                                    next.Rule.Id)
                            {
                                state.AppliedAt = now;
                            }

                            state.ReleasedAt = null;

                            state.AutomaticDiscountRuleId =
                                next.Rule.Id;

                            state.AppliedRuleTitle =
                                next.Rule.Title;

                            state.DecisionFingerprint =
                                next.Fingerprint;

                            state.TriggerValue = decimal.Round(
                                next.Trigger,
                                2,
                                MidpointRounding.AwayFromZero);

                            state.AppliedApprovalUserId =
                                next.Approved
                                    ? next.Rule.BelowCostApprovedByUserId
                                    : null;

                            state.AppliedApprovalAt =
                                next.Approved
                                    ? next.Rule.BelowCostApprovedAt
                                    : null;
                        }
                        else if (wasApplied)
                        {
                            state.ReleasedAt = now;
                        }
                    }
                }

                // ==================================
                // Append-Only Price History
                // ==================================

                void WriteHistory(
                    PriceChangeType change,
                    AutomaticDiscountState? old,
                    Decision? decision)
                {
                    bool previousApplied =
                        old != null && old.IsApplied;

                    int ruleId =
                        decision?.Rule.Id ??
                        old!.AutomaticDiscountRuleId;

                    ruleById.TryGetValue(
                        ruleId,
                        out var storedRule);

                    var title =
                        decision?.Rule.Title ??
                        old?.AppliedRuleTitle ??
                        storedRule?.Title ??
                        throw new InvalidOperationException(
                            "قانون تخفیف تاریخی یافت نشد.");

                    int? approvedBy = decision != null
                        ? (decision.Approved
                            ? decision.Rule.BelowCostApprovedByUserId
                            : null)
                        : old?.AppliedApprovalUserId;

                    DateTime? approvedAt = decision != null
                        ? (decision.Approved
                            ? decision.Rule.BelowCostApprovedAt
                            : null)
                        : old?.AppliedApprovalAt;

                    bool approved =
                        approvedBy.HasValue &&
                        approvedAt.HasValue;

                    decimal? oldAuto = previousApplied
                        ? old!.AutomaticPrice
                        : null;

                    bool isActorOperation =
                        suppression != null &&
                        old?.Id == suppression.StateId;

                    db.ProductPriceHistories.Add(
                        new ProductPriceHistory
                        {
                            ProductVariantId = variant.Id,

                            WarehouseInventoryId = inventoryId,

                            PriceScope = scope,

                            IdempotencyKey =
                                "AUTO-" + Guid.NewGuid().ToString("N"),

                            OperationGroupId = operationId,

                            ChangeType = change,

                            ChangedAt = now,

                            AutomaticDiscountRuleId = ruleId,

                            AutomaticDiscountRuleTitle = title,

                            OldPrice = previousApplied
                                ? old!.BasePriceAtEvaluation
                                : price.List,

                            NewPrice = price.List,

                            OldDiscountedPrice = previousApplied
                                ? old!.ManualDiscountedPriceAtEvaluation
                                : price.Discount,

                            NewDiscountedPrice = price.Discount,

                            OldUseCustomPrice = previousApplied
                                ? old!.UsedCustomPriceAtEvaluation
                                : price.Custom,

                            NewUseCustomPrice = price.Custom,

                            OldAutomaticPrice = oldAuto,

                            NewAutomaticPrice = decision?.Price,

                            OldResolvedPrice =
                                oldAuto ?? price.Manual,

                            NewResolvedPrice =
                                decision?.Price ?? price.Manual,

                            AutomaticCostSnapshot =
                                decision?.Cost ??
                                old?.CostPriceAtEvaluation ??
                                cost,

                            AutomaticTriggerSnapshot =
                                decision != null

                                    ? decimal.Round(
                                        decision.Trigger,
                                        2,
                                        MidpointRounding.AwayFromZero)

                                    : old?.TriggerValue,

                            AutomaticBelowCostAllowed = approved,

                            BelowCostApprovalUserId = approved
                                ? approvedBy
                                : null,

                            BelowCostApprovalAt = approved
                                ? approvedAt
                                : null,

                            ProductSKU = variant.SKU,

                            ProductTitle = product.Title,

                            WarehouseCode =
                                location?.Warehouse.Code,

                            WarehouseTitle =
                                location?.Warehouse.Title,

                            ChangedByUserId = isActorOperation
                                ? actor?.UserId
                                : null,

                            ChangedByUserName = isActorOperation
                                ? actor?.UserName
                                : "System",

                            Reason = reason,

                            InternalNotes =
                                previousApplied &&
                                old!.AutomaticDiscountRuleId != ruleId

                                    ? "PreviousRuleId=" +
                                      old.AutomaticDiscountRuleId
                                          .ToString(
                                            CultureInfo.InvariantCulture)

                                    : null
                        });
                }
            }
        }
    }
}
