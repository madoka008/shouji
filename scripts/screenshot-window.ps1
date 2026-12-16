param(
    [string]$ProcessName = 'ShouJi',
    [Parameter(Mandatory = $true)][string]$OutPath,
    [int]$WarmupMs = 450
)

# Copies the real screen pixels of the app's main window. We keep this in the
# repo because PowerShell is not DPI-aware by default; the window would be
# captured at the wrong size without SetProcessDPIAware.
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class ShouJiScreenCapture {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
'@
[ShouJiScreenCapture]::SetProcessDPIAware() | Out-Null
$proc = Get-Process -Name $ProcessName -ErrorAction Stop
$h = $proc.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { throw "No main window for $ProcessName" }

# Temporarily pin the target to the top so other windows cannot cover it.
[ShouJiScreenCapture]::SetWindowPos($h, [IntPtr](-1), 0, 0, 0, 0, 0x0001 -bor 0x0002 -bor 0x0010) | Out-Null
[ShouJiScreenCapture]::SetForegroundWindow($h) | Out-Null
if ($WarmupMs -gt 0) { Start-Sleep -Milliseconds $WarmupMs }
$r = New-Object ShouJiScreenCapture+RECT
[ShouJiScreenCapture]::GetWindowRect($h, [ref]$r) | Out-Null
$w = $r.Right - $r.Left
$hh = $r.Bottom - $r.Top
$bmp = New-Object System.Drawing.Bitmap $w, $hh
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($r.Left, $r.Top, 0, 0, $bmp.Size)
$g.Dispose()
$outDir = Split-Path -Parent $OutPath
if ($outDir -and -not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
$bmp.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
[ShouJiScreenCapture]::SetWindowPos($h, [IntPtr](-2), 0, 0, 0, 0, 0x0001 -bor 0x0002 -bor 0x0010) | Out-Null
Write-Output ("captured " + $w + "x" + $hh + " -> " + $OutPath)
