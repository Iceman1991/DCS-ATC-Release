# DcsAtc-Patch.ps1 must only touch its own line in autoexec.lua (fake DCS folder under TEMP).
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:TEMP ('patchtest-' + [guid]::NewGuid().ToString('N'))
$script = (Resolve-Path (Join-Path $PSScriptRoot '..\mod\DcsAtc-Patch.ps1')).ProviderPath
$line = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsAtc/DcsAtcWing.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS-ATC (Mod)"
$fail = 0
function Check($ok, $msg) { if (-not $ok) { "FAIL $msg"; $script:fail++ } }
function Run($content, [string[]]$runs) {   # $runs: 'p' patch, 'r' remove; returns the file text
    New-Item -ItemType Directory -Force "$root\Scripts", "$root\bin" | Out-Null
    Set-Content "$root\Scripts\MissionScripting.lua" 'x'; Set-Content "$root\bin\DCS.exe" 'x'
    [IO.File]::WriteAllText("$root\Scripts\autoexec.lua", $content)
    foreach ($r in $runs) {
        if ($r -eq 'r') { & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Dcs $root -Remove | Out-Null }
        else { & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Dcs $root | Out-Null }
    }
    [IO.File]::ReadAllText("$root\Scripts\autoexec.lua")
}
function Count($t) { @($t -split '\r?\n' | Where-Object { $_ -match 'DcsAtcWing' }).Count }
try {
    $o = "a = 1`r`nb = 2`r`n"
    $t = Run "a = 1`r`n$line`r`nb = 2`r`n" 'p'
    Check ((Count $t) -eq 1) 'CRLF: patch leaves not exactly one DCS-ATC line'
    Check ($t -match '(?m)^a = 1\r$' -and $t -match '(?m)^b = 2\r$') 'CRLF: neighbour lines glued or changed'
    Check ((Run $o 'p', 'r') -ceq $o) 'CRLF: -Remove does not restore original bytes'

    $o = "a = 1`nb = 2`n"
    $t = Run "a = 1`n$line`nb = 2`n" 'p', 'p'
    Check ((Count $t) -eq 1) 'LF: runs leave more than one DCS-ATC line'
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
} finally { Remove-Item -Recurse -Force $root -EA 0 }
if ($fail) { exit 1 }
'patchtest OK'
