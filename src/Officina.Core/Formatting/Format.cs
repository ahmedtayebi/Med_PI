using System.Globalization;
using System.Text;

namespace Officina.Core.Formatting;

/// <summary>Interface languages. French is the default, Arabic is right-to-left.</summary>
public enum Lang
{
    Fr,
    Ar,
}

/// <summary>
/// Culture-independent formatting for the Algerian pharmacy context.
/// Thousands use a narrow no-break space (U+202F), the decimal mark is a comma,
/// digits stay Latin in both languages (Algerian usage).
/// </summary>
public static class Format
{
    /// <summary>Narrow no-break space used between thousand groups.</summary>
    public const char Thin = ' ';

    /// <summary>No-break space used before the currency unit.</summary>
    public const char Nbsp = ' ';

    public static string CurrencyUnit(Lang lang) => lang == Lang.Ar ? "دج" : "DA";

    /// <summary>Groups an integer: 1284650 → "1 284 650".</summary>
    public static string Integer(long value)
    {
        var negative = value < 0;
        var digits = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
        var sb = new StringBuilder(digits.Length + digits.Length / 3 + 1);
        if (negative)
        {
            sb.Append('−');
        }

        var lead = digits.Length % 3;
        if (lead == 0)
        {
            lead = 3;
        }

        sb.Append(digits, 0, lead);
        for (var i = lead; i < digits.Length; i += 3)
        {
            sb.Append(Thin).Append(digits, i, 3);
        }

        return sb.ToString();
    }

    /// <summary>Number with a fixed count of decimals and a comma mark: 2.45 → "2,5" with 1 decimal.</summary>
    public static string Decimal(double value, int decimals)
    {
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        var integerPart = (long)Math.Truncate(rounded);
        var text = Integer(integerPart);
        if (integerPart == 0 && rounded < 0)
        {
            text = "−" + text;
        }

        if (decimals <= 0)
        {
            return text;
        }

        var frac = Math.Abs(rounded - integerPart);
        var fracDigits = Math.Round(frac * Math.Pow(10, decimals), MidpointRounding.AwayFromZero)
            .ToString(CultureInfo.InvariantCulture)
            .PadLeft(decimals, '0');
        return text + "," + fracDigits;
    }

    /// <summary>Dinar amount, rounded to the dinar: 12450 → "12 450 DA".</summary>
    public static string Dinars(decimal amount, Lang lang = Lang.Fr) =>
        DinarsNumber(amount) + Nbsp + CurrencyUnit(lang);

    /// <summary>Dinar amount without unit, rounded to the dinar.</summary>
    public static string DinarsNumber(decimal amount) =>
        Integer((long)Math.Round(amount, 0, MidpointRounding.AwayFromZero));

    /// <summary>Compact dinars for chart axes: 1 284 650 → "1,28 M", 48 200 → "48 k".</summary>
    public static string DinarsCompact(decimal amount, Lang lang = Lang.Fr)
    {
        var abs = Math.Abs(amount);
        var (m, k) = lang == Lang.Ar ? ("مليون", "ألف") : ("M", "k");
        if (abs >= 1_000_000m)
        {
            return Decimal((double)(amount / 1_000_000m), abs >= 10_000_000m ? 1 : 2) + Nbsp + m;
        }

        if (abs >= 10_000m)
        {
            return Integer((long)Math.Round(amount / 1_000m)) + Nbsp + k;
        }

        return DinarsNumber(amount);
    }

    /// <summary>Percentage from a 0..1 ratio: 0.874 → "87 %" (FR) or "87%" (AR).</summary>
    public static string Percent(double ratio, Lang lang = Lang.Fr, int decimals = 0)
    {
        var text = Decimal(ratio * 100, decimals);
        return lang == Lang.Ar ? text + "%" : text + Nbsp + "%";
    }

    private static readonly string[] MonthsFr =
        ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    private static readonly string[] MonthsFrShort =
        ["janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc."];

