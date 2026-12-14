# Kickoff Roadmap — BeeSample (technology first)

## Executive summary

Lock the technology foundation first, before any business module work. The sequence is:
**decide → document → set up → scaffold → build one reference slice → open to the team.**
Each step ends in something reviewable.

---

## Step 0 — Decisions (this week)
- [x] Approve: ASP.NET Core MVC on **.NET 10 LTS** (not .NET Framework, not Node.js)
- [x] Approve: modular monolith, one DB with a schema per module
- [x] Auth: **Entra ID single sign-on** (company accounts)
- [x] Repo + CI: GitHub + GitHub Actions (build/test); manual IIS publish
- [x] Approve environments: Local / Dev / Staging / Live
- [ ] Approve AI tools + data rules with IT/security

## Step 1 — Documents (this folder)
- [ ] `AI_GUIDELINES.md` — review with team, adjust, approve
- [ ] `docs/ARCHITECTURE.md` — review, close open decisions
- [x] `docs/LOOK_AND_FEEL.md` — BeeSample look chosen (from the old app); logo SVG still to come
- [ ] `docs/ENVIRONMENTS.md` — agree with DBA/infra

## Step 2 — Tooling & infrastructure
- [ ] Every dev: Visual Studio 2026 (or latest VS 2022 17.x that supports .NET 10) + .NET 10 SDK + SQL Server Developer/LocalDB
- [ ] Repository created, branch protection on `main` (PR + 1 review + green build)
- [ ] GitHub Actions workflow (build + test + pending-migration check)
- [ ] Name the release manager + backup; create deploy SQL logins
- [ ] Dev DB + Dev IIS site (Staging can follow before UAT)
- [ ] Entra ID app registrations (Dev / Staging / Live), app roles, BeeSample security groups — IT task, needs approval

## Step 3 — Solution skeleton (tech lead, ~2–3 days)
- [x] `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`
- [x] Projects: `Web`, `SharedKernel`, `MasterData` + `MasterData.Contracts`, `Ingredients` + `Ingredients.Contracts`, test projects
- [x] SharedKernel: `Entity` base, `Result<T>`, `IAuditable` + interceptor, `ICurrentUser`, `IClock`
- [x] Web: `Program.cs` with auth, global filters, error handling, Serilog, health checks
- [x] Layout + shared components from LOOK_AND_FEEL (header, sidebar, badge, grid, toasts)
- [x] Architecture tests enforcing module rules
- [x] `CLAUDE.md` pointing to `AI_GUIDELINES.md`

## Step 3b — UI Kit (~2–3 days)
- [x] Static UI Kit and theme ready: `docs/design/ui-kit/` (BeeSample look on Bootstrap 5.3)
- [x] Port it to Razor tag helpers and partials on `/Dev/UiKit`
- [ ] Review with key users → approved look and feel

## Step 4 — Reference vertical slice (~2 days)
- [ ] Built per [FEATURE_STANDARD.md](FEATURE_STANDARD.md): Stage A prototype first, then Stage B functional
- [ ] **Ingredients:** list (paged/filtered), create, edit, detail — fully wired Controller → Service → EF Core → SQL
- [ ] Validation, Result errors, logging, audit, rowversion, migration, tests — every pattern demonstrated once
- [ ] First manual publish to Dev using the DEVELOPMENT_WORKFLOW checklist

## Step 5 — Open to the team
- [ ] Walkthrough session: guidelines + reference slice
- [ ] Prompt library seeded in `docs/prompts/` (CRUD slice, validator, tests, review)
- [ ] Then: module list, owners, one-page module specs + contracts (Phase 1 of the kickoff framework)
- [ ] Each module: Stage A prototypes for all its screens → user sign-off → Stage B functional, slice by slice
