using System.Globalization;
using Officina.Core.Domain;
using Officina.Core.Formatting;

namespace Officina.Web.State;

/// <summary>
/// Interface strings in French (default) and Arabic. Switches live with <see cref="UiState"/>.
/// Product designations stay in French in both languages, as printed on Algerian packs.
/// </summary>
public sealed class Loc(UiState ui)
{
    public Lang Lang => ui.Lang;

    public string this[string key] =>
        (ui.Lang == Lang.Ar ? Strings.Ar : Strings.Fr).TryGetValue(key, out var s)
            ? s
            : Strings.Fr.TryGetValue(key, out var fr) ? fr : key;

    /// <summary>Formats a template with already formatted arguments.</summary>
    public string F(string key, params object[] args) => string.Format(CultureInfo.InvariantCulture, this[key], args);

    // ---------------------------------------------------------- formatting shortcuts

    public string Money(decimal amount) => Format.Dinars(amount, ui.Lang);
    public string Compact(decimal amount) => Format.DinarsCompact(amount, ui.Lang);
    public string Unit => Format.CurrencyUnit(ui.Lang);
    public string Int(long n) => Format.Integer(n);
    public string Pct(double ratio, int decimals = 0) => Format.Percent(ratio, ui.Lang, decimals);
    public string Dec(double value, int decimals = 1) => Format.Decimal(value, decimals);
    public string Date(DateOnly d) => Format.Date(d, ui.Lang);
    public string DateShort(DateOnly d) => Format.DateShort(d, ui.Lang);
    public string DateLong(DateOnly d) => Format.DateLong(d, ui.Lang);
    public string MonthYear(int y, int m, bool shortForm = false) => Format.MonthYear(y, m, ui.Lang, shortForm);
    public string Month(int m, bool shortForm = false) => Format.MonthName(m, ui.Lang, shortForm);
    public string Day(DayOfWeek d, bool shortForm = false) => Format.DayName(d, ui.Lang, shortForm);
    public string DaysLeft(int days) => Format.DaysLeft(days, ui.Lang);
    public string Ago(int days) => Format.Ago(days, ui.Lang);

    /// <summary>"12 unités" / "12 وحدة" with Arabic number agreement.</summary>
    public string Units(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "وحدة واحدة", 2 => "وحدتان", >= 3 and <= 10 => $"{n} وحدات", _ => $"{Format.Integer(n)} وحدة" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "unités" : "unité")}";

    /// <summary>"3 lots" / "3 دفعات".</summary>
    public string Lots(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "دفعة واحدة", 2 => "دفعتان", >= 3 and <= 10 => $"{n} دفعات", _ => $"{Format.Integer(n)} دفعة" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "lots" : "lot")}";

    /// <summary>"4 produits" / "4 منتجات".</summary>
    public string Products(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "منتج واحد", 2 => "منتجان", >= 3 and <= 10 => $"{n} منتجات", _ => $"{Format.Integer(n)} منتجًا" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "produits" : "produit")}";

    /// <summary>"2 bordereaux" / "2 كشفان".</summary>
    public string Batches(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "كشف واحد", 2 => "كشفان", >= 3 and <= 10 => $"{n} كشوف", _ => $"{Format.Integer(n)} كشفًا" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "bordereaux" : "bordereau")}";

    /// <summary>"18 factures" / "18 فاتورة".</summary>
    public string Invoices(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "فاتورة واحدة", 2 => "فاتورتان", >= 3 and <= 10 => $"{n} فواتير", _ => $"{Format.Integer(n)} فاتورة" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "factures" : "facture")}";

    /// <summary>"6 actions" / "6 مهام".</summary>
    public string Actions(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "مهمة واحدة", 2 => "مهمتان", >= 3 and <= 10 => $"{n} مهام", _ => $"{Format.Integer(n)} مهمة" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "actions" : "action")}";

    /// <summary>"12 jours" / "12 يومًا".</summary>
    public string Days(int n) => ui.Lang == Lang.Ar
        ? n switch { 1 => "يوم واحد", 2 => "يومان", _ => $"{Format.Integer(n)} {Format.ArDays(n)}" }
        : $"{Format.Integer(n)}{Format.Nbsp}{(n > 1 ? "jours" : "jour")}";

    // ---------------------------------------------------------- domain vocabularies

    public string Family(Family f) => this["family." + f];
    public string Reason(RejectionReason r) => this["reason." + r];
    public string ReasonFix(RejectionReason r) => this["reasonfix." + r];
    public string Verb(ActionKind k) => this["verb." + k];
    public string Payer(Payer p) => p == Core.Domain.Payer.Cnas ? "CNAS" : "CASNOS";
    public string Status(ClaimStatus s) => this["status." + s];
    public string Kind(ProductKind k) => this["kind." + k];
    public string Source(RiskSource s) => this["source." + s];
    public string SourceRoute(RiskSource s) => s switch
    {
        RiskSource.Expiry => "peremptions",
        RiskSource.Dormant => "stock-dormant",
        _ => "remboursements",
    };
}
