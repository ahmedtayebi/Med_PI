namespace Officina.Core.Domain;

/// <summary>The three places money is lost. Each has one colour code in the UI.</summary>
public enum RiskSource
{
    Expiry,
    Dormant,
    Claims,
}

/// <summary>Money at risk today, broken down by source.</summary>
public sealed record MoneyAtRisk
{
    public required DateOnly AsOf { get; init; }
    public required decimal Expiry { get; init; }
    public required decimal Dormant { get; init; }
    public required decimal Claims { get; init; }
    public required int ExpiryLots { get; init; }
    public required int DormantProducts { get; init; }
    public required int ClaimBatches { get; init; }

    /// <summary>Total seven days ago, for a plain-language trend.</summary>
    public required decimal TotalLastWeek { get; init; }

    public decimal Total => Expiry + Dormant + Claims;
    public decimal Amount(RiskSource source) => source switch
    {
        RiskSource.Expiry => Expiry,
        RiskSource.Dormant => Dormant,
        _ => Claims,
    };
}

/// <summary>Verbs the app can perform. Every insight ends in one of these.</summary>
public enum ActionKind
{
    ReturnToWholesaler,
    Promote,
    Transfer,
    ChaseClaims,
    ResubmitClaim,
    Reorder,
}

/// <summary>A queued action for today. Text is composed by the UI from these structured fields.</summary>
public sealed record ActionItem
{
    public required string Id { get; init; }
    public required ActionKind Kind { get; init; }
    public required RiskSource? Source { get; init; }

    /// <summary>Dinars recovered or protected if the action is done.</summary>
    public required decimal Stake { get; init; }

    /// <summary>Days before the opportunity closes (expiry, return window, payment delay).</summary>
    public required int DaysLeft { get; init; }

    public int? ProductId { get; init; }
    public int? LotId { get; init; }
    public string? BatchId { get; init; }
    public int? WholesalerId { get; init; }
    public int Quantity { get; init; }
    public RejectionReason? Reason { get; init; }

    /// <summary>Ranking score: stake weighted by urgency.</summary>
    public double Score { get; init; }

    // Display context, as an API would return it with the action.
    public Product? Product { get; init; }
    public string? BatchNumber { get; init; }
    public DateOnly? Expiry { get; init; }
    public string? WholesalerName { get; init; }
    public int? CutoffHour { get; init; }
    public DateOnly? LastSale { get; init; }
    public DateOnly? ReturnUntil { get; init; }
    public DateOnly? OldestSubmitted { get; init; }
    public Payer? Payer { get; init; }
}

/// <summary>A lot approaching expiry, with what is likely to remain unsold.</summary>
public sealed record ExpiringLot
{
    public required Lot Lot { get; init; }
    public required Product Product { get; init; }
    public required Wholesaler Wholesaler { get; init; }
    public required int DaysLeft { get; init; }

    /// <summary>Units expected to sell before expiry at the current pace.</summary>
    public required int ExpectedSold { get; init; }

    /// <summary>Units likely to expire unsold.</summary>
    public required int UnitsAtRisk { get; init; }

    /// <summary>Value at cost of the units likely to expire unsold.</summary>
    public required decimal ValueAtRisk { get; init; }

    /// <summary>Value at cost of the whole lot.</summary>
    public required decimal LotValue { get; init; }

    /// <summary>Days left to return the lot to its wholesaler; negative when closed.</summary>
    public required int ReturnDaysLeft { get; init; }

    public bool Returnable => ReturnDaysLeft >= 0 && Wholesaler.ReturnWindowDays > 0;
    public ActionKind Recommended { get; init; }
}

/// <summary>A product with stock that no longer sells.</summary>
public sealed record DormantItem
{
    public required Product Product { get; init; }
    public required int Units { get; init; }
    public required decimal Value { get; init; }

    /// <summary>Last day with a sale; null when no sale in the whole history.</summary>
    public DateOnly? LastSale { get; init; }
    public required int DaysSinceSale { get; init; }
    public required int UnitsSoldLastYear { get; init; }
    public required ActionKind Recommended { get; init; }
    public required DateOnly NearestExpiry { get; init; }
}

