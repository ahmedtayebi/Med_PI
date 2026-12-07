using System.Text;

namespace Officina.Core.Text;

/// <summary>
/// Search normalisation that works with invariant globalisation (no ICU in WebAssembly):
/// lower-case, French diacritics removed, Arabic letter variants unified, tatweel and harakat dropped.
/// </summary>
public static class TextNormalizer
{
    public static string Normalize(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length);
        foreach (var raw in input)
        {
            var c = char.ToLowerInvariant(raw);
            switch (c)
            {
                case 'à' or 'â' or 'ä' or 'á' or 'ã':
                    sb.Append('a');
                    break;
                case 'é' or 'è' or 'ê' or 'ë':
                    sb.Append('e');
                    break;
                case 'î' or 'ï' or 'í':
                    sb.Append('i');
                    break;
                case 'ô' or 'ö' or 'ó':
                    sb.Append('o');
                    break;
                case 'ù' or 'û' or 'ü' or 'ú':
                    sb.Append('u');
                    break;
                case 'ç':
                    sb.Append('c');
                    break;
                case 'œ':
                    sb.Append("oe");
                    break;
                case 'æ':
                    sb.Append("ae");
                    break;
                case '’' or '\'' or '`' or 'ʼ':
                    sb.Append('\'');
                    break;
                // Arabic: unify alef forms, taa marbuta, alef maqsura; drop tatweel and diacritics.
                case 'أ' or 'إ' or 'آ' or 'ٱ':
                    sb.Append('ا');
                    break;
                case 'ة':
                    sb.Append('ه');
                    break;
                case 'ى':
                    sb.Append('ي');
                    break;
                case 'ـ':
                    break;
                case >= 'ً' and <= 'ٟ':
                    break;
                case ' ' or ' ' or '\t':
                    sb.Append(' ');
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString().Trim();
    }

    /// <summary>Splits into normalised word tokens (letters and digits).</summary>
    public static string[] Tokens(string? input)
    {
        var norm = Normalize(input);
        var sb = new StringBuilder(norm.Length);
        foreach (var c in norm)
        {
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
