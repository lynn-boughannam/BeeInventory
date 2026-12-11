# Look & Feel — BeeSample

## Executive summary

- **BeeSample keeps its current look.** The design is taken from the existing BeeSample app (Next.js), exported as static HTML/CSS/JS in [`docs/design/design-export/`](design/design-export/index.html). That export is the visual reference for every screen.
- **Bootstrap 5.3 underneath, BeeSample on top.** We do **not** load the export's `theme.css` next to Bootstrap (both style `btn`, `badge`, `card`, `table`, `form-control` and would fight). Instead `wwwroot/css/beesample-theme.css` maps the BeeSample tokens onto Bootstrap's `--bs-*` variables, and adds custom classes only for what Bootstrap doesn't have.
- **Server-rendered Razor + htmx.** No SPA framework, no npm build.
- **One set of shared components** (shell, page header, grid, form fields, badges, rack, toasts, confirm). Feature views use them; they don't invent their own UI.
- The reference implementation of the theme and shell is `docs/design/ui-kit/index.html` (static), which becomes the `/Dev/UiKit` page in the app.

---

## 1. Layout

```
┌───────────────┬──────────────────────────────────────────────────────────────┐
│  BeeSample    │ ▌DEV▐  Search samples, ingredients…        🔔   Sign out    │  ← top bar 64px
│  (logo)    «  ├──────────────────────────────────────────────────────────────┤
│               │  Sample Library / SL-0116                                    │  ← breadcrumb
│  N  Nadia  ADMIN │  Orchid Veil Accord                  [Secondary] [Primary]│  ← page header
│               ├──────────────────────────────────────────────────────────────┤
│  ▸ Dashboard  │                                                              │
│  ▸ Sample Library  Content: cards, tabs, grids, forms                        │
│  ▸ Add Sample │                                                              │
│  ▸ Ingredient List                                                           │
│  ▸ Inventory ▾│                                                              │
│     Requests & Checkouts                                                     │
│     Locations & Stock                                                        │
│  ▸ Orders ▾   │                                                              │
│  ▸ Reports    │                                                              │
│  ▸ System Settings ▾                                                         │
│  (charcoal)   ├──────────────────────────────────────────────────────────────┤
│               │  BeeSample v1.3.0 · Development                              │  ← footer
└───────────────┴──────────────────────────────────────────────────────────────┘
```

- **Sidebar:** charcoal, 256px, collapsible to 64px (remembered in a cookie so the server renders the right width). Active row is lime. A red dot marks a section with pending work. Entries are filtered by the user's permissions.
- **Below 768px:** the sidebar becomes a charcoal mobile header with a 288px drawer.
- **Top bar (64px, cream):** environment badge, global search, notification bell, sign out.
- **Environment:** **DEV** (grey badge) / **STAGING** (orange badge) plus a 4px coloured top border; nothing on LIVE.
- **Page header:** breadcrumb, title (Space Grotesk 28px) on the left, actions on the right. **One primary (lime) button per page.**
- **Footer:** version and environment.
- Detail and form pages are at most 896px wide; reference lists at most 768px.

## 2. Design tokens

Defined once at the top of `beesample-theme.css`. Values come from the BeeSample brand (`globals.css` in the old app).

### Colour

