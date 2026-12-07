using Officina.Core.Domain;
using Officina.Core.Text;

namespace Officina.Core.Mock;

/// <summary>
/// In-memory "server": the generated world plus the state changed by actions, and the analytics
/// a real API would compute. Thread-safety is not needed in single-threaded WebAssembly.
/// </summary>
public sealed class MockBackend
{
    public const int ExpiryHorizonDays = 180;
    public const int DormantDays = 90;
    public const int LateAfterDays = 30;

    private readonly List<Lot>[] _lotsByProduct;
    private readonly int[] _lastSaleIndex;
    private SalesDay[]? _salesDays;

    public MockBackend(MockWorld world)
    {
        World = world;
        _lotsByProduct = new List<Lot>[world.Products.Count];
        for (var i = 0; i < _lotsByProduct.Length; i++)
        {
            _lotsByProduct[i] = [];
        }

        foreach (var lot in world.Lots)
        {
            _lotsByProduct[lot.ProductId].Add(lot);
        }

        foreach (var list in _lotsByProduct)
        {
            list.Sort((a, b) => a.Expiry.CompareTo(b.Expiry));
        }

        _lastSaleIndex = new int[world.Products.Count];
        for (var i = 0; i < world.Products.Count; i++)
        {
            var series = world.DailyUnits[i];
            var last = -1;
            for (var t = series.Length - 1; t >= 0; t--)
            {
                if (series[t] > 0)
                {
                    last = t;
                    break;
                }
            }

            _lastSaleIndex[i] = last;
        }
    }

    public MockWorld World { get; }

    // ------------------------------------------------------------ mutable state (actions)

    /// <summary>Lots returned, transferred or pushed: no longer counted at risk.</summary>
    public HashSet<int> ResolvedLots { get; } = [];

    /// <summary>Products transferred or handled as a whole.</summary>
    public HashSet<int> ResolvedProducts { get; } = [];

    /// <summary>Claim batches chased or corrected.</summary>
    public HashSet<string> ResolvedBatches { get; } = new(StringComparer.Ordinal);

    /// <summary>Products already ordered today.</summary>
    public HashSet<int> OrderedProducts { get; } = [];

    // ------------------------------------------------------------ basic lookups

    public IReadOnlyList<Lot> LotsOf(int productId) => _lotsByProduct[productId];

    public IEnumerable<Lot> LiveLots(int productId) =>
        ResolvedProducts.Contains(productId)
            ? []
            : _lotsByProduct[productId].Where(l => !ResolvedLots.Contains(l.Id));

    public int Stock(int productId) => LiveLots(productId).Sum(l => l.Quantity);

    /// <summary>Average units per day over the <paramref name="days"/> days ending the day before <paramref name="asOf"/>.</summary>
    public double Velocity(int productId, int days, DateOnly? asOf = null)
    {
        var end = World.DayIndex(asOf ?? World.Today);
        end = Math.Clamp(end, 0, World.Days);
        var start = Math.Max(0, end - days);
        if (end <= start)
        {
            return 0;
        }

        var series = World.DailyUnits[productId];
        var sum = 0;
        for (var t = start; t < end; t++)
        {
            sum += series[t];
        }

        return (double)sum / (end - start);
    }

    public DateOnly? LastSale(int productId, DateOnly? asOf = null)
    {
        var limit = World.DayIndex(asOf ?? World.Today);
        var idx = _lastSaleIndex[productId];
        if (idx >= limit)
        {
            var series = World.DailyUnits[productId];
            idx = -1;
            for (var t = Math.Min(limit, series.Length) - 1; t >= 0; t--)
            {
                if (series[t] > 0)
                {
                    idx = t;
                    break;
                }
            }
        }

        return idx < 0 ? null : World.DateAt(idx);
    }

