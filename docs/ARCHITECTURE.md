# Architecture & .NET Best Practices — BeeSample

## Executive summary

- **Style:** Modular monolith — one deployable ASP.NET Core MVC application, split into strictly separated modules.
- **Platform:** .NET 10 (LTS, supported until Nov 2028), ASP.NET Core MVC with Razor views, EF Core 10, SQL Server, hosted on IIS.
- **Why not microservices:** one team, one database server, one IIS host. A modular monolith gives the same separation with far less operational cost, and a module can be split out later if ever needed.
- **Why not Clean Architecture with 4 projects per module:** too much ceremony for a 5-person team using AI. We keep the layers as **folders** inside one internal project per module, plus one public `.Contracts` project. Boundaries are enforced by architecture tests, not by project count.

---

## 1. Technology stack

| Concern | Choice | Notes |
|---|---|---|
| Runtime | **.NET 10 LTS** | Upgrade to .NET 12 LTS when released; skip STS versions. |
| Web | **ASP.NET Core MVC** + Razor views, **Areas per module** | Server-rendered; no SPA. |
| Interactivity | **htmx** + small vanilla JS | Partial page updates without a JS framework. jQuery only for unobtrusive validation. |
| CSS | **Bootstrap 5.3** + Bootstrap Icons | See [LOOK_AND_FEEL.md](LOOK_AND_FEEL.md). |
| Data access | **EF Core 10** (SQL Server provider) | Dapper allowed for reports only. |
| Database | **SQL Server** | One database, one schema per module. |
| Auth | **Microsoft Entra ID** (OpenID Connect via `Microsoft.Identity.Web`) | **Decided.** Users sign in with their Beesline Entra ID account (same as PC/email). Roles via Entra app roles assigned to groups. |
| Validation | DataAnnotations (view models) + **FluentValidation** (commands) | |
| Mapping | **Manual** extension methods | No AutoMapper. |
| Mediator | **None** — plain application services | MediatR (now commercial) adds indirection that hurts AI-generated code readability. |
| Logging | `ILogger` + **Serilog** (file + SQL sink / Seq) | Structured logs, correlation ID per request. |
| Background jobs | `IHostedService` for simple; **Hangfire** if we need scheduling/retries/dashboard | Decide when first need appears. |
| Excel/PDF | ClosedXML (Excel); QuestPDF or similar (check license) | |
| Tests | **xUnit**, NSubstitute, Shouldly/FluentAssertions (check license), **NetArchTest** | Integration tests against real SQL Server. |
| Hosting | **IIS** + ASP.NET Core Hosting Bundle, in-process | |
| Source & CI | **GitHub** + GitHub Actions — build + test on every PR | Deployment to IIS is **manual** — see [DEVELOPMENT_WORKFLOW.md](DEVELOPMENT_WORKFLOW.md) |

> ⚠️ License check: several popular .NET libraries moved to commercial licenses in 2025 (AutoMapper, MediatR, FluentAssertions v8+). Confirm every package's license before adding it.

---

## 2. Solution structure

```
BeeSample/
├─ BeeSample.sln (or .slnx)
├─ Directory.Build.props        ← shared: net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, analyzers
├─ Directory.Packages.props     ← Central Package Management: every NuGet version in ONE place
├─ .editorconfig                ← formatting + analyzer severity
├─ global.json                  ← pins the .NET SDK version
├─ CLAUDE.md / AI_GUIDELINES.md
├─ docs/
├─ src/
│  ├─ Beesline.BeeSample.Web/                 MVC host
│  │  ├─ Program.cs                      composition root: registers every module
│  │  ├─ Areas/<Module>/Controllers|Views|Models
│  │  ├─ Views/Shared/                   _Layout, partials, components
│  │  ├─ Infrastructure/                 auth, error handling, current-user, tag helpers
│  │  └─ wwwroot/
│  ├─ Beesline.BeeSample.SharedKernel/         Entity base, Result<T>, IAuditable, ICurrentUser, Clock, rounding
│  └─ Modules/
│     ├─ Ingredients/
│     │  ├─ Beesline.BeeSample.Ingredients.Contracts/   IIngredientsApi, IngredientDto       (public)
│     │  └─ Beesline.BeeSample.Ingredients/             Domain/ Application/ Infrastructure/  (internal)
│     └─ <NextModule>/ ...
└─ tests/
   ├─ Beesline.BeeSample.Ingredients.Tests/
   ├─ Beesline.BeeSample.IntegrationTests/
   └─ Beesline.BeeSample.ArchitectureTests/
```

### Project reference rules

```
Web ──► <Module> (only for {Module}Module registration + Area controllers calling its services)
Web ──► <Module>.Contracts
<Module> ──► SharedKernel, own .Contracts, OTHER modules' .Contracts only
<Module>.Contracts ──► SharedKernel only (DTOs, interfaces — no logic)
SharedKernel ──► nothing in the solution
```

Internal classes in a module are `internal` wherever possible; expose via `InternalsVisibleTo` for its tests only.

---

## 2b. Modules

