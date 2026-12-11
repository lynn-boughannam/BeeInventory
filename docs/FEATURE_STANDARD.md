# Feature Standard — how every feature is built

## Executive summary

- Every feature (e.g. "Suppliers", "Ingredients", "Samples") is built with the **same files, same names, same controller actions, same view models and same views**. If you've seen one feature, you know them all.
- Features are delivered in **two stages**: **A. Clickable prototype** (real views + fake data) → design accepted → **B. Functional** (real database, validation, tests). Controllers and views carry over almost unchanged.
- Look and feel and navigation come from **shared components only** (tag helpers + partials). Feature views compose them; they don't write their own layout HTML/CSS.
- The reference implementation is `Modules/Ingredients` → **Ingredients** feature. When in doubt, copy it.

This file is the contract the AI must follow when asked to "create feature/module X". See also [AI_GUIDELINES.md](../AI_GUIDELINES.md) and the prompt in [prompts/new-feature.md](prompts/new-feature.md).

---

## 1. Vocabulary

| Term | Meaning | Example |
|---|---|---|
| **Module** | A business area with its own schema, Area and sidebar section | `MasterData` |
| **Feature** | One managed thing inside a module, with its own screens | `Suppliers` (entity `Supplier`) |
| **Slice** | One user action inside a feature, one PR | "Create supplier" |

Placeholders below: `{Module}` = `MasterData`, `{Feature}` = `Suppliers` (plural), `{Entity}` = `Supplier` (singular).

---

## 2. Files every feature has (exact list)

### Module project — `src/Modules/{Module}/Beesline.BeeSample.{Module}/`
```
Domain/
  {Entity}.cs                                   entity + business methods
  {Entity}Status.cs                             if it has a lifecycle
Application/{Feature}/
  I{Entity}Service.cs                           the ONLY entry point the controller uses
  {Entity}Service.cs                            real implementation      (Stage B)
  Fake{Entity}Service.cs                        in-memory sample data   (Stage A)
  {Entity}ListQuery.cs                          filter + paging + sort input
  {Entity}ListItemDto.cs                        one grid row
  {Entity}DetailsDto.cs                         full record for details/edit
  Create{Entity}Command.cs / Update{Entity}Command.cs
  Create{Entity}CommandValidator.cs / Update{Entity}CommandValidator.cs
  {Entity}Mappings.cs                           entity → DTO extension methods
  {Entity}SearchProvider.cs                     global search entry (code + name), see §6
Infrastructure/
  Configurations/{Entity}Configuration.cs       EF mapping, precision, indexes
  Migrations/...                                (Stage B)
  {Module}Api.cs                                implements {Module}.Contracts.I{Module}Api (once per module)
{Module}Module.cs                               Add{Module}Module(...) registration (once per module)
```

### Web project — `src/Beesline.BeeSample.Web/Areas/{Module}/`
```
Controllers/{Feature}Controller.cs
Models/{Feature}/
  {Entity}IndexViewModel.cs                     Filter + PagedList<{Entity}RowViewModel>
  {Entity}RowViewModel.cs
  {Entity}FormViewModel.cs                      shared by Create AND Edit
  {Entity}DetailsViewModel.cs
  {Entity}ViewModelMappings.cs                  DTO ↔ view model, view model → command
Views/{Feature}/
  Index.cshtml                                  page header + filters + grid
  _Filters.cshtml
  _Grid.cshtml                                  partial, reloaded by htmx
  Details.cshtml                                header + tabs + audit footer
  Create.cshtml / Edit.cshtml                   both just render _Form
  _Form.cshtml                                  the ONLY place fields are defined
{Module}Menu.cs                                 sidebar entries for this module
```

### Tests — `tests/Beesline.BeeSample.{Module}.Tests/{Feature}/`
```
{Entity}Tests.cs                                domain rules
{Entity}ServiceTests.cs                         use cases
Create{Entity}CommandValidatorTests.cs
```

**Nothing else** is added without a reason written in the PR. No extra layers, no "Helpers" folders, no ViewBag.