| Token | Value | Used for | Bootstrap variable it feeds |
|---|---|---|---|
| `--bee-lime` | `#CCFF00` | Primary buttons, active nav, Admin badge, segmented control | `--bs-primary` (text on it: forest) |
| `--bee-forest` | `#132A13` | Focus rings, chart bars, text on lime | `--bs-focus-ring-color` |
| `--bee-accent` | `#31E981` | Formulator badge | |
| `--bee-lilac` | `#D8C7FF` | CAS chips, findings panel, Director badge | |
| `--bee-charcoal` | `#1E252B` | Body text, sidebar, tooltips, modal scrim | `--bs-body-color`, `--bs-dark` |
| `--bee-cream` | `#FAF8F5` | Page background, tables, inputs | `--bs-body-bg`, `--bs-tertiary-bg` |
| `--bee-white` | `#FFFFFF` | Cards, dropdowns, dialogs | `--bs-card-bg` |
| `--bee-success` | `#31E981` | Healthy stock, success badges | `--bs-success` (text: forest) |
| `--bee-warning` | `#E8A33D` | 10+ days out, incomplete ingredient (fills and borders). Warning **text** on cream uses `#A86A12`, because `#E8A33D` is too light to read. | `--bs-warning` |
| `--bee-danger` | `#C1292E` | 14+ days out, zero stock, destructive | `--bs-danger` |
| `--bee-info` | `#3D5A99` | Info badges ("Given", "Usage logged") | `--bs-info` |
| `--bee-rating-1…5` | `#C1292E` `#D46635` `#E8A33D` `#8CC65F` `#31E981` | Rating pips (5 = best) | |

Charcoal tints are used for text, lines and fills: `--ink-85` … `--ink-30`, `--line-20` (inputs), `--line-10` (cards, tables), `--line-08` (row dividers), `--wash-08` … `--wash-02` (fills). Use these, not Bootstrap's greys.

**Shelf colours** are **data** (shelf plan in MasterData), not CSS. The theme only holds `--shelf-none` (`#CCCCCC`) for cells outside the plan.

### Type

| Use | Font | Size | Weight |
|---|---|---|---|
| Page title | Space Grotesk | 28px, −0.02em | 700 |
| Section header / card title | Space Grotesk | 18px, −0.01em | 600 |
| Body (default) | Inter | 14px, line height 1.5 | 400 |
| Labels, buttons, links | Inter | 14px | 500 |
| Caption, hint | Inter | 12px | 400 |
| Table header | Inter | 11px, uppercase, 0.04em | 600 |

Both fonts are self-hosted from `wwwroot/fonts` (SIL Open Font License 1.1 — ship `OFL.txt` with them). No font CDN.

### Shape and motion

| Group | Values |
|---|---|
| Radius | 2px pips · 4px bars, rack drawers · 6px menu rows · **8px cards, inputs, buttons, tables** · 12px bell panel · pill for badges and chips |
| Shadow | None on base surfaces. `--shadow-elevated` on cards and hovered rows; `--shadow-floating` on dropdowns, bell panel, drawer. Both forest-tinted. |
| Spacing | Page padding 20px (32px from 768px). Card padding 20px. Sections 24px apart. |
| Motion | 150ms ease-out. Pressed button scales to 0.98. Tiles and drawers lift 2px on hover. `prefers-reduced-motion` turns it off. |

## 3. Shared components

All of them are shown together on the **UI Kit page** (`/Dev/UiKit`, Development only; static version in `docs/design/ui-kit/`). The UI Kit is approved before any feature screen is built. Feature views may only use these components (see [FEATURE_STANDARD.md §5–§6](FEATURE_STANDARD.md)).

**Bootstrap, re-skinned by variables (no custom classes needed)**

| Component | Bootstrap | BeeSample look |
|---|---|---|
| Primary button | `btn btn-primary` | Lime, forest text |
| Secondary button | `btn btn-outline-secondary` | Charcoal outline, 5% wash on hover |
| Danger buttons | `btn btn-danger`, `btn btn-outline-danger` | |
| Badges | `badge rounded-pill text-bg-*` | Success/warning on forest text |
| Card | `card` / `card-body` | White, 1px `--line-10`, 8px radius |
| Table | `table` in `table-responsive` | Cream, 11px uppercase header, `--line-08` dividers |
| Inputs | `form-control`, `form-select`, `form-label`, `form-text`, `invalid-feedback` | Cream fill, forest focus ring |
| Segmented control | `btn-group` + `btn-check` | Checked is lime |
| Dialog | `modal` | Charcoal scrim 40% |
| Dropdowns, column picker | `dropdown-menu` | Floating shadow |
| Alerts, toasts | `alert`, `toast` | From `TempData` after Save |
| Tabs | `nav nav-tabs` | Forest underline on the active tab |
| Pager | `pagination` | |
| Breadcrumb | `breadcrumb` | |

