<#
.SYNOPSIS
    Builds the release packages of Parasite Shooter: one zip per operating system.

.DESCRIPTION
    1. Reads the version from <Version> in src/ParasiteShooter/ParasiteShooter.csproj and
       checks that GameInfo.Version (shown on the main menu) says the same thing.
    2. Runs every test in Release.
    3. Publishes a self-contained build for each runtime: players do not need to install .NET.
    4. Adds README.md and LICENSE, zips each build and prints its SHA-256.

    Output: artifacts/release/<version>/ParasiteShooter-<version>-<runtime>.zip
    (the artifacts/ folder is ignored by git).

    Release builds never contain the debug keys (F9/F10): they only exist with #if DEBUG.

.PARAMETER Runtimes
    .NET runtime identifiers to publish. Default: win-x64 and linux-x64.
    Also possible: win-arm64, linux-arm64, osx-x64, osx-arm64 (the macOS build is a plain
    folder, not a signed .app bundle).

.PARAMETER SkipTests
    Skips the test run. Use only when the tests have just passed.

.EXAMPLE
    ./scripts/publish.ps1

.EXAMPLE
    ./scripts/publish.ps1 -Runtimes win-x64

.EXAMPLE
    ./scripts/publish.ps1 -Runtimes win-x64, linux-x64, osx-arm64
#>
[CmdletBinding()]
param(
    [string[]] $Runtimes = @('win-x64', 'linux-x64'),
    [switch] $SkipTests
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Native commands (dotnet) do not throw on failure: check the exit code after each one.
function Invoke-Step([string] $Description, [scriptblock] $Command) {
    Write-Host ""
    Write-Host "==> $Description" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "Failed: $Description (exit code $LASTEXITCODE)"
    }
}

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/ParasiteShooter/ParasiteShooter.csproj'
$gameInfo = Join-Path $root 'src/ParasiteShooter/GameInfo.cs'

# --- 1. Version -----------------------------------------------------------------------------
[xml] $csproj = Get-Content $project
$versionNode = $csproj.SelectSingleNode('/Project/PropertyGroup/Version')
if (-not $versionNode) {
    throw "No <Version> found in $project."
}
$version = $versionNode.InnerText.Trim()

$menuVersion = Select-String -Path $gameInfo -Pattern 'Version\s*=\s*"v([^"]+)"' |
    ForEach-Object { $_.Matches[0].Groups[1].Value } | Select-Object -First 1
if ($menuVersion -ne $version) {
    throw "Version mismatch: csproj says $version but GameInfo.Version says v$menuVersion. Update both."
}

$outputRoot = Join-Path $root "artifacts/release/$version"
Write-Host "Parasite Shooter $version -> $outputRoot" -ForegroundColor Green

if (Test-Path $outputRoot) {
    Remove-Item $outputRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $outputRoot | Out-Null

# --- 2. Tests -------------------------------------------------------------------------------
if (-not $SkipTests) {
    Invoke-Step 'Running tests (Release)' { dotnet test (Join-Path $root 'ParasiteShooter.sln') -c Release --nologo }
}

# --- 3 and 4. Publish and zip each runtime --------------------------------------------------
$packages = @()
foreach ($runtime in $Runtimes) {
    $publishDir = Join-Path $outputRoot "publish/$runtime"

    Invoke-Step "Publishing $runtime" {
        dotnet publish $project -c Release -r $runtime --self-contained true -o $publishDir --nologo
    }

    Copy-Item (Join-Path $root 'README.md') $publishDir
    Copy-Item (Join-Path $root 'LICENSE') $publishDir

    # Debug symbols and XML docs are for developers, not players.
    Get-ChildItem $publishDir -Include '*.pdb', 'ParasiteShooter.xml' -Recurse | Remove-Item -Force

    $zip = Join-Path $outputRoot "ParasiteShooter-$version-$runtime.zip"
    Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath $zip -Force
    $packages += $zip
}

# --- Summary --------------------------------------------------------------------------------
Write-Host ""
Write-Host "Packages ready (attach them to the GitHub release v$version):" -ForegroundColor Green
foreach ($zip in $packages) {
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    $sizeMb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Host ("  {0}  ({1} MB)" -f (Split-Path $zip -Leaf), $sizeMb)
    Write-Host ("    sha256: {0}" -f $hash) -ForegroundColor DarkGray
}

if ($Runtimes | Where-Object { $_ -like 'linux-*' -or $_ -like 'osx-*' }) {
    Write-Host ""
    Write-Host "Note: zips made on Windows do not keep the Unix execute bit." -ForegroundColor Yellow
    Write-Host "Linux/macOS players run once: chmod +x ParasiteShooter" -ForegroundColor Yellow
}
