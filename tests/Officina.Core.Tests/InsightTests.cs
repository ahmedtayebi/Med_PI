using Officina.Core.Domain;
using Officina.Core.Mock;
using Officina.Core.Services;

namespace Officina.Core.Tests;

public class InsightTests
{
    private static (MockDataStore Store, MockInsightService Insights, MockActionService Actions) Create()
    {
        var store = new MockDataStore(new FixedClock(new DateTime(2026, 12, 7, 9, 0, 0)), new MockOptions());
        return (store, new MockInsightService(store), new MockActionService(store));
    }

    [Fact]
    public async Task Money_at_risk_is_the_sum_of_its_three_sources()
    {
        var (_, insights, _) = Create();
        var r = await insights.GetMoneyAtRiskAsync();
        Assert.True(r.Expiry > 0);
        Assert.True(r.Dormant > 0);
        Assert.True(r.Claims > 0);
        Assert.Equal(r.Expiry + r.Dormant + r.Claims, r.Total);
    }

    [Fact]
    public async Task Today_queue_is_ranked_varied_and_ends_in_verbs()
    {
        var (_, insights, _) = Create();
        var queue = await insights.GetTodayActionsAsync(6);
        Assert.Equal(6, queue.Count);
        Assert.True(queue.Select(q => q.Kind).Distinct().Count() >= 3);
        Assert.All(queue, q => Assert.True(q.Stake > 0 || q.Kind == ActionKind.Reorder));
        Assert.Equal(queue.Count, queue.Select(q => q.Id).Distinct().Count());
    }

    [Fact]
    public async Task Performing_an_action_lowers_risk_and_undo_restores_it()
    {
        var (_, insights, actions) = Create();
        var before = await insights.GetMoneyAtRiskAsync();
        var item = (await insights.GetTodayActionsAsync(6)).First(a => a.Source is not null);

        var receipt = await actions.PerformAsync(item);
        var during = await insights.GetMoneyAtRiskAsync();
        Assert.True(during.Total < before.Total);
        Assert.True(actions.IsDone(item.Id));
        Assert.DoesNotContain(await insights.GetTodayActionsAsync(6), a => a.Id == item.Id);

        await actions.UndoAsync(receipt.Token);
        var after = await insights.GetMoneyAtRiskAsync();
        Assert.Equal(before.Total, after.Total);
        Assert.False(actions.IsDone(item.Id));
    }

    [Fact]
    public async Task Expiring_lot_units_split_between_sold_and_at_risk()
    {
        var (store, _, _) = Create();
        var inventory = new MockInventoryService(store);
        var lots = await inventory.GetExpiringLotsAsync(365);
        Assert.NotEmpty(lots);
        Assert.All(lots, l => Assert.Equal(l.Lot.Quantity, l.ExpectedSold + l.UnitsAtRisk));
        Assert.All(lots.Where(l => l.DaysLeft <= 0), l => Assert.Equal(0, l.ExpectedSold));
    }

    [Fact]
    public async Task Reorder_lines_show_their_reasoning()
    {
        var (store, _, _) = Create();
        var lines = await new MockSupplierService(store).GetReorderSuggestionsAsync();
        Assert.NotEmpty(lines);
        Assert.All(lines, l =>
        {
            Assert.True(l.Suggested > 0);
            Assert.True(l.Velocity > 0);
            Assert.True(l.CoverageDays >= 8);
            Assert.InRange(l.SeasonFactor, 0.2, 5);
        });
        Assert.Contains(lines, l => l.Urgent);
    }

    [Fact]
    public async Task Search_finds_by_dci_without_accents_and_by_barcode()
    {
        var (store, _, _) = Create();
        var inventory = new MockInventoryService(store);
        var hits = await inventory.SearchAsync("paracetamol 1 g", 10);
        Assert.NotEmpty(hits);
        Assert.All(hits, p => Assert.Contains("Paracétamol", p.Name, StringComparison.Ordinal));

        var any = (await inventory.GetProductAsync(10))!;
        Assert.Equal(any, await inventory.FindByBarcodeAsync(any.Barcode));
    }

    [Fact]
    public async Task Supplier_stats_rank_fill_rate_as_configured()
    {
        var (store, _, _) = Create();
        var stats = await new MockSupplierService(store).GetStatsAsync(6);
        Assert.Equal(5, stats.Count);
        var best = stats.MaxBy(s => s.FillRate)!;
        Assert.Equal("Cèdre Répartition", best.Wholesaler.Name);
        Assert.All(stats, s => Assert.InRange(s.FillRate, 0.5, 1.0));
    }
}