---

## 3. Controller — standard shape

Every feature controller has the same actions, in this order. Leave out actions the feature doesn't allow; don't add differently-named ones.

| Action | Verb | Returns | Purpose |
|---|---|---|---|
| `Index(query)` | GET | View | List page with filters |
| `Grid(query)` | GET | Partial `_Grid` | htmx reload for filter/sort/page |
| `Details(id)` | GET | View | Read-only record |
| `Create()` | GET | View | Empty form |
| `Create(model)` | POST | Redirect to `Details` | |
| `Edit(id)` | GET | View | Filled form |
| `Edit(id, model)` | POST | Redirect to `Details` | |
| `Delete(id)` | POST | Redirect to `Index` | Only if allowed; confirm modal |
| `Submit(id)`, `Approve(id)`, ... | POST | Redirect to `Details` | Workflow actions, verbs only |
| `Export(query)` | GET | Excel file | Same filters as Index |

```csharp
[Area("MasterData")]
[Authorize(Policy = MasterDataPolicies.ViewSuppliers)]
public class SuppliersController(ISupplierService suppliers) : Controller
{
    public async Task<IActionResult> Index(SupplierListQuery query, CancellationToken ct)
        => View(SupplierIndexViewModel.From(query, await suppliers.ListAsync(query, ct)));

    public async Task<IActionResult> Grid(SupplierListQuery query, CancellationToken ct)
        => PartialView("_Grid", SupplierIndexViewModel.From(query, await suppliers.ListAsync(query, ct)));

    [Authorize(Policy = MasterDataPolicies.EditSuppliers)]
    [HttpPost]
    public async Task<IActionResult> Create(SupplierFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await suppliers.CreateAsync(model.ToCreateCommand(), ct);
        if (result.IsFailure)
        {
            ModelState.AddResult(result);              // shared extension
            return View(model);
        }

        this.ToastSuccess($"Supplier {model.Code} created.");   // shared extension
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }
    // Details / Edit / ... follow the same shape
}
```

Rules: no logic beyond bind → call service → map → view/redirect. One service per controller.

---

## 4. View models — standard shape

| View model | Contains | Never contains |
|---|---|---|
| `IndexViewModel` | `Query` (filters, page, sort), `PagedList<RowViewModel>` | Entities, DTOs |
| `RowViewModel` | Only the columns shown, pre-formatted where needed | Collections |
| `FormViewModel` | Editable fields with DataAnnotations, `Id?`, `RowVersion`, lookup lists (`IReadOnlyList<SelectOption>`) | Read-only/audit data |
| `DetailsViewModel` | `Header` (Code, Name, Status), sections per tab, `Audit`, `Related` links, `Permissions` (CanEdit, CanApprove) | Business rules |

Permissions are computed in the controller/service and passed in — views never check roles themselves.

---

## 5. Views — standard building blocks

Views are **composed only from shared components**. Raw Bootstrap markup is allowed inside a component, not inside feature views.

| Need | Use |
|---|---|
| Title, breadcrumb, action buttons | `<page-header title="Suppliers"><page-action ...></page-header>` |
| Filter bar | `<filter-bar>` partial with `<bee-field>` inputs |
| Table | `<bee-grid>` (sorting, paging, empty state, htmx reload built-in) |
| Form field | `<bee-field asp-for="Code" />` — label, input, help, validation, required marker |
| Form layout | `<form-section title="General">` (2 columns desktop, 1 mobile) + `<form-actions>` |
| Status | `<status-badge status="@Model.Header.Status" />` |
| Record link | `<record-link type="Supplier" id="@row.Id" text="@row.Code" />` |
| Tabs on details | `<detail-tabs>` with standard tab names: General · {feature-specific} · Documents · History · Approvals |
| Audit | `<audit-footer model="@Model.Audit" />` |
| Confirm | `<confirm-button>` for every destructive/irreversible action |

