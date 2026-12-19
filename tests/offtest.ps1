# DcsTheatreControl-Off.ps1 (issue #98): off = clean Saved Games (hook, scripts, Export.lua line gone), on = everything back. Fake folders under TEMP.
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('offtest-' + [guid]::NewGuid().ToString('N'))
$script = Join-Path $PSScriptRoot '..\mod\DcsTheatreControl-Off.ps1'
$fail = 0
function Check($ok, $msg) { if (-not $ok) { "FAIL $msg"; $script:fail++ } }
try {
    if (-not (Test-Path -LiteralPath $script)) { throw 'FAIL DcsTheatreControl-Off.ps1 missing' }
    $app = Join-Path $root 'app'; $sg = Join-Path $root 'DCS'
    $hook = Join-Path $sg 'Scripts\Hooks\DcsTheatreControlHook.lua'; $exp = Join-Path $sg 'Scripts\DcsTheatreControlExport.lua'
    $sd = Join-Path $sg 'Scripts\DcsTheatreControl'; $opt = Join-Path $sd 'DcsTheatreControlOptions.lua'; $other = Join-Path $sg 'Scripts\Hooks\OtherMod.lua'
    $el = Join-Path $sg 'Scripts\Export.lua'
    New-Item -ItemType Directory -Force $app, (Split-Path $hook), $sd | Out-Null
    Set-Content -LiteralPath $hook 'hook'; Set-Content -LiteralPath $exp 'export'; Set-Content -LiteralPath $opt 'meine Optionen'; Set-Content -LiteralPath $other 'fremd'
    Set-Content -LiteralPath (Join-Path $sd 'DcsTheatreControlOff.txt') 'aus'
    [IO.File]::WriteAllText($el, "dofile('tacview.lua')`r`npcall(function() local l=require('lfs'); dofile(l.writedir()..[[Scripts\DcsTheatreControlExport.lua]]) end)   -- DCS Theatre Control`r`n")
    Set-Content -LiteralPath (Join-Path $app 'modules.txt') 'atc,awacs,m5' -NoNewline

    & $script -Off -Saved $sg -App $app -NoPatch | Out-Null
    Check (-not (Test-Path -LiteralPath $hook) -and -not (Test-Path -LiteralPath $exp) -and -not (Test-Path -LiteralPath $sd)) 'off: mod files still in Saved Games'
    Check (Test-Path -LiteralPath $other) 'off: other mod removed'
    $t = [IO.File]::ReadAllText($el)
    Check ($t -notmatch 'DcsTheatreControl' -and $t -match 'tacview') "off: Export.lua -> $t"
    Check (Test-Path -LiteralPath (Join-Path $app 'dcs-off\off.txt')) 'off: no mark'
    Check ((& $script -Off -Saved $sg -App $app -NoPatch) -match 'already off') 'off twice: not reported'

    & $script -On -Saved $sg -App $app -NoPatch | Out-Null
    Check ((Get-Content -LiteralPath $hook) -eq 'hook' -and (Get-Content -LiteralPath $exp) -eq 'export') 'on: hook/export not back'
    Check ((Get-Content -LiteralPath $opt) -eq 'meine Optionen') 'on: options not back'
    Check (-not (Test-Path -LiteralPath (Join-Path $sd 'DcsTheatreControlOff.txt'))) 'on: Off.txt still there'
    Check ([IO.File]::ReadAllText((Join-Path $sd 'DcsTheatreControlModules.txt')) -eq 'atc,awacs,m5') 'on: modules not written'
    $t = [IO.File]::ReadAllText($el)
    Check (([regex]::Matches($t, 'DcsTheatreControlExport')).Count -eq 1 -and $t -match 'tacview') "on: Export.lua -> $t"
    Check (-not (Test-Path -LiteralPath (Join-Path $app 'dcs-off'))) 'on: store left'

    # setup ran while off: its new files stay, the user's options come back
    & $script -Off -Saved $sg -App $app -NoPatch | Out-Null
    New-Item -ItemType Directory -Force $sd | Out-Null
    Set-Content -LiteralPath (Join-Path $sd 'DcsTheatreControlMission.lua') 'neu'
    & $script -On -Saved $sg -App $app -NoPatch | Out-Null
    Check ((Get-Content -LiteralPath (Join-Path $sd 'DcsTheatreControlMission.lua')) -eq 'neu' -and (Get-Content -LiteralPath $opt) -eq 'meine Optionen') 'on after setup: files mixed up'
}
finally { Remove-Item -LiteralPath $root -Recurse -Force -EA 0 }
if ($fail) { exit 1 }
'OK   offtest: aus = Saved Games ohne Mod-Dateien und Export.lua-Zeile, an = alles zurueck (Optionen, Module, Export.lua)'
