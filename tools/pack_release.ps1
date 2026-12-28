# Checks that the version files agree and packs bin/Release into the .pext the installer manifest links to.
#
#   ./tools/pack_release.ps1 -Toolbox "$env:LOCALAPPDATA/Playnite/Toolbox.exe" [-Tag v1.17.1] [-OutputDir release]
#
# Build the Release configuration first. The output folder also gets changelog.md, the changes listed in the manifest.
param(
    [Parameter(Mandatory)] [string] $Toolbox,
    [string] $Tag,
    [string] $OutputDir = 'release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot

if ((Get-Content "$root/source/extension.yaml" -Raw) -notmatch '(?m)^Version:\s*([\d.]+)\s*$') {
    throw 'extension.yaml has no version'
}
$version = $Matches[1]

if ($Tag -and $Tag -ne "v$version") { throw "Tag $Tag does not match version $version of extension.yaml" }

# The newest package is the first one in the manifest.
$manifest = Get-Content "$root/manifests/InstallerManifest.yaml" -Raw
$package = ($manifest -split '(?m)^  - (?=Version:)')[1]
$fileName = "DLsiteMetadata_$($version -replace '\.', '_').pext"
$url = "https://github.com/Mysterken/DLsiteMetadata/releases/download/v$version/$fileName"

if ($package -notmatch "(?m)^Version:\s*$([regex]::Escape($version))\s*$") {
    throw "The first package of the installer manifest is not version $version"
}
if ($package -notmatch "(?m)^\s+PackageUrl:\s*$([regex]::Escape($url))\s*$") {
    throw "The installer manifest does not link to $url"
}

$changes = [regex]::Matches($package, '(?m)^      - (.+?)\s*$') | ForEach-Object { "* $($_.Groups[1].Value)" }
if (-not $changes) { throw "The installer manifest has no changelog for $version" }

New-Item -ItemType Directory -Force $OutputDir | Out-Null
$output = (Resolve-Path $OutputDir).Path

# Toolbox leaves out the libraries Playnite ships and names the file after the extension's ID.
& $Toolbox pack "$root/source/bin/Release" $output | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Toolbox failed with exit code $LASTEXITCODE" }

$packed = @(Get-ChildItem $output -Filter "DLsiteMetadata_*-*_$($version -replace '\.', '_').pext")
if ($packed.Count -ne 1) { throw "Expected one packed extension, found $($packed.Count)" }
Move-Item $packed[0].FullName (Join-Path $output $fileName) -Force
Set-Content (Join-Path $output 'changelog.md') $changes

Write-Host "Packed $fileName"
