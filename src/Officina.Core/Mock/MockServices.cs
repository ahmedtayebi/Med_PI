using Officina.Core.Domain;
using Officina.Core.Services;

namespace Officina.Core.Mock;

/// <summary>Wall clock in local time.</summary>
public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
    public DateTime Now => DateTime.Now;
}

/// <summary>Fixed clock for tests and reproducible screenshots.</summary>
public sealed class FixedClock(DateTime now) : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(now);
    public DateTime Now => now;
}

/// <summary>Options for the mock backend.</summary>
public sealed class MockOptions
{
    public ulong Seed { get; set; } = MockDataGenerator.DefaultSeed;

    /// <summary>Artificial latency per call, to exercise loading states. Zero in tests.</summary>
    public TimeSpan Latency { get; set; } = TimeSpan.Zero;
}

/// <summary>Builds the world once, lazily, and shares it between the mock services.</summary>
public sealed class MockDataStore(IClock clock, MockOptions options)
{
    private Task<MockBackend>? _backend;

    public Task<MockBackend> GetAsync() => _backend ??= BuildAsync();

    private async Task<MockBackend> BuildAsync()
    {
        // Let the UI paint its skeletons before the (synchronous) generation runs.
        await Task.Yield();
        var world = MockDataGenerator.Generate(clock.Today, options.Seed);
        return new MockBackend(world);
    }

    internal async Task<MockBackend> CallAsync(CancellationToken ct)
    {
        var backend = await GetAsync().ConfigureAwait(false);
        if (options.Latency > TimeSpan.Zero)
        {
            await Task.Delay(options.Latency, ct).ConfigureAwait(false);
        }

        ct.ThrowIfCancellationRequested();
        return backend;
    }
}

public sealed class MockInventoryService(MockDataStore store) : IInventoryService
{
    public async Task<Product?> GetProductAsync(int id, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        return id >= 0 && id < b.World.Products.Count ? b.World.Products[id] : null;
    }

    public async Task<Product?> FindByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var code = barcode.Trim();
        return b.World.Products.FirstOrDefault(p => p.Barcode == code);
    }

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, int limit, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).Search(query, limit);

    public async Task<IReadOnlyList<Lot>> GetLotsAsync(int productId, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).LiveLots(productId).ToList();

    public async Task<int> GetStockAsync(int productId, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).Stock(productId);

    public async Task<IReadOnlyList<ExpiringLot>> GetExpiringLotsAsync(int horizonDays, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).ExpiringLots(horizonDays);

    public async Task<IReadOnlyList<DormantItem>> GetDormantAsync(int minDays, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).Dormant(minDays);

    public async Task<decimal> GetStockValueAsync(CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        decimal total = 0;
        for (var pid = 0; pid < b.World.Products.Count; pid++)
        {
            total += b.Stock(pid) * b.World.Products[pid].Cost;
        }

        return Math.Round(total);
    }
}

public sealed class MockSalesService(MockDataStore store) : ISalesService
{
    public async Task<IReadOnlyList<SalesDay>> GetDailyAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).SalesDays().Where(d => d.Date >= from && d.Date <= to).ToList();

    public async Task<IReadOnlyList<HeatCell>> GetHeatmapAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).Heatmap(from, to);

    public async Task<IReadOnlyList<MarginRank>> GetMarginRankingAsync(DateOnly from, DateOnly to, int top, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).MarginRanking(from, to, top);

    public async Task<IReadOnlyList<MonthUnits>> GetProductMonthsAsync(int productId, int months, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).ProductMonths(productId, months);

    public async Task<double> GetVelocityAsync(int productId, int days, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).Velocity(productId, days);

    public async Task<DateOnly?> GetLastSaleAsync(int productId, CancellationToken ct = default) =>
        (await store.CallAsync(ct)).LastSale(productId);
}

public sealed class MockReimbursementService(MockDataStore store) : IReimbursementService
{
    public async Task<IReadOnlyList<ClaimBatch>> GetBatchesAsync(CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        return b.World.Claims.OrderByDescending(c => c.SubmittedOn).ToList();
    }

    public async Task<ClaimsSummary> GetSummaryAsync(CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var today = b.World.Today;
        var claims = b.World.Claims;
        var resolved = b.ResolvedBatches;
        var pending = claims.Where(c => c.Status == ClaimStatus.Pending).ToList();
        var late = claims.Where(c => c.Status == ClaimStatus.Late && !resolved.Contains(c.Id)).ToList();
        var rejected = claims.Where(c => c.Status == ClaimStatus.Rejected && !resolved.Contains(c.Id)).ToList();
        var paidRecent = claims.Where(c => c.PaidOn is { } p && today.DayNumber - p.DayNumber <= 30).ToList();
        var paidAll = claims.Where(c => c.PaidOn is not null && today.DayNumber - c.SubmittedOn.DayNumber <= 180).ToList();
        return new ClaimsSummary
        {
            Pending = Math.Round(pending.Sum(c => c.Amount)),
            Late = Math.Round(late.Sum(c => c.Amount)),
            RejectedOpen = Math.Round(rejected.Sum(c => c.AmountRejected)),
            PaidLast30 = Math.Round(paidRecent.Sum(c => c.AmountPaid)),
            AveragePaymentDays = paidAll.Count == 0 ? 0 : paidAll.Average(c => c.PaidOn!.Value.DayNumber - c.SubmittedOn.DayNumber),
            PendingBatches = pending.Count,
            LateBatches = late.Count,
            RejectedBatches = rejected.Count,
        };
    }

