@echo off
rem Run the C# and DCS Lua suites. --require-lua also fails if DCS is missing.
rem Every fixed bug gets a check in one of these suites; installer\build.cmd runs this first.
setlocal
cd /d "%~dp0.."
if not exist tmp mkdir tmp
set EXE=src\DcsTheatreControl\bin\Release\net8.0-windows\DcsTheatreControl.exe
if not defined DCS_ROOT set "DCS_ROOT=%ProgramFiles%\Eagle Dynamics\DCS World"
set "LUAE=%DCS_ROOT%\bin\luae.exe"
dotnet build src\DcsTheatreControl -c Release -v q -nologo > tmp\tests.log || (echo Build fehlgeschlagen & type tmp\tests.log & exit /b 1)
call :run selftest %EXE% --selftest || exit /b 1
call :run anflugtest %EXE% --anflugtest || exit /b 1
call :run mptest %EXE% --mptest * * || exit /b 1
call :run patchtest powershell -NoProfile -ExecutionPolicy Bypass -File tests\patchtest.ps1 || exit /b 1
call :run servertest powershell -NoProfile -ExecutionPolicy Bypass -File tests\servertest.ps1 || exit /b 1
call :run offtest powershell -NoProfile -ExecutionPolicy Bypass -File tests\offtest.ps1 || exit /b 1
if not exist "%LUAE%" (
  echo Teilpruefung: C#-Tests OK. Vier DCS-Lua-Suiten uebersprungen.
  echo Fehlende Datei: "%LUAE%". DCS_ROOT auf den DCS-Installationsordner setzen.
  if /i "%~1"=="--require-lua" exit /b 1
  exit /b 0
)
call :run missiontest "%LUAE%" tests\missiontest.lua mod\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua || exit /b 1
call :run crewtest "%LUAE%" tests\crewtest.lua mission\KutaisiTraffic.lua || exit /b 1
call :run wingtest "%LUAE%" tests\wingtest.lua mod\Scripts\DcsTheatreControl\DcsTheatreControlWing.lua "%DCS_ROOT%" || exit /b 1
call :run hooktest "%LUAE%" tests\hooktest.lua mod\Scripts\Hooks\DcsTheatreControlHook.lua || exit /b 1
echo Alle Testsuiten OK
exit /b 0

:run
set NAME=%1
shift
%1 %2 %3 %4 %5 %6 %7 > tmp\%NAME%.log 2>&1
rem not "if errorlevel 1": an unhandled .NET exception exits with a negative code (0xE0434352) and slipped through as OK
if %errorlevel% neq 0 (echo FEHLER %NAME%: & findstr /b /c:"FAIL" /c:"FEHL" /c:"Unhandled" tmp\%NAME%.log & echo Log: tmp\%NAME%.log & exit /b 1)
echo OK %NAME%
exit /b 0