Example `Index.cshtml`:
```cshtml
@model SupplierIndexViewModel
<page-header title="Suppliers">
    <page-action asp-action="Create" primary="true" policy="MasterData.EditSuppliers">New supplier</page-action>
    <page-action asp-action="Export" asp-all-route-data="@Model.Query.ToRouteValues()">Export</page-action>
</page-header>
<partial name="_Filters" model="Model.Query" />
<div id="grid"><partial name="_Grid" model="Model" /></div>
```

---

## 6. Navigation — "easy access from one to another"

1. **Sidebar:** each module has a `{Module}Menu.cs` that registers its features (title, icon, area/controller, policy). Users only see what they're allowed to open. No hard-coded links in `_Layout`.
2. **Breadcrumbs** are generated automatically from Area → Feature → Record code. Never hand-written.
3. **Every code is a link.** Anywhere a record's code appears (grid, details, another module's page), it renders with `<record-link>`, which opens that record's Details page.
4. **Related records:** each Details page has a **Related** panel (e.g. Ingredient → Samples using it, Orders referencing it). Cross-module links come from the other module's `.Contracts` (`ISamplesApi.GetSamplesUsingIngredientAsync`) — never by building another module's URL by hand.
5. **Back keeps context:** list filters/page/sort live in the query string, so Back and "Return to list" restore the exact list the user came from.
6. **Predictable URLs:** `/{Module}/{Feature}/{Action}/{id}` — e.g. `/MasterData/Suppliers/Details/42`. Shareable by email/Teams.
7. **Global search** in the top bar: each feature registers an `ISearchProvider` (code + name) so any record is one search away.
8. **After an action, land where the user expects:** Create/Edit/workflow → Details of that record with a toast; Delete → list.

---

## 7. Delivery stages

### Should we design views first with dummy data, or build everything at once?

**Recommendation: clickable prototype first, then make it functional — but the prototype is built with the *real* controllers, view models and views, backed by a fake service.** Not throwaway HTML, not static mock-ups.

Why:
- Users judge forms and tables much better by clicking through them than from a document, and changes are cheap before the database exists.
- Because the prototype uses the real `I{Entity}Service` interface, going functional means **swapping one DI registration** — views and controllers are kept, not rewritten.
- It matches the kickoff rule "freeze interfaces early, fake the rest".

Exception: simple lookup/master-data features that match the agreed patterns exactly (e.g. Units of Measure) can be built functional in one go — there's nothing to design.

### Stage 0 — UI kit (once, before any feature)
Build and approve all shared components on a **UI Kit page** (`/Dev/UiKit`, Development only): header, filters, grid, every field type, form sections, badges, tabs, related panel, toasts, confirm modal, empty states. **This is what guarantees every screen looks the same.**

### Stage A — Prototype (per feature)
- Real: controller, view models, views, menu entry, navigation, permissions placeholders.
- Fake: `Fake{Entity}Service` with realistic in-memory sample data (10–30 rows), honouring filters and paging.
- Switched by config: `Modules:{Module}:UseFakeData = true` (allowed in Local/Dev only; app refuses to start with it on in Staging/Live).
- **Exit:** key users click through on Dev and sign off fields, columns, filters, tabs, actions and navigation. Record changes in the feature spec.

### Stage B — Functional (per feature)
- Entity, EF configuration, migration, real `{Entity}Service`, validators, tests.
- Switch registration from fake to real; views/controllers change only if the design changed.
- Fake service stays for demos/tests only, or is deleted once the real one is stable.
- **Exit:** PR checklist + feature works on Dev against real DB, then UAT on Staging.

---

## 8. Feature definition of done

- [ ] All files from §2, named exactly as specified
- [ ] Controller actions from §3 only; thin
- [ ] Views use shared components only (§5); no inline styles, no custom CSS in feature views
- [ ] Sidebar entry, breadcrumbs, record links, related panel, global search (§6)
- [ ] Permissions enforced on controller and reflected in view (`Permissions` flags)
- [ ] Stage A signed off by key user (name + date in PR)
- [ ] Stage B: migration, validation, `Result` errors, logging, audit, tests
- [ ] Architecture tests green
