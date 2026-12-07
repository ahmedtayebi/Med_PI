namespace Officina.Web.Components;

/// <summary>Current sort of a table. Amount columns start descending, text columns ascending.</summary>
public sealed class SortState(string key, bool descending = true)
{
    public string Key { get; private set; } = key;
    public bool Descending { get; private set; } = descending;

    public void Toggle(string key, bool defaultDescending)
    {
        if (Key == key)
        {
            Descending = !Descending;
        }
        else
        {
            Key = key;
            Descending = defaultDescending;
        }
    }

    public IEnumerable<T> Apply<T, TKey>(IEnumerable<T> rows, Func<T, TKey> selector) =>
        Descending ? rows.OrderByDescending(selector) : rows.OrderBy(selector);
}
