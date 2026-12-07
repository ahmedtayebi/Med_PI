using System.Reflection;
using Officina.Core.Domain;
using Officina.Core.Mock;

namespace Officina.Core.Tests;

public sealed class WorldFixture
{
    public static readonly DateOnly Today = new(2026, 12, 7);

    public WorldFixture()
    {
        World = MockDataGenerator.Generate(Today);
        Backend = new MockBackend(World);
    }

    public MockWorld World { get; }
    public MockBackend Backend { get; }
}

public class GeneratorTests(WorldFixture f) : IClassFixture<WorldFixture>
{
    [Fact]
    public void Same_seed_gives_identical_world()
    {
        var again = MockDataGenerator.Generate(WorldFixture.Today);
        Assert.Equal(f.World.Products.Count, again.Products.Count);
        Assert.Equal(f.World.Lots.Count, again.Lots.Count);
        Assert.Equal(f.World.Products[123], again.Products[123]);
        Assert.Equal(f.World.Lots[57], again.Lots[57]);
        Assert.Equal(f.World.DailyUnits[42], again.DailyUnits[42]);
        Assert.Equal(f.World.Claims.Select(c => c.Amount), again.Claims.Select(c => c.Amount));
    }

    [Fact]
    public void Different_seed_gives_different_world()
    {
        var other = MockDataGenerator.Generate(WorldFixture.Today, seed: 7);
        Assert.NotEqual(f.World.Lots.Select(l => l.Quantity), other.Lots.Select(l => l.Quantity));
    }

    [Fact]
    public void About_fifteen_hundred_products_across_three_kinds()
    {
        Assert.InRange(f.World.Products.Count, 1300, 1700);
        Assert.Contains(f.World.Products, p => p.Kind == ProductKind.Medicine);
        Assert.Contains(f.World.Products, p => p.Kind == ProductKind.Parapharmacy);
        Assert.Contains(f.World.Products, p => p.Kind == ProductKind.Device);
        Assert.True(f.World.Products.Count(p => p.Kind == ProductKind.Medicine) > 800);
    }

    [Fact]
    public void Medicines_are_named_by_dci_form_and_dose()
    {
        var amox = f.World.Products.Where(p => p.Dci == "Amoxicilline").ToList();
        Assert.NotEmpty(amox);
        Assert.Contains(amox, p => p.Name == "Amoxicilline 1 g, comprimés");
    }

    [Fact]
    public void Decimal_doses_keep_their_comma()
    {
        Assert.Contains(f.World.Products, p => p.Name == "Ivabradine 7,5 mg, comprimés");
        Assert.Contains(f.World.Products, p => p.Name == "Carvédilol 6,25 mg, comprimés");
        // A bare number right before the form ("Ivabradine 7, comprimés") means a dose was cut at its decimal comma.
        Assert.DoesNotContain(f.World.Products, p => p.Kind == ProductKind.Medicine && System.Text.RegularExpressions.Regex.IsMatch(p.Name, @"\d, "));
    }

    [Fact]
    public void Barcodes_are_valid_unique_algerian_ean13()
    {
        Assert.All(f.World.Products, p =>
        {
            Assert.Equal(13, p.Barcode.Length);
            Assert.StartsWith("613", p.Barcode, StringComparison.Ordinal);
            var sum = 0;
            for (var i = 0; i < 12; i++)
            {
                sum += (p.Barcode[i] - '0') * (i % 2 == 0 ? 1 : 3);
            }

            Assert.Equal((10 - (sum % 10)) % 10, p.Barcode[12] - '0');
        });
        Assert.Equal(f.World.Products.Count, f.World.Products.Select(p => p.Barcode).Distinct().Count());
    }

    [Fact]
    public void Prices_and_margins_are_positive()
    {
        Assert.All(f.World.Products, p =>
        {
            Assert.True(p.Price > 0);
            Assert.True(p.Cost > 0);
            Assert.True(p.Cost < p.Price);
        });
    }

    [Fact]
    public void Eighteen_months_of_daily_sales()
    {
        Assert.InRange(f.World.Days, 540, 552);
        Assert.All(f.World.DailyUnits, s => Assert.Equal(f.World.Days, s.Length));
        Assert.Equal(WorldFixture.Today.AddMonths(-18), f.World.FirstDay);
    }

