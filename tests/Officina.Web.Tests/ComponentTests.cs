using Microsoft.Extensions.DependencyInjection;
using Officina.Core.Domain;
using Officina.Core.Formatting;
using Officina.Core.Mock;
using Officina.Core.Services;
using Officina.Web.Components;
using Officina.Web.Components.Charts;
using Officina.Web.Pages;
using Officina.Web.State;

namespace Officina.Web.Tests;

/// <summary>A bUnit context with the mock backend on a fixed date and no latency.</summary>
public abstract class OfficinaTestBase : BunitContext
{
    protected OfficinaTestBase()
    {
        Services.AddOfficinaMockData();
        Services.AddOfficinaUi();
        Services.AddSingleton<IClock>(new FixedClock(new DateTime(2026, 12, 7, 9, 0, 0)));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    protected UiState Ui => Services.GetRequiredService<UiState>();

    protected static string Plain(string s) => s.Replace(Format.Thin, ' ').Replace(Format.Nbsp, ' ').Trim();
}

public class MoneyTests : OfficinaTestBase
{
    [Fact]
    public void Renders_grouped_amount_and_unit()
    {
        var cut = Render<Money>(p => p.Add(m => m.Value, 12450m));
        Assert.Equal("12 450", Plain(cut.Find(".money__n").TextContent));
        Assert.Equal("DA", cut.Find(".money__u").TextContent);
    }

    [Fact]
    public void Switches_unit_live_with_the_language()
    {
        var cut = Render<Money>(p => p.Add(m => m.Value, 980m).Add(m => m.Size, Money.MoneySize.Display));
        Assert.Contains("money--display", cut.Find(".money").ClassName, StringComparison.Ordinal);
        Ui.SetLang(Lang.Ar);
        cut.WaitForAssertion(() => Assert.Equal("دج", cut.Find(".money__u").TextContent));
    }
}

public class PhraseTests : OfficinaTestBase
{
    [Fact]
    public void Sets_amounts_as_money_inside_the_sentence()
    {
        var cut = Render<Phrase>(p => p
            .Add(x => x.Template, "{0} de stock risquent de périmer, dont {1}.")
            .Add(x => x.Args, new object[] { 48200m, "3 lots" }));
        Assert.Single(cut.FindAll(".money"));
        Assert.Equal("48 200", Plain(cut.Find(".money__n").TextContent));
        Assert.Equal("3 lots", cut.Find("strong").TextContent);
        Assert.Contains("de stock risquent de périmer, dont", cut.Markup.StripTags(), StringComparison.Ordinal);
    }
}

public class ChartFrameTests : OfficinaTestBase
{
    [Fact]
    public void Table_fallback_appears_on_demand_and_the_summary_is_always_there()
    {
        var cut = Render<ChartFrame>(p => p
            .Add(x => x.Id, "t")
            .Add(x => x.Title, "Ventes")
            .Add(x => x.Summary, "Le pic tombe le dimanche.")
            .Add(x => x.ChildContent, "<svg></svg>")
            .Add(x => x.Table, "<table class=\"fallback\"></table>"));

        Assert.Equal("Le pic tombe le dimanche.", cut.Find(".cf__summary").TextContent);
        Assert.Empty(cut.FindAll("table.fallback"));
        var toggle = cut.Find("button[aria-controls='t-tbl']");
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        toggle.Click();
        Assert.Single(cut.FindAll("table.fallback"));
        Assert.Equal("true", cut.Find("button[aria-controls='t-tbl']").GetAttribute("aria-expanded"));
    }
}

public class TodayTests : OfficinaTestBase
{
    [Fact]
    public void Shows_money_at_risk_and_six_actions_each_ending_in_a_verb()
    {
        var cut = Render<Today>();
        cut.WaitForState(() => cut.FindAll(".queue__list > li").Count == 6, TimeSpan.FromSeconds(30));
        Assert.Equal("Argent à risque", cut.Find("#risk-title").TextContent);
        Assert.NotEmpty(Plain(cut.Find(".risk__figure .money__n").TextContent));
        Assert.All(cut.FindAll(".queue__list > li"), li => Assert.NotNull(li.QuerySelector("button.btn--primary")));
    }

    [Fact]
    public async Task Acting_removes_the_row_offers_undo_and_undo_brings_it_back()
    {
        var cut = Render<Today>();
        cut.WaitForState(() => cut.FindAll(".queue__list > li").Count == 6, TimeSpan.FromSeconds(30));
        var insights = Services.GetRequiredService<IInsightService>();
        var first = (await insights.GetTodayActionsAsync(6))[0];
        var before = (await insights.GetMoneyAtRiskAsync()).Total;

        var actions = Services.GetRequiredService<IActionService>();
        var runner = Services.GetRequiredService<ActionRunner>();
        await cut.InvokeAsync(() => runner.RunAsync([first], runner.DoneMessage([first])));

        Assert.True(actions.IsDone(first.Id));
        var toasts = Services.GetRequiredService<ToastService>();
        Assert.Contains(toasts.Items, t => t.Undo is not null);
        if (first.Source is not null)
        {
            Assert.True((await insights.GetMoneyAtRiskAsync()).Total < before);
        }

        await cut.InvokeAsync(() => toasts.UndoLatestAsync());
        Assert.False(actions.IsDone(first.Id));
        Assert.Equal(before, (await insights.GetMoneyAtRiskAsync()).Total);
    }
}

public class StringsTests
{
    [Fact]
    public void Every_french_string_has_an_arabic_translation()
    {
        var missing = Strings.Fr.Keys.Where(k => !Strings.Ar.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing in Arabic: " + string.Join(", ", missing));
    }

    [Fact]
    public void Arabic_has_no_orphan_keys()
    {
        var orphans = Strings.Ar.Keys.Where(k => !Strings.Fr.ContainsKey(k)).ToList();
        Assert.True(orphans.Count == 0, "Only in Arabic: " + string.Join(", ", orphans));
    }

    [Fact]
    public void Placeholders_match_between_languages()
    {
        static IEnumerable<string> Holes(string s) =>
            System.Text.RegularExpressions.Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Distinct().Order();

        var mismatched = Strings.Fr
            .Where(kv => Strings.Ar.TryGetValue(kv.Key, out var ar) && !Holes(kv.Value).SequenceEqual(Holes(ar)))
            .Select(kv => kv.Key)
            .ToList();
        Assert.True(mismatched.Count == 0, "Placeholder mismatch: " + string.Join(", ", mismatched));
    }

    [Fact]
    public void Interface_copy_never_names_patients_or_prescriptions()
    {
        // Law 18-07: the product handles aggregated data only. Copy must not suggest otherwise.
        string[] banned = ["patient", "ordonnance", "diagnostic", "مريض", "وصفة"];
        var offenders = Strings.Fr.Concat(Strings.Ar)
            // Rejection reasons ("Ordonnance hors délai") are CNAS categories, only ever counted per batch: allowed.
            .Where(kv => kv.Key != "clm.sub" && !kv.Key.StartsWith("reason", StringComparison.Ordinal) && banned.Any(b => kv.Value.Contains(b, StringComparison.OrdinalIgnoreCase)))
            .Select(kv => kv.Key)
            .ToList();
        Assert.True(offenders.Count == 0, "Mentions patient data: " + string.Join(", ", offenders));
    }
}

internal static class MarkupExtensions
{
    public static string StripTags(this string html) => System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", "");
}
