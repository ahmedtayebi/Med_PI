using System.Globalization;
using Officina.Core.Domain;

namespace Officina.Core.Mock;

/// <summary>
/// Deterministic, seeded generator for a realistic Algerian officine:
/// ~1,500 products, lots, 18 months of daily sales, 5 fictional wholesalers,
/// CNAS/CASNOS invoice batches. Contains no patient data.
/// </summary>
public static partial class MockDataGenerator
{
    [System.Text.RegularExpressions.GeneratedRegex(@"(?<=[A-Za-zµ%)]),")]
    private static partial System.Text.RegularExpressions.Regex DoseSeparatorRegex();

    private static readonly System.Text.RegularExpressions.Regex DoseSeparator = DoseSeparatorRegex();

    public const ulong DefaultSeed = 0x0FF1C1A2026UL;

    /// <summary>Months of sales history generated before the anchor date.</summary>
    public const int HistoryMonths = 18;

    public static MockWorld Generate(DateOnly today, ulong seed = DefaultSeed)
    {
        var firstDay = today.AddMonths(-HistoryMonths);
        var days = today.DayNumber - firstDay.DayNumber; // history ends yesterday

        var wholesalers = BuildWholesalers();
        var products = BuildProducts(seed, wholesalers.Count);
        var duty = BuildDutyDays(seed, firstDay, today);
        var profiles = BuildProfiles(seed, products, days);
        var units = BuildSales(seed, products, profiles, firstDay, days, duty);
        var lots = BuildLots(seed, products, profiles, units, today, days);
        var claims = BuildClaims(seed, products, units, firstDay, today, days);
        var orders = BuildOrders(seed, products, wholesalers, profiles, today);

        return new MockWorld
        {
            Seed = seed,
            Today = today,
            FirstDay = firstDay,
            Days = days,
            Products = products,
            Lots = lots,
            Wholesalers = wholesalers,
            Claims = claims,
            DailyUnits = units,
            DutyDays = duty,
            Orders = orders,
        };
    }

    // ---------------------------------------------------------------- wholesalers

    private static List<Wholesaler> BuildWholesalers()
    {
        var list = new List<Wholesaler>();
        for (var i = 0; i < CatalogData.Wholesalers.Length; i++)
        {
            var w = CatalogData.Wholesalers[i];
            list.Add(new Wholesaler
            {
                Id = i,
                Name = w.Name,
                City = w.City,
                LeadTimeDays = w.Lead,
                FillRate = w.Fill,
                ReturnWindowDays = w.ReturnDays,
                Discount = w.Discount,
                CutoffHour = w.Cutoff,
            });
        }

        return list;
    }

    /// <summary>Share of purchases per wholesaler, used to assign primary suppliers.</summary>
    private static readonly double[] WholesalerShare = [0.34, 0.24, 0.12, 0.19, 0.11];

    private static int PickWholesaler(Rng rng)
    {
        var x = rng.NextDouble();
        for (var i = 0; i < WholesalerShare.Length; i++)
        {
            x -= WholesalerShare[i];
            if (x <= 0)
            {
                return i;
            }
        }

        return 0;
    }

    // ---------------------------------------------------------------- products

