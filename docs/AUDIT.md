# Technical audit, 2026-12-08

Target: the whole app (`src/Officina.Web`), served at `http://localhost:5180`. Checks used three sources:
- **Source:** CSS grep and token contrast computed from `tokens.css`.
- **Browser:** scripted DOM checks on all seven routes at 1366×768.
- **Detector:** `impeccable detect` from the previous pass, which returned no findings.

Scores are after the fixes below.

## Audit health score

| # | Dimension | Score | Key finding |
|---|-----------|-------|-------------|
| 1 | Accessibility | 3 | Fixed: field borders at 1.6:1, the error toast at 2.2:1 in Mode garde, and skipped heading levels. Not tested with a real screen reader. |
| 2 | Performance | 3 | Trimmed publish, invariant globalization, Virtualize, preloaded font. Bar fills animate `inline-size`. |
| 3 | Theming | 4 | Every colour is a token; Mode garde is a full palette. The last two hard-coded colours were moved to tokens. |
| 4 | Responsive design | 3 | No overflow at 1366, 1920 or 768. The ≤ 719 px bottom bar has not been visually verified. |
| 5 | Implementation integrity | 4 | Detector clean; one action vocabulary and token system across nine screens. |
| **Total** | | **17/20** | **Good** |

## Implementation integrity verdict

**Pass.** The same tokens, `Money` formatting, `ActionFactory` ids and `ChartFrame` (summary plus table) are used on every screen. Browser checks found:
- no unnamed control;
- no unlabelled field;
- no duplicate id;
- no horizontal overflow on any route.

## Findings and what was done

### P1: fixed
1. **Field borders at 1.6:1** (`.input`, `.select` used `--rule-2`).
   - Standard: WCAG 1.4.11.
   - Fix: new `--ctl-border` token, 3.4:1 in Jour and 3.8:1 in Garde.
2. **Error toast in Mode garde: white on #F08A80, 2.2:1.**
   - File: `ToastHost.razor.css`.
   - Fix: new `--danger-ink` token, 7.5:1 in Garde and 6.6:1 in Jour.
3. **Chart series below 3:1.** `--ser-2` was 2.4:1 and `--ser-4` was 2.1:1 on white.
   - Standard: WCAG 1.4.11, for the meaning-carrying segments.
   - Fix: deepened to #55A080 (3.1:1) and #8A948F (3.1:1). Segments keep their 1 px gap.

### P2: fixed
4. **Heading jump h1 → h3** on five screens: chart titles were `h3` directly under the page `h1`.
   - Fix: `ChartFrame` now has a `Level` parameter, defaulting to `h2`. The drawer passes 3.
5. **Targets under 24 px.**
   - Sort headers were 17 px tall; row links and list links were 21 px.
   - Fix: all three now have a 24 px minimum height.
   - Checkboxes stay 16 px visually, with a 24 px hit area.
   - Standard: WCAG 2.5.8.
6. **Misleading chart summary.** The heaviest "month" reported was the expired lane ("Périmés … à risque").
   - This contradicted D13.
   - Fix: the summary now names the heaviest month still ahead and counts only future expiries.

### P3: noted
7. BarList fills transition `inline-size` (a layout property). The lists have ten rows or fewer, so the impact is negligible. A `transform: scaleX` version would need RTL-aware origins.
8. The Arabic font is not preloaded. Arabic is the second language, and the font loads on first Arabic glyph.

## Positive findings

- Every chart has a sentence summary and a data-table fallback.
- The drawer is a native `<dialog>`.
- Toasts pause on hover and focus.
- Physical `left`/`right` properties are not used anywhere. Logical properties throughout, so RTL needed no overrides.
- `prefers-reduced-motion` shortens durations rather than removing state changes.

## Not covered

- NVDA or JAWS walkthrough.
- A physical barcode scanner.
- Phone widths under 720 px.
- Browsers other than the Chromium in the preview pane.
