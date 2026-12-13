# DCS Theatre Control: hook and mission script in the Saved Games folders of dedicated server instances (forum: Killg0re NL, several instances with -w <name>).
#   -App:     install folder of the app (the files come from <App>\server, DcsTheatreControlPath.txt points to <App>\DcsTheatreControl.exe)
#   -Install: Saved Games folders that get DCS Theatre Control, separated by |
#   -Remove:  Saved Games folders that lose it again (deselected in setup, uninstall), separated by |; a folder in both lists is installed
#   -Lang, -Modules, -Version: written to the instance like the player PC (F10 menu language, modules, update check of the hook)
# The line in the server's MissionScripting.lua loads the mission script only where the file is, so removing the files switches an instance off.
# DcsTheatreControlOptions.lua stays on removal (the server owner's settings) and is never overwritten.
# Several instances: every instance after the first gets instance = "<folder name>" in its options (own app per instance), unless it already has an instance line.
param([string]$App, [string]$Install = '', [string]$Remove = '', [string]$Lang = 'en', [string]$Modules = '', [string]$Version = '')
$ErrorActionPreference = 'Stop'
function List($s) { @($s -split '\|' | ForEach-Object { $_.Trim().TrimEnd('\', '/') } | Where-Object { $_ } | Select-Object -Unique) }
$ins = List $Install
$own = 'DcsTheatreControlMission.lua', 'DcsTheatreControlPath.txt', 'DcsTheatreControlVersion.txt', 'DcsTheatreControlLang.txt', 'DcsTheatreControlModules.txt', 'DcsTheatreControlOff.txt'
$ansi = [Text.Encoding]::Default   # like Inno's SaveStringToFile (the hook passes the path on to Windows as is)
foreach ($d in List $Remove | Where-Object { $ins -notcontains $_ }) {
    if (-not (Test-Path -LiteralPath $d -PathType Container)) { continue }
    $s = Join-Path $d 'Scripts\DcsTheatreControl'
    Remove-Item -LiteralPath (Join-Path $d 'Scripts\Hooks\DcsTheatreControlHook.lua') -Force -EA 0
    foreach ($f in $own) { Remove-Item -LiteralPath (Join-Path $s $f) -Force -EA 0 }
    if ((Test-Path -LiteralPath $s) -and -not (Get-ChildItem -LiteralPath $s -Force)) { Remove-Item -LiteralPath $s -Force }
    "$d : entfernt / removed"
}
foreach ($d in $ins) {
    $s = Join-Path $d 'Scripts\DcsTheatreControl'
    $h = Join-Path $d 'Scripts\Hooks'
    New-Item -ItemType Directory -Force $s, $h | Out-Null
    Copy-Item -LiteralPath (Join-Path $App 'server\DcsTheatreControlHook.lua') -Destination $h -Force
    Copy-Item -LiteralPath (Join-Path $App 'server\DcsTheatreControlMission.lua') -Destination $s -Force
    $o = Join-Path $s 'DcsTheatreControlOptions.lua'
    if (-not (Test-Path -LiteralPath $o)) { Copy-Item -LiteralPath (Join-Path $App 'server\DcsTheatreControlOptions.lua') -Destination $s }
    if ($ins.IndexOf($d) -gt 0) {   # several instances run at once: each one after the first needs its own name (DCS.server2 -> server2)
        $t = [IO.File]::ReadAllText($o)
        $n = ((Split-Path $d -Leaf) -replace '^DCS\.', '') -replace '[^A-Za-z0-9_-]', ''
        if (-not $n) { $n = 'server' + ($ins.IndexOf($d) + 1) }
        if ($t -notmatch '(?m)^\s*instance\s*=' -and $t -match '(?m)^return\s*\{[ \t]*\r?$') {
            [IO.File]::WriteAllText($o, ([regex]'(?m)^return\s*\{[ \t]*(\r?)$').Replace($t, "return {`$1`n  instance = `"$n`", -- set by setup: several server instances, each gets its own DCS Theatre Control`$1", 1), $ansi)
        }
    }
    [IO.File]::WriteAllText((Join-Path $s 'DcsTheatreControlPath.txt'), (Join-Path $App 'DcsTheatreControl.exe'), $ansi)
    [IO.File]::WriteAllText((Join-Path $s 'DcsTheatreControlVersion.txt'), $Version, $ansi)
    [IO.File]::WriteAllText((Join-Path $s 'DcsTheatreControlLang.txt'), $Lang, $ansi)
    [IO.File]::WriteAllText((Join-Path $s 'DcsTheatreControlModules.txt'), $Modules, $ansi)
    "$d : eingerichtet / installed"
}
