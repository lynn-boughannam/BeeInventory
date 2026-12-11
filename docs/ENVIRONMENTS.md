# Environments & Databases — BeeSample

## Executive summary

**Answer: not 1 database, and 2 is the minimum. Recommended: 3 shared databases + a local one per developer.**

| Environment | Database | Who uses it | Purpose |
|---|---|---|---|
| **Local** | `BeeSample_Local` on each dev's machine (SQL Server Developer/Express or LocalDB) | Each developer | Build and break things freely; run your own migrations |
| **Dev / Integration** | `BeeSample_Dev` (shared) | Dev team, CI | See all modules working together; published manually by the release manager from tagged releases |
| **Staging (UAT)** | `BeeSample_Staging` | Key users, QA, tech lead | User acceptance testing; dress rehearsal for every live release |
| **Live** | `BeeSample` | Business | Production system of record |

**Why not one database:** a single shared DB means developers' half-finished migrations and test data hit real users. For a sample library with stock, custody and compliance data, that's unacceptable.

**Why not only Staging + Live:** if developers share Staging, it is always broken/mid-change, so users can't do reliable UAT. If you must start with 2, use **Dev + Live** for now and add Staging before the first real users go live — but budget for 3.

---

## 1. Rules per environment

| | Local | Dev | Staging | Live |
|---|---|---|---|---|
| Data | Seed/fake data | Seed/fake data | Copy of live, **sensitive data masked** | Real |
| Who deploys | Developer | Release manager (manual) | Release manager, on tech-lead approval | Release manager, on approval + change window |
| Schema changes | `dotnet ef database update` | Idempotent script from the release package | Same script as Live | Same script, reviewed, after DB backup |
| AI tool access | Yes (fake data only) | No | No | No |
| Developer DB rights | Owner | Read/write | Read-only | None (break-glass only) |
| Backups | Not needed | Daily | Daily | Full + log backups per backup policy; restore tested |
| Banner in UI | DEV | DEV | STAGING | none |

## 2. Promotion flow

```
Local ──PR──► main ──tag──► release package ──manual──► Dev ──approve──► Staging ──UAT sign-off──► Live
```

Step-by-step publish checklist: [DEVELOPMENT_WORKFLOW.md §5](DEVELOPMENT_WORKFLOW.md).

- **Same build artifact and same migration script** go to Staging and then Live. Never rebuild for Live.
- Staging is refreshed from Live (with masking) before major releases, so UAT runs on realistic data.
- A release that fails on Staging never reaches Live.

## 3. Database setup checklist (for you / DBA)

- [ ] SQL Server version decided (2022 recommended; match Live and Staging versions)
- [ ] Databases created: `BeeSample_Dev`, `BeeSample_Staging`, `BeeSample` (Live) — Live and Staging ideally on **different servers/instances**
- [ ] Logins per environment (never shared across environments):
  - `beesample_app_<env>` — app login: read/write data, **no** DDL
  - `beesample_deploy_<env>` — used only by the release manager to run migration scripts
- [ ] Collation agreed and identical across environments
- [ ] Recovery model: FULL on Live, SIMPLE on Dev
- [ ] Backup jobs on Live and Staging; restore test scheduled
- [ ] Masking script for Live → Staging refresh
- [ ] Connection strings stored in server environment variables / secret store, not in config files

## 4. IIS / app servers

| Environment | App host |
|---|---|
| Dev | Shared dev IIS server (site `beesample-dev`) |
| Staging | IIS site `beesample-staging` (can share a server with Dev, never with Live) |
| Live | Dedicated IIS site/server `beesample` |

Each site sets `ASPNETCORE_ENVIRONMENT` = `Development` / `Staging` / `Production`, which drives `appsettings.{Environment}.json`, the UI banner and error detail level.
