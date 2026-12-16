param(
    [string]$TargetDir = '',
    [switch]$NoShortcut,
    [switch]$RemoveData
)

$ErrorActionPreference = 'Stop'
$appName = -join ([char[]]@(0x968F, 0x624B, 0x8BB0))

if ([string]::IsNullOrWhiteSpace($TargetDir)) {
    $TargetDir = Join-Path $env:LOCALAPPDATA 'Programs\ShouJi'
}
elseif (-not [System.IO.Path]::IsPathRooted($TargetDir)) {
    $TargetDir = Join-Path (Get-Location).Path $TargetDir
}
$TargetDir = [System.IO.Path]::GetFullPath($TargetDir)

if (Get-Process -Name 'ShouJi' -ErrorAction SilentlyContinue) {
    throw 'ShouJi is running. Exit it from the tray first, then run uninstall again.'
}

if (-not $NoShortcut) {
    $locations = @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))
    foreach ($location in $locations) {
        if ([string]::IsNullOrWhiteSpace($location)) { continue }
        $shortcutPath = Join-Path $location ($appName + '.lnk')
        if (Test-Path -LiteralPath $shortcutPath) {
            Remove-Item -LiteralPath $shortcutPath -Force
        }
    }
}

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path -LiteralPath $runKey) {
    Remove-ItemProperty -Path $runKey -Name 'ShouJiNote' -ErrorAction SilentlyContinue
}

if (Test-Path -LiteralPath (Join-Path $TargetDir 'ShouJi.exe')) {
    Remove-Item -LiteralPath $TargetDir -Recurse -Force
    Write-Host "Removed program: $TargetDir"
}
else {
    Write-Host "No installed program found at: $TargetDir"
}

if ($RemoveData) {
    $dataDir = [System.IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'ShouJi'))
    $localRoot = [System.IO.Path]::GetFullPath($env:LOCALAPPDATA).TrimEnd('\') + '\'
    if ($dataDir.StartsWith($localRoot, [System.StringComparison]::OrdinalIgnoreCase) -and
        (Split-Path -Leaf $dataDir) -eq 'ShouJi' -and
        (Test-Path -LiteralPath $dataDir)) {
        Remove-Item -LiteralPath $dataDir -Recurse -Force
        Write-Host "Removed local data: $dataDir"
    }
}
else {
    Write-Host 'Notes and settings were kept. Use -RemoveData to delete them as well.'
}
