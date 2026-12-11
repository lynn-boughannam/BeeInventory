# SLT design export: notes for the ASP.NET Core MVC rebuild

This folder is a static, clickable copy of the SLT (BeeSample) interface. It was converted from the Tailwind classes the Next.js app actually renders, so that the rebuild in Razor and Bootstrap 5.3 can match it. The prototype has no framework, no build step and no CDN.

- Open `index.html`. It links every screen.
- All data is invented: sample codes, raw-material names, INCI-style ingredient names, CAS-style numbers, suppliers, people and figures. None of it comes from the database or seed files.
- Every screen is drawn as an **Admin**. The sample detail page and Requests & Checkouts also have a **Formulator** variant.

| Path | What it is |
|---|---|
| `css/theme.css` | Tokens as CSS variables first, then base, shell, components, screen parts, utilities |
| `js/app.js` | Light behaviour only (listed under [Behaviour](#behaviour-in-jsappjs)) |
| `screens/*.html` | One file per screen. Each carries the full shell (sidebar, top bar, mobile header and drawer) |
| `fonts/` | Inter and Space Grotesk, latin subset, variable weight (woff2) |
| `img/` | `logo-dark.jpg` (full logo on charcoal) and `logo-mark.jpg` (collapsed sidebar) |

---

## 1. Tokens

All tokens are in `:root` at the top of `theme.css`. The source of truth in the app is the `@theme` block in `src/app/globals.css`.

### Colour

| Token | Value | Used for |
|---|---|---|
| `--color-brand-primary` | `#CCFF00` | Primary buttons, active nav row, Admin badge, segmented control, right bar in the paired chart |
| `--color-brand-secondary` | `#132A13` | Focus rings, default chart bars, active report tab underline, "action" rule in the bell panel |
| `--color-brand-accent` | `#31E981` | Formulator role badge |
| `--color-brand-soft` | `#D8C7FF` | CAS chips, Director badge, Key findings panel (25% fill), request icon in activity |
| `--color-neutral-dark` | `#1E252B` | Body text, sidebar, mobile header, tooltips, modal scrim (40%) |
| `--color-neutral-light` | `#FAF8F5` | Page background, tables, inputs, drawers |
| `--color-white` | `#FFFFFF` | Cards, dropdown panels, dialogs |
| `--color-success` | `#31E981` | Success badges, healthy stock |
| `--color-warning` | `#E8A33D` | Warning badges, checkouts out 10 days or more, incomplete-ingredient rows (10%) |
| `--color-danger` | `#C1292E` | Danger badges, checkouts out 14 days or more, zero stock, destructive actions |
| `--color-info` | `#3D5A99` | Info badges ("Usage logged", "Given"), recent cohort bars |
| `--color-rating-5` … `-1` | `#31E981` `#8CC65F` `#E8A33D` `#D46635` `#C1292E` | Rating pips; 5 is best |
| `--color-on-*` | `#132A13` on primary, accent, soft, success and warning; `#FAF8F5` on secondary, danger and info | Text on a coloured fill |

**Opacity.** The app uses many alpha tints of charcoal (for example `neutral-dark/8`). The theme exposes rgb channels (`--rgb-dark: 30 37 43`) and named steps:

- `--ink-85` to `--ink-30` for text
- `--line-20`, `--line-15`, `--line-10` and `--line-08` for borders
- `--wash-08` to `--wash-02` for fills

In Razor, use these variables rather than Bootstrap's `--bs-*` greys.

**Shelf plan.** `--shelf-*` holds 22 colours, one per category or orientation. `--rack-wood` is the rack's gradient frame. In the app these colours come from the shelf-plan data, not from CSS. They are listed here only so the prototype renders.

### Type

| Class | Font | Size | Weight | Tracking | Line height |
|---|---|---|---|---|---|
| `.text-page-title` | Space Grotesk | 1.75rem (28px) | 700 | −0.02em | 1.2 |
| `.text-section-header` | Space Grotesk | 1.125rem (18px) | 600 | −0.01em | 1.3 |
| `.text-body` (default) | Inter | 0.875rem (14px) | 400 | normal | 1.5 |
| `.text-caption` | Inter | 0.75rem (12px) | 400 | normal | 1.4 |
| `.text-table-header` | Inter | 0.6875rem (11px), uppercase | 600 | 0.04em | 1.4 |
| `--text-micro` | Inter | 0.65rem | 400 | normal | 1.25 (rack drawer captions only) |

Medium (500) is used for labels, buttons and links. Semibold (600) is used for counts and emphasis.

### Spacing, radius, shadow, motion

| Group | Values |
|---|---|
| Spacing | Tailwind's 0.25rem scale. Only the steps in use are defined: `--space-0-5` (2px) to `--space-10` (40px). Page padding is 20px, or 32px from 768px up. Cards use 20px padding. Sections are spaced 24px apart. |
| Radius | `--radius-xs` 2px (pips) · `--radius-sm` 4px (bars, drawers) · `--radius-md` 6px (menu rows, tooltips) · `--radius-lg` 8px (cards, inputs, buttons, tables) · `--radius-xl` 12px (bell panel) · `--radius-full` (badges, chips, avatar) |
| Shadow | Base surfaces have none. `--shadow-elevated` is used on cards, tiles and hovered rows. `--shadow-floating` is used on the bell panel, column picker and mobile drawer. Both are forest-tinted. |
| Motion | 150ms `ease-out` on transform, opacity and colour. A pressed button scales to 0.98. Tiles and drawers lift 2px (`translateY(-2px)`) on hover. The bell panel scales from 95% to 100% over 200ms with `cubic-bezier(.34,1.56,.64,1)`. `prefers-reduced-motion` turns all of this off. |
| Layout | Sidebar is 256px, or 64px when collapsed. Top bar is 64px. Below 768px the sidebar is replaced by a charcoal mobile header with a 288px drawer. Detail and form pages are at most 896px wide; Reference lists at most 768px. |

---

## 2. Components

Each entry lists the class in `theme.css`, the closest Bootstrap 5.3 equivalent, where it is used, and its states. Where a class name matches Bootstrap (`btn`, `badge`, `card`, `table`, `form-control`, `form-select`, `form-label`, `modal`), the look here is SLT's own. If you load Bootstrap CSS too, override Bootstrap's variables, or scope these rules, so the two don't fight.

| Component | Class | Bootstrap | Where | States |
|---|---|---|---|---|
| Primary button | `.btn.btn-primary` | `btn btn-primary` (re-skinned to lime) | Add sample, Save, Give, Apply, Record return | hover `brightness(.95)` · active `scale(.98)` · focus-visible 2px forest ring offset 2px · disabled 40% |
| Secondary button | `.btn.btn-secondary` | `btn btn-outline-secondary` | Check out, Log usage, Reject, Discard pieces, Cancel | hover 5% wash · focus ring in charcoal · disabled 40% |
| Danger button | `.btn.btn-danger` | `btn btn-danger` | Discard selected, Confirm discard, Delete (dialog) | hover `brightness(.9)` |
| Danger outline | `.btn-danger-outline` | `btn btn-outline-danger` | Delete permanently | hover 5% danger · disabled (`.is-disabled`) 40% |
| Small outline | `.btn-outline-sm` | `btn btn-sm btn-outline-secondary` | Search, Columns trigger, CAS Add | hover 5% wash |
| Text actions | `.link-action`, `.link-danger`, `.link-disabled`, `.link-muted`, `.link-strong` | `btn btn-link` / `link-*` | Edit / Delete in tables and lists, Clear, View discarded, first table column | hover underline · disabled is 30% with `not-allowed` |
| Badge | `.badge.badge-{success,warning,danger,info,neutral}` | `badge text-bg-*` (pill) | Piece status, transactions, outcomes, flags, Yes/No, CAS in tables | static |
| Role badge | `.role-badge.role-admin` etc. | `badge rounded-pill` | Sidebar user row | static; colours: Admin lime, Formulator accent, Director soft, Supply chain info, CSS warning |
| Swatch chip | `.swatch-chip` | none | Shelf column, sample detail | static |
| Soft chip | `.soft-chip` | none | CAS numbers in the ingredient form | × hover darkens · focus ring |
| Input / select / textarea | `.form-control`, `.form-select`, `.form-textarea` | same names | All forms | placeholder 40% · focus-visible forest border and 30% ring · `.is-invalid` danger border · disabled 50% |
| Field | `.form-field` > `.form-label` + control + `.form-hint` / `.form-error` | `form-label`, `form-text`, `invalid-feedback` | All forms | the error replaces nothing; it sits under the hint |
| Segmented control | `.segmented` | `btn-group` with `btn-check` | Piece weights Auto / Manual | checked is lime · hover 5% · focus ring · disabled 35% |
| Card | `.card` (+ `.card-title`, `.card-title-lg`, `.card-desc`, `.card-hint`) | `card` / `card-body` | Every section | static |
| Table | `.table-wrap` > `.table` | `table` inside `table-responsive` | All lists | clickable rows (`tr.is-clickable`) hover 2% wash plus elevated shadow · `.table-empty` row · `.num` right-aligned tabular |
| Sortable header | `.sort-link` + `.sort-arrow` | none | Sample and ingredient lists | inactive arrow 25% · active arrow full and text full ink · ▲ asc / ▼ desc |
| Column picker | `.col-picker` | `dropdown` with checkboxes | Sample and ingredient lists | panel open/closed · "Save as my default" becomes grey "Saved as your default" (disabled) after saving · at least one column must stay on |
| Rating pips | `.rating` > `.pips` > `.pip.r1`…`.r5` | none | Ingredient list and detail | hover / focus shows tooltip "n/5 — Label" · unrated shows "Not rated" |
| Confirm dialog | `.modal` > `.modal-card` | `modal` | Reject request, Delete ingredient | opens on click · closes on Go back, scrim click or Esc |
| Checkout signal | `.since`, `.since.is-warning`, `.since.is-overdue`, `.row-warning`, `.row-overdue` | none | Dashboard "Who has what", Requests, piece rows | under 10 days: "since date" · 10 days or more: amber "N days out" with an amber left border and tint · 14 days or more: red "N days out — overdue" |
| Alerts | `.notice-warning`, `.notice-danger-panel`, `.flash-error`, `.flash-success` | `alert alert-*` | Incomplete ingredient, discarded sample, form errors | static |
| Incomplete row | `tr.row-incomplete` | `table-warning` | Ingredient list | amber 10% fill; title tooltip "Safety and regulatory data has not been filled in yet." |
| KPI tile | `.kpi` (`a.kpi` when it links) | `card` | Dashboard, reports | linked tiles lift 2px on hover · value turns danger or warning by tone |
| Bar charts | `.cat-chart`, `.bar-chart`, `.paired`, `.bar-track.stacked` | `progress` | Dashboard, reports | static |
| Findings | `.findings` | `alert` (custom) | Expiry and category reports | static |
| Rack | `.rack` > `.rack-grid` > `.drawer` | none | Locations & Stock | occupied drawer is a link that lifts on hover · empty drawer at 70% opacity and not a link · tag turns `#c1292e` when any sample in it has zero stock |
| Health dot | `.health-dot.health-{healthy,zero,discarded}` | none | Rack, shelf drill-down, legend | healthy solid green · zero dashed red ring · discarded 25% grey |
| Sidebar nav | `.nav-link`, `.nav-group`, `.nav-sub`, `.nav-dot` | `nav nav-pills flex-column` + `collapse` | Shell | idle 70% cream · hover 10% cream wash · active lime · group containing the active page is highlighted and open · red dot for "needs attention" |
| Notification bell | `.bell`, `.bell-panel`, `.bell-row.tone-{action,late,info}` | `dropdown-menu` | Top bar, mobile header | dot when anything is waiting · row hover tints by tone · empty state "Nothing is waiting on you." |

---

## 3. Screens

| File | Screen | Notes |
|---|---|---|
| `dashboard.html` | Admin dashboard | 10 KPI tiles, stock-health strip, samples by category, who has what, recent activity |
| `library.html` | Sample Library list | 24 columns, 8 on by default (from `library/columns.tsx`). Includes the zero-stock filter badge and the empty state |
| `sample-detail.html` | Sample detail, Admin | Click Check out / Log usage / Discard pieces / Discard sample to open the inline forms |
| `sample-detail-formulator.html` | Sample detail, Formulator | Request #n, Cancel request, and the reasons a piece can't be requested |
| `sample-form.html` | Add / edit sample | Switch Auto / Manual; in Manual, the sum badge turns green when the pieces add up to 100.00 g. Changing the row updates the swatch |
| `ingredients.html` | Ingredient list | 24 columns, 6 on by default (from `ingredients/columns.tsx`). Delete opens the confirm dialog; it is disabled when the ingredient is in use |
| `ingredient-detail.html` | Ingredient detail | Includes the incomplete banner and "used in 0 samples" states |
| `ingredient-form.html` | Ingredient form | CAS chips can be added and removed |
| `requests.html` / `requests-formulator.html` | Requests & checkouts | Reject opens the dialog; Log return opens the inline form |
| `locations.html` | Locations & Stock | Click a drawer to drill down (`#shelf=I2`); "← Back to shelves" returns |
| `report-library.html`, `report-expiry.html`, `report-category.html` | Reports | Tabs link between the three pages |
| `settings-lists.html` | Reference lists | Edit switches a row to an inline rename |

**"Other states" blocks.** Some pages end with a block headed "Other states" or "Empty states". These show conditions the app renders only in certain data situations: empty lists, the discarded banner, delete allowed or blocked, form errors. They are reference material for the rebuild, **not part of the page layout**. Don't copy those blocks as sections.

---

## 4. Behaviour in `js/app.js`

These hooks use `data-*` attributes, so they port to Razor plus a small script, or to Bootstrap's own JS:

- **Sidebar:**
  - Collapse and expand (`data-sidebar-toggle`), remembered in `localStorage`
  - Nav groups open and close (`data-nav-group`)
- **Mobile:** drawer open and close (`data-drawer-open` / `data-drawer-close`)
- **Bell panel:** opens and closes; closes on an outside click or Esc
- **Modals:** `data-modal-open="id"`. `data-modal-body` fills the dialog body text
- **Inline forms:** show and hide with `data-toggle-target="id"`, used for checkout, log usage, log return and discard sample
- **Discard pieces mode:** shows a checkbox on each in-stock piece and the discard form
- **Column picker:** toggles `[data-col]` cells; Reset to default; Show all; Save as my default
- **Tables:**
  - Sorting on the fake rows (`table[data-sortable]`, `.sort-link[data-sort]`)
  - Search filters the rows in the page (`form[data-table-search]`)
  - Clickable rows (`tr[data-href]`)
- **Rack drill-down:** routed by the URL hash
- **Sample form:**
  - Piece-weight mode switch and the manual sum check
  - Shelf-row swatch
  - INCI checklist filter and "n selected" count
- **Ingredient form:** add and remove CAS chips
- **Reference lists:** inline rename

### Not reproduced statically

These depend on the server or on real data, and need building properly in MVC:

- **Saving anything.** Every form and button that writes is a no-op. Forms without an `action` are stopped; Save on the two edit forms just links to the detail page.
- **Server-side list state.** Sort, search, filter and the chosen columns live in the URL query string in the app (`?sort=…&q=…&cols=…`), so a view can be shared. "Save as my default" stores the layout per user on the server and reloads it next time; "Clear saved layout" removes it.
- **Searching INCI ingredients.** Sample search also matches INCI names that aren't shown in the row. The prototype only searches the text on the page.
- **Sidebar collapse.** The app keeps this in a cookie, so the server renders the right width with no flash.
- **Notifications.** The bell is generated from live data: pending requests, overdue checkouts, late supplier documents and CSS reviews, cancelled requests. The groups, order and tones are real. The row wording in the prototype is illustrative.
- **Role-based rendering.** Menus, buttons and sections appear per role (Admin, Formulator, Director, Supply chain, CSS). Only Admin and Formulator are drawn.
- **Shelf defaulting.** The shelf row and level are suggested from source, then category or orientation. The next free sublevel is filled in, and the form warns when a slot is full.
- **Validation.** Validation is server-side: unique code, expiry after reception, piece weights summing exactly to the received total, at most 5 sublevels.
- **Request rules.** Who can request which piece, one pending request per piece, and so on. See `docs/requirements/inventory.md`.
- **Report figures and "Key findings".** These are computed from data. The prototype's findings text is invented.
- **Rack drill-down URL.** The rack uses `?shelf=H4` in the app; the prototype uses `#shelf=H4`.
- **Pending states.** "Asking…", "Cancelling…" and "Discarding…" button labels and toast-like success lines are not drawn.

---

## 5. Step 3: comparison with the running app

**Live side-by-side comparison was not possible.** Running the app needs:

- LDAP sign-in
- the SQL Server database
- Node 24 (Node 16 is first on this machine's PATH)

The brief also ruled out connecting to the database.

Instead:

- Every page was served from `localhost` and screenshotted in headless Chrome at 1440px, and at 390px through an iframe.
- The screenshots were checked against the app's source: the Tailwind classes in the components and pages, `globals.css`, `lib/nav.ts`, and the column definitions.
- Labels, hints, empty texts and dialog copy were taken from the source wherever the screen shows fixed text.

### Fixed during the check

- **Hidden inline forms were visible.** Elements with the `hidden` attribute showed when a component class set `display`, for example the Log return forms. Fixed with a global `[hidden]{display:none!important}`.
- **Wrong column sets.** The sample and ingredient column sets and labels didn't match `columns.tsx`. Both are now corrected to 24 columns each, with the app's labels and defaults.
- **Invented copy.** The piece-row "days out" label was removed; the app only tints the row. Invented hint and dialog copy was replaced with the app's strings.

### Known differences that remain

1. **Data is fake and volumes are small.** Fourteen to sixteen rows per list. The rack's occupancy is generated, and its drawer contents use made-up codes (SL-02xx).
2. **Ingredient detail values are placeholders.** Values in Identification, Regulatory status, Toxicology and Environmental (molecular formula and weight, DAP, NOAEL, restriction, hazard statements) are obvious placeholders such as `CxHyOz-3` and `H4xx`, not plausible chemistry.
3. **Dashboard copy is illustrative.** The activity wording ("Received 75.00 g of …") and the bell rows are written to look plausible. The app builds them from records.
4. **Some hints depend on data.** Examples: "H4 already holds a sample…", and the multi-row zone notes on the shelf fields. Only one example of each is shown.
5. **Native date inputs** show in the browser's locale, for example dd/mm/yyyy. The app uses the same native inputs, so this matches, but it differs from the ISO dates shown in tables.
6. **The logo JPG** has its own charcoal background, which can show as a faint box against the sidebar on some screens. This matches the app, which uses the same files.
7. **Small inconsistencies in the app itself.** These were reproduced, not fixed:
   - The non-admin dashboard uses `text-neutral-900` / `text-sm` instead of the tokens.
   - Cards are white while tables and inputs sit on cream.
   - No written spec exists for the type scale beyond `globals.css`.
8. **Only the requested screens are linked.** Sidebar links to other screens (Orders, Supply Chain, Document Review, the Feedback pages, User Settings, Menu Settings) go to `#not-in-export`.

---

## 6. Licences

Inter and Space Grotesk are under the SIL Open Font License 1.1. They can be bundled and self-hosted; keep the OFL notice with the fonts if they ship in the product. The logos are the client's own brand assets, copied from `public/brand/`.
