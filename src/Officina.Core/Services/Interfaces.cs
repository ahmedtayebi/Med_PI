using Officina.Core.Domain;

namespace Officina.Core.Services;

/// <summary>Current date for the pharmacy. Swappable for tests and for a server clock.</summary>
public interface IClock
{
    DateOnly Today { get; }
    DateTime Now { get; }
}

/// <summary>Products, lots and stock-based insights.</summary>
public interface IInventoryService
{
    Task<Product?> GetProductAsync(int id, CancellationToken ct = default);
    Task<Product?> FindByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> SearchAsync(string query, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<Lot>> GetLotsAsync(int productId, CancellationToken ct = default);
    Task<int> GetStockAsync(int productId, CancellationToken ct = default);

    /// <summary>Lots expiring within <paramref name="horizonDays"/> days (expired lots included).</summary>
    Task<IReadOnlyList<ExpiringLot>> GetExpiringLotsAsync(int horizonDays, CancellationToken ct = default);

    /// <summary>Products in stock with no sale for at least <paramref name="minDays"/> days.</summary>
    Task<IReadOnlyList<DormantItem>> GetDormantAsync(int minDays, CancellationToken ct = default);
    Task<decimal> GetStockValueAsync(CancellationToken ct = default);
}

/// <summary>Sales history and margins.</summary>
public interface ISalesService
{
    Task<IReadOnlyList<SalesDay>> GetDailyAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<IReadOnlyList<HeatCell>> GetHeatmapAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<IReadOnlyList<MarginRank>> GetMarginRankingAsync(DateOnly from, DateOnly to, int top, CancellationToken ct = default);
    Task<IReadOnlyList<MonthUnits>> GetProductMonthsAsync(int productId, int months, CancellationToken ct = default);
    Task<double> GetVelocityAsync(int productId, int days, CancellationToken ct = default);
    Task<DateOnly?> GetLastSaleAsync(int productId, CancellationToken ct = default);
}

/// <summary>CNAS/CASNOS third-party payment (Chifa), aggregated only.</summary>
public interface IReimbursementService
{
    Task<IReadOnlyList<ClaimBatch>> GetBatchesAsync(CancellationToken ct = default);
    Task<ClaimsSummary> GetSummaryAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AgeingBucket>> GetAgeingAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ReasonTotal>> GetRejectionReasonsAsync(int days, CancellationToken ct = default);
}

/// <summary>Wholesalers, their service level, and suggested orders.</summary>
public interface ISupplierService
{
    Task<IReadOnlyList<Wholesaler>> GetWholesalersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SupplierStats>> GetStatsAsync(int months, CancellationToken ct = default);
    Task<IReadOnlyList<ReorderLine>> GetReorderSuggestionsAsync(CancellationToken ct = default);
}

/// <summary>The thesis: where money is lost and what to do today.</summary>
public interface IInsightService
{
    Task<MoneyAtRisk> GetMoneyAtRiskAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ActionItem>> GetTodayActionsAsync(int max, CancellationToken ct = default);
}

/// <summary>Result of performing an action; the token undoes it.</summary>
public sealed record ActionReceipt(string Token, ActionKind Kind, decimal Stake);

/// <summary>Performs (mocked) actions with undo.</summary>
public interface IActionService
{
    /// <summary>Raised after any action or undo so views can refresh.</summary>
    event Action? Changed;

    Task<ActionReceipt> PerformAsync(ActionItem item, CancellationToken ct = default);
    Task<ActionReceipt> PerformManyAsync(IReadOnlyList<ActionItem> items, CancellationToken ct = default);
    Task UndoAsync(string token, CancellationToken ct = default);
    bool IsDone(string actionId);
}
