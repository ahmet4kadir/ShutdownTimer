# Starts the published exe with prepared settings and saves a picture of its window for every language.
# No shutdown is scheduled: the countdown screen comes from a saved "pending" entry in settings.json.
param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $OutDir,
    [string[]] $Languages = @('tr', 'en', 'de', 'es', 'fr', 'pt', 'ru')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out Rect value, int size);
}
'@
[void][Native]::SetProcessDpiAwarenessContext([IntPtr](-4))

$settingsFile = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'ShutdownTimer\settings.json'
New-Item -ItemType Directory -Force $OutDir, (Split-Path $settingsFile) | Out-Null

function Save-Window([string] $name, $settings) {
    if ($null -eq $settings) { Remove-Item $settingsFile -ErrorAction Ignore }
    elseif ($settings -is [string]) { Set-Content $settingsFile $settings }
    else { $settings | ConvertTo-Json | Set-Content $settingsFile }

    $process = Start-Process $Exe -PassThru
    try {
        $deadline = (Get-Date).AddSeconds(60)
        do {
            Start-Sleep -Milliseconds 250
            $process.Refresh()
            if ($process.HasExited) { throw "$name : the app exited with code $($process.ExitCode)" }
            if ((Get-Date) -gt $deadline) { throw "$name : no window after 60 seconds" }
        } until ($process.MainWindowHandle -ne 0)
        [void][Native]::SetForegroundWindow($process.MainWindowHandle)
        Start-Sleep -Milliseconds 1200

        $r = New-Object Native+Rect
        [void][Native]::DwmGetWindowAttribute($process.MainWindowHandle, 9, [ref] $r, 16)
        $bitmap = New-Object System.Drawing.Bitmap ($r.Right - $r.Left), ($r.Bottom - $r.Top)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen($r.Left, $r.Top, 0, 0, $bitmap.Size)
        $bitmap.Save((Join-Path $OutDir "$name.png"))
        $graphics.Dispose(); $bitmap.Dispose()
        $process.Refresh()
        Write-Host "$name : '$($process.MainWindowTitle)', $([Native]::GetDpiForWindow($process.MainWindowHandle)) DPI"

        [void]$process.CloseMainWindow()
        if (-not $process.WaitForExit(10000)) { throw "$name : the app did not close" }
        if ($process.ExitCode -ne 0) { throw "$name : exit code $($process.ExitCode)" }
    }
    finally {
        if (-not $process.HasExited) { $process.Kill() }
    }
}

Save-Window 'first-start' $null
Save-Window 'damaged-settings' '{ broken'

foreach ($language in $Languages) {
    $theme = if ([array]::IndexOf($Languages, $language) % 2) { 'Light' } else { 'Dark' }
    $now = [DateTimeOffset]::Now
    Save-Window "$language-duration" @{ Language = $language; Theme = $theme; Hours = 1; Minutes = 30 }
    Save-Window "$language-clock" @{ Language = $language; Theme = $theme; Mode = 'Clock'; ClockHour = 23; ClockMinute = 45 }
    Save-Window "$language-active" @{
        Language = $language; Theme = $theme
        ScheduledAt = $now.AddMinutes(-20).ToString('o'); ScheduledFor = $now.AddMinutes(70).ToString('o')
    }
}
Save-Window 'tr-duration-light' @{ Language = 'tr'; Theme = 'Light'; Hours = 1; Minutes = 0 }
Save-Window 'tr-zero' @{ Language = 'tr'; Theme = 'Dark'; Minutes = 0 }
Remove-Item $settingsFile -ErrorAction Ignore
