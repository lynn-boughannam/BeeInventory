# AI Working Agreement — BeeSample

> **Every AI session starts by loading this file.** Paste it, attach it, or point your tool at it
> (Claude Code reads `CLAUDE.md`, which points here). If the AI's output contradicts this file,
> this file wins. Change this file through a PR, never in a chat.

Related: [Feature Standard](docs/FEATURE_STANDARD.md) · [Architecture](docs/ARCHITECTURE.md) · [Look & Feel](docs/LOOK_AND_FEEL.md) · [Environments](docs/ENVIRONMENTS.md)

> **Asked to build a feature, screen or module?** Follow [docs/FEATURE_STANDARD.md](docs/FEATURE_STANDARD.md) exactly:
> same files, same controller actions, same view models, shared UI components only, standard navigation.
> Use the prompt in [docs/prompts/new-feature.md](docs/prompts/new-feature.md) (Claude Code: `/new-feature`).

---

## 1. Ground rules

1. **The human owns the code.** You may generate it, but you merge only what you have read, understood and can debug without AI.
2. **Follow the reference slice.** Before writing a new feature, open the reference implementation (`Modules/Ingredients` — Ingredient CRUD) and copy its shape. Tell the AI: *"Follow the pattern in Modules/Ingredients exactly."*
3. **Small units of work.** One vertical slice per prompt/PR (e.g. "Create ingredient", not "Ingredients module"). A PR should be reviewable in under 20 minutes.
4. **No invented APIs.** If the AI uses a method, package or setting you have not seen before, verify it exists (it must compile and you must find it in official docs) before keeping it.
5. **No new packages without approval.** Adding a NuGet or client library needs tech-lead approval in the PR. The approved list is in `Directory.Packages.props`.
6. **Stay in your module.** Only edit files in the module you own, plus its `.Contracts` project if the contract change was agreed. Changes to `SharedKernel`, `Web` host or another module go through the owner.

## 2. Data and security rules (non-negotiable)

- **Never paste into an AI tool:** connection strings, passwords, API keys, tokens, production data, customer/supplier personal data, real ingredient dossiers or costs. Use fake sample data.
- Secrets live in **User Secrets** (dev) and **server environment variables / secret store** (staging, live). Never in `appsettings.json`, code, or git.
- AI tools are not connected to staging or live databases. Ever.
- Use only the company-approved AI tools and accounts.

## 3. Solution layout (where things go)

```
BeeSample/
├─ src/
│  ├─ Beesline.BeeSample.Web/                  ← MVC host: startup, layout, auth, shared UI
│  │  └─ Areas/<Module>/                 ← controllers + views + view models per module
│  ├─ Beesline.BeeSample.SharedKernel/         ← base entity, Result, audit, common abstractions
│  └─ Modules/
│     └─ <Module>/
│        ├─ Beesline.BeeSample.<Module>.Contracts/   ← PUBLIC: interfaces + DTOs other modules use
│        └─ Beesline.BeeSample.<Module>/             ← INTERNAL: Domain, Application, Infrastructure (layout in FEATURE_STANDARD §2)
└─ tests/
   ├─ Beesline.BeeSample.<Module>.Tests/
   └─ Beesline.BeeSample.ArchitectureTests/
```

Inside a module project:

```
Domain/           Entities, value objects, enums, domain rules. No EF, no MVC.
Application/      Services (use cases), commands/queries, validators, mapping.
Infrastructure/   DbContext, EF configurations, repositories, external integrations.
{Module}Module.cs       AddIngredientsModule(this IServiceCollection, IConfiguration)
```

## 4. Layering rules

```
Controller (Web/Areas)  →  Application service  →  Domain + Repository/DbContext  →  SQL Server
```

| Layer | Allowed to | Not allowed to |
|---|---|---|
| Controller | Bind/validate view model, call **one** application service, choose view/redirect | Business logic, EF/DbContext, SQL, calling another module's internals |
| Application service | Orchestrate a use case, validate, call domain + repository, return `Result<T>` | Return entities to the controller, reference `HttpContext`/MVC |
| Domain | Business rules and invariants (e.g. container weights must add up to the quantity received) | Reference EF Core, MVC, logging, config |
| Infrastructure | EF Core, SQL, files, email, external APIs | Business rules |

**Cross-module calls** go only through the other module's `.Contracts` interface (registered in DI). Never reference another module's internal project, entities or DbContext.

**Database references between modules:**
- **Core master data** (`ingredients.Ingredients`, `masterdata.UnitsOfMeasure`, `masterdata.Suppliers` — full list in ARCHITECTURE §5): you may add a foreign key and join to it, **read-only**, through a `*Ref` class mapped with `ExcludeFromMigrations()`. Never write to it.
- **Any other module's tables:** no foreign key, no join. Store the ID and validate/read through that module's `.Contracts` interface.

## 5. Naming conventions

| Thing | Convention | Example |
|---|---|---|
| Namespace | `Beesline.BeeSample.<Module>.<Folder>` | `Beesline.BeeSample.Ingredients.Application` |
| Entity | Singular noun | `Sample`, `SampleContainer` |
| Service interface / impl | `I<Name>Service` / `<Name>Service` | `IIngredientService` |
| Contract (cross-module) | `I<Module>Api` | `IIngredientsApi` |
| DTO | `<Name>Dto` | `IngredientDto` |
| Command / query input | `<Verb><Entity>Command` / `<Entity>ListQuery` (lists) | `CreateIngredientCommand`, `IngredientListQuery` |
| View model | `<Noun><Page>ViewModel` | `IngredientEditViewModel` |
| Validator | `<Input>Validator` | `CreateIngredientCommandValidator` |
| Async methods | Suffix `Async`, take `CancellationToken` | `CreateAsync(cmd, ct)` |
| DB schema | Module name, lowercase | `ingredients`, `samples` |
| DB table | Plural PascalCase | `ingredients.Ingredients` |
| Private fields | `_camelCase` | `_ingredientService` |

