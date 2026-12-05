; DCS-ATC Installer (Inno Setup 6). Bauen: installer\build.cmd -> dist\DCS-ATC-Setup.exe und (ISCC /DSmall) dist\DCS-ATC-Update-Setup.exe
; Small: update setup without the big files (models, tools) for the update from the app; only over an existing installation.
; installer\manifest.ps1 reads the big files from the block "#ifndef Small" in [Files].
#define AppVer "0.92.1-beta"
#define Src ".."

[Setup]
AppId={{6B7E2C1A-4D2F-4E8B-9A11-DC5A7C0A7C01}
AppName=DCS-ATC
AppVersion={#AppVer}
AppPublisher=DCS-ATC
DefaultDirName={localappdata}\Programs\DCS-ATC
DefaultGroupName=DCS-ATC
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir={#Src}\dist
#ifdef Small
OutputBaseFilename=DCS-ATC-Update-Setup
#else
OutputBaseFilename=DCS-ATC-Setup
#endif
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
UninstallDisplayName=DCS-ATC
; The user picks the language at start (preselected: Windows language); it also sets the language of the app and the F10 menu (lang.txt, DcsAtcLang.txt)
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=yes

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
de.SelectComponentsLabel2=Wähle die gewünschten Komponenten. Jedes Modul lässt sich auch später in der App unter Einstellungen -> Module abschalten. Klicke auf Weiter.
en.SelectComponentsLabel2=Select the components you want. Every module can also be switched off later in the app under Settings -> Modules. Click Next to continue.

[CustomMessages]
de.IconStart=DCS-ATC starten
en.IconStart=Start DCS-ATC
de.IconKeys=Tasten festlegen (Funkrad, Push-to-Talk)
en.IconKeys=Set keys (radio wheel, push-to-talk)
de.IconConfig=Einstellungen (Rufzeichen, Lautstärke, Funk)
en.IconConfig=Settings (callsign, volume, radio)
de.IconDesktop=DCS-ATC Einstellungen
en.IconDesktop=DCS-ATC Settings
de.IconCharts=Verfahrens-Editor (Meldepunkte, Routen)
en.IconCharts=Chart editor (reporting points, routes)
de.IconOptions=Bodenpersonal (Standard)
en.IconOptions=Ground crew (default)
de.IconRepair=Nach DCS-Update reparieren
en.IconRepair=Repair after DCS update
de.IconReadme=Liesmich
en.IconReadme=Readme
de.IconUninstall=DCS-ATC deinstallieren
en.IconUninstall=Uninstall DCS-ATC
de.RunPatch=DCS: MissionScripting.lua und autoexec.lua anpassen (Admin-Abfrage) ...
en.RunPatch=DCS: patching MissionScripting.lua and autoexec.lua (admin prompt) ...
de.RunKeys=Tasten festlegen (Funkrad, Push-to-Talk – Tastatur oder HOTAS)
en.RunKeys=Set keys (radio wheel, push-to-talk – keyboard or HOTAS)
de.RunSettings=Einstellungen öffnen (neue Optionen ansehen)
en.RunSettings=Open settings (see the new options)
de.RunSettings=Einstellungen öffnen (Rufzeichen, Stimmen, Funk, VR, Höhenmesser)
en.RunSettings=Open settings (callsign, voices, radio, VR, altimeter)
de.NoBase=Dieses Update-Setup enthält keine Sprachmodelle und Stimmen und braucht eine vorhandene DCS-ATC-Installation. Bitte DCS-ATC-Setup.exe aus DCS-ATC.zip verwenden.
en.NoBase=This update setup has no speech models and voices and needs an existing DCS-ATC installation. Please use DCS-ATC-Setup.exe from DCS-ATC.zip.
de.NoDcs=Saved Games\DCS wurde nicht gefunden. Bitte deinen DCS-Ordner in Saved Games wählen (enthält Config und Scripts):
en.NoDcs=Saved Games\DCS was not found. Please select your DCS folder in Saved Games (contains Config and Scripts):
de.TaskDesktop=Desktop-Symbol für die Einstellungen
en.TaskDesktop=Desktop icon for the settings
de.TaskServer=Dedicated Server (DCS_server.exe auf diesem PC): Hook und Missionsskript auch in dessen Saved-Games-Ordner, MissionScripting.lua des Servers anpassen
en.TaskServer=Dedicated server (DCS_server.exe on this PC): hook and mission script also into its Saved Games folder, patch the server's MissionScripting.lua
de.ServerSaved=Saved-Games-Ordner des Dedicated Servers (z. B. DCS.server, DCS.dcs_serverrelease oder der Name nach -w):
en.ServerSaved=Saved Games folder of the dedicated server (e.g. DCS.server, DCS.dcs_serverrelease or the name after -w):
de.ServerDcs=Installationsordner des Dedicated Servers (enthält bin\DCS_server.exe):
en.ServerDcs=Installation folder of the dedicated server (contains bin\DCS_server.exe):
de.TypeFull=Vollständig (alle Module)
en.TypeFull=Full (all modules)
de.TypeAtc=Nur Flugsicherung (Ground, Tower, Approach, ATIS, Center)
en.TypeAtc=Air traffic control only (Ground, Tower, Approach, ATIS, Center)
de.TypeCustom=Benutzerdefiniert
en.TypeCustom=Custom
de.CompCore=Grundprogramm (Spracherkennung, Stimmen, SRS, Funkrad, Debriefing)
en.CompCore=Core (speech recognition, voices, SRS, radio wheel, debriefing)
de.CompAtc=Flugsicherung (Ground, Tower, Approach, ATIS, Luftraum)
en.CompAtc=Air traffic control (Ground, Tower, Approach, ATIS, airspace)
de.CompRange=Schießplatz (Range)
en.CompRange=Range
de.CompAwacs=AWACS (Picture, Bogey Dope, Luftkampf, KI-Jäger-Führung)
en.CompAwacs=AWACS (picture, bogey dope, air combat, AI fighter control)
de.CompTanker=Tanker
en.CompTanker=Tanker
de.CompCarrier=Flugzeugträger (Marshal, Tower, LSO)
en.CompCarrier=Carrier (Marshal, Tower, LSO)
de.CompAi=KI-Funk (KI-Verkehr spricht mit den Lotsen, Fox, Splash, Bingo)
en.CompAi=AI radio (AI traffic talks to the controllers, fox, splash, bingo)
de.CompCrew=Bodenpersonal (Crew Chief, Tankwagen, Munition, Feuerwehr)
en.CompCrew=Ground crew (crew chief, fuel and ammo trucks, fire service)
de.CompJtac=JTAC / FAC(A) (9-Liner, Zielmarkierung, Laser, BDA)
en.CompJtac=JTAC / FAC(A) (9-line, target marking, laser, BDA)
de.CompCenter=Center (Streckenkontrolle: Radar contact, Hoehenfreigaben, Uebergabe an Approach)
en.CompCenter=Center (en-route control: radar contact, altitude clearances, handoff to approach)
de.CompGci=GCI / Bodenradar (Radarstationen, Alarmstart, Abfangführung, SAM-Zonen, Waffenstatus)
en.CompGci=GCI / ground radar (radar stations, scramble, intercept control, SAM zones, weapons status)
de.CompCsar=CSAR (Rettung abgeschossener Piloten)
en.CompCsar=CSAR (rescue of downed pilots)
de.CompCheckride=Prüfflug / Fluglehrer
en.CompCheckride=Checkride / instructor
de.CompWingman=Wingman-Sprachbefehle
en.CompWingman=Wingman voice orders
de.CompMission=Missionsskripte (DCSATC.say, DCSATC_CONFIG)
en.CompMission=Mission scripts (DCSATC.say, DCSATC_CONFIG)

[Types]
Name: "full"; Description: "{cm:TypeFull}"
Name: "atc"; Description: "{cm:TypeAtc}"
Name: "custom"; Description: "{cm:TypeCustom}"; Flags: iscustom

; Modules: all files are always installed (same voices and models), the choice goes to modules.txt (app) and DcsAtcModules.txt (F10 menu); the settings window changes it later
[Components]
Name: "core"; Description: "{cm:CompCore}"; Types: full atc custom; Flags: fixed
Name: "atc"; Description: "{cm:CompAtc}"; Types: full atc custom
Name: "range"; Description: "{cm:CompRange}"; Types: full custom
Name: "awacs"; Description: "{cm:CompAwacs}"; Types: full custom
Name: "tanker"; Description: "{cm:CompTanker}"; Types: full custom
Name: "carrier"; Description: "{cm:CompCarrier}"; Types: full custom
Name: "ai"; Description: "{cm:CompAi}"; Types: full custom
Name: "crew"; Description: "{cm:CompCrew}"; Types: full custom
Name: "jtac"; Description: "{cm:CompJtac}"; Types: full custom
Name: "center"; Description: "{cm:CompCenter}"; Types: full atc custom
Name: "gci"; Description: "{cm:CompGci}"; Types: full custom
Name: "csar"; Description: "{cm:CompCsar}"; Types: full custom
Name: "checkride"; Description: "{cm:CompCheckride}"; Types: full custom
Name: "wingman"; Description: "{cm:CompWingman}"; Types: full custom
Name: "mission"; Description: "{cm:CompMission}"; Types: full custom

[Files]
Source: "{#Src}\tmp\sc\DcsAtc.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\installer\config.jsonc"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "{#Src}\installer\LIESMICH.txt"; DestDir: "{app}"; Languages: de; Flags: ignoreversion isreadme
Source: "{#Src}\installer\README.txt"; DestDir: "{app}"; Languages: en; Flags: ignoreversion isreadme
Source: "{#Src}\installer\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\charts\caucasus.jsonc"; DestDir: "{app}\charts"; Flags: ignoreversion
Source: "{#Src}\charts\charts-warbirds.jsonc"; DestDir: "{app}\charts"; Flags: ignoreversion
Source: "{#Src}\kneeboard\warbirds\*.png"; DestDir: "{app}\kneeboard\warbirds"; Flags: ignoreversion
Source: "{#Src}\docs\warbirds\*"; DestDir: "{app}\docs\warbirds"; Flags: ignoreversion recursesubdirs
Source: "{#Src}\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Src}\mod\DcsAtc-Patch.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\airfields.txt"; DestDir: "{app}"; Flags: ignoreversion
#ifndef Small
Source: "{#Src}\models\ggml-small.en.bin"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\models\en_US-ryan-medium.onnx*"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\models\en_US-joe-medium.onnx*"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\models\en_GB-alan-medium.onnx*"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\models\en_US-ljspeech-medium.onnx*"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\models\en_US-bryce-medium.onnx*"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#Src}\tools\piper\*"; DestDir: "{app}\tools\piper"; Flags: ignoreversion recursesubdirs
Source: "{#Src}\tools\whisper\Release\*"; DestDir: "{app}\tools\whisper\Release"; Flags: ignoreversion recursesubdirs
Source: "{#Src}\tmp\ffmpeg\ffmpeg.exe"; DestDir: "{app}\tools\ffmpeg"; Flags: ignoreversion
#endif
; DCS part: hook (autostart, radio wheel for other players) and mission script (if only a dedicated server is on this PC: only there)
Source: "{#Src}\mod\Scripts\Hooks\DcsAtcHook.lua"; DestDir: "{code:SavedGames}\Scripts\Hooks"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsAtc\DcsAtcMission.lua"; DestDir: "{code:SavedGames}\Scripts\DcsAtc"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsAtc\DcsAtcWing.lua"; DestDir: "{code:SavedGames}\Scripts\DcsAtc"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsAtc\DcsAtcOptions.lua"; DestDir: "{code:SavedGames}\Scripts\DcsAtc"; Check: HasClient; Flags: onlyifdoesntexist uninsneveruninstall
; Own-aircraft telemetry (AoA for the LSO); Export.lua includes it via pcall
Source: "{#Src}\export\DcsAtcExport.lua"; DestDir: "{code:SavedGames}\Scripts"; Check: HasClient; Flags: ignoreversion
; Dedicated server: hook and mission script in its Saved Games (no Export.lua: no own aircraft)
Source: "{#Src}\mod\Scripts\Hooks\DcsAtcHook.lua"; DestDir: "{code:ServerSaved}\Scripts\Hooks"; Check: WantServer; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsAtc\DcsAtcMission.lua"; DestDir: "{code:ServerSaved}\Scripts\DcsAtc"; Check: WantServer; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsAtc\DcsAtcOptions.lua"; DestDir: "{code:ServerSaved}\Scripts\DcsAtc"; Check: WantServer; Flags: onlyifdoesntexist uninsneveruninstall

[Tasks]
Name: "server"; Description: "{cm:TaskServer}"; Flags: unchecked
Name: "desktopicon"; Description: "{cm:TaskDesktop}"; Flags: unchecked

[Registry]
; Location of Saved Games\DCS for the app (language switch), reinstall and uninstall
Root: HKCU; Subkey: "Software\DCS-ATC"; ValueType: string; ValueName: "SavedGames"; ValueData: "{code:SavedGames}"; Flags: uninsdeletekey
; Dedicated server: Saved Games (app, uninstall) and install folder (DcsAtc-Patch.ps1, also "Nach DCS-Update reparieren")
Root: HKCU; Subkey: "Software\DCS-ATC"; ValueType: string; ValueName: "ServerSavedGames"; ValueData: "{code:ServerSaved}"; Check: WantServer
Root: HKCU; Subkey: "Software\DCS-ATC"; ValueType: string; ValueName: "ServerDcs"; ValueData: "{code:ServerDcs}"; Check: WantServer

[Icons]
Name: "{group}\{cm:IconStart}"; Filename: "{app}\DcsAtc.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:IconKeys}"; Filename: "{app}\DcsAtc.exe"; Parameters: "--keys"; WorkingDir: "{app}"
Name: "{group}\{cm:IconConfig}"; Filename: "{app}\DcsAtc.exe"; Parameters: "--settings"; WorkingDir: "{app}"
Name: "{group}\{cm:IconCharts}"; Filename: "{app}\DcsAtc.exe"; Parameters: "--charts"; WorkingDir: "{app}"
Name: "{autodesktop}\{cm:IconDesktop}"; Filename: "{app}\DcsAtc.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{group}\{cm:IconOptions}"; Filename: "notepad.exe"; Parameters: """{code:SavedGames}\Scripts\DcsAtc\DcsAtcOptions.lua"""
Name: "{group}\{cm:IconRepair}"; Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsAtc-Patch.ps1"" -Pause"
Name: "{group}\{cm:IconReadme}"; Filename: "{app}\LIESMICH.txt"; Languages: de
Name: "{group}\{cm:IconReadme}"; Filename: "{app}\README.txt"; Languages: en
Name: "{group}\{cm:IconUninstall}"; Filename: "{uninstallexe}"

[InstallDelete]
; Language switch via reinstall: remove shortcuts of the other language
Type: files; Name: "{group}\*.lnk"

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsAtc-Patch.ps1"""; Verb: "runas"; Flags: shellexec waituntilterminated runhidden; StatusMsg: "{cm:RunPatch}"
Filename: "{app}\DcsAtc.exe"; Parameters: "--keys"; WorkingDir: "{app}"; Description: "{cm:RunKeys}"; Check: HasClient; Flags: postinstall waituntilterminated skipifsilent
Filename: "{app}\DcsAtc.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Description: "{cm:RunSettings}"; Flags: postinstall nowait skipifsilent

[UninstallRun]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsAtc-Patch.ps1"" -Remove"; Verb: "runas"; Flags: shellexec waituntilterminated runhidden; RunOnceId: "DcsAtcUnpatch"

[UninstallDelete]
Type: filesandordirs; Name: "{app}\tmp"
Type: files; Name: "{code:SavedGames}\Scripts\DcsAtc\DcsAtcPath.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsAtc\DcsAtcLang.txt"
Type: files; Name: "{code:ServerSaved}\Scripts\DcsAtc\DcsAtcPath.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsAtc\DcsAtcVersion.txt"
Type: files; Name: "{code:ServerSaved}\Scripts\DcsAtc\DcsAtcVersion.txt"
Type: files; Name: "{code:ServerSaved}\Scripts\DcsAtc\DcsAtcLang.txt"
Type: files; Name: "{app}\lang.txt"
Type: files; Name: "{app}\modules.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsAtc\DcsAtcModules.txt"
Type: files; Name: "{code:ServerSaved}\Scripts\DcsAtc\DcsAtcModules.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsAtc\DcsAtcOff.txt"
Type: files; Name: "{code:ServerSaved}\Scripts\DcsAtc\DcsAtcOff.txt"
Type: files; Name: "{code:SavedGames}\Kneeboard\ATC-*.png"

[Code]
const ExportLine = 'pcall(function() local l=require(''lfs''); dofile(l.writedir()..[[Scripts\DcsAtcExport.lua]]) end)   -- DCS-ATC';
var Saved, ServerSave, ServerDir: String;
    ServerOnly, TaskSet, CompSet: Boolean;   { ServerOnly: no Saved Games\DCS but a dedicated server -> install there only }

{ Last write time of Logs\dcs.log as FILETIME (0 = no log) }
function LogTime(Dir: String): Int64;
var R: TFindRec;
begin
  Result := 0;
  if FindFirst(Dir + '\Logs\dcs.log', R) then begin
    Result := Int64(R.LastWriteTime.dwHighDateTime) * 4294967296 + R.LastWriteTime.dwLowDateTime;
    FindClose(R);
  end;
end;

{ Saved Games\DCS (bzw. DCS.openbeta, falls nur das existiert oder dessen Logs\dcs.log neuer ist, DCS schreibt es bei jedem Start neu): früher gewählter Ordner (HKCU\Software\DCS-ATC, liest auch die App),
  sonst der echte Ort von Saved Games (Konstante usersavedgames = Known Folder, in Windows verschiebbar) }
function SavedGames(Param: String): String;
var Base, Chosen: String;
begin
  { Windows Saved Games\DCS first (the folder DCS uses, also when moved), the folder chosen earlier only when that is missing }
  if Saved = '' then begin
    Base := ExpandConstant('{usersavedgames}');
    if DirExists(Base + '\DCS.openbeta') and (not DirExists(Base + '\DCS') or (LogTime(Base + '\DCS.openbeta') > LogTime(Base + '\DCS'))) then Saved := Base + '\DCS.openbeta'
    else Saved := Base + '\DCS';
    if not DirExists(Saved) and RegQueryStringValue(HKCU, 'Software\DCS-ATC', 'SavedGames', Chosen) and DirExists(Chosen) then Saved := Chosen;
  end;
  Result := Saved;
end;

{ Dedicated server: previously chosen folder, else DCS.server or (newer server installers) DCS.dcs_serverrelease, DCS.release_server, DCS.openbeta_server }
function ServerSaved(Param: String): String;
var Base: String;
begin
  if ServerSave = '' then
    if not (RegQueryStringValue(HKCU, 'Software\DCS-ATC', 'ServerSavedGames', ServerSave) and DirExists(ServerSave)) then begin
      Base := ExpandConstant('{usersavedgames}');
      if DirExists(Base + '\DCS.server') then ServerSave := Base + '\DCS.server'
      else if DirExists(Base + '\DCS.dcs_serverrelease') then ServerSave := Base + '\DCS.dcs_serverrelease'
      else if DirExists(Base + '\DCS.release_server') then ServerSave := Base + '\DCS.release_server'
      else if DirExists(Base + '\DCS.openbeta_server') then ServerSave := Base + '\DCS.openbeta_server'
      else ServerSave := Base + '\DCS.server';
    end;
  Result := ServerSave;
end;

{ Dedicated server install folder (MissionScripting.lua): previously chosen, registry, else picked on the tasks page }
function ServerDcs(Param: String): String;
begin
  if ServerDir = '' then RegQueryStringValue(HKCU, 'Software\DCS-ATC', 'ServerDcs', ServerDir);
  if ServerDir = '' then RegQueryStringValue(HKCU, 'Software\Eagle Dynamics\DCS World Server', 'Path', ServerDir);
  if ServerDir = '' then RegQueryStringValue(HKCU, 'Software\Eagle Dynamics\DCS World OpenBeta Server', 'Path', ServerDir);
  Result := ServerDir;
end;

function WantServer(): Boolean;
begin
  Result := ServerOnly or WizardIsTaskSelected('server');
end;

function HasClient(): Boolean;
begin
  Result := not ServerOnly;
end;

{ Settings may have changed a module in either direction since the previous setup. }
procedure RestoreModule(S, Id: String);
begin
  if Pos(',' + Id + ',', S) > 0 then WizardSelectComponents(Id)
  else begin
    WizardSelectComponents('!' + Id);
    WizardForm.TypesCombo.ItemIndex := WizardForm.TypesCombo.Items.Count - 1;   { custom is the last type }
  end;
end;

{ Tasks page: preselect only on a server-only PC (player PC with a server folder: default path as before, user ticks the box) }
procedure CurPageChanged(CurPageID: Integer);
var S: AnsiString;
begin
  if (CurPageID = wpSelectComponents) and not CompSet then begin
    CompSet := True;
    if (ExpandConstant('{param:COMPONENTS|unset}') = 'unset') and
       (ExpandConstant('{param:TYPE|unset}') = 'unset') and
       (ExpandConstant('{param:LOADINF|unset}') = 'unset') and
       LoadStringFromFile(ExpandConstant('{app}\modules.txt'), S) then begin
      S := ',' + Lowercase(Trim(S)) + ',';
      { A list from before a module was introduced inherits its initial enabled default. }
      if Pos(',m2,', S) = 0 then S := S + 'jtac,';
      if Pos(',m3,', S) = 0 then S := S + 'center,';
      if Pos(',m4,', S) = 0 then S := S + 'gci,csar,checkride,wingman,mission,';
      RestoreModule(S, 'atc'); RestoreModule(S, 'range'); RestoreModule(S, 'awacs'); RestoreModule(S, 'tanker');
      RestoreModule(S, 'carrier'); RestoreModule(S, 'ai'); RestoreModule(S, 'crew'); RestoreModule(S, 'jtac'); RestoreModule(S, 'center');
      RestoreModule(S, 'gci'); RestoreModule(S, 'csar'); RestoreModule(S, 'checkride'); RestoreModule(S, 'wingman'); RestoreModule(S, 'mission');
      { programmatic selection does not update the type: show "ATC only" when exactly atc + center are left }
      if WizardIsComponentSelected('atc') and WizardIsComponentSelected('center') and not WizardIsComponentSelected('range') and
         not WizardIsComponentSelected('awacs') and not WizardIsComponentSelected('tanker') and not WizardIsComponentSelected('carrier') and
         not WizardIsComponentSelected('ai') and not WizardIsComponentSelected('crew') and not WizardIsComponentSelected('jtac') and
         not WizardIsComponentSelected('gci') and not WizardIsComponentSelected('csar') and not WizardIsComponentSelected('checkride') and
         not WizardIsComponentSelected('wingman') and not WizardIsComponentSelected('mission') then
        WizardForm.TypesCombo.ItemIndex := 1;
    end;
  end;
  if (CurPageID = wpSelectTasks) and not TaskSet then begin
    TaskSet := True;
    if ServerOnly then WizardSelectTasks('server');
  end;
end;

{ Dedicated server chosen: confirm the Saved Games folder (different name with -w), pick the install folder if not in the registry }
function NextButtonClick(CurPageID: Integer): Boolean;
var Dir: String;
begin
  Result := True;
  if (CurPageID = wpSelectTasks) and WantServer() then begin
    Dir := ServerSaved('');
    if BrowseForFolder(CustomMessage('ServerSaved'), Dir, True) then ServerSave := RemoveBackslashUnlessRoot(Dir);
    if not FileExists(ServerDcs('') + '\bin\DCS_server.exe') then begin
      Dir := ExpandConstant('{commonpf64}\Eagle Dynamics');
      if BrowseForFolder(CustomMessage('ServerDcs'), Dir, False) then ServerDir := RemoveBackslashUnlessRoot(Dir);
    end;
  end;
end;

{ nicht gefunden: Ordner wählen lassen (Abbrechen = Setup abbrechen); Saved Games selbst gewählt -> DCS darunter (auch wenn DCS dort noch nie lief).
  Nur ein Dedicated Server auf dem PC (Saved Games\DCS.server o. ä.): nicht fragen, nur dorthin installieren }
function InitializeSetup(): Boolean;
var Dir: String;
begin
  Result := True;
#ifdef Small
  { update setup: the big files must be there from the full setup (folder of the last setup from Inno's uninstall key) }
  if not (RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{6B7E2C1A-4D2F-4E8B-9A11-DC5A7C0A7C01}_is1', 'Inno Setup: App Path', Dir)
          and FileExists(Dir + '\models\ggml-small.en.bin')) then begin
    MsgBox(CustomMessage('NoBase'), mbError, MB_OK);
    Result := False;
    Exit;
  end;
#endif
  ServerOnly := not DirExists(SavedGames('')) and DirExists(ServerSaved(''));
  if not DirExists(SavedGames('')) and not ServerOnly then begin
    Dir := ExpandConstant('{usersavedgames}');
    Result := BrowseForFolder(CustomMessage('NoDcs'), Dir, False);
    if Result then begin
      Dir := RemoveBackslashUnlessRoot(Dir);
      if not DirExists(Dir + '\Config') and (Pos('DCS', Uppercase(ExtractFileName(Dir))) <> 1) then Dir := Dir + '\DCS';
      Saved := Dir;
    end;
  end;
end;

{ Export.lua: own aircraft (position, AoA for the LSO) to the app. Append if missing; uninstall: remove the line again }
procedure ExportLua(Add: Boolean);
var F: String; S: AnsiString; L, Keep: TArrayOfString; i, n: Integer;
begin
  F := SavedGames('') + '\Scripts\Export.lua';
  if Add then begin
    if not (LoadStringFromFile(F, S) and (Pos('DcsAtcExport', S) > 0)) then
      SaveStringToFile(F, #13#10 + ExportLine + #13#10, True);
  end else if LoadStringsFromFile(F, L) then begin
    n := 0;
    SetArrayLength(Keep, GetArrayLength(L));
    for i := 0 to GetArrayLength(L) - 1 do
      if Pos('DcsAtcExport', L[i]) = 0 then begin Keep[n] := L[i]; n := n + 1; end;
    if n < GetArrayLength(L) then begin
      SetArrayLength(Keep, n);
      SaveStringsToUTF8FileWithoutBOM(F, Keep, False);   { UTF-8 without BOM: Lua cannot handle a BOM }
    end;
  end;
end;

{ Warbirds (WWII) stage 7: leftovers of the community addon DCS-ATC-WWII (boatmpls), exact names only. Runs before the files are copied (the full setup brings its own ffmpeg.exe, the update setup does not).
  The addon patched DcsAtc.exe (replaced by this setup), wrapped ffmpeg (stock copy restored), and its root charts-warbirds.jsonc would win over charts\charts-warbirds.jsonc (root is read first). Settings (config.jsonc, DcsAtcOptions.lua) stay. }
procedure CleanAddonSaved(Dir: String);
begin
  if FileExists(Dir + '\Scripts\DcsAtc\DcsAtcWarbirds.lua') then begin   { the .bak files are the addon's backups only if its script is there }
    DeleteFile(Dir + '\Scripts\DcsAtc\DcsAtcMission.lua.bak');
    DeleteFile(Dir + '\Scripts\DcsAtc\DcsAtcWing.lua.bak');
    DeleteFile(Dir + '\Scripts\Hooks\DcsAtcHook.lua.bak');
  end;
  DeleteFile(Dir + '\Scripts\DcsAtc\DcsAtcWarbirds.lua');
  DeleteFile(Dir + '\Scripts\DcsAtc\DcsAtcWarbirdsWing.lua');
  DeleteFile(Dir + '\Kneeboard\ATC-1-Radio.png');
  DeleteFile(Dir + '\Kneeboard\ATC-2-Flight.png');
  DeleteFile(Dir + '\Kneeboard\ATC-3-Voice.png');
end;

procedure CleanAddonTemp(Dir: String);
begin
  DeleteFile(Dir + '\DcsAtc-WwiiAudio.flag');
  DeleteFile(Dir + '\DcsAtc-WarbirdsBanner.txt');
  DeleteFile(Dir + '\DcsAtc-WarbirdsCrew.txt');
  DeleteFile(Dir + '\DcsAtc-WarbirdsCrystals.txt');
  DeleteFile(Dir + '\DcsAtc-WarbirdsGround.txt');
end;

procedure CleanAddon();
var App, Ff, T: String;
begin
  App := ExpandConstant('{app}');
  if FileExists(App + '\DcsAtcWarbirds.dll') or FileExists(App + '\Install-WarbirdsMod.ps1') then begin   { Install.bat, Uninstall.bat and manual-art are generic names: only with the addon next to them }
    DeleteFile(App + '\Install.bat');
    DeleteFile(App + '\Uninstall.bat');
    DelTree(App + '\manual-art', True, True, True);
  end;
  DeleteFile(App + '\Install-WarbirdsMod.ps1');
  DeleteFile(App + '\DcsAtcWarbirds.dll');
  DeleteFile(App + '\FfmpegWarbirds.exe');
  DeleteFile(App + '\DcsAtc.exe.bak');
  DeleteFile(App + '\charts-warbirds.jsonc');
  DeleteFile(App + '\Warbirds_Pilot_Manual_1944.html');
  DelTree(App + '\warbirds-kneeboard', True, True, True);
  Ff := App + '\tools\ffmpeg';
  if FileExists(Ff + '\ffmpeg-stock.exe') and FileCopy(Ff + '\ffmpeg-stock.exe', Ff + '\ffmpeg.exe', False) then DeleteFile(Ff + '\ffmpeg-stock.exe');
  if DirExists(SavedGames('')) then CleanAddonSaved(SavedGames(''));
  if DirExists(ServerSaved('')) then CleanAddonSaved(ServerSaved(''));
  T := GetEnv('TEMP');
  if T <> '' then begin
    CleanAddonTemp(T);
    CleanAddonTemp(T + '\DCS');
    CleanAddonTemp(T + '\DCS.openbeta');
  end;
end;

{ App path for the DCS hook (starts DcsAtc.exe with every mission); language and modules for the app (lang.txt, modules.txt) and F10 menu (DcsAtcLang.txt, DcsAtcModules.txt) }
procedure CurStepChanged(CurStep: TSetupStep);
var Mods: String;
begin
  if CurStep = ssInstall then CleanAddon();
  if CurStep = ssPostInstall then begin
    Mods := WizardSelectedComponents(False) + ',m2,m3,m4';   { m2 = list knows jtac, m3 = list knows center, m4 = list knows gci/csar/checkride/wingman/mission (see CurPageChanged) }
    if HasClient() then begin
      ForceDirectories(SavedGames('') + '\Scripts\DcsAtc');
      SaveStringToFile(SavedGames('') + '\Scripts\DcsAtc\DcsAtcPath.txt', ExpandConstant('{app}\DcsAtc.exe'), False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsAtc\DcsAtcVersion.txt', '{#AppVer}', False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsAtc\DcsAtcLang.txt', ActiveLanguage, False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsAtc\DcsAtcModules.txt', Mods, False);
      ExportLua(True);
    end;
    if WantServer() then begin   { Dedicated server: the hook starts the app with every server mission }
      ForceDirectories(ServerSaved('') + '\Scripts\DcsAtc');
      SaveStringToFile(ServerSaved('') + '\Scripts\DcsAtc\DcsAtcPath.txt', ExpandConstant('{app}\DcsAtc.exe'), False);
      SaveStringToFile(ServerSaved('') + '\Scripts\DcsAtc\DcsAtcVersion.txt', '{#AppVer}', False);
      SaveStringToFile(ServerSaved('') + '\Scripts\DcsAtc\DcsAtcLang.txt', ActiveLanguage, False);
      SaveStringToFile(ServerSaved('') + '\Scripts\DcsAtc\DcsAtcModules.txt', Mods, False);
    end;
    SaveStringToFile(ExpandConstant('{app}\lang.txt'), ActiveLanguage, False);
    SaveStringToFile(ExpandConstant('{app}\modules.txt'), Mods, False);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then ExportLua(False);
end;
