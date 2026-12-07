# Product

<!-- impeccable:product-schema 1 -->

> Every fact below comes from the written brief. The owner asked for a fully autonomous session with no questions, so the init interview was replaced by inference from that brief. Items marked *(inferred)* are my reading of it, not confirmed answers.

## Platform

web

## Stack

Pinned by the brief: Blazor WebAssembly (standalone) on .NET 10, no component libraries, custom design system (CSS custom properties + Blazor CSS isolation), custom Razor + SVG charts, self-hosted fonts and assets, xUnit + bUnit tests.

## Users

Algerian community pharmacists (officinaux), owners or managers of a single officine. Two situations:

- **At the counter** (most of the time): standing between customers, glancing at the screen for ~30 seconds, often with a barcode scanner in hand. They need the one number and the one next action, not an analysis.
- **In the evening** (less often): sitting down to analyse sales, margins, suppliers and reimbursements.

Night-duty pharmacies (pharmacie de garde) use the app in a dim shop at night.

## Product Purpose

Working name **Officina** (must stay easy to rename). A business-intelligence front end that answers one question on every screen: **"Where am I losing money, and what do I do about it today?"** Success means the pharmacist turns money at risk (expiring lots, dormant stock, stuck or rejected CNAS/CASNOS claims, bad reorders) into actions taken the same day.

## Positioning

Not a generic analytics dashboard: every insight is expressed in dinars and ends in a verb (Retourner au grossiste, Transférer, Mettre en avant, Relancer la CNAS). The product is built around the Algerian officine's real economics: Chifa third-party payment, CNAS/CASNOS delays and rejections, grossistes with uneven fill rates, Ramadan and winter seasonality. *(inferred: the "money in dinars + verb" mechanism is the claim a neighbouring BI tool could not truthfully copy.)*

## Operating Context

- Main hardware: an old counter PC at **1366×768**; also 1920×1080 desktops and tablets.
- Weak or unreliable internet: no CDNs, everything self-hosted.
- Keyboard-first. Barcode scanners act as keyboards (digits then Enter) and must open the product sheet from anywhere.
- Ctrl+K command bar for search and canned natural-language questions in French, Arabic and Algerian Darija (clearly labelled as a demo).
- Languages: **French by default** (the trade language), **Arabic with full RTL mirroring**, switchable live.
- **Mode garde**: a deliberate dark theme for night duty.

## Capabilities and Constraints

- Front-end only. No backend, no auth. All data through service interfaces (`IInventoryService`, `ISalesService`, `IReimbursementService`, `ISupplierService`, …) so a real ASP.NET Core API can replace them.
- Deterministic, seeded mock data: ~1,500 products (DCI + form + dose, parapharmacy, devices), lots with batch numbers and expiry, 18 months of daily sales with seasonality (winter flu, summer, Ramadan), 5 fictional grossistes, CNAS/CASNOS claims (pending, paid, rejected with reason, late).
- Currency: Algerian dinar, formatted `12 450 DA`.
- **No patient data whatsoever** (Algerian Law 18-07): no patient names, prescriptions or diagnoses. Only inventory, sales, supplier and aggregated reimbursement data.
- No real company or brand names, anywhere.
- Actions are mocked but give real feedback: optimistic update plus undo toast.

## Brand Commitments

- Avoid the generic AI/SaaS dashboard look: no purple/blue gradients, glassmorphism, neon on black, sparkle icons, "AI-powered" badges, chat bubble as main UI, rows of identical KPI cards with sparklines and green "+12%", rounded-2xl everywhere, drop shadows everywhere, emoji, lorem ipsum.
- The owner's framing for the visual world: **"a precision instrument used at a pharmacy counter."**

## Evidence on Hand

None. All data is synthetic and must be labelled as demo data where it could be mistaken for real figures. No real customers, testimonials, partners or benchmarks may be invented.

## Product Principles

1. **Money first.** Lead with dinars at risk, not with activity metrics.
2. **Every insight ends in a verb.** If a number cannot lead to an action, it is secondary.
3. **Thirty-second glance.** The counter view must be readable standing up, at 1366×768, in one look.
4. **Bilingual as equals.** Arabic RTL is a first-class layout, not a mirrored afterthought.
5. **Private by construction.** The data model never touches patients.

## Accessibility & Inclusion

WCAG 2.2 AA: contrast, visible focus, full keyboard navigation, ARIA on custom charts with a text summary and an accessible data-table fallback for each. Respect `prefers-reduced-motion`. Tabular figures for all numbers.
