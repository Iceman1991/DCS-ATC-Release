# DCS Theatre Control

Formerly DCS-ATC. An installed DCS-ATC updates to it from the app as usual.

[![Downloads](https://img.shields.io/github/downloads/Iceman1991/DCS-ATC-Release/total?label=Downloads&color=2ea44f)](https://github.com/Iceman1991/DCS-ATC-Release/releases) [![Latest release](https://img.shields.io/github/v/release/Iceman1991/DCS-ATC-Release?label=Version)](https://github.com/Iceman1991/DCS-ATC-Release/releases/latest) [![License](https://img.shields.io/badge/License-GPL--3.0-blue)](LICENSE)

Voice ATC for DCS World. You talk to Ground, Tower, Approach, ATIS, AWACS, tankers and JTACs over SRS in English and they answer with their own voices. By default Whisper recognises speech on your PC, and Piper generates the voices locally. If you set `AsrApiUrl`, DCS Theatre Control sends radio audio from the monitored frequencies to that service. The app also checks GitHub for updates at startup unless you turn off `UpdateCheck`. Works on any map in any mission, single player and multiplayer (host or dedicated server). Tested most on Caucasus, Afghanistan and Nevada.

Bugs are still possible, so use it at your own risk. Feedback and logs are welcome.

The goal is to replace the built-in DCS radio (airfield ATC, AWACS, tankers, Supercarrier) with controllers you can actually talk to.

Manual: [English](docs/MANUAL.md) · [Deutsch](docs/ANLEITUNG.md) (installation, first flight, all radio calls, carrier, AWACS/tankers, multiplayer, dedicated server, own frequencies, other maps)

## Supporters

Special thanks to my supporters:

![Heling](https://img.shields.io/badge/Heling-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![buur](https://img.shields.io/badge/buur-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![Pascali Alessandro](https://img.shields.io/badge/Pascali%20Alessandro-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![Kampfkoloss](https://img.shields.io/badge/Kampfkoloss-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![JSF_Aggie](https://img.shields.io/badge/JSF__Aggie-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![Fabio D'Angelo](https://img.shields.io/badge/Fabio%20D%27Angelo-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![Steffen Riedel](https://img.shields.io/badge/Steffen%20Riedel-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white) ![teichi65](https://img.shields.io/badge/teichi65-FF5E5B?style=for-the-badge&logo=kofi&logoColor=white)

DCS Theatre Control is free and stays free. If you want to support it too:

[![Buy me a coffee on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/christianwagner)

More under [Support](#support).

## Features

- Every airfield on the map, each on its own frequency. Tune it and that airfield answers (ATIS, Ground, Tower, Departure, Approach). Runway by wind and terrain, ILS where available. Own frequencies per airfield go in `frequencies.jsonc`, which is created automatically.
- Military radio procedures: you report (initial, overhead, base, final, ball, commencing ...), the controller reacts. If you don't report, he asks once and then the real consequence follows (go around, wave off, no clearance).
- Ground: startup, taxi, taxi conflicts ("hold position, give way"), taxi back to parking.
- Tower: takeoff and landing clearances, line up and wait, overhead break, straight-in, parallel runways L/R, pattern work (touch and go, low approach), landing sequence, wake turbulence.
- Approach: radar vectors with headings, step-downs and speeds around terrain, holding with altitude stack and EAT, traffic advisories, ILS/straight-in in bad weather, final approach monitoring.
- Airspace: control zone per airfield, unknown aircraft are called on guard, zone transit, VFR flight following, deviations show up in the debriefing.
- Center and GCI: en-route control with radar contact, altitude clearances and handoff to Approach, own sectors and GCI stations in `frequencies.jsonc`.
- Own procedures per airfield in `charts.jsonc`, on every map: control zone, pattern altitude, reporting points, arrival and departure routes with named fixes, preferred parallel runway.
- Helicopters: direct to the field and landing at the ramp, air taxi, no runway pattern unless you ask for it. CSAR: downed pilots become survivors, the AWACS calls the helicopters.
- Transponder from SRS (squawk, ident, 7700), NOTAMs in the ATIS, runway selection and Approach.
- Emergencies: mayday and pan-pan get priority, everyone else waits. Landing grade after every touchdown.
- Debriefing after every flight, logbook with flight time and landings, checkride with an instructor on the intercom.
- Carrier: Marshal, Tower and LSO for carriers in the mission. Case I and Case III, marshal stack, final bearing, TACAN/ICLS, LSO calls, wave-off, bolter, grade.
- AWACS of your mission: check in/out, picture, bogey dope, declare, sort, spiked, threat calls, nearest tanker, vector to the nearest field.
- Air combat with the AWACS (ATP 1-02.1 brevity): it commits flights, assigns targets, skip it / reset / recommit, leakers, splash. AI fighters fly what it says, check in and out and land under DCS Theatre Control afterwards. You can answer with unable, fox, defensive, request support, winchester or say again, by voice or radio wheel.
- Tankers of your mission: rendezvous, sequence, pre-contact, contact/disconnect, refueling help.
- JTAC or FAC(A) of your mission: check-in, 9-line with readback, target mark (smoke, white phosphorus, laser), cleared hot with type 1, 2 or 3 control, BDA, check fire.
- AI traffic of the mission talks to ATC (DCS Theatre Control doesn't spawn aircraft itself). AI flights call Fox, Splash, Defending, Bingo, Winchester and emergencies on Guard.
- Your AI wingmen take orders by voice: "Two, go trail", "Flight, engage bandits", rejoin, cover me, RTB.
- Crew chief on the SRS intercom, ground crew with fuel/ammo trucks and fire service.
- Three ways to talk: voice over SRS, radio wheel (keyboard or HOTAS) and F10 menu. The radio wheel also works in VR (as in-game text). The middle of the wheel shows what's expected next, ENTER sends it.
- Multiplayer (you host): every player gets their own flow, the others count as traffic. Players who have DCS Theatre Control installed get the radio wheel too (client mode).
- Dedicated server (DCS_server.exe): runs in the background, players talk over SRS. Several server instances on one PC are possible.
- Situation map in the browser (`http://localhost:18600/`) for a second monitor: airfields, traffic and your controller phase.
- Settings window with one page per topic and a search field: voices, radio, AWACS, frequencies, keys, SRS, modules.
- Update from the app: the settings window shows a newer release and installs it on a button. Only the app is downloaded (about 70 MB) when models and voices are already there.
- Works next to DCS Retribution and DCS Liberation, which replace `MissionScripting.lua` while they run.

## Videos

[![DCS Theatre Control video](https://img.youtube.com/vi/JDQSN2WmkFo/hqdefault.jpg)](https://youtu.be/JDQSN2WmkFo)

ElevenLabs voices example:

[![DCS Theatre Control ElevenLabs voices example](https://img.youtube.com/vi/YZjKYv8Wa1o/hqdefault.jpg)](https://youtu.be/YZjKYv8Wa1o)

## Download

[Latest release](../../releases/latest), `DCS-Theatre-Control.zip` under "Assets" (about 850 MB). `DCS-Theatre-Control-Update.zip` and `manifest.json` are for the update from the app, not for a new install. `DCS-ATC.zip` and `DCS-ATC-Update.zip` hold the same setups under the old name, so the update check of an installed DCS-ATC finds them.

## Install

1. Close DCS, unzip, run `DCS-Theatre-Control-Setup.exe` and pick English or German. No admin rights needed, only one Windows prompt for `MissionScripting.lua`.
2. SmartScreen may complain because the setup is new and not signed: More info, then Run anyway. You can check the file against the SHA256 in the release (`Get-FileHash`).
3. At the end you set the keys for the radio wheel and push-to-talk, then the settings window opens (voices, speech speed, altimeter hPa/inHg, runway lights, AWACS range).
4. That's it, DCS Theatre Control starts with every mission. For a dedicated server tick "Dedicated server" in the setup (see manual). With "Custom" you can leave out modules you don't need (air traffic control, Center, Range, AWACS, Tanker, JTAC, Carrier, AI radio, ground crew), for example when a real player runs AWACS or Tower.

Update: settings window, page General, group "Update": "Check for updates", then "Update now". Not while DCS is running. Your `config.jsonc` and keys stay.

## Requirements

- Windows 10/11 64-bit, DCS World
- [SRS](https://github.com/ciribob/DCS-SimpleRadio-Standalone), any folder or drive. It's found automatically or you pick it in the settings.
- Microphone (radio calls in English), about 1.2 GB disk space. Speech recognition runs on a dedicated graphics card (Vulkan: NVIDIA, AMD or Intel) when there is one, otherwise on the CPU.
- User interface in English or German, chosen at the start of the setup

## Bug reports

Open an [issue](../../issues) with a short description. For installation problems, select **Advanced → Diagnostics → Create installation report**. The text file lists the app version, Windows version, time and which bundled speech components are present.

For a silent radio, choose **Advanced → Diagnostics → Start radio self-test** and say “Radio check”. The four results cover microphone level, local Whisper, speech synthesis and the local SRS port.

For an issue during a flight, include the time and airfield. **Create diagnostics zip** collects the logs and configuration. Logs can include callsigns and radio transcripts. Review the archive and share only the files or excerpts needed to show the problem.

## Community files

Chart files made by other users (`charts-*.jsonc`, one per map or airfield) are in [Discussions](../../discussions/categories/community-files). Download a file, put it into `%LOCALAPPDATA%\Programs\DCS Theatre Control\charts` (`...\Programs\DCS-ATC\charts` if you updated from DCS-ATC) and restart DCS Theatre Control. The file name has to start with `charts`.

Some threads have a zip with a whole map folder (charts, frequencies, flight plans, pronunciation), for example [Nevada](../../discussions/47). Unpack it into the folder `maps` next to `config.jsonc`, so that you get `%LOCALAPPDATA%\Programs\DCS Theatre Control\maps\Nevada` (create `maps` if it is not there). It is only read on that map and wins over your shared files.

If a file works for you, upvote its thread. If something is wrong, write it there. To share your own file, open a new thread and attach it. Files that hold up go into the installer, with credit in the changelog.

## Technology

The default installation uses these models on your PC:

| Purpose | Software | Model | License |
|---|---|---|---|
| Speech recognition | [whisper.cpp](https://github.com/ggml-org/whisper.cpp) | OpenAI [Whisper](https://github.com/openai/whisper) `small.en` | MIT |
| Voices | [Piper](https://github.com/rhasspy/piper) with ONNX Runtime and espeak-ng | [piper-voices](https://huggingface.co/rhasspy/piper-voices): ryan, joe, alan, ljspeech, bryce | per voice, ryan is CC BY-NC-SA 4.0 (non-commercial) |
| Radio sound, audio | FFmpeg, NAudio | | GPL-3.0, MIT |

The controllers are not a chatbot. Every reply comes from fixed rules in the code, so the same situation always gets the same answer. An optional setting (`LlmFallback`, off by default) lets an AI model match a call that was not understood to one of the radio wheel entries. The rules follow real phraseology and procedures (FAA JO 7110.65, AIM, ICAO Doc 4444, CV NATOPS, ATP 1-02.1, ATP-56 and others). Speech recognition only turns your call into text.

Development: DCS Theatre Control is developed with an AI coding assistant ([Claude](https://claude.ai) by Anthropic) that helps with code, tests and documentation. Ideas, decisions and testing in DCS are mine.

## Source code

The app is C# (.NET 8, `src/DcsTheatreControl`), the DCS hook and mission scripts are Lua (`mod/`, `mission/`, `export/`), plus tests (`tests/`) and the installer (`installer/`).

- Build: .NET 8 SDK, `dotnet build src/DcsTheatreControl -c Release`
- Tests: run `tests\alle.cmd`. It runs three C# suites, three PowerShell suites (patch script, server setup, switching off) and, when DCS is available, four Lua suites. For a custom installation, set `DCS_ROOT` to the DCS World folder containing `bin\luae.exe`. Without DCS the script reports a partial run. The installer build requires all ten suites to pass.
- Installer: `installer\build.cmd` (Inno Setup 6, FFmpeg in PATH) builds the full setup, the small update setup and `manifest.json`. It also needs the Whisper model and Piper voices in `models\` and whisper.cpp/Piper in `tools\`. They are not in this repository because of their size, sources are listed in `installer/THIRD-PARTY-NOTICES.txt`, the layout is in `installer/DcsTheatreControl.iss`.

## License

GNU GPL 3.0, see [LICENSE](LICENSE). Bundled third-party software keeps its own license (Whisper/whisper.cpp, Piper and the piper-voices, FFmpeg, espeak-ng, NAudio), see `installer/THIRD-PARTY-NOTICES.txt`.
Unofficial fan project, not affiliated with Eagle Dynamics or the SRS project.

## Support

DCS Theatre Control is free and will always stay free. No paid version, no features behind a paywall.

If you want to support the project anyway, there is a small Ko-fi page:

[![Buy me a coffee on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/christianwagner)

**Heling**, **buur**, **Pascali Alessandro**, **Kampfkoloss**, **JSF_Aggie**, **Fabio D'Angelo**, **Steffen Riedel** and **teichi65** have already done that. Special thanks to you.

There is no obligation. That said, I appreciate every tip, big or small. Bug reports, logs and ideas help the project just as much. Either way, I will keep working on making our shared hobby a bit better.