    [Fact]
    public void Winter_products_sell_more_in_january_than_in_july()
    {
        var winter = f.World.Products.Where(p => p.Season == SeasonProfile.Winter).Select(p => p.Id).ToList();
        var jan = UnitsInMonth(winter, 2026, 1);
        var jul = UnitsInMonth(winter, 2026, 7);
        Assert.True(jan > jul * 1.4, $"January {jan} vs July {jul}");
    }

    [Fact]
    public void Summer_products_sell_more_in_july_than_in_january()
    {
        var summer = f.World.Products.Where(p => p.Season == SeasonProfile.Summer).Select(p => p.Id).ToList();
        Assert.True(UnitsInMonth(summer, 2026, 7) > UnitsInMonth(summer, 2026, 1) * 1.3);
    }

    [Fact]
    public void Ramadan_lifts_digestive_products()
    {
        var ramadan = f.World.Products.Where(p => p.Season == SeasonProfile.Ramadan).Select(p => p.Id).ToList();
        // Ramadan 2026: 18 Feb to 19 Mar. Compare 28 days inside with the 28 days after.
        var inside = UnitsBetween(ramadan, new DateOnly(2026, 2, 19), new DateOnly(2026, 3, 18));
        var after = UnitsBetween(ramadan, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 28));
        Assert.True(inside > after * 1.3, $"Ramadan {inside} vs after {after}");
    }

    [Fact]
    public void Fridays_are_the_quietest_day()
    {
        var byDay = new double[7];
        foreach (var d in f.Backend.SalesDays())
        {
            byDay[(int)d.Date.DayOfWeek] += (double)d.Total;
        }

        Assert.Equal(DayOfWeek.Friday, (DayOfWeek)Array.IndexOf(byDay, byDay.Min()));
    }

    [Fact]
    public void Five_fictional_wholesalers_with_distinct_service()
    {
        Assert.Equal(5, f.World.Wholesalers.Count);
        Assert.Equal(5, f.World.Wholesalers.Select(w => w.FillRate).Distinct().Count());
        Assert.Equal(5, f.World.Wholesalers.Select(w => w.LeadTimeDays).Distinct().Count());
    }

    [Fact]
    public void Lots_have_batch_numbers_and_some_expire_soon()
    {
        Assert.All(f.World.Lots, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.BatchNumber));
            Assert.True(l.Quantity > 0);
        });
        var soon = f.World.Lots.Count(l => l.Expiry.DayNumber - WorldFixture.Today.DayNumber is >= 0 and <= 90);
        Assert.True(soon > 20);
    }

    [Fact]
    public void Claims_cover_every_status_and_rejections_have_reasons()
    {
        var statuses = f.World.Claims.Select(c => c.Status).Distinct().ToHashSet();
        Assert.Contains(ClaimStatus.Pending, statuses);
        Assert.Contains(ClaimStatus.Paid, statuses);
        Assert.Contains(ClaimStatus.Rejected, statuses);
        Assert.Contains(ClaimStatus.Late, statuses);
        Assert.All(f.World.Claims.Where(c => c.Status == ClaimStatus.Rejected), c => Assert.NotEmpty(c.Rejections));
        Assert.Contains(f.World.Claims, c => c.Payer == Payer.Casnos);
    }

    [Fact]
    public void Domain_holds_no_patient_data()
    {
        // Law 18-07 guard: no type in the domain may carry personal or medical fields.
        string[] forbidden = ["patient", "prescriber", "doctor", "medecin", "diagnos", "prescription", "nss", "socialsecurity", "birth", "address", "phone", "firstname", "lastname"];
        var types = typeof(Product).Assembly.GetTypes().Where(t => t.Namespace == "Officina.Core.Domain");
        foreach (var t in types)
        {
            foreach (var prop in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var name = prop.Name.ToLowerInvariant();
                Assert.DoesNotContain(forbidden, word => name.Contains(word, StringComparison.Ordinal));
            }
        }
    }

    private int UnitsInMonth(List<int> ids, int year, int month) =>
        UnitsBetween(ids, new DateOnly(year, month, 1), new DateOnly(year, month, 1).AddMonths(1).AddDays(-1));

    private int UnitsBetween(List<int> ids, DateOnly from, DateOnly to)
    {
        var a = f.World.DayIndex(from);
        var b = f.World.DayIndex(to);
        var sum = 0;
        foreach (var id in ids)
        {
            for (var t = a; t <= b; t++)
            {
                sum += f.World.DailyUnits[id][t];
            }
        }

        return sum;
    }
}
