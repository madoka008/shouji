$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$coreDll = Join-Path $dist 'ShouJi.Core.dll'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$webExt = Join-Path $fw 'System.Web.Extensions.dll'

if (-not (Test-Path -LiteralPath $coreDll)) {
    & (Join-Path $PSScriptRoot 'build.ps1') | Out-String | Write-Output
    if ($LASTEXITCODE -ne 0) { throw 'build failed' }
}

$testsDir = Join-Path $root 'artifacts\tests'
New-Item -ItemType Directory -Path $testsDir -Force | Out-Null
Copy-Item -LiteralPath $coreDll -Destination (Join-Path $testsDir 'ShouJi.Core.dll') -Force
Copy-Item -LiteralPath $webExt -Destination (Join-Path $testsDir 'System.Web.Extensions.dll') -Force

$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests\ShouJi.Tests') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })

Write-Host '== compile tests =='
& $csc /nologo /codepage:65001 /target:exe ('/out:' + (Join-Path $testsDir 'ShouJi.Tests.exe')) `
    '/r:System.dll' '/r:System.Core.dll' ('/r:' + (Join-Path $testsDir 'ShouJi.Core.dll')) @testFiles
if ($LASTEXITCODE -ne 0) { throw 'test compile failed' }

Write-Host '== run tests =='
& (Join-Path $testsDir 'ShouJi.Tests.exe')
if ($LASTEXITCODE -ne 0) { throw "test run failed (exit $LASTEXITCODE)" }

Write-Host '== CLI end-to-end tests =='
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'test-cli.ps1')
if ($LASTEXITCODE -ne 0) { throw "CLI test run failed (exit $LASTEXITCODE)" }
