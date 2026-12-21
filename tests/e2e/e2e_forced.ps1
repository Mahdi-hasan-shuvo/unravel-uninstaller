# Forced uninstall through the real UI, for the demo program with (1) a missing uninstaller and (2) no registration at all.
param([string]$Exe = (Join-Path $PSScriptRoot "..\..\src\Unravel.App\bin\Debug\net8.0-windows10.0.19041.0\Unravel.exe"))
$S = Join-Path $PSScriptRoot "out"; New-Item -ItemType Directory -Force $S | Out-Null
. (Join-Path $PSScriptRoot "ui.ps1")
if (Get-Process Unravel -EA 0) { throw "Close Unravel first: this test changes its settings while it runs." }
function Wait-For([scriptblock]$probe, [int]$seconds = 20) {
    $end = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $end) { $r = & $probe; if ($r) { return $r }; Start-Sleep -Milliseconds 200 }
    return $null
}
function Set-Text($root, $id, $text) { (Wait-For { Find-ById $root $id }).GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($text) }
function Shown($root, $id) { $t = Find-ById $root $id; if ($t -and -not $t.Current.IsOffscreen -and $t.Current.Name -like 'Leftover*') { $t } }
function Confirm-Dialog($procId, $title, $button) {
    $d = Wait-For { Get-AppWindow $procId $title } 10
    if ($d) { Invoke-El (Find-ByName $d $button) | Out-Null; "  '$title' -> $button" } else { "  '$title' NOT shown" }
}

function Test-Forced([string]$case, [string]$name, [string]$folder, [scriptblock]$break) {
    "== $case"
    & (Join-Path $PSScriptRoot 'demo_install.ps1') | Out-Null
    & $break
    $p = Start-Process $Exe -PassThru
    try {
        $w = Wait-For { Get-AppWindow $p.Id 'Unravel*' }
        Wait-For { $c = Find-ById $w 'CountText'; if ($c -and $c.Current.Name -match '^\d+ installed') { $c } } | Out-Null
        Save-Window $w "$S\forced_main.png"
        Invoke-El (Wait-For { Find-ById $w 'ForcedButton' }) | Out-Null
        $d = Wait-For { Get-AppWindow $p.Id 'Forced uninstall' }
        # A shared folder must be refused with a reason, and the dialog must stay open.
        Set-Text $d 'ForcedName' 'Some Unlisted Tool'; Set-Text $d 'ForcedFolder' $env:ProgramFiles
        Invoke-El (Find-ByName $d 'Continue') | Out-Null
        "  Program Files refused: $((Wait-For { $e = Find-ById $d 'ForcedError'; if ($e.Current.Name) { $e } } 5).Current.Name)"
        Set-Text $d 'ForcedName' $name; Set-Text $d 'ForcedFolder' $folder; Set-Text $d 'ForcedPublisher' 'Contoso Test Labs'
        Start-Sleep -Milliseconds 300
        Save-Window $d "$S\forced_dialog.png"
        Invoke-El (Find-ByName $d 'Continue') | Out-Null
        $wiz = Wait-For { Get-AppWindow $p.Id 'Forced uninstall Contoso*' }
        $next = Find-ById $wiz 'NextButton'
        Wait-For { $next.Current.IsEnabled } | Out-Null
        Save-Window $wiz "$S\forced_start.png"
        Invoke-El $next | Out-Null
        "  $((Wait-For { Shown $wiz 'RegistryTitle' } 40).Current.Name)"
        Invoke-El (Find-ById $wiz 'RegSelectAllButton') | Out-Null
        Start-Sleep -Milliseconds 400
        Save-Window $wiz "$S\forced_registry.png"
        Invoke-El (Find-ById $wiz 'RegDeleteButton') | Out-Null
        Confirm-Dialog $p.Id 'Delete registry items' 'Delete'
        $files = Wait-For { Shown $wiz 'FilesTitle' } 15
        if (-not $files) { Invoke-El $next | Out-Null; $files = Wait-For { Shown $wiz 'FilesTitle' } 10 }
        "  $($files.Current.Name)"
        Invoke-El (Find-ById $wiz 'FileSelectAllButton') | Out-Null
        Start-Sleep -Milliseconds 400
        Invoke-El (Find-ById $wiz 'FileDeleteButton') | Out-Null
        Confirm-Dialog $p.Id 'Delete files*' 'Delete'
        Wait-For { (Find-ById $wiz 'FilesTitle').Current.Name -like '*(0)*' } 10 | Out-Null
        Invoke-El $next | Out-Null   # Finish
        $v = Wait-For { $t = Find-ById $wiz 'VerdictText'; if ($t -and $t.Current.Name -and $t.Current.Name -notlike 'Verifying*') { $t } } 25
        "  verdict: $($v.Current.Name)"
        Save-Window $wiz "$S\forced_done.png"
    }
    finally { if (-not $p.HasExited) { Stop-Process -Id $p.Id } }
    & (Join-Path $PSScriptRoot 'demo_check.ps1')
}

$settings = Join-Path $env:LOCALAPPDATA 'Unravel\settings.json'
$had = Test-Path $settings
if ($had) { Copy-Item $settings "$settings.e2e-backup" -Force } else { New-Item -ItemType Directory -Force (Split-Path $settings) | Out-Null }
try {
    '{ "Uninstaller": { "DeleteFilesToRecycleBin": false } }' | Set-Content $settings -Encoding ascii
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\Contoso Demo'
    Test-Forced 'uninstaller missing, still listed' 'Contoso Demo App' '' { Remove-Item (Join-Path $dir 'uninstall.cmd') }
    Test-Forced 'not listed any more' 'Contoso Demo App' $dir { Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ContosoDemo' }
}
finally { if ($had) { Move-Item "$settings.e2e-backup" $settings -Force } else { Remove-Item $settings } }
