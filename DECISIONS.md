# Decisions

Choices made without asking, as the brief requested. Each one can be reversed; the reason is given so you can judge.

## Product and data

| # | Decision | Why |
|---|----------|-----|
| D1 | Product context (PRODUCT.md) was **inferred from the brief** instead of from an interview with the client. | The brief said to work without questions. Review PRODUCT.md first; everything downstream follows from it. |
| D2 | "Argent à risque" = expiry value at risk (≤ 6 months, FEFO projection, at cost) + dormant capital (no sale ≥ 90 days, lots not already counted under expiry) + claims (late outstanding + rejected open). | No double counting. Values **at cost**, because cost is what the pharmacy actually loses. |
| D3 | Expiry risk projects sales **FEFO** at the product's 90-day pace × season factor. | This is how stock actually leaves the shelf. A lot that will sell in time is shown, but not as risk. |
| D4 | The weekly comparison ("+12 400 DA vs 7 days ago") recomputes the same metric at today − 7. | It's a plain-language trend instead of a sparkline, which the brief bans. |
| D5 | The action queue score is stake × (1 + 2·e^(−days/21)), with a 0.62 penalty per repeated action kind. | Close deadlines weigh up to three times more, and the queue stays varied, so it isn't six "Transférer" in a row. |
| D6 | Claims are **batches (bordereaux)**, never invoices or people. Rejections carry a reason and a count only. | Law 18-07: aggregated data only. A test fails the build if a domain type gains a personal field, and another if interface copy mentions patients or prescriptions. |
| D7 | Fictional wholesalers: Cèdre Répartition, Hodna Médical Distribution, Ksar Pharma Logistique, Tell Santé Répartition, Oasis Officine Distribution. Fictional EAN-13 codes use the Algerian 613 prefix. | The brief requires fictional names. Generic place names (Cèdre, Hodna, Ksar, Tell, Oasis) do not match any company we know of. |
| D8 | Medicines use **DCI names** (Amoxicilline 1 g, comprimés), never brand names. | No real brands, and this is how Algerian generics are labelled anyway. |
| D9 | Ramadan dates are a hard-coded table (2023–2030); the weekend is Friday/Saturday; duty nights come every 11–17 days, and today is always one. | Deterministic, with no calendar library. The Sales screen reads the same table to shade Ramadan weeks. |
| D10 | Mock actions resolve state (lots, products, batches, ordered products) inside the mock backend, so every screen and the money-at-risk total react. Undo reverts that state. | The optimistic update and undo are real, not cosmetic. |
| D11 | Two "preference" actions have no stock effect: **Mettre en avant** from the Sales screen and **Commander chez un autre grossiste** from the Wholesalers screen. | They are shelf and buying decisions. Making them change stock would corrupt the other screens. |
| D13 | **Already-expired lots are a realised loss, not money at risk.** They are left out of the péremption and dormant totals and out of the action queue, and are shown as "À retirer du rayon" (table, drawer). | Nothing can be done to save them: proposing to transfer or promote an expired lot would be wrong and unsafe. |
| D14 | The dormant screen shows all dormant capital; Aujourd'hui counts the part that expires within 6 months under péremptions. The dormant encadré says by how much. | No double count on Aujourd'hui, and no unexplained gap between the two screens. |
| D15 | The copy guard test allows the word "ordonnance" only in CNAS rejection-reason labels ("Ordonnance hors délai"). | These are aggregated reasons a bordereau line was rejected, not prescription data. |
| D12 | Generated with a fixed seed (`MockDataGenerator.DefaultSeed`) relative to the **real current date**. | The data always looks current. Tests use a fixed date. |

## Interface

