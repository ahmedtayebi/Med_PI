using Officina.Core.Text;

namespace Officina.Core.Assistant;

/// <summary>Questions the demo command bar can answer.</summary>
public enum AssistantIntent
{
    MoneyAtRisk,
    Expiry,
    Dormant,
    Claims,
    Reorder,
    Sales,
    Margin,
    Wholesalers,
}

/// <summary>How the question was written, so the answer can say it understood.</summary>
public enum QueryDialect
{
    French,
    Arabic,
    Darija,
}

/// <summary>Result of matching a free-text question.</summary>
public sealed record AssistantMatch(AssistantIntent Intent, QueryDialect Dialect, int Confidence);

/// <summary>
/// Demo-only keyword matcher for French, Modern Standard Arabic and Algerian Darija (Latin "arabizi" or Arabic script).
/// It never calls a model: answers are canned templates filled with the mock data.
/// </summary>
public static class DemoAssistant
{
    private static readonly (AssistantIntent Intent, string[] Fr, string[] Ar, string[] Darija)[] Lexicon =
    [
        (AssistantIntent.MoneyAtRisk,
            ["perds", "perd", "perte", "pertes", "perdre", "risque", "argent", "fuite"],
            ["خسارة", "يخسر", "نخسر", "اخسر", "خطر", "خساره", "الخسارة"],
            ["yekhser", "yakhser", "khsara", "khasra", "nkhser", "nekhser", "khaser", "yokhser", "يخسر", "نخسر", "خسارة"]),
        (AssistantIntent.Expiry,
            ["perime", "perimes", "peremption", "peremptions", "expire", "expirent", "expiration", "perimer"],
            ["صلاحية", "صلاحيه", "منتهي", "تنتهي", "انتهاء", "الصلاحية"],
            ["yfout", "fat", "perimi", "perimiw", "yperimi", "تفوت", "فات", "بيريمي"]),
        (AssistantIntent.Dormant,
            ["dormant", "dormants", "bouge", "immobilise", "immobilisee", "vend", "invendu", "invendus"],
            ["راكد", "الراكد", "يباع", "مجمد"],
            ["yetba3", "yetbaa", "mayetba3ch", "ytba3", "ybi3ch", "raked", "rakda", "يتباع", "ما يتباعش"]),
        (AssistantIntent.Claims,
            ["cnas", "casnos", "chifa", "rembourse", "remboursement", "remboursements", "rejet", "rejets", "rejete", "bordereau", "tiers"],
            ["الضمان", "شفاء", "تعويض", "التعويض", "كناس", "كاسنوس", "مرفوض", "رفض"],
            ["chifa", "cnas", "casnos", "khalsouni", "khlsouni", "خلصوني", "الكناس"]),
        (AssistantIntent.Reorder,
            ["commande", "commander", "rupture", "ruptures", "manque", "manquant", "reapprovisionner", "stock"],
            ["طلبية", "نطلب", "نفاد", "نقص", "الطلبية"],
            ["nkommandi", "ncommandi", "nkomandi", "commandi", "khass", "naqes", "na9es", "نكوموندي", "ناقص"]),
        (AssistantIntent.Sales,
            ["vente", "ventes", "vendu", "chiffre", "affaires", "hier", "recette"],
            ["مبيعات", "المبيعات", "بعت", "بيع"],
            ["bi3t", "bia3t", "chhal", "bi3", "lbareh", "lbarah", "بعت", "شحال"]),
        (AssistantIntent.Margin,
            ["marge", "marges", "rentable", "rentables", "gagne", "benefice", "benefices", "rapporte"],
            ["ربح", "هامش", "فائدة", "الربح", "أرباح"],
            ["fayda", "nerbah", "rbe7", "rbah", "yjib", "فايدة", "نربح"]),
        (AssistantIntent.Wholesalers,
            ["grossiste", "grossistes", "fournisseur", "fournisseurs", "livraison", "livre", "fiable", "repartiteur"],
            ["موزع", "مورد", "الموزع", "تاجر", "توزيع"],
            ["grossiste", "fournisseur", "a7san", "ahsan", "chkoun", "شكون", "قروسيست"]),
    ];

