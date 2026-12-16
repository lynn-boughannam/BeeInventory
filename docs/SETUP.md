# Developer setup

How to get BeeSample building, running and tested on a Windows machine. Read this once when you
join; for day-to-day rules see [DEVELOPMENT_WORKFLOW.md](DEVELOPMENT_WORKFLOW.md), and for the
Dev/Staging/Live environments see [ENVIRONMENTS.md](ENVIRONMENTS.md).

## 1. Install the prerequisites

| What | Version | How |
|---|---|---|
| .NET SDK | 10.0.405 or a later 10.0.4xx (pinned in `global.json`) | `winget install Microsoft.DotNet.SDK.10` |
| SQL Server Express LocalDB | 2019 or later | `winget install Microsoft.SQLServer.2019.LocalDB` (or the Visual Studio "Data storage" workload) |
| Git | any recent | `winget install Git.Git` |
| VS Code | any recent | Open the repo and accept the recommended extensions (`.vscode/extensions.json`) |

The installers ask for admin rights through a Windows (UAC) prompt. If winget fails with exit
code 1602, the prompt was dismissed or timed out; run it again and answer the prompt.

## 2. Restore tools and client libraries

From the repo root:

```powershell
dotnet tool restore                                   # dotnet-ef and LibMan, from dotnet-tools.json
cd src/Beesline.BeeSample.Web
dotnet libman restore                                 # htmx, Bootstrap, jQuery into wwwroot/lib (not committed)
cd ../..
dotnet build
```

The build treats warnings as errors and checks code style, so a clean build means 0 warnings.

## 3. Create your local database

Each developer has their own LocalDB database. Never point your machine at the shared Dev,
Staging or Live databases.

```powershell
sqllocaldb create MSSQLLocalDB -s                     # skip if it already exists
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "CREATE DATABASE BeeSample_Local"
```

(No `sqlcmd`? Create the database from VS Code's SQL Server extension instead.)

Then store the connection string in User Secrets. It lives outside the repo, in your Windows
profile, and is never committed:

```powershell
cd src/Beesline.BeeSample.Web
dotnet user-secrets set "ConnectionStrings:BeeSample" "Server=(localdb)\MSSQLLocalDB;Database=BeeSample_Local;Trusted_Connection=True;TrustServerCertificate=True"
```

The integration tests read the same secret, and refuse to run against anything other than LocalDB
or a SQL Server on `localhost`.

Then create the tables. Each module has its own migrations; run master data first, and run the
commands again whenever you pull someone else's migration:

```powershell
dotnet ef database update --context MasterDataDbContext --project src/Modules/MasterData/Beesline.BeeSample.MasterData --startup-project src/Beesline.BeeSample.Web
dotnet ef database update --context IngredientsDbContext --project src/Modules/Ingredients/Beesline.BeeSample.Ingredients --startup-project src/Beesline.BeeSample.Web
```

To have something to look at, open http://localhost:5180/Dev/SampleData once the app runs and click
**Add sample data**. It fills empty tables in your local database with invented data, and skips any
module that already has data.

To click through the Ingredient List without a database, set `Modules:Ingredients:UseFakeData` to `true`
in `appsettings.Development.json`. The app then serves the prototype's invented ingredients from memory.

## 4. Run the app

```powershell
dotnet run --project src/Beesline.BeeSample.Web
```

It starts on http://localhost:5180 and https://localhost:7180 in the Development environment.

- http://localhost:5180/health shows whether the app can reach your database.
- http://localhost:5180/Dev/UiKit shows every shared UI component. It is a developer page, so it
  only exists in Development.
- Until Entra sign-in is set up (step 6), the other pages send you to `/Dev/SignIn`, where you sign in
  as an invented test user (an Admin or a Formulator) to try each role. This only works on your own
  machine in Development.

If the browser warns about the HTTPS certificate, trust the .NET development certificate once:

```powershell
dotnet dev-certs https --trust
```

## 5. Run the tests

```powershell
dotnet test
dotnet format --verify-no-changes                     # the same style check CI runs
```

The integration tests create and drop temporary databases on your LocalDB, so LocalDB must be
running and the User Secret from step 3 must be set.

## 6. Entra ID sign-in (optional locally)

To sign in for real on your machine, ask for the BeeSample app registration's IDs and add them
to User Secrets:

```powershell
cd src/Beesline.BeeSample.Web
dotnet user-secrets set "AzureAd:TenantId" "<tenant id>"
dotnet user-secrets set "AzureAd:ClientId" "<client id>"
```

The app registration must list `https://localhost:7180/signin-oidc` as a Web redirect URI. Use the
https address once sign-in is configured.

Outside Development the app refuses to start without these IDs.

## Troubleshooting

**LocalDB will not start** ("the operating system returned error 1450", or `sqllocaldb start`
fails, often on newer laptops with NVMe drives). Some NVMe drives report a sector size SQL Server
does not support. In an **admin** PowerShell window, run:

```powershell
New-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\stornvme\Parameters\Device" `
  -Name "ForcedPhysicalSectorSizeInBytes" -PropertyType MultiString -Value "* 4095" -Force
```

Then restart Windows. If you get "access denied", the window is not running as administrator.

**`ConnectionStrings:BeeSample is not set`** when running tests: you skipped the User Secret in
step 3, or ran `dotnet user-secrets` outside `src/Beesline.BeeSample.Web`.

**Pages have no styling**: the client libraries are missing. Run `dotnet libman restore` in
`src/Beesline.BeeSample.Web`.

**Restore fails with NU1004 (lock file out of date)**: someone changed a package without updating
`packages.lock.json`. Run `dotnet restore --force-evaluate` and commit the updated lock files.

## Continuous integration

`.github/workflows/ci.yml` runs on every pull request and push to `main`: locked restore, build,
format check, all tests against a throwaway SQL Server container, the missing-migration check and
a vulnerable-package scan. A pull request cannot merge until it passes.
