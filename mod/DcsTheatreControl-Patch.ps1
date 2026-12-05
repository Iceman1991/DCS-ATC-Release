# DCS Theatre Control: adds a line to <DCS>\Scripts\MissionScripting.lua that loads the mod's mission script (before os/io/lfs are sanitized),
# and one at the end of <DCS>\Scripts\autoexec.lua that loads DcsTheatreControlWing.lua (wingman commands by voice, game only).
# Needs admin rights (Program Files). DCS updates reset the file -> DCS Theatre Control then asks again by itself.
# While DCS Retribution or DCS Liberation is open, the MissionScripting.lua they copy over DCS's gets the line too.
#   -Dcs: patch only the specified installation.
#   -DetectedDcs: installation found by the app, included in automatic discovery.
#   -Remove: remove the line again (uninstall)
#   -Pause: wait for Enter at the end (start menu shortcut, shows the result)
#   No write access (started without admin rights): starts itself again with admin prompt (UAC).
param([ValidateNotNullOrEmpty()][string]$Dcs, [switch]$Remove, [switch]$Pause, [switch]$Elevated, [string]$DetectedDcs)
$ErrorActionPreference = 'Stop'
if ($Dcs) {
    $Dcs = (Resolve-Path -LiteralPath $Dcs).ProviderPath
    if (-not (Test-Path -LiteralPath (Join-Path $Dcs 'Scripts\MissionScripting.lua') -PathType Leaf)) {
        throw "MissionScripting.lua fehlt / missing: $Dcs"
    }
    $dirs = @($Dcs)
} else {
    $dirs = @($DetectedDcs) + @(Get-Content "$env:TEMP\DcsTheatreControl-DcsDir.txt" -EA 0) + @('DCS World', 'DCS World OpenBeta', 'DCS World Server' | ForEach-Object { (Get-ItemProperty "HKCU:\Software\Eagle Dynamics\$_" -EA 0).Path }) +
            @(@((Get-ItemProperty 'HKCU:\Software\DCS Theatre Control' -EA 0).ServerDcs, (Get-ItemProperty 'HKCU:\Software\DCS-ATC' -EA 0).ServerDcs) | Where-Object { $_ } | Select-Object -First 1)   # dedicated server (chosen in setup; old key = installation from before the rename)
}
try {
foreach ($d in $dirs | Where-Object { $_ } | ForEach-Object { $_.Trim().TrimEnd('\') } | Select-Object -Unique) {
    # wingmen by voice: the DCS radio menu lives in the main Lua state (autoexec.lua), not in the hook's GUI state. Game only (bin\DCS.exe), line appended, removed byte-exact
    $f = Join-Path $d 'Scripts\autoexec.lua'
    if ((Test-Path -LiteralPath $f) -and (Test-Path -LiteralPath (Join-Path $d 'bin\DCS.exe'))) {
        $t = [IO.File]::ReadAllText($f)
        $n = [regex]::Replace($t, '(?m)^[^\r\n]*(DcsAtcWing|DcsTheatreControlWing)[^\r\n]*(\r?\n|\z)', '')   # whole line incl. its own terminator, CRLF or LF; DcsAtcWing = line from before the rename
        if (-not $Remove) { if ($n -and $n -notmatch '\n\z') { $n += "`r`n" }; $n += "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlWing.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)`r`n" }
        if ($n -ne $t) { [IO.File]::WriteAllText($f, $n); "$f : angepasst / patched" }
    }
}
# DCS Retribution/Liberation copy their own MissionScripting.lua (resources\scripts next to their exe) over DCS's while their app is open:
# the line goes into that copy too, otherwise it is gone with their next start. The app tries this itself without admin rights;
# here it also works when their program runs as admin or sits in a protected folder.
$files = @($dirs | Where-Object { $_ } | ForEach-Object { Join-Path $_.Trim().TrimEnd('\') 'Scripts\MissionScripting.lua' } | Select-Object -Unique)
if (-not $Dcs) {
    foreach ($p in Get-Process retribution_main, liberation_main -EA 0) {
        if (-not $p.Path) { throw 'Retribution/Liberation runs as admin' }   # path not readable without admin rights -> again with UAC (catch below)
        $files += Join-Path (Split-Path $p.Path) 'resources\scripts\MissionScripting.lua'
    }
}
foreach ($f in $files) {
    if (-not (Test-Path -LiteralPath $f)) { continue }
    $t = [IO.File]::ReadAllText($f)
    $clean = [regex]::Replace($t, '(?m)^.*(DcsAtcMission|DcsTheatreControlMission).*\r?\n(\r?\n)?', '')   # also the line from before the rename
    if ($Remove) { $n = $clean }
    else {
        if ($t -match 'DcsTheatreControlMission' -and $t -notmatch 'DcsAtcMission') { "$f : schon eingetragen / already patched"; continue }
        $line = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)"
        $n = ([regex]'(?m)^local function sanitizeModule').Replace($clean, "$line`n`nlocal function sanitizeModule", 1)
        # sanitizing commented out (server with LotAtc etc.): os/io/lfs stay available, line at the end
        if ($n -eq $clean -and $clean -notmatch '(?m)^\s*sanitizeModule\(') { $n = $clean.TrimEnd() + "`r`n`r`n$line`r`n" }
        if ($n -eq $clean) { "$f : unbekannter Aufbau, nicht geändert / unknown layout, not changed"; continue }
        Copy-Item -LiteralPath $f -Destination "$f.vor-dcstc" -Force
    }
    if ($n -ne $t) { [IO.File]::WriteAllText($f, $n); "$f : angepasst / patched" }
}
} catch {
    if ($Elevated) { "Fehler / error: $_" }
    else {
        $a = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Elevated" + $(if ($Dcs) { " -Dcs `"$Dcs`"" } elseif ($DetectedDcs) { " -DetectedDcs `"$DetectedDcs`"" }) + $(if ($Remove) { ' -Remove' }) + $(if ($Pause) { ' -Pause' })
        Start-Process powershell -Verb RunAs -Wait -ArgumentList $a
        exit
    }
}
if ($Pause) { Read-Host 'Enter' }
