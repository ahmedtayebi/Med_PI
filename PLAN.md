# Officina: build plan

Front end only, Blazor WebAssembly (.NET 10), mock data behind interfaces. Each milestone ends with: `dotnet build` at zero warnings, tests green, a visual check (1366×768 and 1920×1080, FR and AR, Jour and Garde), an impeccable critique where a screen changed, and a git commit.

## M0: Direction and documents
- PRODUCT.md (product truth, inferred from the brief), DESIGN.md (three directions, choice, tokens, components), DECISIONS.md, this plan.
- **Done when:** DESIGN.md names one chosen direction with tokens for color (Jour and Garde), type, spacing, radius, elevation and motion, plus the component inventory.

## M1: Scaffold and design system
- Solution `Officina.sln`: `src/Officina.Core` (domain, interfaces, generator, mock services, formatting), `src/Officina.Web` (Blazor WASM), `tests/Officina.Core.Tests` (xUnit), `tests/Officina.Web.Tests` (bUnit).
- Self-hosted fonts, `tokens.css`, base styles, app shell (rail, top strip), live FR/AR switch with RTL, Jour/Garde switch, persisted.
- `TreatWarningsAsErrors`, nullable on, trimming on publish.
- **Done when:** the empty shell renders in both languages and both themes, keyboard focus is visible everywhere, build has zero warnings.

## M2: Data
- Domain records; interfaces `IInventoryService`, `ISalesService`, `IReimbursementService`, `ISupplierService`, `IInsightService`, `IActionService`, `ICatalogSearch`.
- Seeded generator: ~1,500 products, lots, 18 months of daily sales with winter/summer/Ramadan seasonality, 5 fictional grossistes, CNAS/CASNOS bordereaux. No patient data.
- Formatting helpers: dinars (`12 450 DA`), dates (FR and Algerian Arabic month names), durations.
- **Done when:** xUnit covers determinism, volumes, seasonality signal, no-patient-data guard, formatting; all green.

## M3: Aujourd'hui (vertical slice)
- Argent à risque as the dominant number, broken down by source, with direct links.
- Action queue: ranked, verb buttons, optimistic update, undo toast, keyboard operable.
- Loading skeleton, empty state ("rien à faire"), error state.
- Barcode scan listener and the product drawer (first version).
- **Done when:** the screen answers the thesis at 1366×768 above the fold in FR and AR, Jour and Garde; critique run and findings fixed.

## M4: Péremptions
- 12-month timeline, lots as marks sized by value, filters (horizon, family, grossiste), selection and bulk actions, table fallback.

## M5: Stock dormant
- Capital tied up, days since last sale, recommended action per product, bulk actions.

## M6: Commande suggérée
- Per-grossiste baskets, quantity from velocity × seasonality × lead time, visible reasoning, editable quantities.

## M7: Ventes & marges
- Remboursable vs parapharmacie split, day × hour heatmap, products ranked by margin contribution.

## M8: Remboursements CNAS
- Pending, late, rejected amounts, top rejection reasons, ageing, relance/correction actions.

## M9: Grossistes
- Fill rate, lead time, stock-outs compared, per grossiste detail.

## M10: Fiche produit
- Side drawer from anywhere (row click, scan, command bar): stock, lots, sales history, margin, grossiste, actions.

## M11: Command bar (Ctrl+K)
- Product search plus canned questions in French, Arabic and Darija, labelled as a demo.

## M12: Consistency, adaptation, final audit
- Re-read DESIGN.md, fix drift; tablet layout; impeccable audit and polish; README (run + plugging a real API); docs updated.

## Definition of done
See the brief: 9 screens, FR/AR live, Jour/Garde, 1366×768 first, scan + Ctrl+K, final audit fixed, zero warnings, tests green, docs up to date.
