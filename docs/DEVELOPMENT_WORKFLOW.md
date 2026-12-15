# Development Workflow — Git, Database Changes & Publishing

## Executive summary

- **Code** lives on **GitHub**. Everyone works on short-lived branches and merges to `main` through Pull Requests. GitHub Actions **builds and tests** every PR (no automatic deployment).
- **Database changes are code.** Nobody changes a shared database by hand. Every table/column change is an **EF Core migration** committed with the feature. Each developer runs their own **local** database.
- **Two developers changing the DB at the same time** is normal and safe: migrations live in Git, and the second person to merge regenerates their migration on top of the first (§3).
- **Publishing to IIS is manual**, done only by the **release manager**, only from a **tagged release on `main`**, following the checklist in §5. Same package and same SQL script go to Dev → Staging → Live.

---

## 1. Roles

| Role | Who | Does |
|---|---|---|
| Developer | Everyone | Branch, code, migration, tests, PR |
| Reviewer | Module owner / tech lead | Reviews architecture + logic, approves PR |
| Release manager | Tech lead (+ 1 named backup) | Tags releases, publishes to IIS, runs DB scripts |
| DBA / infra | IT | Backups, logins, servers; approves Live DB changes |

Only the release manager has the deploy SQL login and write access to the IIS folders.

---

## 2. Git workflow (GitHub)

```
main  ──●────────●────────●──────────●── (always buildable, protected)
         \      /  \     /           ↑
          ●──●─●    ●──●●            tag v1.3.0 → publish
     feature/ingredients-create   feature/samples-serial-number
```

**Rules**
- `main` is protected: no direct pushes; PR + 1 approval + green build required.
- Branch names: `feature/<module>-<short-name>`, `fix/<module>-<short-name>`.
- Branches live **1–2 days**. Start each day with `git pull` on main and rebase/merge main into your branch.
- **Squash merge** PRs → one clean commit per feature on `main`.
- After merge, delete the branch.

**GitHub Actions on every PR** (no deployment):
1. Restore, build (warnings = errors), format check
2. Unit + architecture tests
3. `dotnet ef migrations has-pending-model-changes` for every module → fails if someone changed an entity but forgot the migration
4. Vulnerable package check

---

## 3. Database changes when two people work at the same time

### The setup that makes it safe
- **Each developer has their own local database** (`BeeSample_Local`). You can break it freely; nobody else sees it.
- **Every schema change is an EF Core migration** in the module that owns the table, committed in the same PR as the code.
- **Each module has its own DbContext, migrations folder and migrations history table.** So two developers in **different modules never conflict**.

### Scenario: Dev A and Dev B both change the database

**Case 1 — different modules** (A adds `ingredients.Ingredients.EcNumber`, B adds `samples.Samples.SerialNumber`)
Nothing special. Each PR has its own migration in its own module folder. Both merge cleanly. On the next publish, the script contains both.

**Case 2 — same module** (A and B both add migrations in Samples)
Git will show a conflict in `SamplesDbContextModelSnapshot.cs` for whoever merges **second**. Fix:

```bash
# Dev B, on their branch, after A's PR is merged
dotnet ef database update <LastMigrationBeforeMine> --context SamplesDbContext   # roll back local DB
dotnet ef migrations remove --context SamplesDbContext                           # delete my migration
git pull origin main   # or rebase on main — take main's snapshot when resolving the conflict
dotnet ef migrations add AddSampleSerialNumber --context SamplesDbContext          # regenerate on top of A's
dotnet ef database update --context SamplesDbContext
```

Then build, test, push. Two minutes of work, no data risk.

### Rules that keep this painless
- **One migration per PR**, created **at the end** of the feature (while developing, remove/re-add freely on your local DB).
- **Never edit or delete a migration that is already on `main`.** Fix forward with a new migration.
- **First merged wins**; the second regenerates. Don't hand-merge migration files.
- Pulled someone else's migration? Run `dotnet ef database update` to bring your local DB up to date.
- **No breaking changes in one step** (expand → migrate → contract):
  - Rename column: add new column → copy data → switch code → drop old column in a **later** release.
  - Never drop/rename a column in the same release that stops using it.
  This keeps the previous app version working against the new schema, which makes rollback possible.
