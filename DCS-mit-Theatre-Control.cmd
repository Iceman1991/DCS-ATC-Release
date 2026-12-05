@echo off
rem Starts DCS Theatre Control (including SRS server and client), then DCS. Usage: DCS-mit-Theatre-Control.cmd "<path to the DCS exe>"
rem Upgraded DCS-ATC installations stay in the old folder
set "TC=%LOCALAPPDATA%\Programs\DCS Theatre Control"
if not exist "%TC%\DcsTheatreControl.exe" set "TC=%LOCALAPPDATA%\Programs\DCS-ATC"
tasklist /FI "IMAGENAME eq DcsTheatreControl.exe" | find /I "DcsTheatreControl.exe" >nul || start "DCS Theatre Control" /min /D "%TC%" "%TC%\DcsTheatreControl.exe" --auto
set "DCS=%~1"
if "%DCS%"=="" set "DCS=C:\Program Files\Eagle Dynamics\DCS World\bin\DCS_updater.exe"
start "" /D "%~dp1" "%DCS%"