| Module | Owns | Notes |
|---|---|---|
| **MasterData** | Suppliers, units of measure, functions, physical forms, projects, chemical families, regulatory functions, shelf plan | Core master data. Deactivate, never delete. |
| **Ingredients** | Ingredient (INCI), CAS numbers | Core master data. **Reference slice** for every other feature. |
| **Samples** | Sample Library: samples, deliveries (serial number, batch, expiry), containers, movements, locations, piece requests, reports | A sample has a type: raw material now, packaging later. Quantities use the sample's unit of measure. |
| **Orders** | Sample orders, supplier documents, receipt hand-off to Samples | Later phase; Samples uses a stub `IOrdersApi` until then. |

Business requirements: `docs/requirements/` (Sample Library and Ingredient List).

---

## 3. Inside a module

```
Beesline.BeeSample.Ingredients/
├─ Domain/
│  ├─ Ingredient.cs                 entity with private setters + methods (Rename, Activate, ...)
│  └─ IngredientCasNumber.cs
├─ Application/
│  └─ Ingredients/                  one folder per feature, flat (exact file list: FEATURE_STANDARD §2)
│     ├─ IIngredientService.cs / IngredientService.cs
│     ├─ CreateIngredientCommand.cs + CreateIngredientCommandValidator.cs
│     ├─ IngredientListQuery.cs
│     └─ IngredientMappings.cs
├─ Infrastructure/
│  ├─ IngredientsDbContext.cs       HasDefaultSchema("ingredients")
│  ├─ Configurations/IngredientConfiguration.cs
│  ├─ Migrations/
│  └─ IngredientsApi.cs             implements Contracts.IIngredientsApi
└─ IngredientsModule.cs             public static AddIngredientsModule(...)
```

**Rules**
- Entities protect their own invariants (no public setters for business fields).
- Application services return DTOs / `Result<T>`, never entities.
- Each module registers itself: `builder.Services.AddIngredientsModule(builder.Configuration);` — `Program.cs` stays a list of module registrations.

---

## 4. Module communication

| Need | Mechanism |
|---|---|
| Module A needs data from B (synchronous) | Inject B's `IBApi` from `.Contracts`. |
| Something happened in A that B cares about (e.g. "Sample discarded") | In-process domain event / integration event published through a simple `IEventPublisher` in SharedKernel. Use an **outbox table** if the reaction must be reliable. |
| Display master data (INCI name, UOM, supplier, list names) | Join to core master data through a read-only `*Ref` mapping (see §5). |
| Reporting across business modules | Dedicated read-only reporting queries/views — no joins between business-module schemas inside module code. |

While a contract is agreed but not built, the consumer uses a **stub implementation** of the interface — that's how modules progress in parallel.

---

## 5. Data & database practices

