# DCS Theatre Control: switch the mod off with a clean DCS installation, and on again (issue #98, Alexpasss).
#   -Off: moves the hook, the mission scripts (Scripts\DcsTheatreControl with the options) and DcsTheatreControlExport.lua out of Saved Games
#         into <App>\dcs-off, takes the line out of Export.lua and (DcsTheatreControl-Patch.ps1 -Remove, admin prompt) out of MissionScripting.lua and autoexec.lua.
#   -On:  puts everything back, writes the modules of the app, adds the lines again (admin prompt).
#   -Saved: Saved Games folder of DCS (e.g. ...\Saved Games\DCS), -App: install folder of the app, -Dcs: DCS install folder (optional, for the patch)
#   -NoPatch: leave MissionScripting.lua/autoexec.lua alone (tests)
# <App>\dcs-off\off.txt marks "off": the app then does not put the MissionScripting line back by itself, the settings window shows it as off.
param([switch]$Off, [switch]$On, [Parameter(Mandatory)][string]$Saved, [Parameter(Mandatory)][string]$App, [string]$Dcs, [switch]$NoPatch)
$ErrorActionPreference = 'Stop'
$store = Join-Path $App 'dcs-off'
$mark = Join-Path $store 'off.txt'
$items = 'Scripts\Hooks\DcsTheatreControlHook.lua', 'Scripts\DcsTheatreControlExport.lua', 'Scripts\DcsTheatreControl'
$export = Join-Path $Saved 'Scripts\Export.lua'
$exportLine = "pcall(function() local l=require('lfs'); dofile(l.writedir()..[[Scripts\DcsTheatreControlExport.lua]]) end)   -- DCS Theatre Control"
function Patch([switch]$Remove) {
    if ($NoPatch) { return }
    $p = @{}
    if ($Dcs) { $p.DetectedDcs = $Dcs }
    if ($Remove) { $p.Remove = $true }
    & (Join-Path $App 'DcsTheatreControl-Patch.ps1') @p
}
if ($Off) {
    if (Test-Path -LiteralPath $mark) { 'schon aus / already off'; return }
    New-Item -ItemType Directory -Force $store | Out-Null
    foreach ($i in $items) {
        $src = Join-Path $Saved $i
        if (-not (Test-Path -LiteralPath $src)) { continue }
        $dst = Join-Path $store $i
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
        Move-Item -LiteralPath $src -Destination $dst
    }
    $hadExport = $false
    if (Test-Path -LiteralPath $export) {
        $t = [IO.File]::ReadAllText($export)
        $n = [regex]::Replace($t, '(?m)^[^\r\n]*DcsTheatreControlExport[^\r\n]*(\r?\n|\z)', '')
        if ($n -ne $t) { [IO.File]::WriteAllText($export, $n); $hadExport = $true }   # UTF-8 without BOM: Lua cannot handle a BOM
    }
    [IO.File]::WriteAllText($mark, "off $(Get-Date -Format s)`r`nexport=$([int]$hadExport)`r`n")
    Patch -Remove
    'aus / off'
}
elseif ($On) {
    if (-not (Test-Path -LiteralPath $mark)) { 'schon an / already on'; return }
    foreach ($i in $items) {
        $src = Join-Path $store $i
        if (-not (Test-Path -LiteralPath $src)) { continue }
        $dst = Join-Path $Saved $i
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        if ((Test-Path -LiteralPath $src -PathType Container) -and (Test-Path -LiteralPath $dst)) {   # folder exists again (setup ran meanwhile): only what is missing, newer files stay
            Get-ChildItem -LiteralPath $src -Force | Where-Object { -not (Test-Path -LiteralPath (Join-Path $dst $_.Name)) } | Move-Item -Destination $dst
        }
        elseif (-not (Test-Path -LiteralPath $dst)) { Move-Item -LiteralPath $src -Destination $dst }
    }
    $sd = Join-Path $Saved 'Scripts\DcsTheatreControl'
    Remove-Item -LiteralPath (Join-Path $sd 'DcsTheatreControlOff.txt') -Force -EA 0
    $mods = Join-Path $App 'modules.txt'
    if ((Test-Path -LiteralPath $sd) -and (Test-Path -LiteralPath $mods)) { Copy-Item -LiteralPath $mods -Destination (Join-Path $sd 'DcsTheatreControlModules.txt') -Force }
    if ((Get-Content -LiteralPath $mark) -contains 'export=1') {
        $t = if (Test-Path -LiteralPath $export) { [IO.File]::ReadAllText($export) } else { '' }
        if ($t -notmatch 'DcsTheatreControlExport') { [IO.File]::WriteAllText($export, "$t`r`n$exportLine`r`n") }
    }
    Remove-Item -LiteralPath $store -Recurse -Force
    Patch
    'an / on'
}
else { throw '-Off oder / or -On' }
