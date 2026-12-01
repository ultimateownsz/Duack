# Duack skills version-stamp updater. Run from the Duack repo root.
# Usage:  .\tools\update-skill-versions.ps1 -Version 0.1.0-preview.7
#         .\tools\update-skill-versions.ps1 -Version 0.1.0-preview.7 -DryRun
#
# What it does:
#   1. Validates the requested version (full semver, prerelease suffix allowed).
#   2. Warns if duack-skills/MIGRATION.md has no section for that version
#      (sections exist only for versions with breaking changes - a missing
#      section is fine for a clean release, the warning is a prompt to check).
#   3. Rewrites the "verified against" stamp in every duack-skills/*/SKILL.md:
#      the `metadata.duack` frontmatter field and both prose variants.
#   4. Reports old -> new per file.
#
# The stamp means "the package version these samples were verified against".
# Run this AFTER re-verifying the samples against the target version; it is
# bookkeeping, not verification. It never runs automatically in the release
# workflow - the release flow (tools/release.ps1) owns Directory.Build.props.
#
# duack-skills/CHANGELOG.md and duack-skills/MIGRATION.md history entries are
# never touched: their version mentions are records of past stamps.

param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot\..

# 1. Validate the version (x.y.z with optional -prerelease suffix)
if ($Version -notmatch '^\d+\.\d+\.\d+(-[A-Za-z0-9][A-Za-z0-9.-]*)?$') {
    Write-Error "Version '$Version' is not full semver (e.g. 0.1.0-preview.7)."
    exit 1
}

# 2. Migration-notes check
$migration = "duack-skills/MIGRATION.md"
if ((Test-Path $migration) -and -not (Select-String -Path $migration -Pattern ("^## " + [regex]::Escape($Version) + "\b") -Quiet)) {
    Write-Warning "MIGRATION.md has no '## $Version' section. If this release has breaking changes, add its pairs there before stamping; if not, ignore this warning."
}

# 3. Restamp every skill
$skills = Get-ChildItem "duack-skills" -Directory | Where-Object { Test-Path (Join-Path $_.FullName "SKILL.md") }
if (-not $skills) {
    Write-Error "No duack-skills/*/SKILL.md files found."
    exit 1
}

$frontmatterPattern = '(?m)^(\s*duack:\s*)\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?\s*$'
$proseParensPattern = 'samples were verified against \(\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?\)'
$proseBarePattern = 'Verified against \d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?'

$changed = 0
$alreadyCurrent = 0
foreach ($skill in $skills) {
    $path = Join-Path $skill.FullName "SKILL.md"
    $content = Get-Content $path -Raw
    $old = $null

    if ($content -match $frontmatterPattern) {
        $old = $Matches[0] -replace '^\s*duack:\s*', ''
    } else {
        Write-Error "$path has no 'duack:' frontmatter stamp."
        exit 1
    }

    if ($old -eq $Version) {
        $alreadyCurrent++
        continue
    }

    $new = $content
    $new = $new -replace $frontmatterPattern, ('$1' + $Version)
    $new = $new -replace $proseParensPattern, ("samples were verified against ($Version)")
    $new = $new -replace $proseBarePattern, ("Verified against $Version")

    if ($new -match [regex]::Escape($old)) {
        Write-Error "$path: a '$old' stamp survived the rewrite; check its version mentions by hand."
        exit 1
    }
    if ($new -notmatch [regex]::Escape($Version)) {
        Write-Error "$path: stamp rewrite produced no '$Version' occurrence."
        exit 1
    }

    if (-not $DryRun) {
        Set-Content $path $new -NoNewline
    }
    Write-Host "$($skill.Name): $old -> $Version"
    $changed++
}

if ($alreadyCurrent -gt 0) {
    Write-Host "$alreadyCurrent skill(s) already stamped $Version (left untouched)."
}
if ($changed -eq 0) {
    Write-Host "Nothing to do: every skill already names $Version."
} elseif ($DryRun) {
    Write-Host "[DryRun] $changed skill(s) would be restamped $Version. No files written."
} else {
    Write-Host "Restamped $changed skill(s) to $Version."
    Write-Host "Next: date duack-skills/CHANGELOG.md entries for $Version, then commit."
}
