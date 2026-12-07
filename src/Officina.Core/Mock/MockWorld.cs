using Officina.Core.Domain;

namespace Officina.Core.Mock;

/// <summary>
/// The whole generated dataset. Built once from a seed and an anchor date, then read by the mock services.
/// Daily units are stored densely: one array of <see cref="Days"/> entries per product, index 0 = first day.
/// </summary>
public sealed class MockWorld
{
    public required ulong Seed { get; init; }
    public required DateOnly Today { get; init; }
    public required DateOnly FirstDay { get; init; }
    public required int Days { get; init; }

    public required IReadOnlyList<Product> Products { get; init; }
    public required IReadOnlyList<Lot> Lots { get; init; }
    public required IReadOnlyList<Wholesaler> Wholesalers { get; init; }
    public required IReadOnlyList<ClaimBatch> Claims { get; init; }

    /// <summary>Units sold per product per day. Indexed by product id.</summary>
    public required ushort[][] DailyUnits { get; init; }

    /// <summary>Days the pharmacy was on night duty (pharmacie de garde).</summary>
    public required IReadOnlySet<DateOnly> DutyDays { get; init; }

    /// <summary>Supplier order history (last months), aggregated per order.</summary>
    public required IReadOnlyList<SupplierOrder> Orders { get; init; }

    public int DayIndex(DateOnly date) => date.DayNumber - FirstDay.DayNumber;

    public DateOnly DateAt(int index) => FirstDay.AddDays(index);

    public Product Product(int id) => Products[id];

    public Wholesaler Wholesaler(int id) => Wholesalers[id];
}

/// <summary>One historical order to a wholesaler.</summary>
public sealed record SupplierOrder
{
    public required int WholesalerId { get; init; }
    public required DateOnly OrderedOn { get; init; }
    public required double LeadDays { get; init; }
    public required int LinesOrdered { get; init; }
    public required int LinesDelivered { get; init; }
    public required decimal Value { get; init; }
    public required decimal MissedMargin { get; init; }

    /// <summary>Products that could not be delivered on this order.</summary>
    public required IReadOnlyList<int> MissingProductIds { get; init; }
}