    private static List<Product> BuildProducts(ulong seed, int wholesalerCount)
    {
        var rng = Rng.For(seed, 1);
        var list = new List<Product>(1600);

        foreach (var dci in CatalogData.Medicines)
        {
            for (var p = 0; p < dci.Presentations.Length; p++)
            {
                var parts = dci.Presentations[p].Split('@');
                var form = parts[0];
                // Doses use French decimal commas ("62,5 mg"), so only a comma right after a unit separates two doses.
                var doses = DoseSeparator.Split(parts[1]).Select(d => d.Trim()).ToArray();
                var packs = CatalogData.PacksFor(form);
                var formFactor = FormPriceFactor(form);
                for (var d = 0; d < doses.Length; d++)
                {
                    for (var k = 0; k < packs.Length; k++)
                    {
                        var basePrice = dci.Price * (decimal)formFactor * (decimal)Math.Pow(1.32, d) * (decimal)Math.Pow(1.75, k);
                        var price = RoundPrice(basePrice * (decimal)rng.Range(0.92, 1.08));
                        var cost = Math.Round(price / (1m + RegulatedMarkup(price)), 2);
                        list.Add(new Product
                        {
                            Id = list.Count,
                            Barcode = Ean13(seed, list.Count),
                            Name = $"{dci.Name} {doses[d]}, {form}",
                            Pack = packs[k],
                            Dci = dci.Name,
                            Kind = ProductKind.Medicine,
                            Family = dci.Family,
                            Season = dci.Season,
                            Price = price,
                            Cost = cost,
                            Reimbursable = dci.Reimbursable,
                            PrimaryWholesalerId = PickWholesaler(rng) % wholesalerCount,
                        });
                    }
                }
            }
        }

        foreach (var g in CatalogData.Parapharmacy.Concat(CatalogData.Devices))
        {
            for (var v = 0; v < g.Variants.Length; v++)
            {
                var price = RoundPrice(g.Price * (decimal)(1 + (0.12 * v)) * (decimal)rng.Range(0.9, 1.12));
                var markup = g.Kind == ProductKind.Parapharmacy ? rng.Range(0.28, 0.45) : rng.Range(0.22, 0.38);
                var cost = Math.Round(price / (1m + (decimal)markup), 2);
                list.Add(new Product
                {
                    Id = list.Count,
                    Barcode = Ean13(seed, list.Count),
                    Name = g.Name,
                    Pack = g.Variants[v],
                    Dci = null,
                    Kind = g.Kind,
                    Family = g.Family,
                    Season = g.Season,
                    Price = price,
                    Cost = cost,
                    Reimbursable = g.Reimbursable,
                    PrimaryWholesalerId = PickWholesaler(rng) % wholesalerCount,
                });
            }
        }

        return list;
    }

    private static double FormPriceFactor(string form) => form switch
    {
        "suspension buvable" or "sirop" => 0.85,
        "solution injectable" => 1.1,
        "collyre" or "spray nasal" => 0.95,
        "crème" or "pommade" or "gel" => 0.8,
        _ => 1.0,
    };

    /// <summary>Prices are printed rounded: to the dinar under 100, to 5 under 1,000, to 10 above.</summary>
    private static decimal RoundPrice(decimal price)
    {
        var step = price < 100 ? 1m : price < 1000 ? 5m : 10m;
        return Math.Max(step, Math.Round(price / step) * step);
    }

    /// <summary>
    /// Regressive pharmacy markup on medicines, in the spirit of the Algerian regulated margins:
    /// cheap packs carry a larger markup than expensive ones.
    /// </summary>
    internal static decimal RegulatedMarkup(decimal price) => price switch
    {
        <= 150m => 0.50m,
        <= 500m => 0.33m,
        <= 1500m => 0.25m,
        _ => 0.20m,
    };

    /// <summary>Valid EAN-13 with the Algerian GS1 prefix 613. Fictional codes.</summary>
    internal static string Ean13(ulong seed, int id)
    {
        var rng = Rng.For(seed, 9_000_000UL + (ulong)id);
        var body = "613" + (rng.Next(100_000, 999_999) * 1000 + (id % 1000)).ToString("000000000", CultureInfo.InvariantCulture);
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = body[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }

        var check = (10 - (sum % 10)) % 10;
        return body + check.ToString(CultureInfo.InvariantCulture);
    }

    // ---------------------------------------------------------------- demand profiles

    /// <summary>Per-product demand parameters.</summary>
    internal sealed record Profile(double Lambda, int StopDay, int StartDay, double Trend);

    /// <summary>DCIs every Algerian counter sells all day.</summary>
    private static readonly HashSet<string> Staples = new(StringComparer.Ordinal)
    {
        "Paracétamol", "Amoxicilline", "Amoxicilline + acide clavulanique", "Ibuprofène", "Metformine", "Amlodipine",
        "Oméprazole", "Acide acétylsalicylique", "Carbocistéine", "Cholécalciférol", "Diclofénac", "Losartan",
        "Gliclazide", "Atorvastatine", "Lévothyroxine", "Desloratadine", "Sels de réhydratation orale", "Azithromycine",
    };