    /// <summary>Month names as used in Algeria (Maghreb transliterations of the French names).</summary>
    private static readonly string[] MonthsAr =
        ["جانفي", "فيفري", "مارس", "أفريل", "ماي", "جوان", "جويلية", "أوت", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"];

    private static readonly string[] DaysFr = ["dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi"];
    private static readonly string[] DaysFrShort = ["dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam."];
    private static readonly string[] DaysAr = ["الأحد", "الإثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];

    public static string MonthName(int month, Lang lang, bool shortForm = false) =>
        lang == Lang.Ar ? MonthsAr[month - 1] : shortForm ? MonthsFrShort[month - 1] : MonthsFr[month - 1];

    public static string DayName(DayOfWeek day, Lang lang, bool shortForm = false) =>
        lang == Lang.Ar ? DaysAr[(int)day] : shortForm ? DaysFrShort[(int)day] : DaysFr[(int)day];

    /// <summary>"7 décembre 2026" / "7 ديسمبر 2026".</summary>
    public static string Date(DateOnly date, Lang lang) =>
        $"{date.Day}{Nbsp}{MonthName(date.Month, lang)}{Nbsp}{date.Year}";

    /// <summary>"7 déc." / "7 ديسمبر" (no year).</summary>
    public static string DateShort(DateOnly date, Lang lang) =>
        $"{date.Day}{Nbsp}{MonthName(date.Month, lang, shortForm: true)}";

    /// <summary>"lundi 7 décembre" / "الإثنين 7 ديسمبر".</summary>
    public static string DateLong(DateOnly date, Lang lang) =>
        $"{DayName(date.DayOfWeek, lang)} {date.Day}{Nbsp}{MonthName(date.Month, lang)}";

    /// <summary>"mars 2027" / "مارس 2027".</summary>
    public static string MonthYear(int year, int month, Lang lang, bool shortForm = false) =>
        $"{MonthName(month, lang, shortForm)}{Nbsp}{year}";

    /// <summary>Lot expiry as printed on packs: "03/2027".</summary>
    public static string Expiry(DateOnly date) =>
        date.Month.ToString("00", CultureInfo.InvariantCulture) + "/" + date.Year.ToString(CultureInfo.InvariantCulture);

    /// <summary>Remaining time, short: "dans 19 j" / "خلال 19 يومًا"; past: "périmé depuis 4 j".</summary>
    public static string DaysLeft(int days, Lang lang)
    {
        if (lang == Lang.Ar)
        {
            return days switch
            {
                < 0 => $"منتهي منذ {-days} {ArDays(-days)}",
                0 => "اليوم",
                _ => $"خلال {days} {ArDays(days)}",
            };
        }

        return days switch
        {
            < 0 => $"périmé depuis {-days}{Nbsp}j",
            0 => "aujourd'hui",
            _ => $"dans {days}{Nbsp}j",
        };
    }

    /// <summary>Elapsed time in plain words: "il y a 4 mois" / "منذ 4 أشهر".</summary>
    public static string Ago(int days, Lang lang)
    {
        if (days < 0)
        {
            days = 0;
        }

        if (lang == Lang.Ar)
        {
            if (days == 0)
            {
                return "اليوم";
            }

            if (days < 45)
            {
                return $"منذ {days} {ArDays(days)}";
            }

            var monthsAr = (int)Math.Round(days / 30.4);
            return monthsAr >= 18 ? "منذ أكثر من 18 شهرًا" : $"منذ {monthsAr} {ArMonths(monthsAr)}";
        }

        if (days == 0)
        {
            return "aujourd'hui";
        }

        if (days < 45)
        {
            return $"il y a {days}{Nbsp}j";
        }

        var months = (int)Math.Round(days / 30.4);
        return months >= 18 ? "plus de 18 mois" : $"il y a {months}{Nbsp}mois";
    }

    /// <summary>Arabic plural form for "day" after a number.</summary>
    public static string ArDays(int n) => n switch
    {
        1 => "يوم",
        2 => "يومين",
        >= 3 and <= 10 => "أيام",
        _ => "يومًا",
    };

    /// <summary>Arabic plural form for "month" after a number.</summary>
    public static string ArMonths(int n) => n switch
    {
        1 => "شهر",
        2 => "شهرين",
        >= 3 and <= 10 => "أشهر",
        _ => "شهرًا",
    };

    /// <summary>Signed dinar delta for plain sentences: "+42 300 DA" / "−8 100 DA".</summary>
    public static string DinarsDelta(decimal delta, Lang lang)
    {
        var sign = delta > 0 ? "+" : delta < 0 ? "−" : string.Empty;
        return sign + Dinars(Math.Abs(delta), lang);
    }
}