/// <summary>A suggested order line, with the reasoning exposed.</summary>
public sealed record ReorderLine
{
    public required Product Product { get; init; }
    public required Wholesaler Wholesaler { get; init; }
    public required int Stock { get; init; }

    /// <summary>Average units per day over the last 90 days.</summary>
    public required double Velocity { get; init; }

    /// <summary>Seasonal multiplier expected for the coming weeks.</summary>
    public required double SeasonFactor { get; init; }
    public required double LeadTimeDays { get; init; }
    public required int CoverageDays { get; init; }
    public required int SafetyStock { get; init; }
    public required int Suggested { get; init; }

    /// <summary>Days before the shelf is empty at the expected pace.</summary>
    public required double DaysOfStock { get; init; }

    /// <summary>Margin lost per day while out of stock.</summary>
    public required decimal LostMarginPerDay { get; init; }

    public decimal LineCost => Suggested * Product.Cost;
    public bool Urgent => DaysOfStock <= LeadTimeDays + 1;
}

/// <summary>One day of sales, split the way the pharmacist reads it.</summary>
public sealed record SalesDay
{
    public required DateOnly Date { get; init; }
    public required decimal Reimbursable { get; init; }
    public required decimal NonReimbursableMedicine { get; init; }
    public required decimal Parapharmacy { get; init; }
    public required decimal Devices { get; init; }
    public required decimal Margin { get; init; }
    public required int Units { get; init; }
    public bool OnDuty { get; init; }

    public decimal Total => Reimbursable + NonReimbursableMedicine + Parapharmacy + Devices;
}

/// <summary>Average revenue for one weekday × hour slot.</summary>
public sealed record HeatCell(DayOfWeek Day, int Hour, decimal Revenue);

/// <summary>A product's contribution to margin over a period.</summary>
public sealed record MarginRank(Product Product, int Units, decimal Revenue, decimal Margin, double ShareOfMargin);

/// <summary>A month of sales for one product (drawer history).</summary>
public sealed record MonthUnits(int Year, int Month, int Units);

/// <summary>Claims overview.</summary>
public sealed record ClaimsSummary
{
    public required decimal Pending { get; init; }
    public required decimal Late { get; init; }
    public required decimal RejectedOpen { get; init; }
    public required decimal PaidLast30 { get; init; }
    public required double AveragePaymentDays { get; init; }
    public required int PendingBatches { get; init; }
    public required int LateBatches { get; init; }
    public required int RejectedBatches { get; init; }
}

/// <summary>Outstanding amount by age bucket.</summary>
public sealed record AgeingBucket(int FromDays, int? ToDays, decimal Cnas, decimal Casnos);

/// <summary>Rejections grouped by reason over a period.</summary>
public sealed record ReasonTotal(RejectionReason Reason, int InvoiceCount, decimal Amount, int Batches);

/// <summary>Observed performance of a wholesaler over the last months.</summary>
public sealed record SupplierStats
{
    public required Wholesaler Wholesaler { get; init; }
    public required int Orders { get; init; }
    public required int LinesOrdered { get; init; }
    public required int LinesDelivered { get; init; }
    public required double AverageLeadDays { get; init; }
    public required double LateDeliveryShare { get; init; }
    public required decimal Purchases { get; init; }

    /// <summary>Margin lost to lines the wholesaler could not deliver.</summary>
    public required decimal MissedMargin { get; init; }
    public required IReadOnlyList<SupplierMonth> Months { get; init; }
    public required IReadOnlyList<(Product Product, int Times)> TopMissing { get; init; }

    public double FillRate => LinesOrdered == 0 ? 0 : (double)LinesDelivered / LinesOrdered;
    public int Stockouts => LinesOrdered - LinesDelivered;
}

/// <summary>One month of a wholesaler's service.</summary>
public sealed record SupplierMonth(int Year, int Month, double FillRate, double LeadDays, int Stockouts);
