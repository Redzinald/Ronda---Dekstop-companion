param(
    [Parameter(Mandatory = $true)][int]$ProcessId,
    [ValidateSet('Look', 'ClickDog', 'ClickAt', 'Press', 'Set', 'Key')][string]$Do = 'Look',
    [string]$Name,
    [double]$Value,
    [string]$Window = 'dog',
    [int]$X = 0,
    [int]$Y = 0,
    [string]$Key
)

$ErrorActionPreference = 'Stop'

$process = Get-CimInstance Win32_Process -Filter "ProcessId = $ProcessId"
if (-not $process -or $process.Name -ne 'Ronda.exe') {
    Write-Error "No Ronda runs with id $ProcessId."
}
if ($process.CommandLine -notlike '*--second-copy*') {
    Write-Error "Ronda $ProcessId is the user's own (no --second-copy). Only play with a test copy."
}

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class PlayWindows
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    private delegate bool EnumProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

    public static List<IntPtr> Of(uint wanted)
    {
        List<IntPtr> found = new List<IntPtr>();
        EnumWindows((window, parameter) =>
        {
            uint process;
            GetWindowThreadProcessId(window, out process);
            if (process == wanted && IsWindowVisible(window)) { found.Add(window); }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static string Title(IntPtr window)
    {
        StringBuilder text = new StringBuilder(200);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }
}
"@

[void][PlayWindows]::SetProcessDPIAware()

function Get-PlayWindow {
    foreach ($handle in [PlayWindows]::Of([uint32]$ProcessId)) {
        $rect = New-Object PlayWindows+Rect
        [void][PlayWindows]::GetWindowRect($handle, [ref]$rect)
        $scale = [PlayWindows]::GetDpiForWindow($handle) / 96.0
        $width = [Math]::Round(($rect.Right - $rect.Left) / $scale)
        $height = [Math]::Round(($rect.Bottom - $rect.Top) / $scale)
        if ($width -le 1 -or $height -le 1 -or $rect.Left -lt -30000) { continue }

        $title = [PlayWindows]::Title($handle)
        $role = 'small'
        if ($title -eq 'Ronda settings') { $role = 'settings' }
        elseif ([Math]::Abs($width - 352) -le 2 -and [Math]::Abs($height - 224) -le 2) { $role = 'dog' }
        elseif ($height -gt 400) { $role = 'menu' }
        [pscustomobject]@{ Role = $role; Handle = $handle; Left = $rect.Left; Top = $rect.Top; Width = $width; Height = $height; Scale = $scale }
    }
}

function Get-RoleWindow([string]$role) {
    $found = @(Get-PlayWindow | Where-Object { $_.Role -eq $role }) | Select-Object -First 1
    if (-not $found) { Write-Error "No '$role' window is open right now. Run -Do Look." }
    $found
}

function Send-Click($target, [double]$atX, [double]$atY) {
    $px = [int]($atX * $target.Scale)
    $py = [int]($atY * $target.Scale)
    $point = [IntPtr](($py -shl 16) -bor ($px -band 0xFFFF))
    [void][PlayWindows]::PostMessage($target.Handle, 0x0200, [IntPtr]::Zero, $point)
    [void][PlayWindows]::PostMessage($target.Handle, 0x0201, [IntPtr]1, $point)
    Start-Sleep -Milliseconds 60
    [void][PlayWindows]::PostMessage($target.Handle, 0x0202, [IntPtr]::Zero, $point)
}

function Get-Control {
    $all = [System.Windows.Automation.Condition]::TrueCondition
    foreach ($window in Get-PlayWindow) {
        $root = [System.Windows.Automation.AutomationElement]::FromHandle($window.Handle)
        foreach ($element in $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $all)) {
            if (-not $element.Current.IsOffscreen) {
                [pscustomobject]@{ Role = $window.Role; Window = $window; Element = $element }
            }
        }
    }
}

function Get-Pattern($element, $pattern) {
    $found = $null
    if ($element.TryGetCurrentPattern($pattern, [ref]$found)) { $found }
}

function Get-State($element) {
    $states = @()
    if (-not $element.Current.IsEnabled) { $states += 'greyed out' }
    if ($element.Current.HasKeyboardFocus) { $states += 'HAS FOCUS' }
    $toggle = Get-Pattern $element ([System.Windows.Automation.TogglePattern]::Pattern)
    if ($toggle) { $states += "switch $($toggle.Current.ToggleState)" }
    $selection = Get-Pattern $element ([System.Windows.Automation.SelectionItemPattern]::Pattern)
    if ($selection -and $selection.Current.IsSelected) { $states += 'selected' }
    $range = Get-Pattern $element ([System.Windows.Automation.RangeValuePattern]::Pattern)
    if ($range) { $states += "value $($range.Current.Value)" }
    $states -join ', '
}

function Find-Control([string]$wanted) {
    $named = @(Get-Control | Where-Object { $_.Element.Current.ControlType.ProgrammaticName -ne 'ControlType.Text' })
    $match = @($named | Where-Object { $_.Element.Current.Name -eq $wanted })
    if ($match.Count -eq 0) { $match = @($named | Where-Object { $_.Element.Current.Name -like "*$wanted*" }) }
    if ($match.Count -eq 0) { Write-Error "Nothing on screen is called '$wanted'. Run -Do Look." }
    $match[0]
}

switch ($Do) {
    'Look' {
        $front = [PlayWindows]::GetForegroundWindow()
        'Windows:'
        Get-PlayWindow | ForEach-Object {
            $focus = if ($_.Handle -eq $front) { ', gets the keyboard' } else { '' }
            "  $($_.Role): $($_.Width) x $($_.Height) at x $($_.Left), y $($_.Top)$focus"
        }
        'Controls (what a screen reader can reach):'
        Get-Control | ForEach-Object {
            $current = $_.Element.Current
            $kind = $current.ControlType.ProgrammaticName -replace '^ControlType\.', ''
            $label = if ($current.Name) { "'$($current.Name)'" } else { '(no name)' }
            $state = Get-State $_.Element
            $keyboard = if ($current.IsKeyboardFocusable) { ', keyboard' } else { '' }
            "  [$($_.Role)] $kind $label$keyboard$(if ($state) { ", $state" })"
        }
    }
    'ClickDog' {
        Send-Click (Get-RoleWindow 'dog') 176 165
        Start-Sleep -Milliseconds 700
        'Clicked him.'
    }
    'ClickAt' {
        Send-Click (Get-RoleWindow $Window) $X $Y
        Start-Sleep -Milliseconds 500
        "Clicked $Window at $X, $Y."
    }
    'Press' {
        $control = Find-Control $Name
        $element = $control.Element
        $found = $element.Current.Name
        if (-not $element.Current.IsEnabled) { "'$found' is greyed out: nothing happens."; break }

        $invoke = Get-Pattern $element ([System.Windows.Automation.InvokePattern]::Pattern)
        $selection = Get-Pattern $element ([System.Windows.Automation.SelectionItemPattern]::Pattern)
        $toggle = Get-Pattern $element ([System.Windows.Automation.TogglePattern]::Pattern)
        if ($selection) { $selection.Select() }
        elseif ($toggle) { $toggle.Toggle() }
        elseif ($invoke) { $invoke.Invoke() }
        else {
            $box = $element.Current.BoundingRectangle
            $middleX = ($box.Left + ($box.Width / 2) - $control.Window.Left) / $control.Window.Scale
            $middleY = ($box.Top + ($box.Height / 2) - $control.Window.Top) / $control.Window.Scale
            Send-Click $control.Window $middleX $middleY
        }
        Start-Sleep -Milliseconds 500
        "Pressed '$found'."
    }
    'Set' {
        $control = Find-Control $Name
        $range = Get-Pattern $control.Element ([System.Windows.Automation.RangeValuePattern]::Pattern)
        if (-not $range) { Write-Error "'$Name' has no value to set." }
        $range.SetValue($Value)
        "Set '$($control.Element.Current.Name)' to $Value."
    }
    'Key' {
        $codes = @{ Tab = 0x09; Enter = 0x0D; Escape = 0x1B; Space = 0x20; Left = 0x25; Up = 0x26; Right = 0x27; Down = 0x28; B = 0x42 }
        if (-not $codes.ContainsKey($Key)) { Write-Error "Keys: $($codes.Keys -join ', ')." }
        $target = Get-RoleWindow $(if ($PSBoundParameters.ContainsKey('Window')) { $Window } else { 'menu' })
        [void][PlayWindows]::PostMessage($target.Handle, 0x0100, [IntPtr]$codes[$Key], [IntPtr]1)
        Start-Sleep -Milliseconds 40
        [void][PlayWindows]::PostMessage($target.Handle, 0x0101, [IntPtr]$codes[$Key], [IntPtr]0xC0000001L)
        Start-Sleep -Milliseconds 300
        "Sent $Key to the $($target.Role)."
    }
}
