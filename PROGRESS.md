# Progress

Status as of 2026-12-07. The milestones are defined in PLAN.md.

> **Blocker:** no .NET SDK is installed on this machine (only the 10.0 runtime), so **nothing has been compiled,
> tested or opened in a browser yet**. Every item marked "written" below still needs a build, test and visual pass.
> To unblock, run `winget install --id Microsoft.DotNet.SDK.10 --exact` and accept the administrator prompt.

| Milestone | State | Notes |
|-----------|-------|-------|
| M0 Docs (PRODUCT, PLAN, DESIGN) | Done | Direction "La notice" chosen from three. Product context inferred from the brief (see D1). |
| M1 Scaffold and design system | Written | Tokens (Jour and Garde), base CSS, self-hosted fonts, shell (rail, top strip), icons, Money, lockup, states. |
| M2 Mock data and tests | Written | Seeded generator (~1,500 products, lots, 18 months of sales, 5 wholesalers, CNAS/CASNOS batches). 30+ xUnit tests written, none run yet. |
| M3 Aujourd'hui (vertical slice) | Written | Money at risk, breakdown, action queue, optimistic update and undo toast, Ctrl+Z. |
| M4 Péremptions | Written | 12-month beeswarm (area = lot value), horizon, family, wholesaler and risk filters, virtualised table, bulk return / promote / transfer. |
| M5 Stock dormant | Written | 90/180/365-day threshold, age buckets, families, virtualised table, recommended action per row, bulk actions. |
| M6 Commande suggérée | Written | One basket per wholesaler (tabs), editable quantities, calculation visible per line, send with undo. |
| M7 Ventes & marges | Written | Period switch, weekly stacked split with Ramadan band, day × hour heatmap, margin ranking, "Mettre en avant". |
| M8 Remboursements | Written | Ledger line, rejection reasons with how to avoid them, ageing, batch table with chase / resubmit. |
| M9 Grossistes | Written | Fill rate vs lead time scatter, monthly trend, comparison table, most-missing products, shift action. |
| M10 Fiche produit | Written | Drawer from rows, scan and search; facts, lots, 12-month history. |
| M11 Ctrl+K | Written | Product search, barcode, canned FR/AR/Darija answers labelled "Démo". |
| M12 Consistency, tablet, audit, README | Partly done | README and DECISIONS are written. Still to do: build, fix errors, browser check (1366×768, 1920×1080, tablet; FR/AR; Jour/Garde), impeccable critique and audit, git commits. |

## Next, once the SDK is installed

1. `dotnet build` → fix every warning (warnings are errors). Correct the package versions (currently the placeholder `10.0.0`).
2. `dotnet test` → make every test pass. Tune the generator if the volume or seasonality tests fail.
3. `git init`, then commit per milestone.
4. Run the app and check it at 1366×768 and 1920×1080, in FR and AR, in Jour and Garde. Then run the impeccable critique on each screen and fix what it finds.
5. Run the final impeccable audit and polish, and update this file.