    private static Profile[] BuildProfiles(ulong seed, List<Product> products, int days)
    {
        var profiles = new Profile[products.Count];
        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            var rng = Rng.For(seed, 100_000UL + (ulong)i);
            var lambda = Math.Exp(-1.55 + (1.15 * rng.Normal()));
            lambda *= p.Kind switch
            {
                ProductKind.Parapharmacy => 0.55,
                ProductKind.Device => 0.4,
                _ => 1.0,
            };

            if (p.Dci is not null && Staples.Contains(p.Dci))
            {
                lambda *= 4.5;
            }

            // Bigger packs and higher doses sell less often than the reference presentation.
            if (p.Pack.Contains("30", StringComparison.Ordinal) || p.Pack.Contains("200", StringComparison.Ordinal))
            {
                lambda *= 0.7;
            }

            lambda = Math.Clamp(lambda, 0.004, 22);

            var stopDay = int.MaxValue;
            var startDay = 0;
            var r = rng.NextDouble();
            if (r < 0.085)
            {
                // Stopped selling: dormant stock candidate.
                stopDay = days - rng.Next(95, days - 20);
                lambda = Math.Max(lambda, 0.05);
            }
            else if (r < 0.11)
            {
                // Recently listed product.
                startDay = days - rng.Next(40, 160);
            }

            var trend = rng.Range(-0.12, 0.18);
            profiles[i] = new Profile(lambda, stopDay, startDay, trend);
        }

