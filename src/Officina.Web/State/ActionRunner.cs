using Officina.Core.Domain;
using Officina.Core.Services;

namespace Officina.Web.State;

/// <summary>
/// Performs mocked actions with real feedback: callers update optimistically, this records the action,
/// shows a toast with undo, and rolls the caller back if anything fails.
/// </summary>
public sealed class ActionRunner(IActionService actions, ToastService toasts, Loc loc)
{
    /// <summary>Actions on money at risk completed in this session (for "déjà traités aujourd'hui").</summary>
    public int HandledCount { get; private set; }

    /// <summary>Dinars taken out of risk in this session.</summary>
    public decimal HandledStake { get; private set; }

    /// <summary>Runs one or more actions.</summary>
    /// <param name="items">Actions to perform.</param>
    /// <param name="message">Toast headline (already localised).</param>
    /// <param name="onRollback">Restores the optimistic UI when the action fails or is undone.</param>
    public async Task<bool> RunAsync(IReadOnlyList<ActionItem> items, string message, Action? onRollback = null)
    {
        if (items.Count == 0)
        {
            return false;
        }

        try
        {
            var receipt = await actions.PerformManyAsync(items);
            var counted = items.Where(i => i.Source is not null).ToList();
            HandledCount += counted.Count;
            HandledStake += counted.Sum(i => i.Stake);
            var detail = counted.Count == 0
                ? null
                : loc.F("toast.removed", loc.Money(counted.Sum(i => i.Stake)));
            toasts.Show(message, detail, async () =>
            {
                await actions.UndoAsync(receipt.Token);
                HandledCount -= counted.Count;
                HandledStake -= counted.Sum(i => i.Stake);
                onRollback?.Invoke();
                toasts.Show(loc["toast.undone"]);
            });
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            onRollback?.Invoke();
            toasts.Show(loc["toast.failed"], isError: true);
            return false;
        }
    }

    /// <summary>Headline for a finished action, e.g. "Retour préparé".</summary>
    public string DoneMessage(IReadOnlyList<ActionItem> items) =>
        items.Count == 1
            ? loc["done." + items[0].Kind]
            : loc.F("done.many", loc.Actions(items.Count));
}
