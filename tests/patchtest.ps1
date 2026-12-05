# DcsTheatreControl-Patch.ps1 must only touch its own line in autoexec.lua (fake DCS folder under TEMP).
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:TEMP ('patchtest-' + [guid]::NewGuid().ToString('N'))
$script = (Resolve-Path (Join-Path $PSScriptRoot '..\mod\DcsTheatreControl-Patch.ps1')).ProviderPath
$line = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlWing.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)"
$fail = 0
function Check($ok, $msg) { if (-not $ok) { "FAIL $msg"; $script:fail++ } }
function Run($content, [string[]]$runs, $ms = 'x') {   # $runs: 'p' patch, 'r' remove; returns the autoexec.lua text, MissionScripting.lua text in $script:msText
    New-Item -ItemType Directory -Force "$root\Scripts", "$root\bin" | Out-Null
    [IO.File]::WriteAllText("$root\Scripts\MissionScripting.lua", $ms); Set-Content "$root\bin\DCS.exe" 'x'
    [IO.File]::WriteAllText("$root\Scripts\autoexec.lua", $content)
    foreach ($r in $runs) {
        if ($r -eq 'r') { & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Dcs $root -Remove | Out-Null }
        else { & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Dcs $root | Out-Null }
    }
    $script:msText = [IO.File]::ReadAllText("$root\Scripts\MissionScripting.lua")
    [IO.File]::ReadAllText("$root\Scripts\autoexec.lua")
}
function Count($t) { @($t -split '\r?\n' | Where-Object { $_ -match 'DcsTheatreControlWing' }).Count }
try {
    $o = "a = 1`r`nb = 2`r`n"
    $t = Run "a = 1`r`n$line`r`nb = 2`r`n" 'p'
    Check ((Count $t) -eq 1) 'CRLF: patch leaves not exactly one DCS Theatre Control line'
    Check ($t -match '(?m)^a = 1\r$' -and $t -match '(?m)^b = 2\r$') 'CRLF: neighbour lines glued or changed'
    Check ((Run $o 'p', 'r') -ceq $o) 'CRLF: -Remove does not restore original bytes'

    $o = "a = 1`nb = 2`n"
    $t = Run "a = 1`n$line`nb = 2`n" 'p', 'p'
    Check ((Count $t) -eq 1) 'LF: runs leave more than one DCS Theatre Control line'
    Check ($t.StartsWith($o)) 'LF: user lines changed'

    $t = Run "$line`r`na = 1`r`n" 'p'
    Check ((Count $t) -eq 1 -and $t.StartsWith("a = 1`r`n")) 'first line: patch'
    $t = Run "$line`r`na = 1`r`n" 'r'
    Check ((Count $t) -eq 0 -and $t -ceq "a = 1`r`n") 'first line: -Remove'
    $t = Run "a = 1`r`n$line" 'p'
    Check ((Count $t) -eq 1 -and $t.StartsWith("a = 1`r`n")) 'last line without newline: patch'
    $t = Run "a = 1`r`n$line" 'r'
    Check ((Count $t) -eq 0 -and $t.StartsWith('a = 1')) 'last line without newline: -Remove'

    $t = Run "a = 1`r`n" 'p', 'p', 'p'
    Check ($t -notmatch '(\r?\n){2}') 'three runs pile up blank lines'

    # Migration from DCS-ATC: lines with the old names are replaced
    $oldWing = $line.Replace('DcsTheatreControl', 'DcsAtc').Replace('DCS Theatre Control', 'DCS-ATC')
    $oldMs = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsAtc/DcsAtcMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS-ATC (Mod)"
    $newMs = $oldMs.Replace('DcsAtc', 'DcsTheatreControl').Replace('DCS-ATC', 'DCS Theatre Control')
    $t = Run "a = 1`r`n$oldWing`r`nb = 2`r`n" 'p'
    Check ((Count $t) -eq 1 -and $t -notmatch 'DcsAtcWing') 'autoexec old line: not exactly one new line, old line left'
    Check ($t -match '(?m)^a = 1\r$' -and $t -match '(?m)^b = 2\r$') 'autoexec old line: neighbour lines glued or changed'
    $rest = "local a = 1`nlocal function sanitizeModule(x)`nend`n"
    $t = Run "a = 1`r`n" 'p' "local a = 1`n$oldMs`n`nlocal function sanitizeModule(x)`nend`n"
    $m = $script:msText
    Check (([regex]::Matches($m, 'DcsTheatreControlMission')).Count -eq 1 -and $m -notmatch 'DcsAtcMission') 'MissionScripting old line: not exactly one new line, old line left'
    Check ($m.Contains("$newMs`n`nlocal function sanitizeModule")) 'MissionScripting old line: new line not before sanitizeModule'
    Check ($m.Replace("$newMs`n`n", '') -ceq $rest) 'MissionScripting old line: rest changed'
    $null = Run "a = 1`r`n" 'p' "local a = 1`n$oldMs`n$newMs`n`nlocal function sanitizeModule(x)`nend`n"
    $m = $script:msText
    Check (([regex]::Matches($m, 'DcsTheatreControlMission')).Count -eq 1 -and $m -notmatch 'DcsAtcMission') 'MissionScripting old+new line: not exactly one new line, old line left'
    Check ($m.Replace("$newMs`n`n", '') -ceq $rest) 'MissionScripting old+new line: rest changed'
    $t = Run "a = 1`r`n$oldWing`r`n$line`r`n" 'r' "local a = 1`n$oldMs`n$newMs`n`nlocal function sanitizeModule(x)`nend`n"
    Check ($t -notmatch 'DcsAtcWing|DcsTheatreControlWing') '-Remove autoexec: line with old or new name left'
    Check ($script:msText -notmatch 'DcsAtcMission|DcsTheatreControlMission') '-Remove MissionScripting: line with old or new name left'
} finally { Remove-Item -Recurse -Force $root -EA 0 }
if ($fail) { exit 1 }
'patchtest OK'
