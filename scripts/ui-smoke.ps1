param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$webExt = Join-Path $fw 'System.Web.Extensions.dll'
$outDir = Join-Path $root 'artifacts\ui-smoke'
$testDir = Join-Path $root 'artifacts\ui-tests'

# This is an isolated dev machine smoke test. Close any previous ShouJi test instance
# so the exe is not locked during rebuild and the default hotkey is free.
Get-Process -Name 'ShouJi' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'build.ps1') | Out-String | Write-Output
    if ($LASTEXITCODE -ne 0) { throw 'build failed' }
}

New-Item -ItemType Directory -Path $testDir -Force | Out-Null
if (Test-Path -LiteralPath $outDir) {
    $resolved = [System.IO.Path]::GetFullPath($outDir)
    if (-not $resolved.StartsWith([System.IO.Path]::GetFullPath((Join-Path $root 'artifacts')), [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "refusing to clean unexpected directory: $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

Copy-Item -LiteralPath (Join-Path $dist 'ShouJi.Core.dll') -Destination (Join-Path $testDir 'ShouJi.Core.dll') -Force
Copy-Item -LiteralPath $webExt -Destination (Join-Path $testDir 'System.Web.Extensions.dll') -Force

$files = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests\ShouJi.UiSmoke') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })
Write-Host '== compile UI smoke =='
& $csc /nologo /codepage:65001 /target:exe ('/out:' + (Join-Path $testDir 'ShouJi.UiSmoke.exe')) `
    '/r:System.dll' '/r:System.Core.dll' '/r:System.Drawing.dll' `
    ('/r:' + (Join-Path $testDir 'ShouJi.Core.dll')) @files
if ($LASTEXITCODE -ne 0) { throw 'UI smoke compile failed' }

Write-Host '== run UI smoke =='
& (Join-Path $testDir 'ShouJi.UiSmoke.exe') (Join-Path $dist 'ShouJi.exe') $outDir
$code = $LASTEXITCODE
Write-Host ("ui smoke exit code = " + $code)
exit $code
