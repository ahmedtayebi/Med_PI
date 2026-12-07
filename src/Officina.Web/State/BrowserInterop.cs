using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Officina.Web.State;

/// <summary>Thin wrapper over the few browser features Blazor does not expose (officina.js).</summary>
public sealed class BrowserInterop(IJSRuntime js)
{
    public ValueTask InitAsync<T>(DotNetObjectReference<T> bridge) where T : class =>
        js.InvokeVoidAsync("officina.init", bridge);

    public ValueTask ApplyDocumentAsync(string lang, string dir, string theme) =>
        js.InvokeVoidAsync("officina.applyDocument", lang, dir, theme);

    public ValueTask<string[]> ReadPrefsAsync() =>
        js.InvokeAsync<string[]>("officina.readPrefs");

    public ValueTask SavePrefAsync(string key, string value) =>
        js.InvokeVoidAsync("officina.savePref", key, value);

    public ValueTask ShowDialogAsync(ElementReference dialog) =>
        js.InvokeVoidAsync("officina.showDialog", dialog);

    public ValueTask CloseDialogAsync(ElementReference dialog) =>
        js.InvokeVoidAsync("officina.closeDialog", dialog);

    public ValueTask FocusAsync(ElementReference element) =>
        js.InvokeVoidAsync("officina.focus", element);

    public ValueTask FocusSelectorAsync(string selector) =>
        js.InvokeVoidAsync("officina.focusSelector", selector);

    public ValueTask ScrollIntoViewAsync(string selector) =>
        js.InvokeVoidAsync("officina.scrollIntoView", selector);
}
