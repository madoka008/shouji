param(
    [switch]$Quiet
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$webExt = Join-Path $fw 'System.Web.Extensions.dll'
$icon = Join-Path $root 'assets\app.ico'

if (-not (Test-Path -LiteralPath $csc)) { throw "csc.exe not found: $csc" }
if (-not (Test-Path -LiteralPath $icon)) { throw "missing icon: $icon" }

New-Item -ItemType Directory -Path $dist -Force | Out-Null

$coreFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\ShouJi.Core') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })
$appFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\ShouJi.App') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })
if ($coreFiles.Count -eq 0 -or $appFiles.Count -eq 0) { throw 'source files not found' }

$common = @('/nologo', '/codepage:65001', '/optimize+')

Write-Host '== build ShouJi.Core.dll =='
& $csc @common '/target:library' ('/out:' + (Join-Path $dist 'ShouJi.Core.dll')) `
    '/r:System.dll' '/r:System.Core.dll' ('/r:' + $webExt) @coreFiles
if ($LASTEXITCODE -ne 0) { throw "ShouJi.Core build failed (exit $LASTEXITCODE)" }

Write-Host '== build ShouJi.exe =='
& $csc @common '/target:winexe' ('/out:' + (Join-Path $dist 'ShouJi.exe')) `
    ('/win32icon:' + $icon) `
    '/r:System.dll' '/r:System.Core.dll' '/r:System.Windows.Forms.dll' '/r:System.Drawing.dll' `
    '/r:System.Web.Extensions.dll' ('/r:' + (Join-Path $dist 'ShouJi.Core.dll')) @appFiles
if ($LASTEXITCODE -ne 0) { throw "ShouJi.App build failed (exit $LASTEXITCODE)" }

Copy-Item -LiteralPath (Join-Path $root 'src\ShouJi.App\App.config') `
    -Destination (Join-Path $dist 'ShouJi.exe.config') -Force
Copy-Item -LiteralPath $webExt -Destination (Join-Path $dist 'System.Web.Extensions.dll') -Force

$cliFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\ShouJi.Cli') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })
if ($cliFiles.Count -eq 0) { throw 'CLI source files not found' }

Write-Host '== build shouji-cli.exe =='
& $csc @common '/target:exe' ('/out:' + (Join-Path $dist 'shouji-cli.exe')) `
    '/r:System.dll' '/r:System.Core.dll' ('/r:' + (Join-Path $dist 'ShouJi.Core.dll')) @cliFiles
if ($LASTEXITCODE -ne 0) { throw "ShouJi.Cli build failed (exit $LASTEXITCODE)" }

Write-Host ''
Write-Host ('BUILD OK: ' + (Join-Path $dist 'ShouJi.exe'))
Get-ChildItem -LiteralPath $dist -File | Select-Object Name, Length | Format-Table -AutoSize