    /// <summary>Common Darija markers in Latin script, used to tell Darija from French.</summary>
    private static readonly HashSet<string> DarijaMarkers = new(StringComparer.Ordinal)
    {
        "chnou", "chno", "wach", "wesh", "rah", "rahi", "kayen", "chhal", "chkoun", "kifach", "bezaf", "lyoum", "lbareh", "ana", "ndir", "nkhalass", "3la", "fi", "li", "had",
    };

    private static readonly HashSet<string> DarijaArabicMarkers = new(StringComparer.Ordinal)
    {
        "واش", "شنو", "راه", "راهي", "كاين", "شحال", "شكون", "كيفاش", "بزاف", "ليوم", "البارح", "نديرو",
    };

    public static QueryDialect DetectDialect(string query)
    {
        var tokens = TextNormalizer.Tokens(query);
        var arabicScript = query.Any(c => c is >= '؀' and <= 'ۿ');
        if (arabicScript)
        {
            return tokens.Any(DarijaArabicMarkers.Contains) || tokens.Any(t => Lexicon.Any(l => l.Darija.Contains(t))) && !tokens.Any(t => Lexicon.Any(l => l.Ar.Contains(t)))
                ? QueryDialect.Darija
                : QueryDialect.Arabic;
        }

        var hasDigitLetters = tokens.Any(t => t.Any(char.IsLetter) && t.Any(c => c is '3' or '7' or '9'));
        return hasDigitLetters || tokens.Any(DarijaMarkers.Contains) || tokens.Any(t => Lexicon.Any(l => l.Darija.Contains(t) && !l.Fr.Contains(t)))
            ? QueryDialect.Darija
            : QueryDialect.French;
    }

    /// <summary>Returns the best intent for a question, or null when nothing matches.</summary>
    public static AssistantMatch? Match(string query)
    {
        var tokens = TextNormalizer.Tokens(query);
        if (tokens.Length == 0)
        {
            return null;
        }

        var normalizedLexicon = Lexicon.Select(l => (l.Intent, Words: l.Fr.Concat(l.Ar).Concat(l.Darija).Select(TextNormalizer.Normalize).ToHashSet(StringComparer.Ordinal)));
        AssistantIntent? best = null;
        var bestScore = 0;
        foreach (var (intent, words) in normalizedLexicon)
        {
            var score = 0;
            foreach (var t in tokens)
            {
                if (words.Contains(t))
                {
                    score += 3;
                }
                else if (t.Length >= 5 && words.Any(w => w.Length >= 5 && (t.StartsWith(w, StringComparison.Ordinal) || w.StartsWith(t, StringComparison.Ordinal))))
                {
                    score += 1;
                }
            }

            // Arabic attaches articles and conjunctions: also try without a leading "ال" / "و".
            foreach (var t in tokens.Where(t => t.Length > 3 && (t.StartsWith("ال", StringComparison.Ordinal) || t.StartsWith('و'))))
            {
                var stripped = t.StartsWith("ال", StringComparison.Ordinal) ? t[2..] : t[1..];
                if (words.Contains(stripped))
                {
                    score += 2;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = intent;
            }
        }

        return best is null ? null : new AssistantMatch(best.Value, DetectDialect(query), bestScore);
    }

    /// <summary>Example questions shown in the command bar.</summary>
    public static readonly (string Text, QueryDialect Dialect)[] Examples =
    [
        ("chnou rah yekhser ?", QueryDialect.Darija),
        ("Quels lots périment ce mois-ci ?", QueryDialect.French),
        ("ما هي المبالغ المرفوضة من الضمان الاجتماعي؟", QueryDialect.Arabic),
        ("wach nkommandi lyoum ?", QueryDialect.Darija),
        ("Quel grossiste livre le mieux ?", QueryDialect.French),
        ("شحال بعت البارح؟", QueryDialect.Darija),
    ];
}
