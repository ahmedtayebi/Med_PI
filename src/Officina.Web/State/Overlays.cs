namespace Officina.Web.State;

/// <summary>A transient message, optionally with an undo.</summary>
public sealed record Toast(int Id, string Message, string? Detail, Func<Task>? Undo, bool IsError);

/// <summary>Bottom toasts with undo. Announced politely to screen readers by the host.</summary>
public sealed class ToastService
{
    private int _next;
    private readonly List<Toast> _items = [];

    public IReadOnlyList<Toast> Items => _items;

    public event Action? Changed;

    public Toast Show(string message, string? detail = null, Func<Task>? undo = null, bool isError = false)
    {
        var toast = new Toast(++_next, message, detail, undo, isError);
        _items.Add(toast);
        if (_items.Count > 3)
        {
            _items.RemoveAt(0);
        }

        Changed?.Invoke();
        return toast;
    }

    public void Dismiss(int id)
    {
        if (_items.RemoveAll(t => t.Id == id) > 0)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>Undoes the most recent undoable toast (Ctrl+Z).</summary>
    public async Task<bool> UndoLatestAsync()
    {
        var last = _items.LastOrDefault(t => t.Undo is not null);
        if (last?.Undo is null)
        {
            return false;
        }

        Dismiss(last.Id);
        await last.Undo();
        return true;
    }
}

/// <summary>The product sheet drawer, openable from anywhere (rows, scan, command bar).</summary>
public sealed class DrawerService
{
    public int? ProductId { get; private set; }

    /// <summary>How the drawer was opened, so it can say "Scanné" when it came from the scanner.</summary>
    public bool FromScan { get; private set; }

    public event Action? Changed;

    public void Open(int productId, bool fromScan = false)
    {
        ProductId = productId;
        FromScan = fromScan;
        Changed?.Invoke();
    }

    public void Close()
    {
        if (ProductId is null)
        {
            return;
        }

        ProductId = null;
        FromScan = false;
        Changed?.Invoke();
    }
}

/// <summary>Ctrl+K command bar.</summary>
public sealed class CommandBarService
{
    public bool IsOpen { get; private set; }
    public string? Seed { get; private set; }

    public event Action? Changed;

    public void Open(string? seed = null)
    {
        IsOpen = true;
        Seed = seed;
        Changed?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Seed = null;
        Changed?.Invoke();
    }
}