## 6. Coding standards

- **.NET 10, C# latest, `Nullable` enabled, warnings as errors.** Do not suppress warnings to make AI code compile — fix it.
- **Async all the way** for I/O. Never `.Result` or `.Wait()`.
- **Dependency injection via constructor** (primary constructors are fine). No `new` for services, no service locator.
- **No static state** except constants.
- **Money, quantities, percentages: `decimal`.** Never `double`/`float`. Round only at defined points, using the shared rounding helper.
- **Dates:** store `DateTime` in UTC (`datetime2`); convert to local only in views.
- **No magic strings** for roles, statuses, policies — use constants/enums in the module.
- **Keep methods short** (~30 lines). If the AI produces a 150-line method, ask it to split it.

## 7. Patterns to use

### Validation
- **View models:** DataAnnotations for simple UI rules (required, length) → client-side validation for free.
- **Commands:** FluentValidation validator per command for business validation. Services validate before acting.
- **Domain invariants:** enforced inside the entity (constructor/methods), not only in validators.

### Errors
- **Expected failures** (validation, not found, conflict, not allowed) → return `Result` / `Result<T>` from SharedKernel. Controllers turn them into `ModelState` errors or a friendly message.
- **Unexpected failures** → let them throw. Global exception handler logs them and shows the error page with a correlation ID. Never `catch (Exception) { }`.
- Never show stack traces or SQL errors to users.

### Logging
- Use `ILogger<T>` with **structured** messages: `_logger.LogInformation("Ingredient {IngredientCode} created by {User}", code, user);` — never string interpolation in log calls.
- Log business events at Information, handled failures at Warning, exceptions at Error.
- Never log secrets, passwords, tokens, or full ingredient dossier or cost data.

### Mapping
- **Manual, explicit mapping** (extension methods like `ingredient.ToDto()`, `vm.ToCommand()`). No AutoMapper. Easier to read, debug and review AI output.

### Data access
- EF Core with one `DbContext` per module, own schema.
- Reads: `AsNoTracking()`, project to DTOs with `Select`, always page lists.
- Writes: load → change via entity methods → `SaveChangesAsync`.
- Concurrency: every editable aggregate has a `rowversion` column.
- Raw SQL / Dapper only for reports, inside Infrastructure, parameterized only.
- **Schema changes only through EF Core migrations** in the owning module. Never edit the database by hand.
- Foreign keys to core master data use `OnDelete(DeleteBehavior.Restrict)`; master data is deactivated, never deleted.

### Audit
- Every entity inherits audit fields (`CreatedAtUtc`, `CreatedBy`, `ModifiedAtUtc`, `ModifiedBy`), filled automatically by the SharedKernel interceptor — don't set them manually.

### Security
- Every controller has `[Authorize]` (it's the global default) and a policy for privileged actions: `[Authorize(Policy = Policies.Samples.Manage)]`.
- Every POST form has anti-forgery (on globally). Never disable it.
- Bind to view models, never directly to entities (prevents over-posting).

## 8. Testing

- Every application service gets unit tests (xUnit). Every domain rule gets a test.
- Name tests `Method_Scenario_ExpectedResult`.
- Repository/query tests run against a real SQL Server test database, not EF in-memory.
- Architecture tests (NetArchTest) enforce the layering and module-boundary rules above — if they fail, the PR fails.
- Ask the AI for tests in the **same** PR as the feature.

## 9. Git and PR workflow

> Full team workflow — parallel database changes, migration conflicts, manual IIS publishing, do's and don'ts: [docs/DEVELOPMENT_WORKFLOW.md](docs/DEVELOPMENT_WORKFLOW.md).

- Branch from `main`: `feature/<module>-<short-name>`, `fix/<module>-<short-name>`.
- Branches live **1–2 days max**. Merge small and often.
- Commit messages: imperative, short: `Ingredients: add create ingredient flow`.
- A PR must: build, pass all tests, include tests, and fill in the PR checklist.
- AI first-pass review is run before requesting human review; the human reviewer checks **architecture and business logic**, not formatting.

### PR checklist (copy into every PR)
- [ ] Follows the reference slice pattern
- [ ] Only touches my module (or approved contract change)
- [ ] No business logic in controllers or views
- [ ] No secrets, no real data
- [ ] `decimal` for money/qty/%; UTC dates
- [ ] Validation + `Result` errors + logging in place
- [ ] Migration included if schema changed
- [ ] Tests added and passing
- [ ] I can explain every line of this PR

## 10. Prompting tips

- New feature/screen/module → use [docs/prompts/new-feature.md](docs/prompts/new-feature.md) (or `/new-feature` in Claude Code). Do not write free-form feature prompts.
- Always make the AI **list the files first** and check the list against FEATURE_STANDARD §2 before it generates code.
- New screens start as a **Stage A prototype** (real views, fake data) and become functional only after the design is accepted — see FEATURE_STANDARD §7.

Reusable prompts for recurring patterns live in `docs/prompts/`.
