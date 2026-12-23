; DCS Theatre Control Installer (Inno Setup 6). Bauen: installer\build.cmd -> dist\DCS-Theatre-Control-Setup.exe und (ISCC /DSmall) dist\DCS-Theatre-Control-Update-Setup.exe
; Small: update setup without the big files (models, tools) for the update from the app; only over an existing installation.
; installer\manifest.ps1 reads the big files from the block "#ifndef Small" in [Files].
#define AppVer "1.0.0"
#define Src ".."

[Setup]
AppId={{6B7E2C1A-4D2F-4E8B-9A11-DC5A7C0A7C01}
AppName=DCS Theatre Control
AppVersion={#AppVer}
AppPublisher=DCS Theatre Control
DefaultDirName={localappdata}\Programs\DCS Theatre Control
DefaultGroupName=DCS Theatre Control
; An installation from before the rename (DCS-ATC) stays in its folder: config, charts and logbook live there and the old app's updater restarts the app from that path. Only new installations use the default folder.
UsePreviousAppDir=yes
; The Start menu group switches to the new name on upgrade (the old group is removed in [InstallDelete])
UsePreviousGroup=no
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir={#Src}\dist
#ifdef Small
OutputBaseFilename=DCS-Theatre-Control-Update-Setup
#else
OutputBaseFilename=DCS-Theatre-Control-Setup
#endif
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
; Own icons (#35): installer\icons, the .svg beside each .ico is its source
SetupIconFile={#Src}\installer\icons\app.ico
UninstallDisplayName=DCS Theatre Control
UninstallDisplayIcon={app}\DcsTheatreControl.exe
; The user picks the language at start (preselected: Windows language); it also sets the language of the app and the F10 menu (lang.txt, DcsTheatreControlLang.txt)
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=yes

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
de.SelectComponentsLabel2=Wähle die gewünschten Komponenten. Jedes Modul lässt sich auch später in der App unter Einstellungen -> Module abschalten. Klicke auf Weiter.
en.SelectComponentsLabel2=Select the components you want. Every module can also be switched off later in the app under Settings -> Modules. Click Next to continue.

[CustomMessages]
de.IconStart=DCS Theatre Control starten
en.IconStart=Start DCS Theatre Control
de.IconKeys=Tasten festlegen (Funkrad, Push-to-Talk)
en.IconKeys=Set keys (radio wheel, push-to-talk)
de.IconConfig=Einstellungen (Rufzeichen, Lautstärke, Funk)
en.IconConfig=Settings (callsign, volume, radio)
de.IconDesktop=DCS Theatre Control Einstellungen
en.IconDesktop=DCS Theatre Control Settings
de.IconCharts=Verfahrens-Editor (Meldepunkte, Routen)
en.IconCharts=Chart editor (reporting points, routes)
de.IconOptions=Bodenpersonal (Standard)
en.IconOptions=Ground crew (default)
de.IconRepair=Nach DCS-Update reparieren
en.IconRepair=Repair after DCS update
de.IconReadme=Liesmich
en.IconReadme=Readme
de.IconUninstall=DCS Theatre Control deinstallieren
en.IconUninstall=Uninstall DCS Theatre Control
de.RunPatch=DCS: MissionScripting.lua und autoexec.lua anpassen (Admin-Abfrage) ...
en.RunPatch=DCS: patching MissionScripting.lua and autoexec.lua (admin prompt) ...
de.RunKeys=Tasten festlegen (Funkrad, Push-to-Talk – Tastatur oder HOTAS)
en.RunKeys=Set keys (radio wheel, push-to-talk – keyboard or HOTAS)
de.RunSettings=Einstellungen öffnen (neue Optionen ansehen)
en.RunSettings=Open settings (see the new options)
de.RunSettings=Einstellungen öffnen (Rufzeichen, Stimmen, Funk, VR, Höhenmesser)
en.RunSettings=Open settings (callsign, voices, radio, VR, altimeter)
de.NoBase=Dieses Update-Setup enthält keine Sprachmodelle und Stimmen und braucht eine vorhandene DCS-Theatre-Control-Installation. Bitte DCS-Theatre-Control-Setup.exe aus DCS-Theatre-Control.zip verwenden.
en.NoBase=This update setup has no speech models and voices and needs an existing DCS Theatre Control installation. Please use DCS-Theatre-Control-Setup.exe from DCS-Theatre-Control.zip.
de.NoDcs=Saved Games\DCS wurde nicht gefunden. Bitte deinen DCS-Ordner in Saved Games wählen (enthält Config und Scripts):
en.NoDcs=Saved Games\DCS was not found. Please select your DCS folder in Saved Games (contains Config and Scripts):
de.TaskDesktop=Desktop-Symbol für die Einstellungen
en.TaskDesktop=Desktop icon for the settings
de.TaskServer=Dedicated Server (DCS_server.exe auf diesem PC): Hook und Missionsskript auch in die Saved-Games-Ordner gewählter Server-Instanzen, MissionScripting.lua des Servers anpassen
en.TaskServer=Dedicated server (DCS_server.exe on this PC): hook and mission script also into the Saved Games folders of chosen server instances, patch the server's MissionScripting.lua
de.ServerSaved=Saved-Games-Ordner einer Server-Instanz (z. B. DCS.server, DCS.dcs_serverrelease oder der Name nach -w):
en.ServerSaved=Saved Games folder of a server instance (e.g. DCS.server, DCS.dcs_serverrelease or the name after -w):
de.InstCaption=Server-Instanzen
en.InstCaption=Server instances
de.InstDesc=In welchen Saved-Games-Ordnern soll DCS Theatre Control laufen?
en.InstDesc=Which Saved Games folders should run DCS Theatre Control?
de.InstSub=Jede Instanz des Dedicated Servers hat einen eigenen Saved-Games-Ordner (Startparameter -w <Name>). Angehakt: Hook und Missionsskript werden dort eingerichtet. Abgewählt: DCS Theatre Control wird dort entfernt (deine DcsTheatreControlOptions.lua bleibt).
en.InstSub=Each instance of the dedicated server has its own Saved Games folder (start parameter -w <name>). Ticked: hook and mission script are set up there. Unticked: DCS Theatre Control is removed there (your DcsTheatreControlOptions.lua stays).
de.InstAdd=Ordner hinzufügen ...
en.InstAdd=Add folder ...
de.InstNone=Bitte mindestens eine Server-Instanz anhaken oder unter "Aufgaben" den Dedicated Server abwählen.
en.InstNone=Please tick at least one server instance, or untick the dedicated server under "Tasks".
de.InstFail=Server-Instanzen konnten nicht eingerichtet werden (PowerShell, Code %1). Setup bitte erneut ausführen.
en.InstFail=Could not set up the server instances (PowerShell, code %1). Please run the setup again.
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
de.CompMission=Missionsskripte (DCSTC.say, DCSTC_CONFIG)
en.CompMission=Mission scripts (DCSTC.say, DCSTC_CONFIG)
de.CompOcs=Aufträge / Operation Command Service (Aufgabenzonen "TASK ..." der Mission)
en.CompOcs=Tasking / Operation Command Service (the mission's "TASK ..." zones)

[Types]
Name: "full"; Description: "{cm:TypeFull}"
Name: "atc"; Description: "{cm:TypeAtc}"
Name: "custom"; Description: "{cm:TypeCustom}"; Flags: iscustom

; Modules: all files are always installed (same voices and models), the choice goes to modules.txt (app) and DcsTheatreControlModules.txt (F10 menu); the settings window changes it later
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
Name: "ocs"; Description: "{cm:CompOcs}"; Types: full custom

[Files]
Source: "{#Src}\tmp\sc\DcsTheatreControl.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\installer\config.jsonc"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "{#Src}\installer\LIESMICH.txt"; DestDir: "{app}"; Languages: de; Flags: ignoreversion isreadme
Source: "{#Src}\installer\README.txt"; DestDir: "{app}"; Languages: en; Flags: ignoreversion isreadme
Source: "{#Src}\installer\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\charts\caucasus.jsonc"; DestDir: "{app}\charts"; Flags: ignoreversion
Source: "{#Src}\charts\charts-warbirds.jsonc"; DestDir: "{app}\charts"; Flags: ignoreversion
Source: "{#Src}\kneeboard\warbirds\*.png"; DestDir: "{app}\kneeboard\warbirds"; Flags: ignoreversion
Source: "{#Src}\docs\warbirds\*"; DestDir: "{app}\docs\warbirds"; Flags: ignoreversion recursesubdirs
; Transition aid: the updater of an installed DCS-ATC starts {app}\DcsAtc.exe --settings after the silent setup. Same exe under the old name, only when an old-name exe is there (not for fresh installations)
Source: "{#Src}\tmp\sc\DcsTheatreControl.exe"; DestDir: "{app}"; DestName: "DcsAtc.exe"; Check: OldExeThere; Flags: ignoreversion
Source: "{#Src}\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Src}\mod\DcsTheatreControl-Patch.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\airfields.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\installer\icons\*.ico"; DestDir: "{app}\icons"; Flags: ignoreversion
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
Source: "{#Src}\mod\Scripts\Hooks\DcsTheatreControlHook.lua"; DestDir: "{code:SavedGames}\Scripts\Hooks"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua"; DestDir: "{code:SavedGames}\Scripts\DcsTheatreControl"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsTheatreControl\DcsTheatreControlWing.lua"; DestDir: "{code:SavedGames}\Scripts\DcsTheatreControl"; Check: HasClient; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua"; DestDir: "{code:SavedGames}\Scripts\DcsTheatreControl"; Check: HasClient; Flags: onlyifdoesntexist uninsneveruninstall
; Own-aircraft telemetry (AoA for the LSO); Export.lua includes it via pcall
Source: "{#Src}\export\DcsTheatreControlExport.lua"; DestDir: "{code:SavedGames}\Scripts"; Check: HasClient; Flags: ignoreversion
; Dedicated server: hook and mission script for its instances (no Export.lua: no own aircraft). DcsTheatreControl-Server.ps1 copies them into each chosen Saved Games folder (CurStepChanged)
Source: "{#Src}\mod\DcsTheatreControl-Server.ps1"; DestDir: "{app}"; Flags: ignoreversion
; #98: switched off with a clean DCS installation (settings window), files wait in {app}\dcs-off
Source: "{#Src}\mod\DcsTheatreControl-Off.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\Hooks\DcsTheatreControlHook.lua"; DestDir: "{app}\server"; Check: WantServer; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua"; DestDir: "{app}\server"; Check: WantServer; Flags: ignoreversion
Source: "{#Src}\mod\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua"; DestDir: "{app}\server"; Check: WantServer; Flags: ignoreversion

[Tasks]
Name: "server"; Description: "{cm:TaskServer}"; Flags: unchecked
Name: "desktopicon"; Description: "{cm:TaskDesktop}"; Flags: unchecked

[Registry]
; Location of Saved Games\DCS for the app (language switch), reinstall and uninstall
Root: HKCU; Subkey: "Software\DCS Theatre Control"; ValueType: string; ValueName: "SavedGames"; ValueData: "{code:SavedGames}"; Flags: uninsdeletekey
; Dedicated server: Saved Games of the first instance (app fallback without the hook's report), all instances (setup, uninstall, settings window) and install folder (DcsTheatreControl-Patch.ps1, also "Nach DCS-Update reparieren")
Root: HKCU; Subkey: "Software\DCS Theatre Control"; ValueType: string; ValueName: "ServerSavedGames"; ValueData: "{code:ServerSaved}"; Check: WantServer
Root: HKCU; Subkey: "Software\DCS Theatre Control"; ValueType: string; ValueName: "ServerInstances"; ValueData: "{code:InstList}"; Check: WantServer
Root: HKCU; Subkey: "Software\DCS Theatre Control"; ValueType: string; ValueName: "ServerDcs"; ValueData: "{code:ServerDcs}"; Check: WantServer

[Icons]
Name: "{group}\{cm:IconStart}"; Filename: "{app}\DcsTheatreControl.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:IconKeys}"; Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--keys"; WorkingDir: "{app}"; IconFilename: "{app}\icons\keys.ico"
Name: "{group}\{cm:IconConfig}"; Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--settings"; WorkingDir: "{app}"; IconFilename: "{app}\icons\settings.ico"
Name: "{group}\{cm:IconCharts}"; Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--charts"; WorkingDir: "{app}"; IconFilename: "{app}\icons\charts.ico"
Name: "{autodesktop}\{cm:IconDesktop}"; Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{group}\{cm:IconOptions}"; Filename: "notepad.exe"; Parameters: """{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua"""; IconFilename: "{app}\icons\crew.ico"
Name: "{group}\{cm:IconRepair}"; Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsTheatreControl-Patch.ps1"" -Pause"; IconFilename: "{app}\icons\repair.ico"
Name: "{group}\{cm:IconReadme}"; Filename: "{app}\LIESMICH.txt"; IconFilename: "{app}\icons\readme.ico"; Languages: de
Name: "{group}\{cm:IconReadme}"; Filename: "{app}\README.txt"; IconFilename: "{app}\icons\readme.ico"; Languages: en
Name: "{group}\{cm:IconUninstall}"; Filename: "{uninstallexe}"

[InstallDelete]
; Language switch via reinstall: remove shortcuts of the other language
Type: files; Name: "{group}\*.lnk"
; Upgrade from DCS-ATC: old Start menu group, old desktop shortcuts, old patch script
Type: filesandordirs; Name: "{userprograms}\DCS-ATC"
Type: files; Name: "{autodesktop}\DCS-ATC Einstellungen.lnk"
Type: files; Name: "{autodesktop}\DCS-ATC Settings.lnk"
Type: files; Name: "{app}\DcsAtc-Patch.ps1"

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsTheatreControl-Patch.ps1"""; Verb: "runas"; Flags: shellexec waituntilterminated runhidden; StatusMsg: "{cm:RunPatch}"
Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--keys"; WorkingDir: "{app}"; Description: "{cm:RunKeys}"; Check: HasClient; Flags: postinstall waituntilterminated skipifsilent
Filename: "{app}\DcsTheatreControl.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Description: "{cm:RunSettings}"; Flags: postinstall nowait skipifsilent

[UninstallRun]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\DcsTheatreControl-Patch.ps1"" -Remove"; Verb: "runas"; Flags: shellexec waituntilterminated runhidden; RunOnceId: "DcsTheatreControlUnpatch"

[UninstallDelete]
Type: filesandordirs; Name: "{app}\tmp"
Type: filesandordirs; Name: "{app}\dcs-off"
Type: files; Name: "{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlPath.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlLang.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlVersion.txt"
Type: files; Name: "{app}\lang.txt"
Type: files; Name: "{app}\modules.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlModules.txt"
Type: files; Name: "{code:SavedGames}\Scripts\DcsTheatreControl\DcsTheatreControlOff.txt"
Type: files; Name: "{code:SavedGames}\Kneeboard\ATC-*.png"
; Leftovers under the DCS-ATC names (the old Saved Games files are removed in code, see CurUninstallStepChanged)
Type: files; Name: "{app}\DcsAtc.exe"
Type: filesandordirs; Name: "{userprograms}\DCS-ATC"
Type: files; Name: "{autodesktop}\DCS-ATC Einstellungen.lnk"
Type: files; Name: "{autodesktop}\DCS-ATC Settings.lnk"

[Code]
const ExportLine = 'pcall(function() local l=require(''lfs''); dofile(l.writedir()..[[Scripts\DcsTheatreControlExport.lua]]) end)   -- DCS Theatre Control';
var Saved, ServerSave, ServerDir, InstOld: String;   { InstOld: server instances of the previous setup (| list), deselected ones lose the files }
    InstPage: TInputOptionWizardPage;
    ServerOnly, TaskSet, CompSet, OldExe: Boolean;   { ServerOnly: no Saved Games\DCS but a dedicated server -> install there only; OldExe: DcsAtc.exe existed in the app folder before this setup copied files }

{ Value of HKCU\Software\DCS Theatre Control, else of the key from before the rename (HKCU\Software\DCS-ATC) }
function RegStr(Name: String; var Value: String): Boolean;
begin
  Result := RegQueryStringValue(HKCU, 'Software\DCS Theatre Control', Name, Value) or RegQueryStringValue(HKCU, 'Software\DCS-ATC', Name, Value);
end;

{ Check for the DcsAtc.exe copy in [Files] }
function OldExeThere(): Boolean;
begin
  Result := OldExe;
end;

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

{ Saved Games\DCS (bzw. DCS.openbeta, falls nur das existiert oder dessen Logs\dcs.log neuer ist, DCS schreibt es bei jedem Start neu): früher gewählter Ordner (HKCU\Software\DCS Theatre Control, liest auch die App),
  sonst der echte Ort von Saved Games (Konstante usersavedgames = Known Folder, in Windows verschiebbar) }
function SavedGames(Param: String): String;
var Base, Chosen: String;
begin
  { Windows Saved Games\DCS first (the folder DCS uses, also when moved), the folder chosen earlier only when that is missing }
  if Saved = '' then begin
    Base := ExpandConstant('{usersavedgames}');
    if DirExists(Base + '\DCS.openbeta') and (not DirExists(Base + '\DCS') or (LogTime(Base + '\DCS.openbeta') > LogTime(Base + '\DCS'))) then Saved := Base + '\DCS.openbeta'
    else Saved := Base + '\DCS';
    if not DirExists(Saved) and RegStr('SavedGames', Chosen) and DirExists(Chosen) then Saved := Chosen;
  end;
  Result := Saved;
end;

{ Dedicated server, first guess: previously chosen folder, else DCS.server or (newer server installers) DCS.dcs_serverrelease, DCS.release_server, DCS.openbeta_server }
function DefaultServer(): String;
var Base: String;
begin
  if ServerSave = '' then
    if not (RegStr('ServerSavedGames', ServerSave) and DirExists(ServerSave)) then begin
      Base := ExpandConstant('{usersavedgames}');
      if DirExists(Base + '\DCS.server') then ServerSave := Base + '\DCS.server'
      else if DirExists(Base + '\DCS.dcs_serverrelease') then ServerSave := Base + '\DCS.dcs_serverrelease'
      else if DirExists(Base + '\DCS.release_server') then ServerSave := Base + '\DCS.release_server'
      else if DirExists(Base + '\DCS.openbeta_server') then ServerSave := Base + '\DCS.openbeta_server'
      else ServerSave := Base + '\DCS.server';
    end;
  Result := ServerSave;
end;

{ Ticked server instances, separated by | (forum: Killg0re NL, several instances with -w <name>) }
function InstList(Param: String): String;
var i: Integer;
begin
  Result := '';
  if InstPage <> nil then
    for i := 0 to InstPage.CheckListBox.Items.Count - 1 do
      if InstPage.Values[i] then begin
        if Result <> '' then Result := Result + '|';
        Result := Result + InstPage.CheckListBox.Items[i];
      end;
end;

{ Saved Games of the dedicated server: the first ticked instance, before the page exists the first guess }
function ServerSaved(Param: String): String;
var L: String;
begin
  L := InstList('');
  if Pos('|', L) > 0 then L := Copy(L, 1, Pos('|', L) - 1);
  if L <> '' then Result := L else Result := DefaultServer();
end;

{ Dedicated server install folder (MissionScripting.lua): previously chosen, registry, else picked on the tasks page }
function ServerDcs(Param: String): String;
begin
  if ServerDir = '' then RegStr('ServerDcs', ServerDir);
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
      if Pos(',m5,', S) = 0 then S := S + 'ocs,';
      RestoreModule(S, 'atc'); RestoreModule(S, 'range'); RestoreModule(S, 'awacs'); RestoreModule(S, 'tanker');
      RestoreModule(S, 'carrier'); RestoreModule(S, 'ai'); RestoreModule(S, 'crew'); RestoreModule(S, 'jtac'); RestoreModule(S, 'center');
      RestoreModule(S, 'gci'); RestoreModule(S, 'csar'); RestoreModule(S, 'checkride'); RestoreModule(S, 'wingman'); RestoreModule(S, 'mission'); RestoreModule(S, 'ocs');
      { programmatic selection does not update the type: show "ATC only" when exactly atc + center are left }
      if WizardIsComponentSelected('atc') and WizardIsComponentSelected('center') and not WizardIsComponentSelected('range') and
         not WizardIsComponentSelected('awacs') and not WizardIsComponentSelected('tanker') and not WizardIsComponentSelected('carrier') and
         not WizardIsComponentSelected('ai') and not WizardIsComponentSelected('crew') and not WizardIsComponentSelected('jtac') and
         not WizardIsComponentSelected('gci') and not WizardIsComponentSelected('csar') and not WizardIsComponentSelected('checkride') and
         not WizardIsComponentSelected('wingman') and not WizardIsComponentSelected('mission') and not WizardIsComponentSelected('ocs') then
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
  if (InstPage <> nil) and (CurPageID = InstPage.ID) then begin
    if InstList('') = '' then begin
      MsgBox(CustomMessage('InstNone'), mbError, MB_OK);
      Result := False;
      Exit;
    end;
    if not FileExists(ServerDcs('') + '\bin\DCS_server.exe') then begin
      Dir := ExpandConstant('{commonpf64}\Eagle Dynamics');
      if BrowseForFolder(CustomMessage('ServerDcs'), Dir, False) then ServerDir := RemoveBackslashUnlessRoot(Dir);
    end;
  end;
end;

function InstIndex(Dir: String): Integer;
var i: Integer;
begin
  Result := -1;
  for i := 0 to InstPage.CheckListBox.Items.Count - 1 do
    if CompareText(InstPage.CheckListBox.Items[i], Dir) = 0 then Result := i;
end;

{ Instance on the page (once), ticked or not }
procedure AddInst(Dir: String; Tick: Boolean);
var i: Integer;
begin
  Dir := RemoveBackslashUnlessRoot(Trim(Dir));
  if Dir = '' then Exit;
  i := InstIndex(Dir);
  if i < 0 then i := InstPage.Add(Dir);
  if Tick then InstPage.Values[i] := True;
end;

procedure InstAddClick(Sender: TObject);
var Dir: String;
begin
  Dir := ExpandConstant('{usersavedgames}');
  if BrowseForFolder(CustomMessage('ServerSaved'), Dir, True) then AddInst(Dir, True);
end;

{ Server instances page: the previous setup's instances (ticked), every Saved Games\DCS* folder of a server (Config\serverSettings.lua or "server" in the name, unticked),
  the first guess (ticked on an update from before the page, server task already set, or a server-only PC). Silent setups keep the previous choice. }
procedure InitializeWizard();
var Base, L, D: String; R: TFindRec; B: TNewButton; Any: Boolean;
begin
  InstPage := CreateInputOptionPage(wpSelectTasks, CustomMessage('InstCaption'), CustomMessage('InstDesc'), CustomMessage('InstSub'), False, False);
  if RegStr('ServerInstances', InstOld) then begin
    L := InstOld;
    while L <> '' do begin
      if Pos('|', L) > 0 then begin D := Copy(L, 1, Pos('|', L) - 1); Delete(L, 1, Pos('|', L)); end
      else begin D := L; L := ''; end;
      AddInst(D, True);
    end;
  end else if RegStr('ServerSavedGames', D) then InstOld := D;   { installation from before the page: its one folder }
  Any := InstList('') <> '';
  if not Any then AddInst(DefaultServer(), True);
  Base := ExpandConstant('{usersavedgames}');
  if FindFirst(Base + '\DCS*', R) then begin
    try
      repeat
        if (R.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0) and (CompareText(R.Name, 'DCS') <> 0) and (CompareText(R.Name, 'DCS.openbeta') <> 0) and
           (FileExists(Base + '\' + R.Name + '\Config\serverSettings.lua') or (Pos('SERVER', Uppercase(R.Name)) > 0)) then AddInst(Base + '\' + R.Name, False);
      until not FindNext(R);
    finally
      FindClose(R);
    end;
  end;
  B := TNewButton.Create(InstPage);
  B.Parent := InstPage.Surface;
  B.Caption := CustomMessage('InstAdd');
  B.Width := ScaleX(140);
  B.Height := ScaleY(23);
  InstPage.CheckListBox.Height := InstPage.Surface.Height - InstPage.CheckListBox.Top - B.Height - ScaleY(8);
  B.Top := InstPage.CheckListBox.Top + InstPage.CheckListBox.Height + ScaleY(8);
  B.Left := InstPage.CheckListBox.Left;
  B.OnClick := @InstAddClick;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (InstPage <> nil) and (PageID = InstPage.ID) and not WantServer();
end;

{ DcsTheatreControl-Server.ps1: files into the ticked instances, out of the deselected ones (Remove) }
procedure ServerFiles(Install, Remove, Mods: String; Quiet: Boolean);
var Rc: Integer;
begin
  if (Install = '') and (Remove = '') then Exit;
  if not Exec('powershell.exe', '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\DcsTheatreControl-Server.ps1') + '" -App "' + ExpandConstant('{app}') +
              '" -Install "' + Install + '" -Remove "' + Remove + '" -Lang ' + ActiveLanguage + ' -Modules "' + Mods + '" -Version "{#AppVer}"', '', SW_HIDE, ewWaitUntilTerminated, Rc) or (Rc <> 0) then begin
    Log('DcsTheatreControl-Server.ps1: ' + IntToStr(Rc));
    if not Quiet then SuppressibleMsgBox(FmtMessage(CustomMessage('InstFail'), [IntToStr(Rc)]), mbError, MB_OK, IDOK);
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
  ServerOnly := not DirExists(SavedGames('')) and DirExists(DefaultServer());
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

{ Export.lua: own aircraft (position, AoA for the LSO) to the app. Append if missing; uninstall: remove the line again.
  The line from before the rename (DcsAtcExport) is removed in both cases. }
procedure ExportLua(Add: Boolean);
var F: String; S: AnsiString; L, Keep: TArrayOfString; i, n: Integer;
begin
  F := SavedGames('') + '\Scripts\Export.lua';
  if LoadStringsFromFile(F, L) then begin
    n := 0;
    SetArrayLength(Keep, GetArrayLength(L));
    for i := 0 to GetArrayLength(L) - 1 do
      if (Pos('DcsAtcExport', L[i]) = 0) and (Add or (Pos('DcsTheatreControlExport', L[i]) = 0)) then begin Keep[n] := L[i]; n := n + 1; end;
    if n < GetArrayLength(L) then begin
      SetArrayLength(Keep, n);
      SaveStringsToUTF8FileWithoutBOM(F, Keep, False);   { UTF-8 without BOM: Lua cannot handle a BOM }
    end;
  end;
  if Add then
    if not (LoadStringFromFile(F, S) and (Pos('DcsTheatreControlExport', S) > 0)) then
      SaveStringToFile(F, #13#10 + ExportLine + #13#10, True);
end;

procedure MoveUserFile(Src, Dst: String);
begin
  if FileExists(Src) and not FileExists(Dst) then begin
    ForceDirectories(ExtractFilePath(Dst));
    if not RenameFile(Src, Dst) then
      if FileCopy(Src, Dst, True) then DeleteFile(Src);
  end;
end;

{ Files of a DCS-ATC installation (before the rename) in a Saved Games folder, exact names only. Install (MoveUser): first move the user's files
  DcsAtcOptions.lua (the new one is onlyifdoesntexist, so the old one must be in place first) and DcsAtcOff.txt (mod switched off in Settings), unless the new file exists;
  uninstall: only what is left over. Scripts\DcsAtc goes only if empty. }
procedure RemoveOldSaved(Dir: String; MoveUser: Boolean);
var OldD, NewD: String;
begin
  OldD := Dir + '\Scripts\DcsAtc';
  NewD := Dir + '\Scripts\DcsTheatreControl';
  if MoveUser then begin
    MoveUserFile(OldD + '\DcsAtcOptions.lua', NewD + '\DcsTheatreControlOptions.lua');
    MoveUserFile(OldD + '\DcsAtcOff.txt', NewD + '\DcsTheatreControlOff.txt');
  end;
  DeleteFile(Dir + '\Scripts\Hooks\DcsAtcHook.lua');
  DeleteFile(Dir + '\Scripts\DcsAtcExport.lua');
  DeleteFile(OldD + '\DcsAtcMission.lua');
  DeleteFile(OldD + '\DcsAtcWing.lua');
  DeleteFile(OldD + '\DcsAtcPath.txt');
  DeleteFile(OldD + '\DcsAtcVersion.txt');
  DeleteFile(OldD + '\DcsAtcLang.txt');
  DeleteFile(OldD + '\DcsAtcModules.txt');
  DeleteFile(OldD + '\DcsAtcOff.txt');
  RemoveDir(OldD);
end;

procedure RemoveOldSavedAll(L: String; MoveUser: Boolean);
var D: String;
begin
  while L <> '' do begin
    if Pos('|', L) > 0 then begin D := Copy(L, 1, Pos('|', L) - 1); Delete(L, 1, Pos('|', L)); end
    else begin D := L; L := ''; end;
    if DirExists(D) then RemoveOldSaved(D, MoveUser);
  end;
end;

{ Registry from before the rename: take over values the new key does not have (server paths when the server task is not ticked), then delete the old key }
procedure MoveOldRegistry();
var Name, V, Tmp: String; i: Integer;
begin
  for i := 0 to 2 do begin
    case i of
      0: Name := 'SavedGames';
      1: Name := 'ServerSavedGames';
    else Name := 'ServerDcs';
    end;
    if RegQueryStringValue(HKCU, 'Software\DCS-ATC', Name, V) and not RegQueryStringValue(HKCU, 'Software\DCS Theatre Control', Name, Tmp) then
      RegWriteStringValue(HKCU, 'Software\DCS Theatre Control', Name, V);
  end;
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\DCS-ATC');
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
  if WantServer() and DirExists(ServerSaved('')) then CleanAddonSaved(ServerSaved(''));
  T := GetEnv('TEMP');
  if T <> '' then begin
    CleanAddonTemp(T);
    CleanAddonTemp(T + '\DCS');
    CleanAddonTemp(T + '\DCS.openbeta');
  end;
end;

{ App path for the DCS hook (starts DcsTheatreControl.exe with every mission); language and modules for the app (lang.txt, modules.txt) and F10 menu (DcsTheatreControlLang.txt, DcsTheatreControlModules.txt) }
procedure CurStepChanged(CurStep: TSetupStep);
var Mods: String; Rc: Integer;
begin
  if CurStep = ssInstall then begin
    OldExe := FileExists(ExpandConstant('{app}\DcsAtc.exe'));   { before the files are copied: decides the DcsAtc.exe copy }
    CleanAddon();   { before RemoveOldSaved: looks for the addon's files in Scripts\DcsAtc }
    if HasClient() and DirExists(ExpandConstant('{app}\dcs-off')) then begin   { #98: setup while switched off = on again; the user's options come back, the rest is installed new }
      MoveUserFile(ExpandConstant('{app}\dcs-off\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua'), SavedGames('') + '\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua');
      DelTree(ExpandConstant('{app}\dcs-off'), True, True, True);
    end;
    if HasClient() then RemoveOldSaved(SavedGames(''), True);
    if WantServer() then RemoveOldSavedAll(InstList(''), True);
  end;
  if CurStep = ssPostInstall then begin
    MoveOldRegistry();
    Mods := WizardSelectedComponents(False) + ',m2,m3,m4,m5';   { m2 = list knows jtac, m3 = list knows center, m4 = list knows gci/csar/checkride/wingman/mission, m5 = list knows ocs (see CurPageChanged) }
    if HasClient() then begin
      ForceDirectories(SavedGames('') + '\Scripts\DcsTheatreControl');
      SaveStringToFile(SavedGames('') + '\Scripts\DcsTheatreControl\DcsTheatreControlPath.txt', ExpandConstant('{app}\DcsTheatreControl.exe'), False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsTheatreControl\DcsTheatreControlVersion.txt', '{#AppVer}', False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsTheatreControl\DcsTheatreControlLang.txt', ActiveLanguage, False);
      SaveStringToFile(SavedGames('') + '\Scripts\DcsTheatreControl\DcsTheatreControlModules.txt', Mods, False);
      ExportLua(True);
    end;
    { Dedicated server: the hook starts the app with every server mission. Ticked instances get the files, deselected ones (and all, when the server task is unticked) lose them }
    if WantServer() then ServerFiles(InstList(''), InstOld, Mods, WizardSilent())
    else if InstOld <> '' then begin
      ServerFiles('', InstOld, Mods, WizardSilent());
      RegDeleteValue(HKCU, 'Software\DCS Theatre Control', 'ServerInstances');
      RegDeleteValue(HKCU, 'Software\DCS Theatre Control', 'ServerSavedGames');
      if FileExists(ServerDcs('') + '\bin\DCS_server.exe') then   { server install folder: the line in MissionScripting.lua out as well (admin prompt) }
        ShellExec('runas', 'powershell.exe', '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\DcsTheatreControl-Patch.ps1') + '" -Remove -Dcs "' + ServerDcs('') + '"', '', SW_HIDE, ewWaitUntilTerminated, Rc);
      RegDeleteValue(HKCU, 'Software\DCS Theatre Control', 'ServerDcs');
    end;
    SaveStringToFile(ExpandConstant('{app}\lang.txt'), ActiveLanguage, False);
    SaveStringToFile(ExpandConstant('{app}\modules.txt'), Mods, False);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var L: String;
begin
  if CurUninstallStep = usUninstall then begin
    ExportLua(False);
    if DirExists(SavedGames('')) then RemoveOldSaved(SavedGames(''), False);
    if not RegStr('ServerInstances', L) then RegStr('ServerSavedGames', L);
    if L <> '' then begin
      RemoveOldSavedAll(L, False);
      ServerFiles('', L, '', UninstallSilent());
    end;
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\DCS-ATC');
  end;
end;
