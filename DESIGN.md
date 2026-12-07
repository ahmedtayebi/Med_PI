# Officina: design system

Mode: **Operate**. The pharmacist must know where everything is before noticing the world. The world lends four things only: type, palette, density, and one signature move. Navigation, controls and tables stay the standard ones.

Scene that decides light vs dark: *a pharmacist standing at a lit counter in the daytime, glancing at an old 1366×768 monitor between two customers* → light ground by day. *The same pharmacist alone on night duty, in a dimmed shop, the green cross blinking outside* → **Mode garde**, a dark ground designed for low ambient light, not an inversion.

---

## 1. Three directions

All three come from the Algerian officine's own world (printed matter, signage, paperwork), not from tools.

### A. La notice (chosen)
The folded package insert inside every medicine box: thin white paper, black ink, a dense grotesk set small and tight, French and Arabic printed in parallel columns, and one boxed paragraph (*l'encadré*) where the leaflet stops whispering and states what matters.
- **Palette:** bright paper white, ink black, plus the deep green of the pharmacy sign carrying the shell (side rail) and the primary actions.
- **Type:** one bilingual workhorse sans (Latin + Arabic from the same design family), tabular figures, a condensed width for big numbers.
- **Density:** high, like a leaflet. Suits 1366×768.
- **Signature move: l'encadré.** Each screen opens with exactly one bordered statement: the screen's answer in dinars and the verb that acts on it. Nothing else on the screen is boxed.
- **Honest risk:** sobriety can read as plain if the details are not exact.

### B. La vignette
The price sticker on Algerian medicine boxes (PPA, tarif de référence), a small framed label of tabular figures. Every dinar amount in the app would be set as a vignette lockup.
- **Palette:** white, black, the vignette's colour codes.
- **Signature:** money as labels.
- **Honest risk:** turns into a costume quickly (stickers everywhere), and dozens of framed amounts on one screen become noise. It's also the most predictable "pharmacy" reading.

### C. Garde
The green neon cross and the duty roster taped to the door. Green-dominant shell, night as the native state.
- **Palette:** deep green, black, luminous green.
- **Signature:** the blinking cross as status indicator.
- **Honest risk:** lands close to "neon on black", which the brief forbids, and makes the night theme the identity when day is the main use.

### Evaluation (impeccable)
Weighed on two axes: does the pharmacist recognise their world, and does the product stay clear.
- **A (La notice)** wins on both. Pharmacists read notices every day; the parallel FR/AR text is exactly the bilingual equality the product needs; the density fits the counter screen; and the encadré gives each screen a single, findable answer ("where am I losing money, what do I do today").
- **B** is recognisable but fails clarity at scale (labels everywhere). Kept from it: money always has one consistent lockup (see Money scale).
- **C** is recognisable but steers into a forbidden look and inverts the day/night priority. Kept from it: the pharmacy-sign green owns the shell, and Mode garde gets its own night palette.

Catalog challengers dealt during the roll were also weighed and declined; one discipline from each was kept:
- *Variable type specimen* → hierarchy by scale contrast alone: the dominant number is large and condensed, and has no box, badge or card around it.
- *Catalog-sleeve colour code* → each money source has **one colour code**, used everywhere (bar segment, timeline mark, queue row marker), and is never labelled twice on the same view.
- *Gate board* (competitive) → the action queue is a ranked board: rows keep identity when re-ranked, and a new item stays marked until it's seen.
- *Grid specimen* → visible construction: the timeline, heatmap and ageing charts are drawn on the same column grid tokens as the layout.
- *Character catalog* → fixed furniture per entity: a product is always shown with the same lockup (name, form and dose, code).
- *Bitmap specimen* → one money style, repeated at a fixed set of five sizes only.

---

## 2. Tokens

Values are hex (not OKLCH) on purpose: old counter PCs may run browsers older than Chrome 111. See DECISIONS.md.

### Colour: Jour (light)

| Token | Value | Use |
|---|---|---|
| `--ground` | `#F3F5F4` | app background behind work areas |
| `--surface` | `#FFFFFF` | work areas, the "paper" |
| `--surface-2` | `#F7F8F7` | table header, hover row, subdued panels |
| `--rail` | `#0D3A2D` | side rail: pharmacy-sign green |
| `--rail-ink` | `#E8F1EC` | rail text |
| `--rail-ink-2` | `#A7C2B5` | rail secondary text |
| `--rail-active` | `#165443` | active rail item |
| `--ink` | `#141A17` | primary text |
| `--ink-2` | `#4B5752` | secondary text (7.4:1 on white) |
| `--ink-3` | `#66716C` | tertiary, axis labels (4.9:1 on white) |
| `--rule` | `#DCE1DE` | hairlines |
| `--rule-strong` | `#141A17` | encadré border, strong rules |
| `--accent` | `#0B6B4F` | primary action, selection, focus (6.4:1) |
| `--accent-hover` | `#08573F` | |
| `--accent-ink` | `#FFFFFF` | text on accent |
| `--accent-tint` | `#E4F1EB` | selected row, active filter |
| `--src-expiry` | `#B3361C` | source code: Péremptions |
| `--src-dormant` | `#8F5E00` | source code: Stock dormant |
| `--src-cnas` | `#2D5C9A` | source code: Remboursements |
| `--src-*-tint` | 12% tints | chart fills |
| `--danger` | `#B42318` | errors, rejected |
| `--warning` | `#8A5A00` | late, attention |
| `--success` | `#0B6B4F` | paid, done |
| `--focus` | `#0B6B4F` | 2px ring, 2px offset |
| `--selection` | `#CDE6DA` | text selection |

### Colour: Mode garde (night)
Designed for a dim shop: no pure white, low glare, green-black ground, the shell green stays the identity.

| Token | Value |
|---|---|
| `--ground` | `#0B1411` |
| `--surface` | `#111C18` |
| `--surface-2` | `#16231E` |
| `--rail` | `#07100D` |
| `--rail-ink` / `--rail-ink-2` | `#D5E2DB` / `#8DA699` |
| `--rail-active` | `#12291F` |
| `--ink` / `--ink-2` / `--ink-3` | `#E1E8E4` / `#A8B6AF` / `#879690` |
| `--rule` / `--rule-strong` | `#22312B` / `#A8B6AF` |
| `--accent` / `--accent-hover` / `--accent-ink` | `#54C79B` / `#6FD6AE` / `#05201A` |
| `--accent-tint` | `#15342A` |
| `--src-expiry` / `--src-dormant` / `--src-cnas` | `#EE8B72` / `#DDB25A` / `#86AAE3` |
| `--danger` / `--warning` | `#F08A80` / `#DDB25A` |

### Type
- **Family:** *Noto Sans* + *Noto Sans Arabic*, both variable (weight 100–900, width 62.5–100), self-hosted, merged under one family name `Officina Sans` with `unicode-range`. One design family for both scripts keeps the two languages equal in colour and rhythm.
- **Figures:** `font-variant-numeric: tabular-nums lining-nums` on every number. Digits stay Latin (0–9) in Arabic, as Algerian usage does.
- **Scale** (fixed rem, ratio ≈1.2): `--fs-xs` 12px · `--fs-sm` 13px · `--fs-md` 15px · `--fs-lg` 18px · `--fs-xl` 22px · `--fs-2xl` 28px · `--fs-display` 72px (1366) / 88px (≥1600).
- **Arabic:** line-height 1.65 (Latin 1.45), one step larger on running text via `:lang(ar)`; never letter-spaced.
- **Money scale** (5 sizes only, weight 640, width 87.5, tabular): `money-xs` 13 · `money-sm` 15 · `money-md` 18 · `money-lg` 28 · `money-display` 72/88 at width 75, weight 700, tracking −0.02em.

### Space, radius, elevation, motion
- **Spacing** (4px base): 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 (`--sp-1` to `--sp-8`).
- **Grid:** rail 216px (collapses to 64px under 1280px), content padding 24px, 12 columns, 24px gutter.
- **Radius:** `--r-1` 2px (buttons, inputs, chips), `--r-2` 4px (drawer, dialogs, toasts). No pills, no large radii.
- **Elevation:** structure comes from hairlines, not shadows. Only overlays (drawer, command bar, toast, menus) are raised: `0 16px 40px -12px rgb(8 20 15 / .30), 0 2px 6px rgb(8 20 15 / .10)`. In Garde, overlays are lifted by a lighter surface and a 1px rule instead.
- **Motion:** `--dur-1` 120ms (hover, press) · `--dur-2` 200ms (state change, row collapse, re-rank) · `--dur-3` 260ms (drawer, command bar). Easing `--ease-out: cubic-bezier(0.16, 1, 0.3, 1)`. Motion only states something changed. `prefers-reduced-motion: reduce` sets durations to near zero and removes transforms; re-rank then snaps.

---

## 3. Components

| Component | Notes |
|---|---|
| **AppShell** | Rail (inline-start), top strip (pharmacy, date, data label, language, Garde, Ctrl+K), main. |
| **Encadré** | The signature. One per screen. 1.5px `--rule-strong` border, `--r-1`, statement + money + verb. |
| **Money** | The only way amounts render. Five sizes. `12 450 DA` / `12 450 دج`. |
| **SourceMark** | 8px square in a source colour; the colour code. |
| **ProductLockup** | Name, form and dose, code: same order everywhere. |
| **Button** | primary (accent fill) · secondary (1px ink border) · quiet (text) · danger. Height 32px (dense) or 40px (counter). |
| **ActionQueue / ActionRow** | Ranked board; verb button; optimistic done + undo toast; new rows marked until seen. |
| **Toast** | Bottom inline-end, with Annuler; 6s; announced via `aria-live`. |
| **Drawer** | Fiche produit, inline-end side, 480px, focus trapped, Esc closes. |
| **CommandBar** | Ctrl+K dialog; search + canned questions; "Démo" label on answers. |
| **DataTable** | Sortable headers (`aria-sort`), `Virtualize` for long lists, sticky header, row focus. |
| **Segmented / Select / Checkbox** | Native elements, restyled from tokens. |
| **ChartFrame** | Title, one-sentence text summary, "Voir le tableau" toggle for the accessible table. |
| **Charts** | BreakdownBar, ExpiryTimeline, AgeingBars, Heatmap, SplitColumns, RankBars, SupplierDots. All Razor + SVG. |
| **Skeleton / Empty / Error** | Skeleton keeps the final layout; empty states teach the next step; errors name the fix. |

## 4. Rules that hold across screens
- One encadré per screen; it states the screen's money in dinars and ends in a verb.
- A source colour means the same source everywhere. Status colours (danger, warning, success) are for state only.
- Every number is tabular. Every amount goes through Money.
- Logical properties only (`margin-inline-start`, `inset-inline-end`…); charts mirror their time axis in RTL.
- No eyebrows above headings, no card grids, no side-bar accents on boxes, no emoji, no gradient text.
