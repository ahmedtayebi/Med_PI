# Officina

Business intelligence front end for Algerian community pharmacies (officines). Every screen answers one question:
**where am I losing money, and what do I do about it today?**

Front end only. Blazor WebAssembly (.NET 10), no component library, no CDN. All data is fictional and generated
locally. The app handles **no patient data**: no names, no prescriptions, no diagnoses. It only uses inventory,
sales, supplier and aggregated reimbursement data (Law 18-07).

> The name "Officina" is a placeholder. To rename it, change `app.name` in `src/Officina.Web/State/Strings.cs`,
> the `<title>` and boot text in `wwwroot/index.html`, and the wordmark in `Layout/Rail.razor`.

## Run it

Requires the **.NET 10 SDK**.

```powershell
dotnet run --project src/Officina.Web --urls http://localhost:5180
```

Open http://localhost:5180. Keyboard shortcuts:

| Key | Action |
|-----|--------|
| `Ctrl` + `K` or `/` | Search a product, or ask a demo question ("chnou rah yekhser ?") |
| Barcode scanner (digits, then Enter) | Opens the product sheet from anywhere |
| `Ctrl` + `Z` (outside a field) | Undoes the last action |
| `Échap` | Closes the sheet or the search |

To try the scanner without one, type a 13-digit code fast in the search bar, or copy one from a product sheet.

Tests and a publish build:

```powershell
dotnet test
```

```powershell
dotnet publish src/Officina.Web -c Release -o publish
```

`publish/wwwroot` is a static site: serve it from any web server (enable the `.wasm` and `.dat` MIME types).

## Layout

```
src/Officina.Core      domain records, service interfaces, formatting (12 450 DA), text normalisation,
                       the seeded mock generator and mock services, the demo question matcher
src/Officina.Web       Blazor app: Layout/, Pages/ (9 screens), Components/ (design system + SVG charts),
                       State/ (language, theme, toasts, drawer, action runner), wwwroot/css (tokens, base)
tests/                 xUnit (generator, formatting, insights, assistant) and bUnit (components, strings)
```

Design rationale is in `DESIGN.md`, choices made without asking are in `DECISIONS.md`, and status is in `PROGRESS.md`.

## Plug in a real API

The UI only depends on the interfaces in `src/Officina.Core/Services/Interfaces.cs`:

| Interface | Feeds |
|-----------|-------|
| `IInventoryService` | products, lots, expiring lots, dormant stock, search, barcode lookup |
| `ISalesService` | daily sales, day × hour heatmap, margin ranking, product history |
| `IReimbursementService` | CNAS/CASNOS batches, summary, ageing, rejection reasons (aggregated) |
| `ISupplierService` | wholesalers, service statistics, suggested orders |
| `IInsightService` | money at risk and today's ranked actions |
| `IActionService` | performing and undoing actions (return, transfer, promote, chase, resubmit, order) |
| `IClock` | the pharmacy's "today" |

Steps:

1. Write one class per interface that calls your API with `HttpClient`, for example `ApiInventoryService : IInventoryService`.
   The records in `Officina.Core/Domain` are the contract: return them as they are, or map your DTOs to them.
2. Add a registration method next to `AddOfficinaMockData` in `src/Officina.Web/State/ServiceRegistration.cs`:

   ```csharp
   public static IServiceCollection AddOfficinaApi(this IServiceCollection services, Uri baseAddress)
   {
       services.AddSingleton<IClock, SystemClock>();
       services.AddScoped(_ => new HttpClient { BaseAddress = baseAddress });
       services.AddScoped<IInventoryService, ApiInventoryService>();
       services.AddScoped<ISalesService, ApiSalesService>();
       services.AddScoped<IReimbursementService, ApiReimbursementService>();
       services.AddScoped<ISupplierService, ApiSupplierService>();
       services.AddScoped<IInsightService, ApiInsightService>();
       services.AddScoped<IActionService, ApiActionService>();
       return services;
   }
   ```

3. In `src/Officina.Web/Program.cs`, replace `AddOfficinaMockData(...)` with `AddOfficinaApi(new Uri("https://…"))`.

Notes for the API side:

- **Amounts** are `decimal` dinars. Stock values are **at cost**. Formatting is done by the UI.
- **Actions** must be idempotent by `ActionItem.Id`. `PerformManyAsync` returns a token, and `UndoAsync(token)` must
  revert the whole batch. Raise `IActionService.Changed` after both so the open screens refresh.
- Every method takes a `CancellationToken`. The UI shows its own loading, error (with retry) and empty states.
- Keep claims **aggregated by batch**. Nothing in the contract has room for patient or prescription data, and a test
  (`Domain_holds_no_patient_data`) fails if a domain type gains such a field.

You can also keep the mock services for some interfaces and use real ones for others: register whichever implementation you need for each interface.
