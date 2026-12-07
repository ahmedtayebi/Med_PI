using Microsoft.AspNetCore.Components;
using Officina.Web.State;

namespace Officina.Web.Components;

/// <summary>Base for components that must re-render when the language or theme changes.</summary>
public abstract class LocalizedComponent : ComponentBase, IDisposable
{
    [Inject] protected UiState Ui { get; set; } = default!;
    [Inject] protected Loc L { get; set; } = default!;

    protected override void OnInitialized()
    {
        Ui.Changed += OnUiChanged;
        base.OnInitialized();
    }

    private void OnUiChanged() => InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        Ui.Changed -= OnUiChanged;
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
    }
}
