---
version: 1
slug: "src-officina-web-pages-today-razor"
primary_target: "src/Officina.Web/Pages/Today.razor"
related_targets: []
---

Scope: Aujourd'hui (home), first of nine Officina screens; visitor mode Operate. Audience: Algerian officine pharmacist at the counter, 30-second glance, 1366x768. Task: see money at risk and act on today's queue. Constraints: FR default + AR RTL, Jour + Garde, no patient data, mock data labelled.

## Direction contract

THESIS: The screen is one answer, not a dashboard: a single encadré states the dinars at risk and its sources, then a ranked queue of verbs. It refuses the KPI-card row with sparklines.

OWN-WORLD: La notice. Paper-white work area, ink-black dense Noto Sans / Noto Sans Arabic with tabular figures, pharmacy-sign green rail (#0D3A2D) and green primary actions, three source colour codes (expiry vermilion, dormant ochre, CNAS steel blue), hairlines not shadows, 2px radii.

STORY: The pharmacist sees how much money is at risk, which source dominates, and the next six actions with their dinar stakes; they press a verb, see it done, and can undo.

FIRST VIEWPORT: Rail at inline-start (216px). Top strip with pharmacy, date, demo label, FR/AR, Garde, Ctrl+K. Main: the encadré across the top: "Argent à risque" sentence, the number at 72px condensed, a full-width proportional bar of three source segments with direct labels, amounts and links. Below: "À faire aujourd'hui" queue, six ranked rows, each with source mark, sentence, dinar stake right-aligned, verb button. All above the fold at 1366x768.

FORM: grounded direction 5 of 7 (La notice), raised by specimen scale contrast, catalog colour code, gate-board re-rank, grid construction. seed:1cced6db9960c0f1

Signature interaction: completing a queue row collapses it in place with the queue re-ranking without losing row identity, and an undo toast restores it. Motion grammar: 120/200/260ms expo-out, state changes only.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