- Reference/seed data (statuses, default UOMs) goes in migrations (`HasData`) or a versioned seed script — never typed into a database manually.

---

## 4. Shared databases (Dev / Staging / Live)

- **Nobody edits** Dev, Staging or Live schemas directly — not even "just one column". The only way in is the migration script during a publish.
- Developers have **read-only** access to Staging and none to Live.
- If an emergency change is ever made by hand, it must be turned into a migration the same day (otherwise the next script fails or undoes it).

---

## 5. Manual publish to IIS (release manager)

### Prepare (once per release)
1. Ensure `main` is green; agree what's in the release.
2. Tag it: `git tag v1.3.0 && git push origin v1.3.0` → create a GitHub Release with short notes.
3. Build the package from a **clean checkout of the tag** (never your working copy). The script does it for you:
   ```powershell
   ./tools/New-ReleasePackage.ps1 -Tag v1.3.0 -VerifySql
   ```
   It refuses a tag that isn't on `main`. `-VerifySql` also runs the SQL scripts twice on a throwaway LocalDB
   database on your machine, to prove they apply and are idempotent. It never connects to a shared database.
   To try the script without a release, use a local tag and `-Rehearsal` (the package is marked "never publish").

   What it does, for reference:
   - `dotnet publish src/Beesline.BeeSample.Web -c Release -p:Version=1.3.0 -o out/v1.3.0/app` (the footer shows the version)
   - one idempotent SQL script per module, **master data modules first**, into `out/v1.3.0/sql/`:
     `01_masterdata.sql`, `02_ingredients.sql`, then each new module in turn (added to the script's module list
     and to `EF_CONTEXTS` in `ci.yml` together)
   - `out/v1.3.0/RELEASE.txt` with the commit, the script order and what not to overwrite on the server
   - `out/BeeSample-v1.3.0.zip`
4. (Later, GitHub Actions can produce this package automatically on tag; the deploy itself stays manual.)
5. Attach the zip to the GitHub Release. **This exact package** goes to every environment.

### Publish (per environment: Dev → Staging → Live)
1. **Live/Staging:** announce downtime window.
2. **Back up the database** (Live: confirm with DBA).
3. Back up the current site folder (`beesample` → `beesample_backup_v1.2.0`).
4. Drop `app_offline.htm` into the site folder (stops the app cleanly, shows maintenance page).
5. Run the SQL scripts from `sql/` **in order** with the deploy login (`beesample_deploy_<env>`). Stop on any error. With `sqlcmd`, pass `-I -b`.
6. Copy the files from `app/` over the site. **Do not overwrite** environment config (`appsettings.{Environment}.json`, web.config environment variables, connection strings).
7. Remove `app_offline.htm`.
8. Smoke test: `/health` is healthy, log in, open 2–3 key screens, check the version number in the footer.
9. Record it in the release log (version, environment, date, who, result).

### Rollback
- **App only broken:** restore the previous site folder (schema is backward compatible thanks to expand/contract).
- **Data/schema problem:** stop the app, restore the DB backup taken in step 2, restore the previous folder. Decide with the DBA.

---

## 6. Do's and Don'ts

### Do
- ✅ Work on a branch; merge only through a reviewed PR
- ✅ Pull `main` every morning; keep branches 1–2 days
- ✅ Use your own local database
- ✅ Make every schema change an EF Core migration in the owning module, in the same PR as the code
- ✅ Regenerate your migration if someone else's merged first
- ✅ Use expand → contract for renames/removals
- ✅ Publish only tagged releases from `main`, same package to every environment
- ✅ Back up the DB and site before every Staging/Live publish
- ✅ Keep secrets and connection strings on the server, never in Git

### Don't
- ❌ Push directly to `main`
- ❌ Change any shared database by hand (Dev, Staging, Live)
- ❌ Edit or delete a migration that is already on `main`
- ❌ Hand-merge migration or snapshot files
- ❌ Drop or rename a column in the same release that stops using it
- ❌ Publish from your own machine's working copy or an untagged commit
- ❌ Rebuild separately for Live ("it's the same code") — use the tested package
- ❌ Overwrite server config files when copying a new release
- ❌ Skip the backup "because it's a small change"