        return profiles;
    }

    // ---------------------------------------------------------------- duty days

    private static HashSet<DateOnly> BuildDutyDays(ulong seed, DateOnly firstDay, DateOnly today)
    {
        var rng = Rng.For(seed, 2);
        var set = new HashSet<DateOnly>();
        var d = firstDay.AddDays(rng.Next(0, 12));
        while (d <= today)
        {
            set.Add(d);
            d = d.AddDays(rng.Next(11, 17));
        }

        // The demo opens on a duty day so Mode garde makes sense tonight.
        set.Add(today);
        return set;
    }

    // ---------------------------------------------------------------- sales

    private static ushort[][] BuildSales(ulong seed, List<Product> products, Profile[] profiles, DateOnly firstDay, int days, HashSet<DateOnly> duty)
    {
        // Precompute calendar multipliers once.
        var profilesCount = Enum.GetValues<SeasonProfile>().Length;
        var season = new double[profilesCount, days];
        var week = new double[days];
        for (var t = 0; t < days; t++)
        {
            var date = firstDay.AddDays(t);
            for (var s = 0; s < profilesCount; s++)
            {
                season[s, t] = Seasonality.Factor((SeasonProfile)s, date);
            }

            week[t] = Seasonality.Weekday(date.DayOfWeek) * (duty.Contains(date) ? 1.12 : 1.0);
        }

        var result = new ushort[products.Count][];
        for (var i = 0; i < products.Count; i++)
        {
            var rng = Rng.For(seed, 200_000UL + (ulong)i);
            var prof = profiles[i];
            var s = (int)products[i].Season;
            var series = new ushort[days];
            for (var t = 0; t < days; t++)
            {
                if (t >= prof.StopDay || t < prof.StartDay)
                {
                    continue;
                }

                var mean = prof.Lambda * season[s, t] * week[t] * (1 + (prof.Trend * t / days));
                var q = rng.Poisson(mean);
                series[t] = (ushort)Math.Min(q, ushort.MaxValue);
            }

            result[i] = series;
        }

        return result;
    }

    // ---------------------------------------------------------------- lots

    private static List<Lot> BuildLots(ulong seed, List<Product> products, Profile[] profiles, ushort[][] units, DateOnly today, int days)
    {
        var lots = new List<Lot>(products.Count * 2);
        for (var i = 0; i < products.Count; i++)
        {
            var rng = Rng.For(seed, 300_000UL + (ulong)i);
            var p = products[i];
            var prof = profiles[i];

            // Recent pace (last 60 days) drives how much is on the shelf.
            var recent = 0;
            for (var t = Math.Max(0, days - 60); t < days; t++)
            {
                recent += units[i][t];
            }

            var pace = recent / 60.0;
            int stock;
            var dormant = prof.StopDay < days;
            if (dormant)
            {
                stock = rng.Next(2, 16);
            }
            else if (rng.Chance(0.045) && pace > 0.15)
            {
                stock = 0; // out of stock: reorder urgency
            }
            else
            {
                var cover = rng.Range(18, 62);
                if (rng.Chance(0.07))
                {
                    cover *= rng.Range(2.2, 4.5); // bulk purchase, expiry risk
                }

                stock = (int)Math.Round((pace * cover) + rng.Range(0, 3));
                if (stock == 0 && rng.Chance(0.55))
                {
                    stock = rng.Next(1, 4);
                }
            }

            if (stock <= 0)
            {
                continue;
            }

            var lotCount = stock < 4 ? 1 : stock < 20 ? rng.Next(1, 3) : rng.Next(1, 4);
            var shelfLife = p.Kind switch
            {
                ProductKind.Device => 1500,
                ProductKind.Parapharmacy => 900,
                _ => 1000,
            };

            // Expiry of each lot, oldest first.
            var expiries = new List<int>(lotCount);
            for (var l = 0; l < lotCount; l++)
            {
                expiries.Add(DrawDaysToExpiry(rng, shelfLife, dormant));
            }

            expiries.Sort();

            var remaining = stock;
            for (var l = 0; l < lotCount; l++)
            {
                // Older lots hold fewer units (they have been selling longer).
                var qty = l == lotCount - 1 ? remaining : Math.Max(1, (int)Math.Round(remaining * rng.Range(0.2, 0.45)));
                remaining -= qty;
                var expiry = today.AddDays(expiries[l]);
                var received = expiry.AddDays(-rng.Next(shelfLife - 260, shelfLife));
                if (received > today)
                {
                    received = today.AddDays(-rng.Next(5, 60));
                }

                var wholesaler = rng.Chance(0.78) ? p.PrimaryWholesalerId : PickWholesaler(rng);
                lots.Add(new Lot
                {
                    Id = lots.Count,
                    ProductId = i,
                    BatchNumber = BatchNumber(rng, expiry),
                    Expiry = expiry,
                    Quantity = qty,
                    WholesalerId = wholesaler,
                    ReceivedOn = received,
                });

                if (remaining <= 0)
                {
                    break;
                }
            }
        }

        return lots;
    }

    private static int DrawDaysToExpiry(Rng rng, int shelfLife, bool dormant)
    {
        var r = rng.NextDouble();
        if (dormant)
        {
            r *= 0.7; // dormant stock is older on average
        }

        return r switch
        {
            < 0.025 => rng.Next(-45, 0),
            < 0.115 => rng.Next(0, 90),
            < 0.24 => rng.Next(90, 180),
            < 0.42 => rng.Next(180, 365),
            _ => rng.Next(365, shelfLife),
        };
    }

    private static string BatchNumber(Rng rng, DateOnly expiry)
    {
        const string letters = "ABCDEFGHJKLMNPRSTVWXZ";
        var made = expiry.AddMonths(-24 - rng.Next(0, 12));
        return string.Create(CultureInfo.InvariantCulture,
            $"{letters[rng.Next(letters.Length)]}{made.Year % 100:00}{made.Month:00}{rng.Next(100, 999)}");
    }

    // ---------------------------------------------------------------- claims

    private static List<ClaimBatch> BuildClaims(ulong seed, List<Product> products, ushort[][] units, DateOnly firstDay, DateOnly today, int days)
    {
        var rng = Rng.For(seed, 3);

        // Reimbursable revenue per day.
        var reimb = new decimal[days];
        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            if (!p.Reimbursable)
            {
                continue;
            }

            var series = units[i];
            for (var t = 0; t < days; t++)
            {
                if (series[t] != 0)
                {
                    reimb[t] += series[t] * p.Price;
                }
            }
        }

        var batches = new List<ClaimBatch>();
        // CNAS: weekly batches submitted on Sundays. CASNOS: every second Sunday.
        var start = firstDay;
        while (start.DayOfWeek != DayOfWeek.Sunday)
        {
            start = start.AddDays(1);
        }

        var week = 0;
        for (var submit = start.AddDays(7); submit < today; submit = submit.AddDays(7), week++)
        {
            var from = Math.Max(0, submit.DayNumber - firstDay.DayNumber - 7);
            var to = Math.Min(days, submit.DayNumber - firstDay.DayNumber);
            decimal weekReimb = 0;
            for (var t = from; t < to; t++)
            {
                weekReimb += reimb[t];
            }

            // Share of reimbursable sales paid through Chifa third-party payment, and coverage.
            var thirdParty = weekReimb * 0.64m * 0.86m;
            batches.Add(MakeBatch(rng, Payer.Cnas, submit, thirdParty * 0.79m, week, today));
            if (week % 2 == 1)
            {
                // CASNOS batch covers two weeks.
                batches.Add(MakeBatch(rng, Payer.Casnos, submit, thirdParty * 0.21m * 2m, week, today));
            }
        }

        return batches;
    }

    private static readonly RejectionReason[] Reasons = Enum.GetValues<RejectionReason>();

    /// <summary>Relative frequency of rejection reasons (same order as the enum).</summary>
    private static readonly double[] ReasonWeights = [0.24, 0.1, 0.2, 0.17, 0.12, 0.05, 0.12];

    private static ClaimBatch MakeBatch(Rng rng, Payer payer, DateOnly submitted, decimal amount, int week, DateOnly today)
    {
        amount = Math.Round(amount * (decimal)rng.Range(0.94, 1.06), 2);
        var invoices = Math.Max(1, (int)Math.Round((double)amount / rng.Range(1250, 1650)));

        // Payment delay: CNAS ~24 days, CASNOS slower and less regular, worse in recent months.
        var age = today.DayNumber - submitted.DayNumber;
        var delay = payer == Payer.Cnas
            ? 24 + (7 * rng.Normal())
            : 36 + (13 * rng.Normal()) + (age < 120 ? 14 : 0);
        delay = Math.Max(9, delay);
        DateOnly? paidOn = submitted.AddDays((int)Math.Round(delay));
        if (paidOn > today)
        {
            paidOn = null;
        }

        var rejections = new List<RejectionLine>();
        if (rng.Chance(0.2))
        {
            var lines = rng.Next(1, 4);
            var share = rng.Range(0.015, 0.09);
            if (rng.Chance(0.12))
            {
                share = rng.Range(0.1, 0.18); // a bad batch
            }

            var total = amount * (decimal)share;
            for (var l = 0; l < lines; l++)
            {
                var reason = WeightedReason(rng);
                var part = Math.Round(total / lines * (decimal)rng.Range(0.7, 1.3), 2);
                var count = Math.Max(1, (int)Math.Round((double)part / rng.Range(900, 2200)));
                var existing = rejections.FindIndex(r => r.Reason == reason);
                if (existing >= 0)
                {
                    var e = rejections[existing];
                    rejections[existing] = e with { InvoiceCount = e.InvoiceCount + count, Amount = e.Amount + part };
                }
                else
                {
                    rejections.Add(new RejectionLine(reason, count, part));
                }
            }
        }

        var rejected = rejections.Sum(r => r.Amount);
        ClaimStatus status;
        if (paidOn is null)
        {
            status = age > 30 ? ClaimStatus.Late : ClaimStatus.Pending;
            rejections.Clear(); // not processed yet: no rejection known
            rejected = 0;
        }
        else if (rejected > 0 && age <= 150)
        {
            status = ClaimStatus.Rejected; // rejection notified, still correctable
        }
        else
        {
            status = ClaimStatus.Paid;
        }

        var prefix = payer == Payer.Cnas ? "CNAS" : "CASNOS";
        var centres = payer == Payer.Cnas ? CatalogData.CnasCentres : CatalogData.CasnosCentres;
        return new ClaimBatch
        {
            Id = string.Create(CultureInfo.InvariantCulture, $"{prefix}-{submitted.Year}-{ISOWeek.GetWeekOfYear(submitted.ToDateTime(TimeOnly.MinValue)):00}"),
            Payer = payer,
            PaymentCentre = centres[week % centres.Length],
            SubmittedOn = submitted,
            InvoiceCount = invoices,
            Amount = amount,
            AmountPaid = paidOn is null ? 0 : amount - rejected,
            PaidOn = paidOn,
            Status = status,
            Rejections = rejections,
        };
    }

    private static RejectionReason WeightedReason(Rng rng)
    {
        var x = rng.NextDouble();
        for (var i = 0; i < Reasons.Length; i++)
        {
            x -= ReasonWeights[i];
            if (x <= 0)
            {
                return Reasons[i];
            }
        }

        return Reasons[0];
    }

    // ---------------------------------------------------------------- supplier orders

    private static List<SupplierOrder> BuildOrders(ulong seed, List<Product> products, List<Wholesaler> wholesalers, Profile[] profiles, DateOnly today)
    {
        var rng = Rng.For(seed, 4);
        var orders = new List<SupplierOrder>();

        // Candidates per wholesaler, weighted by demand.
        var byWholesaler = new List<int>[wholesalers.Count];
        for (var w = 0; w < wholesalers.Count; w++)
        {
            byWholesaler[w] = [];
        }

        for (var i = 0; i < products.Count; i++)
        {
            if (profiles[i].Lambda > 0.2)
            {
                byWholesaler[products[i].PrimaryWholesalerId].Add(i);
            }
        }

        for (var back = 180; back >= 1; back--)
        {
            var date = today.AddDays(-back);
            if (date.DayOfWeek == DayOfWeek.Friday)
            {
                continue;
            }

            var monthsAgo = back / 30.0;
            for (var w = 0; w < wholesalers.Count; w++)
            {
                var ws = wholesalers[w];
                if (!rng.Chance(Math.Min(0.95, WholesalerShare[w] * 2.6)))
                {
                    continue;
                }

                // Service drifts: Tell Santé degrades recently, Ksar improves.
                var fill = ws.FillRate + (0.025 * rng.Normal());
                if (w == 3)
                {
                    fill -= monthsAgo < 2 ? 0.07 : 0;
                }
                else if (w == 2)
                {
                    fill += (3 - monthsAgo) * 0.012;
                }

                fill = Math.Clamp(fill, 0.5, 0.995);
                var lines = Math.Max(3, rng.Poisson(28 * WholesalerShare[w] * 1.6));
                var delivered = 0;
                var missing = new List<int>();
                decimal value = 0;
                decimal missed = 0;
                var pool = byWholesaler[w];
                for (var l = 0; l < lines; l++)
                {
                    var pid = pool.Count > 0 ? pool[rng.Next(pool.Count)] : rng.Next(products.Count);
                    var p = products[pid];
                    var qty = Math.Max(1, (int)Math.Round(profiles[pid].Lambda * rng.Range(5, 12)));
                    value += qty * p.Cost;
                    if (rng.Chance(fill))
                    {
                        delivered++;
                    }
                    else
                    {
                        missing.Add(pid);
                        missed += qty * p.UnitMargin * 0.6m; // part of the demand is lost, not deferred
                    }
                }

                var lead = Math.Max(0.5, ws.LeadTimeDays + (0.6 * rng.Normal()) + (rng.Chance(0.08) ? rng.Range(1, 3) : 0));
                orders.Add(new SupplierOrder
                {
                    WholesalerId = w,
                    OrderedOn = date,
                    LeadDays = Math.Round(lead, 1),
                    LinesOrdered = lines,
                    LinesDelivered = delivered,
                    Value = Math.Round(value, 2),
                    MissedMargin = Math.Round(missed, 2),
                    MissingProductIds = missing,
                });
            }
        }

        return orders;
    }
}
