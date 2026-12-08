# Progress

Status as of 2026-12-08. The milestones are defined in PLAN.md.

Build: `dotnet build` passes with 0 warnings (warnings are errors). Tests: 51 Core + 10 Web, all green.

| Milestone | State | Notes |
|-----------|-------|-------|
| M0 Docs (PRODUCT, PLAN, DESIGN) | Done | Direction "La notice" chosen from three. Product context inferred from the brief (see D1). |
| M1 Scaffold and design system | Done | Tokens (Jour and Garde), base CSS, self-hosted fonts, shell (rail, top strip), icons, Money, lockup, states. |
| M2 Mock data and tests | Done | Seeded generator (~1,450 products, lots, 18 months of sales, 5 wholesalers, CNAS/CASNOS batches). |
| M3 Aujourd'hui | Done | Money at risk, breakdown, action queue, optimistic update and undo toast, Ctrl+Z. |
| M4 Péremptions | Done | 12-month beeswarm with an expired lane, filters, virtualised table, bulk return / promote / transfer. |
| M5 Stock dormant | Done | 90/180/365-day threshold, age buckets, families, virtualised table, overlap with péremptions explained. |
| M6 Commande suggérée | Done | One basket per wholesaler, editable quantities, calculation per line, send with undo. |
| M7 Ventes & marges | Done | Period switch, weekly stacked split anchored on today, Ramadan band, heatmap, margin ranking. |
| M8 Remboursements | Done | Ledger, rejection reasons with fixes, ageing, batch table with chase / resubmit. |
| M9 Grossistes | Done | Fill rate vs lead time scatter (labels avoid each other), monthly trend, table, most-missing products. |
| M10 Fiche produit | Done | Drawer from rows, scan and search; expired stock shown apart from stock at risk. |
| M11 Ctrl+K | Done | Product search, barcode, canned FR/AR/Darija answers labelled "Démo". |
| M12 Consistency, tablet, audit, README | Done | Browser pass at 1366×768, 1920×1080 and 768×1024, FR/AR, Jour/Garde. Critique in docs/CRITIQUE.md, technical audit (17/20) in docs/AUDIT.md. |

## Verified in the browser

- Every screen at 1366×768 (the main target), plus 1920×1080 and tablet portrait.
- Arabic: live switch, RTL mirroring of the rail, charts (timeline, stacked columns, scatter) and tables.
- Mode garde on Aujourd'hui, Péremptions and Ventes.
- Actions: run, then undo from the toast; the rail totals and Aujourd'hui follow.
- Barcode burst (simulated keystrokes) opens the drawer with the "Scanné" chip.
- Ctrl+K: "chnou rah yekhser ?" answers in dinars and links to Aujourd'hui.

## Known limits

- Screen-reader pass done through the accessibility tree only, not with NVDA or JAWS.
- The scanner was tested with synthetic key events, not a physical USB scanner.
- Product context (users, pharmacy routine) was inferred from the brief, not from interviews.
