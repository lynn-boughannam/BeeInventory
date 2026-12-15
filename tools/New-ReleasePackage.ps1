<#
.SYNOPSIS
    Builds the release package for a tagged release: DEVELOPMENT_WORKFLOW.md §5, "Prepare", steps 3 to 5.

.DESCRIPTION
    For the release manager. From a clean checkout of the tag (never the working copy) it:
      1. publishes the web app, with the tag's version number in the footer, to out/<tag>/app
      2. writes one idempotent SQL script per module, master data modules first, to out/<tag>/sql
      3. writes out/<tag>/RELEASE.txt (commit, script order, what not to overwrite on the server)
      4. zips it all to out/BeeSample-<tag>.zip, to attach to the GitHub Release.
    The same package then goes to Dev, Staging and Live. This script never connects to a shared database.

.PARAMETER Tag
    The release tag, for example v0.1.0. It must exist and, unless -Rehearsal is given, be on main.

.PARAMETER Rehearsal
    Builds a package from a tag that isn't on main, named <tag>-rehearsal. For trying the script only;
    a rehearsal package is never published.

.PARAMETER VerifySql
    Also runs the SQL scripts, in order and twice (they must be idempotent), on a throwaway database on
    this machine's LocalDB, then drops it.

.EXAMPLE
    git tag v0.1.0; git push origin v0.1.0
    ./tools/New-ReleasePackage.ps1 -Tag v0.1.0 -VerifySql
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^v\d+\.\d+\.\d+$')]
    [string] $Tag,

    [switch] $Rehearsal,

    [switch] $VerifySql
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Master data modules first (ARCHITECTURE §5). Keep in step with EF_CONTEXTS in .github/workflows/ci.yml.
$modules = @(
    @{ Context = 'MasterDataDbContext'; Project = 'src/Modules/MasterData/Beesline.BeeSample.MasterData'; Script = '01_masterdata.sql' },
    @{ Context = 'IngredientsDbContext'; Project = 'src/Modules/Ingredients/Beesline.BeeSample.Ingredients'; Script = '02_ingredients.sql' }
)
$webProject = 'src/Beesline.BeeSample.Web'
$localDb = '(localdb)\MSSQLLocalDB'

function Invoke-Tool {
    # Runs a command-line tool and stops on a non-zero exit code. Its error output is shown, not treated as a failure.
    param([string] $What, [scriptblock] $Command)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & $Command | Out-Host
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previous
    }
    if ($code -ne 0) {
        throw "$What failed (exit code $code)."
    }
}

function Get-ToolOutput {
    # Runs a command-line tool and returns its trimmed output, or $null when it exits with an error.
    param([scriptblock] $Command)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & $Command 2>$null
        if ($LASTEXITCODE -ne 0) { return $null }
        return ($output | Out-String).Trim()
    }
    finally {
        $ErrorActionPreference = $previous
    }
}

$repo = Get-ToolOutput { git -C $PSScriptRoot rev-parse --show-toplevel }
if (-not $repo) { throw 'Run this script from inside the BeeSample repository.' }
$repo = $repo -replace '/', '\'

$commit = Get-ToolOutput { git -C $repo rev-list -n 1 "refs/tags/$Tag" }
if (-not $commit) {
    throw "Tag $Tag doesn't exist. Tag the release on main first: git tag $Tag; git push origin $Tag"
}

if (-not $Rehearsal) {
    Invoke-Tool 'Fetching main' { git -C $repo fetch --quiet origin main }
    $null = Get-ToolOutput { git -C $repo merge-base --is-ancestor $commit origin/main }
    if ($LASTEXITCODE -ne 0) {
        throw "$Tag isn't on main. Only tagged releases from main are published (DEVELOPMENT_WORKFLOW §5). Use -Rehearsal to try the script."
    }
}

