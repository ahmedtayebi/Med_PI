using Officina.Core.Assistant;
using Officina.Core.Formatting;
using Officina.Core.Text;

namespace Officina.Core.Tests;

public class FormatTests
{
    private static string Plain(string s) => s.Replace(Format.Thin, ' ').Replace(Format.Nbsp, ' ');

    [Theory]
    [InlineData(12450, "12 450 DA")]
    [InlineData(0, "0 DA")]
    [InlineData(999, "999 DA")]
    [InlineData(1000, "1 000 DA")]
    [InlineData(1284650.49, "1 284 650 DA")]
    [InlineData(1284650.5, "1 284 651 DA")]
    public void Dinars_french(double amount, string expected) =>
        Assert.Equal(expected, Plain(Format.Dinars((decimal)amount)));

    [Fact]
    public void Dinars_arabic_uses_dj_and_latin_digits() =>
        Assert.Equal("12 450 دج", Plain(Format.Dinars(12450m, Lang.Ar)));

    [Fact]
    public void Thousands_use_narrow_no_break_space() =>
        Assert.Equal("12 450 DA", Format.Dinars(12450m));

    [Fact]
    public void Negative_numbers_use_a_true_minus() =>
        Assert.Equal("−3 200", Format.Integer(-3200));

    [Theory]
    [InlineData(1284650, "1,28 M")]
    [InlineData(48200, "48 k")]
    [InlineData(9500, "9 500")]
    [InlineData(12_500_000, "12,5 M")]
    public void Compact_dinars(double amount, string expected) =>
        Assert.Equal(expected, Plain(Format.DinarsCompact((decimal)amount)));

    [Fact]
    public void Percent_french_has_space_arabic_does_not()
    {
        Assert.Equal("87 %", Plain(Format.Percent(0.874)));
        Assert.Equal("87%", Plain(Format.Percent(0.874, Lang.Ar)));
        Assert.Equal("87,4 %", Plain(Format.Percent(0.874, Lang.Fr, 1)));
    }

    [Fact]
    public void Dates_in_french_and_algerian_arabic()
    {
        var d = new DateOnly(2027, 3, 14);
        Assert.Equal("14 mars 2027", Plain(Format.Date(d, Lang.Fr)));
        Assert.Equal("14 مارس 2027", Plain(Format.Date(d, Lang.Ar)));
        Assert.Equal("جويلية", Format.MonthName(7, Lang.Ar));
        Assert.Equal("dimanche 14 mars", Plain(Format.DateLong(d, Lang.Fr)));
        Assert.Equal("03/2027", Format.Expiry(d));
    }

    [Fact]
    public void Days_left_and_ago()
    {
        Assert.Equal("dans 19 j", Plain(Format.DaysLeft(19, Lang.Fr)));
        Assert.Equal("périmé depuis 4 j", Plain(Format.DaysLeft(-4, Lang.Fr)));
        Assert.Equal("aujourd'hui", Format.DaysLeft(0, Lang.Fr));
        Assert.Equal("il y a 4 mois", Plain(Format.Ago(122, Lang.Fr)));
        Assert.Equal("plus de 18 mois", Plain(Format.Ago(600, Lang.Fr)));
        Assert.Equal("خلال 5 أيام", Format.DaysLeft(5, Lang.Ar));
    }

    [Fact]
    public void Normalizer_strips_french_accents_and_unifies_arabic_letters()
    {
        Assert.Equal("peremption a eviter", TextNormalizer.Normalize("Péremption À éviter"));
        Assert.Equal("اسعار", TextNormalizer.Normalize("أسعار"));
        Assert.Equal("صلاحيه", TextNormalizer.Normalize("صلاحية"));
    }
}

public class AssistantTests
{
    [Theory]
    [InlineData("chnou rah yekhser ?", AssistantIntent.MoneyAtRisk, QueryDialect.Darija)]
    [InlineData("Où est-ce que je perds de l'argent ?", AssistantIntent.MoneyAtRisk, QueryDialect.French)]
    [InlineData("Quels lots périment ce mois-ci ?", AssistantIntent.Expiry, QueryDialect.French)]
    [InlineData("ما هي المبالغ المرفوضة من الضمان الاجتماعي؟", AssistantIntent.Claims, QueryDialect.Arabic)]
    [InlineData("wach nkommandi lyoum ?", AssistantIntent.Reorder, QueryDialect.Darija)]
    [InlineData("Quel grossiste livre le mieux ?", AssistantIntent.Wholesalers, QueryDialect.French)]
    [InlineData("شحال بعت البارح؟", AssistantIntent.Sales, QueryDialect.Darija)]
    [InlineData("chhal bi3t lbareh", AssistantIntent.Sales, QueryDialect.Darija)]
    [InlineData("quels produits ont la meilleure marge", AssistantIntent.Margin, QueryDialect.French)]
    [InlineData("stock dormant", AssistantIntent.Dormant, QueryDialect.French)]
    public void Understands_french_arabic_and_darija(string q, AssistantIntent intent, QueryDialect dialect)
    {
        var m = DemoAssistant.Match(q);
        Assert.NotNull(m);
        Assert.Equal(intent, m.Intent);
        Assert.Equal(dialect, m.Dialect);
    }

    [Fact]
    public void Unknown_question_returns_null() => Assert.Null(DemoAssistant.Match("bonjour"));
}