| # | Decision | Why |
|---|----------|-----|
| U1 | Direction **"La notice"** (package-insert typography, pharmacy-green rail, one bordered encadré per screen). See DESIGN.md for the two rejected directions. | It scored best for a "precision instrument at a counter": quiet, dense, legible, and not a generic SaaS look. |
| U2 | Font: **Noto Sans + Noto Sans Arabic**, variable, self-hosted under one family name. | One family for both scripts, so FR/AR mixed lines share metrics. Variable width gives the condensed display figure. OFL licence. |
| U3 | **Latin digits in Arabic** (12 450 دج, not ١٢ ٤٥٠). | This is Algerian practice on invoices, prices and Chifa forms. |
| U4 | Product designations stay **in French in Arabic mode**. | That is what is printed on the pack and what the pharmacist scans. |
| U5 | Algerian Arabic month names (جانفي، فيفري، …) instead of Levantine or Gulf ones. | That's what local users read. |
| U6 | Hex colours, not OKLCH; no `:has()`, no `display: contents` on lists. | The main target is an old PC, which may run an old Chromium. |
| U7 | Charts are HTML or SVG Razor components. Each one has a text summary and a "Voir les données en tableau" fallback. | WCAG 2.2 AA, and no chart library is allowed. |
| U8 | The expiry chart is a beeswarm (area = lot value) with a lane for already-expired lots. Clicking a filled mark selects its lot in the table. | "Lots as marks sized by value", with no overlap, so a heavy month reads as a crowd. |
| U9 | The barcode scanner is detected as ≥ 8 digits typed ≤ 45 ms apart, then Enter. Inside a normal input the scanned digits are removed again; inputs marked `data-accepts-scan` keep them. | A USB scanner is a keyboard, so typing in a field must not be hijacked. |
| U10 | The Ctrl+K answers are **canned templates filled with live mock figures**, labelled "Démo". There is no model and no network call. | The brief asks for a demo, not an AI feature, and bans "AI-powered" badges. |
| U11 | The selection bar sits above the table in the flow, not floating. | Floating bars cover rows on a 768 px tall screen. |
| U12 | Mode garde is a designed dark palette, not an inversion. Source colours are lightened to keep 4.5:1 contrast. | Used at night on duty with the shop lights low. |
| U14 | Rail is 240 px wide (was 216). | "Commande suggérée" and the risk badge fit on one line at 1366 px. |
| U15 | Deadline chips show only within 90 days; Arabic uses "خلال 3 أيام", not a "J−3" transliteration. | "J−561" is noise; the J− shorthand breaks under bidi. |
| U16 | Arabic compact amounts use "ألف" and "مليون", not single-letter abbreviations. | "737 أ" is not a convention Algerian readers know. |
| U17 | The "Données fictives" chip stays visible at every width; the pharmacy name hides first. | The fictional-data label is the legal promise of the demo. |
| U18 | In Mode garde the dominant chart series is a deeper green than the accent. | A large bright fill glares at night. |
| U19 | Field borders use `--ctl-border` (≥ 3:1); hairline rules keep the lighter `--rule-2`. Chart titles are `h2` on pages, `h3` in the drawer. | WCAG 1.4.11 for field edges, without heavier dividers everywhere; a heading order with no skipped levels. |
| U13 | The rail collapses to icons at ≤ 1279 px and becomes a bottom bar at ≤ 719 px. | At 1366 px the full rail fits. Tablets in portrait get the icon rail. |

## Engineering

| # | Decision | Why |
|---|----------|-----|
| E1 | .NET 10, Blazor WebAssembly standalone, `TreatWarningsAsErrors`, `InvariantGlobalization`. Formatting is custom (`Format`), with no culture data. | Small download, and identical output on every machine. |
| E2 | `Officina.Core` (domain, services, mock, formatting) has no UI dependency. `Officina.Web` only sees interfaces. | A real API client replaces `AddOfficinaMockData()` with no UI change (see README). |
| E3 | Singletons for UI state in WASM; components re-render on `UiState.Changed`. | Language and theme switch live, with no reload. |
| E4 | `Virtualize` with `SpacerElement="tr"` on the long tables (expiry lots, dormant products, claim batches). | Hundreds of rows on an old PC. |
| E5 | Catalogue doses are split on a comma only when it follows a letter, unit or bracket (`GeneratedRegex`), and a test guards it. | French decimal commas ("7,5 mg") were being cut into two doses. |