$name = if ($Rehearsal) { "$Tag-rehearsal" } else { $Tag }
$outputRoot = Join-Path $repo 'out'
$packageDir = Join-Path $outputRoot $name
$zip = Join-Path $outputRoot "BeeSample-$name.zip"
if ((Test-Path $packageDir) -or (Test-Path $zip)) {
    throw "$packageDir or $zip already exists. A release package is built once; delete them first if this one is a mistake."
}

$work = Join-Path ([IO.Path]::GetTempPath()) "beesample-release-$name-$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
Write-Host "Clean checkout of $Tag ($commit) in $work"
Invoke-Tool 'Checking out the tag' { git -C $repo worktree add --quiet --detach $work $commit }

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
Push-Location $work
try {
    Invoke-Tool 'Restoring tools' { dotnet tool restore }
    Push-Location $webProject
    try { Invoke-Tool 'Restoring client libraries' { dotnet libman restore } } finally { Pop-Location }
    Invoke-Tool 'Restoring packages' { dotnet restore BeeSample.sln --locked-mode }

    $version = $Tag.Substring(1)
    Invoke-Tool 'Publishing the app' {
        dotnet publish $webProject -c Release --no-restore -o (Join-Path $packageDir 'app') "-p:Version=$version" "-p:SourceRevisionId=$commit"
    }

    # dotnet ef starts the app to read the model; Development needs no Entra IDs or secrets (as in CI).
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $sqlDir = Join-Path $packageDir 'sql'
    foreach ($module in $modules) {
        Invoke-Tool "Writing $($module.Script)" {
            dotnet ef migrations script --idempotent --context $module.Context --project $module.Project `
                --startup-project $webProject --configuration Release --no-build -o (Join-Path $sqlDir $module.Script)
        }
    }
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    Pop-Location
    Invoke-Tool 'Removing the clean checkout' { git -C $repo worktree remove --force $work }
}

$scriptList = ($modules | ForEach-Object { "   sql/$($_.Script)" }) -join [Environment]::NewLine
$rehearsalNote = if ($Rehearsal) { "REHEARSAL PACKAGE: built from a tag that isn't on main. Never publish it.$([Environment]::NewLine)$([Environment]::NewLine)" } else { '' }
@"
${rehearsalNote}BeeSample $Tag
Commit: $commit
Built (UTC): $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm'))

Publish checklist: docs/DEVELOPMENT_WORKFLOW.md section 5.

1. Run the SQL scripts in this order, with the deploy login (beesample_deploy_<env>). Stop on any error.
   They are idempotent: a script that already ran changes nothing.
$scriptList
   With sqlcmd, pass -I (QUOTED_IDENTIFIER ON) and -b (stop on error). SSMS has the right settings by default.

2. Copy app/ over the site folder. Do NOT overwrite the server's environment configuration:
   appsettings.{Environment}.json, web.config environment variables, connection strings.

3. Smoke test: /health is healthy, sign in, open 2-3 key screens, footer shows v$((($Tag).Substring(1))).
"@ | Set-Content -Path (Join-Path $packageDir 'RELEASE.txt') -Encoding UTF8

if ($VerifySql) {
    $database = "BeeSample_ReleaseCheck_$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
    Write-Host "Checking the SQL scripts on a throwaway LocalDB database, $database"
    Invoke-Tool 'Creating the check database' { sqlcmd -S $localDb -E -b -Q "CREATE DATABASE [$database]" }
    try {
        foreach ($pass in 1, 2) {
            foreach ($module in $modules) {
                Invoke-Tool "Running $($module.Script) (pass $pass)" {
                    sqlcmd -S $localDb -E -d $database -b -I -i (Join-Path $packageDir "sql/$($module.Script)")
                }
            }
        }
    }
    finally {
        Invoke-Tool 'Dropping the check database' {
            sqlcmd -S $localDb -E -b -Q "ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]"
        }
    }
    Write-Host 'SQL scripts ran twice without errors.'
}

Compress-Archive -Path (Join-Path $packageDir '*') -DestinationPath $zip
Write-Host ''
Write-Host "Release package: $zip"
Write-Host "Attach it to the GitHub Release for $Tag. This exact package goes to Dev, then Staging, then Live."
