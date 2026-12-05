@echo off
rem Builds dist\DCS-Theatre-Control-Setup.exe (everything), dist\DCS-Theatre-Control-Update-Setup.exe (without models and tools, for the update from the app)
rem and dist\manifest.json (the files the small setup leaves out): self-contained app (no .NET prerequisite), bundles ffmpeg from PATH, Inno Setup.
cd /d "%~dp0.."
call tests\alle.cmd --require-lua || (echo Tests unvollstaendig oder fehlgeschlagen, kein Installer & exit /b 1)
dotnet publish src\DcsTheatreControl -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o tmp\sc || exit /b 1
if not exist tmp\ffmpeg mkdir tmp\ffmpeg
for %%f in (ffmpeg.exe) do copy /y "%%~$PATH:f" tmp\ffmpeg\ >nul || (echo ffmpeg nicht im PATH & exit /b 1)
"%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" /Q installer\DcsTheatreControl.iss || exit /b 1
"%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" /Q /DSmall installer\DcsTheatreControl.iss || exit /b 1
powershell -NoProfile -ExecutionPolicy Bypass -File installer\manifest.ps1 || exit /b 1
echo Fertig: dist\DCS-Theatre-Control-Setup.exe, dist\DCS-Theatre-Control-Update-Setup.exe, dist\manifest.json
