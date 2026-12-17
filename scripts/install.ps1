param(
    [string]$TargetDir = '',
    [switch]$NoShortcut,
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'

if ([string]::IsNullOrWhiteSpace($TargetDir)) {
    $TargetDir = Join-Path $env:LOCALAPPDATA 'Programs\ShouJi'
}
elseif (-not [System.IO.Path]::IsPathRooted($TargetDir)) {
    $TargetDir = Join-Path (Get-Location).Path $TargetDir
}
$TargetDir = [System.IO.Path]::GetFullPath($TargetDir)
$appName = -join ([char[]]@(0x968F, 0x624B, 0x8BB0))

$files = @('ShouJi.exe', 'ShouJi.Core.dll', 'ShouJi.exe.config', 'System.Web.Extensions.dll', 'shouji-cli.exe')
foreach ($file in $files) {
    $source = Join-Path $dist $file
    if (-not (Test-Path -LiteralPath $source)) {
        throw "Missing dist file: $source. Run scripts\build.ps1 first."
    }
}

if (Get-Process -Name 'ShouJi' -ErrorAction SilentlyContinue) {
    throw 'ShouJi is running. Exit it from the tray first, then run install again.'
}

New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null
foreach ($file in $files) {
    Copy-Item -LiteralPath (Join-Path $dist $file) -Destination (Join-Path $TargetDir $file) -Force
}
Set-Content -LiteralPath (Join-Path $TargetDir '.shouji-install') -Value $TargetDir -Encoding ASCII
$exe = Join-Path $TargetDir 'ShouJi.exe'

if (-not $NoShortcut) {
    $shell = New-Object -ComObject WScript.Shell
    $locations = @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))
    foreach ($location in $locations) {
        if ([string]::IsNullOrWhiteSpace($location)) { continue }
        $shortcutPath = Join-Path $location ($appName + '.lnk')
        $shortcut = $shell.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = $exe
        $shortcut.WorkingDirectory = $TargetDir
        $shortcut.IconLocation = $exe + ',0'
        $shortcut.Description = 'ShouJi - a local quick-note inbox'
        $shortcut.Save()
    }
}

Write-Host "Installed to: $TargetDir"
if (-not $NoLaunch) {
    Start-Process -FilePath $exe
}