    public async Task<IReadOnlyList<AgeingBucket>> GetAgeingAsync(CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var today = b.World.Today;
        (int From, int? To)[] ranges = [(0, 15), (16, 30), (31, 45), (46, 60), (61, 90), (91, null)];
        var outstanding = b.World.Claims
            .Where(c => c.Status is ClaimStatus.Pending or ClaimStatus.Late && !b.ResolvedBatches.Contains(c.Id))
            .ToList();
        return ranges.Select(r =>
        {
            var inRange = outstanding.Where(c =>
            {
                var age = today.DayNumber - c.SubmittedOn.DayNumber;
                return age >= r.From && (r.To is null || age <= r.To);
            }).ToList();
            return new AgeingBucket(r.From, r.To,
                Math.Round(inRange.Where(c => c.Payer == Payer.Cnas).Sum(c => c.Amount)),
                Math.Round(inRange.Where(c => c.Payer == Payer.Casnos).Sum(c => c.Amount)));
        }).ToList();
    }

    public async Task<IReadOnlyList<ReasonTotal>> GetRejectionReasonsAsync(int days, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var since = b.World.Today.AddDays(-days);
        return b.World.Claims
            .Where(c => c.SubmittedOn >= since)
            .SelectMany(c => c.Rejections.Select(r => (c.Id, r)))
            .GroupBy(x => x.r.Reason)
            .Select(g => new ReasonTotal(g.Key, g.Sum(x => x.r.InvoiceCount), Math.Round(g.Sum(x => x.r.Amount)), g.Select(x => x.Id).Distinct().Count()))
            .OrderByDescending(r => r.Amount)
            .ToList();
    }
}

public sealed class MockSupplierService(MockDataStore store) : ISupplierService
{
    public async Task<IReadOnlyList<Wholesaler>> GetWholesalersAsync(CancellationToken ct = default) =>
        (await store.CallAsync(ct)).World.Wholesalers;

    public async Task<IReadOnlyList<SupplierStats>> GetStatsAsync(int months, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var since = b.World.Today.AddMonths(-months);
        var result = new List<SupplierStats>();
        foreach (var w in b.World.Wholesalers)
        {
            var orders = b.World.Orders.Where(o => o.WholesalerId == w.Id && o.OrderedOn >= since).ToList();
            var monthsList = orders
                .GroupBy(o => (o.OrderedOn.Year, o.OrderedOn.Month))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var ordered = g.Sum(o => o.LinesOrdered);
                    var delivered = g.Sum(o => o.LinesDelivered);
                    return new SupplierMonth(g.Key.Year, g.Key.Month,
                        ordered == 0 ? 0 : (double)delivered / ordered,
                        g.Average(o => o.LeadDays),
                        ordered - delivered);
                })
                .ToList();
            var missing = orders
                .SelectMany(o => o.MissingProductIds)
                .GroupBy(id => id)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => (b.World.Products[g.Key], g.Count()))
                .ToList();
            result.Add(new SupplierStats
            {
                Wholesaler = w,
                Orders = orders.Count,
                LinesOrdered = orders.Sum(o => o.LinesOrdered),
                LinesDelivered = orders.Sum(o => o.LinesDelivered),
                AverageLeadDays = orders.Count == 0 ? 0 : orders.Average(o => o.LeadDays),
                LateDeliveryShare = orders.Count == 0 ? 0 : orders.Count(o => o.LeadDays > w.LeadTimeDays + 1) / (double)orders.Count,
                Purchases = Math.Round(orders.Sum(o => o.Value)),
                MissedMargin = Math.Round(orders.Sum(o => o.MissedMargin)),
                Months = monthsList,
                TopMissing = missing,
            });
        }

        return result;
    }

    public async Task<IReadOnlyList<ReorderLine>> GetReorderSuggestionsAsync(CancellationToken ct = default) =>
        (await store.CallAsync(ct)).ReorderSuggestions();
}

public sealed class MockInsightService(MockDataStore store) : IInsightService
{
    public async Task<MoneyAtRisk> GetMoneyAtRiskAsync(CancellationToken ct = default) =>
        (await store.CallAsync(ct)).MoneyAtRisk();

    public async Task<IReadOnlyList<ActionItem>> GetTodayActionsAsync(int max, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        return ActionPlanner.Rank(ActionPlanner.Candidates(b), max);
    }
}

public sealed class MockActionService(MockDataStore store) : IActionService
{
    private readonly Dictionary<string, (Action Undo, List<string> Ids)> _receipts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _done = new(StringComparer.Ordinal);
    private int _counter;

    public event Action? Changed;

    public Task<ActionReceipt> PerformAsync(ActionItem item, CancellationToken ct = default) =>
        PerformManyAsync([item], ct);

    public async Task<ActionReceipt> PerformManyAsync(IReadOnlyList<ActionItem> items, CancellationToken ct = default)
    {
        var b = await store.CallAsync(ct);
        var undos = new List<Action>();
        var ids = new List<string>();
        foreach (var item in items)
        {
            undos.Add(ActionPlanner.Apply(b, item));
            if (_done.Add(item.Id))
            {
                ids.Add(item.Id);
            }
        }

        var token = $"act-{++_counter}";
        _receipts[token] = (() => undos.ForEach(u => u()), ids);
        Changed?.Invoke();
        var kind = items.Count > 0 ? items[0].Kind : ActionKind.Promote;
        return new ActionReceipt(token, kind, items.Sum(i => i.Stake));
    }

    public async Task UndoAsync(string token, CancellationToken ct = default)
    {
        await store.CallAsync(ct);
        if (_receipts.Remove(token, out var receipt))
        {
            receipt.Undo();
            foreach (var id in receipt.Ids)
            {
                _done.Remove(id);
            }

            Changed?.Invoke();
        }
    }

    public bool IsDone(string actionId) => _done.Contains(actionId);
}
