# DcsTheatreControl-Server.ps1: several dedicated server instances (forum: Killg0re NL). Fake app and Saved Games folders under TEMP.
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('servertest-' + [guid]::NewGuid().ToString('N'))
$script = Join-Path $PSScriptRoot '..\mod\DcsTheatreControl-Server.ps1'
$fail = 0
function Check($ok, $msg) { if (-not $ok) { "FAIL $msg"; $script:fail++ } }
function S($inst, $f) { Join-Path (Join-Path $inst 'Scripts\DcsTheatreControl') $f }
function Hook($inst) { Join-Path (Join-Path $inst 'Scripts\Hooks') 'DcsTheatreControlHook.lua' }
function Run([hashtable]$a) { & $script @a | Out-Null }
try {
    if (-not (Test-Path -LiteralPath $script)) { throw 'FAIL DcsTheatreControl-Server.ps1 missing' }
    $app = Join-Path $root 'app'
    New-Item -ItemType Directory -Force (Join-Path $app 'server') | Out-Null
    foreach ($f in 'DcsTheatreControlHook.lua', 'DcsTheatreControlMission.lua') { Set-Content -LiteralPath (Join-Path (Join-Path $app 'server') $f) "neu $f" }
    $tpl = "-- neu DcsTheatreControlOptions.lua`r`nreturn {`r`n  crew = false,`r`n  -- instance = `"server2`",`r`n}`r`n"
    [IO.File]::WriteAllText((Join-Path (Join-Path $app 'server') 'DcsTheatreControlOptions.lua'), $tpl)
    $a = Join-Path $root 'DCS.server'; $b = Join-Path $root 'DCS.server2'; $c = Join-Path $root 'DCS.server3'
    New-Item -ItemType Directory -Force $a, $b, $c | Out-Null
    New-Item -ItemType Directory -Force (Split-Path (S $b 'x')) | Out-Null
    Set-Content -LiteralPath (S $b 'DcsTheatreControlOptions.lua') 'meine Optionen'

    Run @{ App = $app; Install = "$a|$b\"; Lang = 'de'; Modules = 'atc,awacs,m5'; Version = '9.9.9' }
    foreach ($i in $a, $b) {
        Check ((Test-Path -LiteralPath (Hook $i)) -and (Test-Path -LiteralPath (S $i 'DcsTheatreControlMission.lua'))) "install: hook/mission missing in $i"
        Check ([IO.File]::ReadAllText((S $i 'DcsTheatreControlPath.txt')) -eq (Join-Path $app 'DcsTheatreControl.exe')) "install: Path.txt in $i"
        Check ([IO.File]::ReadAllText((S $i 'DcsTheatreControlLang.txt')) -eq 'de' -and [IO.File]::ReadAllText((S $i 'DcsTheatreControlModules.txt')) -eq 'atc,awacs,m5' -and [IO.File]::ReadAllText((S $i 'DcsTheatreControlVersion.txt')) -eq '9.9.9') "install: lang/modules/version in $i"
    }
    Check ([IO.File]::ReadAllText((S $a 'DcsTheatreControlOptions.lua')) -eq $tpl) 'install: first instance has no unchanged options file'
    Check ((Get-Content -LiteralPath (S $b 'DcsTheatreControlOptions.lua')) -eq 'meine Optionen') 'install: own options overwritten'
    Check (-not (Test-Path -LiteralPath (Hook $c))) 'install: unselected instance got the hook'

    Set-Content -LiteralPath (S $a 'DcsTheatreControlOff.txt') 'x'
    Set-Content -LiteralPath (S $a 'DcsTheatreControlMission.lua.bak') 'fremd'
    Run @{ App = $app; Install = "$b|$c"; Remove = "$a|$b|$(Join-Path $root 'fehlt')" }
    Check (-not (Test-Path -LiteralPath (Hook $a)) -and -not (Test-Path -LiteralPath (S $a 'DcsTheatreControlMission.lua')) -and -not (Test-Path -LiteralPath (S $a 'DcsTheatreControlPath.txt'))) 'remove: hook/mission/path left in deselected instance'
    Check (-not (Test-Path -LiteralPath (S $a 'DcsTheatreControlOff.txt'))) 'remove: Off.txt left'
    Check ((Test-Path -LiteralPath (S $a 'DcsTheatreControlOptions.lua')) -and (Test-Path -LiteralPath (S $a 'DcsTheatreControlMission.lua.bak'))) 'remove: options or foreign file deleted'
    Check ((Test-Path -LiteralPath (Hook $b)) -and (Test-Path -LiteralPath (S $b 'DcsTheatreControlMission.lua'))) 'remove: instance in both lists lost its files'
    Check ((Test-Path -LiteralPath (Hook $c)) -and (Test-Path -LiteralPath (S $c 'DcsTheatreControlPath.txt'))) 'add: third instance not installed'
    Check (-not (Test-Path -LiteralPath (Join-Path $root 'fehlt'))) 'remove: missing folder was created'
    $oc = [IO.File]::ReadAllText((S $c 'DcsTheatreControlOptions.lua'))
    Check ($oc -match '(?m)^  instance = "server3", ' -and $oc -match 'crew = false') "instance: second instance got no instance name: $oc"
    Run @{ App = $app; Install = "$b|$c" }
    Check (([regex]::Matches([IO.File]::ReadAllText((S $c 'DcsTheatreControlOptions.lua')), '(?m)^\s*instance\s*=')).Count -eq 1) 'instance: name written twice'
    Check ((Get-Content -LiteralPath (S $b 'DcsTheatreControlOptions.lua')) -eq 'meine Optionen') 'instance: first instance options changed'

    Remove-Item -LiteralPath (S $a 'DcsTheatreControlOptions.lua'), (S $a 'DcsTheatreControlMission.lua.bak')
    Run @{ App = $app; Remove = $a }
    Check (-not (Test-Path -LiteralPath (Split-Path (S $a 'x')))) 'remove: empty Scripts\DcsTheatreControl left'
} catch { "FAIL $_"; $fail++ }
finally { Remove-Item -LiteralPath $root -Recurse -Force -EA 0 }
if ($fail) { "$fail FEHLER"; exit 1 }
'servertest OK'