- **One database, schema per module** (`masterdata`, `ingredients`, `samples`, `orders`, ...). Each module owns its tables and is the only one that writes to them.
- **Foreign key rule — FKs to core master data only:**

  | Reference | Foreign key? | How |
  |---|---|---|
  | Module → its own tables | ✅ Yes | Normal EF relationship |
  | Any module → **core master data** | ✅ Yes | Read-only reference mapping (below) |
  | Module → another business module (e.g. Samples → Orders) | ❌ No | Store the ID, validate through the other module's `.Contracts` |

  **Core master data** = shared reference tables that every module depends on. The list is explicit and changed only with tech-lead approval:

  | Table | Owner module |
  |---|---|
  | `ingredients.Ingredients` | Ingredients |
  | `masterdata.UnitsOfMeasure` | MasterData |
  | `masterdata.Suppliers` | MasterData |
  | `masterdata.Functions`, `masterdata.PhysicalForms`, `masterdata.Projects` | MasterData |
  | `masterdata.ChemicalFamilies`, `masterdata.RegulatoryFunctions` | MasterData |

  Conditions:
  1. Core master data tables are **never hard-deleted** — deactivate only (`IsActive`/`IsDeleted`), so FKs never block normal work.
  2. Their primary keys never change, and their structure changes are backward compatible (add columns, don't rename/remove).
  3. The owning modules' migrations **run first** in every deployment.
  4. Consumers may **read and join** master data for display/filtering, but **never write** to it — changes go through the owner's service.

- **How a consumer maps master data (EF Core):** the consuming module defines its own minimal read-only class and maps it to the owner's table, excluded from its migrations:

  ```csharp
  // Beesline.BeeSample.Samples/Infrastructure/References/IngredientRef.cs
  internal sealed class IngredientRef            // read-only: Id, Code, Name, IsActive only
  {
      public int Id { get; private set; }
      public string Code { get; private set; } = "";
      public string Name { get; private set; } = "";
      public bool IsActive { get; private set; }
  }

  // SamplesDbContext.OnModelCreating
  modelBuilder.Entity<IngredientRef>()
      .ToTable("Ingredients", "ingredients", t => t.ExcludeFromMigrations());

  modelBuilder.Entity<SampleIngredient>()
      .HasOne<IngredientRef>().WithMany()
      .HasForeignKey(l => l.IngredientId)
      .OnDelete(DeleteBehavior.Restrict);   // FK created by Samples' migration
  ```

  Never reference the owner module's real entity or DbContext. An architecture test checks that `*Ref` classes are never added or modified (`SaveChanges` on them throws via an interceptor).
- **Migrations:** EF Core migrations per module DbContext, separate migrations history table per schema. Deployment generates an **idempotent SQL script** (`dotnet ef migrations script --idempotent`) that is reviewed and run by the release manager during a manual publish (master data modules first). **Never** `Database.Migrate()` on startup in staging/live.
- **Precision:** configure every decimal explicitly (e.g. `decimal(10,2)` for weights in grams, `decimal(19,4)` for money). No defaults.
- **Concurrency:** `rowversion` on every editable aggregate; show "someone else changed this record" on conflict.
- **History / change control:** use SQL Server **temporal tables** for regulated entities (ingredient regulatory and safety data) — full history of every change for free.
- **Soft delete** (`IsDeleted` + global query filter) for master data; hard delete only for drafts.
- **Performance:** paging on every list, `AsNoTracking` for reads, indexes defined in EF configuration, no N+1 (use `Select` projections).

---

## 6. Web/MVC practices

> The exact file list, controller actions, view models, views and navigation for every feature are defined in [FEATURE_STANDARD.md](FEATURE_STANDARD.md). The rules below are the principles behind it.

- **Areas per module**, route: `/{area}/{controller}/{action}/{id?}`.
- **Thin controllers:** bind → call service → map result to view. Target ~10 lines per action.
- **View models only** in views (never entities or DTOs straight from another module).
- **PRG pattern:** POST → Redirect → GET, with `TempData` success messages.
- Reusable UI via **Tag Helpers, partials and View Components** (status badge, approval panel, audit info, data grid).
- **Global filters:** `[Authorize]` default policy, `AutoValidateAntiforgeryToken`.
- **Error handling:** `UseExceptionHandler("/Error")` + `UseStatusCodePagesWithReExecute`; friendly page shows a correlation ID.
- **Health checks** at `/health` (DB connectivity) for monitoring.

---

## 7. Security

### Sign-in (Microsoft Entra ID)
- Users sign in with their **Beesline Entra ID account** — the same username/password they use for their PC and email. BeeSample stores **no passwords**.
- MFA, conditional access and account disabling are inherited from the tenant: when IT disables a user, they lose BeeSample access automatically.
- **One app registration per environment** (`BeeSample - Dev`, `- Staging`, `- Live`) with its own redirect URL. Local development uses the Dev registration. *(Created by IT — tenant change, needs approval.)*
- **Access control:** app roles (`BeeSample.User`, `Formulator`, `Samples.Keeper`, `Ingredients.Editor`, `BeeSample.Admin`) are defined in the app registration and assigned to **Entra security groups**, not individual users. "Assignment required" is on, so only users in a BeeSample group can sign in.
- Code maps app roles to authorization policies; controllers check policies, never group names or emails.
- Users are identified in the database by their Entra **object ID** (`oid`), with display name/email stored for display. Audit fields store the object ID.
- Client secrets/certificates for the app registrations live on the server (environment variables / secret store), never in Git.

### Other security rules
- **Authorization by policy** (`Samples.Manage`, `Ingredients.Edit`, `Reports.View`), mapped to Entra app roles. Policies are defined per module.
- HTTPS only, HSTS, secure cookies, Content-Security-Policy header.
- Secrets: User Secrets in dev, server environment variables in staging & live (on-premises IIS; no Azure Key Vault). Connection strings use a **least-privilege SQL login** per environment (app login cannot ALTER schema; migrations run with a separate deploy login).
- Audit who did what on every change (interceptor) + temporal history for regulated data.
- Dependency scanning: `dotnet list package --vulnerable` in CI.

---

## 8. Quality gates (CI)

On every push / PR:
1. `dotnet restore` (locked mode) → `dotnet build` (warnings = errors)
2. `dotnet format --verify-no-changes`
3. Unit tests + architecture tests
4. Integration tests (SQL Server container or CI database)
5. Vulnerable package check
6. AI first-pass review → human architecture review → merge

Releases: tag on `main` → release manager builds one package + idempotent SQL scripts → **manual** publish to Dev → Staging → Live, following the checklist in [DEVELOPMENT_WORKFLOW.md §5](DEVELOPMENT_WORKFLOW.md).

---

## 9. Decisions log

| # | Decision | Status |
|---|---|---|
| 1 | ASP.NET Core MVC on .NET 10 LTS (not .NET Framework, not Node.js) | Agreed |
| 2 | Modular monolith, schema per module | Agreed |
| 3 | Sign-in with Microsoft Entra ID (single sign-on, company accounts) | Agreed |
| 4 | GitHub for repo + CI (build/test only) | Agreed |
| 5 | Hangfire for background jobs | Deferred until first need |
| 6 | Environments: Dev / Staging / Live (see ENVIRONMENTS.md) | Agreed |
| 7 | Foreign keys only to core master data (Ingredients, UOM, Suppliers, reference lists); none between business modules | Agreed |
| 8 | Manual publish to IIS by release manager, from tagged releases only | Agreed |
| 9 | Each developer uses a local DB; all schema changes via EF Core migrations | Agreed |