**Custom classes (`bee-*`), because Bootstrap has no equivalent**

| Component | Class | Where |
|---|---|---|
| App shell (sidebar, nav groups, mobile drawer) | `bee-sidebar`, `bee-nav-link`, `bee-topbar` | Layout |
| Environment badge + border | `bee-env bee-env-dev` / `bee-env-staging` | Top bar |
| Role badge | `bee-role bee-role-admin` (lime), `-formulator` (accent), `-director` (lilac), `-supply` (info), `-css` (warning) | Sidebar user row |
| Shelf swatch chip | `bee-swatch` | Grid shelf column, sample detail |
| Health dot | `bee-dot bee-dot-healthy` / `-zero` (dashed red ring) / `-discarded` | Rack, lists |
| Rack | `bee-rack`, `bee-drawer` | Locations & Stock |
| Rating pips | `bee-pips` | Ingredient list and detail |
| Checkout age | `bee-since`, `.is-warning` (10+ days), `.is-overdue` (14+ days) | Dashboard, requests, container rows |
| Incomplete row | `bee-row-incomplete` (amber 10%) | Ingredient list |
| KPI tile | `bee-kpi` | Dashboard, reports |
| Bar charts | `bee-bars` | Dashboard, reports (CSS bars, no chart library) |
| Notification bell | `bee-bell` | Top bar |

**Tag helpers and partials (Razor) built on the above**

`<page-header>`, `<bee-field>`, `<bee-grid>` (sorting, **paging**, column picker saved per user, empty state, htmx reload), `<status-badge>`, `<record-link>`, `<detail-tabs>`, `<audit-footer>`, `<confirm-button>`, `<rack>`.

## 4. Page patterns

| Page | Pattern |
|---|---|
| **List** | Page header with "Columns n/24" and the primary button, one search box, filters, `<bee-grid>`. Sort, search, page and columns live in the query string so a view can be shared. |
| **Detail** | Header with code + name + status; standard tabs (FEATURE_STANDARD §5); audit footer. "Other states" from the design export (empty, discarded banner, delete blocked) are states, not sections. |
| **Create/Edit** | Same `_Form` for both; Save + Cancel; unsaved-changes warning. |
| **Requests & Checkouts** | Waiting / Out with formulators / Answered sections, role-scoped. |
| **Locations & Stock** | Category legend + rack; drill-down with `?shelf=H4`. |
| **Dashboard** | KPI tiles, stock health, samples by category, who has what, recent activity. |

## 5. UX rules

- Show **codes and statuses** prominently — lab users think in sample codes, INCI codes and shelf addresses.
- Numbers right-aligned with tabular figures, fixed decimals (weights 2 decimals, unit in the header: "Remaining (g)").
- Dates displayed as **`dd-MMM-yyyy`** (e.g. 28-Oct-2026), in tables too. Native date inputs are allowed in forms.
- Colour is never the only signal: badges carry text, zero stock is a dashed ring, overdue says "N days out — overdue".
- Disable the submit button and show a pending label ("Saving…") on POST — no double submits.
- Every error message says what to do next.
- Labels on all inputs; keyboard navigable; visible focus ring (forest, 2px, offset 2px).
- Usable on a tablet; full features on desktop.

## 6. Client-side libraries

Managed with **LibMan** (`libman.json`) — no npm/webpack build pipeline.

- bootstrap 5.3.x (CSS + bundle JS)
- htmx 2.x
- jquery + jquery-validation + jquery-validation-unobtrusive (MVC client validation only)
- Icons: the inline SVG set from the design export (no icon font needed)

Pin exact versions. Adding a library needs tech-lead approval (same rule as NuGet).

## 7. Brand assets

- `wwwroot/img/logo-dark.jpg` and `logo-mark.jpg` are used **for now**. They have their own charcoal background, which can show as a faint box. **Open:** ask marketing for SVG or transparent PNG versions.
