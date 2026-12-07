using Officina.Core.Domain;

namespace Officina.Web.State;

/// <summary>
/// Builds actions from screen rows. Ids match the ones the Today queue uses, so an action done on
/// one screen disappears from every other screen.
/// </summary>
public static class ActionFactory
{
    private static string Prefix(ActionKind k) => k switch
    {
        ActionKind.ReturnToWholesaler => "ret",
        ActionKind.Promote => "promo",
        _ => "trf",
    };

    public static ActionItem ForLot(ExpiringLot x, DateOnly today, ActionKind? kind = null)
    {
        var k = kind ?? x.Recommended;
        return new ActionItem
        {
            Id = $"{Prefix(k)}-lot-{x.Lot.Id}",
            Kind = k,
            Source = RiskSource.Expiry,
            Stake = x.ValueAtRisk,
            DaysLeft = k == ActionKind.ReturnToWholesaler ? x.ReturnDaysLeft : Math.Max(0, x.DaysLeft),
            ProductId = x.Product.Id,
            LotId = x.Lot.Id,
            WholesalerId = x.Wholesaler.Id,
            Quantity = x.UnitsAtRisk,
            Product = x.Product,
            BatchNumber = x.Lot.BatchNumber,
            Expiry = x.Lot.Expiry,
            WholesalerName = x.Wholesaler.Name,
            ReturnUntil = x.Returnable ? today.AddDays(x.ReturnDaysLeft) : null,
        };
    }

    public static ActionItem ForDormant(DormantItem d, ActionKind? kind = null)
    {
        var k = kind ?? d.Recommended;
        return new ActionItem
        {
            Id = $"{Prefix(k)}-prod-{d.Product.Id}",
            Kind = k,
            Source = RiskSource.Dormant,
            Stake = d.Value,
            DaysLeft = 0,
            ProductId = d.Product.Id,
            Quantity = d.Units,
            Product = d.Product,
            Expiry = d.NearestExpiry,
            LastSale = d.LastSale,
        };
    }

    /// <summary>One order line. The quantity can differ from the suggestion when the pharmacist edits it.</summary>
    public static ActionItem ForOrderLine(ReorderLine r, int quantity) => new()
    {
        Id = $"order-p-{r.Product.Id}",
        Kind = ActionKind.Reorder,
        Source = null,
        Stake = r.LostMarginPerDay * (decimal)Math.Max(1, r.LeadTimeDays),
        DaysLeft = 0,
        ProductId = r.Product.Id,
        WholesalerId = r.Wholesaler.Id,
        Quantity = quantity,
        Product = r.Product,
        WholesalerName = r.Wholesaler.Name,
        CutoffHour = r.Wholesaler.CutoffHour,
    };

    /// <summary>Chase late batches of one payer (same id as the Today queue).</summary>
    public static ActionItem ChaseLate(Payer payer, IReadOnlyList<ClaimBatch> late) => new()
    {
        Id = $"chase-{payer.ToString().ToLowerInvariant()}",
        Kind = ActionKind.ChaseClaims,
        Source = RiskSource.Claims,
        Stake = late.Sum(c => c.AmountOutstanding),
        DaysLeft = 0,
        BatchId = string.Join(',', late.Select(c => c.Id)),
        Quantity = late.Count,
        Payer = payer,
        OldestSubmitted = late.Count == 0 ? null : late.Min(c => c.SubmittedOn),
    };

    public static ActionItem ChaseOne(ClaimBatch c) => new()
    {
        Id = $"chase-batch-{c.Id}",
        Kind = ActionKind.ChaseClaims,
        Source = RiskSource.Claims,
        Stake = c.AmountOutstanding,
        DaysLeft = 0,
        BatchId = c.Id,
        Quantity = 1,
        Payer = c.Payer,
        OldestSubmitted = c.SubmittedOn,
    };

    public static ActionItem Resubmit(ClaimBatch c) => new()
    {
        Id = $"resub-{c.Id}",
        Kind = ActionKind.ResubmitClaim,
        Source = RiskSource.Claims,
        Stake = c.AmountRejected,
        DaysLeft = 0,
        BatchId = c.Id,
        Quantity = c.Rejections.Sum(r => r.InvoiceCount),
        Reason = c.Rejections.Count == 0 ? null : c.Rejections.MaxBy(r => r.Amount)!.Reason,
        Payer = c.Payer,
        OldestSubmitted = c.SubmittedOn,
    };

    /// <summary>
    /// A shelf decision with no stock effect (put a high-margin product forward). Recorded and undoable,
    /// but it leaves inventory untouched.
    /// </summary>
    public static ActionItem Feature(Product p, decimal margin) => new()
    {
        Id = $"feature-{p.Id}",
        Kind = ActionKind.Promote,
        Source = null,
        Stake = margin,
        DaysLeft = 0,
        Product = p,
    };

    /// <summary>Move often-missing products to a better wholesaler (preference only, no order).</summary>
    public static ActionItem Shift(Wholesaler from, Wholesaler to, int products, decimal missedMargin) => new()
    {
        Id = $"shift-{from.Id}-{to.Id}",
        Kind = ActionKind.Reorder,
        Source = null,
        Stake = missedMargin,
        DaysLeft = 0,
        Quantity = products,
        WholesalerName = to.Name,
    };
}
