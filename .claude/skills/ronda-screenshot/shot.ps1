param(
    [string]$Out = (Join-Path $env:TEMP 'ronda-shots'),
    [int]$Frames = 1,
    [double]$Every = 125,
    [int]$Margin = 120,
    [int]$ProcessId = 0,
    [string]$Name = 'shot',
    [double]$Wait = 5
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class RondaWindows
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    private delegate bool EnumProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

    public static List<Rect> Of(HashSet<uint> processes)
    {
        List<Rect> found = new List<Rect>();
        EnumWindows((window, parameter) =>
        {
            uint process;
            GetWindowThreadProcessId(window, out process);
            Rect rect;
            if (processes.Contains(process) && IsWindowVisible(window) && GetWindowRect(window, out rect)
                && rect.Right - rect.Left > 1 && rect.Bottom - rect.Top > 1 && rect.Left > -30000)
            {
                found.Add(rect);
            }

            return true;
        }, IntPtr.Zero);
        return found;
    }
}
"@

[void][RondaWindows]::SetProcessDPIAware()

$processes = New-Object 'System.Collections.Generic.HashSet[uint32]'
if ($ProcessId -ne 0) {
    [void]$processes.Add([uint32]$ProcessId)
} else {
    Get-Process -Name Ronda -ErrorAction SilentlyContinue | ForEach-Object { [void]$processes.Add([uint32]$_.Id) }
}

if ($processes.Count -eq 0) {
    Write-Error 'Ronda is not running.'
}

function Test-DogShown($rects) {
    @($rects | Where-Object { $_.Right - $_.Left -ge 100 -and $_.Bottom - $_.Top -ge 100 }).Count -gt 0
}

$waited = [System.Diagnostics.Stopwatch]::StartNew()
$windows = [RondaWindows]::Of($processes)
while (-not (Test-DogShown $windows) -and $waited.Elapsed.TotalSeconds -lt $Wait) {
    Start-Sleep -Milliseconds 250
    $windows = [RondaWindows]::Of($processes)
}

if (-not (Test-DogShown $windows)) {
    Write-Error "Ronda has no visible window after $Wait s: a fullscreen app is on top of his monitor (he hides), or he is still starting."
}

$screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
$left = [Math]::Max($screen.Left, ($windows | ForEach-Object { $_.Left } | Measure-Object -Minimum).Minimum - $Margin)
$top = [Math]::Max($screen.Top, ($windows | ForEach-Object { $_.Top } | Measure-Object -Minimum).Minimum - $Margin)
$right = [Math]::Min($screen.Right, ($windows | ForEach-Object { $_.Right } | Measure-Object -Maximum).Maximum + $Margin)
$bottom = [Math]::Min($screen.Bottom, ($windows | ForEach-Object { $_.Bottom } | Measure-Object -Maximum).Maximum + $Margin)
$width = $right - $left
$height = $bottom - $top

New-Item -ItemType Directory -Force -Path $Out | Out-Null
$shots = @()
$clock = [System.Diagnostics.Stopwatch]::StartNew()
for ($i = 0; $i -lt $Frames; $i++) {
    $due = $i * $Every
    while ($clock.Elapsed.TotalMilliseconds -lt $due) { Start-Sleep -Milliseconds 1 }
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($left, $top, 0, 0, (New-Object System.Drawing.Size $width, $height))
    $graphics.Dispose()
    $shots += [pscustomobject]@{ Bitmap = $bitmap; At = [int]$clock.Elapsed.TotalMilliseconds }
}

$paths = @()
for ($i = 0; $i -lt $shots.Count; $i++) {
    $path = Join-Path $Out ('{0}-{1:D2}.png' -f $Name, ($i + 1))
    $shots[$i].Bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $paths += $path
}

if ($shots.Count -gt 1) {
    $columns = [Math]::Min(4, [Math]::Ceiling([Math]::Sqrt($shots.Count)))
    $rows = [Math]::Ceiling($shots.Count / $columns)
    $scale = [Math]::Min(1.0, 1800.0 / ($columns * $width))
    $cellWidth = [int]($width * $scale)
    $cellHeight = [int]($height * $scale)
    $label = 18
    $sheet = New-Object System.Drawing.Bitmap ($columns * $cellWidth), ($rows * ($cellHeight + $label))
    $graphics = [System.Drawing.Graphics]::FromImage($sheet)
    $graphics.Clear([System.Drawing.Color]::FromArgb(40, 40, 40))
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $font = New-Object System.Drawing.Font 'Segoe UI', 9
    for ($i = 0; $i -lt $shots.Count; $i++) {
        $x = ($i % $columns) * $cellWidth
        $y = [Math]::Floor($i / $columns) * ($cellHeight + $label)
        $graphics.DrawString(('{0}  +{1} ms' -f ($i + 1), $shots[$i].At), $font, [System.Drawing.Brushes]::White, $x + 2, $y + 1)
        $graphics.DrawImage($shots[$i].Bitmap, $x, $y + $label, $cellWidth, $cellHeight)
    }

    $graphics.Dispose()
    $sheetPath = Join-Path $Out ('{0}-sheet.png' -f $Name)
    $sheet.Save($sheetPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $sheet.Dispose()
    $paths += $sheetPath
}

$shots | ForEach-Object { $_.Bitmap.Dispose() }
"Area: x $left, y $top, $width x $height (Ronda windows: $($windows.Count))"
$paths
