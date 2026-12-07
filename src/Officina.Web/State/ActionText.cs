using Officina.Core.Domain;
using Officina.Core.Formatting;

namespace Officina.Web.State;

/// <summary>Composes the sentence of an action in the current language. Every sentence ends in a verb button.</summary>
public static class ActionText
{
    public static string Verb(this Loc l, ActionItem a) => a.Kind == ActionKind.ChaseClaims
        ? l.F("verb.ChaseClaims", a.Payer is { } p ? l.Payer(p) : "CNAS")
        : l.Verb(a.Kind);

    public static string Icon(ActionKind kind) => kind switch
    {
        ActionKind.ReturnToWholesaler => "return",
        ActionKind.Promote => "promote",
        ActionKind.Transfer => "transfer",
        ActionKind.ChaseClaims => "send",
        ActionKind.ResubmitClaim => "fix",
        _ => "reorder",
    };

    /// <summary>The object of the verb: a product, a batch or a wholesaler.</summary>
    public static string Title(this Loc l, ActionItem a) => a.Kind switch
    {
        ActionKind.ChaseClaims => l.F("act.chase.title", a.Payer is { } p ? l.Payer(p) : "CNAS"),
        ActionKind.ResubmitClaim => l.F("act.resub.title", a.BatchId ?? ""),
        ActionKind.Reorder => l.F("act.order.title", a.WholesalerName ?? ""),
        _ => a.Product?.Name ?? "",
    };

    /// <summary>Secondary line under a product title: pack and lot.</summary>
    public static string? Subtitle(this Loc l, ActionItem a) => a.Product is null
        ? null
        : a.BatchNumber is null ? a.Product.Pack : $"{a.Product.Pack} · {l.F("act.lot", a.BatchNumber)}";

    /// <summary>Why it matters, in one sentence with dates and quantities.</summary>
    public static string Detail(this Loc l, ActionItem a, DateOnly today)
    {
        var expiry = a.Expiry is { } e ? l.Date(e) : "";
        var since = a.LastSale is { } s ? l.Ago(today.DayNumber - s.DayNumber) : l["dor.never"];
        return (a.Kind, a.Source) switch
        {
            (ActionKind.ReturnToWholesaler, RiskSource.Expiry) =>
                l.F("act.ret.detail", l.Units(a.Quantity), expiry, a.WholesalerName ?? "", a.ReturnUntil is { } r ? l.Date(r) : ""),
            (ActionKind.Promote, RiskSource.Expiry) => l.F("act.promo.detail", l.Units(a.Quantity), expiry),
            (ActionKind.Transfer, RiskSource.Expiry) => l.F("act.trf.detail", l.Units(a.Quantity), expiry),
            (ActionKind.ReturnToWholesaler, _) => l.F("act.dormant.ret.detail", since, a.WholesalerName ?? "", l.Units(a.Quantity)),
            (ActionKind.Promote, _) => l.F("act.dormant.promo.detail", since, l.Units(a.Quantity)),
            (ActionKind.Transfer, _) => l.F("act.dormant.trf.detail", since, l.Units(a.Quantity)),
            (ActionKind.ChaseClaims, _) => l.F("act.chase.detail", l.Batches(a.Quantity), a.OldestSubmitted is { } o ? l.Date(o) : ""),
            (ActionKind.ResubmitClaim, _) => l.F("act.resub.detail", l.Invoices(a.Quantity), a.Reason is { } re ? l.Reason(re) : ""),
            _ => l.F("act.order.detail", l.Products(a.Quantity), a.CutoffHour?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ""),
        };
    }

    /// <summary>Deadline chip text: "Aujourd'hui", "J−19" in French, "خلال 19 يومًا" in Arabic
    /// (the J− shorthand has no Arabic equivalent and breaks under bidi).</summary>
    public static string Deadline(this Loc l, ActionItem a) =>
        a.DaysLeft <= 0 ? l["today.deadline.today"]
        : l.F("today.deadline.days", l.Lang == Lang.Ar ? l.Days(a.DaysLeft) : a.DaysLeft);

    public static string MarkClass(ActionItem a) => a.Source switch
    {
        RiskSource.Expiry => "mark--expiry",
        RiskSource.Dormant => "mark--dormant",
        RiskSource.Claims => "mark--claims",
        _ => "mark--order",
    };
}
