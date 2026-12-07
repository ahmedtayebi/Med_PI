using Officina.Core.Assistant;
using Officina.Core.Domain;
using Officina.Core.Services;

namespace Officina.Web.State;

/// <summary>A canned answer filled with live mock figures, plus where to go next.</summary>
public sealed record AssistantAnswer(string Text, string Route, string ScreenKey, QueryDialect Dialect);

/// <summary>Builds demo answers for the command bar. No model, no network: templates + mock data.</summary>
public sealed class AnswerBuilder(
    IInsightService insights,
    IInventoryService inventory,
    IReimbursementService claims,
    ISupplierService suppliers,
    ISalesService sales,
    IClock clock,
    Loc l)
{
    public async Task<AssistantAnswer?> AnswerAsync(string query)
    {
        var match = DemoAssistant.Match(query);
        if (match is null)
        {
            return null;
        }

        var today = clock.Today;
        switch (match.Intent)
        {
            case AssistantIntent.MoneyAtRisk:
            {
                var r = await insights.GetMoneyAtRiskAsync();
                var top = new[] { RiskSource.Expiry, RiskSource.Dormant, RiskSource.Claims }.MaxBy(r.Amount);
                return new(l.F("ans.MoneyAtRisk", l.Money(r.Total), l.Source(top).ToLowerInvariant(), l.Money(r.Amount(top))), "", "nav.today", match.Dialect);
            }

            case AssistantIntent.Expiry:
            {
                var lots = (await inventory.GetExpiringLotsAsync(180)).Where(x => x.UnitsAtRisk > 0).ToList();
                var first = lots.OrderBy(x => x.DaysLeft).FirstOrDefault(x => x.DaysLeft >= 0);
                return new(l.F("ans.Expiry", l.Money(lots.Sum(x => x.ValueAtRisk)),
                    first?.Product.Name ?? "—", first is null ? "" : l.DaysLeft(first.DaysLeft)), "peremptions", "nav.expiry", match.Dialect);
            }

            case AssistantIntent.Dormant:
            {
                var items = await inventory.GetDormantAsync(90);
                var top = items.FirstOrDefault();
                return new(l.F("ans.Dormant", l.Money(items.Sum(i => i.Value)), l.Products(items.Count),
                    top?.Product.Name ?? "—", top is null ? "" : l.Money(top.Value)), "stock-dormant", "nav.dormant", match.Dialect);
            }

            case AssistantIntent.Claims:
            {
                var s = await claims.GetSummaryAsync();
                return new(l.F("ans.Claims", l.Money(s.Pending + s.Late + s.RejectedOpen), l.Money(s.Late), l.Money(s.RejectedOpen)),
                    "remboursements", "nav.claims", match.Dialect);
            }

            case AssistantIntent.Reorder:
            {
                var lines = (await suppliers.GetReorderSuggestionsAsync()).Where(r => r.Urgent).ToList();
                var top = lines.GroupBy(r => r.Wholesaler.Name).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? "—";
                return new(l.F("ans.Reorder", l.Products(lines.Count), top), "commande", "nav.reorder", match.Dialect);
            }

            case AssistantIntent.Sales:
            {
                var days = await sales.GetDailyAsync(today.AddDays(-1), today.AddDays(-1));
                var d = days.FirstOrDefault();
                return new(l.F("ans.Sales", l.Money(d?.Total ?? 0), l.Money(d?.Margin ?? 0)), "ventes", "nav.sales", match.Dialect);
            }

            case AssistantIntent.Margin:
            {
                var rank = await sales.GetMarginRankingAsync(today.AddDays(-30), today.AddDays(-1), 1);
                var top = rank.FirstOrDefault();
                return new(l.F("ans.Margin", top?.Product.Name ?? "—", top is null ? "" : l.Money(top.Margin)), "ventes", "nav.sales", match.Dialect);
            }

            default:
            {
                var stats = await suppliers.GetStatsAsync(6);
                var best = stats.MaxBy(s => s.FillRate);
                var worst = stats.MaxBy(s => s.Stockouts);
                return new(l.F("ans.Wholesalers", best?.Wholesaler.Name ?? "—", best is null ? "" : l.Pct(best.FillRate), worst?.Wholesaler.Name ?? "—"),
                    "grossistes", "nav.wholesalers", match.Dialect);
            }
        }
    }
}
