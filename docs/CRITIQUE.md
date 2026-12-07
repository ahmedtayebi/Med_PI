⚠️ DEGRADED: single-context (this session does not spawn sub-agents unless the user asks; design review and detector ran in one context)

# Critique, 2026-12-08

Target: the whole app at `http://localhost:5180`, in `src/Officina.Web`. Viewed at 1366×768, 1920×1080 and 768×1024, in FR and AR, Jour and Garde.

## Design health score

| # | Heuristic | Score | Key issue |
|---|-----------|-------|-----------|
| 1 | Visibility of system status | 3 | Skeletons, toasts and "Envoyée" chips are clear. The rail badges don't animate when an action changes them. |
| 2 | Match system / real world | 4 | Pharmacy vocabulary throughout: grossiste, bordereau, Chifa, garde, J−3, DCI naming, Algerian months. |
| 3 | User control and freedom | 3 | Every action can be undone (toast and Ctrl+Z). Bulk actions offer no preview before they run. |
| 4 | Consistency and standards | 3 | One action vocabulary across screens. Fixed: expired lots were treated differently on each screen. |
| 5 | Error prevention | 3 | Expired lots can no longer get unsafe actions. Order quantities accept any value with no sanity bound. |
| 6 | Recognition rather than recall | 3 | The calculation behind each line is shown. Mark colours rely on the legend at first. |
| 7 | Flexibility and efficiency | 3 | Ctrl+K, barcode scan, keyboard tabs, Ctrl+Z. No shortcut to jump between screens. |
| 8 | Aesthetic and minimalist design | 3 | Quiet and dense. The heatmap leaves dead space under it at 1366. |
| 9 | Error recovery | 2 | Error states are generic ("Réessayer"); the mock can't fail in specific ways, so they are barely exercised. |
| 10 | Help and documentation | 2 | Why-lines and calculations act as inline help. There is no help page or first-run explanation. |
| **Total** | | **29/40** | **Good** |

## Design specificity verdict

**Design review:** the product could not be swapped for another category.
- The statement encadré, the dinar figure set in condensed type, the package-insert rules, and the pharmacy-green rail come from the notice-and-counter world.
- The beeswarm of lots, the Chifa rejection reasons with their fixes, and the per-wholesaler baskets come from the domain.
- The structure stays conventional (rail plus top strip) on purpose: this is an Operate surface.

**Detector:** `impeccable detect --json` ran on 56 markup and CSS files (every page, component, chart, layout and global stylesheet, plus index.html) and returned `[]`. The detector could not read the generated scoped-CSS bundle, so per-component colour rules were only partly checked. An empty result does not judge layout.

## What's working

- **One sentence per screen, in dinars, ending in a verb.** The encadré turns a dashboard into an instruction ("Relancer la CASNOS"), with an undo toast behind it.
- **Arabic is designed, not mirrored by accident.** Charts flip, numbers stay LTR, product names stay French, and the months are the Algerian ones.
- **The calculation is visible.** On Commande, "0,6/j × saison 1,71 × 9 jours + 3 − 0 = 12" makes the suggestion something to trust and correct, not a black box.

## Priority issues (found and fixed in this pass)

1. **[P1] Expired lots were offered "Transférer" and counted as risk.** The suggestion was unsafe, and the totals disagreed between screens.
   - Fix: expired lots are now a realised loss, shown as "À retirer du rayon" and excluded from every risk total (D13).
2. **[P1] Tables overflowed at 1366 px** on Péremptions, Stock dormant and Grossistes, cutting off the action column.
   - Fix: the lot number moved into the product lockup, the reason sits under the button, and the return policy wraps.
3. **[P2] Text was cut off where it matters.**
   - Fix: truncated reasons ("Ordonn…") and truncated why-lines now wrap or sit on their own line.
   - Fix: scatter labels now avoid each other.
4. **[P2] Arabic details.**
   - "ي−3" broke under bidi and is now "خلال 3 أيام".
   - "737 أ" is now "737 ألف".
5. **[P2] Misleading signals.**
   - The partial last week looked like a slump; weeks are now counted back from today.
   - "J−561" deadline chips were noise and are hidden beyond 90 days.
   - The bright night fill glared and is now a deeper green.

## Persona red flags

- **Pharmacist at the counter (power user):** scan, Ctrl+K and the queue are fast. Moving between screens still needs the mouse or Tab; letter shortcuts would help.
- **Assistant on night duty (Mode garde):** contrast holds. The toast's undo window is the only time-limited control; it pauses on hover and focus.
- **Old PC at 1366×768:** everything now fits without horizontal scrolling. The Ventes heatmap is small.
- **Screen-reader user:** every chart has a summary and a table. The drawer is a native `dialog`. Not tested with NVDA.

## Minor observations

- A rate of "0,0/j" appeared for slow movers; it now shows two decimals under 0,1.
- Commande showed "0 produit" after sending; the panel head is now hidden.
- Zero stock showed "0,0 j"; it now reads "Rupture".

## Questions to consider

- Should Aujourd'hui remember what was done yesterday, so the morning starts with "hier : 3 actions, 412 000 DA sauvés"?
- Would a printed order sheet (the wholesaler still phones or faxes) be the real end of Commande?

Questions skipped: autonomous run per the brief (no questions to the user).