    /// <summary>Expected seasonal multiplier for the next <paramref name="days"/> days relative to the last 90.</summary>
    public double SeasonRatio(Product p, DateOnly asOf, int days)
    {
        var key = ((int)p.Season, asOf.DayNumber, days);
        if (_seasonCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var value = ComputeSeasonRatio(p.Season, asOf, days);
        _seasonCache[key] = value;
        return value;
    }

    private readonly Dictionary<(int, int, int), double> _seasonCache = [];

    private static double ComputeSeasonRatio(SeasonProfile season, DateOnly asOf, int days)
    {
        double ahead = 0;
        var n = Math.Max(1, days);
        for (var d = 0; d < n; d++)
        {
            ahead += Seasonality.Factor(season, asOf.AddDays(d));
        }

        ahead /= n;
        double past = 0;
        for (var d = 1; d <= 90; d++)
        {
            past += Seasonality.Factor(season, asOf.AddDays(-d));
        }

        past /= 90;
        return past <= 0 ? 1 : ahead / past;
    }

    // ------------------------------------------------------------ expiry

    public List<ExpiringLot> ExpiringLots(int horizonDays, DateOnly? asOf = null, bool applyState = true)
    {
        var today = asOf ?? World.Today;
        var result = new List<ExpiringLot>();
        for (var pid = 0; pid < World.Products.Count; pid++)
        {
            var lots = applyState ? LiveLots(pid).ToList() : [.. _lotsByProduct[pid]];
            if (lots.Count == 0 || lots[0].Expiry.DayNumber - today.DayNumber > horizonDays)
            {
                continue;
            }

            var p = World.Products[pid];
            var velocity = Velocity(pid, 90, today);
            var dormant = IsDormant(pid, today);
            double cumulative = 0;
            foreach (var lot in lots)
            {
                var daysLeft = lot.Expiry.DayNumber - today.DayNumber;
                var sellable = dormant || daysLeft <= 0
                    ? 0
                    : velocity * daysLeft * SeasonRatio(p, today, Math.Min(daysLeft, 120));
                var expected = (int)Math.Floor(Math.Clamp(sellable - cumulative, 0, lot.Quantity));
                cumulative += expected;
                if (daysLeft > horizonDays)
                {
                    continue;
                }

                var w = World.Wholesaler(lot.WholesalerId);
                var atRisk = lot.Quantity - expected;
                var returnDaysLeft = w.ReturnWindowDays > 0 ? daysLeft - w.ReturnWindowDays : -1;
                var returnable = returnDaysLeft >= 0 && w.ReturnWindowDays > 0;
                var recommended = atRisk == 0
                    ? ActionKind.Promote
                    : returnable
                        ? ActionKind.ReturnToWholesaler
                        : velocity > 0.02 && daysLeft > 14
                            ? ActionKind.Promote
                            : ActionKind.Transfer;

                result.Add(new ExpiringLot
                {
                    Lot = lot,
                    Product = p,
                    Wholesaler = w,
                    DaysLeft = daysLeft,
                    ExpectedSold = expected,
                    UnitsAtRisk = atRisk,
                    ValueAtRisk = Math.Round(atRisk * p.Cost, 2),
                    LotValue = Math.Round(lot.Quantity * p.Cost, 2),
                    ReturnDaysLeft = returnDaysLeft,
                    Recommended = recommended,
                });
            }
        }

        result.Sort((a, b) => a.Lot.Expiry.CompareTo(b.Lot.Expiry));
        return result;
    }

    // ------------------------------------------------------------ dormant

    public bool IsDormant(int productId, DateOnly asOf, int minDays = DormantDays)
    {
        var last = LastSale(productId, asOf);
        var since = last is null ? int.MaxValue : asOf.DayNumber - last.Value.DayNumber;
        return since >= minDays;
    }

    public List<DormantItem> Dormant(int minDays, DateOnly? asOf = null, bool applyState = true)
    {
        var today = asOf ?? World.Today;
        var result = new List<DormantItem>();
        for (var pid = 0; pid < World.Products.Count; pid++)
        {
            // Expired lots are a realised loss, not dormant capital: they are only withdrawn.
            var lots = (applyState ? LiveLots(pid) : _lotsByProduct[pid]).Where(l => l.Expiry > today).ToList();
            if (lots.Count == 0)
            {
                continue;
            }

            var last = LastSale(pid, today);
            var since = last is null ? World.Days + 30 : today.DayNumber - last.Value.DayNumber;
            if (since < minDays)
            {
                continue;
            }

            var p = World.Products[pid];
            var units = lots.Sum(l => l.Quantity);
            var yearUnits = (int)Math.Round(Velocity(pid, 365, today) * 365);
            var returnable = lots.Any(l =>
            {
                var w = World.Wholesaler(l.WholesalerId);
                return w.ReturnWindowDays > 0 && l.Expiry.DayNumber - today.DayNumber >= w.ReturnWindowDays;
            });

            // A seasonal product whose season is coming is better pushed than sent away.
            var seasonComing = p.Season != SeasonProfile.Flat && SeasonRatio(p, today, 60) > 1.25;
            var recommended = seasonComing
                ? ActionKind.Promote
                : returnable
                    ? ActionKind.ReturnToWholesaler
                    : ActionKind.Transfer;

            result.Add(new DormantItem
            {
                Product = p,
                Units = units,
                Value = Math.Round(units * p.Cost, 2),
                LastSale = last,
                DaysSinceSale = since,
                UnitsSoldLastYear = yearUnits,
                Recommended = recommended,
                NearestExpiry = lots.Min(l => l.Expiry),
            });
        }

        result.Sort((a, b) => b.Value.CompareTo(a.Value));
        return result;
    }

    // ------------------------------------------------------------ claims

    public IEnumerable<ClaimBatch> OpenClaims(DateOnly? asOf = null, bool applyState = true)
    {
        var today = asOf ?? World.Today;
        foreach (var b in World.Claims)
        {
            if (b.SubmittedOn > today || (applyState && ResolvedBatches.Contains(b.Id)))
            {
                continue;
            }

            var status = StatusAt(b, today);
            if (status is ClaimStatus.Late or ClaimStatus.Rejected)
            {
                yield return b;
            }
        }
    }

    /// <summary>Status of a batch as it was on a given date (for last-week comparisons).</summary>
    public static ClaimStatus StatusAt(ClaimBatch b, DateOnly date)
    {
        if (b.PaidOn is { } paid && paid <= date)
        {
            return b.Status == ClaimStatus.Rejected ? ClaimStatus.Rejected : ClaimStatus.Paid;
        }

        return date.DayNumber - b.SubmittedOn.DayNumber > LateAfterDays ? ClaimStatus.Late : ClaimStatus.Pending;
    }

    public decimal ClaimAtRisk(ClaimBatch b, DateOnly date) => StatusAt(b, date) switch
    {
        ClaimStatus.Late => b.Amount - (b.PaidOn is { } p && p <= date ? b.AmountPaid : 0),
        ClaimStatus.Rejected => b.AmountRejected,
        _ => 0,
    };

    // ------------------------------------------------------------ money at risk

    public MoneyAtRisk MoneyAtRisk()
    {
        var today = World.Today;
        var (e, d, c, el, dp, cb) = RiskAt(today, applyState: true);
        var (e7, d7, c7, _, _, _) = RiskAt(today.AddDays(-7), applyState: false);
        return new MoneyAtRisk
        {
            AsOf = today,
            Expiry = e,
            Dormant = d,
            Claims = c,
            ExpiryLots = el,
            DormantProducts = dp,
            ClaimBatches = cb,
            TotalLastWeek = e7 + d7 + c7,
        };
    }

    private (decimal Expiry, decimal Dormant, decimal Claims, int Lots, int Products, int Batches) RiskAt(DateOnly asOf, bool applyState)
    {
        // Already expired lots are lost, not at risk: they appear on the expiry screen for withdrawal only.
        var expiring = ExpiringLots(ExpiryHorizonDays, asOf, applyState).Where(x => x.UnitsAtRisk > 0 && x.DaysLeft >= 0).ToList();
        var expiry = expiring.Sum(x => x.ValueAtRisk);
        var countedLots = expiring.Select(x => x.Lot.Id).ToHashSet();

        // Dormant value without double counting lots already at risk of expiry.
        decimal dormant = 0;
        var dormantItems = Dormant(DormantDays, asOf, applyState);
        foreach (var item in dormantItems)
        {
            var lots = applyState ? LiveLots(item.Product.Id) : _lotsByProduct[item.Product.Id];
            dormant += lots.Where(l => !countedLots.Contains(l.Id) && l.Expiry > asOf).Sum(l => l.Quantity * item.Product.Cost);
        }

        var claims = OpenClaims(asOf, applyState).ToList();
        return (Math.Round(expiry), Math.Round(dormant), Math.Round(claims.Sum(b => ClaimAtRisk(b, asOf))),
            expiring.Count, dormantItems.Count, claims.Count);
    }

    // ------------------------------------------------------------ reorder

    public List<ReorderLine> ReorderSuggestions()
    {
        var today = World.Today;
        var result = new List<ReorderLine>();
        for (var pid = 0; pid < World.Products.Count; pid++)
        {
            if (OrderedProducts.Contains(pid))
            {
                continue;
            }

            var velocity = Velocity(pid, 90, today);
            if (velocity < 0.03 || IsDormant(pid, today, 45))
            {
                continue;
            }

            var p = World.Products[pid];
            var w = World.Wholesaler(p.PrimaryWholesalerId);
            var stock = LiveLots(pid).Where(l => l.Expiry > today).Sum(l => l.Quantity);
            var coverage = (int)Math.Ceiling(w.LeadTimeDays) + 7;
            var season = SeasonRatio(p, today, coverage + 7);
            var demand = velocity * season;
            var safety = (int)Math.Ceiling(1.65 * Math.Sqrt(demand * (w.LeadTimeDays + 1)) / Math.Max(0.6, w.FillRate));
            var reorderPoint = (demand * w.LeadTimeDays) + safety;
            if (stock > reorderPoint)
            {
                continue;
            }

            var suggested = (int)Math.Ceiling((demand * coverage) + safety - stock);
            if (suggested <= 0)
            {
                continue;
            }

            result.Add(new ReorderLine
            {
                Product = p,
                Wholesaler = w,
                Stock = stock,
                Velocity = velocity,
                SeasonFactor = season,
                LeadTimeDays = w.LeadTimeDays,
                CoverageDays = coverage,
                SafetyStock = safety,
                Suggested = suggested,
                DaysOfStock = demand <= 0 ? 999 : stock / demand,
                LostMarginPerDay = Math.Round((decimal)demand * p.UnitMargin, 2),
            });
        }

        result.Sort((a, b) => a.DaysOfStock.CompareTo(b.DaysOfStock));
        return result;
    }

    // ------------------------------------------------------------ sales

    public SalesDay[] SalesDays()
    {
        if (_salesDays is not null)
        {
            return _salesDays;
        }

        var days = World.Days;
        var reimb = new decimal[days];
        var nonReimb = new decimal[days];
        var para = new decimal[days];
        var devices = new decimal[days];
        var margin = new decimal[days];
        var units = new int[days];
        for (var pid = 0; pid < World.Products.Count; pid++)
        {
            var p = World.Products[pid];
            var series = World.DailyUnits[pid];
            for (var t = 0; t < days; t++)
            {
                var q = series[t];
                if (q == 0)
                {
                    continue;
                }

                var revenue = q * p.Price;
                switch (p.Kind)
                {
                    case ProductKind.Medicine when p.Reimbursable:
                        reimb[t] += revenue;
                        break;
                    case ProductKind.Medicine:
                        nonReimb[t] += revenue;
                        break;
                    case ProductKind.Parapharmacy:
                        para[t] += revenue;
                        break;
                    default:
                        devices[t] += revenue;
                        break;
                }

                margin[t] += q * p.UnitMargin;
                units[t] += q;
            }
        }

        var result = new SalesDay[days];
        for (var t = 0; t < days; t++)
        {
            var date = World.DateAt(t);
            result[t] = new SalesDay
            {
                Date = date,
                Reimbursable = reimb[t],
                NonReimbursableMedicine = nonReimb[t],
                Parapharmacy = para[t],
                Devices = devices[t],
                Margin = Math.Round(margin[t], 2),
                Units = units[t],
                OnDuty = World.DutyDays.Contains(date),
            };
        }

        _salesDays = result;
        return result;
    }

    public List<HeatCell> Heatmap(DateOnly from, DateOnly to)
    {
        var sums = new decimal[7, 24];
        var counts = new int[7];
        foreach (var day in SalesDays())
        {
            if (day.Date < from || day.Date > to)
            {
                continue;
            }

            var profile = Seasonality.HourProfile(day.Date, day.OnDuty);
            var rng = Rng.For(World.Seed, 700_000UL + (ulong)day.Date.DayNumber);
            var dow = (int)day.Date.DayOfWeek;
            counts[dow]++;
            for (var h = 0; h < 24; h++)
            {
                if (profile[h] <= 0)
                {
                    continue;
                }

                var noise = (decimal)rng.Range(0.85, 1.15);
                sums[dow, h] += day.Total * (decimal)profile[h] * noise;
            }
        }

        var cells = new List<HeatCell>(7 * 24);
        for (var d = 0; d < 7; d++)
        {
            for (var h = 0; h < 24; h++)
            {
                var avg = counts[d] == 0 ? 0 : sums[d, h] / counts[d];
                cells.Add(new HeatCell((DayOfWeek)d, h, Math.Round(avg)));
            }
        }

        return cells;
    }

    public List<MarginRank> MarginRanking(DateOnly from, DateOnly to, int top)
    {
        var start = Math.Max(0, World.DayIndex(from));
        var end = Math.Min(World.Days - 1, World.DayIndex(to));
        var rows = new List<(Product P, int Units, decimal Revenue, decimal Margin)>();
        decimal totalMargin = 0;
        for (var pid = 0; pid < World.Products.Count; pid++)
        {
            var series = World.DailyUnits[pid];
            var u = 0;
            for (var t = start; t <= end; t++)
            {
                u += series[t];
            }

            if (u == 0)
            {
                continue;
            }

            var p = World.Products[pid];
            var m = u * p.UnitMargin;
            totalMargin += m;
            rows.Add((p, u, u * p.Price, m));
        }

        return rows
            .OrderByDescending(r => r.Margin)
            .Take(top)
            .Select(r => new MarginRank(r.P, r.Units, Math.Round(r.Revenue), Math.Round(r.Margin),
                totalMargin == 0 ? 0 : (double)(r.Margin / totalMargin)))
            .ToList();
    }

    public List<MonthUnits> ProductMonths(int productId, int months)
    {
        var series = World.DailyUnits[productId];
        var buckets = new Dictionary<(int, int), int>();
        for (var t = 0; t < series.Length; t++)
        {
            var date = World.DateAt(t);
            var key = (date.Year, date.Month);
            buckets[key] = buckets.GetValueOrDefault(key) + series[t];
        }

        var result = new List<MonthUnits>();
        var cursor = new DateOnly(World.Today.Year, World.Today.Month, 1).AddMonths(-months + 1);
        for (var i = 0; i < months; i++)
        {
            var key = (cursor.Year, cursor.Month);
            result.Add(new MonthUnits(cursor.Year, cursor.Month, buckets.GetValueOrDefault(key)));
            cursor = cursor.AddMonths(1);
        }

        return result;
    }

    // ------------------------------------------------------------ search

    public List<Product> Search(string query, int limit)
    {
        var q = TextNormalizer.Normalize(query);
        if (q.Length == 0)
        {
            return [];
        }

        if (q.All(char.IsDigit) && q.Length >= 4)
        {
            return World.Products.Where(p => p.Barcode.Contains(q, StringComparison.Ordinal)).Take(limit).ToList();
        }

        var tokens = TextNormalizer.Tokens(q);
        var scored = new List<(Product P, int Score)>();
        foreach (var p in World.Products)
        {
            var hay = TextNormalizer.Normalize(p.Name + " " + p.Pack);
            var score = 0;
            var ok = true;
            foreach (var t in tokens)
            {
                var idx = hay.IndexOf(t, StringComparison.Ordinal);
                if (idx < 0)
                {
                    ok = false;
                    break;
                }

                score += idx == 0 ? 30 : hay[idx - 1] == ' ' ? 15 : 3;
            }

            if (ok)
            {
                // Prefer products that actually sell.
                score += (int)Math.Min(20, Velocity(p.Id, 90) * 10);
                scored.Add((p, score));
            }
        }

        return scored.OrderByDescending(s => s.Score).ThenBy(s => s.P.Name, StringComparer.Ordinal).Take(limit).Select(s => s.P).ToList();
    }
}
