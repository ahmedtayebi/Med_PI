using Officina.Core.Formatting;

namespace Officina.Web.State;

/// <summary>Colour theme: Jour (day) or Garde (night duty).</summary>
public enum Theme
{
    Jour,
    Garde,
}

/// <summary>Language and theme. Changing either re-renders subscribers live, without reload.</summary>
public sealed class UiState
{
    public Lang Lang { get; private set; } = Lang.Fr;
    public Theme Theme { get; private set; } = Theme.Jour;

    public bool IsRtl => Lang == Lang.Ar;
    public string LangCode => Lang == Lang.Ar ? "ar-DZ" : "fr-DZ";
    public string Dir => IsRtl ? "rtl" : "ltr";
    public string ThemeCode => Theme == Theme.Garde ? "garde" : "jour";

    public event Action? Changed;

    public void SetLang(Lang lang)
    {
        if (lang == Lang)
        {
            return;
        }

        Lang = lang;
        Changed?.Invoke();
    }

    public void SetTheme(Theme theme)
    {
        if (theme == Theme)
        {
            return;
        }

        Theme = theme;
        Changed?.Invoke();
    }

    /// <summary>Restores persisted preferences without raising Changed twice.</summary>
    public void Restore(string? lang, string? theme)
    {
        Lang = lang == "ar" ? Lang.Ar : Lang.Fr;
        Theme = theme == "garde" ? Theme.Garde : Theme.Jour;
        Changed?.Invoke();
    }
}
