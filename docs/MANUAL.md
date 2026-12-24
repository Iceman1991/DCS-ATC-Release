# DCS Theatre Control Manual

*Formerly DCS-ATC.*

DCS Theatre Control is a voice radio service for DCS World. Over SRS it acts as Ground, Tower, Approach/Departure, ATIS, AWACS, tanker, range, carrier and crew chief at every airfield on the map. You talk to it in English over SRS, with a radio wheel, with the F10 menu or in the multiplayer chat, and it answers with voices over SRS and with text in the game. Speech recognition and the voices run offline on your PC.

DCS Theatre Control never spawns aircraft. It only provides the radio for units that are already in your mission, including units the mission spawns later.

*Deutsche Fassung: [ANLEITUNG.md](ANLEITUNG.md).*

## Contents

1. [Getting started](#getting-started)
   - [What you need](#what-you-need) · [Installing](#installing) · [Setting up SRS](#setting-up-srs) · [Keys at a glance](#keys-at-a-glance) · [Your first flight](#your-first-flight-ramp-start-at-kutaisi)
2. [Ways to talk](#ways-to-talk)
   - [Voice over SRS](#voice-over-srs) · [Phrasing that is always understood](#phrasing-that-is-always-understood) · [Radio wheel](#radio-wheel) · [Radio wheel in VR](#radio-wheel-as-text-in-the-game-vr) · [F10 menu](#f10-menu) · [Chat](#typing-in-the-chat-multiplayer) · [Text in the game](#text-in-the-game) · [Voices](#voices-radio-effect-and-speech-pace) · [Altimeter unit](#altimeter-setting-hpa-or-inhg) · [Runway lights](#runway-lights)
3. [Airfield ATC](#airfield-atc)
   - [Airfields, callsigns and frequencies](#airfields-callsigns-and-frequencies) · [ATIS](#atis) · [Runway selection](#runway-selection) · [NOTAMs](#notams) · [Weather: VFR and IFR](#weather-vfr-and-ifr) · [Ground](#ground) · [Tower: departure](#tower-departure) · [Tower: arrival](#tower-arrival) · [Approach](#approach) · [Center](#center) · [Airspace](#airspace) · [Transponder (IFF)](#transponder-iff) · [Emergencies](#emergencies) · [Landing grade and debriefing](#landing-grade-and-debriefing) · [Checkride](#checkride) · [Mandatory reports](#mandatory-reports) · [Phrase table](#phrase-table)
4. [Carrier operations](#carrier-operations)
5. [AWACS, tankers and ranges](#awacs-tankers-and-ranges)
   - [AWACS](#awacs) · [Tankers](#tankers) · [Range](#range) · [JTAC and FAC(A)](#jtac-and-faca) · [AI flights on the radio](#ai-flights-on-the-radio) · [Commanding your AI wingmen](#commanding-your-ai-wingmen) · [CSAR (helicopters)](#csar-helicopters) · [Ground crew and crew chief](#ground-crew-and-crew-chief)
6. [Multiplayer, dedicated server, custom frequencies and other maps](#multiplayer-dedicated-server-custom-frequencies-and-other-maps)
   - [How multiplayer works](#how-multiplayer-works) · [Dedicated server, step by step](#dedicated-server-step-by-step) · [Custom frequencies per airfield](#custom-frequencies-per-airfield) · [Own airfield procedures](#own-airfield-procedures-chartsjsonc) · [Kneeboard pages](#kneeboard-pages) · [Drawings on the F10 map](#drawings-on-the-f10-map) · [Other maps than Caucasus](#other-maps-than-caucasus) · [For mission builders](#for-mission-builders)
7. [Appendix: settings, logs and troubleshooting](#appendix-settings-logs-and-troubleshooting)
   - [The settings window](#the-settings-window) · [config.jsonc reference](#configjsonc-reference) · [Situation map in the browser](#situation-map-in-the-browser) · [Log files](#log-files) · [Troubleshooting](#troubleshooting)

The examples use the callsign Enfield 1-1 and write many numbers as digits. On the radio, controllers say them digit by digit (for example "two five one decimal five").

## Getting started

### What you need

- Windows 10 or 11, 64-bit.
- DCS World. All maps work. Caucasus is the best tested.
- **SRS (DCS-SimpleRadio-Standalone).** The default folder is `C:\Program Files\DCS-SimpleRadio-Standalone`. If yours is somewhere else, see [Setting up SRS](#setting-up-srs).
- A microphone. All radio calls are in English.
- About 1.2 GB of disk space. Speech recognition runs on the CPU and takes a few seconds per call.

### Installing

1. **Close DCS** and run `DCS-Theatre-Control-Setup.exe`.
   - **Windows SmartScreen** may say "Windows protected your PC" because the setup is new and not code-signed. Click **More info**, then **Run anyway**.
2. **Choose the language** (English or German). This sets the language of the program window, the settings window and the in-game F10 menu. The radio is always in English. To change the language later, run setup again and pick the other language, or use the settings window.
3. **Admin prompt for `MissionScripting.lua`.** Setup needs admin rights for this one Windows (UAC) prompt only. The prompt lets setup add one line to `<DCS folder>\Scripts\MissionScripting.lua`. That line loads only the DCS Theatre Control mission script. Missions themselves stay locked and still have no file access. A backup is saved next to the file as `MissionScripting.lua.vor-dcsatc`. If you decline, DCS Theatre Control gets no mission data: no F10 menu, no callsign from your slot and no AI traffic. You can apply the patch later with **Start menu → DCS Theatre Control → Repair after DCS update**.
4. **Set keys.** The last setup page has a ticked box, "Set keys (radio wheel, push-to-talk – keyboard or HOTAS)". A small window then asks for two keys, one after the other:
   - **Open/close radio wheel.** Press a key or a HOTAS button.
   - **Push-to-talk.** You only need this if you don't talk through SRS. Press a key or a HOTAS button.

   Press **Esc** at either prompt to keep the current value. The new keys apply the next time DCS Theatre Control starts. You can run this again at any time from **Start menu → DCS Theatre Control → Set keys** or from the settings window.
5. **Settings.** A second ticked box, "Open settings (see the new options)", opens the settings window when setup finishes, so you see new options after an update. Untick it if you don't need it.
6. **Done.** From now on DCS Theatre Control starts by itself with every mission and appears in the taskbar as a small console window. It closes when you leave the mission or quit DCS. Keep that window open while you fly.

Setup installs to `%LOCALAPPDATA%\Programs\DCS Theatre Control` (an installation updated from DCS-ATC stays in `%LOCALAPPDATA%\Programs\DCS-ATC`) and creates these Start-menu entries:

| Start-menu entry | What it does |
|---|---|
| Start DCS Theatre Control | Starts the app manually. Normally not needed. |
| Set keys (radio wheel, push-to-talk) | Opens the key prompt from step 4. |
| Settings (callsign, volume, radio) | Opens the settings window. |
| Ground crew (default) | Opens `DcsTheatreControlOptions.lua` in Notepad. |
| Repair after DCS update | Patches `MissionScripting.lua` and `autoexec.lua` again (admin prompt). |
| Readme | Opens the short readme. |
| Uninstall DCS Theatre Control | Removes DCS Theatre Control, including the lines it added to `MissionScripting.lua`, `autoexec.lua` and `Export.lua`. |

Optional: on the additional-tasks page, the box "Desktop icon for the settings" puts a shortcut to the settings window on the desktop (unticked by default).

#### Choosing modules

Setup asks which parts of DCS Theatre Control you want. **Full** ticks everything, **Air traffic control only** keeps Ground, Tower, Approach, ATIS and Center. With **Custom** you untick what you don't need:

| Module | What it covers |
|---|---|
| Air traffic control | Ground, Tower, Approach/Departure, ATIS, airspace watch, the emergency menu |
| Center | En-route controller after takeoff: flight following, direct routes, handover to the destination |
| Range | The range controller |
| AWACS | Picture, bogey dope, air combat, AI fighter control |
| Tanker | Rejoin, pre-contact, refueling help |
| Carrier | Marshal, Tower and LSO |
| AI radio | AI traffic talking to the controllers, AI flight calls (fox, splash, bingo) |
| JTAC / FAC(A) | Situation, 9-line, marking, laser, damage report |
| Ground crew | Crew chief, fuel and ammo trucks, fire service |
| GCI / ground radar | The mission's ground radar stations (handover, coverage calls, own voices, GCI kneeboard page), the GCI that answers without an AWACS, GCI sectors from the config, the air defence zone calls (SAM zone warnings, weapons status sectors, the intercept break-off at a SAM zone, also when an AWACS would speak them), and Fighter Control on the WWII maps. An AWACS in the air belongs to "AWACS" |
| CSAR | Downed pilots, "will pick up", smoke and flare |
| Tasking (OCS) | The tasking station "Bossman" for missions with task zones: briefing, guidance to the area, status reports |
| Checkride / instructor | The checkride with the instructor on the intercom |
| Wingman voice orders | "Two, go trail", "Flight, engage" and the Flight / Wingman wheel page |
| Mission scripts | `DCSTC.say` and `DCSTC_CONFIG` of a mission; switched off, the app ignores them and logs one line each time |

An unticked module stays silent, DCS Theatre Control doesn't listen on its frequency, and it is gone from the radio wheel and the F10 menu. Use this when a real player runs the AWACS or the tower, or if you only want tankers and AWACS. All files are installed either way. Radio check, say again and the debriefing are always there.

You can change the modules later in the [settings window](#the-settings-window). The app picks up the change at once, the F10 menu with the next mission. An update keeps your choice. For a silent install use for example `DCS-Theatre-Control-Setup.exe /SILENT /COMPONENTS="atc,awacs"`. To switch DCS Theatre Control off without uninstalling, clear **DCS Theatre Control active** in the settings window.

#### What setup changes in DCS

- `Saved Games\DCS\Scripts\Hooks\DcsTheatreControlHook.lua` starts DCS Theatre Control with each mission and passes radio-wheel requests from other players to the host.
- `Saved Games\DCS\Scripts\DcsTheatreControl\` holds the mission script, the default options (`DcsTheatreControlOptions.lua`), the language file and the module list (`DcsTheatreControlModules.txt`).
- `Saved Games\DCS\Scripts\DcsTheatreControlExport.lua`, plus one line at the end of `Export.lua`, sends your own aircraft's data to DCS Theatre Control. Other export scripts such as SRS or Tacview are not touched.
- One line is added to `<DCS folder>\Scripts\MissionScripting.lua` (see step 3 above), and one at the end of `<DCS folder>\Scripts\autoexec.lua` (wingman orders by voice).

If your Saved Games folder was moved, for example to another drive, setup still finds it. If setup can't find `Saved Games\DCS` at all, it asks you to pick your DCS folder in Saved Games, which is the folder that contains `Config` and `Scripts`. If only `Saved Games\DCS.openbeta` exists, setup uses that one. If both exist, setup and DCS Theatre Control take the one DCS last wrote its log to (`Logs\dcs.log`).

#### Installing on a dedicated server

DCS Theatre Control can also run on a PC that hosts a DCS dedicated server (`DCS_server.exe`) with nobody sitting at it. Tick the setup task **"Dedicated server"**. On a PC with only a dedicated server, setup selects it by itself. For the full steps, see [Dedicated server, step by step](#dedicated-server-step-by-step).

### Setting up SRS

**SRS must be installed on the PC that runs DCS Theatre Control, and its SRS server must run on that PC.** DCS Theatre Control listens to all players and transmits its controllers through that local SRS server.

- **Finding the SRS folder.** DCS Theatre Control uses `SrsPath` from `config.jsonc`, which is `C:\Program Files\DCS-SimpleRadio-Standalone` by default. If that folder isn't a valid SRS folder, DCS Theatre Control tries these in order:
  1. The SRS installation recorded in the registry.
  2. The folder of a running SRS client or server.

  To choose the folder yourself, use **Settings → SRS folder → "…"**. A valid SRS folder contains `ExternalAudio\DCS-SR-ExternalAudio.exe`. You can also point the setting at the `Client` or `Server` subfolder or at one of the SRS `.exe` files, and you can paste the path with quotes. DCS Theatre Control recognises both the SRS 2.2+ layout (`Client\`, `Server\` and `ExternalAudio\` subfolders) and the older layout with everything in one folder.
- **Starting the server and client.** When DCS Theatre Control starts as host, it starts the SRS server and then the SRS client, unless they are already running. If one of them is not in the SRS folder, the console says so: `SRS-Server not found in "…" – check SrsPath in config.jsonc or the settings.`
- **Auto-connect.** If the SRS client is not connected yet, DCS Theatre Control asks it to connect to the local server (`127.0.0.1`, with the port from the server's `server.cfg`, normally 5002). It uses the same auto-connect mechanism as the SRS DCS hook. It tries up to three times. It never touches a client that is already connected, even if it is connected to another server.
  - Success shows `SRS client connected to 127.0.0.1:5002.`
  - Failure shows `SRS client did not connect – enter 127.0.0.1:5002 in the client and press Connect.`
  - To turn this off, set `"SrsAutoConnect": false`.
- **Your own SRS server.** If you start the SRS server yourself (a dedicated server with its own SRS setup), set `"SrsStart": false` in `config.jsonc`. DCS Theatre Control then starts neither the SRS server nor the SRS client and uses the server that is running. The same option is a checkbox on the SRS page of the settings window.
- **Multiplayer.** Everyone connects their SRS client to the SRS server on the host's PC, which is the PC running DCS Theatre Control.
- **Tuning frequencies.** All frequencies are AM.
  - **Airfields** use their own DCS frequency, the one shown on the F10 map. Ground, Tower and Approach share it, and you can use either the UHF or the VHF frequency. Examples on Caucasus: Kutaisi 263.0 / 134.0, Senaki 261.0 / 132.0, Batumi 260.0 / 131.0.
  - **Other stations** have defaults: ATIS 263.5, AWACS 251.5, Tanker 255.5, Range 267.5, Carrier 127.5, JTAC 133.5, OCS 258.5. An AWACS, tanker, carrier, JTAC or FAC(A) that has its own frequency in the mission uses that frequency instead. With `"AwacsMissionFreq": false` in config.jsonc, DCS Theatre Control's AWACS stays on its `"AWACS"` frequency whatever the mission says. DCS's own AWACS keeps the mission frequency, so its built-in calls don't mix with DCS Theatre Control, and the AWACS waypoint action (datalink) can stay in the mission. `"TankerMissionFreq": false` does the same for the tanker: DCS Theatre Control's tanker stays on its `"Tanker"` frequency, DCS Theatre Control also switches the mission's tanker to that frequency at mission start, because the DCS tanker only hears "Intent to refuel" on its own frequency and the basket comes from it. Leave the tanker group's radio (communication) switched on in the mission, otherwise it can't extend the basket.
  - **The radio wheel** shows the frequency of every station on its top level. A station is shown in red with ✗ when none of your SRS radios is tuned to it.
- **You only hear what you are tuned to.** Controllers transmit on their own frequency. A controller's call also appears as text in the game for your group, but only if one of your radios is on that frequency. If SRS can't tell which radios you have, you see all text.
- **Range and line of sight.** Controllers transmit with their position: the airfield (antenna 30 m above it), the AWACS, tanker or JTAC unit, AI flights from their aircraft. If the SRS server has *line of sight* or *distance limit* on, you don't hear a tower behind a mountain or a station that is too far away. With both off, nothing changes. The Center has no position (it stands for a network of antennas), carrier stations don't either. SRS checks the line of sight about twice a second, so the first moment of a call can still get through. To turn it off: **Settings → Controllers transmit with their position** (`"StationPositions": false`).

### Keys at a glance

| Key | Function |
|---|---|
| `'` (US keyboard) / `Ä` (German keyboard), default | Opens or closes the radio wheel. Works only while DCS is the active window. |
| `1`–`9` (also on the numpad) | Choose an entry. |
| `Enter` or `0` | Send the suggested call. If a controller has just asked you something or asked for a report, the suggestion is the answer (for example, after "say airspeed" it offers `<your IAS> knots`). Otherwise it is the next normal step of your flight. The centre of the wheel shows it as `ENTER ▸ <controller>: <call>`. |
| `Backspace` | Back one level. |
| `Esc` | Close the wheel. |
| `+` / `-` | Make the wheel bigger or smaller (the size is saved). |
| `Print Screen` (wheel open) | Take a screenshot including the wheel, saved to `Pictures\DCS Theatre Control`. |
| HOTAS (if set) | The wheel button opens and closes the wheel. Hat up/down moves the highlight, right selects, left goes back. |
| Push-to-talk, default right `Ctrl` | Used only when SRS is not connected. With SRS you talk with your normal SRS PTT. |

All wheel entries are listed under [Radio wheel](#radio-wheel). The F10 radio menu **DCS Theatre Control** offers the same entries in the game. In VR you can't see the desktop wheel, so it is also shown as text in the game (see [Radio wheel as text in the game](#radio-wheel-as-text-in-the-game-vr)).

### Your first flight: ramp start at Kutaisi

Use any Caucasus mission in which you start cold on the ramp at Kutaisi. With a mission running, your callsign comes from your DCS slot.

How to make calls:

- **Calling.** Press your SRS PTT on the controller's frequency and say the station, then your callsign, then your request. For example: "Kutaisi Ground, Enfield 1-1, request startup".
- **Without speaking.** You can also send every call below from the radio wheel. Often **Enter** is all you need, because it suggests the next step.
- **Callsigns.** You can say your callsign as "Enfield 1-1" or "Enfield one one".

At Kutaisi, Ground, Tower and Approach all share the airfield frequency. You can stay on 263.0 (UHF) or 134.0 (VHF) for the whole flight. When a controller says "contact Kutaisi Tower" without a frequency, a different controller takes over on the same frequency.

**1. Tune your radios.** Set one radio to the ATIS on 263.5 and one to Kutaisi on 263.0 or 134.0, both AM.

**2. Listen to ATIS.** ATIS broadcasts continuously on 263.5 for every airfield that has a player within 40 NM. If several airfields share the frequency, the broadcast rotates between them. Each broadcast starts with the airfield name and the information letter:

> Kutaisi information Alpha, time … Zulu. Runway two five in use, left hand pattern, … feet. Wind …. Visibility one zero kilometers or more, sky clear. Temperature …. QNH …, altimeter …. Tower one three four decimal zero, UHF two six three decimal zero. Advise on initial contact you have information Alpha.

You can also play it on request with Radio wheel → General → Listen to ATIS. When the information letter changes, the field announces it to everyone ("Attention all aircraft, Kutaisi information Bravo now current, …").

**3. Start-up (Ground).**

```
You:    Kutaisi Ground, Enfield 1-1, request startup, information Alpha.
Ground: Enfield one one, Kutaisi Ground, start up approved. Report ready to taxi.
```

If you don't mention the current ATIS letter, Ground adds it, together with the runway and the altimeter setting. In that case the reply above would end like this: "…start up approved. Information Alpha is current, runway two five in use, altimeter …. Report ready to taxi."

**4. Taxi (Ground).**

```
You:    Kutaisi Ground, Enfield 1-1, ready to taxi.
Ground: Enfield one one, Kutaisi Ground, taxi to holding point runway two five via …. Squawk ….
        Hold short runway two five, report ready for departure.
```

- **Accepted phrasing.** "request taxi", "ready to taxi" and "request startup and taxi" all work. The last one approves start-up and taxi together.
- **Progressive taxi.** Once you are taxiing, say "request progressive taxi" to hear the route again. "Say again taxi" does the same.
- **Runway crossing.** If your way leads across a runway, ask first: "request crossing runway two one left" (without a runway name the nearest one is taken). Ground checks the runway, final and departures and answers "cross runway two one left, continue to holding point runway two one left" or "hold short runway two one left, traffic ...". After a "hold short" the clearance follows by itself once the runway is free. It is good for one crossing. Without it, taxiing onto the runway gives "not cleared onto runway".

**5. Take-off (Tower).** At the holding point:

```
You:   Kutaisi Tower, Enfield 1-1, holding short runway 25, ready for departure.
Tower: Enfield one one, after departure exit via C R P west, not above … until leaving the control zone,
       runway two five, wind …, cleared for takeoff.
```

- **Choosing your exit.** Add a direction to pick the reporting point: "ready for departure, north".
- **If the runway isn't free.** With traffic on final or on the runway you get "hold short runway two five, traffic …" or "line up and wait". Tower clears you by itself as soon as the runway is free.
- **Too early.** If you call "ready" before you reach the holding point, you get "negative, you are not at the holding point".
- **Crossing a parallel runway.** If a parallel runway lies between the ramp and your departure runway (e.g. 03L before 03R), the taxi clearance ends with "hold short runway zero three left". At that holding point report "holding short runway 03L, request crossing" (the radio wheel suggests it; "ready for departure" there gets the same answer): "cross runway zero three left, hold short runway zero three right". There is no takeoff clearance at the parallel runway. If it is busy you get "hold short runway zero three left, traffic …" and the crossing clearance follows by itself once it is clear. Cross without clearance and you get "You are not cleared onto runway …".
- **Crossing the landing runway on the way to parking.** If your parking position lies on the other side of the runway you landed on (single-runway fields like Nordholz), that runway counts as a crossing once you have vacated it: the taxi clearance ends with "hold short runway …", and at that point you report "holding short, request crossing" (the radio wheel suggests it).

**6. Departure (Approach).** When you climb through about 500 ft above the ground:

```
Tower:    Enfield one one, contact Kutaisi Approach.
You:      Kutaisi Approach, Enfield 1-1, airborne, climbing.
Approach: Enfield one one, Kutaisi Approach, radar contact, … miles … of the field.
          Continue as cleared, report leaving the control zone.
You:      Kutaisi Approach, Enfield 1-1, leaving the control zone.
Approach: Enfield one one, roger, resume own navigation, … frequency change approved. Good day.
```

If you are already outside the control zone when you check in, you get "radar contact, …. Resume own navigation, maintain VFR." instead.

Make the check-in call yourself. Approach does not identify you on its own. If you haven't checked in 60 s after the handoff (or when you reach the edge of the control zone), Tower reminds you once: "Enfield one one, contact Kutaisi Approach now." If you still don't check in, 60 s later you get no radar service: "no contact with Kutaisi Approach, radar service not provided, squawk 7000, frequency change approved." Under IFR this is also a deviation.

**7. Coming back (Approach).** Call Approach while you are still well out:

```
You:      Kutaisi Approach, Enfield 1-1, 25 miles west, 6000 feet, inbound for landing, information Alpha.
Approach: Enfield one one, Kutaisi Approach, identified, 25 miles west. Runway two five in use, wind …, altimeter ….
          Expect vectors to initial runway two five for overhead break. Turn … heading …, descend and maintain ….
```

- **Radar vectors.** Approach now gives you headings, altitudes and, if needed, a speed. You don't have to read every instruction back, but you must fly them.
- **Holding.** If the pattern is busy, you are sent to a hold and given an expected approach time ("I will call you").
- **Straight-in.** To fly a straight-in approach, say "request straight in" (or "request ILS"). In bad weather you get an instrument or straight-in approach anyway.
- **Handoff to Tower.** Once you are established on the course to the initial point:

```
Approach: Enfield one one, on course, … miles from initial, maintain …, contact Kutaisi Tower,
          report initial for overhead break.
```

**8. Overhead break and landing (Tower).** **You must report initial yourself.** Tower gives the break clearance only in answer to your call:

```
You:   Kutaisi Tower, Enfield 1-1, initial runway 25.
Tower: Enfield one one, runway two five, cleared break left hand. Report final.
```

If you reach the initial point without calling, Tower asks once: "Enfield one one, Kutaisi Tower, report initial." If you still fly on toward the break without a clearance, 1 NM later you get "no break clearance, continue straight through, re-enter initial runway two five, report initial."

After the break, report base (or final) with your gear down:

```
You:   Kutaisi Tower, Enfield 1-1, base, gear down, full stop.
Tower: Enfield one one, runway two five, wind …, cleared to land.
```

- **Gear check.** If your gear is still up and you didn't say "gear down", Tower answers "check wheels down".
- **Wrong runway.** If you are lined up for the wrong runway, Tower calls "check runway!".
- **Other options.** Say "touch and go", "low approach" or "the option" instead of "full stop" (Radio wheel → Tower → "Base, touch and go"). Add "then departure" ("final, low approach, then departure to the north") to go to Departure afterwards instead of the next circuit. From the pattern: "request departure" (Radio wheel → Tower → Closed / SFO → "Request departure").
- **Going around.** If you go around, say "going around".

You must report base or final yourself; Tower never clears you to land without that call. If you don't call, Tower asks once at about 2.5 NM (or on base): "Enfield one one, report final." If you still have no landing clearance inside 0.8 NM or below 300 ft, you are sent around: "go around, no landing clearance, climb and maintain 2000, join left hand downwind runway two five, report base." This is also a deviation in the debriefing.

**9. After landing (Tower, then Ground).** Tower tells you where to vacate, for example "Vacate left via Whiskey. Report vacated." Then call Ground:

```
You:    Kutaisi Ground, Enfield 1-1, runway vacated, request taxi to parking.
Ground: Enfield one one, taxi to … via …, parking spot …, ….
```

Ground guides you back toward your start position with direction and distance. Don't call just "request taxi" here, because before your taxi-in clearance that counts as a taxi request for departure.

If you taxi on without a taxi clearance (faster than 5 kt and more than 150 m from the runway), you get "hold position, you are not cleared to taxi. Request taxi." and a deviation.

**10. Debriefing.** Radio wheel → General → Debriefing / Log → Debriefing lists your flight, including any airspace deviations.

## Ways to talk

You can talk to DCS Theatre Control in four ways, and you can mix them freely during a flight:

| Way | What you do | Works for |
|---|---|---|
| **Voice over SRS** | Press your SRS push-to-talk on the controller's frequency and speak English | Everyone in the mission, including multiplayer clients |
| **Radio wheel** | Press the wheel key and pick a call with the number keys or your HOTAS | Mission host and single player (clients get a reduced wheel, see below) |
| **F10 menu** | DCS radio menu → **F10 Other → DCS Theatre Control** | Every player slot in the mission |
| **Chat text** | Type `ATC>` followed by the call in the multiplayer chat | Multiplayer only |

Whichever way you use, the controllers answer the same way: by voice over SRS on their frequency, and as text in the game.

### Voice over SRS

#### How it works

DCS Theatre Control listens on SRS. Tune a radio to a controller frequency, hold your normal **SRS push-to-talk** and speak. You don't need a separate key. Speech recognition runs offline on your CPU and takes a few seconds per call.

- **Language:** English only.
- **Modulation:** AM (`"Modulation": "AM"`). Frequencies from 30 to 88 MHz and from 156 to 174 MHz are always FM, like on the real radios (ARC-182, ARC-210), for example a range on 173.3.
- **SRS is started for you.** DCS Theatre Control starts the SRS server and client if they are not running, and connects a client that isn't connected yet (see [Setting up SRS](#setting-up-srs)).
- `"SrsListen": true` turns listening on. With `false`, only the push-to-talk key below works.

#### The frequency picks the controller

The frequency you transmit on decides who answers:

| You transmit on | Who answers |
|---|---|
| An **airfield frequency from the DCS map** (UHF or VHF, for example Kutaisi 263.0 / 134.0) | That airfield. Ground, Tower and Approach share the frequency, and the content of your call picks the controller ("request taxi" → Ground, "ready for departure" → Tower, "inbound for landing" → Approach). If you start the call with a station name ("Kutaisi Tower, …"), that controller answers. |
| A frequency from `"Frequencies"` in config.jsonc | The controller of that role at your current airfield. Defaults: Ground 264.5, Tower 265.0, Approach 266.5, Range 267.5, AWACS 251.5, Tanker 255.5, JTAC 133.5, OCS 258.5 (MHz). |
| The frequency of a mission **AWACS** or **carrier** | That AWACS or carrier |
| An **own airfield frequency** from `frequencies.jsonc` | Exactly that controller (a Ground frequency reaches Ground). See [Custom frequencies per airfield](#custom-frequencies-per-airfield). |

Without a matching frequency, a station name in your call can still route it:

- **AWACS:** "Overlord", "Magic", "Darkstar", "Wizard", "Focus", "Moscow", "AWACS", plus "picture", "bogey dope", "request sort", "declare", "spike"
- **Tanker:** "Texaco", "Shell", "Arco", "tanker", "refuel"
- **JTAC:** "JTAC", "FAC A", "forward air controller" and the callsign of a controller of your side (only when the mission has one)
- **OCS:** "Bossman" (the `OcsName`), "request tasking", "task complete", "say available tasks" (only when the mission has task zones)
- **Range:** "Range …" (only when the mission has a range)
- **Carrier:** "Marshal", "Mother", "Paddles", "ball", "Clara", "pigeons", "carrier" (only when the mission has a carrier)

In some situations you get a correction instead of an answer:

- **Another airfield on this frequency.** If you call another airfield's name on an airfield frequency, you are told to switch:
  > *Enfield one one, this is Kolkhi Tower, you are on Senaki Kolkhi frequency, contact Kutaisi Tower one three four decimal zero.*
- **Airfield request on a station frequency.** If you ask for startup, taxi, takeoff or landing on the AWACS, tanker, range or carrier frequency, you get a text hint in the game ("You are transmitting on Tanker 255.5. Kutaisi Ground: 263.0 / 134.0"). Nobody answers over the radio.
- **Hostile airfields.** Hostile airfields don't answer. You get a text hint with the nearest friendly airfield. A MAYDAY or PAN PAN is still handled by a friendly airfield.

You only hear (and see) what you are tuned to. Controller calls appear as text only for players whose SRS radios are on that frequency. Guard is the exception: everyone gets it.

#### Your callsign

- **Where it comes from:** DCS Theatre Control takes your callsign from your **DCS slot**, so "Enfield11" becomes **Enfield 1-1**. Controllers say it as "Enfield one one". In a flight they say "Enfield one one flight".
- **Slots without a western callsign:** the first such player gets `"Callsign"` from config.jsonc (default `"Enfield 1-1"`). Other players are addressed by their player name.
- **Your own callsign:** set `"MyCallsign"` (default `""` = take it from DCS), or use the settings window → *Your callsign*. The format is a name and two digits, for example `Viper 1-1`. It replaces the slot callsign of the player at this PC (the host); other players keep theirs.
- **Callsign from the unit name:** set `"CallsignFromUnit": true` or use the settings window → *Callsign from the mission unit name*. If the unit in the mission is named like a callsign (`VICTORY 9-1`, `WOLF-2-1`), you are called that ("Victory 9-1") instead of the DCS callsign (for example Pontiac). Other unit names (`Aerial-1-1`, `F-4E ADVERSARIES NELLIS 1-1`) keep the DCS callsign. It applies to all players; "MyCallsign" takes precedence for the host. It applies to AI aircraft too: an AI flight, AWACS or tanker whose unit is named `SENTRY 1-1` is called Sentry, and you can call it by that name ("Sentry, Enfield 1-1, picture").
- **Callsign from the player name:** set `"CallsignFromPlayer": true` or use the settings window → *Callsign from the DCS player name*. If your DCS player name has a callsign before a "|" (`GUARDIAN 1-1 | Christian`, `HOWLING PUPPIES 1-1 | RedButton`) or is one (`Guardian 9-1`), you are called that ("Guardian 1-1") whatever slot you take. Useful on servers with dynamic slots. A name that doesn't read as a callsign (`GUARDIAN [TaktLwG66]`) falls back to the unit name or the DCS callsign. It takes precedence over "CallsignFromUnit"; "MyCallsign" still wins for the host.
- **Mishearings are tolerated.** Your callsign is still recognised when the digits match and the word is only slightly off ("Enfeld 1-1" counts as "Enfield 1-1").
- **What you say doesn't change your callsign.** When the mission provides your callsign (or you set one), a different callsign in your speech doesn't rename you. A call that starts with another callsign or a wingman number and doesn't contain yours ("Enfield 1-2, check fuel", "Two, go trail") counts as flight chatter, and the controller ignores it. An order like "Two, go trail" goes to your AI wingmen (see [Commanding your AI wingmen](#commanding-your-ai-wingmen)).
- **Who sent a call:** your call is matched to you by your SRS/DCS unit. If that fails, DCS Theatre Control matches the callsign you speak.
- **Similar callsign:** if an AI aircraft within 30 NM has a callsign with the same word but a different first digit, you get one warning: "Caution similar callsign, Enfield five one is also on this frequency."

#### Phrasing that is always understood

Use standard radio phrasing: **station, callsign, message.**

```
Kutaisi Ground, Enfield 1-1, request startup.
Kutaisi Tower, Enfield 1-1, ready for departure.
Overlord, Enfield 1-1, request picture.
```

These phrases work with every airfield controller:

| You say | Controller |
|---|---|
| "… radio check" / "how do you read" | *"Enfield one one, Kutaisi Tower, read you five."* |
| "say again", "come again", "repeat", "say last", "didn't copy", "missed", "pardon" | Repeats the last instruction: *"Enfield one one, I say again, …"*. Under radar vectors, in the hold or on the way to initial, he gives a fresh heading, altitude and speed from your current position. If there is nothing to repeat: *"…, go ahead."* A bare "say again" without a station name goes to the Range, AWACS or tanker that spoke last (within 5 minutes), otherwise to the airfield. |
| "confirm …" / "verify …" (e.g. "confirm heading 045", "verify runway 25") | Checks the value against the last instruction: *"affirm, heading zero four five"* or *"negative, heading zero five five"*. A question about a clearance ("confirm cleared to land") repeats the whole call. |
| Station and callsign only ("Kutaisi Tower, Enfield 1-1") | *"Enfield one one, Kutaisi Tower."* You then state your request. Right after a handoff, he goes straight to the instructions. |
| "request weather", "QNH", "wind", "altimeter", "runway in use", "which runway" | *"Enfield one one, Kutaisi Tower, wind two five zero degrees, eight knots, altimeter two niner niner two, runway two five in use."* |
| "unable" (in the air) | *"…, roger, say intentions."* On the ground: *"…, roger, hold position."* |
| "good day", "thanks", "bye" | *"…, good day."* |

Calls the controller doesn't answer:

- **"Disregard" or "correction" on its own withdraws your last call.** The controller stays silent and waits for your next call, no "say again".
- **"Standby" (or "stand by") on its own means "wait, I will call you back".** The controller does not answer and holds reminders and questions ("contact Approach now", "report off", "how copy?") for up to 30 seconds. "Go ahead" or "ready to copy" gets the open instruction or question again. Urgent calls (traffic, go around, hold position, threats) still come at once.
- **Readbacks get no reply.** As in real radio, silence means your readback was fine. A call counts as a readback when it contains "wilco", "roger", "copy", "cleared", "approved" or "report …", when it repeats the controller's values (hold short, contact, squawk, QNH or altimeter, heading, or just the numbers: "Tower 134.0, Enfield 1-1"), or when it is only your callsign, optionally with "starting up", "taxiing", "lining up", "rolling" or "switching" ("Start up approved, Enfield 1-1", "Enfield 1-1"). A readback of an IFR clearance with the correct squawk gets *"readback correct."*
- **Repeating the same request within 30 seconds after the controller's reply has been spoken counts as a readback.**

If you need an answer, start the call with the station name ("Kutaisi Tower, …") or include "request", "confirm", "verify", "say" or "again".

When the controller can't understand you:

| Situation | Reply |
|---|---|
| Unclear recording (low recognition confidence) | *"Enfield one one, Kutaisi Tower, say again."* The controller does nothing until you repeat the call. |
| Message not understood, callsign heard | *"Enfield one one, say again."* |
| No callsign heard | *"Station calling Kutaisi Tower, say again your callsign."* |

**When a controller is busy:** if a controller has more than about 8 seconds of other calls queued before your answer, you first hear *"Enfield one one, stand by."*, and the answer follows. Emergencies and safety calls (go around, traffic alert, threat) skip the queue.

#### Tips for good recognition

- Press PTT, wait a moment, then speak. Release only after the last word.
- Speak at a normal pace with the microphone close, in a quiet room.
- Start with the station name, then your callsign. The recogniser is primed with your callsign, the station names of the current airfield and the other airfields on the map. Use the station name as DCS gives it ("Kutaisi Tower", "Minvody Approach").
- ICAO numbers are understood: "niner", "tree", "fower", "fife", "decimal". Digit by digit ("two five") and whole numbers ("25") both work. "6,000", "flight level one five zero", "angels 15" and "cherubs 5" are also understood.
- One message per call. Short and standard beats long and creative.
- If a phrase keeps failing, use the radio wheel or the F10 menu. They send the exact text that DCS Theatre Control expects.

#### Push-to-talk without SRS

If SRS isn't connected, DCS Theatre Control records from your microphone with its own key:

| Setting | Default | Meaning |
|---|---|---|
| `"PttKey"` | `163` | Virtual-key code. 163 = Right Ctrl, 165 = Right Alt, 161 = Right Shift, 112–123 = F1–F12. Tip: use the same key as your SRS PTT. |
| `"PttJoystick"` / `"PttButton"` | `-1` / `1` | HOTAS button. -1 = off. To find the numbers, run `DcsTheatreControl.exe --buttons` and press the button. |
| `"MicName"` | `""` | Part of the microphone name (for example `"FDUCE"`). Empty = Windows default. Also in the settings window → *Microphone (only without SRS)*. |

Recordings shorter than half a second are ignored. When SRS is connected, this key is ignored so that your call isn't processed twice.

You can set both the wheel key and the PTT key by pressing them: Start menu → **DCS Theatre Control → Set keys (radio wheel, push-to-talk)**, or the settings window → *Set keys …*. Esc keeps the current key. The new keys take effect the next time DCS Theatre Control starts.

### Radio wheel

The radio wheel is a ring menu drawn over the DCS window. It sends the exact call text, so recognition can't go wrong. By default a pilot voice also speaks your call on the frequency before the controller answers, so everyone tuned in hears both sides:

> **Enfield 1-1 (pilot voice):** Kutaisi Tower, Enfield 1 1, ready for departure.
> **Kutaisi Tower:** Enfield one one, Kutaisi Tower, …

The wheel is a separate always-on-top window placed over the DCS window. If DCS covers several monitors (Helios, exported displays), it sits on one of them: the one in the middle of three, otherwise the main monitor. Under **Settings > Monitor for the radio wheel** (`"WheelScreen"`) you can pick another one. It has not been tested with DCS in exclusive fullscreen. If you can't see it, run DCS windowed or borderless, or switch on the text version in the game (see [Radio wheel as text in the game (VR)](#radio-wheel-as-text-in-the-game-vr), `"WheelInGame": "on"`).

#### Keys

| Key | Action |
|---|---|
| Wheel key: `"WheelKey": 222` (the `'` key on US layouts, `Ä` on German layouts) | Open / close. Works only while DCS is the active window; in other programs the key types normally. `0` = off. |
| `1`–`9` (top row or numpad) | Select the entry |
| `Enter`, `0`, numpad `0` | Send the **suggested call** shown in the centre (ENTER) |
| `Backspace` | Back one level. On the top level it closes the wheel. |
| `Esc` | Close |
| `+` / `-` (main keys or numpad) | Wheel size, in steps of 0.05 between 0.25 and 0.95 of the DCS window height. The new size is saved as `"WheelSize"` (default `0.45`). |
| `Print Screen` | Screenshot of the screen including the wheel, saved to `Pictures\DCS Theatre Control\DCS-Theatre-Control-<date>-<time>.png`. The wheel stays open. |

While the wheel is open, these keys go only to the wheel, not to DCS. If you switch away from DCS (Alt+Tab), the wheel closes.

**HOTAS:** set `"WheelJoystick"` (default `-1` = off) and `"WheelButton"` (default `1`). The button opens and closes the wheel. On the coolie hat, **up/down** moves the highlight, **right** selects and **left** goes back. If your coolie hat reports buttons instead of a hat switch, or sits on another device, set your own buttons: `"WheelUpJoystick"`/`"WheelUpButton"`, `"WheelDown…"`, `"WheelSelect…"`, `"WheelBack…"` (find the numbers with `DcsTheatreControl.exe --buttons`, or press them under **Set keys**). `"WheelUpKey"` etc. set keyboard keys the same way.

#### What you see

- **Top level:** one segment per controller. Below each name you see the frequency for your current airfield: its map frequency for Ground/Tower/Approach (the Departure frequency after takeoff if the airfield has its own), the mission AWACS frequency and the nearest carrier's frequency.
- **Red frequency with ✗:** none of your SRS radios is tuned to that frequency. Tune it, or nobody will hear you.
- **Orbit:** The selected controller stays highlighted inside. Available calls form an arc around that controller. Number keys act on the ring showing the numbers. Deeper menus replace the arc.
- **Centre:** Airfield, selection and frequency. When a suggestion is available, **ENTER** shows its controller and call. Browsing the wheel does not change the suggestion.
- **Controls:** Use up/down to highlight, right to select and left to go back one level. On the desktop, click a controller or call, click the centre to send the displayed suggestion, or right-click the wheel to go back. Set `"WheelMouse": false` in config.jsonc and restart to pass clicks through to DCS.
- **Highlight:** when the wheel opens, the controller of the suggestion is highlighted; inside a submenu, the suggested entry is highlighted.
- **Which airfield the wheel talks to:** the airfield whose frequency you have tuned in SRS (for example 260.0 → Batumi). Otherwise the airfield you are already working with, otherwise the nearest one. General → *Select airfield* overrides this until you land.

#### ENTER: the expected answer

ENTER always offers the call you are expected to make next.

**1. The answer to the controller's last question.** When a controller asks you something or asks you to report something, ENTER offers the answer. A question stays open for 90 seconds; a "report …" request stays open for 5 minutes, because you report when you get there. As soon as you make any call yourself, the open question is cleared. In a flight, wingmen also get their lead's open question.

| Controller says | ENTER sends (example) |
|---|---|
| "say airspeed" | `Approach: 250 knots` (your indicated airspeed, rounded to 10 kt) |
| "say altitude" | `3400 feet` |
| "say heading" / "verify heading" | `heading 275` |
| "say position" | `12 miles west of Kutaisi` |
| "say intentions" | In the air: `full stop`; under IFR: `request vectors to Kutaisi, full stop`. On the ground: your next normal call. |
| "say state" (carrier aircraft) | `state 5.4` |
| "say needles" | For example `down and left` |
| "say again." (the controller didn't understand you) | Your last request again |
| "call the ball" | `Hornet ball, 5.4` |
| "report initial …", "report overhead", "report in hot or checking out" … | `initial`, `overhead`, `in hot` … If several reports are offered, the first one is used. If the next step of your flight (see 2.) contains the report, ENTER sends that full call instead, for example `four mile final, gear down`. |
| "report base" / "report final" / "report four miles final" | `base, gear down` / `final, gear down` / `four mile final, gear down`. Without "gear down", Tower would answer "check wheels down". |
| "report C R P north" | `Approach: C R P north` |
| "report high key" / "report low key" | `high key` / `low key, gear down` |
| "I show you going around, confirm? … report base." | `Tower: going around` (the base call follows from the normal flow afterwards) |
| "report leaving the control zone" / "report clear of the zone" | `leaving the control zone` / `clear of the zone` |
| "contact Kutaisi Approach now" (or Tower / Departure) | The check-in you missed, from the normal flow, for example `airborne, climbing`, `missed approach` or `inbound` |
| "cleared pre-contact" | `Tanker: pre contact` |
| "report visual" (tanker) | `Tanker: visual` |
| "report commencing" | `Carrier: commencing, angels 6, state 5.4` |
| "report see me" (Case I) | `Carrier: see you at angels 2` |
| "update state" (Case I, Marshal) | `Carrier: state 5.4` |
| "report see you at ten" (Case II) | `Carrier: see you at ten` |
| "report off" / "Report IP." (range) | `Range: off` / `Range: IP inbound` |

If the question came with a handover ("contact Kutaisi Tower …, report initial for overhead break"), ENTER sends the answer to the new controller. After the handover to an airfield's own Departure frequency, the suggestion is labelled `Departure: …`, and ENTER sends it to Departure.

**2. Otherwise, the next step of your flight:**

- Parked: `request startup` (in IFR weather: `request IFR clearance`), then `request taxi`
- At the holding point: `ready for departure`
- After takeoff: `airborne, climbing`; still inside the zone after "report leaving the control zone": `leaving the control zone`
- Inbound: `inbound for landing`; near the CRP (Kutaisi): `C R P`; after the handoff to Tower: established on a long final (up to 12 NM, on the centreline) `9 mile final, gear down, full stop` (with your distance; Tower answers with the landing clearance, or "number 2, …" with traffic ahead); otherwise `inbound` while still far out, then `initial`, `overhead` or `four mile final, gear down`. Approach's handoff to Tower on a straight-in no longer contains a reporting point ("contact Kutaisi Tower."), Tower gives it; a "final" call on the extended centreline within 12 NM counts as final
- In the pattern: `base, gear down`, then on final `final, gear down, full stop` (or `final, touch and go` during pattern work)
- After a missed approach: `missed approach`
- After landing: `runway vacated, request taxi to parking`
- At the carrier: `Marshal, checking in`, then `see you at angels` (Case I) or `commencing` (Case II/III), `platform`, `see you at ten` (Case II, within 12 NM), `ball` (after "call the ball")

There is no suggestion while you hold a takeoff or landing clearance, because "request startup" or "inbound" at that point would cancel the clearance.

This follows the mandatory position reports (see [Mandatory reports](#mandatory-reports)): you report every position yourself, and ENTER offers that report at the right moment. If you don't report, the controller first asks for it; if you still don't, the real consequence follows: a go-around, a wave-off, or no clearance.

#### All wheel entries

The wheel shows only the entries that fit your situation right now, so "Report airspeed" appears only after "say airspeed" and "Airborne" only just after takeoff. The numbers 1–9 count the entries you see. The "Shown" column below says when an entry appears. If a controller has no fitting entry, it is not on the top level (for example Ground in the air, Tower after landing). Without a flight state (not in an aircraft yet, preview) the wheel shows everything. General, Emergency and Select airfield are always shown.

Whole controllers are also hidden when they don't apply:

- **Range:** only when the mission has a range.
- **AWACS:** only when an AWACS of your side is airborne or your side has a GCI radar.
- **Tanker:** only when a tanker of your side is airborne that your aircraft can refuel from.
- **JTAC:** only when your side has a JTAC or FAC(A) that is still alive.
- **Tasking:** only when the mission has task zones for your side.
- **Carrier:** only when the mission has a carrier.

Each level shows at most 9 entries.

**Ground**

| Entry | Sends | Shown |
|---|---|---|
| Request startup | `request startup` | On the ground, parked |
| IFR clearance → *Next in departure direction* / *airfield …* | `request IFR clearance` / `request IFR clearance to <airfield>` | On the ground before takeoff |
| Request taxi | `request taxi` | On the ground before the holding point |
| Vacated, taxi to parking | `runway vacated, request taxi to parking` | On the ground after landing |
| Progressive taxi | `request progressive taxi` | On the ground |
| Say again taxi | `say again taxi route` | While taxiing |
| Request runway crossing | `request runway crossing` | While taxiing |
| Hot brakes | `hot brakes` | On the ground |
| Alert status | `alert five` | Before takeoff, module GCI / ground radar (see [Scramble](#scramble-quick-reaction-alert)) |
| Closed / SFO → *Request scramble* | `request scramble departure` (also `request scramble`, `request immediate departure`, `request priority departure`) | Before takeoff, priority departure on request (see [Scramble](#scramble-quick-reaction-alert)) |

The IFR clearance list shows nearby airfields; carriers and your current airfield are not listed.

**Tower**

| Entry | Sends | Shown |
|---|---|---|
| Ready for departure | `ready for departure` | On the ground before takeoff |
| Ready, closed pattern | `ready for departure, closed pattern` | On the ground before takeoff |
| Initial | `initial` | In the air |
| Overhead | `overhead` | In the air |
| Base, gear down | `base, gear down` (Enter suggestion adds your intention: `base, gear down, full stop` / `touch and go`) | In the air |
| Final, gear down, full stop | `final, gear down, full stop` | In the air |
| Base, touch and go | `base, gear down, touch and go` | In the air |
| Going around | `going around` | In the air |
| Closed / SFO → *Request closed / Request SFO* | `request closed traffic` / `request S F O` | In the air |
| Closed / SFO → *Request departure* | `request departure` | In the pattern; on final after the option |
| Closed / SFO → *High key / Low key, gear down* | `high key` / `low key, gear down` | After "request S F O" (or when asked for it) |
| Closed / SFO → *Ready, practice approach* | `ready for departure, practice approach` | On the ground before takeoff |
| Closed / SFO → *Ready, unrestricted climb / Ready, tactical departure* | `ready for departure, request unrestricted climb` (optional `flight level 250`) / `ready for departure, request tactical departure` | On the ground before takeoff; tactical only with a threat (enemy aircraft or enemy airfield within 60 NM) |

**Approach**

| Entry | Sends | Shown |
|---|---|---|
| Airborne (after takeoff) | `airborne, climbing` | Just after takeoff, until you have checked in |
| Inbound for landing | `inbound for landing` | In the air |
| Inbound, pattern work | `inbound for pattern work, touch and go` | In the air |
| Request ILS / straight in | `request straight in` | In the air |
| Flight following | `request flight following` | In the air |
| Cancel approach | `cancel approach` | In the air, not before the check-in after takeoff |
| Traffic → Traffic in sight | `traffic in sight` | Up to 2 minutes after a traffic advisory to you |
| Traffic → Negative contact | `negative contact` | Up to 2 minutes after a traffic advisory to you |
| C R P | `C R P` | After "report C R P", or near the CRP on a CRP arrival |
| Report airspeed | Your IAS rounded to 10 kt, for example `250 knots` | After "say airspeed" |
| Say again | `say again` (to Approach) | Always, when there is room (max. 9) |
| Request higher | `request higher` | In the air, when there is room (max. 9) |

**Range:** Check in (`checking in`) in the air until you are checked in; then IP inbound, In hot, Off safe, Check out (`checking out`), Check out, hung ordnance (`checking out, hung ordnance`).

**AWACS**

| Entry | Sends | Shown |
|---|---|---|
| Check in | `checking in` | In the air, not checked in |
| Picture | `request picture` | In the air |
| Bogey dope | `bogey dope` | In the air |
| Sort | `request sort` | In the air |
| Nearest tanker | `vector to tanker` (the answer names the tanker and its frequency) | In the air |
| Vector nearest airfield | `vector to nearest airfield` | In the air |
| Check out | `checking out` | Checked in |

**JTAC:** Check in, Ready to copy, Readback (DCS Theatre Control adds lines 4 and 6 and the restrictions), Say again 9-line, Mark / laser (request mark, red, green, white, orange or blue smoke, illumination, sparkle, laser on; colours and illumination only from a ground JTAC), Tally, In and Off (DCS Theatre Control adds the direction), Check out. No mission edits needed for the mark type. Details in [JTAC and FAC(A)](#jtac-and-faca).

**Tanker:** Request rejoin (in the air, before the rejoin), Visual (during the rejoin), Observation (during the rejoin and in observation), Pre-contact (`pre contact`), Refuel complete (after "cleared to join"), Abort (from the rejoin on, ends the refueling like Refuel complete) and Say position (in the air).

**Carrier:** Marshal check in (in the air, DCS Theatre Control fills in your full check-in) and Pigeons (in the air); after the Marshal check-in: See you at (`see you at angels`), Initial, Commencing, Platform, Ball, Clara. Details in [Carrier operations](#carrier-operations).

**Tasking:** Checking in, request tasking and Say available tasks (without a task); with a task Request vector to task area, On station (in the air), Task complete, Unable, abort, Request new tasking and Winchester, RTB (in the air); Checking out (after the check-in). The page comes after Carrier, so with many stations on the wheel it can be cut; then use the frequency or "Bossman" by voice. Details in [Tasking station (OCS)](#tasking-station-ocs).

**Emergency**

| Entry | Sends |
|---|---|
| MAYDAY → *Engine failure / Fuel / Hydraulic failure / Battle damage / Medical / Bird strike* | `mayday mayday mayday, <kind>, request immediate landing` (Fuel: `mayday mayday mayday fuel, emergency fuel, request immediate landing`) |
| PAN PAN → *the same kinds without Fuel* | `pan pan, pan pan, pan pan, <kind>, request priority landing` |
| Minimum fuel | `minimum fuel` (no emergency, no priority) |
| Hung ordnance | `hung ordnance` (to Approach) |
| Flameout, high key | `flameout, high key` (to Tower; real flameout, counts as an emergency; then Enter: `low key, gear down`) |
| Cancel emergency | `cancel emergency` |

The pilot voice adds your position, altitude and heading, and DCS Theatre Control picks the nearest suitable friendly airfield (with a runway of at least 1800 m if possible):

> *MAYDAY MAYDAY MAYDAY, Kutaisi Approach, Enfield 1 1, engine failure, 20 miles west of Kutaisi, 6000 feet, heading 090, request immediate landing.*

**General**

| Entry | Does |
|---|---|
| Select airfield | Lists the nearest airfields and carriers. The wheel then talks to the one you pick until you land (text: "ATC: now Batumi"). Picking a carrier puts you with its Marshal. Hostile airfields are refused with a text hint. |
| Radio check | `radio check` |
| Say again | `say again` |
| QNH / weather | `request weather` |
| Listen to ATIS | Reads the current ATIS of your airfield. If the mission has no weather data, you get a text hint instead. |
| Request zone transit | `request zone transit` (to Approach) |
| Checkride on/off | Starts or ends a [checkride](#checkride) |
| Debriefing / Log | **Debriefing** shows your debriefing so far as text in the game. **Mark log** writes a `[MARK]` line into `atc-log.txt` with the time, your position, altitude, the controller phase and the last three radio calls. Use it the moment something goes wrong and name the time in your bug report. |
| Settings | Opens the settings window |

#### Radio wheel in multiplayer (clients)

Other players who have DCS Theatre Control installed also get the wheel (same key). Their requests go to the host through the DCS chat, and nobody sees those chat lines. This also works on a dedicated server. The client wheel has no ENTER suggestion, shows no frequencies (only the host knows the airfield and `frequencies.jsonc` frequencies), has no Range or Carrier entries and no in-game VR text. It doesn't know your flight state either, so it shows all entries as before (Approach without Say again and Request higher, max. 9). See [Client mode](#client-mode-other-players-with-their-own-dcs-theatre-control).

### Radio wheel as text in the game (VR)

A VR headset only shows DCS, so you can't see the overlay. DCS Theatre Control can mirror the wheel as text in the top area of the game screen, visible only to your aircraft:

```
ENTER ▸ Tower: ready for departure
DCS Theatre Control – Tower
   1 Ready for departure
> 2 Ready, closed pattern
   3 Initial
   ...
```

- The first line is the ENTER suggestion.
- `>` marks the highlighted entry. On the top level, the frequencies are shown next to the entries.
- The text updates with every key press and disappears when you close the wheel.
- You operate it with the same keys or HOTAS controls as the normal wheel. For VR, bind the wheel key and the hat to your HOTAS.

| Setting | Default | Values |
|---|---|---|
| `"WheelInGame"` | `"auto"` | `"auto"` = when DCS runs in VR mode (VR enabled in the DCS options or the `--force_enable_VR` start parameter), `"on"` = always, `"off"`, `"window"` = the wheel as a picture in the game instead of the text (test, see below) |

The same choice is in the settings window → *Radio wheel in game (VR)*: text automatic / text always / off / wheel as a picture (test).

**The graphical wheel in the game (test).** With `"WheelInGame": "window"` DCS itself shows the wheel as a picture in the middle of the screen, the same wheel as the desktop overlay, in place of the text. It is a window of the DCS interface, so it should also show in the headset, without any other program. It only shows the wheel; you operate it with the same keys or HOTAS controls as before. DCS must have been started after installing this version. This is a first version that is not tested in DCS or in VR yet: if nothing shows, `dcs.log` has a line starting with `DcsTheatreControlHook: Rad-Fenster`.

**The graphical wheel in VR (OpenKneeboard).** The page `http://localhost:18600/wheel` shows the same wheel as the desktop overlay while it is open, on a transparent background, and nothing while it is closed. In OpenKneeboard, add a tab of the type "Web Dashboard" with this address. You operate the wheel with the same keys or HOTAS controls as before. If you use it, you can set *Radio wheel in game (VR)* to off. The page comes from the [situation map](#situation-map-in-the-browser) server, so `MapPort` must not be 0. Not tested with OpenKneeboard yet, reports are welcome.

### F10 menu

In every mission with DCS Theatre Control, each player group gets **F10 Other → DCS Theatre Control**. If several players share a group, each of them gets their own submenu named after their callsign. The menu language follows your installer choice (German or English).

| Submenu | Entries |
|---|---|
| Ground | Request startup · Request taxi · Runway vacated, taxi to parking · Progressive taxi · Say again taxi · Request runway crossing · Hot brakes · Alert status · IFR clearance → *Next in departure direction* / up to 8 friendly or neutral airfields, nearest first |
| Tower | Ready for departure · Ready, closed pattern · Initial · Overhead · Base, gear down · Final, gear down, full stop · Base, touch and go · Going around · Closed / SFO → Request closed · Request SFO · High key · Low key, gear down · Ready, practice approach · Ready, unrestricted climb · Ready, tactical departure · Request scramble |
| Approach | Airborne (after takeoff) · Inbound for landing · Inbound, pattern work · Request ILS / straight in · Flight following · Cancel approach · Traffic → Traffic in sight / Negative contact · C R P · More → Report airspeed / Say again / Request higher |
| Range (only if the mission has a range) | Check in · IP inbound · In hot · Off safe · Check out · Check out, hung ordnance |
| AWACS / Tanker / Center | AWACS → Check in · Picture · Bogey dope · Sort · Nearest tanker · Vector nearest airfield · Check out · Combat → Committing / Fox three / Splash / Defending / Request support / Unable / Winchester / Bingo, RTB / Say again. Tanker → Request rejoin · Visual · Observation · Pre-contact · Refuel complete · Abort · Say position · Center → Check in · Request altitude · Request direct · Leaving frequency |
| Carrier (only if the mission has a carrier) | Marshal check in · See you at · Initial · Commencing · Platform · Ball · Clara · Pigeons · Strike check in/out · Red Crown check in/out (only with an own cruiser) |
| Emergency | MAYDAY → kind · PAN PAN → kind · Minimum fuel · Hung ordnance · Flameout, high key · Cancel emergency · CSAR pickup · CSAR smoke / flare (kinds: engine failure, fuel (MAYDAY only), hydraulic failure, battle damage, medical, bird strike) |
| General | Radio check · Say again · QNH / weather · Listen to ATIS · Request zone transit · Checkride on/off · Debriefing / Log |
| Settings | Ground crew on/off · Show |

F10 calls are handled like wheel calls, including the pilot voice and the choice of airfield. The F10 menu has the same groups, names and texts as the wheel, with at most 9 entries per level; *General → Select airfield* lists the 8 nearest own or neutral airfields as they were when your menu was built (carriers: use the wheel, or say the name). The wheel hides entries that don't fit your flight state, F10 always shows all of them; a call that doesn't fit is answered as usual (for example *unable*).

If DCS Theatre Control isn't running, you get the message *"DCS Theatre Control is not running – Start menu -> Start DCS Theatre Control, then send again."*

### Typing in the chat (multiplayer)

In a multiplayer mission, a chat message that starts with `ATC>` goes to DCS Theatre Control on the host instead of the chat. You can use the same texts as the wheel:

```
ATC>Ground: request taxi
ATC>Tower: ready for departure
ATC>radio check
ATC>debrief
```

The part before the colon (`Ground:`, `Tower:`, `Approach:`, `AWACS:`, `Tanker:`, `Range:`, `Carrier:`) picks the controller. Without it, the text itself decides, as with voice. The chat is meant for the other players; on the host PC use the wheel or the F10 menu. Typing `ATC>` in the chat as the host has not been tested.

### Text in the game

Every controller call also appears as DCS text:

```
>>> Kutaisi Tower (263.0): Enfield one one, Kutaisi Tower, runway two five, cleared for takeoff, wind calm.
Enfield 1-1: Kutaisi Tower, Enfield 1 1, ready for departure.
```

- **Format:** station and frequency first. `>>>` marks calls addressed to your own group. Your own pilot-voice calls appear with your callsign.
- **Who sees it:** only groups with a player tuned to that frequency in SRS. If SRS doesn't know your radios, you see everything. Guard reaches everyone.
- **How long it stays:** at least 20 seconds, longer for long texts. AI flight chatter stays only 6–8 seconds.
- **Hints are text only, never spoken:** wrong frequency, hostile airfield, "ATC: now …", debriefing, refuelling via the DCS ground crew, and similar.
- **Late calls become text only:** if a call would come too late (more than 45 seconds in the queue, or 20 seconds for an AWACS call; 12 seconds for AWACS threat, merged, leaker and furball calls), you only see it as text. An AWACS call with a BRAA that had to wait is spoken with bearing and range as of the moment it goes out; after a *fox* or *defensive* only urgent calls go out for 5 seconds.
- **Order on a busy frequency:** emergencies and *defending* first, then the short combat calls of the flights (*fox*, *pitbull*, *splash* …), then AWACS *threat*/*merged*/*leaker*/*furball*/*pop-up*, then *commit*/*targeting* and answers, then picture, new group, faded and on-station calls, then other AI chatter. A long picture waiting in the queue doesn't hold up a *pitbull* any more.

### Voices, radio effect and speech pace

Voices are Piper models in the `models` folder of the installation (`%LOCALAPPDATA%\Programs\DCS Theatre Control\models`). You can change them in config.jsonc:

```jsonc
"Voices": {
  "Tower": "en_US-ryan-medium|en_US-ljspeech-medium",
  "Ground": "en_US-bryce-medium",
  "Approach": "en_US-ryan-medium@1.05",
  "ATIS": "en_US-ryan-medium@0.94",
  "Range": "en_US-ryan-medium@1.06",
  "AWACS": "en_GB-alan-medium|en_US-ljspeech-medium",
  "Tanker": "en_US-bryce-medium",
  "JTAC": "en_US-ryan-medium@1.02",
  "FACA": "en_US-bryce-medium@1.04",
  "Crew": "en_US-ryan-medium"
},
"PilotVoice": "en_US-joe-medium"
```

How the voice values work:

- **`@` sets the pitch:** `@0.88` = lower, `@1.05` = higher.
- **`|` lists several voices:** each station (for example "Kolkhi Tower") keeps one of them, so neighbouring airfields sound different.
- **`"random"` takes a random voice:** at each start every station gets one of the installed voices (not the pilot voice) and keeps it while DCS Theatre Control runs. In the settings window: *Random*.
- **Missing voices:** if a voice file is missing, an available voice is used instead (otherwise `en_US-ryan-medium`). More voices: huggingface.co/rhasspy/piper-voices.
- **Crew:** the crew chief at your parking spot, who speaks on your intercom.
- **Carrier:** not in the template; the default `"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02"` is added automatically.
- **`PilotVoice`:** speaks your wheel, F10 and chat calls before the answer. Each player gets a slightly different pitch. `""` = off, which is the same as *off* in the settings window → *Pilot voice*.

| Setting | Default | Meaning |
|---|---|---|
| `"RadioFx"` | `true` | Radio sound on/off. In combat, calls are faster and sound like an overdriven mask microphone. |
| `"RadioFxStyle"` | `"realistic"` | `"realistic"`: compressor and a slightly overdriven voice like a radio's speech clipper, then a narrow band-pass (300–2700 Hz, two filter stages each) with a nasal boost at 1.3 kHz, static within the band, a short squelch burst at the start and end. `"classic"`: the clean sound up to 0.23.29 (band-pass, quiet static, squelch tail). `"strong"`: hard clipped, more nasal, narrower band, the static drops while the controller talks. `"extreme"`: like strong plus grit, crackle and slight fading. Strong and extreme use their own band. |
| `"RadioText"` | `true` | Radio calls also as DCS text on screen. Numbers show as digits there (heading 045, 251.5, Enfield 1-1), the voice still says them digit by digit. `false` = speech only; notes from DCS Theatre Control still appear as text. |
| `"Volume"` | `0.6` | Controller volume in SRS (0–1). Lower it if the voices are too loud. |
| `"ElevenLabsSpeed"` | `1.1` | Default speech pace of the ElevenLabs voices without their own speed, independent of `SpeechRate`: 1 = ElevenLabs normal, higher = faster. Config only; the speed per role is set in the voice table (0.80 to 1.50) and stored as `"id@1.3"` in `ElevenVoices`. |
| `"SpeechRate"` | `0.85` | Speech pace: 1 = Piper standard, lower = faster, higher = slower. The slider in the settings window ranges from 0.70 to 1.50. All voices are balanced to the same pace. |
| `"ReplyPause"` | `1.5` | Seconds of pause between two calls on one frequency (pilot → controller → readback). Slider in the settings window: 0–5 s. |

Volume, pace, pause, radio effect and pilot voice take effect immediately when you save in the settings window (Start menu → **DCS Theatre Control → Settings**).

### ElevenLabs voices (optional)

Instead of Piper, a controller role can speak with a voice from your own ElevenLabs account. It is off by default; without a key nothing changes.

- **Own account and key:** create an API key at elevenlabs.io and enter it in the settings window (Voices page, group *ElevenLabs*) or as `ElevenLabsKey` in `config.jsonc`. Copy the whole key (it starts with sk_) right away, ElevenLabs shows it only once. DCS Theatre Control uses the key of the PC it runs on, which is the mission host. Each installation sets its own key. The key needs the permissions *Text to Speech*, *Voices* (read) and *User* (read).
- **Choose voices:** **Connect** loads the voices of your account (including library voices you added) and the remaining quota. For each role (Tower, Ground, Approach, …) pick a voice or *Piper (as above)*. ▶ plays a sample. In `config.jsonc` the voice IDs go into `ElevenVoices`, for example `"Tower": "idA|idB"`; with `|` each station keeps one of them, like with `Voices`. Pilot voices always stay Piper.
- **Model:** the Flash model `eleven_flash_v2_5` (the fastest ElevenLabs model, on many plans cheaper per character than the others). Speech pace is set per role in the voice table (column next to the voice, stored as `"id@1.3"` in `ElevenVoices`; without its own speed `ElevenLabsSpeed` applies; 1 = normal, higher = faster; above the 1.2 the API allows, DCS Theatre Control adds the rest with ffmpeg), independent of `SpeechRate`; combat and AWACS calls come out faster.
- **Quota:** the settings window shows the remaining characters and the reset date. At every start with a key set, one line in the log shows the same.
- **Costs:** ElevenLabs bills per character. The free plan with 10,000 characters a month is roughly one to two hours of radio. Short fixed phrases are cached during a session.
- **No extra charges:** DCS Theatre Control stops at the characters included in your plan and never uses paid extra characters. ElevenLabs is only used while the remaining quota is known (it is read at start and every 5 minutes, and reduced by every spoken text). If the quota cannot be read, for example because the key lacks the *User (read)* permission, Piper speaks. A text longer than what is left is spoken by Piper, and when less than 1 % of the plan (at least 500 characters) is left, DCS Theatre Control shows one note in the game and uses Piper for the rest of the session. In addition, set a credit limit on the API key in ElevenLabs and keep usage-based billing off in the account.
- **Fallback:** without internet, a failed call is spoken by the Piper voice of that role. If the key is rejected or the quota is used up, DCS Theatre Control shows one note in the game and uses Piper for the rest of the session. Saving the settings tries again.
- **Privacy:** the text of the call is sent to ElevenLabs. The key is removed from the diagnostics zip and from the logs.

### Altimeter setting: hPa or inHg

Controllers give the altimeter setting in the unit your aircraft uses:

- **inHg:** *"altimeter two niner niner two"* for western types: F-14, F/A-18, F-16, F-15, F-4E, F-5, F-86, F-117, A-10, AV-8B, A-4, A-6, T-45, S-3, E-2, E-3, C-130, C-17, KC-135, B-1, B-52, AH-64, UH-1, UH-60, OH-58, CH-47, P-51/TF-51, P-47, F4U, Christen Eagle.
- **hPa:** *"QNH one zero one three"* for every other aircraft (MiG, Su, Mirage, Viggen, JF-17, Ka, Mi, British and German warbirds …).
- **ATIS** goes to everyone, so it gives both: *"QNH one zero one three, altimeter two niner niner two"*.

| Setting | Default | Values |
|---|---|---|
| `"AltimeterUnit"` | `"auto"` | `"auto"` (by aircraft type; ATIS gives both), `"hpa"`, `"inhg"` (all calls and the ATIS in that unit only) |

The same choice is in the settings window → *Altimeter setting*: automatic (by aircraft type) / hPa (QNH) / inHg (altimeter).

### Runway lights

DCS switches on an airfield's lights only after someone contacts its built-in DCS controller. DCS Theatre Control does this for you in the background by briefly operating the DCS radio menu. You don't need to call the DCS controller yourself.

**When it happens:**

- You are the mission host (or flying single player) and you are working with an airfield in DCS Theatre Control.
- You are within 20 NM of that airfield and either inbound (approach, initial, pattern, cleared to land) or on the ground taxiing out or holding short.
- It is dusk or night (sun lower than 6° above the horizon), or the weather is IFR.
- It happens at most once every 15 minutes per airfield and situation.

**Other players (new, not confirmed on a server yet):** for every player this PC cannot press keys for (other multiplayer players, every player on a dedicated server), DCS Theatre Control has the server send the same call natively instead: *Inbound* in the air, *Request startup* on the ground, from the player's aircraft to the airfield. This needs no radio-menu key and no Easy Communication. Every send leaves a line in the server's `dcs.log` (`DcsTheatreControlHook: Befeuerung ...`, or the error).

**When it doesn't happen:**

- A DCS controller dialog is already open, for example after a hot start on the runway.
- DCS "Easy Communication" is off (see Easy Communication below).
- The airfield isn't among the 10 entries that the DCS menu lists.

| Setting | Default | Values |
|---|---|---|
| `"RunwayLights"` | `"silent"` | `"silent"` = lights on, the DCS controller stays quiet. `"dcs"` = the DCS controller's answer is audible for 15 seconds. `"off"` = never. |
| `"CommsKey"` | `43` | DCS radio-menu key as a keyboard scancode (43 = `\` on US layouts, `#` on German). `0` = off. This key also operates the DCS tanker menu. |

The runway-lights choice is also in the settings window → *Runway lights (at night)*: silent / with DCS controller (audible) / off. It takes effect the next time DCS Theatre Control starts.

## Airfield ATC

DCS Theatre Control provides ATIS, Ground, Tower, Approach and Departure at every airfield on the map. It uses only units that are already in the mission and never spawns aircraft. This chapter covers airfield operations from start-up to parking.

### Airfields, callsigns and frequencies

**Which airfields have ATC**

- **Every map, every airfield with a runway.** Runways, elevation and parking spots come live from DCS. On the Caucasus map every airfield also uses the DCS kneeboard charts: CRPs, taxi routes, named holding points, ramps, pattern side and altitude, and the INITIAL point per runway (Tbilisi-Lochini only has taxi routes there). The kneeboard has the page "ATC-3b-Platzrunden" for this. Other maps use a generic procedure built from the terrain.
- **Only friendly and neutral airfields answer.** An enemy airfield stays silent. Instead you get a text note with the nearest friendly airfield as magnetic bearing and distance, for example `Senaki-Kolkhi 270/35 NM`. If an airfield is captured while you are inbound, Approach sends you to the nearest friendly airfield ("Kutaisi is closed, divert Senaki …").
- **Station names** come from the map's radio data. For example, Senaki-Kolkhi is "Kolkhi Tower" and Kutaisi is "Kutaisi Tower". Hyphens in airfield names are spoken as spaces.

**Frequencies**

- **Each airfield has its own frequency.** DCS Theatre Control reads the UHF and VHF frequencies of every airfield from the DCS map. Ground, Tower and Approach all share these frequencies, as they do in DCS. If the map files give an airfield only a VHF frequency (most of the Persian Gulf map), the UHF frequency DCS shows in the F10 map and briefing is added, so UHF-only aircraft such as the F-5E and F-4E can call it too. Airfields without any DCS frequency use the controller frequencies from `config.jsonc` (see below).
  - Because they share a frequency, a handoff names no new frequency: "contact Kutaisi Tower".
  - If you call the wrong controller, the right one answers on the same frequency.
- **ATIS** runs on its own frequency, 263.5 by default (see [ATIS](#atis)).

| Controller | Frequency | Handles |
|---|---|---|
| ATIS | `Frequencies.ATIS` (263.5), or per airfield | Runway, wind, visibility, clouds, temperature, QNH and altimeter, information letter. Continuous broadcast |
| Ground | Airfield frequency | Start-up, IFR clearance, taxi out, taxi to parking |
| Tower | Airfield frequency | Line-up, takeoff, pattern, landing, zone guard |
| Approach | Airfield frequency | Radar vectors, holding, instrument approaches, departure check-in, flight following, zone transit |
| Departure | Same as Approach, unless set separately | Approach after the Tower handoff (see below) |

**When the map has no frequency data**

If DCS Theatre Control cannot find your DCS installation or the map's radio data, it falls back to the controller frequencies in `config.jsonc`:

```jsonc
"Frequencies": { "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5, ... }
```

These frequencies are the same for every airfield. Handoffs then name the frequency: "contact Kutaisi Tower two six five decimal zero".

**Your own frequencies per airfield**

In `frequencies.jsonc` you can give an airfield its own frequency for each controller (ATIS, Ground, Tower, Departure, Approach), for example real-world frequencies. A call on one of these frequencies always goes to that controller, whatever you say. On the map frequency, the content of your call still decides. With a `Departure` entry, Tower hands you off as "contact Nellis Departure two seven three decimal five five". Changes apply as soon as you save. For the format and all rules, see [Custom frequencies per airfield](#custom-frequencies-per-airfield).

**Which airfield you are talking to**

DCS Theatre Control picks the airfield in this order:

1. The airfield you name: "Batumi Tower, Enfield 1-1, …". A name after "contact …" doesn't count.
2. The airfield you chose in the radio wheel under **General → Select airfield**. This choice holds until you land.
3. The airfield whose frequency your SRS radio is tuned to. An airfield you have just tuned takes priority.
4. The airfield you are already working with. After departure this holds until you are signed off, up to 25 NM.
5. The nearest friendly or neutral airfield.

Over SRS, DCS Theatre Control listens on the frequencies of your current airfield and of the two nearest ones.

**Calling the wrong station**

- **Different frequency** (only when the controllers have separate frequencies, see above): the station tells you where to go. "Enfield one one, Kutaisi Tower, contact Kutaisi Ground two six four decimal five."
- **Another airfield on this frequency:** "Enfield one one, this is Kolkhi Tower, you are on Senaki Kolkhi frequency, contact Kutaisi Tower one three four decimal zero."

### Radio basics

- **Format:** station, your callsign, message. "Kutaisi Ground, Enfield 1-1, request startup."
- **Your callsign** comes from your DCS slot, or from `MyCallsign` in the settings.
- **Formation flights:** players in the same group who fly in formation are answered as a flight ("Enfield one one flight"). Clearances apply to the whole flight.
- **AI traffic at the airfield:** AI aircraft and helicopters of your side whose mission route starts at an airfield or ends with a landing there talk to Ground, Tower and Approach on that airfield's frequency: taxi request when they start rolling, takeoff clearance, "inbound for landing", landing clearance, taxi to parking. Helicopters get "air taxi" and "cleared for takeoff from present position" and are cleared to land without a runway. DCS Theatre Control only talks for them. They fly their route from the mission editor and are never started or sent to a hold. You hear them when they are close to you or right before or after you in the landing sequence, or when you have the airfield frequency tuned in SRS within 50 NM. During a MAYDAY at the airfield they stay silent. The pilot side of these calls follows `"AiChatter"` (default `true`).
- **Readbacks, "say again", "confirm", radio checks and "unable"** work the same with every controller: see [Phrasing that is always understood](#phrasing-that-is-always-understood).
- **How to transmit** (SRS, push-to-talk, radio wheel, F10, chat): see [Ways to talk](#ways-to-talk).

### ATIS

The ATIS broadcasts continuously for every airfield that has a player within 40 NM. If several airfields share an ATIS frequency, they take turns. The weather comes from the mission.

If the bulletin changes while its audio is being generated, the continuous broadcast discards the outdated recording. This also applies when the information letter stays the same. Multiple ATIS frequencies at one airfield can broadcast the same current bulletin.

> **ATIS:** Kutaisi information Alpha, time zero eight zero zero Zulu. Runway two five in use, left hand pattern, 2000 feet. Wind two four zero degrees, eight knots. Visibility one zero kilometers or more, sky clear. Temperature one five. QNH one zero one three, altimeter two niner niner two. Tower one three four decimal zero, UHF two six three decimal zero. Advise on initial contact you have information Alpha.

- **Clouds** are given as the cloud base above the airfield ("clouds 2500 feet"). **Wind** is magnetic, and "wind calm" below 3 kt.
- **Altimeter setting:** the ATIS gives both QNH (hPa) and altimeter (inHg). Controllers give the one that matches your aircraft (see [Altimeter setting](#altimeter-setting-hpa-or-inhg)).
- **Instrument weather:** the ATIS adds "Instrument conditions, expect vectors for ILS approach runway two five, localizer …". Without an ILS it says "P A R approach". If terrain requires it, it may give the opposite runway or a circling approach.
- **New letter:** the letter changes when the runway, the wind, the QNH or the visibility changes by a step, or on the full mission hour. Everyone at the airfield (on the ground or within 20 NM) hears: "Attention all aircraft, Kutaisi information Bravo now current, QNH …".
- **Reporting the ATIS:** say the letter on first contact ("information Alpha", "with Alpha", "have Alpha"). If you don't, or you give an old letter, the controller adds "Information Bravo is current" plus the runway and the QNH.
- **On demand:** wheel/F10 **General → Listen to ATIS** plays the ATIS at once.
- **Switching off:** `"Atis": false` turns the ATIS off.

### Runway selection

- **Wind up to 3.5 m/s (about 7 kt):** DCS's main runway is in use. If AI aircraft are seen using the other direction in light wind, DCS Theatre Control follows them. Landing and departure direction are learned separately, so where the AI lands on one end of a runway and departs from the other (Nellis: lands 21, departs 03), DCS Theatre Control uses the same split and the ATIS names both.
- **Stronger wind:** the runway with the most headwind is used. This matches where DCS lands its AI.
- **Parallel runways** are named L/R/C by their position, for example 30L/30R. Landings go to the main runway's side.
- **When the runway changes:** the active runway changes only while you are parked or not working the airfield. A procedure in progress keeps its runway.
- **Asking for a runway:** say "request runway 07" or "runway 30 left". On the ground, add it to your start-up, taxi or clearance request; in the air, ask while inbound. You get it if the tailwind is 10 kt or less:
  - Ground: "runway zero seven approved, …"
  - In the air: "runway zero seven approved", and Approach replans your vectors.
  - More tailwind: "Unable runway zero seven, tailwind one two knots, runway two five in use."
  - A runway request for departure doesn't carry over to your landing.
- **Pattern direction:**
  - Kutaisi: always south of the runway, so runway 07 has a right-hand pattern and runway 25 a left-hand pattern.
  - Elsewhere: left-hand, unless the terrain on the left is more than 300 ft higher than on the right.
  - If the terrain doesn't allow a pattern at all (for example at Khasab), you only get straight-in approaches.

### NOTAMs

Airfields can have NOTAMs. The ATIS reads them before "Advise on initial contact", and the controllers act on them.

- **Random NOTAMs:** with **Settings → Random NOTAMs** (`"RandomNotams": true`, off by default), an airfield has at most one NOTAM per day. It stays the same all day, even after a restart. The possible NOTAMs are:
  - **ILS out of service:** "ILS runway two five unserviceable". In instrument weather Approach vectors you for a PAR approach, otherwise you get a straight-in or visual approach.
  - **Parallel runway closed:** "runway three zero right, one two left closed". Only the runway the DCS AI doesn't use gets closed. If you ask for it: "Unable runway three zero right, runway closed, …".
  - **Bird activity:** "caution, bird activity in the vicinity of the airfield".
- **Your own NOTAMs:** add them per airfield in `config.jsonc`, for example `"Notams": { "Kutaisi": ["ILS 25 unserviceable", "taxiway B closed"] }`.
  - `runway 07 closed` (or `rwy 07/25 clsd`) closes the runway in both directions, and the runway selection skips it. If no runway is left open, the closure doesn't count for the runway selection. The DCS AI ignores NOTAMs and still lands where DCS sends it.
  - `ILS 25 unserviceable` (or `u/s`) takes the ILS out of service.
  - Any other text is read out as written.
- A new NOTAM gives the ATIS a new letter. The atc-log lists the NOTAMs as `[NOTAM]` lines.

### Weather: VFR and IFR

**IFR conditions**

The airfield is **IFR** when the mission visibility is below 5 km or the cloud base is below 600 m (about 2,000 ft) above sea level. Under IFR:

- There is no initial or overhead. "initial" gets "negative, field is I F R. Expect vectors for ILS approach runway two five, localizer …, report inbound to Kutaisi Approach." "overhead" gets "negative, field is I F R, no overhead."
- Approach vectors you onto an **ILS** if the runway has one, otherwise onto a **PAR** approach with glide-path calls. Aircraft without an ILS receiver (F/A-18, F-14, AV-8B, F-5E, F-86, MiG-15/19, warbirds) get a PAR approach instead of the ILS (VFR: straight in).
- "cancel IFR", "VFR" and "request visual approach" are refused.
- Touch-and-go and low-approach practice become radar-vectored instrument circuits.

**Bad weather on first contact**

If the visibility is below 5 km or the ceiling is below 1,000 ft, the controller adds this to the first contact: "Visibility 3 kilometers, ceiling 800 feet." Below 550 m visibility or a 200 ft ceiling, the controller also adds "Say intentions."

**Straight-in by default**

At **night** (sun more than 6° below the horizon), and for types that don't fly an overhead break, "inbound" gets a straight-in or instrument approach. These types are C-130/C-17, C-47, An-/Il-/Tu-, B-1/B-52, KC tankers, E-2/E-3 and S-3. Say "overhead", "VFR" or "cancel IFR" to get the overhead break anyway. ("request visual approach" gives you a visual straight-in approach.)

**Helicopters** do not fly the runway pattern. "Inbound for landing" gets *"proceed direct to the field, report two miles"*, then *"wind calm, cleared to land at the ramp"*. The clearance also comes at two miles without the report, and right away if you call inside 5 NM. You are not part of the landing sequence and nobody tells you to vacate. On the ground, ask Ground for *"air taxi to parking"* or shut down where you are. For takeoff, say *"Tower, ready for departure"* or *"request takeoff from present position"* from the parking spot or while air taxiing, no startup or taxi call needed: Tower checks the runway and final for traffic and gives *"cleared for takeoff from present position"*, otherwise *"hold position, traffic ..."* and the clearance follows by itself. For a runway approach or pattern, name the runway or the approach ("inbound for landing runway 25", "request straight in", "touch and go"). In instrument weather and in an emergency a helicopter is handled like an airplane.

### Ground

All Ground requests work only within 5 km of the airfield. Farther away you get a note to call Approach after takeoff.

#### Start-up

> **You:** Kutaisi Ground, Enfield 1-1, request startup, information Alpha.  
> **Ground:** Enfield one one, Kutaisi Ground, start up approved. Report ready to taxi.

On the first call, if you don't give the current ATIS letter, Ground adds: "Information Alpha is current, runway two five in use, QNH one zero one three."

These phrases count as a start-up request: "request startup", "start up", "request engine start", "ready to start". "Engines started" does not.

#### IFR clearance

> **You:** Kutaisi Ground, Enfield 1-1, request IFR clearance to Batumi.  
> **Ground:** Enfield one one, Kutaisi Ground, cleared to Batumi airport via radar vectors, after departure fly runway heading, climb and maintain 3000, expect flight level one five zero ten minutes after departure, departure Kutaisi Approach, squawk four two one six.  
> **You:** Cleared to Batumi, runway heading, 3000 feet, squawk 4216, Enfield 1-1.  
> **Ground:** Enfield one one, readback correct.

- **Clearance limit:** without a destination, the clearance limit is the nearest friendly airfield in the departure direction. The F10 menu **Ground → IFR clearance** lists airfields by distance.
- **Cruise level** follows the semicircular rule: FL150 eastbound, 14,000 ft westbound. A destination closer than 40 NM gets a low level. The level is never less than terrain plus 2,000 ft.
- **Destination by ICAO code:** "request IFR clearance to Uniform Golf Sierra Bravo" (or "UGSB") works like the name, for names the speech recognition gets wrong. The Caucasus airfields have their codes built in; on other maps add `"icao": "ETMN"` to the airfield's entry in a chart file (see [Own airfield procedures](#own-airfield-procedures-chartsjsonc)).
- **Departure from the chart file:** "request IFR clearance, Dream departure" puts the departure into the clearance ("cleared to Dream via the Dream departure, climb and maintain ..."; the last fix of the departure is the clearance limit, with a named airfield it stays "cleared to Creech airport via radar vectors, after departure fly the Dream departure ...") and keeps it for the takeoff clearance, as with "request taxi, Dream departure".
- **Range as destination:** "request clearance to Three Lakes Range, FYTTR departure" makes the range the clearance limit: "cleared to Three Lakes Range via the FYTTR departure, climb and maintain ...", without a departure "cleared to Three Lakes Range via radar vectors, after departure fly runway heading, ...". After takeoff Departure steers you toward the range. Say the zone name as in the mission or its call sign with "range" ("Dogbone Range" for the zone "R-62A Dogbone Range"). The range is a trigger zone with the word Range in its name, see [Range](#range). A named airfield wins over a range.
- **Enemy destination:** "unable clearance to …, say alternate destination."
- **Readback check:** only the squawk code in your readback is checked ("squawk 4216").
- **Own Departure frequency:** if the airfield has one in `frequencies.jsonc`, the clearance says "departure frequency two seven three decimal five five" instead of "departure Kutaisi Approach".
- **In the air:** "request IFR to Senaki" gets a pop-up IFR clearance from Approach.

#### Taxi out

> **You:** Kutaisi Ground, Enfield 1-1, request taxi, departure west.  
> **Ground:** Enfield one one, Kutaisi Ground, taxi to holding point runway two five via November, Delta. Squawk four two one six. Hold short runway two five, report ready for departure.

- **Route:** only Kutaisi gives taxiway names. Other airfields say "taxi to holding point runway two five".
- **QNH:** given only on the first call, and only if you didn't give the ATIS letter. "request startup and taxi" answers both requests at once.
- **Squawk:** a VFR squawk comes with the taxi clearance. If you have an IFR clearance, you already have a squawk.
- **Separate Tower frequency:** "Hold short runway two five, contact Kutaisi Tower … when ready for departure."
- **Progressive taxi:** while taxiing, "request progressive taxi" repeats the taxi route. Where DCS has a taxi network for the airfield (all Caucasus airfields), Ground gives no clock directions and only calls "wrong way, turn around" with the route if you taxi away from your destination, and asks "say intentions, do you require assistance?" if you stop on a taxiway for 90 seconds. Without a network you get directions such as "holding point runway two five at your 2 o'clock, 450 meters", updated each time the distance halves and ending with "…, hold short of runway two five".

**Ground warnings while you taxi**

| Situation | Ground or Tower says |
|---|---|
| Rolling from your spot without a taxi clearance (faster than 5 kt, more than 100 m) | "hold position, say intentions." |
| Leaving the taxi route to the holding point clearly (more than 75 m for 10 s) or rolling over the holding point towards the runway (needs the DCS taxi network and a named holding point) | "hold position, say intentions." (once per taxi clearance) |
| Faster than 30 kt on a taxiway | "reduce taxi speed." |
| Crossing or oncoming traffic you must give way to (right before left; you always give way to AI) | "hold position, give way to the Hornet on your right." … later: "continue taxi." |
| Traffic ahead in the same direction | "follow the Viper ahead." |
| "ready" called before you have a taxi clearance | "negative, you are not cleared to taxi. Request taxi." |
| "ready" called while still taxiing | "negative, you are not at the holding point. Continue taxi to holding point runway two five …, report ready for departure." |

#### After landing: taxi to parking

> **Tower:** Enfield one one, welcome to Kutaisi. Vacate right via Alpha or Bravo. Report vacated.  
> **You:** Kutaisi Ground, Enfield 1-1, runway vacated, request taxi to parking.  
> **Ground:** Enfield one one, taxi to Ramp North via November, parking spot one two, at your 2 o'clock, 350 meters.

- **Exit instruction:** at airfields without a chart, "Vacate runway when able". With a separate Ground frequency: "Contact Kutaisi Ground … when vacated."
- **Traffic behind you:** if there is traffic within 3 NM on final behind you, Tower adds "Expedite vacating, traffic F-16 on 2 mile final."
- **Asking too early:** asking for taxi while still on the runway gets "report runway vacated."
- **No call:** if you don't call within 30 s of leaving the runway, Tower reminds you once: "contact Kutaisi Ground."
- **Parking spot:** you get your own spot if it is free, otherwise the nearest free one. Spots already assigned to other players are skipped. Ground gives the direction once, and again only if you drift away (or each time the distance halves with "progressive").
- **Ramp only:** with `"AssignParkingSpot": false` in `config.jsonc` Ground names just the ramp from `charts.jsonc` ("taxi to Ramp West via Alpha") and you park where you like on it. Airfields without a named ramp still get a parking spot. For a single airfield only: `"ramp_only": true` in its `ground` section in `charts.jsonc`.
- **On your spot:** "you are on your parking position, shut down at your discretion."
- **When you count as parked:** after 30 s stopped on the apron, or when you shut down your engines at a spot. This ends the flight and writes the debriefing. If Ground gave you a parking spot, stopping counts only within 100 m of that spot, and only after the taxi clearance. Parked somewhere else, for example on your squadron's ramp: report "Nellis Ground, Enfield 1-1, at parking, shutting down", Ground answers "roger" and the flight ends there.

### Tower: departure

#### Ready for departure

> **You:** Kutaisi Tower, Enfield 1-1, holding short runway 25, ready for departure.  
> **Tower:** Enfield one one, after departure exit via C R P west, not above 2200 until leaving the control zone, runway two five, wind two four zero degrees, eight knots, cleared for takeoff.

You can say "ready", "ready for departure", "holding short" or "holding point". You must be within 700 m of the threshold, or on a runway.

**Takeoff clearance variants**

| Your plan | After-departure part |
|---|---|
| VFR, airfield with a chart | "exit via C R P west, not above 2200 until leaving the control zone". The CRP is the one you named; without one, Tower takes the standard CRP of the runway (Kutaisi: runway 25 → west, 07 → east). Chart hints are added, for example "stay exactly on track, restricted area UR-R one five two" for the Abinsk exit at Krymsk |
| VFR with direction, other airfields ("request taxi, departure north") | "leave the control zone northbound, not above …" |
| VFR without direction, other airfields | "own navigation, not above … until leaving the control zone" |
| IFR clearance | "fly runway heading, climb and maintain 3000" |
| Closed pattern ("ready for departure, closed pattern") | "runway two five, wind …, cleared for takeoff, left closed traffic approved, report base." |
| Practice approaches in instrument conditions ("ready for departure, practice approach") | "after departure fly runway heading, climb and maintain 3000, …, cleared for takeoff", after liftoff "contact Approach", after "airborne, climbing" radar vectors. A plain "closed pattern": "closed traffic not approved, I F R conditions." |

**When Tower holds you**

| Situation | Tower says | What happens next |
|---|---|---|
| Landing traffic within 4 NM | "hold short runway two five, traffic Hornet on 3 mile final." | Tower clears you **automatically** once the traffic is beyond 4 NM, or after 3 min if it is beyond 2.5 NM |
| Aircraft rolling on the runway, nothing on final | "runway two five, line up and wait, traffic on the runway." | Automatic clearance when the runway is clear. With traffic on a 2.5–6 NM final: "cleared for immediate takeoff, traffic …" |
| Opposite-direction landing traffic | "hold short runway two five, opposite direction traffic, … runway zero seven." | Automatic clearance when clear |
| Another aircraft already cleared or lined up | "hold short runway two five, number 2 for departure." | Automatic clearance when clear |
| MAYDAY traffic within 15 NM | "hold short runway two five, emergency traffic inbound." | Automatic clearance when clear |

You don't need to call again. Tower calls you.

**Things that cancel or stop a takeoff**

| Situation | Tower says |
|---|---|
| Before your takeoff roll (below 30 kt): traffic enters the runway, a landing aircraft is inside 1.5 NM, or opposite traffic is inside 4 NM | "hold position, cancel takeoff clearance, traffic on the runway." |
| You taxi away from the holding point for 30 s | "takeoff clearance cancelled, contact Kutaisi Ground." |
| You say "abort", "rejecting", "stopping" or "cancel takeoff" | "roger. Vacate … Report ready for departure." |
| You enter a runway without clearance | "hold position! You are not cleared onto runway two five." (deviation) |
| Takeoff roll without clearance (above 30 kt; above 40 kt after "line up and wait") | "stop immediately, I say again, stop immediately! You are not cleared for takeoff." (deviation) |
| Airborne without clearance | "you departed without takeoff clearance. Report intentions." (deviation) |

**Spawning on the runway**

If you spawn on the runway, you are treated as lined up and waiting. Call "ready for departure" to get your clearance; Tower never clears you without that call, however long you wait. If you start the takeoff roll without a clearance, you get "stop immediately, … You are not cleared for takeoff." above 40 kt, and a deviation (see [Mandatory reports](#mandatory-reports)).

**Wake turbulence**

If a heavy aircraft (KC-135, KC-10, E-3, A-50, Il-76/78, C-17, C-5, B-52, B-1B, Tu-95/142/160, An-124, KJ-2000) has just departed or landed on the same runway axis, or is on final ahead of you, Tower adds "Caution wake turbulence."

#### Handoff and Departure check-in

At about 500 ft above the airfield, Tower hands you to Departure (Approach, or the airfield's own Departure frequency):

> **Tower:** Enfield one one, contact Kutaisi Approach.  
> **You:** Kutaisi Approach, Enfield 1-1, airborne, passing 1500.  
> **Approach:** Enfield one one, Kutaisi Approach, radar contact, 3 miles west of the field. Resume own navigation, maintain VFR.

- **Check-in phrases:** "airborne", "passing …", "climbing …", "departed", "out of …", "with you", or just the station and your callsign.
- **No squawk yet:** Approach first gives "squawk …", then "radar contact" a few seconds later.
- **IFR:** "radar contact, … Fly heading 280, climb and maintain flight level one five zero."
- **VFR still inside the zone:** "Continue as cleared, report leaving the control zone." When you then say "leaving the control zone", you get "roger, resume own navigation, squawk 7000, frequency change approved. Good day."
- **If you don't check in:** Approach doesn't identify you by itself. 60 s after the handoff, or at the zone edge or the exit CRP, Tower reminds you once: "contact Kutaisi Approach now" (with the frequency if it differs from the one you are on; with an own Departure frequency "contact Kutaisi Departure now, two seven three decimal five five"). 60 s later: "no contact with Kutaisi Approach, radar service not provided" (VFR: plus "squawk 7000, frequency change approved"; IFR: deviation). See [Mandatory reports](#mandatory-reports).
- **Leaving the zone before the handoff** (for example a low departure): "leaving control zone, squawk 7000, frequency change approved. Good day."
- **VFR, after "report leaving the control zone":** if you don't report, you get "report leaving the control zone." at the zone edge or the exit CRP. 1 NM outside the zone (at least 30 s later): "I show you clear of the zone, radar service terminated, resume own navigation, squawk 7000, frequency change approved. Good day." and a deviation.
- **15 NM from the airfield:** Departure signs you off: "radar service terminated, squawk 7000, frequency change approved."
  - IFR to another airfield: instead you are handed to that airfield's Approach: "contact Batumi Approach …"
  - If the mission has a friendly AWACS: "contact Overlord …"

**Requests while departing**

- **Altitude:** "request higher" or "request 8000 feet". Approach replies "climb and maintain …", or "unable, traffic" / "unable, minimum altitude …".
- **Heading:** "request heading 270" gets "fly heading two seven zero, approved."
- **Direct:** "request direct Batumi" gets "cleared direct Batumi, turn left heading …, 45 miles."

### Tower: arrival

#### Overhead break: initial and break

Approach vectors you to the **initial point**: about 2 NM (4,000 m) before the threshold on the extended centreline, at pattern altitude. Pattern altitude is the airfield elevation plus 1,500 ft, rounded to 100 ft; at Kutaisi it is 2,000 ft. Approach then hands you to Tower:

> **Approach:** Enfield one one, turn left heading two five zero, on course, 6 miles from initial, maintain 2000, contact Kutaisi Tower, report initial for overhead break.  
> **You:** Kutaisi Tower, Enfield 1-1, initial runway 25.  
> **Tower:** Enfield one one, runway two five, cleared break left hand. Report final.  
> **You:** Enfield 1-1, base, gear down, full stop.  
> **Tower:** Enfield one one, runway two five, wind two four zero degrees, eight knots, cleared to land.

- **Weather on first contact:** if Tower is your first contact (you were not handed off) and you gave no ATIS letter, the break clearance also includes the wind and the QNH.
- **Sequence:** "number 2, follow the F-16C on downwind, runway two five, cleared break left hand."
- **Flights:** "initial, 2 second break" gets "2 second break approved."
- **Too far away:** "initial" counts only on the centreline (within 0.5 NM) and near the initial point. Otherwise you get: "negative, you are 8 miles from initial. Fly heading …, 2000 feet, report initial runway two five."
- **Base call:** "base" (or "final") after the break is your landing call. If the telemetry shows your gear up and you didn't say "gear down", Tower first says "check wheels down."
- **Calling "final" on the initial** gets "roger, report base." Tower never clears you to land before the break.
- **No initial call:** at the initial point Tower asks once, "Enfield one one, Kutaisi Tower, report initial." If you continue past it without calling, 1 NM later you get: "no break clearance, continue straight through, re-enter initial runway two five, report initial."

**Pattern checks after the break**

- On the wrong side: "pattern is south of the runway, left hand pattern runway two five." At other airfields: "wrong side, …"
- More than 500 ft off pattern altitude on downwind: "check altitude, pattern altitude 2000 feet."
- Above the zone limit (pattern altitude plus 500 ft): "check altitude, pattern altitude …"
- Traffic on final ahead: "extend downwind, number two, traffic …, I will call your base." Then: "turn base now, number two, follow the traffic, report final."

#### Overhead join

- **Kutaisi via CRP North:** "proceed overhead, 2000 feet, contact Kutaisi Tower, report overhead."
- **Calling "overhead"** within 2.5 NM of the runway centre gets "join left hand downwind runway two five, 2000 feet, report final." Farther away you get: "negative, you are 4 miles north of the field. Fly heading …, report overhead."
- **Terrain:** if terrain rules out the approach to the active runway, Approach can route you "for overhead join runway 31 via the extended centerline runway 13".
- **Other pattern calls:** "downwind" or "base" in the pattern gets "number one, report final" (or "number 2, follow the …").

#### Straight-in

> **You:** Kutaisi Approach, Enfield 1-1, request straight in.  
> **Approach:** Enfield one one, Kutaisi Approach, straight in approach runway two five approved, QNH one zero one three. Fly heading two four zero for six mile final. Maintain 2500. Contact Kutaisi Tower.  
> **You:** Kutaisi Tower, Enfield 1-1, four miles final, gear down.  
> **Tower:** Enfield one one, runway two five, wind …, cleared to land.

- **How you are routed:** within 8 NM, if the terrain is clear and you come from the approach side, you go direct to a 6-mile final. Otherwise Approach gives you radar vectors to final, also when you are behind or beside the runway (for example right after takeoff): Approach then keeps you until you are on final and hands you to Tower there.
- **Altitude:** on or below the glide path, but never below terrain clearance.
- **ILS runways:** "maintain 2500 until established, cleared ILS approach runway two five, localizer …"
- **Calling "initial" on a straight-in** gets "make straight in runway two five, report four miles final."

#### Pattern work

| You say | Effect |
|---|---|
| "touch and go", "closed pattern", "pattern work", "circuits", "practice" (alone, or with "ready" or "inbound") | Touch-and-go circuits: "cleared touch and go, left closed traffic approved, report base." You go straight back to downwind; circuits are counted ("Pattern 2 (touch and go). To end: Tower → final, full stop.") |
| "low approach", "practice approach", "practice ILS/TACAN/VOR/instrument" | "cleared low approach". After IFR or straight-in practice, Approach gives you new vectors at once |
| "the option" | "cleared for the option": touch-and-go or full stop, your choice |
| "low pass", "fly by" | "cleared low pass, not below 500, after the pass climb and maintain 3000". No pattern afterwards. From outside the pattern: "report five miles final runway two five" |
| "full stop" | Ends pattern work; the next approach is a landing |

#### Landing clearance and sequence

- **Clearance:** "Enfield one one, runway two five, wind …, cleared to land." (or cleared touch and go, low approach, …)
- **Sequence:** if there is traffic ahead: "number 2, follow the Hornet on 3 mile final, continue approach."
- **Runway occupied:** "continue approach, traffic on runway."
- **Calling "final" when you are not on final:** "negative, I don't have you on final. You are 6 miles north of the field. Report final runway two five when established."
- **Lined up on another runway:** "check runway! You are lined up for runway zero seven, runway two five in use. Join left hand downwind runway two five, 2000 feet."
- **Parallel runways:** if you are clearly lined up on the parallel runway (heading within 10°, within the inner third of the spacing, inside 5 NM), the clearance switches to that runway.
- **Gear still up on final:** if your gear is still up between 2.5 and 0.3 NM and you are below about 800 ft (250 m) above the ground, Tower calls "check wheels down!"
- **Low on final:** more than 200 ft below the 3° glide path inside 2.5 NM gets "low altitude alert, check your altitude immediately." This is said once per approach.
- **Without a landing call:** there is no landing clearance. Tower asks once, "report final", at about 2.5 NM on final (or on base). Still without a call inside 0.8 NM or below 300 ft: "go around, no landing clearance, …, report base" (IFR or straight-in: missed approach) and a deviation. After your call, the clearance comes as soon as the runway and the traffic ahead allow it (see [Mandatory reports](#mandatory-reports)).

#### Go-around

| Situation | Controller |
|---|---|
| You: "going around" / "go around" (VFR) | "roger, climb and maintain 2000, join left hand downwind runway two five, report base." (with pattern work: "roger, left closed traffic approved, report base.") |
| You: "going around" / "missed approach" (IFR or straight-in) | "roger, go around. Fly runway heading, climb and maintain 3000, contact Kutaisi Approach." (see Missed approach below) |
| Runway blocked or MAYDAY traffic inside 4 NM, and you are inside 0.8 NM | "go around, I say again, go around, traffic on runway, climb and maintain 2000, join left hand downwind runway two five, report base." |
| Going around without a call while you hold a landing clearance (300 m past the threshold, still above 200 ft) | "I show you going around, confirm? Climb and maintain 2000, join left hand downwind runway two five, report base." The landing clearance is cancelled, plus a deviation. IFR or straight-in: the same question, then the missed approach. |
| Landing after Tower sent you around, or without a clearance | Deviation in the debriefing |

"Go around" is accepted only during an approach to this airfield. Otherwise you get: "say intentions."

### Approach

#### Check-in and radar vectors

> **You:** Kutaisi Approach, Enfield 1-1, 25 miles west, 8000 feet, inbound for landing, information Alpha.  
> **Approach:** Enfield one one, Kutaisi Approach, identified, 25 miles west. Runway two five in use, wind two four zero degrees, eight knots, QNH one zero one three. Expect vectors to initial runway two five for overhead break. Turn left heading zero nine zero, 20 miles from initial, descend and maintain 5000, speed 300 knots, downwind.

- **Check-in phrases:** "inbound", "landing", "recovery", "rejoin", "full stop", "with you", or the station and your callsign.
- **Within 4 NM of the airfield,** Tower answers instead: "runway two five, wind …, QNH …. Join left hand downwind, 2000 feet, report final."
- **The vector plan:** Approach takes you via downwind and base, with a 30° intercept onto the centreline.
  - VFR: to initial.
  - Straight-in or IFR: to the final approach course, with a gate at 10, 8, 6 or 4 NM.
- **Terrain:** the plan uses the terrain map and never descends you below the minimum vectoring altitude: terrain plus 1,000 ft, or plus 2,000 ft in mountains. If terrain blocks the active runway, the plan may use the opposite runway (up to 10 kt tailwind) or a circling approach: "Due to terrain, expect …".
- **When Approach talks:** every call gives a heading. Distance, altitude, speed and leg are mentioned only when they change. Descents come in steps along a 2.5° profile. When the sequence changes, Approach says "No traffic ahead, you are number one" or "You are number 2, 1 aircraft ahead".
- **Handoff to Tower:** only shortly before the gate (within 2 NM of it, at most 1,000 ft above the gate altitude) or at the gate at the latest. If you join the centreline farther out, Approach keeps you, steps you down along the profile ("descend and maintain 4000", the gate altitude only once the profile at your position gets there) and hands you off near the gate. VFR traffic gets "on course, 6 miles from initial, maintain 2000, contact Kutaisi Tower, report initial for overhead break." IFR traffic gets the approach clearance (below).
- **CRPs:** The chart of each airfield says which CRPs apply to which runway (kneeboard page "ATC-3b-Platzrunden"). At Kutaisi, North and South are always allowed, West only for runway 07 and East only for runway 25. If you fly to one yourself, report it ("C R P south", also with several words such as "C R P black sea"). Approach then sends you to initial or overhead and hands you to Tower about two minutes before the CRP. A CRP that isn't allowed gets "negative, C R P east is not available for runway zero seven. Enter via C R P …". CRPs that are for departures only (for example Abinsk at Krymsk) are not accepted on arrival. At Anapa the southern arrival CRP is called "south" and the departure CRP "exit south". Airfields without a chart and other maps have no CRPs: "negative, no reporting points at Senaki Kolkhi", followed by vectors.

#### Altitude and speed instructions

- **Altitude:** "descend and maintain …", "climb and maintain …", or "maintain …" for the same altitude. All altitudes are what your altimeter reads when set to the airfield QNH.
- **Speed:** given only within 25 NM, farther out only for the 250 kt limit below 10,000 ft (named with the descent clearance).

  | Aircraft | Speeds |
  |---|---|
  | Jets | VFR 300 kt. Straight-in, by remaining track: 300 kt, below 20 NM 250 kt, below 10 NM 200 kt. At most 250 kt below 10,000 ft |
  | Props and warbirds | 200 / 170 / 140 kt |
  | A-10, L-39, C-101 | 250 / 200 / 160 kt |
  | Helicopters | No speed assignments |

  If you are too close behind the aircraft ahead (3 NM, or 5 NM behind a heavy): "reduce speed to 170 knots for spacing." Near the gate: "reduce to final approach speed".
- **Say airspeed:** after a speed assignment you have 90 s to comply. If you are still more than 60 kt off and not slowing down, Approach asks "say airspeed." Answer with your speed: "Kutaisi Approach, Enfield 1-1, 340 knots", or use wheel **Approach → Report airspeed**, or press Enter.

  | Your answer | Approach |
  |---|---|
  | Within 30 kt of the assignment | "roger." |
  | Further off | "roger, reduce speed to 300 knots." (once) |
  | "unable" | "roger, resume normal speed." |
  | No answer within 30 s | "resume normal speed." |

- **Say altitude / heading / position:** if a controller asks for one of these, Enter sends your current value.
- **Deviations** (more than 7°, 500 ft or 30 kt off, and not correcting):

  | Deviation | Approach says |
  |---|---|
  | Large (more than 30° or 1,000 ft) | Repeats the heading, or says "check altitude, climb and maintain …" or, if you are too high: climbed without clearance "verify altitude, maintain …", the second time "climb not authorized, descend and maintain …"; not yet down from a descent "descend and maintain …" again; "expedite descent, maintain …" only when traffic is at your altitude |
  | The same correction ignored three or more times | "verify heading/altitude" → new vectors or "… immediately" → "say intentions" → "you are not following instructions, you are removed from the sequence. Approach cancelled …" (deviation) |

#### Requests under vectors

| You say | Approach |
|---|---|
| "request direct" | Approved only if you are number one, the terrain is clear and you are not too high: "direct approved, turn left heading …". Otherwise "unable, …" |
| "request heading 270" under vectors | "unable, …" (vectors continue) |
| "request higher" / "request lower" / "request 6000 feet" / "request flight level 200" | "climb/descend and maintain …". Higher under radar vectors: far out (more than 25 NM track to the gate) approved in one block – if you are already above, your present altitude ("maintain 14000"), otherwise up to FL200 (props 10,000 ft), but only as high as still lets you make the gate on the normal profile; the altitude stays until the profile needs the descent, which then comes as "descend at pilot's discretion, maintain …". Closer in: "unable higher, expect lower shortly, maintain …" (traffic: "unable higher, traffic, maintain …"); a request for higher never gets "descend". "request descent at pilot's discretion": "descend at pilot's discretion, maintain …" (down to 1,000 ft above the gate altitude); until 10 NM before the gate you descend when you like, no reminders. Or "unable, minimum altitude …" / "unable, traffic". In the hold: "unable, maintain … in the hold, I will call you." Once you have been handed to Tower: "negative, continue as cleared." |
| "request runway 07" | "runway zero seven approved." The plan is rebuilt |
| "VFR", "cancel IFR", "visual recovery" (VFR weather) | "roger" (with "cancel IFR": "roger, I F R cancelled"), then "Expect vectors to initial …" |
| "request straight in" while being vectored | "roger, straight in approach approved." The plan is rebuilt |

#### ILS, PAR and visual approaches

**ILS** (the runway has a localizer in the map data):

> **Approach:** Enfield one one, 12 miles from touchdown, maintain 3000 until established, cleared ILS approach runway two five, QNH one zero one three, contact Kutaisi Tower.

- **The clearance comes with the last turn toward the centreline** (ILS and PAR). The turn is at most 30° and meets the centreline at least 2 NM before the gate. Closer to the gate, the limit is 20°, and only with a ceiling at least 500 ft above the minimum vectoring altitude and 3 miles visibility. If you are already close to the centreline, you get a turn of 10 to 30° onto it, never a parallel heading.

Aircraft without an ILS receiver (F/A-18, F-14, AV-8B, F-5E, F-86, MiG-15/19, warbirds) are not cleared for the ILS; they get a PAR approach instead (VFR: straight in).

The controller only monitors an ILS approach: no glide-path calls, just the one low-altitude alert.

**PAR** (IFR without an ILS, or an emergency without an ILS). With your first call to Tower the controller sets up the talk-down, then talks you down to the threshold with a call about every 5 to 10 seconds, each one 2.5 seconds after the previous one has ended:

> **Tower:** Enfield one one, Kutaisi Tower, P A R final. This will be a P A R approach to runway two five, decision height two hundred sixty feet. Do not acknowledge further transmissions. If no transmissions are received for five seconds on final approach, execute missed approach.  
> **Tower:** Enfield one one, on glidepath, begin descent, on course.  
> **Tower:** Enfield one one, five miles from touchdown, slightly above glidepath, coming down, slightly right of course, turn left heading two four eight.  
> **Tower:** Slightly above glidepath, on course.  
> **Tower:** Enfield one one, at decision height, on course.  
> **Tower:** Over landing threshold.

- **Do not acknowledge.** Just fly. If you hear nothing for 5 seconds on final, execute the missed approach (lost communication).
- **A PAR needs a long final.** Approach brings you onto the final course at least 8 NM from the threshold, level at the altitude named with the clearance ("maintain ..."), and clears you once, with the last turn. Inside about 8 NM, Approach first vectors you out so that you meet the glidepath from below about 6-7 NM out. The descent starts with "begin descent" from Tower. With Tower and Approach on the same frequency the talk-down starts by itself after the handover, without a call to Tower; with your first call to Tower you always get the setup, never a landing clearance first.
- If you are still off the centreline at the last turn, Approach gives you a heading that converges with it (10-30°, allowing for wind); Tower's talk-down takes it from there.
- Before the glidepath you get course only and "approaching glidepath", then "on glidepath, begin descent". If you descend more than 200 ft below the cleared altitude before that, you hear "check altitude, maintain ...". After "begin descent" every call has glidepath and course, and the distance every whole mile from 6 to 1.
- During the talk-down Tower makes no general broadcasts on the frequency (no new ATIS announcement); you get the new information later.
- Terms: "slightly/well above/below glidepath", "slightly/well left/right of course", with the trend "coming down", "coming up", "going further above/below/left/right" or "correcting"; "increase/reduce rate of descent"; "turn left/right heading ..." (just "heading ..." only when you are already on it). The heading is exact and allows for wind.
- The landing clearance is relayed inside the talk-down.
- **Safety limits:** between 3 NM and the decision height, more than 0.6° below or 1.2° above the glidepath, or inside 2 NM more than 2.5° off course: "Enfield one one, too low for safe approach, if runway not in sight, execute missed approach." with the missed-approach instructions (likewise "too high", "too far left/right of course").
- A call every 5 to 10 s means about 30 to 40 calls per approach; with ElevenLabs voices that counts against your characters.

**Visual approach** (VFR weather only):

> **You:** Kutaisi Approach, Enfield 1-1, request visual approach.  
> **Approach:** Enfield one one, Kutaisi Approach, radar contact, 15 miles west of the field, QNH …. Expect visual approach runway two five, report field in sight.  
> **You:** Field in sight.  
> **Approach:** Enfield one one, Kutaisi Approach, cleared visual approach runway two five, QNH …. Contact Kutaisi Tower.

- If you already said "field in sight" in the request, you are cleared at once.
- "negative field in sight" gets "roger, report field in sight."
- If you haven't reported the field 4 NM before the threshold, you get the normal straight-in or instrument approach instead.

#### Holding and expected approach time

Approach puts you in a hold if any of these apply:

- Two or more aircraft are in the pattern (within 4 NM, below about 3,000 ft above the airfield).
- Players arrive in sequence and you are not next.
- Another aircraft has declared MAYDAY.

> **Approach:** Enfield one one, Kutaisi Approach, identified, 30 miles west. Runway two five in use, … Fly heading zero eight five, descend and maintain 5000, speed 230 knots, hold on the two six zero radial, 15 DME, 14 miles to go, I will call you there. Expected approach time three five, you are number 3.  
> *(at the fix)* **Approach:** Enfield one one, hold on the two six zero radial, 15 DME, orbit left hand, maintain 5000, speed 230 knots.  
> *(later)* **Approach:** Enfield one one, leave the hold, turn right heading …

- **Holding fix:** 15 NM from the airfield, away from the final and departure paths, chosen for low terrain. It is given as a TACAN radial/DME if the airfield has TACAN. Otherwise you get "hold at present position" or "… miles to the holding point".
- **Altitude:** the lowest level is the zone limit rounded up to the next 1,000 ft, plus 1,000 ft per place in the sequence. Two aircraft near each other never get the same level. You are stepped down as aircraft ahead leave: "maintain 4000, you are number 2."
- **Speed:** 230 kt, 200 kt for props, none for helicopters.
- **Expected approach time:** given once as the minute of the mission clock ("expected approach time three five"). It is repeated only if it changes by 5 min or more ("revised expected approach time …"). Without a mission clock: "expect approach in 6 minutes".
- **Checks in the hold:** if you drift off, or are more than 30 kt off speed, you get a heading or speed reminder. More than 500 ft off altitude gets "check altitude, maintain 5000."
- **Leaving the hold:** when it's your turn, you are released with a heading that points roughly toward the approach, within 2 min.

#### Separation

Approach and Departure keep you apart from other traffic, players and AI alike. The pieces in one place:

- **Altitudes:** you only get an altitude that is free: no traffic within 3 NM and 1000 ft on the way there, and no conflict in the next 60 s. Otherwise you stay where you are until the traffic has passed. Under vectors the next descent step comes later; on a request you hear "unable higher, traffic, maintain 5000."
- **Holding:** the stack is separated by 1000 ft per aircraft. You get the next lower level when the aircraft ahead has left it.
- **Final:** 3 NM behind the aircraft ahead, 5 NM behind a heavy. If you get too close: "reduce speed to 170 knots for spacing." In the pattern: "extend downwind, number two", and "go around" if the runway is not free in time.
- **Sequence:** from two aircraft in the pattern on, arrivals wait in the hold with an expected approach time.
- **Last resort:** a traffic alert with an avoidance heading and altitude, see below.
- AI aircraft fly as DCS flies them; DCS Theatre Control does not steer them in flight. You are separated around them.

#### Traffic information and traffic alerts

| When | Call |
|---|---|
| First contact, vectors | "Traffic, Viper, 3 miles south of the field, 1500 feet." |
| Conflict within 60 s (closer than 1.5 NM and 700 ft) under vectors or on approach | "traffic alert, traffic 2 o'clock, 3 miles, same altitude. Turn right heading one two zero immediately, climb and maintain 5000." No other instructions for the next 30 s. The avoidance altitude is temporary: afterwards Approach returns to your vector altitude (or your present altitude if you have descended below it meanwhile) |
| AI departure climbing into your path | "turn right heading …, traffic 11 o'clock, 4 miles, departing aircraft, climbing through 3000 feet." |
| In the pattern: traffic not talking to Tower, closer than 0.5 NM within 30 s | "traffic 2 o'clock, 1 mile, FA-18C, 1500 feet, no contact with Tower." |

- **Answering:** "traffic in sight" or "tally", "looking", "negative contact" or "no joy". Approach answers "roger." After "traffic in sight" there are no more calls on that aircraft until it is more than 6 NM away.
- **Whose traffic:** radar advisories cover only your own side and neutrals; enemy aircraft are the AWACS's job. Tower reports everyone in the pattern.
- **Escort and formation:** an aircraft that has stayed with you for a minute (within 2.5 NM and 1500 ft, same general direction) counts as your escort or formation partner, for example an AI escort spawned during the mission. Approach gives no traffic advisories or traffic alerts on it until it has left the formation for 20 s.

#### Terrain warning

You get this warning if you are under radar service (vectors, hold, departure after the handoff, or flight following), more than 5 NM from the airfield, and less than 500 ft above terrain now or within the next 60 s:

> **Approach:** Enfield one one, low altitude alert, check your altitude immediately. The minimum altitude in your area is 4500 feet.

It is said once per flight. Say "terrain in sight" to acknowledge it ("roger"); after that there are no more terrain warnings.

#### Missed approach and practice approaches

On an IFR or straight-in approach, a go-around becomes a missed approach in two steps:

> **Tower:** Enfield one one, roger, go around. Fly runway heading, climb and maintain 3000, contact Kutaisi Approach.  
> **You:** Kutaisi Approach, Enfield 1-1, missed approach.  
> **Approach:** Enfield one one, Kutaisi Approach, identified. Turn right heading three four zero, climb and maintain 3000, … Say intentions.

- **Missed-approach altitude:** the zone limit or the terrain 10 NM ahead, rounded to full thousands.
- **No check-in:** Approach doesn't vector you without your check-in. After 45 s Tower reminds you: "contact Kutaisi Approach now". 60 s later: "no contact with Kutaisi Approach, continue runway heading, maintain 3000, contact Kutaisi Approach now", plus a deviation. A late check-in still gets you vectors (see [Mandatory reports](#mandatory-reports)).
- **Practice approaches** (low approach or touch and go under IFR or straight-in) go straight back into vectors, without "say intentions". Each approach is counted ("Approach 2 (low approach). To end: Approach → full stop.").

#### Cancel approach

- **You:** "cancel approach", "abort approach", "cancel landing", "leaving the pattern".
- **Approach:** "roger, approach cancelled, resume own navigation, QNH …. Call me when ready for another approach."
- **Leaving without a call:** if you fly away from an approach, you first get "I show you leaving the control zone, say intentions." 3 NM later: "approach cancelled, frequency change approved."

### Center

After takeoff there is often no station for the en-route part. The Center closes that gap: it follows you under its own name and frequency (default 268.5), calls traffic, gives direct routes and hands you to the destination's Approach 40 NM before it. It is the flight following procedure, just no longer under the airfield's name.

**Names per map** (blue / red):

| Map | Blue | Red |
|---|---|---|
| Caucasus | Tbilisi Control | Rostov Control |
| Persian Gulf | Emirates Control | Tehran Control |
| Syria | Nicosia Control | Damascus Control |
| Sinai | Tel Aviv Control | Cairo Control |
| Kola | Bodo Control | Murmansk Control |
| Germany Cold War | Langen Radar | Berlin Control |
| Falklands | Mount Pleasant Control | Comodoro Control |
| Nevada | Los Angeles Center | same as blue |
| Mariana Islands | Guam Center | same as blue |
| Afghanistan | Kabul Center | same as blue |
| Iraq | Baghdad Control | same as blue |

Normandy, The Channel and the WWII maps have no Center; an unknown map uses "Center". Set your own names with `CenterNames` in `config.jsonc`.

**When you get to the Center**

- **IFR:** at 15 NM Departure hands you to the Center if your destination is more than 50 NM away or missing. If the destination is closer, it goes to that airfield's Approach as before.
- **Flight following from the field:** when you leave the approach area (20 NM) the field hands you over: "contact Tbilisi Control two six eight decimal five for further flight following."
- **VFR without flight following:** unchanged, Departure releases you at 15 NM.
- **Own AWACS:** if an AWACS of your side is closer than 100 NM it has priority: "contact Magic two five one decimal five."

**Requests** (radio wheel "Center", F10 `AWACS / Tanker / Center`, or by voice):

- **Check in:** "Tbilisi Control, Enfield 1-1, checking in, flight level 250." Reply: "radar contact", then the Center calls traffic.
- **Request altitude:** "request higher", "request lower", "request flight level 280".
- **Request direct:** "request direct Batumi". Reply: "cleared direct Batumi".
- **Leaving frequency:** "Tbilisi Control, Enfield 1-1, leaving frequency." Reply: "radar service terminated, frequency change approved."

**End of the Center service**

- **40 NM before the destination:** descent, altimeter and "contact Batumi Approach".
- **Sector change:** with several sectors you hear "contact Nellis Control two seven zero decimal zero" as soon as you fly into another one.
- **Own AWACS in range:** see above.

**Several sectors** (`CenterSectors`): each entry has a name, frequency, centre point (`Lat`/`Lon` on every map, or `X`/`Z` in metres), `RadiusNm` and optionally `Side` ("blue" or "red"). The nearest centre point whose radius you are inside applies. Without a matching sector the map's Center applies. `Lat`/`Lon` are exact on Caucasus; on other maps DCS Theatre Control converts them with the mission's own coordinates (about 100 m off), so they work from the first mission data on. Sectors can also go into `frequencies.jsonc` as `"CenterSectors": [ … ]` (examples at the top of that file), above the map headings for every map or under a map heading for that map only. They are added to the ones in config.jsonc.

**Own GCI or CRC** (`"Gci": true` in a `CenterSectors` entry): the entry is a ground radar controller instead of a Center, for example a CRC on Cold War Germany: `{ "Name": "Backlight", "Freq": 262.1, "Lat": 50.1, "Lon": 8.4, "RadiusNm": 120, "Side": "blue", "Gci": true }`. Inside its radius it works like the AWACS under its own name and frequency: check-in, picture, BOGEY DOPE, vectors, handover after departure. It answers when no AWACS of your side is up, or when you call it on its own frequency while an AWACS is up. It sees what your side's radars see (AWACS, early-warning radars of the mission).

The Center is a module of its own ("Center" in setup and in the settings window, on by default). Deselected, it stays silent and is missing from the radio wheel and the F10 menu; Departure then hands you over as before.

### Airspace

#### Control zone

- **Size:** every airfield has a control zone with a 5 NM radius. At Kutaisi it reaches out to the CRPs, about 9 NM.
- **Height:** it extends up to 3,000 ft above the airfield.
- **VFR limit inside:** pattern altitude plus 500 ft.

#### Zone transit

> **You:** Kutaisi Approach, Enfield 1-1, 12 miles west, 3000 feet, request zone transit, eastbound.  
> **Approach:** Enfield one one, Kutaisi Approach, cleared to cross the Kutaisi control zone overhead, eastbound, not below 3500, QNH …, runway two five in use, report clear of the zone.  
> **You:** Enfield 1-1, clear of the zone.  
> **Approach:** Enfield one one, frequency change approved.

- **Phrases:** "transit", "crossing", "cross the …", "overflight", "pass through". Within 5 NM, Tower answers.
- **Transit altitude:** 1,000 ft above the pattern and above the terrain in the zone, rounded up to 500 ft.
- **Below it:** "check altitude, not below 3500, pattern traffic below."
- **Players in the pattern** are told: "traffic, Viper crossing overhead eastbound, 3500 feet."
- **Busy airfield:** "remain outside the control zone, expect transit in 4 minutes."
- **No report:** 1 NM past the zone edge: "I show you clear of the zone, frequency change approved."
- **Inbound or in the pattern:** "unable zone transit, say intentions." The wheel entry shows only in flight outside the landing flow.

#### Flight following

> **You:** Kutaisi Approach, Enfield 1-1, request flight following.  
> **Approach:** Enfield one one, Kutaisi Approach, squawk five three two one.  
> **Approach:** Enfield one one, radar contact, 12 miles west of the field, QNH …. Flight following, report leaving frequency.

- **What you get:** traffic advisories within 5 NM and ±1,500 ft ("traffic, 10 o'clock, 4 miles, southbound, 500 feet above, Hornet"), and "traffic no longer a factor" when the traffic is gone. If you said "negative contact", you get an update after 30 s. Traffic alerts and terrain warnings also apply.
- **It stays with you** when you change airfield.
- **To end it:** "cancel flight following" or "leaving frequency" gets "radar service terminated, squawk 7000, frequency change approved."

#### US airspace terms (FAA)

On the US maps (Nevada, Marianas) the controllers use FAA terms instead of the ICAO "control zone". Suggested by rmac7664 (#90).

- The airspace is "Delta airspace" (class D by default): "after departure exit via Craig, remain at or below 5000 until clear of the Delta".
- You don't report leaving it. The controller calls it: "leaving Nellis Delta airspace, radar service terminated, squawk VFR, frequency change approved."
- Transit: "transition approved, overhead the field northbound at or above 5000 …", and the controller calls "clear of the Delta, frequency change approved" when you are through.
- Entering without contact: "you are entering Nellis Delta airspace, …". Class C and D only need two-way contact, so "without clearance" is said only for class B.
- "Clear of the Delta", "leaving the Delta" and "leaving Nellis Delta airspace" are understood, and so is the old "leaving the control zone".
- Per airfield in `charts.jsonc`: `"airspace": "B"`, `"C"`, `"D"`, `"E"` or `"CTR"` (ICAO control zone). For all airfields: `"AirspaceTerms"` in `config.jsonc`, `"auto"` (default, FAA on Nevada and the Marianas), `"faa"` or `"icao"`.
- The kneeboard airfield page says "Class D surface area" instead of "Control zone".

#### Zone guard

With `"AirspaceWatch": true` (the default), Tower watches the control zone.

**Who is called:** you, if you enter the zone without contact and could get in the way of the pattern, the final or departure path, or traffic that is actually there.

1. Tower tells you where you are and turns you away, or asks you to climb:

   > **Tower:** Enfield one one, Kutaisi Tower, you are entering the Kutaisi control zone without clearance, 4 miles north of the field, crossing the final approach course runway two five, turn left heading zero one zero, remain clear of the control zone.

   A text tip shows the legal way in: wheel **General → Request zone transit**, or **Approach → Inbound for landing**.
2. After 30 s without a reply, if you are still close: "turn right heading three six zero, leave the control zone immediately, traffic in the pattern."
3. When you leave: "leaving the control zone. Possible pilot deviation, advise you contact Kutaisi Tower after landing." This goes into the debriefing.

**Other cases**

- **Crossing the active runway low** without clearance: "you crossed the active runway without clearance." (deviation)
- **No ATC contact at all on this flight:** you are called as "Unidentified aircraft 4 miles north of Kutaisi, heading 180, 2000 feet, …".
- **Not tuned to the airfield frequency (SRS):** the call goes out on **Guard** (243.0 / 121.5): "…, Kutaisi Tower on guard, … Contact Kutaisi Tower one three four decimal zero."
- **Landing:** if you are clearly landing (gear down, or slow and descending on final), Tower only asks "say intentions".

**The guard stays silent:**

- for helicopters
- within 5 min of any ATC contact
- with flight following, or while another procedure is running
- for the first 60 s after takeoff
- with enemy aircraft within 20 NM
- above the top of the zone

If you are checked in with AWACS, only the pattern and the runway are watched.

With `"AirspaceWatch": false`, only the safety calls remain. There are no "possible pilot deviation" calls and no debriefing entries.

### Transponder (IFF)

DCS Theatre Control reads your transponder from SRS: the Mode 3 code, the IDENT button and Mode 4. SRS gets it from the cockpit in modules with IFF export, otherwise from the SRS overlay. Without SRS, everything below is skipped.

- **Squawk 7700** is always noticed (after 5 s, so a code you only dial through doesn't count): *"Enfield one one, Kutaisi Approach, observed squawk 7700, say nature of emergency."* Then declare as usual (see [Emergencies](#emergencies)). If you have already declared, nothing more is said.
- **VFR code** when the controller releases you: *"squawk 7000"*, on the US maps (Nevada, Mariana Islands) *"squawk VFR"* (1200).

With **Check transponder** in the settings (`"IffCheck": true`, off by default, because in some modules, such as the F-14, the transponder sits in the back seat):

- **Code check:** when Approach or Departure assigns a code in the air, it asks *"squawk 4521 and ident"*. Your IDENT identifies you at once (*"radar contact, …"*). Without it, radar contact comes after 20 s if the code is right.
- **Wrong code or transponder off:** *"reset transponder, squawk 4521"* or *"not observing your transponder, squawk 4521"*. It's said once more, then you get radar contact anyway. Under radar service, a wrong code is pointed out again after 20 s, at most twice per flight. The second time goes into the debriefing.
- **Squawk 7600** (radio failure): *"observed squawk 7600. If you read, squawk ident."* Your IDENT answers: *"ident observed. Continue, expect runway 25."*
- **AWACS:** at check-in without Mode 4: *"radar contact, parrot sour, picture …"*. With Mode 4 on, nothing extra is said.

### Emergencies

| You say | Response |
|---|---|
| "mayday mayday mayday, engine failure, request immediate landing" within 5 NM, or on a final inside 6 NM | **Tower:** "roger mayday, runway two five, wind …, QNH …, cleared to land, emergency services standing by." You may land on any runway you are lined up on |
| Same, farther out | **Approach:** "roger mayday, all traffic is holding. Turn …, descend at your discretion, maintain … Runway two five available, QNH …, say souls on board and fuel remaining." (not after a wheel/F10 call, it already names both). Tower clears you to land at about 5 NM. Any answer to the question gets "roger"; Enter suggests "25 minutes fuel, one soul on board" |
| Emergency call on the ground | The wheel/F10 call is "MAYDAY MAYDAY MAYDAY, Kutaisi Ground, Enfield 1 1, engine failure, shutting down." Answer: "roger mayday, emergency services are on the way. Hold position." Without the kind of emergency: "…, say nature of emergency." |
| "pan pan, pan pan, pan pan, …" | Same procedure: you get priority, but other traffic doesn't hold |
| A second emergency call while your emergency is running | "roger mayday, continue as cleared." |
| "high key" / "flameout, high key" during your own emergency (real flameout, also in IMC) | "report low key." At "low key, gear down": "runway two five, wind …, cleared to land." (SFO practice: only VMC and without another emergency) |
| "cancel emergency" | Under radar vectors: "roger, emergency cancelled, continue as cleared." With landing clearance: "roger, emergency cancelled, runway two five, cleared to land." From the initial or the pattern: "Join left hand downwind, 2000 feet, report base." Otherwise (far out, no emergency running) just "roger." |
| "minimum fuel", "low fuel", "fuel critical", "bingo" | "roger minimum fuel, number 2, expect approach in 3 minutes." or "…, expect no delay." No priority |

- **Wheel and F10:** **Emergency → MAYDAY / PAN PAN →** engine failure, fuel (MAYDAY only), hydraulic failure, battle damage, medical, bird strike.
- **Which airfield:** if you haven't named or selected an airfield and aren't tuned to one, the emergency goes to the nearest suitable friendly or neutral airfield. Runways of 1,800 m or longer are preferred.

**What a MAYDAY means for everyone else at the airfield**

| Who | What happens |
|---|---|
| Aircraft within 15 NM, not on short final | Leave the pattern or the vectors and hold: "emergency in progress, leave the pattern, fly heading …, hold …, I will call you." |
| Departures | "hold short runway two five, emergency traffic inbound." |
| Landing traffic | Within 8 NM, no new landing clearances ("continue approach, emergency traffic"). Within 4 NM: go-around |
| Aircraft landing ahead of the emergency | "expedite vacating, emergency traffic 6 miles" |

### Landing grade and debriefing

**Landing grade**

Every touchdown on a runway gets a grade, shown as game text. Four parts score up to 25 points each:

| Part | 25 points | Lower |
|---|---|---|
| Glide path (average deviation, final 0.3–3 NM) | ≤ 50 ft | ≤ 100 ft: 18, ≤ 200 ft: 10 |
| Centreline (average, same section) | ≤ 15 m | ≤ 35 m: 18, ≤ 70 m: 10 |
| Touchdown point | 100–500 m past the threshold | ≤ 800 m: 15, longer: 5, short of the threshold: 0 |
| Sink rate | ≤ 300 ft/min | ≤ 500: 20, ≤ 700: 12 |

- Glide path and centreline are scored only if you flew a straight final long enough.
- **Result:** **OK** at 85 or more, **Fair** at 70 or more, **No grade** at 50 or more, otherwise **Cut**. Example: `Landing grade Kutaisi runway 25: OK (88/100) – Glide path Ø +40 ft, Centerline Ø 12 m, Touchdown 320 m past the threshold, Sink rate 280 ft/min.`

**Debriefing**

The debriefing collects:

- landing grades and pattern or practice-approach counts
- approaches without an initial call
- deviations with mission time, for example `Deviation: takeoff without clearance Kutaisi 25 (09:14)`
- the number of calls the controller rejected
- range, tanker, carrier and AWACS entries

When you park after a flight, it is shown automatically and saved to `%LOCALAPPDATA%\Programs\DCS Theatre Control\debrief\<date>_<time>_<callsign>.txt`. You can open it at any time with wheel or F10 **General → Debriefing / Log → Debriefing**.

If the name is already taken, the next report ends in `-2.txt`, then `-3.txt`. If the destination is locked, DCS Theatre Control keeps the completed report in `%LOCALAPPDATA%\DCS Theatre Control\pending-debriefs`. The running app retries the export every 30 seconds, including after a restart. The flight counts once in the logbook. If the app reports that the debriefing is held in memory, restore write access before closing it.

**Deviation types:** takeoff without clearance; runway entered without clearance; landing without clearance; landing after go-around; airspace violation; runway crossed without clearance; removed from the sequence; taxi without clearance; approach without contact; no landing report; go-around without report; no check-in with departure (IFR); no check-in with approach after missed approach; no report "leaving the control zone"; no report "clear of the zone". Carrier, tanker and range add their own (approach time passed without "commencing", contact or approach to a tanker without clearance, no "off" call on the range).

**Logbook**

Every flight that ends with the debriefing goes into the logbook `%LOCALAPPDATA%\Programs\DCS Theatre Control\logbook.json`, one per player name. The last line of the debriefing shows the totals, for example `Logbook (12 flights): 9:40 h (FA-18C_hornet 7:10, F-16C_50 2:30), 23 landings (4 at night) at 6 airfields, 9 patterns, 11 traps (3 at night, 2 Case III), Boarding Rate 85 %, GPA 3.12, 2 bolters, 5 tanker contacts, 1 deviation`.

- **What counts:** flight time per aircraft type (from the first time above 30 m until the debriefing), landing grades per airfield, patterns, LSO grades (a trap with a wire, a bolter, GPA over all graded passes), tanker contacts, range passes and deviations. Boarding rate = traps / (traps + bolters).
- **Night** is after the end of civil twilight (sun more than 6° below the horizon). Landing grades and LSO grades at night are marked "(night)" in the debriefing, Case III traps "(Case III)".
- **Milestones** appear as their own lines, for example `Milestone: first night landing`, `Milestone: first Case III trap`, `Milestone: 100th landing`, `Milestone: first tanker contact`, `Milestone: first flight in the F-16C_50`, `Milestone: 10 flight hours`.
- **Starting over:** delete `logbook.json`. If the file can't be read, DCS Theatre Control leaves it as it is and says so in the debriefing.

### Checkride

An instructor rides along on the intercom and checks three patterns, an approach with a go-around and a landing. Start it with "request checkride" on any controller frequency or with wheel/F10 **General → Checkride on/off**. You need to fly solo and be within 10 NM of the selected airfield. You work the radio yourself: ask the tower for the touch and go, the low approach and the full stop.

1. **Three patterns with touch and go.** On downwind: pattern altitude ±100 ft, ground track within 10° of the reciprocal, airspeed within ±10 kt of the middle of the leg.
2. **Approach with go-around.** An ILS if the runway has one, otherwise a straight-in approach on a 3° glide path. Be established on final at 3 NM or more. From 3 to 0.5 NM, stay within three quarters of full scale: localizer 1.9°, glide slope 0.5°. The instructor calls "Minimums" at 200 ft above the airfield. Go around then, and not below 150 ft.
3. **Full-stop landing in the touchdown zone:** past the threshold and within the first 900 m (the first third on short runways).

- A deviation counts after it has lasted 5 s. The instructor calls it once per leg ("Check altitude.", "Check heading.", "Check glide slope.", "Check localizer.").
- After the landing you hear "Checkride complete. Passed, well done." or "Not passed:" with the items. The debriefing has the details, for example `Checkride Kutaisi: failed – pattern 2: altitude +180 ft, touchdown 1100 m past the threshold, touchdown zone ends at 830 m`. The logbook counts checkrides and how many you passed.
- "cancel checkride" or the wheel entry again ends it. Flying more than 15 NM from the airfield cancels it too.

### Mandatory reports

**Principle:** you report your position yourself, as in real military flying. The controller does not report it for you. If you don't report, you first get a prompt. If you still don't report, a real consequence follows: no clearance, a go-around, a wave-off, or no radar service. Deviations go into the debriefing.

| Required report (what you say) | Prompt if you don't | Consequence if you still don't |
|---|---|---|
| **Initial:** "Kutaisi Tower, Enfield 1-1, initial runway 25" | At the initial point: "report initial" | 1 NM past initial: "no break clearance, continue straight through, re-enter initial runway two five, report initial." |
| **Overhead:** "…, overhead" | Over the field (0.7 NM): "report overhead" | 1.5 NM later: "no clearance to join, remain outside the pattern, say intentions." |
| **CRP** (Kutaisi): "…, C R P north" | Only once the CRP lies behind you (you flew over it without a call), Approach: "report C R P north". You can report from 2.5 NM before the point and right over it. | 2 NM past it: "say position, remain outside the control zone" (no handoff) |
| **Landing call:** pattern "base, gear down (full stop)"; straight-in or ILS "four mile final, gear down" | At about 2.5 NM on final, or on base: "report final" | Inside 0.8 NM or below 300 ft: "go around, no landing clearance, …, report base" (IFR or straight-in: missed approach), plus a deviation |
| **First call before entering the zone** (Approach or Tower) | Zone guard: "…, say intentions" | Inside 1 NM on final: "go around, you are not cleared to land", plus a deviation |
| **Tower check-in after "contact Tower"** ("…Tower, Enfield 1-1, initial / overhead / four mile final") | Only if Tower has its own frequency: after 60 s, or within 5 NM of the field, Approach says "contact Kutaisi Tower now, <freq>" (on a shared frequency the prompts above apply) | No landing clearance; the landing-call rule above applies |
| **Going around:** "…, going around" | "I show you going around, confirm?" | Landing clearance cancelled, "…, report base", plus a deviation |
| **Departure check-in:** "…Departure, Enfield 1-1, airborne, passing 2000" | 60 s after the handoff or at the zone edge, Tower: "contact Kutaisi Approach now" (own Departure frequency: "contact Kutaisi Departure now, <freq>") | 60 s later: "no contact with Kutaisi Approach, radar service not provided". IFR: deviation. VFR: "…, squawk 7000, frequency change approved" |
| **Missed-approach check-in:** "…Approach, missed approach, climbing 3000" | After 45 s, Tower: "contact Kutaisi Approach now" | 60 s later: "no contact with Kutaisi Approach, continue runway heading, maintain 3000, …", no vectors until you check in, plus a deviation |
| **Leaving the control zone** (after "report leaving the control zone"): "…, leaving the control zone" | At the edge or the exit CRP: "report leaving the control zone" | 1 NM outside: "I show you clear of the zone, radar service terminated, resume own navigation, squawk 7000, …", plus a deviation |
| **Transit complete:** "…, clear of the zone" | 0.5 NM outside: "report clear of the zone" | 1 NM outside: "I show you clear of the zone, frequency change approved", plus a deviation |
| **Taxi to parking:** "…Ground, runway vacated, request taxi to parking" | "contact Kutaisi Ground" (30 s after vacating) | Faster than 5 kt and more than 150 m from the runway without clearance: "hold position, you are not cleared to taxi. Request taxi.", plus a deviation |
| **Ready for departure** (also after spawning on the runway): "…, ready for departure" | none | Rolling without clearance: "stop immediately, … You are not cleared for takeoff.", plus a deviation |

In an airfield hold you don't need to report "established". Approach calls you at your expected approach time.

**These calls stay controller-initiated:** radar vectors, traffic information and traffic alerts, low-altitude alerts, "check wheels down", go-arounds for an occupied runway or an emergency, the takeoff clearance after "ready", stop calls, the Tower-to-Departure handoff at about 500 ft, PAR corrections, taxi conflicts, "extend downwind" and "turn base", emergency landing clearances, the approach clearance once you are established, and the zone guard.

The same principle applies at the carrier (ball call, commencing, see you at ten), at the tanker (visual, pre-contact) and at the range (in hot, off); see those chapters.

### Phrase table

Keywords are recognised anywhere in your call. Start with "<Airfield> <Controller>, <callsign>, …".

| You say (keywords) | Where | What happens |
|---|---|---|
| "request startup", "start up", "request engine start", "ready to start" | Ground | Start-up approved (the first call adds ATIS, runway and QNH) |
| "request taxi" (+ "departure north", + "runway 07") | Ground | Taxi to the holding point, squawk, hold short |
| "request startup and taxi" | Ground | Both at once |
| "request progressive taxi" | Ground, while taxiing | Directions to the holding point or to parking |
| "say again taxi route" | Ground, while taxiing | Repeats the taxi route |
| "request crossing runway two one left" | Ground, while taxiing | Clearance to cross that runway, or "hold short" until it is free |
| "request IFR clearance (to Batumi)", "clearance", "IFR to" | Ground (in the air: Approach) | IFR clearance with squawk; read back the code → "readback correct" |
| "ready", "ready for departure", "holding short" (+ "closed pattern") | Tower | Takeoff clearance, line up and wait, or hold short |
| "abort", "rejecting", "stopping", "cancel takeoff" | Tower, when cleared or lined up | Clearance cancelled, "vacate …, report ready for departure" |
| "airborne", "passing 2000", "climbing", "departed", "out of", "with you" | Departure/Approach after takeoff | Radar contact (a squawk first if needed) |
| "leaving the control zone" | Approach, after it was requested | Signed off, squawk 7000 |
| "inbound (for landing)", "landing", "recovery", "rejoin", "full stop" | Approach (Tower within 4 NM) | Radar vectors, holding, or pattern join |
| "inbound for pattern work, touch and go" | Approach | Vectors, then circuits |
| "request straight in", "VFR straight in", "request vectors to final", "ILS", "instrument", "TACAN/VOR/PAR approach", "radar approach", "IFR" | Approach | Straight-in or instrument approach |
| "request visual approach" / "field in sight", "runway in sight", "have the field" | Approach | Visual approach once the field is reported |
| "VFR", "cancel IFR", "visual recovery" | Approach | Overhead or initial instead of an instrument approach (VFR weather only) |
| "request runway 07" / "runway 30 left" | Any | Runway request (up to 10 kt tailwind) |
| "request higher/lower", "request 6000 feet", "request flight level 200" | Approach | New altitude or "unable" |
| "request heading 270", "request direct (Batumi)" | Approach | Heading approved or direct / "unable" |
| "<n> knots", "airspeed 340", "slowing", "unable speed" | Approach, after "say airspeed" | roger / one correction / resume normal speed |
| "C R P north/south/east/west" | Approach (Kutaisi) | Sent to initial or overhead, handed to Tower |
| "initial (runway 25)" (+ "2 second break") | Tower | Break clearance, or "negative, … report initial" |
| "overhead" | Tower | Join downwind, or steered to the overhead |
| "downwind", "base", "break" | Tower | Sequence number; "base" after the break = landing call |
| "final" (+ "full stop" / "touch and go" / "low approach" / "the option") | Tower | Landing or option clearance, sequence, or "negative" |
| "touch and go", "closed pattern", "pattern work", "circuits", "practice" | Tower | Circuits approved, laps counted |
| "low approach", "practice ILS", "low pass", "fly by", "the option", "full stop" | Tower/Approach | Sets the option for the next approach |
| "going around", "go around", "missed approach", "going missed" | Tower/Approach | Pattern go-around, or missed approach (IFR) |
| "cancel approach", "abort landing", "leaving the pattern" | Approach/Tower | Approach cancelled, resume own navigation |
| "request zone transit", "crossing", "overflight", "pass through" / "clear of the zone" | Approach (Tower within 5 NM) | Transit clearance / signed off |
| "request checkride" / "cancel checkride" (any frequency) | Instructor (intercom) | Checkride tasks / cancelled |
| "request flight following", "radar service", "traffic advisories" / "cancel flight following", "leaving frequency" | Approach | Flight following on / off |
| "traffic in sight", "tally", "looking", "negative contact", "no joy", "blind" | Approach/Tower | "roger", advisory status noted |
| "terrain in sight" | Approach | Terrain warning acknowledged |
| "request separate landing", "split", "radar trail" | Approach (flights) | Each member reports individually |
| "runway vacated", "clear of runway", "taxi to parking" | Ground after landing | Taxi to a parking spot |
| "mayday", "pan pan" / "cancel emergency" | Any | Emergency handling / emergency cancelled |
| "minimum fuel", "low fuel", "fuel critical", "bingo" | Approach/Tower | Acknowledged, sequence and delay |
| "unable" | Any | "roger, say intentions" (on the ground: "hold position") |
| "say again", "repeat", "say last", "didn't copy" | Any | Last call repeated or updated |
| "confirm …", "verify …" | Any | "affirm …" / "negative …" or repeat |
| "radio check", "comm check", "how do you read" | Any | "read you five" |
| "request weather", "QNH", "wind", "which runway", "runway in use" | Any | Wind, QNH, runway in use |
| "good day", "thanks", "bye" | Any | "good day" |
| "roger", "wilco", "copy", "start up approved", just your callsign, readback of numbers | Any | No answer |

Pressing Enter in the wheel always sends the suggested next call, or the answer to the controller's last question.

### Warbirds / WWII

DCS Theatre Control has a 1944 mode for warbirds, built from the community addon DCS-ATC-WWII by boatmpls (GPL-3.0). It works per pilot: a P-51 on the Caucasus gets 1944 radio while an F-16 next to it stays modern. The option `"Warbirds"` in config.jsonc decides who counts as a warbird pilot:

- `"auto"` (default): the map is Normandy, The Channel or Marianas WWII, or your aircraft type is a P-51, TF-51, P-47, F4U, Bf 109, FW 190, Spitfire, I-16, Mosquito, C-47, A-20, B-17 or Ju 88.
- `"on"`: always. `"off"`: never.

What changes for a warbird pilot (part 1 of the mode, radio only):

- **Units:** speeds the controller gives are in miles per hour ("reduce speed to 205 miles per hour"), the altimeter is in inHg ("altimeter two niner niner two") unless `"AltimeterUnit"` is `"hpa"`.
- **No instrument flying:** a VFR departure is never refused because the field is IFR, and there is no "advise ready to copy IFR clearance", no ILS, no instrument conditions in the ATIS.
- **No radar service:** no squawk codes, no "radar service terminated", no minimum-altitude, terrain or "check altitude" alerts. "Radar contact" becomes "receiving you".
- **1944 wording:** Ground, Approach and Departure of a field all call themselves "<field> Tower", the AWACS or GCI calls itself "Fighter Control". Your own calls and the replies use the 1944 phrases, for example "request permission to start engines", "ready for takeoff", "cleared to start engines", "clear the runway when able", "bandit" instead of "bogey", "formation" instead of "group". This changes what you hear and read, not what DCS Theatre Control understands.
- **Pattern:** on the WWII maps an airfield without chart data gets a pattern altitude of 1000 ft above the field (1500 ft elsewhere).
- **Recognition:** "finals", "tallyho", "dispersal", "injun" and "request bandit dope" are understood (for everyone).
- **Charts:** `charts\charts-warbirds.jsonc` (90 Normandy and Channel airfields by boatmpls) is loaded like your own `charts*.jsonc` files.

Part 2, the radio wheel and the F10 menu of a warbird pilot:

- **1944 labels:** "Request Engine Start", "Request Taxi", "Ready for Takeoff", "Going Around", "Request Tactical Picture", "Request Bandit Dope", "Mayday / Emergency", "Altimeter & Weather" and so on. The calls behind them are the same.
- **Nothing modern:** no IFR clearance, progressive taxi, ILS / straight in, traffic pattern calls (initial, overhead, base), tanker, Center, PAN PAN, ATIS or checkride entries.
- **One "Tower" menu:** Ground, Tower and Approach are merged. In the air it starts with **Inbound**, **Request Permission to Land** and **Clear of Traffic**; on the ground you see start-up, taxi and ready for takeoff. These three send the existing inbound, landing request and "leaving the pattern" calls.
- **Flight / Wingman:** Rejoin Formation, Cover Me, Engage Bandits, Attack My Target, Attack Ground Targets, Finger Four and Return to Base go to your AI wingmen like the spoken orders (this PC only, same DCS radio menu path).
- **En-route controller (off by default):** set `"WarbirdCenter": true` in config.jsonc and the WWII maps get a controller "Neptune Control" (Normandy), "Channel Control" (The Channel) or "Forager Control" (Marianas WWII), or your own `CenterSectors` entry without `"Gci"`. It does what the Center does on other maps: check in for flight following, radar contact, and the handover to the tower of your destination, in 1944 wording with the SCR-522 sound. The "Center" entries then appear in the wheel; for the F10 menu set `warbirdCenter = true` in `DcsTheatreControlOptions.lua`. Fighter Control stays as it is.
- **Fighter Control:** the AWACS entry, with the 1944 names and without the sort, tanker and combat calls.
- **F10 menu:** same labels and the same hidden entries, decided per player when the menu is built (WWII map or warbird type). The F10 menu does not know the `"Warbirds"` setting of config.jsonc; to force it there, set `warbirds = "on"` or `"off"` in `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`.
- Other aircraft keep the normal wheel.

Part 3, arrival, landing and flares:

- **Inbound** (*"inbound"*, *"returning to base"* or the wheel entry): the Tower answers in one call, no radar vectors and no "contact Approach". You get distance and heading to the field (between 1.5 and 120 NM), the runway in use, left or right hand pattern with its altitude, wind, altimeter in inHg and the pattern traffic within 6 NM (*"Pattern is clear."*, *"One aircraft in the pattern, 2 miles north of the field."*, *"Two aircraft in the pattern."*), then *"Call for landing when in sight."* Inside 4 NM the call goes straight to the landing clearance.
- **Request Permission to Land** (*"permission to land"*, *"request landing"*, *"field in sight"* or the wheel entry): *"cleared to land, green flare"* at any distance, with the usual checks (runway occupied, number two in the sequence, emergency traffic) giving the usual answers instead.
- **Clear of Traffic** (*"clear of traffic"*, *"leaving the pattern"*, *"leaving frequency"* after departure): *"roger, clear of traffic, switch to Fighter Control"*. You leave Tower control.
- **Runway clear** after landing (*"runway clear"*, *"clear of the runway"*): *"roger, clear of the runway, taxi to parking"* with the normal taxi-in instructions.
- **Very flares** at the field, 52 m beside the runway centre, a few seconds after the spoken clearance: green for takeoff and landing clearance and once more on short final (within 1.8 NM, below 950 ft), red for go around and stop immediately, yellow for hold short and continue approach. Same colour at one field at most every 8 seconds. The mission script fires them, so this needs the DCS Theatre Control mission script (not only the app).
- **Mayday:** the answer adds the nearest friendly airfield with distance and heading, and that field fires three red flares and orange smoke (once per field and 10 minutes). The reply ends with "Switch to Channel B." and Channel B is set to that field (see part 4).

Part 4, radio crystals (SCR-522, channels A to D):

- **Where the channels come from:** the mission script reads channels 1 to 4 of your aircraft's radio from the mission (A to D); if the mission has none it uses the addon defaults for the type (for example 105.0, 124.0, 122.0, 125.0 for the P-51D). It also finds your home field (the airfield nearest to your spawn point, within 12 km) and the destination (the last landing waypoint of your route). This is done only for warbird slots.
- **Who answers:** it is decided per pilot, the airfield frequencies of other pilots do not change. A call on **Channel A** goes to the Tower of your home field, on **Channel B** to the Tower of your arrival field, on **Channel C** to Fighter Control and on **Channel D** to your flight (wingman orders). The answer goes out on a channel of your radio, never on the UHF frequency of the airfield: on the channel you called on, otherwise on A for the home field and B for the arrival field. The SCR-522 is VHF only, so a UHF frequency tuned on your other SRS radio does not select an airfield. A tuned Channel A or B decides the airfield even if another airfield uses the same frequency. Channels B, C and D are monitored as well. A jet on the same frequency is handled as before. If A and B share a frequency, Channel B counts once you are airborne and more than 3 NM from home, otherwise Channel A.
- **Arrival field (Channel B):** the mission destination, unless you change it. Say *"channel B Azeville"*, *"set arrival Azeville"* or *"destination Azeville"*, or use the wheel entry **General > Set Arrival (Ch B)** (it replaces "Select airfield" for warbirds: **Nearest** lists the 8 nearest airfields, the alphabetical pages after it list every airfield of the map). The answer is *"Channel B set to Azeville Tower."* The field name is matched like in every other call; a slightly misheard name (*"Asville"*) is still accepted in this call.
- **Show Radio Crystals** (wheel entry in General, or *"check crystals"*, *"radio card"*): *"Radio crystals: Channel A Kutaisi Tower, Channel B Senaki Tower, Channel C Fighter Control, Channel D Flight."* It is spoken and shown as text in the game.
- **Mayday** sets Channel B to the nearest friendly field it names.

Part 5, Fighter Control (GCI):

- **Coastal radar:** on the WWII maps both sides have a radar controller without any config entry, 250 NM around you. Only aircraft above about 90 m (300 ft) AGL show on it, so a fighter on the deck can sneak under. Fighter Control then reports bandits like the AWACS does, but the config `CenterSectors` entry is not needed. Call it on Channel C.
- **Shorter calls:** *"two bandits"* instead of the type and fill-ins, *"single bandit"*, *"N formations"*. The picture names the nearest 2 formations (a third one only within 45 NM) and counts the rest: *"2 additional formations further out"*.
- **Fewer calls:** unsolicited alerts come at most every 10 seconds when the bandit is within 8 NM or merged, otherwise every 25 seconds. A held-back alert is dropped. Answers to your own requests are never held back. No threat or merged calls while you are on the ground or in the landing phase.
- **Ground Target Report** (wheel entry in Fighter Control, or *"ground target report"*, *"any ground targets"*, *"enemy armor"*, *"enemy tanks"*): the nearest enemy ground or ship group within 60 NM, by its main kind (tanks, armor, flak, artillery, convoy, troops, ships), with direction from your heading (ahead, to your left, to your right, behind you), distance and, if it moves, its heading: *"Mustang one one, Fighter Control, we have a report of enemy tanks 4 miles to your left, heading two seven zero."* The mission script sends the groups every 30 seconds (only if the mission has a warbird slot with radio crystals). The F10 menu has no entry for it.

Part 6, sound, voices and handbook:

- **SCR-522 sound:** every transmission to or from a warbird pilot gets the tube radio sound (band 420 to 2350 Hz, soft clipping, light flutter, noise and a squelch click at the end) instead of the normal radio effect. It is off when `"RadioFx"` is `false`.
- **Voices:** Fighter Control speaks with en_GB-alan-medium, each field's Tower with en_US-ryan-medium or en_US-bryce-medium (one voice per field), if the model is installed and you did not set your own voice for that role in `"Voices"`.
- **Kneeboard:** on a WWII map or when you fly a warbird, three illustrated pages by boatmpls (radio and wheel, sequence of flight, voice and brevity) are the first kneeboard pages. They are copied from `kneeboard\warbirds` in the app folder; only DCS Theatre Control's own files in the kneeboard folder are touched.
- **Handbook:** [Warbirds Pilot Manual 1944](warbirds/Warbirds_Pilot_Manual_1944.html) (printable, by boatmpls), also in `docs\warbirds` in the app folder.

Coming from the DCS-ATC-WWII addon: you do not need to uninstall it. The installer and the update from the app remove its leftovers by exact name: `DcsAtcWarbirds.dll`, `FfmpegWarbirds.exe`, `DcsAtc.exe.bak` and the old `charts-warbirds.jsonc` in the app folder (it would be read before `charts\charts-warbirds.jsonc`), `warbirds-kneeboard`, the addon's installer scripts, its `DcsAtcWarbirds.lua`, `DcsAtcWarbirdsWing.lua` and `.bak` files in `Scripts\DcsTheatreControl` and `Scripts\Hooks`, its kneeboard pages `ATC-1-Radio.png`, `ATC-2-Flight.png` and `ATC-3-Voice.png`, and its temp files. The stock `ffmpeg.exe` is put back from `ffmpeg-stock.exe`. Your settings stay as they are (`config.jsonc`, `DcsTheatreControlOptions.lua`). The addon may have added two `CenterSectors` entries named "Fighter Control" (130.0 MHz, `"Gci": true`) to config.jsonc; they are used instead of the built-in coastal radar, so delete them.

The Crew Chief menu of the addon follows in a later part.

## Carrier operations

DCS Theatre Control handles the radio for every friendly carrier placed in the mission. It provides Marshal, Tower (Air Boss), Approach, Departure and Paddles (the LSO). DCS's own carrier radio (Marshal, Air Boss, LSO) is switched off while DCS Theatre Control runs. DCS Theatre Control never spawns ships or aircraft. It works only with carriers and aircraft that are already in the mission.

### Which carriers are supported

Any ship group whose first unit is a supercarrier or carrier is recognised: Nimitz class / CVN, Stennis, Forrestal, Kuznetsov and Tarawa. On angled-deck carriers, the final bearing is left of the ship's heading (the BRC): about 9° on the Nimitz class and the Forrestal, about 8° on the Kuznetsov. Each class has its own deck height, wire positions and glide slope (Kuznetsov 4°) for the LSO. The Tarawa has a straight deck and no wires, so its final bearing equals the BRC and the grade names no wire.

The **Carrier** page of the radio wheel appears only if the mission contains a carrier.

### Frequencies

By default all carrier stations share one frequency: Marshal, Tower, Approach, Departure, Paddles and Strike.

| Source | Frequency |
|---|---|
| Radio frequency of the carrier unit, set in the Mission Editor | Used if set |
| `"Carrier"` entry in `"Frequencies"` in `config.jsonc` | Used if the mission sets none. Default **127.5** |

The `"Carrier"` key is not in the installed `config.jsonc` template, but DCS Theatre Control adds the default automatically. To change it, add the key yourself:

```jsonc
"Frequencies": { "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5,
                 "Range": 267.5, "AWACS": 251.5, "Tanker": 255.5, "Carrier": 127.5 },
```

**Own frequency per station.** In `frequencies.jsonc` (see [Custom frequencies per airfield](#custom-frequencies-per-airfield)) a `"Carrier"` entry gives each station its own frequency, for all carriers on every map:

```jsonc
"Carrier": { "Marshal": 285.0, "Approach": 282.0, "Paddles": 282.0, "Tower": 308.0, "Departure": 297.6, "Strike": 271.0 },
```

Stations without an entry stay on the carrier frequency. Each station then transmits on its own frequency, DCS Theatre Control listens on all of them, and the handovers name the frequency ("switch Approach two eight two decimal zero"). Switch your radio when you are handed over. The radio wheel still shows the carrier frequency. Red Crown gets its frequency from `"RedCrown"` in this entry, otherwise from the cruiser in the mission, otherwise from `"RedCrown"` in config.jsonc. The entry works under any heading in the file.

**Board number (modex).** If your aircraft has a board number in the Mission Editor, the carrier stations call you by it instead of the call sign: "one zero three, Marshal, case one recovery ...". Check in the same way: "Marshal, 103, marking mom's 345 for 55, angels 17, low state 11.6". Aircraft from dynamic slots have no board number and keep the call sign.

With SRS, everything you transmit on a carrier frequency goes to the carrier. Without SRS (push-to-talk key only), DCS Theatre Control sends a call to the carrier if:

- it contains *Marshal*, *mother*, *Paddles*, *ball*, *Clara*, *carrier* or *pigeons*, or
- you are already checked in and it contains *initial*, *see you at*, *commencing*, *Charlie*, *platform*, *state*, *radial*, *DME*, *needles*, *up and …*, *down and …* or *on and on*.

You can also select the carrier under radio wheel → General → **Select airfield**. Calls without a station name then go to the carrier until you land.

Carrier voices come from `"Voices"` → `"Carrier"` in `config.jsonc`. The default is `"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02"`, which gives each station one of the two voices.

### Which Case is flown

DCS Theatre Control chooses the Case when you check in, based on the weather and the time of day:

| Case | Conditions |
|---|---|
| **Case I** | Day, cloud base at least 3000 ft, visibility at least 5 NM |
| **Case II** | Day, cloud base 1000–3000 ft |
| **Case III** | Night (from ½ hour after sunset to ½ hour before sunrise, as in CV NATOPS), cloud base below 1000 ft, or visibility below 5 NM |

The Case stays the same for your whole recovery. With recovery windows (below), the Case is set for the whole window when the ship turns into the wind; if the weather gets worse during the window, the Case can become stricter (I → II → III), never milder.

### The ship turns into the wind

While a player is in the recovery or launching, or mission AI is landing on the ship, DCS Theatre Control steers the carrier group into the wind. With recovery windows, the ship turns only for the window (see below). Course and speed are worked out exactly, including the ship's own headwind: for the recovery the relative wind comes straight down the angled deck, for a launch with nobody in the recovery it comes straight down the bow (bow catapults). The target is 27 kt of wind over the deck; `"CarrierWod"` in config.jsonc sets it per aircraft type (e.g. `{ "F-14": 30 }`), and with several types in the recovery the highest value counts. The ship steams at 5–30 kt (Tarawa at most 24 kt). If there is land within about 5 NM ahead, the ship does not turn, and Marshal gives you the course it is actually steaming. About 3 minutes after the last recovery or launch, the ship returns to its mission route.

### Recovery windows (cyclic ops)

Real carriers launch and recover in fixed cycles. Between the windows the ship steams its planned route. `"CarrierOps"` chooses how DCS Theatre Control runs the carrier (also in the settings window, page *Radio & traffic*, and per mission via `DCSTC_CONFIG`):

| `"CarrierOps"` | Behaviour |
|---|---|
| `"flex"` (default) | Recovery on demand: the ship turns into the wind as soon as someone checks in or taxis, and you can land at any time. |
| `"cyclic"` | Fixed recovery windows, by default every hour from xx:30 to xx:55 mission time (`"CarrierWindowStart"` 30, `"CarrierWindowLength"` 25, `"CarrierCycle"` 60). |

With `"cyclic"`:

- **10 minutes before the window** the ship turns into the wind and the Case is set for the window. Marshal tells everyone holding once: "99, Marshal, case one recovery, expected BRC zero four zero, altimeter two niner niner two, Charlie time three zero."
- **Check-in outside the window:** you get a place in the next window (Case I: angels and a Charlie time inside the window, Case II/III: an approach time so that you reach the ramp inside the window). A text hint names the window and when the ship turns: *Recovery window 10:30 to 10:55: the ship turns into the wind from 10:20.*
- **Window end:** if someone has already left the stack or the marshal point, the window is extended by up to 10 minutes. After that the ship goes back to its route.
- **Launches:** on the deck a hint names the next window. If you taxi toward a catapult outside the window, the ship turns anyway (a launch without wind would be dangerous).
- **Mission AI** landing on the ship always turns it into the wind, also outside the window (DCS AI does not wait).
- Low fuel or an emergency gets an immediate recovery, also outside the window (see *Priority* below).

Windows need the mission clock from the mission script. Without it the carrier stays on demand.

### Radio wheel: Carrier page

### Radio wheel: Carrier page

| Wheel entry | What is sent |
|---|---|
| Marshal check in | `Marshal, Enfield 1 1, checking in, mother's 180 for 35, angels 18, state 6.2.` (bearing and distance from the ship, altitude and fuel are filled in automatically) |
| See you at | `Enfield 1 1, see you at angels.` |
| Initial | `Enfield 1 1, initial.` (Case I: only a text hint, see below) |
| Commencing | `Enfield 1 1, commencing.` |
| Platform | `Enfield 1 1, platform.` |
| Ball | `Enfield 1 1, Hornet ball, 5.2.` (type and fuel are filled in) |
| Clara | `Enfield 1 1, Hornet Clara, 5.2.` |
| Pigeons | `Enfield 1 1, pigeons.` |
| Strike check in / check out | `Strike, Enfield 1 1, checking in.` / `checking out.` (in the air, before the Marshal check-in) |
| Red Crown check in / check out | `Red Crown, Enfield 1 1, checking in.` / `checking out.` (only with an own cruiser in the mission) |

**ENTER** (or **0**) on the open wheel sends the call that fits the current situation. If a controller has just asked you something, ENTER sends the answer:

- after "call the ball" it sends your ball call with type and fuel;
- after "say needles" it sends what your ACLS needles should show;
- after "report see me" it sends *see you at angels N*, after "report commencing" *commencing, angels N, state X*, after "report see you at ten" *see you at ten*.

Otherwise ENTER follows the recovery: *Marshal, checking in* → *see you at angels* (Case I) or *commencing* (Case II/III) → *platform* → *see you at ten* (Case II, within 12 NM of the ship) → *ball* (after "call the ball"). Each report is offered only once: after "see you at" ENTER offers nothing more in the holding, and *platform* only until Approach has radar contact (not again after a bolter). In Case I there is nothing to send after Charlie (zip lip). After a Case II/III cat shot, ENTER sends *airborne*, then *on top, angels N*. On the deck it sends nothing.

The fuel state in the check-in and the ball call is filled in only for carrier types with a known fuel capacity: Hornet, Tomcat, Viking, Hawkeye and Harrier.

### Checking in with Marshal (all Cases)

Check in about 50 NM out. Give your position from the ship, your altitude and your fuel:

> **You:** "Marshal, Enfield 1-1, mother's 360 for 35, angels 18, state 6.2."

Words that start a check-in: *Marshal*, *mother*, *check in* / *checking in*, *inbound*, *recovery* or *state*. The reported state is used to check your fuel against bingo (see below).

**Case I reply:**

> **Marshal:** "Enfield one one, Marshal, case one recovery, expected BRC three five four, altimeter two niner niner two, hold angels 2, expected Charlie zero seven, report see me."

A text hint also appears: *Hold overhead the ship at angels 2, left-hand circles (about 5 NM wide). Wait for "signal Charlie".*

**Case II/III reply:**

> **Marshal:** "Enfield one one, Marshal, case three recovery, CV-1 approach, expected final bearing three four five, altimeter two niner niner two, mother's weather, ceiling 700 feet, visibility 3 miles. Marshal mother's one six five radial, 21 DME, angels 6. Expected approach time zero seven."

The ship's weather names the ceiling only for broken or overcast clouds.

A text hint also appears: *To the marshal point: radial 165, 21 DME (TACAN 73X), angels 6; hold there and call "commencing" at your approach time.*

- **Holding altitudes:** Case I from angels 2 upward. Case II/III from angels 6 upward, with the marshal point at (angels + 15) DME on the reciprocal of the final bearing. Each aircraft gets the next free altitude.
- **Times:** given as minutes past the hour ("zero seven" means hh:07). The stack is worked first come, first served:
  - Case I: the Charlie time is the time you are expected **at the ramp** (CNATRA P-1211). You leave the stack about 3 minutes before it (20 s more per 1000 ft above angels 2). Charlie times are 90 s apart; the first is at least 2 minutes after check-in plus the way to the ramp.
  - Case II/III: approach times are 1 minute apart, the first at least 5 minutes after check-in, or later if you are still far from the marshal point.
  - **Priority:** if your fuel would fall below bingo before your slot, or you report an emergency (*emergency*, *mayday*, *pan pan*, *minimum fuel*), you get the earliest slot. Everyone you land ahead of moves back one slot and hears it once: "Enfield three three, Marshal, new expected Charlie three four."
- **Altimeter** follows `"AltimeterUnit"` (default `"auto"`): western types hear inHg ("altimeter two niner niner two"), others hear hPa ("QNH one zero one three").

Calls you can make while holding:

| You say | Reply |
|---|---|
| Case I: "Enfield 1-1, see you at angels 2" (answer to "report see me") | "Enfield one one, update state, switch Tower." Then give your fuel: "Enfield 1-1, 5.9" → "Enfield one one, Marshal, roger, state five point niner." (ENTER offers `state 5.9`). With your fuel already in the call ("see you at angels 2, state 5.9"): "Enfield one one, roger, switch Tower." From then on Tower answers you (a second "see you at" gets "roger"). |
| Case II/III: "see you at angels 6", or *established*, *holding*, *in the stack* | "Enfield one one, roger." |
| Case II/III readback: "Enfield 1-1, 165 radial, 21 DME, angels 6" | "Enfield one one, readback correct." A wrong value is corrected: "Enfield one one, negative, angels 6." A readback is not a new check-in; your EAT stays. |
| "Enfield 1-1, state 4.5" | "Enfield one one, Marshal, roger, state four point five." (below bingo: your bingo signal, see below) |
| "Marshal, Enfield 1-1, pigeons" (also *TACAN*, *say position*) | "Enfield one one, mother bears 180, 35 miles, expected BRC 354, TACAN seven three X-ray, ICLS channel one one." |

### Case I

**1. Holding and Charlie.** Hold overhead the ship at your assigned angels in left-hand circles. When the altitude below you becomes free (the aircraft there got Charlie or left), descend to it on your own, without radio; a text hint tells you: *Angels 2 is free: descend to angels 2 in the holding.* Tower gives "signal Charlie" when all of these are true:

- you are first in the stack;
- you are within 10 NM of the ship;
- it is time to leave the stack to reach the ramp at your Charlie time;
- the ship is in the wind, or 5 minutes have passed since then;
- fewer than two mission AI aircraft are in the landing pattern.

> **Tower:** "Enfield one one, signal Charlie."
> *(Text: Descend to the initial: 3 NM astern, 800 ft, heading 354, 350 kt; break left over the bow, downwind 600 ft.)*

If your Charlie time is 1 minute past while you are not in the holding (more than 10 NM out), the next aircraft gets Charlie instead and you go to the back of the stack:

> **Marshal:** "Enfield one one, signal Delta, expected Charlie two zero."

If the deck is the reason for the delay (the ship is still turning into the wind, or two or more AI aircraft are in the pattern), Marshal tells everyone once: "99, signal Delta." Keep holding: the order of the stack and your Charlie time stay the same.

**2. Initial and break: zip lip.** Case I is flown in radio silence. You do not call "initial". DCS Theatre Control recognises the initial when you are 1.5–6 NM astern, within 1 NM of the ship's axis and below 1500 ft. It then shows only a text hint: *Initial: zip lip, no radio until your own ball call (about 3/4 NM: "Hornet ball, 5.2").* If you say or select "initial" after Charlie, you get the same text and no radio reply. Before Charlie (still holding) it is refused and you keep your place: "Enfield one one, negative, not Charlie, hold angels 2, expected Charlie zero seven."

**3. Groove and ball call.** Roll into the groove and call the ball yourself at about ¾ NM:

> **You:** "Enfield 1-1, Hornet ball, 5.2."
> **Paddles:** "Roger ball."

If you haven't called the ball by about ½ NM (in the groove, below 600 ft, slower than 195 kt, gear down), Paddles asks for it:

> **Paddles:** "Enfield one one, call the ball."

If you call "Clara" (you can't see the ball), Paddles answers "Enfield one one, roger Clara, keep it coming."

A ball call counts only in the groove: up to 1.5 NM astern, within 0.3 NM of the centreline and below 1500 ft. Anywhere else it gets no reply. In the groove, a ball call that was heard unclearly still counts.

**No ball call, no pass.** Paddles makes no calls before your ball call (or "Clara"). If you still haven't called the ball after "call the ball", at about 0.3 NM in the groove you get "Wave off, wave off." and the grade `WO (no ball call)`.

### Case II and Case III (CV-1 approach)

**1. Marshal point.** Fly to the radial, DME and angels Marshal gave you, and hold there until your expected approach time (EAT). If you are not within 5 NM of the marshal point at your EAT, Marshal gives you a new time:

> **Marshal:** "Enfield one one, Marshal, new expected approach time one two."

**2. Commencing.** Marshal doesn't call you at your EAT. Leave the marshal point at your EAT and report:

> **You:** "Marshal, Enfield 1-1, commencing, angels 6, altimeter 29.92, state 5.2."
> **Marshal:** "Enfield one one, radar contact, final bearing three four five, switch Approach."
> *(Text: 4000 ft/min to 5000 ft, call "platform" there; then 2000 ft/min to 1200 ft; at 10 DME gear/flaps/hook down.)*

If you are at the marshal point but haven't reported 60 s after your EAT, Marshal asks once: "Enfield one one, Marshal, report commencing." 2 minutes after your EAT you get a new time at the back of the stack ("Enfield one one, Marshal, new expected approach time …") and a deviation. ENTER offers *commencing* from 15 s before your EAT, when Marshal accepts it. Earlier, Marshal answers "Enfield one one, negative, your expected approach time is zero seven." and you keep holding.

**3. Platform.** At 5000 ft:

> **You:** "Enfield 1-1, platform."
> **Approach:** "Enfield one one, Approach, radar contact, 19 miles." (later "platform" calls, e.g. after a bolter: "Enfield one one, roger.")

If you don't call Approach, Approach identifies you by itself once you are below 4500 ft or within 12 NM. Approach gives no course corrections before radar contact.

**4. Final and ACLS.** On the final bearing (within 2 NM of it and heading toward the ship), Approach guides you:

- **More than 0.3 NM off the final bearing:** you get an intercept heading, at most every 30 s and not while you are already turning back. For example: "Enfield one one, left of course, fly heading zero zero five."
- **At about 6 DME:** "Enfield one one, Approach, ACLS lock on, say needles."

  > **You:** "Enfield 1-1, up and on." (any of *up / down / on* **and** *left / right / on*)
  > **Approach:** "Enfield one one, concur."

  The needles are fly-to: needle up means you are low, needle left means you are right of course. If your report doesn't match your real position, Approach corrects you, for example: "Enfield one one, disregard needles, below glidepath, on course."
- **At 3, 2 and 1½ miles:** "Enfield one one, three miles, on glidepath, left of course." (and the same for two miles and one and a half miles)
- **At ¾ mile:** "Enfield one one, three quarter mile, call the ball." Call the ball as in Case I: "Enfield 1-1, Hornet ball, 5.2." → "Roger ball." (Case III adds the wind over the deck: "Roger ball, 25 knots, axial.")

**Case II: see you at ten.** In Case II you report the ship in sight yourself, usually at 10 DME:

> **You:** "Enfield 1-1, see you at ten."
> **Approach:** "Enfield one one, roger, switch Tower."
> *(Text: descend to the initial: 3 NM astern, 800 ft, heading 354, 350 kt; break left over the bow, downwind 600 ft.)*

From the initial you fly the Case I pattern (zip lip). If you haven't called inside 10 NM, Approach asks once: "Enfield one one, report see you at ten." Without the call you stay on the CV-1 approach down to "three quarter mile, call the ball".

### LSO (Paddles) calls

Paddles watches your groove from about ¾ NM while you are wings level, within 15° of the final bearing and slower than 195 kt. Paddles makes at most one call about every 3 s and always names the biggest error first. Before your ball call (or "Clara"), Paddles is silent, except for a wave-off.

| Call | Meaning |
|---|---|
| "Roger ball." | Ball call acknowledged |
| "A little power." / "Power." / "Power, power." | Low (slightly, clearly, well below the glidepath) |
| "Don't settle." | Slightly low and still sinking |
| "Easy with it." | Coming back up fast |
| "You're high." | Above the glidepath |
| "Right for lineup." / "Come left." | Left / right of the centreline |
| "You're slow." / "You're fast." | Angle of attack off on-speed (see below) |
| "Wave off, wave off." | Mandatory go-around |
| "Wave off, wave off, foul deck." | Landing area not clear |
| "Bolter, bolter, bolter." | Hook missed the wires: full power, fly off |

**Speed calls** ("slow"/"fast") need the on-speed AoA for your aircraft type. They also need angle-of-attack data, which is available only for the aircraft flown on the PC running DCS Theatre Control. The setting in `config.jsonc`:

```jsonc
"OnSpeedAoa": { "F-14": 10.6 },   // degrees per type prefix; adds to the built-in values or replaces one
```

Built in: FA-18 8.1, F-14 10.4, T-45 8.5, A-4E 8.75, AV8B 10.0. Only the Hornet value is measured in the game, the others are book values. Other types get no speed calls. To correct a value or add a type, fly a few passes and read the line `[LSO] … AoA im Mittel …` in the log.

### Wave-off and bolter

Paddles waves you off if:

- **Foul deck:** an aircraft is on the landing area.
- **Gear up:** your gear is known to be up anywhere from 0.6 NM to the ramp.
- **No ball call:** you haven't called the ball by about 0.3 NM after "call the ball".
- **Too far off close in** (0.04–0.25 NM): more than about 1.8° high, 1.2° low, or 3° off the centreline.

A wave-off is mandatory. If you ignore it, Paddles repeats it up to twice before the ramp, and a trap after it is graded as a **cut pass** (C, 0 points).

After a bolter or wave-off:

- **Case I:** no radio. Climb out, re-enter the pattern and fly another pass. "Call the ball" comes again.
- **Case II/III:** Departure: "Enfield one one, Departure, radar contact, turn left heading 165, maintain 1200, downwind." About 5 NM astern, Approach: "Enfield one one, Approach, turn left heading 345, intercept final." The ACLS and mile calls then start again.

### Strike and Red Crown

Both are optional. You can still call "Marshal, checking in" directly and launch without any check-in.

**Strike** (CATCC) is on the ship frequency, like Marshal and Departure. It leads packages on the way out and back:

- **Outbound:** "Strike, Enfield 1-1, checking out" (Case I right after launch, Case II/III after the handoff from Departure). Reply: "radar contact" and the handoff to Red Crown if the mission has an own cruiser, otherwise to a nearby AWACS, the Center of the map or "frequency change approved".
- **Inbound:** "Strike, Enfield 1-1, checking in". Reply: "Enfield one one, Strike, radar contact, switch Marshal." After that you call Marshal as before.

**Red Crown** is the air picture controller of an own cruiser or destroyer in the mission (Ticonderoga, Arleigh Burke, Perry). It has its own frequency: the ship's frequency from the mission editor, otherwise `"RedCrown"` in `"Frequencies"` (default 252.5). Without such a ship in the mission there is no Red Crown and the radio wheel entries are hidden.

- **Check in:** "Red Crown, Enfield 1-1, checking in." Reply: "Enfield one one, Red Crown, radar contact, identified, switch Strike one two seven decimal five."
- **Check out:** "Red Crown, Enfield 1-1, checking out." Reply: "roger" or "copy" and the handoff to AWACS or Center, otherwise "frequency change approved".

Red Crown only does check-in, identification and handoff, no air picture.

Radio wheel: page **Carrier** (Strike check in / check out, Red Crown check in / check out), F10: `DCS Theatre Control → Carrier → Strike / Red Crown`. The entries show in the air until you have checked in with Marshal. The frequency is on the kneeboard. Strike and Red Crown belong to the "Carrier" module.

### Bingo and divert

You get a signal to divert, and your recovery ends, if:

- your fuel is below bingo, or
- you make a third bolter or wave-off.

Bingo is checked against your fuel gauge or the state you reported. It is roughly 1500 lb plus 20 lb per NM to the nearest friendly or neutral airfield with a long runway.

> **Tower/Approach:** "Enfield one one, your signal is bingo, pigeons Kobuleti 084, 44 miles." / "…, your signal is divert, pigeons …"

**Signal tank.** After a first or second bolter or wave-off with fuel below the tank state (roughly bingo plus two more passes) and a friendly tanker within 30 NM of the ship, you are sent to the tanker instead. Your recovery ends; after refuelling, check in with Marshal again.

> **Tower/Approach:** "Enfield one one, your signal is tank, Texaco overhead, angels 6."

If the tanker uses another frequency, the call adds "switch Texaco …".

**New final bearing.** In Case II/III, if the final bearing changes while you are holding, Marshal tells everyone once: "99, Marshal, final bearing three four eight."

The recovery also ends if you fly more than 50 NM from the ship (or 10 NM beyond your closest point if you checked in from farther out), or if you land ashore. With a friendly AWACS airborne, Marshal hands you over: "Enfield one one, Marshal, switch Overlord 251.5.", otherwise "Enfield one one, Marshal, switch Strike."

### Grading

After each pass the grade appears as text in the game, for example:

`LSO: (OK) 3-wire, groove 14 s, HIM SLOIC NESA (3 points)`

| Grade | Points | Meaning |
|---|---|---|
| `_OK_` | 5 | Perfect pass: only tiny deviations and the correct groove time |
| `OK` | 4 | Reasonable deviations |
| `(OK)` | 3 | Fair. A 1-wire trap is never graded better than this |
| `--` | 2 | No grade (large deviations) |
| `B` | 2.5 | Bolter |
| `OWO` | 2 | Own wave-off (you went around by yourself) |
| `WO` | 1 | Waved off (", gear up" is added if that was the reason; `WO (no ball call)` for a missing ball call) |
| `C` | 0 | Cut pass (wave-off ignored) |
| `WOFD` | – | Wave-off because of a foul deck, not graded |

**Comments:**

- **Error:** `H` high, `LO` low, `LUL` / `LUR` lined up left / right, `SLO` slow, `F` fast.
- **Where:** `X` at the start (¾–½ NM), `IM` in the middle, `IC` in close, `AR` at the ramp.
- **How much:** `(…)` a little, no mark = clearly, `_…_` a lot.
- **Case I groove time** (from ½ NM): `NESA` below 15 s, `LIG` (long in groove) above 18 s.

The wire comes from DCS's own landing event if the mission reports it. Otherwise DCS Theatre Control estimates it from your touchdown point.

### Departing from the carrier

There is **no radio on the deck**. Any call on the deck only shows the hint *No radio on deck (no land tower): start, taxi and catapult on the deck crew's signals.* No airfield ATIS or Ground answers you on the deck. The ship turns into the wind for the launch (wind down the bow while nobody is in the recovery). With recovery windows, a hint names the next window: *Next recovery window 10:30 to 10:55: the ship turns into the wind from 10:20, launch once it is in the wind.*

**Case I departure:** text only after the cat shot: *straight ahead parallel to BRC 354, 500 ft until 7 NM, then climb unrestricted; no radio.*

**Case II/III departure:**

> *(Text Case III: call "airborne", climb straight ahead, at 7 DME arc at 10 DME to the 024 departure radial, then outbound on it, call "on top" above the clouds.)*
> *(Text Case II: call "airborne", straight ahead parallel to BRC 354 staying visual, at 7 DME arc at 10 DME to the 024 departure radial, climb through the clouds only on it, call "on top" above the clouds.)*
> **You:** "Enfield 1-1, airborne."
> **Departure:** "Enfield one one, Departure, radar contact, departure radial zero two four."

DCS Theatre Control always uses BRC + 30° as the departure radial, so the arc never leads to the radial you are already on after the launch.
> **You:** "Enfield 1-1, on top, angels 8."
> **Departure:** "Enfield one one, Departure, switch Overlord 251.5." (without an AWACS: "Enfield one one, Departure, switch Strike.", see [Strike and Red Crown](#strike-and-red-crown))

Other departure reports on the way ("passing 2.5", "arcing", "established outbound", "Kilo") get "Enfield one one, roger." from Departure. If you don't call "on top", the handover comes automatically at 20 NM. After a carrier launch, the Approach wheel entry **Airborne (after takeoff)** also reaches Departure.

### Formation flights and other traffic

- **Wingmen:** while flying in formation with their lead (airborne, not on the deck), in Case I wingmen share the lead's Marshal check-in and Charlie time. After that, each wingman flies their own break and groove and gets their own LSO calls and grade. If a wingman leaves the formation while holding, they get their own place in the stack. Case II/III approaches are flown one by one: when the lead checks in, each wingman gets their own Marshal assignment (next angels, marshal point 1 DME farther out, approach time 1 minute after the lead) and reports "commencing" themselves.
- **No check-in:** any friendly aircraft in the groove with its gear down gets the LSO ("Enfield one two, call the ball.", calls and grade), even without a check-in.
- **Mission AI:** mission AI aircraft that have a landing waypoint on the carrier make their own ball call ("Hornet ball, 5.4." → "Roger ball."). They stay silent while a player is in the groove. An AI aircraft that goes around three times is sent to the nearest airfield. This chatter follows `"AiChatter"` (default `true`).
- **Airspace watch:** if you fly toward a friendly carrier without checking in, Marshal warns you. This happens below 2500 ft within 5 NM while heading for the ship, or below 1500 ft in the recovery sector astern (±30° of the final bearing, up to 10 NM). For example: "Enfield one one, Marshal, you are approaching a warship, turn left heading 260, remain clear of the carrier by 5 miles." If nobody in your flight has talked to a controller yet, the call starts with "Unidentified aircraft …" and asks you to identify yourself. The call goes out on Guard if you aren't tuned to the carrier. Switch: `"AirspaceWatch"` (default `true`).

### Carrier phrase reference

| Phase | You say (recognised words) | Station replies |
|---|---|---|
| Check-in | "Marshal, Enfield 1-1, mother's 360 for 35, angels 18, state 6.2" (*Marshal / mother / checking in / inbound / recovery / state*) | Marshal: Case, BRC or final bearing, altimeter, angels, Charlie time or EAT (Case I: "…, report see me") |
| Case I holding | "see you at angels 2" | Marshal: "update state, switch Tower" |
| Case II/III holding | "see you at angels 6" (*see you at / established / holding / in the stack*) | Marshal: "roger" |
| Case II/III holding | readback "165 radial, 21 DME, angels 6" | Marshal: "readback correct" (or "negative, …" with the right value) |
| Holding | "state 4.5" | Marshal: "roger, state four point five" (or bingo signal) |
| Any time | "pigeons" / "TACAN" / "say position" | Marshal: bearing and distance to mother, BRC, TACAN, ICLS |
| Case I | (nothing, wait) | Tower: "signal Charlie" (or Marshal: "signal Delta, expected Charlie …"; deck delayed: "99, signal Delta") |
| Case I initial | (zip lip; "initial" only gives a text hint) | – (before Charlie: "negative, not Charlie, hold angels 2, expected Charlie …") |
| Case II/III | "commencing, angels 6, state 5.2" | Marshal: "radar contact, final bearing …, switch Approach" |
| Case II/III | "platform" | Approach: "Approach, radar contact, N miles" (later: "roger") |
| Case II/III | "up and on" / "down and left" / "on and on" / "needles centered" … | Approach: "concur" or "disregard needles, …" |
| Case II | "see you at ten" | Approach: "roger, switch Tower" |
| Groove | "Hornet ball, 5.2" (*ball*) | Paddles: "Roger ball." (Case III: "Roger ball, 25 knots, axial.") |
| Groove | "Clara" (*Clara / Clarence*) | Paddles: "roger Clara, keep it coming." |
| Launch II/III | "airborne" | Departure: "radar contact, departure radial …" |
| Launch II/III | "passing 2.5" / "arcing" / "established outbound" / "Kilo" | Departure: "roger" |
| Launch II/III | "on top, angels 8" | Departure: "switch Overlord 251.5" (without AWACS: "switch Strike") |
| Unclear call | – | Marshal: "Enfield one one, say again." (in the groove: no reply, except an unclear ball call, which counts) |

### Example: Case I recovery

```
You:      Marshal, Enfield 1 1, checking in, mother's 352 for 38, angels 18, state 6.4.
Marshal:  Enfield one one, Marshal, case one recovery, expected BRC three five four,
          altimeter two niner niner two, hold angels 2, expected Charlie one five, report see me.
          (text: hold overhead the ship at angels 2, left-hand circles)
You:      Enfield 1 1, see you at angels 2.
Marshal:  Enfield one one, update state, switch Tower.
You:      Enfield 1 1, 6.1.
Marshal:  Enfield one one, Marshal, roger, state six point one.
   ... holding overhead ...
Tower:    Enfield one one, signal Charlie.
          (text: descend to the initial: 3 NM astern, 800 ft, heading 354, 350 kt)
   ... initial, break, downwind, 180 – no radio (zip lip) ...
You:      Enfield 1 1, Hornet ball, 5.1.
Paddles:  Roger ball.
Paddles:  A little power.
Paddles:  Right for lineup.
   ... trap ...
          (text: LSO: OK 3-wire, groove 16 s, (LUL)IC (4 points))
```

### Example: Case III recovery

```
You:      Marshal, Enfield 1 1, checking in, mother's 170 for 45, angels 20, state 6.0.
Marshal:  Enfield one one, Marshal, case three recovery, CV-1 approach, expected final
          bearing three four five, altimeter two niner niner two. Marshal mother's
          one six five radial, 21 DME, angels 6. Expected approach time two two.
   ... holding at the marshal point ...
You:      Marshal, Enfield 1 1, commencing, angels 6, state 5.2.
Marshal:  Enfield one one, radar contact, final bearing three four five, switch Approach.
You:      Enfield 1 1, platform.
Approach: Enfield one one, Approach, radar contact, 19 miles.
Approach: Enfield one one, left of course, fly heading three five five.
Approach: Enfield one one, Approach, ACLS lock on, say needles.
You:      Enfield 1 1, up and on.
Approach: Enfield one one, concur.
Approach: Enfield one one, three miles, on glidepath, on course.
Approach: Enfield one one, two miles, below glidepath, on course.
Approach: Enfield one one, one and a half miles, on glidepath, on course.
Approach: Enfield one one, three quarter mile, call the ball.
You:      Enfield 1 1, Hornet ball, 4.6.
Paddles:  Roger ball, 25 knots, axial.
   ... touchdown, hook skips ...
Paddles:  Bolter, bolter, bolter.
          (text: LSO: B, groove 12 s (2.5 points))
Departure: Enfield one one, Departure, radar contact, turn left heading one six five,
          maintain 1200, downwind.
Approach: Enfield one one, Approach, turn left heading three four five, intercept final.
```

## AWACS, tankers and ranges

Besides the airfield controllers, DCS Theatre Control also provides the voice of the mission's **AWACS** (or of a ground radar acting as GCI), its **tankers**, a **bombing range** and the **JTAC** or **FAC(A)** of a close air support mission. It also provides a **crew chief** on the intercom and **radio calls from AI flights** during combat. DCS Theatre Control never spawns aircraft. It only talks for the AWACS, tankers and controllers that the mission designer placed. If a station isn't in the mission, nobody answers, and its entry stays hidden in the radio wheel.

### How to reach these stations

| Station | Who answers | Default frequency (`config.jsonc` → `Frequencies`) | When it exists |
|---|---|---|---|
| AWACS | Nearest friendly airborne E-3, E-2, A-50 or KJ-2000 in the mission | The mission's AWACS frequency if the AWACS group has one, otherwise `"AWACS": 251.5` | An AWACS of your side is airborne, or your side has an early-warning radar (GCI) |
| Tanker | Nearest compatible friendly tanker (KC-135, KC-135MPRS, KC-10, IL-78 …) | `"Tanker": 255.5` | A tanker of your side is airborne |
| Range | "Range Alpha" | `"Range": 267.5` | The mission has a trigger zone whose name starts with `Range` |
| JTAC | The JTAC or FAC(A) of your side, by its callsign (Axeman, Darknight …) | The frequency set on the controller in the mission, otherwise `"JTAC": 133.5` | The mission has a ground or air group of your side that acts as JTAC or FAC(A) (see [JTAC and FAC(A)](#jtac-and-faca)) |
| OCS | "Bossman", the tasking station | `"OCS": 258.5` | The mission has a trigger zone named `TASK <type> …` for your side (see [Tasking station (OCS)](#tasking-station-ocs)) |

You can call a station in three ways:

- **SRS (voice):** tune the station's frequency and transmit. DCS Theatre Control routes each call by the frequency you are on.
- **Station name in your call:** on an airfield frequency, or with push-to-talk without SRS, a call that names the station still reaches it: *Overlord / AWACS / Magic / Moscow / Darkstar / Wizard / Focus*, *Texaco / Shell / Arco / Tanker* (also *refuel*), *Range Alpha / Range control*, *JTAC / FAC A / forward air controller* or the callsign of the controller (*Axeman one one*). Some words also go straight to AWACS: *picture*, *bogey dope*, *declare*, *spike*, *request sort*.
- **Radio wheel** or the F10 menu **DCS Theatre Control → AWACS / Tanker / Center**. If the pilot voice is on (`"PilotVoice"`), your request is read out first, in the form *"Overlord, Enfield 1-1, request picture."*

Radio wheel entries:

| Submenu | Entries |
|---|---|
| Range | Check in · In hot · Off safe · Check out |
| AWACS | Check in · Picture · Bogey dope · Sort · Nearest tanker · Vector nearest airfield · Check out · Combat (Committing · Fox three · Splash · Defending · Request support · Unable · Winchester · Bingo, RTB · Say again) · Intercept (Request vectors · Stern conversion · Judy · Tally · Abort · Identify bogey · Visual ID) |
| Tanker | Request rejoin · Visual · Observation · Pre-contact · Refuel complete · Abort |
| JTAC | Check in · Ready to copy · Readback · Say again 9-line · Mark / laser (Request mark · Red / Green / White / Orange / Blue smoke · Illumination · Sparkle (IR) · Laser on) · Tally · In · Off · Check out |
| Tasking | Check in, request tasking · Say available tasks · Request vector · On station · Task complete · Unable, abort · Request new tasking · Winchester, RTB · Check out |

The centre of the wheel suggests the answer to whatever the controller just asked for. For example, after *"Report in hot"* it suggests **Range: in hot**, after *"cleared pre-contact"* it suggests **Tanker: pre contact**, and after *"report complete or request more"* it suggests **Tanker: complete**.

If you say *"radio check"* or *"how do you read"* to any of these stations, the reply is, for example, *"Enfield one one, Overlord, read you five."* If speech recognition was unsure what you said, the station answers *"say again"* and takes no action. A mumbled "in hot" never gets you "cleared hot".

### AWACS

#### Name and frequency

- **Callsign:** taken from the DCS callsign of the mission's AWACS (Magic, Overlord, Darkstar, Wizard, Focus …). A numeric callsign is read digit by digit ("two four seven"). If there is none, the AWACS is called **Overlord**.
- **GCI:** if your side has no AWACS but has an early-warning radar, a GCI answers instead: **Magic** for blue, **Moscow** for red. If the AWACS is shot down or lands, the GCI takes over and gives everyone checked in *"radar contact"* and a picture.
- **Radar stations:** every ground group with an early-warning radar (EWR) is a station of its own. It is named after the group if that looks like a callsign ("Kingpin", "Moscow 2", not "Group-1" or "EWR-2"), otherwise "<nearest airfield> Radar", otherwise Magic / Moscow. It uses the group's radio frequency if the mission has set one, otherwise `"AWACS"`. You belong to the station that sees you and is nearest; when that changes it hands you over once ("Enfield one one, Kingpin, contact Darkstar two six two decimal one"). When a station is destroyed, the next one tells you ("Kingpin off the air, Darkstar has control"). A `CenterSectors` entry with `"Gci": true` still has priority.
- **Radar coverage:** DCS supplies terrain and radar horizon. In addition each radar type has a floor above ground (a low flyer under it is not seen), a sweep time (a contact is reported after two sweeps and lost after two missed ones) and is 2D or 3D. Where only 2D radars (1L13, 55G6, P-19, Dog Ear) see a contact, the height is called "low / medium / high altitude" instead of a figure. If no station sees you, the check-in is answered with "no radar contact, climb angels 5 for contact"; later "radar contact lost" and "radar contact" follow. A hostile group that disappears is reported "faded" as before.
- **Station voices, era and kneeboard:** every radar station speaks with its own voice (from all installed voices, fixed per station for the whole session; set `"GCI"` under `Voices` or an own `"AWACS"` voice to change the pool), so a handover sounds like another controller. In a mission dated before 1970 the stations use an older, narrower tube radio sound (the SCR-522 filter) and give the way home as *"pigeons Kutaisi 240, 45 miles"* instead of *"Kutaisi bears 240, 45 miles"*. When your side has ground radar stations, the kneeboard page **GCI** (ATC-5d-GCI) lists them with frequency and radar type, plus the calls you can make: check in, picture, bogey dope, request vectors (intercept), request stern conversion, judy / tally / abort, request identify, visual ID, request vectors home, checking out. The page is filled in when the mission data arrive.
- **Radar sweep:** new and faded groups are reported with the next sweep of the AWACS radar (every 10 s); a pop-up group close to you at once.
- **What it can see:** only aircraft that your side's sensors have actually detected, within 250 NM of you. A contact that is detected but not identified is called a **bogey** and has no type.
- **Bogey, then hostile:** every new contact starts as a **bogey**. Once its type is known and the AWACS has tracked it for about 40 s (the ID criteria), or at once if it fires on your side, the AWACS declares it to everyone on the frequency: *"Overlord, north group, hostile."* A *declare* answers with the current state.
- **Handover after departure:** when an AWACS or GCI is up, the tower or departure controller hands you over with *"leaving control zone, contact Overlord 251.5."*

#### Scramble (quick-reaction alert)

Module GCI / ground radar, needs a radar station, GCI or AWACS of your side. Not for helicopters.

- **On alert:** either the airfield is listed in `"Qra"` in `config.jsonc` (`[{ "Field": "Kutaisi", "Side": "blue", "RangeNm": 80 }]`; `Side` blue, red or empty for both, `RangeNm` optional, default 80), then every player of that side who is parked there, or taxiing there before takeoff, is on alert; or you say *"Kutaisi Tower, Enfield 1-1, alert five"* (also *"set alert status"*; radio wheel and F10: Ground → Alert status) at the field you are on. *"Cancel alert"* takes it back. The status ends with your takeoff.
- **The call:** when an enemy aircraft of your side's radar picture comes within the range of the field you hear on the tower frequency (or on the intercom if you are not tuned to it) *"Enfield one one, scramble, scramble, vector three five four, angels 20, buster, contact Moscow two six two decimal one."* The vector is the magnetic bearing from the field to the contact, the angels are its altitude. Warbirds hear *"Mustang one one, scramble! Angels one-five, vector two-seven-zero, bandits 40 miles."*
- **Tower:** at once *"Enfield one one, scramble departure, runway 25, cleared for takeoff, contact Moscow airborne."* The clearance stands until you are off the ground, other players at the field hold (*"scramble departure in progress"*) and AI traffic waits.
- **After takeoff:** the radar station that is responsible for you checks you in as if you had called, *"Enfield one one, Moscow, radar contact, picture ..."*.
- **Once per contact:** a group scrambles you once; after a scramble there is a pause of ten minutes.
- **Debriefing:** one line with the time of the scramble and the time until you were airborne.
- **Priority departure on request:** you do not need to be on alert and no radar call is needed. Say *"Kutaisi Tower, Enfield 1-1, request scramble departure"* (also *"request scramble"*, *"request immediate departure"*, *"request priority departure"*; radio wheel and F10: Tower, Closed / SFO, Request scramble) before takeoff, also as a helicopter. The tower answers like for a scramble: *"Enfield one one, scramble departure approved, taxi runway 25, cleared for takeoff, contact Kutaisi Approach airborne."*, at the holding point *"scramble departure, runway 25, cleared for takeoff"*, and other traffic holds until you are airborne. If the radar picture of your side has an enemy contact, the clearance carries the vector like the scramble call and you are handed to the radar station (module GCI only). An emergency at the field comes first: *"unable, emergency in progress, expect delay"*, the request stays queued and is cleared when the emergency is over. Warbirds: *"Kutaisi Tower, scramble, cleared to take off."*
- DCS Theatre Control starts no AI aircraft. After the handover ask for [intercept control](#intercept-control) with *"request vectors"*.

#### Intercept control

The controller (ground radar station, GCI or AWACS) talks you onto an enemy group. He only talks: nothing in DCS is steered.

- **Start:** *"Magic, Enfield 1-1, request vectors"* (also *"vector for intercept"*, *"vectors to the bandit"*, *"steer me"*, *"request intercept"*) while an enemy is in your side's radar picture. Under a ground radar (no AWACS up) *"committing"* starts it too. He takes the group you name, else the one assigned to you, else the nearest one no other flight has; if another flight has it: *"skip it, north group Ford one targeted."*
- **First call:** *"Enfield one one, Magic, vector zero four seven for intercept, single group bearing three five four, 40, 20 thousand, beam east."* The vector is a magnetic lead collision heading from the group's position and speed and your speed.
- **Every 12 seconds:** *"come right zero four seven"* (or *"steady …"*), *"target 12 o'clock, 40 miles"*, the aspect, *"climb angels 25"* or *"descend angels 10"* if you are more than 2,000 ft off, and once when it changes *"buster"* (you are slow), *"gate"* (no cut-off possible) or *"reduce speed"* (overtaking close behind).
- **Close in:** inside 10 miles *"…, level / slightly high / low, judy?"*, inside 5 miles *"…, call tally."*, then *"merged."*
- **End:** *"judy"* or *"tally"* (you have it), *"abort"* (*"copy, intercept cancelled."*), *fox*, *defending*, *unable*, *RTB*, *bingo*, checking out, landing. A readback of a vector gets no reply.
- **He breaks off himself:** with less than 20 % internal fuel *"abort, bingo for intercept, RTB."* (asked for it like that: *"negative, bingo for intercept, RTB."*; the fuel is only known for the player on the PC that runs DCS Theatre Control), when the target has been off the scope for 30 s *"abort intercept, target lost."*, and when it has been shot down *"target destroyed, intercept complete."* When the way to the target leads into a [missile zone of your own side](#friendly-sam-zones) within 10 miles (and you are not already inside it): *"abort, abort, friendly SAM zone, out right one seven four."* (module GCI / ground radar)
- **Debriefing:** one line per intercept with the duration, the number of calls and how it ended.
- **Radio wheel and F10:** AWACS → Intercept (Request vectors, Stern conversion, Judy, Tally, Abort, Identify bogey, Visual ID).
- **Stern conversion:** *"request stern conversion"* or *"request guns attack"* brings you onto the target's tail: *"vector … for stern conversion, …"*, an offset of about 5 miles to one side while you are ahead of its wing line, then at once *"turn right zero eight niner, converting, target 3 o'clock, 5 miles"*, behind it *"…, judy?"* inside 5 miles, and when you are inside 3 miles within 30 degrees of its tail *"target 12 o'clock, 3 miles, level, call tally."* You need to be faster than the target; without a target: *"clean."*
- **Soviet style** (`"GciStyle"`, by default red-side MiG-15/17/19/21/23/25 and Su-7/17/22/24/25): English, but metric. *"Enfield one one, Moscow, heading zero four seven, altitude 6100, speed 650, target ahead 74 kilometers, same altitude."* then *"turn right heading …"* or *"hold heading …"* with *"target left 30 degrees, 40 kilometers, lower 1000"*, *"climb 6100"*, *"afterburner"*, *"increase speed"*, *"reduce speed"*, *"drop tanks"* once inside 25 km, and inside 8 km with the target ahead *"launch authorised"* (on a hostile) or *"identify target"* (still a bogey). The speed is indicated km/h.
- **Warbirds** get the short form: *"Mustang one one, Fighter Control, vector zero-four-seven, angels two-zero, bandits 40 miles."*, *"steer …, bandits 12 o'clock, 8 miles, above"*, *"call tally ho"* inside 5 miles.
- Without an enemy on the scope, and for *"request vectors home"* or *"request vectors Kobuleti"*, you get the way home as before.
- Radars that only see in 2D give no altitude advice.

#### Friendly SAM zones

Module GCI / ground radar: switched off, there is no zone warning, no *"SAM threat"* and no intercept break-off at a zone, also with an AWACS in the air.

Every ground group of your side with surface-to-air missiles of 10 km reach or more counts as a missile zone, with the reach of its longest missile as the radius (MANPADS and short-range IR launchers do not count). When you are checked in and airborne and your track leads into such a zone, the controller warns you once, 10 miles before its edge: *"Enfield one one, Overlord, caution, friendly SAM zone 10 miles ahead, weapons tight."* Sites that overlap give one warning, a zone you are already in (takeoff from a defended field) is not announced, and the same zone warns again only after you were 20 miles clear of it. Enemy sites are not announced this way. The status named in the warning is the one of the weapons sector the site stands in, otherwise *tight*.

**Enemy sites** are only known once one of their radars has locked somebody of your side (a player or an AI unit); from then on they stay known for the mission, at the place where that radar was at its last lock. Flying toward a known one (10 miles before its edge) or being inside it you hear once: *"Enfield one one, Overlord, SAM threat, SA-6, bullseye zero eight four, 10."* Without a bullseye the controller gives *"bearing …, range"* from you. The system is named when the radar type is known. The same site warns again only after you were 20 miles clear of it.

#### Weapons status sectors

Module GCI / ground radar: switched off, entering a sector is not announced.

A sector can be *weapons free*, *tight* or *hold*. Define it either in the mission, as a trigger zone whose name contains *"WEAPONS FREE"*, *"WEAPONS TIGHT"* or *"WEAPONS HOLD"* (the rest of the name is the sector's name, *blue* or *red* in it limits it to that side, e.g. *"WEAPONS HOLD blue Kobuleti"*; a quad zone counts as the circle around it), or in `config.jsonc` under [`WeaponZones`](#configjsonc-reference). When you are checked in and airborne and enter one, the controller says *"Enfield one one, Overlord, entering Kobuleti sector, weapons hold."* (a zone without a name: *"weapons hold in this sector"*). Where sectors overlap, the most restrictive one counts. The same sector is announced again only after you were two minutes outside all sectors. In a *hold* sector (you or your target) the Soviet-style intercept gives *"weapons hold"* instead of *"launch authorised"*. Speech only: nothing in DCS changes its rules of engagement.

#### Visual identification

A contact stays a *bogey* until it is identified. *"Magic, Enfield 1-1, request identify"* (also *"identify"*, *"request visual ID"*) starts an intercept control onto the named, assigned or nearest bogey: *"Enfield one one, Magic, intercept and identify, report type, vector zero four seven for intercept, …"*; close in it ends with *"merged, report type."* When you are within 5 miles of it, say *"visual ID, hostile"* (also *"identified"*, *"VID complete"*): everyone on the frequency hears *"Magic, single group, visual ID, hostile, MiG 21Bis."*, and from then on the group is hostile for your whole side. The type comes from the mission, not from what you say. Farther out: *"negative, single group 12 miles, close for visual ID."*; with nothing unidentified: *"negative, no bogey."*

#### Check-in and check-out

The AWACS makes unprompted calls to you only after you have checked in. A check-in on the ground gets *"check in airborne"* and doesn't count. When you shut down after landing, your check-in is cleared. A touch-and-go keeps it.

| You say | AWACS answers |
|---|---|
| "Overlord, Enfield 1-1, **checking in**" (also *check in*, *with you*, *on station*; a fuel state may follow) | *"Enfield one one, Overlord, radar contact, picture, …"*. If a hot group is within 30 NM, the threat comes first: *"threat, group BRAA …"* |
| "Overlord, Enfield 1-1" (callsign only) | Not checked in yet: check-in with picture. Already checked in: *"go ahead."* |
| "**checking out**" / "check out" | *"copy checking out, good day."* No more unprompted calls after that. |

If you check in at low altitude right after takeoff, you hear "radar contact" exactly once. If you are checked in but the AWACS hasn't reported radar contact yet, it does so, with a picture, once you climb through about 3,000 ft above ground.

While you are checked in with AWACS, the airfield's zone guard only watches the traffic pattern and the runway.

#### Calls you can make

| You say (recognised words) | Answer |
|---|---|
| **picture** | Picture of the three nearest groups (format below). *"picture clean"* if there is nothing. |
| **bogey dope**, **braa**, **threat**, **nearest bandit**, **nearest group**, **snap** | Nearest group: *"Enfield one one, Overlord, group BRAA 354, 20, 20 thousand, hot, hostile, single, Fulcrum."* If there is nothing: *"clean."* |
| **declare** + position: *"declare bullseye 030 45"*, or *"declare 0 3 0 for 4 5"* (bearing/range from you) | Looks within 5 NM of that point and answers *"bullseye 030, 45, hostile, single, Fulcrum"*, *"friendly"*, *"furball"* (hostile and friendly mixed), *"neutral …"* or *"clean"*. |
| **declare** with no position, with a radar lock | Your locked target, within 3 NM and ±5,000 ft. Can also return *"bogey"* (an aircraft is there but the AWACS hasn't detected it). Works only for the player on the PC that runs DCS Theatre Control. |
| **declare** with no position and no lock | Nearest group, including neutral aircraft. |
| **spike** / **spiked 270** (magnetic bearing; you can speak the digits one by one) | *"spike 270, group BRAA …, hostile …"* or *"spike 270, nothing known."* A friendly fighter in that direction: *"spike 270, buddy spike, BRAA 265, 15, 25 thousand, hot."* If you give no bearing: *"say spike bearing."* |
| **sort**, **request sort**, **targeting**, **request target** | Targets per element, from left to right: *"Enfield one one, Overlord, target lead group BRAA … Enfield one three, target trail group BRAA …"*. A 2-ship gets one group and a 4-ship gets two. |
| **committing**, **targeting**, **targeted**, **engaged**, **engaging** (optionally with a group name such as *"north group"*, or a direction *north/south/east/west*) | Confirms that group with its BRAA, otherwise the nearest group: *"Enfield one one, Overlord, north group BRAA 354, 20, 20 thousand, hot."* If you name an unnamed group by its direction first, that name sticks. From then on the group is yours: no more threat calls for it, only short target updates at 20 and 10 NM. If another friendly flight (player or AI) already has that group, the AWACS refuses: *"Enfield one one, Overlord, skip it, north group Ford one targeted."* |
| **splash** / **splash 2** / **kill** | *"Overlord copies splash two, west group. East group remains."* (the group that was shot down, then what is left: one or two group names, or *"3 groups remain"*), or *"Overlord copies splash two, picture clean."* if nothing is left. Nobody repeats the *picture clean* later, also not after a friendly AI fighter's *"Overlord copies, splash, picture clean."* |
| **winchester**, **RTB**, **tally** | *"Overlord copies."* | winchester also frees your assignment.
| **unable** (with a reason: *"unable, winchester / bingo / defensive"*) | *"copy."* The group goes to the next free flight; with winchester or bingo you are no longer tasked. If you do not answer a commit, the AWACS asks once after 10 s (*"commit north group, how copy?"*) and gives the group to the next flight after 25 s; after two unanswered commits you are not tasked again until you speak. A short acknowledgement (*"Enfield one one."*, *"resetting"*, *"copy"*) after a directive gets no reply, nor does *"committing"* right after the commit (no echo). |
| **fox one/two/three**, **pitbull** (optionally with the group) | No reply. The group is yours: a friendly AI flight on it hears *"Ford one, Overlord, skip it, north group Enfield one targeted."* |
| **defensive** / **defending** / **missile** | No reply; your group gets a second flight. |
| **request support** (optionally with the group) | *"copy, north group."* and a second flight is committed. |
| **judy** (or *"targeted north group"*) | *judy*: no answer. From then on no more range updates on that group – you run the intercept, the AWACS keeps the frequency clear. |
| **merged** | no answer, and the AWACS no longer calls *"merged"* itself for that group. |
| **fox …** / **defensive** | for 5 s only urgent calls (threats, defending) go out on the frequency; picture, answers and chatter wait. |
| **say again** | The last AWACS call to you again. |
| **tanker**, **texaco**, **shell**, **arco** (e.g. *"request nearest tanker"*) | *"nearest tanker Texaco, bearing 084, 30 miles, angels 22, TACAN 52 X-ray, contact Texaco 255.5."* Other possible answers: *"no tanker airborne"*, or *"negative, no compatible tanker airborne"* if no tanker matches your aircraft (boom vs. basket). |
| **request vectors**, **vector for intercept**, **steer me** (with an enemy on the scope) | [Intercept control](#intercept-control). |
| **request identify**, **identify**, **visual ID**, **identified** | [Visual identification](#visual-identification) of a bogey. |
| **vector**, **home plate**, **bingo**, **nearest airfield**, **recovery**, **divert** (you can add an airfield name) | *"Kutaisi bears 245, 38 miles."* Only friendly or neutral airfields. If you name an airfield, you get that one, otherwise the nearest. |
| **mayday** / **pan pan** | *"roger mayday. Nearest friendly field Kutaisi, bearing 245, 38 miles, contact Kutaisi Approach two six three decimal zero. Say intentions."* DCS Theatre Control then selects that airfield for you, and its Approach controller takes over the emergency. |
| anything else | *"say again."* |

#### Picture format

- **BRAA** is given from your position: the magnetic bearing read digit by digit, the range in NM, the altitude ("20 thousand", "5 hundred"), then the aspect: **hot**, **flank** + direction, **beam** + direction, **drag** + direction.
- **Bullseye for everyone, BRAA for you:** the picture and situation updates (new group, split, combined, picture clean) go to everyone on the frequency in bullseye format with the track direction, *"Overlord, new group, bullseye 030, 45, 20 thousand, track south, hostile, single."* Calls meant for one flight (threat, bogey dope, snap, spike, commit, pop-up) stay in BRAA from you. Needs a bullseye in the mission, otherwise everything is BRAA. `"AwacsBullseye": false` (default `true`) switches back to BRAA from you for everything.
- **Groups:** contacts within 3 NM of each other form one group. The picture names up to three groups:
  - 1 group: *single group*
  - 2 groups: *azimuth* (side by side) or *range* (one behind the other)
  - 3 groups: *wall*, *ladder*, *vic* or *champagne*
  - more than 3: *"5 groups"*, followed by the three nearest
- **Group names** (north group, lead group, trail group, east lead group …) are used again in later calls until the next picture. They belong to your side, not to you: every player and every friendly AI flight on that AWACS uses the same name for the same group. The only group on the scope is the *single group*; a group that wasn't named in a picture gets a name from where it is relative to the others (*"north group"*) the first time it is called, and keeps it.
- **Fill-ins:** *hostile / bogey / neutral*; *single / two contacts / heavy, N contacts*; *fast* (600 kt or more) / *very fast* (over 900 kt); *high* (above 40,000 ft) / *low* (below 1,000 ft above ground). The type comes last: NATO names for eastern types (Flanker, Fulcrum, Fishbed …) and nicknames for western types (Hornet, Viper, Eagle …).
- **Who has which group:** if another friendly flight has a group, the picture, bogey dope and snap say so at the end, *"…, hostile, single, Fishbed, Ford one targeted."*
- **Short follow-up calls:** you hear the full fill-ins the first time a group is called to you, and in every picture and every answer to bogey dope, declare, snap and spike. Unprompted follow-ups (threat, commit, split …) give only name, position, altitude and aspect, *"threat, north group BRAA 354, 15, 20 thousand, hot."*, plus whatever has changed since (*"single"* after a kill, a new type, *"hostile"* after the declaration). The AWACS voice speaks briskly, so a follow-up call takes about 5 seconds.

#### Calls the AWACS makes on its own (only after check-in)

| Call | When |
|---|---|
| *"threat, group BRAA …, hot, hostile …"* | An **untargeted** group pointing at you (hot or flank) within 30 NM. Called again at each closer step (20/10/5 NM), and every 45 s while it stays hot within 10 NM. No threat calls for a group that you or another friendly flight has committed on or targeted. |
| *"commit east group, BRAA …"* / *"maintain CAP."* | The AWACS acts as air battle manager for your side: it shares out the hostile groups between the fighters on station, i.e. friendly AI fighters and players who have reported **on station** (a CAP tasking, e.g. *"Overlord, Enfield 1-1, on station"*). Each group that comes hot within 60 NM (40 NM for a flight with Fox 2 only) gets one flight, a leaker one regardless of its aspect, a heavy group (3 or more contacts) gets two; the AWACS picks the nearest flight with missiles (Fox 3 first) and fuel. The other flights hear *"maintain CAP."* An assignment stays until the group is shot down or fades, or the flight goes RTB, bingo or winchester. Without "on station" you get threat calls only and hear the assignments of the others. "RTB", "bingo", "off station" or "checking out" end the tasking. |
| *"east group BRAA 012, 19, 26 thousand, hot."* | Short target update on **your** group (committed or targeted) at 20 and 10 NM, without fill-ins. |
| *"reset."* / *"picture clean, reset."* | Your group is shot down or has faded – or has been dragging away for 2 minutes beyond your commit range + 10 NM: back to your CAP. About a minute later you can be given the next open group: *"recommit west group, BRAA …"* |
| *"north group, flank west."* | Your group has turned by 45° or more: its new aspect to you (hot, flank, beam, drag and its heading). |
| *"Overlord, north group, 45 miles from Overlord, hot, Overlord moving south."* (to all) | A group is heading for the AWACS within 50 NM: it is assigned first (like a leaker), and the AWACS moves 40 NM away for 10 minutes. |
| *"picture, 2 groups …"* (instead of *"new group"*) | A second group appeared and your *"single group"* got a new name (e.g. *"west group"*); at most once a minute. |
| *"Overlord, new group, bullseye …"* (to everyone) / *"pop-up group, BRAA …"* (to you) | A group is detected for the first time within `"AwacsNewGroupNm"` (default 200, range 40–200). It is a pop-up if it first appears within 30 NM of you. |
| *"Overlord, west group split, 2 groups azimuth 6, east group bullseye …, west group bullseye …"* / *"Overlord, north and south groups combined, bullseye …"* (to everyone) | After the change has been stable for 12 s, at most once a minute per group. |
| *"north group merged."* | A group within 3 NM of you and less than 5,000 ft above or below you. With the group name from the picture; an unnamed group is just *"merged."* |
| *"Overlord, west group faded, last known bullseye 336, 63."* (to everyone) | A group that was called is no longer detected for 30 s and wasn't shot down. If it comes back it is a *new group* (or *pop-up*) again. |
| *"Overlord, furball, bullseye 354, 20."* (to everyone; without a bullseye to you in BRAA) | A friendly fighter and a hostile group are within 5 NM of each other. Once per group every 2 minutes; while it lasts there are no single threat calls for that group. |
| *"Overlord, leaker, north group, bullseye 040, 20, 15 thousand, track east, hostile."* (to everyone) | A hostile group that nobody has targeted is past the CAP (closer to the nearest friendly airfield than every fighter on station) and is heading for that airfield. Once per group; only when there is a CAP. |
| *"Overlord, picture clean."* (to everyone) | There has been no group on the radar for 2 minutes. After that, every group counts as "new" again. Not if *picture clean* was just said after a splash. |

- **Urgent calls on Guard:** if you aren't tuned to the AWACS frequency, threat and merged calls are repeated on Guard (243.0 / 121.5), at most once a minute: *"Enfield one one, Overlord on guard, threat, … Contact Overlord 251.5."*
- **Several players on the same AWACS frequency:** a "new group" or "picture clean" call that another player just heard isn't repeated for you.
- **Flights with several players:** unprompted calls go to the flight lead.
- **Debriefing:** AWACS check-in, check-out, threat and merged calls are added to your debriefing, up to 10 lines.

#### Example

```
You:      Overlord, Enfield 1-1, on station, angels 22.
Overlord: Enfield one one, Overlord, radar contact, picture, 2 groups azimuth 10.
          East group, bullseye 040, 60, 26 thousand, track west, hostile, two contacts, Flanker.
          West group, bullseye 020, 58, 25 thousand, track south, hostile, single, Fulcrum.
...
Overlord: Ford one, Overlord, commit west group, BRAA 290, 35, 25 thousand, hot.
Overlord: Enfield one one, Overlord, commit east group, BRAA 012, 38, 26 thousand, hot.
You:      Overlord, Enfield 1-1, committing east group.
Overlord: Enfield one one, Overlord, east group BRAA 012, 36, 26 thousand, hot.
Overlord: Enfield one one, Overlord, east group BRAA 013, 19, 26 thousand, hot.
You:      Overlord, Enfield 1-1, splash two.
Overlord: Enfield one one, Overlord copies splash two.
Overlord: Enfield one one, Overlord, reset.
You:      Overlord, Enfield 1-1, bingo, request vectors to Kutaisi.
Overlord: Enfield one one, Overlord, Kutaisi bears 245, 62 miles.
```

### Tankers

#### Which tanker answers

- **Name:** the tanker's DCS callsign (Texaco, Shell, Arco …), not its group name.
- **Two tankers with the same name:** if two are airborne (e.g. Texaco 1-1 and Texaco 2-1), each is addressed with its number, *"Texaco two one"*. Each has its own queue and its own turn calls. Say *"Texaco 2-1, …"* to pick one.
- **Choice:** the tanker you name. If you don't name one, the tanker you are already working with, otherwise the nearest compatible one.
- **Boom or basket:** boom tankers (KC-135, KC-10) serve the F-16, F-15, F-4, A-10, B-1, B-52, C-17 and E-3. Basket tankers (KC-135MPRS, KC-10 with drogue and others) serve everything else. If you call a tanker of the wrong kind, it refuses right away and names the matching one, without a join: *"Enfield one one, Texaco, negative, basket only, Shell two one has the boom, bearing 264, 30 miles, angels 22."*
- **No air refueling:** aircraft without a refueling probe or receptacle get *"negative, no compatible tanker"*. That includes helicopters, the MiG-15/19/21/29, F-5, F-86, Su-27, Su-25 (not the Su-25T), trainers and warbirds.

#### Who does the talking, basket and boom

**DCS Theatre Control's tanker** always does the talking, even when the mission has its own DCS tanker. It runs the whole sequence as described below.

DCS still only operates the basket or boom through its own F-menu tanker dialog. So for **the player on the PC that runs DCS Theatre Control**, DCS Theatre Control presses the DCS radio menu for you in the background: *Intent to refuel* only at the join (*"cleared to join"*), not already at your request, *Ready pre-contact* when you call "pre-contact". The DCS tanker has to answer these itself, otherwise DCS doesn't extend the basket or boom, and a muted DCS tanker ignores the menu completely. So the mission's DCS tanker is silent until you join, and from *"cleared to join"* on you hear it in addition to DCS Theatre Control's tanker. DCS ignores a menu call right after the tanker becomes audible, so the first *Intent to refuel* goes out 5 seconds after *"cleared to join"*. It goes silent again 15 minutes after the last of these steps.

- DCS Theatre Control's tanker listens and talks on the tanker's mission frequency (the AWACS and the radio wheel name it) as well as on the default 255.5. With Easy Communication, DCS tunes your radio to the mission frequency by itself. If the tanker shares it with an airfield (e.g. 261.0 = Senaki UHF), DCS Theatre Control doesn't switch you to that airfield.
- This uses `"CommsKey"` (the DCS radio menu key as a scan code, default `43`, which is `\` on US and `#` on German keyboards). With `0`, DCS Theatre Control doesn't press the menu. Older `config.jsonc` files don't list it; the default applies. If your menu key is a different one, add the line, e.g. `"CommsKey": 43,`.
- The DCS radio menu must be closed when DCS Theatre Control presses it. Don't put your SRS PTT on the same buttons as a DCS radio PTT that opens the menu (e.g. the Hornet's COMM 1 / COMM 2 with Easy Communication): DCS Theatre Control's press then lands in the open menu and closes it.
- DCS Theatre Control asks DCS which stage its tanker dialog is in and presses only what fits: *Intent to refuel* when there is no tanker dialog, *Ready pre-contact* when DCS waits for it and you have called "pre-contact", nothing from *cleared contact* on, because F1 would then be *Abort refuel*. If the DCS tanker does not answer *Intent to refuel* within about 25 seconds, DCS Theatre Control sends it once more. So after you slipped off the basket a further "pre-contact" call presses nothing; just plug in again. After a full tank DCS ends its dialog and a new "pre-contact" sends *Intent to refuel* again. Without the AI wingmen part of the mod (`DcsTheatreControlWing.lua`) DCS Theatre Control can't ask and guesses from what it pressed before.
- If the DCS radio menu is open when DCS Theatre Control wants to press it, DCS Theatre Control closes it first. If the main menu stays open afterwards because DCS missed a key, it closes it and presses the keys once more. If DCS shows its own dialog instead (or `DcsTheatreControlWing.lua` is missing), nothing is pressed again.
- With Easy Communication off, DCS Theatre Control doesn't press the menu either: send *Intent to refuel* and *Ready pre-contact* yourself with your radio's own menu key (or VAICOM).
- **Other players** in multiplayer (on a dedicated server: every player) don't need the DCS tanker menu: DCS Theatre Control has the server send *Intent to refuel* after *"cleared to join"* and *Ready pre-contact* at pre-contact for them (pressing the menu yourself still works). DCS Theatre Control keeps the DCS tanker audible for them from *"cleared to join"* on for 15 minutes, otherwise it would ignore the messages. The same applies to you with `"CommsKey": 0`. This is tested on a dedicated server; other setups are unverified.

#### Calls you can make

| You say (recognised words) | Tanker answers |
|---|---|
| **request rejoin**, *join*, *rendezvous*, *refuel*, *fuel*, *tank*, *gas*, *AAR*, *checking in* | Rendezvous: *"Enfield one one, Texaco, bearing 084, 30 miles, angels 22, track north, 280 knots, TACAN 52 X-ray. Expect the join in 5 minutes, 1000 feet below, report visual."* |
| **request rejoin** again during the rendezvous | *"continue, bearing 084, 18 miles, report visual."* The rendezvous does not start over. |
| **say altitude** / *angels* / *block*, **say speed** / *airspeed* / *knots*, **say track** / *heading* / *course*, **say TACAN** (also with *request*, *confirm*, *what*) | Only what you asked, several in one call: *"Enfield one one, Texaco, angels 22, 280 knots."* Without a beacon: *"negative TACAN"*. Changes nothing in the sequence, works in any state. |
| **say position** / *status* / *bearing* / *range* / *where* | Everything: *"bearing 084, 18 miles, angels 22, track north, 280 knots, TACAN 52 X-ray."* Radio wheel: Tanker → Say position. |
| **request vector** (during the rendezvous) | A new vector with heading right away. |
| **judy** / *radar contact* | *"roger, report visual."* The join guidance ends, the join itself still needs "visual". *negative visual* or *no joy* gets the same reply, the guidance goes on. |
| **visual** (*tally*, *in sight*), more than 8 NM away | *"continue, 20 miles, report visual."* |
| **visual**, within 8 NM | *"cleared to join, observation left wing, number 1."* If several aircraft are waiting: *"number 2. Enfield one two first, then Enfield one one."* In front of the tanker's 3-9 line (more than 0.5 NM ahead of it): the join is cleared anyway, with a hint: *"cleared to join, left observation, number 1. Rejoin from astern, Texaco one one 6 o'clock, 2 miles."* You still join from behind, sorting that out is up to you. |
| **moving to …** (*moving to pre-contact*, *moving into left observation*, *moving to the right wing*) | No answer. That's your readback, report once you're there. |
| **observation** / **left wing** / **joined** / **stabilized left observation** | Once joined: *"cleared pre-contact."* If others are ahead: *"stabilize observation left wing, number 2."* Not yet cleared to join (within 2 NM): *"cleared to join, left observation, number 1."* |
| **pre-contact** (*precontact*, *in position*, *ready for contact*, *stabilized*, *ready to refuel*) | *"Enfield one one, cleared contact, basket ready."* or *"boom ready"*. More than 2 NM away: *"negative, bearing 084, 12 miles, report visual."* Not your turn yet: *"negative, hold observation left wing, number 2."* Not yet cleared to join: *"negative, not cleared pre-contact, cleared to join, left observation, number 1."* |
| **disconnect** | *"copy disconnect, move to the right wing."* |
| **right wing** | *"roger, report complete or request more."* |
| **complete** / *thanks* / *good day* / *departing* / *leaving* | *"total offload 5.4, cleared to depart, contact Overlord 251.5."* (offload in thousands of lb). Without AWACS: *"… frequency change approved."* |
| anything else | *"say again."* Other talk at the tanker, such as a fuel state, never resets your contact. |

#### What happens on the boom or basket

DCS Theatre Control reacts to the real DCS refueling contact:

- **Contact:** *"Contact."*
- **Disconnect before the tank is full** (falling off the basket): *"disconnect, return to pre-contact."* You keep your place in line, and if you reconnect within 2 minutes, the same refueling continues.
- **Disconnect with a full tank:** *"Enfield one one, disconnect, you received 6200 pounds. Clear right wing. Report complete, or pre-contact for more."* The next aircraft in line then gets its own *"Enfield one two, Texaco, cleared pre-contact."*
- **Order in line:** set by who reached the tanker first, not by who asked first.

#### Join vectors and coaching

- **Join vectors**: if you are checked in with AWACS, the AWACS steers you after your tanker request onto an intercept course aimed 1,000 ft below it. For example: *"Enfield one one, Texaco, turn left heading 040 for the join, Texaco 11 o'clock, 25 miles, maintain angels 21."* The target is a point 2 NM behind the tanker. If you approach from the front, the course passes you by at a 2 NM offset on your side and then goes behind the tanker, not into its nose. The first vector comes 30 s after the request. After that you get a new one only at 10 NM or when you are more than 30° off, at most once per minute (every 30 s while turning in behind the tanker). Within 5 NM behind the tanker: *"Enfield one one, Texaco 12 o'clock, 5 miles, report visual."* *"judy"* or turning away ends the guidance, *"request vector"* gets a new vector right away. If you are checked in with AWACS, the AWACS gives the vectors on its frequency, like in real life (*"Enfield one one, Overlord, turn left heading 040 for the join, …"*, ending with *"… report visual to Texaco."*). *"judy"* then goes to the AWACS, *"visual"* to the tanker. Without AWACS you only get the first bearing and fly the join yourself (A/A TACAN, radar), as in real life, where the tanker does not vector. *"request vector"* gets a vector from the tanker. With `"TankerVectors": true` the tanker vectors you on its own as described.
- **Coaching** behind the tanker:
  - *"slow closure."*
  - *"stabilize."*
  - Boom only: *"forward 80."* (feet)
- **Tanker turns:** sent once to all receivers: *"Texaco, turning right."*
- **Breakaway:** *"breakaway, breakaway, breakaway."* if you get too close, close too fast, or leave the refueling envelope while in contact. It is repeated every 15 s and counted in the debriefing. After a breakaway you are back in observation: no *"return to pre-contact"*, report *pre-contact* again for a new *"cleared contact"*.
- **Joining without clearance:** if you haven't asked for refueling and come within 3 NM and ±1,000 ft of a friendly tanker, you hear *"Enfield one one, Texaco, you are not cleared to join, remain 1000 feet below, report ready for rejoin."* This happens at most once every 3 minutes and goes into the debriefing as a deviation. It doesn't happen in these cases:
  - You join from behind on the tanker's heading.
  - Your flight lead is already cleared.
  - You stay in the block right after "complete".
- **Leaving the tanker:** if you fly more than 10 NM away, your refueling session ends.

**Contact and join only when cleared** (DCS Theatre Control tanker voice, see above):

- **Contact without "cleared contact":** *"Enfield one one, Texaco, you are not cleared contact, disconnect, return to pre-contact."* (*"... return to left observation."* if you haven't joined yet or aren't first in line) and a deviation. If another receiver is already in contact on that tanker, you get *"breakaway, breakaway, breakaway."* instead.
- **Too close before "cleared to join":** if you have asked for refueling but haven't been cleared to join yet, and you come within 1 NM and ±500 ft of the tanker: *"Enfield one one, Texaco, not cleared to join, remain 1000 feet below, report visual."* Still there 30 s later: deviation.

#### Example (multiplayer client, DCS Theatre Control tanker voice)

```
You:     Texaco, Enfield 1-1, request rejoin.
Texaco:  Enfield one one, Texaco, bearing 084, 30 miles, angels 22, track north, 280 knots, TACAN 52 X-ray.
         Expect the join in 5 minutes, 1000 feet below, report visual.
Texaco:  Enfield one one, Texaco, turn right heading 095 for the join, Texaco 1 o'clock, 30 miles, maintain angels 21.
You:     Texaco, Enfield 1-1, say speed.
Texaco:  Enfield one one, Texaco, 280 knots.
Texaco:  Enfield one one, Texaco 12 o'clock, 5 miles, report visual.
You:     Texaco, Enfield 1-1, visual.
Texaco:  Enfield one one, Texaco, cleared to join, observation left wing, number 1.
You:     Texaco, Enfield 1-1, observation left wing.
Texaco:  Enfield one one, Texaco, cleared pre-contact.
You:     Texaco, Enfield 1-1, pre-contact.
Texaco:  Enfield one one, cleared contact, basket ready.
Texaco:  Contact.
Texaco:  Enfield one one, disconnect, you received 6200 pounds. Clear right wing. Report complete, or pre-contact for more.
You:     Texaco, Enfield 1-1, refuel complete.
Texaco:  Enfield one one, Texaco, total offload 6.2, cleared to depart, contact Overlord 251.5.
```

### Range

A range controller exists only when the mission has a trigger zone with the word **Range** in its name (anywhere: *Range 62*, *Dogbone Range*; not *Orange*). Every such zone is a range of its own, so a mission can have several.

- **Name:** the zone name is the spoken name. A zone called just *Range* (or a very short name) becomes *Range Alpha*, *Range Bravo* and so on by order. With a name like *Range 62* or *Range North* (`_` becomes a space) the controller uses that name.
- **Call sign:** when Range is not the first word, the words in front are the range's call sign. A zone *Dogbone Range 268.5* answers as *Dogbone Range*, and you can call it with *"Dogbone, Enfield 1-1, checking in"* or *"Dogbone Range, Enfield 1-1, checking in"*.
- **Frequency:** if the zone name contains a frequency between 108 and 399 MHz (*Range 62 268.5*), that range has its own frequency. Otherwise the Range frequency from config.jsonc applies.
- **Which range answers:** the name you say, else the range you are checked in with, else the one matching the frequency you transmit on, else the nearest to your position.
- **Hot and impacts** are per range: an aircraft in one range does not block another, and impacts count only for the range they land in.
- **Threat range** (#92, stage 1): with the word **Threat** in the zone name (*Threat Range 270.5*) the range shoots back. Ground units inside the zone hold fire, and the groups with surface-to-air missiles follow your calls:
  - Nobody checked in: the site is shut down.
  - **checking in**: the site is up (radars on) but holds fire.
  - **in hot**: weapons free, the site engages you (*"cleared hot, threats are live."*).
  - **off**: the site stays up and holds fire again (*"Threats on hold."*).
  - **checking out** (*checking off*): the site shuts down.
  - **abort** (*abort, abort, abort*, *knock it off*): the exercise ends at once for everybody at this range. The site shuts down, nobody is hot or checked in any more, and the range calls *"abort, abort, abort. All aircraft weapons safe, threats cold, maintain separation. Exercise terminated, report check in to continue."*

  A call that doesn't fit changes nothing: the range tells you your state and the calls that fit now, for example *"you are off already, threats are on hold. Report in hot or checking out."* or *"you are cleared hot already, threats are live. Report off."* You can check out at any time, also while you are hot.

  Each of their missiles is destroyed 200 m before it reaches you, and the range calls "missile kill, you are dead. Simulated, continue." If you evade, you hear "missile defeated" (or "2 missiles defeated") once the last missile guided on you is gone. Both go into the debriefing. Guns (flak) stay on hold, because their hits can't be undone. "in hot" is cleared from any distance, "IP inbound" isn't needed, and the pass has no time limit: the range asks "report off" only after 60 s more than 10 NM outside the zone and heading away. If you don't check in you are not protected, and the missiles are real. Place the SAM site in the zone in the mission editor. The range spawns nothing and doesn't rebuild destroyed sites yet.

- **Targets:** enemy ground units inside the zone. DCS Theatre Control measures your hits but spawns nothing.
- **Scored weapons:** your bombs, rockets and air-to-ground missiles are measured against the nearest enemy ground unit in the zone. An impact within 500 m counts.
- **Clock position:** 12 o'clock is your heading at release, so 6 o'clock means short.

#### Calls you can make

| You say (recognised words) | Range answers |
|---|---|
| **checking in** (*check in*, *inbound*, *request entry*, *entering*, *with you*, *request range*) | *"Enfield one one, Range Alpha, altimeter two niner niner two, wind on target two seven zero at one zero, range is cold. Range bears one eight zero, 12 miles. Enter from the north, run-in headings one six zero to two zero zero, minimum altitude 1500 feet AGL. Report IP."* If another aircraft is hot: *"…, one aircraft in."* instead of *"range is cold"*. |
| **IP inbound** (after the check-in) | *"Enfield one one, continue."* Before the check-in: *"negative, you are not checked in. Report check in."* |
| **in hot** (*rolling in*, *inbound hot*, *in from the north*, *in heading 360*, *in now*, *ready in*, or a call ending in "in") | *"cleared hot."* (see conditions below) |
| **in dry** | *"cleared dry."* Same conditions as "cleared hot" (below). A dry pass holds the range until you call *off* (or until it is released automatically like a hot pass), but it isn't scored. |
| **off** (*off safe*, *off west* …) | *"Enfield one one, pass 2, 3 impacts, best 40 feet at 6 o'clock, 2 gun hits. Report in hot or checking out."* If you weren't hot (or were dry): *"roger, range is cold."* With *hung ordnance* or *hot gun* in this or an earlier call: *"pass 2, copy hung ordnance, check switches safe, no further hot passes, report checking out."* |
| **winchester** | *"pass 2, …, check switches safe, report checking out."* |
| **checking out** (*check out*, *leaving*, *departing*, *good day*) | *"check switches safe. 2 passes, best impact 40 feet at 6 o'clock. Cleared off the range to the north, contact Overlord 251.5, good day."* With *hung ordnance* or *hot gun* in the call (or reported earlier on this visit): *"copy hung ordnance, check switches safe. … Cleared off the range to the north via the hung ordnance route, advise Approach, good day."* |
| **checking in** a second time at the same range | *"you are checked in already"* and the range data again, then *"Report in hot or checking out."* Your passes and scores stay. While you are hot or dry: *"you are checked in and cleared hot already. Report off."* |
| **abort** (*aborting*) | ends your pass like *off*. At a threat range it ends the exercise for everybody (see above). |
| **off** or **abort** without a check-in | *"negative, you are not checked in. Report check in."* |
| anything else | *"say again."* and the calls that fit now: *"Report check in."*, *"Report in hot or checking out."* or, while you are hot or dry, *"Report off."* |

Notes on the check-in answer:

- The altimeter setting comes from the nearest airfield with weather data. It is given in inHg for western types and in hPa (*"QNH one zero one three"*) for others (see `"AltimeterUnit"`).
- *Wind on target* comes from the same airfield. It is left out if there is no weather data, and below 3 kt you hear *"calm"*.
- Bearing, distance and entry direction are given only if you are more than 3 NM out. The run-in headings are the bearing to the range ±20°; closer in you get "run-in headings any".

**Conditions for "cleared hot":**

| Situation | Answer |
|---|---|
| Not checked in | *"negative, you are not checked in. Report check in."* |
| Hung ordnance or hot gun reported | *"negative, hung ordnance, report checking out."* |
| On the ground or more than 10 NM out | *"continue, report in inside 10 miles."* |
| Outside the zone and not pointing at it | *"continue dry."* |
| Another aircraft is hot or dry | *"continue, one aircraft in."* As soon as the range is free, you get *"cleared hot"* (or *"cleared dry"*) without calling again, if your position and heading still fit. |

#### Scoring and enforcement

- **Score call:** about 3 s after the last impact of a release you get one call:
  - *"Enfield one one, 40 feet at 6 o'clock."*
  - *"rockets, best 100 feet at 7 o'clock."*
  - *"direct hit."*
  - *"no score."* (no target within 500 m)
- **Kill:** a destroyed target gets *"good hits, target destroyed."* once per pass.
- **Release without clearance:** *"check fire, check fire, check fire. Release without clearance, switches safe."* This comes at most every 30 s, the pass isn't scored, and a deviation goes into the debriefing. What counts is whether you were cleared at the moment of release, not at impact. Long-falling weapons released while you were cleared still count.
- **Automatic end of a pass:**
  - Leaving the zone by more than 10 NM while hot: *"Range Alpha, leaving the range, range is cold, pass 1. Report in hot or checking out."*
  - No "off" for 60 s after the last impact (180 s without any impact), or 60 s while more than 3 NM out and heading away: first *"Enfield one one, Range Alpha, report off."* Still no "off" 30 s later: *"Range Alpha, assuming you are off, range is cold, pass 1. …"* and a deviation.
- **New visit:** each check-in starts again at pass 1. Landing and shutting down ends your check-in; a touch-and-go keeps it.
- **Debriefing:** each pass, and an overall total over all your visits.

#### Example

```
You:    Range Alpha, Enfield 1-1, checking in from the north, angels 10.
Range:  Enfield one one, Range Alpha, altimeter two niner niner two, wind on target two seven zero
        at one zero, range is cold. Range bears one eight zero, 9 miles. Enter from the north,
        run-in headings one six zero to two zero zero, minimum altitude 1500 feet AGL. Report IP.
You:    Range Alpha, Enfield 1-1, IP inbound.
Range:  Enfield one one, continue.
You:    Range Alpha, Enfield 1-1, in hot.
Range:  Enfield one one, cleared hot.
Range:  Enfield one one, 40 feet at 6 o'clock.
You:    Enfield 1-1, off safe.
Range:  Enfield one one, pass 1, impact 40 feet at 6 o'clock. Report in hot or checking out.
You:    Range Alpha, Enfield 1-1, checking out.
Range:  Enfield one one, Range Alpha, check switches safe. 1 pass, best impact 40 feet at 6 o'clock.
        Cleared off the range to the north, contact Overlord 251.5, good day.
```

### JTAC and FAC(A)

A JTAC is a controller on the ground, a FAC(A) one in the air. Both talk you onto a ground target: situation, 9-line, readback, mark, clearance and damage report. DCS Theatre Control only provides the voice. The mission has to contain the controller, and the enemy has to be in its sight.

- **What counts as a controller:** a ground group with a FAC task or "JTAC" in its name is a JTAC. An aircraft or helicopter group with a FAC task, the task AFAC, or "JTAC" in its name is a FAC(A). "FACA" in the group name always makes it a FAC(A). A group that a player flies is never a controller. A group that a script spawns during the mission counts as well, if "JTAC" or "FACA" is in its group name or if it is a copy of a controller group of the mission (its name starts with that group's name, like "Reaper#001"), because DCS does not tell a script the task of a spawned group. Such a controller takes the callsign of its aircraft when it has one, otherwise a name from DCS's JTAC list, and the console line shows it. A late-activated group of the mission needs nothing extra.
- **Callsign and frequency:** the callsign is the FAC callname from the Mission Editor (Axeman, Darknight, Warrior …). The frequency is the one set on the FAC task, otherwise `"JTAC": 133.5`. On its own mission frequency the controller transmits in the modulation set in the mission (AM or FM; set your radio to match), on the config frequency in `Modulation`. The laser code is the one on the task, otherwise 1688.
- **What it sees:** a JTAC sees enemy groups out to 8 km, a FAC(A) out to 15 km, and only with line of sight. It briefs one group at a time: air defence first, then moving groups, then the nearest.
- **IP:** a mission navigation point of your side that is 3 to 60 km from the target is used as the IP in line 1.
- **Console:** the DCS Theatre Control window writes a line for every controller it finds, also for one that a script spawns later, with callsign and frequency.
- **Without a controller** on your side nobody answers, and the **JTAC** entry stays hidden in the radio wheel. The module can also be switched off in setup.

#### Calls you can make

Say the controller's callsign (*Axeman one one*) or *JTAC* / *FAC A* in the call. Over SRS the frequency is enough: the controller on that frequency answers. If two controllers share a frequency, the callsign in the call decides, otherwise the one you are working with, otherwise the nearest. In the radio wheel, "Check in" lists the controllers when your side has more than one, nearest first, with name and frequency. The F10 menu has no such list: there "Check in" reaches the nearest controller, and "Check in" again while you are checked in goes to the next one; a text line names it and its frequency. Later calls go to the one you checked in with.

| You say (recognised words) | JTAC / FAC(A) answers |
|---|---|
| **checking in** (any first call; with ordnance and playtime, e.g. *"checking in, 4 GBU-12, 2 Mavericks, playtime 30 minutes"*) | With ordnance and playtime the controller confirms them first (*"copy GBU 12, Maverick, playtime three zero minutes."*), picks the weapon for the 9-line (bombs, laser-guided first, on a stationary target; missiles, rockets or guns against a moving one; remark *"ordnance GBU 12"*, line 7 laser) and calls *"your playtime is up, say intentions"* when it runs out. *"playtime 20"* later sets a new one. *"Enfield one one, Axeman one one, situation update, enemy four tanks stationary, three zero zero zero meters east of my position, friendlies at my position. Type 2 control, bomb on target. Advise when ready for 9-line."* A FAC(A) gives the distance of the friendlies from the target instead, or *"friendlies none known"*. Without a target: *"no enemy observed at this time, stand by. I'll call when I have a target."* |
| **ready to copy** (*go ahead*, *ready for 9 line*, *ready for tasking*, *ready for next*, *next target*, *send it*, *ready for re-attack*) | The 9-line (below). *request re-attack* on the same target after the BDA: *"re-attack approved, same 9-line, final attack heading …, advise IN"*, without a new 9-line. While you are holding: *"stand by, hold as directed."* |
| **readback** (lines 4 and 6 and the restrictions) | *"readback correct, push when ready, advise IN."* With *danger close* the remarks give the ground commander's initials (*"danger close, ground commander's initials whiskey golf"*); they must come back in the readback (the radio wheel adds them), otherwise *"negative initials, ..."*. A wrong line is corrected on its own: *"negative line 4, line 4 elevation six six zero feet. Say again your readback."* |
| **say again 9-line** (*repeat the 9-line*, *say again all*) | The whole 9-line again, during the readback with the readback request. |
| **say again line 6** (any line 1 to 9) | The line again; *"say again remarks"* gives the remarks. *"say again in MGRS"*, *"in lat long"* or *"in keypad"* gives line 6 in that format. |
| **laser code** | *"laser code one six eight eight."* |
| **threats** (*air defense*) | The air defence it knows of, or *"no threats observed."* |
| **request mark** (*mark the target*, *smoke*, *request smoke*, *request WP*) | JTAC: *"mark on the way, three zero seconds."*, then *"mark is red smoke, advise contact."* FAC(A): with a laser-capable aircraft (Hornet, F-16, A-10, Harrier, Apache …) or laser-guided bombs *"laser mark, code one six eight eight, advise spot."* (line 7 is the laser too), otherwise or on *request smoke* *"rocket away, mark is white phosphorus."* Wishes: *request green smoke* (red, green, white, orange, blue; JTAC only), *request illum* (illumination round, JTAC), *request sparkle* or *IR pointer* (at once: *"sparkle, advise contact sparkle"*). *"contact smoke"* / *"contact sparkle"* is the tally. Before the readback: *"negative, readback first."* |
| **laser on** (*request laser*) / **laser off** (*terminate*) | *"lasing, code one six eight eight."* / *"laser off."* If the controller loses the target: *"lost the target, laser off."* |
| **tally** (*visual*, *target in sight*, *eyes on*, *contact the mark*, *have the target*) | *"roger, advise IN."* |
| **in from the west** (*in*, *in from the south* …) | Cleared hot, continue or abort (below). |
| **IP inbound** (*inbound*, *pushing*) | *"continue, advise IN"* (or *"advise tally target"*). |
| **in from the south, dry** | *"continue dry"*, a practice run without clearance. *"cleared hot"* read back by you gets no answer. |
| **bombs away** (*weapons away*, *rifle*, *guns*, *rockets away*, *pickle*) | After *cleared hot*: *"copy"* (with the laser on *"copy, lasing"*). Without clearance: *"you were not cleared hot."* |
| **request talk on** (*describe the target*) | The target description as for *no joy*. |
| **off** (*off north*, *winchester*, *complete*) | The damage report (below). |
| **bda** (*status*, *did I hit*) | The damage report, or *"no attack yet."* |
| **abort** | *"copy abort, standing by."* |
| **checking out** (*off station*, *departing station*, *signing off*, *bingo*, *RTB*) | *"copy checking out, 3 destroyed in total. Good work."* |
| **radio check** | *"read you five."* |
| anything else | *"say again."* |

#### The 9-line

After *ready to copy* you get *"standby for 9-line"*, lines 1 to 9 and the remarks. The wheel entry **Readback** reads back lines 4 and 6 and the restrictions for you. By voice you say them yourself.

| Line | Content |
|---|---|
| 1 to 3 | IP, heading from the IP to the target (with *offset left* or *right* if friendlies are close), distance IP to target. Without an IP: *"IP none, from your position"*, and lines 2 and 3 are left out. |
| 4 | Target elevation in feet |
| 5 | Number and type, *moving* or *stationary* |
| 6 | Target position |
| 7 | Mark. JTAC: *laser* and the code for laser-capable types (A-10, F/A-18, F-16, AV-8B, AH-64, F-15E, F-14, Ka-50), otherwise *red smoke*. FAC(A): *WP* |
| 8 | Friendlies: distance and direction from the target, or *"none within five kilometers"* |
| 9 | Egress direction, away from the friendlies |
| Remarks | *final attack heading*, *danger close* (friendlies under 1000 m), *laser to target line* (JTAC only), *threats* |

Line 6 depends on the aircraft. The A-10, AH-64 and Ka-50 get MGRS (*"MGRS three seven tango, golf golf, one two three four five, six seven eight nine zero"*), all others latitude and longitude in degrees and decimal minutes. Shorter: with `"JtacKeypad": true` in `config.jsonc`, or on *"say again in keypad"*, line 6 is the 1 km grid square and a keypad number (*"grid three seven tango, golf hotel, two six, two one, keypad seven"*; 7 8 9 are the northern third of the square, 1 2 3 the southern).

Smoke and WP do not land on the target but 100 m beside it, and the JTAC tells you where the target is from the smoke: *"mark is red smoke, target from the smoke west one zero zero meters"*. Distance: `JtacMarkOffsetM` in `config.jsonc`, `0` puts the smoke on the target.

#### Type of control

| Type | When | What it means |
|---|---|---|
| 1 | FAC(A) with you inside 15 km of it | You are cleared hot without a tally or mark. |
| 2 | Default | *"bomb on target."* Cleared hot needs a tally on the target or the mark. |
| 3 | The controller sees two or more groups | After the readback: *"you are cleared to engage when ready."* |

#### Attack and damage report

Say *in from the south* (the side you approach from). Your attack heading is the opposite of that side. It is compared with the final attack heading:

- More than 90 degrees off: *"abort, abort, abort, final attack heading …"*
- More than 40 degrees off: *"continue, fly final attack heading …"*
- Type 2 or 3 without a tally: *"continue, advise tally target or mark."*
- Otherwise: *"cleared hot."* (*"danger close, cleared hot."* with friendlies under 1000 m)

When the target group is destroyed, or after *off*, you get the report: *"good hits, one tank destroyed, three remaining. Advise ready for re-attack."*, or *"good hits, … destroyed. Advise ready for the next 9-line."* With no kill: *"no damage observed, target still active. Advise ready for re-attack."* If a weapon hits after the report, you get one corrected report. After the report, *in* on the same target counts as *request re-attack*. A group of mixed vehicles is called *"SA-6 site"* or *"mixed group"* plus the vehicle count, and it stays so after kills. When the target is done and a new enemy group is in view, the controller gives the situation update by itself. Say *ready to copy* again for the next target.

**Check fire:** if your weapons hit or kill a unit of your own side during an attack, you hear *"check fire, check fire, check fire, abort, abort, abort"* and the clearance is withdrawn. If the target group is gone for 10 s, the controller says *"target no longer observed, stand by for an update."*

#### Several players and handover

- **Hold:** only one player attacks at a time. A second player checking in gets *"hold at IP Hammer, angels 10, I'll call you when I'm ready for you."* (*"present position"* if there is no IP). Each further player is stacked 1000 ft higher. When the attack is finished, the next player gets the situation without calling.
- **Handover:** if the FAC(A) is lost, a JTAC of your side takes over: *"I have control."* and a new situation. If no controller is left, the contact ends with a text message.

#### Example

```
You:    Axeman one one, Enfield 1-1, checking in.
JTAC:   Enfield one one, Axeman one one, situation update, enemy four tanks stationary, three zero zero zero
        meters east of my position, friendlies at my position. Type 2 control, bomb on target.
        Advise when ready for 9-line.
You:    Axeman one one, Enfield 1-1, ready to copy.
JTAC:   Enfield one one, Axeman one one, standby for 9-line. Line 1, IP Hammer. Line 2, heading zero nine zero.
        Line 3, 6 miles. Line 4, elevation six six zero feet. Line 5, four tanks, stationary. Line 6, north four two
        degrees zero seven decimal four zero minutes, east zero four two degrees three four decimal zero seven
        minutes. Line 7, laser one six eight eight. Line 8, friendlies none within five kilometers. Line 9,
        egress east. Remarks, final attack heading zero nine zero. Read back lines 4, 6 and restrictions.
You:    Axeman one one, Enfield 1-1, readback, line 4 six six zero, line 6 north four two degrees zero seven
        decimal four zero minutes, east zero four two degrees three four decimal zero seven minutes,
        restrictions final attack heading zero nine zero.
JTAC:   Enfield one one, Axeman one one, readback correct, advise when ready for mark or IN.
You:    Axeman one one, Enfield 1-1, request mark.
JTAC:   Enfield one one, Axeman one one, mark on the way, three zero seconds.
JTAC:   Enfield one one, Axeman one one, mark is red smoke, target from the smoke west one zero zero meters, advise contact.
You:    Axeman one one, Enfield 1-1, tally target.
JTAC:   Enfield one one, Axeman one one, roger, advise IN.
You:    Axeman one one, Enfield 1-1, in from the west.
JTAC:   Enfield one one, Axeman one one, cleared hot.
JTAC:   Enfield one one, Axeman one one, good hits, two tanks destroyed, two remaining. Advise ready for re-attack.
You:    Axeman one one, Enfield 1-1, checking out.
JTAC:   Enfield one one, Axeman one one, copy checking out, 2 destroyed in total. Good work.
```

### AI flights on the radio

Friendly AI flights within 60 NM of a player on their side talk on the radio during combat. These are the mission's own flights, not airfield traffic and not your own AI wingmen. They speak on the tactical net, which is the AWACS frequency (from the mission or the config). Calls within their own flight (defending, spike, naked, hit, joker, ops check) go out only on that flight's frequency from the Mission Editor, and only if it differs from the AWACS frequency. If the mission's AWACS or GCI is up, it acknowledges.

| Event | AI call |
|---|---|
| Fighter flight levelled off (first time 60 s within ±500 ft above 10,000 ft; only with AWACS/GCI) | *"Overlord, Ford one, on station, bullseye 040, 35, angels 25."* → AWACS: *"Ford one, Overlord, picture clean."* (or *"picture, single group BRAA …"*); first the lead calls *"Ford, fence in."* on the flight frequency (*"fence out."* when going home) |
| Hostile group hot within 40 NM (the AWACS assigns: each group to the best free flight on station, a heavy group to two, no back-and-forth) | AWACS: *"Ford one, Overlord, commit north group, bullseye 040, 65, 23 thousand, hostile, two contacts, Flanker."* → *"Ford one, committing."* → *"Ford one, targeted north group."* (the location was already in the commit); with two or more contacts in that group then *"Ford one, sorted."* (each element has its own target). If another free group is hot within 40 NM, the second element takes it: *"Ford one one, targeted north group."* / *"Ford one two, targeted south group."* (in a four-ship *"Ford one three"*). Other flights near an assigned group: *"Dodge one, Overlord, maintain CAP."* → *"Dodge one."*; a flight that wants a taken group: *"skip it, north group Ford one targeted."* → *"Dodge one."*; group gone: *"Ford one, Overlord, reset."* (or *"picture clean, reset."*) → *"Ford one, resetting."*, back on station later *"recommit …"*. Group names are the AWACS names of your side (as in the picture); without one *"commit group, …"* and *"Ford one, targeted."*. Without AWACS the flight commits on its own: *"Ford one, committing."* → *"Ford one, targeted group bullseye …"*. Committing/targeted are dropped if they shoot first; bingo, winchester and RTB free the assignment. |
| Air-to-air missile launch | *"Viper one one, fox three, north group."* (fox one / fox two / fox three; the AWACS group name; with only one group just *"fox three."*; without a picture name the direction, *"fox three, north."*). Before the first shot at a group the flight has not already called targeted: *"Viper one, engaged north group."* as a call of its own (once per group in 3 min) · *"maddog."* (active missile with no target) |
| Air-to-ground launch | *"magnum"* (anti-radiation), *"bruiser"* (anti-ship), *"rifle"* (other missiles), *"bombs away"* · *"guns."* · *"shack."* (bomb hit on a ground target) |
| Missile goes active / is defeated / time is up | *"pitbull."* · *"trashed."* · *"timeout."* (expected time of flight over without a hit, roughly 5 s + 3 s per NM range at launch; then no "trashed" for that missile) · lead turns more than 120° away from the target within 2 min after the shot: *"Ford one, pump south."* (fuel above joker and Fox 3 left: it will come back) or *"Ford one, out south."* |
| Enemy radar locks them (radar warning, flight frequency) | air: *"Viper one two, spike two six four, Flanker."* (magnetic bearing, type if known) · surface: *"Viper one two, mud spike, SA-6, east."* · lock gone: *"naked."* (a lock that is gone before the call is said gives neither) |
| Missile fired at them | *"Viper one two, SAM west, defending."* / *"launch north, defending."* |
| Kill | *"Viper one one, splash two, Flanker."* → AWACS: *"Overlord copies, splash, picture clean."* |
| Hit | *"I'm hit."* · badly hit, on Guard: *"Mayday, mayday, mayday, Viper one two, hit, RTB, bullseye 084, 12."* |
| Shot down / ejection | *"one two is down, good chute, bullseye …"* or *"no chute"* · *"ejecting, ejecting."* · emergency beacon on Guard · 90 s later on Guard: *"Mayday …, on the ground, bullseye …, uninjured."* → AWACS: *"copy, SAR notified, monitor guard."* (this also happens when **you** eject) |
| Fuel / weapons | *"joker."* (below 35 %) · *"bingo."* of an element on the flight frequency, then the lead for the whole flight *"Ford one, bingo, RTB."* (below 22 %) → AWACS: *"Ford one, Overlord, copy bingo."* · *"winchester."* |
| Every 15 min in the air (flight frequency; not right after their own shot) | *"Ford, ops check, one, six point two, four and two."* – *"two, five point nine, four and two."* (fuel in thousand lb, then Fox-3 and Fox-2) |
| You ask: *"Ford one, say status"* (or *"Ford one two, say status"* for one element; on the AWACS/tactical net) | tactical frequency: *"Ford one, engaged north group, six point two, four and two."* (engaged / targeted / on station, lowest fuel in the flight, Fox-3 and Fox-2 summed) |
| You ask: *"Ford one, Dagger one, say position"* | *"Ford one, bullseye 260, 25, angels 25."* |
| Lead to lead: *"Ford one, Dagger one, targeted south group."* | *"Ford one."* – the south group is yours, Ford drops it (*"skip it"*) and takes another; if Ford already has another group: *"Ford one, targeted north group."* |
| Heading home (after "on station": for 60 s more than 40 NM from the station, heading for the nearest friendly airfield and 20 NM closer to it; not after bingo or a shot in the last 5 min) | *"Overlord, Ford one, RTB, checking out."* → AWACS: *"Ford one, Overlord, check out approved."* The flight then lands at the nearest friendly airfield as an arrival under DCS Theatre Control (Approach, Tower; also after bingo). |
| Climbing through 10,000 ft (with an AWACS) | *"Overlord, Ford one, checking in as fragged, flight of two, angels 20, playtime 55."* (playtime: minutes until bingo) → AWACS: *"Ford one, Overlord, radar contact."* |
| Merge | *"merged."* (within 3 NM and less than 5,000 ft altitude difference) |

**Settings** (`config.jsonc`, or "AI flights in combat" in the settings window):

| Key | Default | Meaning |
|---|---|---|
| `"AiFlightComms"` | `"voll"` | `"voll"` = all calls; `"taktisch"` = only fox, engaged, timeout, out, splash, trashed, bingo, defending, merged, down and Guard calls; `"aus"` = off |
| `"AiFlightRadiusNm"` | `60` | Only AI flights within this distance of a player on their side talk |
| `"AiOwnWingmen"` | `false` | Your own AI wingmen also talk (DCS already voices them) |
| `"AiFollowAwacs"` | `true` | Friendly AI fighters actually fly the group the AWACS commits them on (AttackGroup in the mission script); *skip it* / *reset* takes it away again. The AWACS also moves 40 NM away from a group heading for it (10 min). A fighter shot at attacks the shooter's group at once. `false`: the AI flies its mission; the AWACS does not commit AI flights, a flight calls "Overlord, Ford one, committing." itself when a group is hot within 40 NM |

To keep the frequency usable, at most 10 low-priority and 16 normal calls are sent per minute on each frequency. Extra low-priority calls are dropped.

### Commanding your AI wingmen

You can give your AI wingmen orders by voice, like the DCS radio menu (Wingman / Flight). Start with the wingman number or "Flight", optionally with your flight's callsign in front: *"Two, go trail."* · *"Enfield one three, rejoin."* · *"Flight, engage bandits."* DCS Theatre Control then selects that item of the DCS radio menu for you. No keys are pressed, so it works with Easy Communication off, in every aircraft and in every DCS language. DCS voices the order and the wingman's reply itself, the same as with the menu.

**Which frequency:** say the order on your flight's own frequency (the frequency of your group in the mission editor, where you hear your wingmen), or on any frequency a DCS Theatre Control controller is on. On the flight frequency DCS Theatre Control acts on wingman orders only; anything else you say there is flight chatter and no controller answers. The flight frequency has to be AM.

**Needs one line in `autoexec.lua`.** The radio menu lives in the script environment of the simulation, not in that of the DCS Theatre Control hook. So at the admin prompt setup also adds a line at the end of `<DCS folder>\Scripts\autoexec.lua`, which loads only `Scripts\DcsTheatreControl\DcsTheatreControlWing.lua` from Saved Games. DCS reads that file only when it starts: restart DCS once after installing. If an order does not arrive, DCS Theatre Control says *"Wingman: command not received ..."*; then run **Start menu → DCS Theatre Control → Repair after DCS update** and restart DCS. Uninstalling removes the line again.

**Other players (new, not tested in DCS yet):** every player this PC cannot press keys for (other multiplayer players, every player on a dedicated server) gets the same spoken orders natively: DCS Theatre Control has the server send the order from the player's aircraft to the wingmen of the player's group ("Flight" reaches all of them), no menu and no `autoexec.lua` line needed on their side. The same goes for "abort refuel" and "complete" to the tanker, which release the DCS tanker. The DCS ground crew (rearm, ground power, repair) is not covered: those entries go to the ground crew of the airfield, and DCS Theatre Control doesn't know how to address it from the server.

| Say | Order in the DCS menu |
|---|---|
| *rejoin* · *join up* | Rejoin Formation |
| *go trail* · *line abreast* · *wedge* · *echelon right* / *left* · *finger four* · *spread four* · *close formation* · *open formation* | Formation |
| *cover me* | Cover Me |
| *engage my target* · *engage my enemy* · *engage bandits* · *engage air defences* · *engage ground targets* · *engage ships* | Engage |
| *mission and rejoin* · *mission and RTB* | Engage → Mission and Rejoin / RTB |
| *RTB* · *resume route* · *hold position* · *go to tanker* | Go To / Hold Position |
| *pincer left* / *right* / *high* / *low* | Go Pincer |
| *radar on* / *off* · *ECM on* / *off* · *smoke on* / *off* · *jettison* | Radar, ECM, Smoke, Jettison Weapons |
| *Flight, check in* | Flight Check-In |

- **Only what the menu of your aircraft offers.** In the F-16C, for example, formations are only in the Flight menu. If an order isn't in the menu, a text in the game tells you so.
- **Two-ship:** some modules (F-16C, F/A-18C) don't list "Wingman 2" when you are a flight of two. "Two, …" then goes through Flight, which reaches only him. For the same reason the last wingman of a bigger flight can only be reached through Flight in those modules.
- **Only for the player at the PC running DCS Theatre Control** (single player, or the host in multiplayer). Your wingmen must be on your radio's frequency, as with the menu.
- **Another callsign in front** is not an order: *"Texaco one two, Enfield one one, request rejoin"* goes to the tanker.

### CSAR (helicopters)

If a pilot of your side ejects over land, a helicopter player can pick them up (AI pilots count within about 120 NM of a player). Nothing is spawned: the survivor exists only in DCS Theatre Control and on the radio.

- **Survivor:** where the chute came down (DCS event), otherwise where the pilot ejected. There is no pickup from the water.
- **Call for helicopters:** once a helicopter player of that side is in the mission, the AWACS calls on guard: "Any helicopter, Overlord, downed pilot Enfield one two, bullseye two seven zero, 25 miles."
- **Taking it:** "Overlord, Pedro 1-1, will pick up" (or "request CSAR", "en route to the survivor", or wheel/F10 **Emergency → CSAR pickup**). You get the nearest survivor of your side within 100 NM: "Pedro one one, Overlord, copy, downed pilot Enfield one two, bearing two seven zero, 12 miles. Contact him on guard." Without an AWACS the survivor answers himself.
- **On guard:** within 3 NM the survivor hears you: "Pedro one one, Enfield one two, I hear you, you are north of me." Ask for a signal with his callsign, "Enfield 1-2, Pedro, pop smoke", or with **Emergency → CSAR smoke / flare**. By day he pops orange smoke, at night a red flare, when you are within 5 NM and at most once a minute.
- **Pickup:** land within 50 m of him and stay on the ground for 30 s. The crew reports on the intercom: "Survivor in sight, he's coming to us.", then "Survivor on board, door closed. Clear to lift." If you land 50–300 m away, the crew tells you where he is.
- **Rescued:** land again at least 3 NM from the pickup point (base, FARP, ship) and stay for 10 s: "Survivor delivered." The debriefing notes `CSAR: Enfield one two rescued, 25 min after the ejection`, and the logbook counts it.
- If your helicopter is lost or you leave the slot, the survivor waits for the next helicopter. A survivor on board is lost with the helicopter. A dead pilot, or a player who respawns, is no longer a survivor.

### Tasking station (OCS)

A mission can hold tasks for players: close air support in a valley, a SAM site to suppress, a CAP station. The **Operation Command Service** (OCS) gives them out by radio, guides you to the area and takes your status reports. Like the other stations it exists only when the mission has task zones (see [Task zones](#task-zones-for-the-tasking-station-ocs) for mission builders). It spawns nothing, and it does not check by itself whether a task is done: you report it.

- **Callsign and frequency:** "Bossman" on 258.5 MHz. Change them in config.jsonc with `"OcsName"` and `"Frequencies"` → `"OCS"`. Both sides use the same station, and each side only hears its own tasks.
- **Calling it:** tune 258.5 over SRS, or say "Bossman" or "request tasking" in a call, or use the radio wheel page **Tasking**. The page is there only when the mission has task zones for your side. The same entries are in the F10 menu under **AWACS / Tanker / Center → Tasking** (F10 allows only 9 groups per level).
- **Which task you get:** the type you name (*"Bossman, Hawg 1-1, request CAS tasking"*), otherwise the nearest open task that suits your aircraft. Pure fighters (F-15C, Su-27, Su-33, J-11A, MiG-29, MiG-15, F-86, MiG-19) get CAP; helicopters get CAS, strike, recon or CSAR; all other aircraft get anything but CSAR. Among the open tasks, the one with the fewest pilots on it comes first.
- **Briefing:** task name, the mission's short briefing, the objectives, bearing and distance to the area, what the mission has in the zone (enemy ground units and statics for CAS, strike and SEAD, known enemy SAM sites for SEAD, survivors for CSAR) and who controls you there: for CAS a JTAC or FAC(A) of your side within 10 NM of the zone, for CAP your AWACS or GCI.

> *"Hawg one one, Bossman, tasking CAS Alpha. Support troops in contact near Gori. Objective one: Destroy the armour. Objective two: Return safely. Task area bears three five four, 40 miles. Three enemy ground targets reported in the area. Contact Axeman one one, one three three decimal five, for terminal control. Report on station."*

| You say (recognised words) | OCS answers |
|---|---|
| **checking in, request tasking** (*request tasking*, *ready for tasking*, *request CAS / SEAD / CAP / strike / recon / CSAR*) | The briefing above. If you already have a task, the briefing again. Without a fitting task: *"no tasking for you at this time."* with the open tasks. |
| **say available tasks** | *"tasks available: CAS Alpha, CAP North."* (only the active tasks of your side) |
| **request vector to task area** | *"CAS Alpha. Task area bears three five four, 40 miles."* |
| **on station** (*established*, *in the area*, *on task*) | *"copy on station CAS Alpha. Three enemy ground targets reported in the area. Report task complete."* More than 5 NM outside the zone: *"negative, task area bears …"* |
| **task complete** (*mission complete*, *target destroyed*) | *"copy task CAS Alpha complete. Three targets destroyed. Good work. Report ready for further tasking or RTB."* The task is then closed for your side until the mission restarts, the other pilots on it are told, and the mission gets its `doneflag`. |
| **unable** (*abort*, *cancel*) / **winchester** (*bingo*, *RTB*) | *"copy, task CAS Alpha cancelled. Report ready for further tasking."* / *"copy winchester, task CAS Alpha remains open. RTB."* |
| **request new tasking** (*new task*, *next task*) | The next task, not the one you have. |
| **checking out** | *"copy checking out. Good day."* A task you still had stays open for others. |

The OCS also calls you by itself, at most one call at a time: *"entering task area CAS Alpha, report on station"*, *"no further enemy ground targets reported in task area CAS Alpha. Report task complete."* (CAS and strike), *"task CAS Alpha cancelled"* when the mission switches the task off, *"task CAS Alpha is complete, Hawg one two reported it"* and, when you have no task, *"new tasking available, STRIKE Delta"*. These calls go to the flight lead. After landing and shutting down away from the task area your check-in ends. The debriefing lists each step (assigned, on station, complete with the time and the targets destroyed, aborted). The module **Tasking (OCS)** can be switched off in setup or the settings window.

### Ground crew and crew chief

The ground crew is **off by default**. Turn it on in the F10 menu **DCS Theatre Control → Settings → Ground crew on/off** (*Show* displays the current state). To make it the default for all missions, set `crew = true` in `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`. A single mission can override this in a *Mission Start* trigger with the action *DO SCRIPT* and the code `DCSTC_OPTIONS = { crew = true }`. The ground crew consists only of soldiers and vehicles; DCS Theatre Control still spawns no aircraft.

What happens:

- **Parked:** after you have stood still on a parking spot for 10 s, a crew chief appears front left and a fire guard front right. The crew chief talks to you **on the intercom** of your aircraft through SRS. Without SRS you only see the text.
- **After landing:** a fuel truck and an ammo truck drive up from a nearby free spot and stay for 4 minutes. They are scenery only. Refueling and rearming still go through the DCS ground crew (`\` → F8), and a text reminder tells you so.
- **Taxiing out:** as soon as you start to roll, each soldier walks off sideways, away from your path. The trucks stay where they are, and everything disappears after you have left. After their 4 minutes the trucks drive off sideways, away from the aircraft.
- **Crash or heavily damaged landing:** a fire truck comes and leaves after 5 minutes.

| When | Crew chief (intercom) |
|---|---|
| Parked before the flight | *"Crew chief on the headset, ready when you are."* |
| Parked after landing | *"Welcome back! Chocks in, clear to shut down."* |
| Trucks arrive | *"Fuel and ammo trucks standing by."* |
| Ground approves startup | *"Clear on the left, clear on the right, fire guard posted. Cleared to start engines."* |
| Taxiing out | *"Chocks removed, pins pulled. You're clear of the area, have a good flight!"* |

The crew chief's voice is set in `config.jsonc` → `"Voices"` → `"Crew"` (default `"en_US-ryan-medium"`).

### Quick reference: phrases

| Station | Say | Gets you |
|---|---|---|
| AWACS | checking in · picture · bogey dope · declare [bullseye 030 45] · spiked 270 · request sort · committing north group · splash one · request nearest tanker · bingo, vectors to Kutaisi · mayday · checking out · Ford one, say status (AI flight) | check-in with picture · picture · nearest group BRAA · ID · spike source · targets per element · confirmation · copy · tanker position and TACAN · bearing and distance to the field · nearest field and handover · no more unprompted calls · the AI flight answers with its status |
| Tanker | request rejoin · visual · observation · pre-contact · disconnect · right wing · refuel complete · abort | rendezvous · cleared to join / number · cleared pre-contact · cleared contact · move to the right wing · report complete or request more · total offload, cleared to depart |
| Range | checking in · in hot · in dry · off safe · winchester · checking out | range briefing · cleared hot · cleared dry · pass result · switches safe · summary and exit |
| JTAC / FAC(A) | checking in · ready to copy · readback · request mark · laser on · tally target · in from the west · off north · checking out | situation · 9-line · readback check · mark · laser · advise IN · cleared hot / continue / abort · damage report · copy checking out |
| OCS | checking in, request tasking · say available tasks · request vector to task area · on station · task complete · unable · winchester · request new tasking · checking out | briefing with objectives, area and handover · open tasks · bearing and distance · targets in the area · damage count, task closed · task cancelled · task stays open, RTB · next task · copy checking out |

The settings for these stations (`AwacsBullseye`, `AwacsNewGroupNm`, `TankerVectors`, `CommsKey`, voices) are listed in the [config.jsonc reference](#configjsonc-reference) · [Situation map in the browser](#situation-map-in-the-browser).

## Multiplayer, dedicated server, custom frequencies and other maps

### How multiplayer works

DCS Theatre Control runs on **one** PC per session: the PC of whoever hosts the mission. Every controller runs there: Ground, Tower, Approach, ATIS, AWACS, tankers, range and carrier. All players in the mission, human or AI, are traffic for those controllers.

Who is host and who is client is decided automatically when the mission starts:

| You are… | DCS Theatre Control runs as | What it does |
|---|---|---|
| Single player | Host | Everything, for you |
| Hosting a multiplayer mission from the game | Host | Everything, for you and every other player |
| Joining someone else's server, with DCS Theatre Control installed | Client | Radio wheel only. Your requests go to the host. |
| Running a dedicated server (`DCS_server.exe`) | Host, in the background | Everything, for all players. Nobody sits at the server PC. |

You don't need to configure anything for this. DCS Theatre Control starts with every mission and picks its role.

### Host mode: every player gets their own controller sequence

When you host, DCS Theatre Control handles every human player in the mission separately:

- **Each player has their own sequence.** One player can be taxiing while another is on radar vectors and a third is in the overhead. Each player talks to the controllers of the airfield whose frequency they have tuned in SRS. If they have no airfield frequency tuned, they talk to the nearest airfield.
- **Players are traffic for each other.** Traffic calls, taxi conflicts ("give way to the FA-18C on your right"), landing sequence and pattern spacing include both other players and the mission's AI aircraft.
- **Flights form automatically.** Players in the same DCS group who are within 1 NM of each other fly as one flight, with the lead's sequence. The lead is the player with the lowest callsign. Ground, Tower and Approach then handle the flight as a unit. A wingman who moves more than 3 NM away gets their own sequence again.
- **Callsigns come from each player's DCS slot** (e.g. `Enfield11` becomes "Enfield 1-1"). "MyCallsign" in the settings only changes the host's own callsign. If several players sit in slots without a western callsign, the first one gets "Callsign" from config.jsonc and the others are called by their player name.
- With "CallsignFromUnit", every player is called by the unit name of their slot when it looks like a callsign (`VICTORY 9-1` becomes "Victory 9-1").
- With "CallsignFromPlayer", every player whose DCS player name carries a callsign before a "|" (`GUARDIAN 1-1 | Christian`) is called by it, whatever the slot. This works on a dedicated server too.
- **Text messages go to each player's own group**, so you only see controller text meant for your group (and only if you are tuned to that frequency). Voice goes out over SRS on the controller frequency, so you hear exactly what you would hear on that frequency in real life. That includes the calls to other players.
- **Controllers work only for their own side.** An airfield held by the enemy coalition has no controller for you.

Two requirements:

1. **Everyone uses the host's SRS server.** DCS Theatre Control starts the SRS server on the host PC itself and listens to it locally. Every player connects their SRS client to that server, using the host's IP address and the SRS port (default 5002).
2. **Only the host's DCS Theatre Control controls anything.** Settings in config.jsonc that change controller behaviour, such as frequencies, voices and AWACS options, and the own airfield frequencies in `frequencies.jsonc` are taken from the host PC.

DCS Theatre Control spawns no aircraft in multiplayer either. It only provides the radio for units that are in the mission, including AWACS, tankers and AI flights that the mission spawns later.

### Client mode: other players with their own DCS Theatre Control

If you join someone else's multiplayer mission and have DCS Theatre Control installed, DCS Theatre Control detects this at mission start and switches to client mode. A small window opens with this message:

```
DCS Theatre Control client: radio wheel with key ' (apostrophe, right of ;) (DCS in front). Requests go to the host via DCS.
Talk: just use SRS on the controller frequency. Keep this window open.
```

In client mode:

- **The radio wheel works.** Open it with your wheel key (default `'`, the apostrophe; DCS must be the active window). Select with `1`–`9`, go back with `Backspace` and close with `Esc`. Each request is sent to the host's DCS Theatre Control as a DCS chat message starting with `ATC>`. The host intercepts it, so nobody sees it in the chat. The host answers as if you had made the call yourself, over SRS and as text to your group.
- **Voice works as usual.** Press your SRS push-to-talk on the controller frequency and speak.
- **What clients don't get.** Your local DCS Theatre Control does not start SRS, does no speech recognition and runs no controllers. The ENTER suggestion in the wheel centre works only on the host, because the client has no flight state to base it on. The client wheel shows no frequencies, because only the host knows them (map and `frequencies.jsonc`). The client also gets no wheel text in the game (VR); that text comes from the host's DCS Theatre Control for its own aircraft only.
- **The host must run DCS Theatre Control.** If the host doesn't run it, nobody intercepts your `ATC>` requests and nothing answers.
- **Versions.** When you take a slot, the server writes one chat line to you: "This server runs DCS Theatre Control 1.0.1. ...". If your DCS Theatre Control has another version, you get a second line saying whether yours is older (update it) or newer (some radio wheel entries may not reach the server). Your version also goes to the server's `atc-log.txt` ("[ATC] Player Hawk: DCS Theatre Control 1.0.0 (server 1.0.1, older)"). Both sides need 0.23.21 or newer for the check. Different versions still work: the controllers, voices and logic are those of the server.

### Players without DCS Theatre Control installed

Players don't need to install DCS Theatre Control at all. If the host (or the dedicated server) runs it, every player in the mission can use it like this:

- **Voice over SRS.** Connect to the host's SRS server, tune the controller frequency and talk, in English. Example:
  > "Kutaisi Ground, Enfield 1-2, request startup"
- **F10 menu.** `F10 -> DCS Theatre Control` has the same requests as the radio wheel (Ground, Tower, Approach, AWACS / Tanker / Center, General, emergency…). Every player gets their own `DCS Theatre Control` menu. If several players share one group, the `DCS Theatre Control` menu has a submenu for each player, named by callsign.
- **Controller text** appears in the game for your group, and the voice comes over SRS.

They don't get the radio wheel or the ENTER suggestion. Their F10 requests are still spoken by the pilot voice, like everyone else's.

If DCS Theatre Control isn't running on the host, the F10 menu replies:

> DCS Theatre Control is not running – Start menu -> Start DCS Theatre Control, then send again.

### Dedicated server, step by step

DCS Theatre Control can run on the PC of a DCS dedicated server (`DCS_server.exe`) without a player sitting at that PC.

**Before you install**

1. Install the DCS dedicated server. Start it **once** so that it creates its Saved Games folder: `Saved Games\DCS.server`, `DCS.dcs_serverrelease`, `DCS.release_server`, `DCS.openbeta_server`, or the name you pass with `-w <name>`.
2. Install SRS on the **same PC**. DCS Theatre Control starts the SRS server if it isn't running already. A command-line SRS server that is already listening on its port counts as running.
3. Install DCS Theatre Control **under the same Windows user account that runs `DCS_server.exe`**. DCS Theatre Control and the server exchange data through that user's temp folder, settings and registry. Under different user accounts they can't see each other.

**Setup**

4. Run `DCS-Theatre-Control-Setup.exe`. On the task page, tick **"Dedicated server"**:
   - On a PC with **only** a dedicated server (no `Saved Games\DCS`), the box is ticked for you, and setup installs only for the server.
   - On a PC that also has the game, tick the box yourself. The game installation is set up as usual as well.
   - Unticking the box later removes DCS Theatre Control from all server instances and takes its line out of the server's `MissionScripting.lua`.
5. On the next page, **"Server instances"**, tick the Saved Games folder of every server instance that should run DCS Theatre Control. Each instance you start with `-w <name>` has its own folder `Saved Games\<name>`. Setup lists every server folder it finds there; **"Add folder ..."** adds one it didn't find. Unticking an instance removes DCS Theatre Control from it again (hook, mission script and the files setup wrote; your `DcsTheatreControlOptions.lua` stays). Run setup again any time to change the list. Each instance gets its own DCS Theatre Control.
   - **Several instances running at the same time:** give each one a name in its `Saved Games\<name>\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`, e.g. `instance = "server2",` (letters, digits, `-` and `_`). Setup does this for you when you tick several instances on its "Server instances" page: every instance after the first gets its folder name (`DCS.server2` becomes `instance = "server2"`); a file that already has an instance line is left alone. At mission start that instance then starts its own DCS Theatre Control with `--instance server2`, and the two don't see each other's traffic. Each one has its own exchange folder `%TEMP%\DcsTheatreControl-server2`, its own settings `config-server2.jsonc` (on first start a copy of `config.jsonc`, so set the SRS port of that server there) and its own logs `atc-log-server2.txt` / `atc-debug-server2.txt`. The map page takes the next free port (18601, ...). The window title shows `[server2]`. To start one by hand: `DcsTheatreControl.exe --instance server2`. One instance may stay without a name, and then it works as before. Every running instance needs its own memory for speech recognition.
6. If setup can't find the server's installation folder (the one that contains `bin\DCS_server.exe`), it asks you for it.
7. Setup puts the hook and the mission script into the Saved Games folder of each ticked instance, under `Scripts\Hooks` and `Scripts\DcsTheatreControl`. It also adds one line to the server's `Scripts\MissionScripting.lua`, which loads only the DCS Theatre Control script. The step that asks for the wheel and push-to-talk keys is skipped when no game is installed.

**Running**

8. Start the server and load any mission. DCS Theatre Control starts minimised with every server mission and runs in the background:
   - no radio wheel, overlay, keys or microphone, and no SRS client (only the SRS server)
   - no own aircraft: all players are traffic
   - controllers hear players over SRS and get their positions from the mission
   - text goes to each player's group in the game
9. Players connect SRS to the SRS server on the server PC and use DCS Theatre Control as described above: voice, the F10 menu, and the radio wheel for players who have DCS Theatre Control installed (client mode).

Background mode switches on automatically when `DCS_server.exe` runs **without** `DCS.exe` on the same PC. If you also run the game on the server PC, you can force background mode in config.jsonc:

```jsonc
"Dedicated": true,   // default false
```

On a dedicated server, these files apply to all players:

- `%LOCALAPPDATA%\Programs\DCS Theatre Control\config.jsonc` on the server PC: frequencies, voices, AWACS options
- `%LOCALAPPDATA%\Programs\DCS Theatre Control\frequencies.jsonc` on the server PC: own airfield frequencies
- `<server Saved Games>\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`: default mission options (ground crew)

**After a DCS server update**

DCS resets `MissionScripting.lua`. To fix it, run **Start menu -> DCS Theatre Control -> "Repair after DCS update"**. This also repairs the server installation you chose during setup.

**Limitations**

- The SRS server must run on the same PC as DCS Theatre Control. DCS Theatre Control connects to it locally and can't use an SRS server on another machine.
- On the server, nobody is "you". Settings that only affect the host's own aircraft do nothing, such as "MyCallsign", the DCS radio menu key and runway lights via the menu.

### Custom frequencies per airfield

By default each airfield uses the frequency that DCS gives it on the map, the one shown on the F10 map. Ground, Tower and Approach share it, on UHF and VHF. You can give an airfield its own frequency for each controller in the file **`frequencies.jsonc`** in the DCS Theatre Control folder (`%LOCALAPPDATA%\Programs\DCS Theatre Control\frequencies.jsonc`, next to `config.jsonc`).

**The file**

- **DCS Theatre Control creates it for you** when it loads the airfields (at the first start with a mission, and on every map change). Setup doesn't install it, and uninstalling keeps it, like `config.jsonc`. On a server you can also create or update it without DCS running with `DcsTheatreControl.exe --frequencies`.
- **It already lists every airfield of every installed map**, one section per map, with one commented-out line per airfield that shows the values DCS Theatre Control uses today (DCS map, ATIS and config.jsonc):

  ```jsonc
  {
    // ===== Caucasus =====
    // "Kutaisi": { "ATIS": 263.5, "Ground": [263.0, 134.0], "Tower": [263.0, 134.0], "Departure": [263.0, 134.0], "Approach": [263.0, 134.0] },   // id …
    // ===== Nevada =====
    "Nellis": { "ATIS": 270.1, "Ground": 275.8, "Tower": 327.0, "Departure": 273.55, "Approach": 379.0 },   // id …
  }
  ```

  To set your own frequencies, remove the `//` in front of an airfield line and change the numbers, as for Nellis above. The `// id …` comment at the end of a line is how DCS Theatre Control recognises the airfield when it adds new ones; leave it in place.
- **Airfields with a UHF frequency that is not in the map files** (most of the Persian Gulf map) get it from DCS itself, the same UHF value the F10 map and the briefing show, once a mission is running. Lines for them added to the file after that show both values, for example `"Tower": [251.1, 126.5]`; lines already in the file keep what they say. Only airfields that really have no frequency in DCS show a single value. Airfields without any DCS frequency show the `config.jsonc` frequencies (`"Ground": 264.5, "Tower": 265.0, "Departure": 266.5, "Approach": 266.5` by default).
- **New maps and airfields** are added as commented lines when they appear. Your own lines are never changed.
- **Examples at the top** of the file show a `"Carrier"` entry with Red Crown and a `"CenterSectors"` list with a Center and a GCI. Remove the `//` and change the values. Older files get the examples added.

**Rules**

- **Controllers:** `ATIS`, `Ground`, `Tower`, `Departure`, `Approach`. Upper or lower case doesn't matter.
- **Values:** one frequency in MHz, or a list such as `"Ground": [275.8, 121.8]` (UHF and VHF). Every value must be between 30 and 400 MHz.
- **Airfield name:** as DCS names it. Case, hyphens, spaces and punctuation are ignored, so `"senaki kolkhi"` matches `Senaki-Kolkhi`. A unique part of the name is enough. If the part matches more than one airfield, the entry is ignored.
- **Map sections:** lines under `// ===== <map> =====` apply only on that map, named after its folder in `Mods\terrains` as the file lists it (`Sinai`, `GermanyColdWar`). Lines above the first section apply on every map.
- **Only the listed airfields:** with `"OnlyListed": true,` DCS Theatre Control works only at the airfields that have an active line in the file. All other airfields are silent: no Ground, Tower, Approach or ATIS, no control zone or runway calls, no entry in the radio wheel or on the kneeboard, and they are not used as destination, alternate or emergency field. A call to one of them gets no answer (atc-log.txt notes it). AI departures there take off without waiting for a clearance. Center, AWACS, tankers, carriers and ranges are not affected. Under a map heading the line applies to that map only, above the first heading to every map. If no airfield of the map is listed, all of them are silent. The file has a commented example at the top. Example for a squadron that runs only a few bases on Germany Cold War:
  ```jsonc
  // ===== GermanyColdWar =====
  "OnlyListed": true,
  "Nordholz": { "Ground": 251.0, "Tower": 257.8 },
  "Wunstorf": { "Tower": 250.5 },
  ```
- **Controllers you don't list stay on the map frequency.** If you don't list Departure, Approach handles departures as before.
- **Own station names:** `"Names": { "Approach": "Nellis Control" }` in an airfield line gives a controller (Ground, Tower, Approach, Departure) its own name. The controller then speaks with this name ("Enfield one one, Nellis Control, identified …"), Tower hands you off to it ("contact Nellis Control three eight five decimal four"), and a call that starts with the name ("Nellis Control, Enfield 1-1, inbound") reaches it. Departure without its own name and without its own frequency uses the Approach name. Example for Creech, which has only a Tower while Nellis Control handles Approach and Departure:
  ```jsonc
  // ===== Nevada =====
  "Nellis": { "Approach": 385.4, "Names": { "Approach": "Nellis Control" } },
  "Creech": { "Tower": 360.6, "Approach": 385.4, "Names": { "Approach": "Nellis Control" } },
  ```
  Several airfields with the same name and the same frequency are one radar: a call on it goes to the airfield you are working with (otherwise the nearest one). Names are letters, digits, spaces, apostrophes and hyphens, 2 to 40 characters.
- **Changes apply as soon as you save** the file. No restart is needed.
- **Invalid entries are ignored**, and each one gets a line in `atc-log.txt`, for example:
  ```
  [ATC] frequencies.jsonc: airfield "Groom Lake" not on this map – ignored
  [ATC] frequencies.jsonc: Nellis "Clearance": … – unknown controller (ATIS, Ground, Tower, Departure, Approach), ignored
  ```
  If the file isn't valid JSON at all, no own frequencies are used and `atc-log.txt` says `frequencies.jsonc: error (…) – no own frequencies`.
- **The same frequency at two airfields:** no problem, also when the stations have different names (Bitburg Tower and Hahn Tower on 122.1). On the ground the airfield you are parked at always answers. In the air it is the airfield you name in the call, otherwise the one you are already working with, otherwise the one you took off from (unless it is more than 25 NM away and you are within 10 NM of another one), otherwise the nearest one. Enemy airfields don't count.

**What changes with custom frequencies**

- **Calling a frequency reaches that controller.** A call on the Ground frequency goes to Ground and a call on the Tower frequency goes to Tower, whatever you say. On a shared map frequency, DCS Theatre Control still works out the controller from what you say.
- **Handoffs name the right frequency.** For example, Ground's taxi clearance ends with "Hold short runway zero three right, contact Nellis Tower three two seven decimal zero when ready for departure." Controllers who tell you that you called the wrong station also name the right frequency.
- **Departure becomes its own controller.** After takeoff Tower says "…contact Nellis Departure two seven three decimal five five". Departure then works you on 273.55, gives you "radar contact" and releases you at the edge of its airspace. Departure uses the Approach voice. An IFR clearance names "departure frequency two seven three decimal five five".
- **ATIS** transmits on its own frequency and names the Tower frequency.
- **The radio wheel, kneeboard and SRS listening** use the new frequencies. The wheel shows the Departure frequency while you are departing, and the ENTER suggestion is then labelled `Departure: …`.

Example exchange at Nellis with the file above:

```
(on 275.8)  Nellis Ground, Enfield 1-1, radio check
            Enfield one one, Nellis Ground, read you five.          ← Ground answers on 275.8
            …
            Ground: … Hold short runway zero three right, contact Nellis Tower three two seven decimal zero when ready for departure.
(on 327.0)  Nellis Tower, Enfield 1-1, holding short runway …, ready for departure
            …
            Tower: … contact Nellis Departure two seven three decimal five five
(on 273.55) Nellis Departure, Enfield 1-1, airborne …
            Enfield one one, Nellis Departure, radar contact …
```

**In multiplayer and on a dedicated server**, only the host's (or server's) `frequencies.jsonc` counts, and it applies to every player. A client's own file has no effect on the controllers.

**DCS's own built-in ATC** doesn't know about custom frequencies. DCS Theatre Control silences it at every airfield, so this matters only for features that rely on DCS itself: the runway-light request still checks whether you are tuned to the airfield's map frequency.

The older "Frequencies" (shared controller frequencies) and "AtisFreqs" (one ATIS frequency per airfield, needs a restart) settings in config.jsonc still work. For a single airfield, a `frequencies.jsonc` entry takes priority over both.

### Own airfield procedures (charts.jsonc)

The Caucasus airfield procedures (CRPs, entry and exit per runway, pattern altitude, taxiways, holding points) come from the DCS kneeboard charts and are built in. Put your own or more current procedures into a file `charts.jsonc` in the DCS Theatre Control folder (`%LOCALAPPDATA%\Programs\DCS Theatre Control`, next to `config.jsonc`). The file only exists once you create it.

- An airfield in `charts.jsonc` replaces the built-in entry completely. Airfields not in the file keep the built-in procedures.
- The template is `charts\caucasus.jsonc` in the DCS Theatre Control folder: the built-in data of all airfields with explanations. The easiest way is to copy one airfield's entry into your `charts.jsonc` and change it there. The template itself is overwritten by every update.
- Airfield names as in DCS (`Kutaisi`, `Sochi-Adler`, `Senaki-Kolkhi`). A name that only contains the DCS name or is part of it also works, as long as it fits exactly one airfield (`Nellis AFB` for `Nellis`). The DCS Theatre Control window shows which DCS airfield each entry went to, and lists the entries that are not on the current map.
- Reporting points in lower case are called CRPs ("report CRP north"). Write a point in capitals (`CRAIG`, `GASS_PEAK`) and the controller says its name instead ("report Craig", "Gass Peak"). The underscore stands for a space.
- `"via"` is `"overhead"` or `"initial"`, `"hand"` is `"left"` or `"right"`. Anything else, or an entry or exit point missing from `"crp"`, makes the file faulty, and the DCS Theatre Control window names the place.
- Coordinates as printed on the chart (`"42°15.924'N 042°30.086'E"`) or as DCS coordinates `[x, z]`. Courses in degrees magnetic.
- Further files `charts-*.jsonc` (one per map or author, e.g. `charts-NTTR.jsonc`) go in the DCS Theatre Control folder or its `charts` subfolder. If an airfield is in several files, `charts.jsonc` wins, then the others in the DCS Theatre Control folder by name, last those in the `charts` subfolder.
- The file is read at every mission start. If it is faulty, the DCS Theatre Control window shows the error and the built-in procedures apply.
- Works on every map. Only the Caucasus has procedures built in; on other maps an airfield has them only if it is in `charts.jsonc`. Latitude/longitude there needs the map installed, because DCS Theatre Control takes the map projection from its beacon data. DCS coordinates `[x, z]` always work.
- The control zone reaches 0.5 NM beyond the farthest CRP and up to `ctr_top_ft` (without CRPs: 5 NM around the airfield, 3000 ft above it). This is the airspace DCS Theatre Control watches for deviations.
- Parallel runways: `"land_rwy": "21L"` picks the one you land on, `"dep_rwy": "21R"` the one you take off from. You name the runway itself, the direction still follows the wind: with wind from the north, `"21L"` means 03R. Without these keys DCS Theatre Control uses the one the DCS AI uses. The AI keeps its runway, and "request runway 21 left" still works for a single flight. With different runways the ATIS says "landing runway 21L, departure runway 21R".
- Fixed runway directions: add `"tailwind_kt": 10` and `land_rwy`/`dep_rwy` keep their direction as long as the tailwind on that runway is 10 kt or less. Nellis with `"land_rwy": "21R", "dep_rwy": "03L", "tailwind_kt": 10` lands on 21R and departs from 03L; above 10 kt tailwind the wind decides again. The DCS AI still uses its own runway.
- DCS Theatre Control has no real SIDs and STARs with waypoint sequences; this is about the visual procedures.

Example: Kutaisi with a 1500 ft pattern and only two CRPs.

```jsonc
{
  "Kutaisi": {
    "pattern_ft": 1500, "arrdep_max_ft": 2200, "ctr_top_ft": 2700,
    // "overhead_kt": 300,   // optional: speed for vectors to the overhead/initial below 10,000 ft
    "crp": {
      "north": "42°15.924'N 042°30.086'E",
      "south": "42°06.277'N 042°31.824'E"
    },
    "rwy": {
      "07": { "hand": "right", "side": "south", "initial_nm": 2.3,
              "entry": { "north": { "crs": 178, "via": "overhead" }, "south": { "crs": 272, "via": "initial" } },
              "exit": { "north": { "crs": 336 }, "south": { "crs": 166 } } },
      "25": { "hand": "left", "side": "south", "initial_nm": 2.3,
              "entry": { "north": { "crs": 178, "via": "overhead" }, "south": { "crs": 26, "via": "initial" } },
              "exit": { "north": { "crs": 20 }, "south": { "crs": 116 } } }
    }
  }
}
```

Without a `ground` section the airfield has no taxiway names and holding points from the chart. To keep them, copy `ground` from the template as well.

#### Several files, one per map

Besides `charts.jsonc` DCS Theatre Control reads every file in the same folder whose name starts with `charts` and ends with `.jsonc`, for example `charts-nevada.jsonc` or `charts-syria.jsonc`. Each file is built like `charts.jsonc`.

- One file per map or per author works, and you can pass a file on without merging it into someone else's.
- If two files have the same airfield, `charts.jsonc` wins, then the other files in alphabetical order.
- A faulty file is skipped and named in the DCS Theatre Control window. The other files still apply.
- Airfields of another map in a file do no harm; the window lists them as not on this map.

#### Step by step: procedures for a new airfield

1. Fly any mission on the map once. After that DCS Theatre Control knows its airfields, runways and parking spots, also without a running mission.
2. Open the [chart editor](#chart-editor) and pick the airfield. It shows the runways under their DCS names. Click the reporting points and, if you want, the routes.
3. Copy the result into `charts.jsonc` or into a file of its own such as `charts-nevada.jsonc`. This is already a complete entry.
4. Add by hand what the editor does not know. The table shows what each key means and where the value comes from.
5. Start a mission. The DCS Theatre Control window lists the airfields it took from each file, or names the place of an error.

| Key | Meaning | Where to find it |
|---|---|---|
| Airfield name | As in DCS; a clear part of it is enough (`Nellis AFB`) | Chart editor, F10 map |
| `icao` | ICAO code, for "request IFR clearance to Echo Tango Mike November" | Airfield chart |
| `airspace` | Optional. `"B"`, `"C"`, `"D"` or `"E"` = FAA airspace class (US terms, see [US airspace terms](#us-airspace-terms-faa)), `"CTR"` = ICAO control zone. Without it: `AirspaceTerms` in `config.jsonc` | Airfield chart, sectional |
| `pattern_ft` | Pattern altitude, feet MSL | Airfield chart; otherwise field elevation plus 1000 to 1500 ft |
| `arrdep_max_ft` | Highest altitude for visual arrivals and departures in the zone ("not above") | Airfield chart |
| `ctr_top_ft` | Top of the control zone, feet MSL | Airfield chart |
| `overhead_kt` | Optional. Speed Approach gives for vectors to the initial or overhead below 10,000 ft, instead of the 250 kt limit. Fast jets only; slow types keep their own speeds and the final approach stays as is | Airfield chart; for example `300` |
| `crp` | Reporting points: name and position | Chart editor; printed coordinates from a chart; the F10 map shows the position under the cursor (LAlt+Y changes the format) |
| `rwy` → `"03L"` | One block per runway end, named as in DCS | Chart editor |
| `hand` | Pattern direction: `"left"` or `"right"` | Airfield chart |
| `side` | Side of the runway the pattern is on, as the controller says it (`"south"`) | Airfield chart |
| `initial_nm` | Distance from the initial point to the threshold, NM | Airfield chart; 2 to 3 NM is usual |
| `entry` | Reporting points you may enter by, each with `"via": "overhead"` or `"initial"`. The last one is the default when your position does not decide | Airfield chart |
| `exit` | Reporting points you may leave by. The first one is the default | Airfield chart |
| `ground` → `ramps` | Named ramps. `pts`: one or more points on the ramp; a parking spot belongs to the ramp with the nearest point. `to`: taxiways to the runway, per runway. `in`: taxiways after landing, per runway (`"*"` = every runway). `vacate`: how to leave the runway | Airfield chart; positions from the F10 map |
| `ground` → `holds` | Named holding points: `pos` and the runways `rwy`. A ramp refers to one with `"hold": { "03L": "Alpha" }` | Airfield chart; position from the F10 map |
| `ground` → `ramp_only` | `true` = after landing Ground names only the ramp at this airfield, no parking spot | Your choice |
| `ground` → `stands` | Parking spot number in DCS and its name on the chart. You don't need it: DCS Theatre Control says the parking spot names DCS itself shows | – |

`"crs"` in the template is only a note of the printed course; DCS Theatre Control does not read it. Keys you leave out keep their generic value. An airfield with reporting points needs at least one `entry` per runway. Without an `exit` the departure is cleared as at an airfield without procedures; a runway without `entry` is handled as at an airfield without procedures (radar vectors to the initial).

#### Taxiways on the way out and back (ramps)

Ground only says taxiways that you write into the `ramps` entry of the airfield. DCS Theatre Control does not know the names of the taxiways in DCS. The same entry serves both directions:

- `to` is used for the taxi clearance to the runway: "taxi to holding point runway zero three right via Foxtrot, Alpha". Write **every runway you use** as its own key, named as DCS names it (`"03L"`, `"03R"`, `"21L"`, `"21R"`). `to` has no `"*"`: a runway without a key gets "taxi to holding point runway two one left" with no route.
- `in` is used after landing: "taxi to Ramp West via Alpha, Foxtrot". `"*"` means every runway.
- `pts` needs at least one point. A ramp with `"pts": []` is ignored, and Ground says no taxiways for it at all.
- A ramp is picked by position: the ramp with the point nearest to your aircraft (taxi out) or to your parking spot (taxi in).

```jsonc
"ground": {
  "holds": {
    "Alpha": { "pos": "36°13.892'N 115°02.410'W", "rwy": ["03L", "21R"] }
  },
  "ramps": {
    "Ramp West": {
      "pts": [[228, 524], [198, 508], [163, 574], [193, 590]],
      "to": { "03L": "Foxtrot, Alpha", "03R": "Foxtrot, Alpha", "21L": "Foxtrot, Echo", "21R": "Foxtrot, Echo" },
      "in": { "*": "Alpha, Foxtrot" }
    }
  }
}
```

With a named holding point (`"hold": { "21R": "Echo" }`) the clearance reads "taxi to holding point Echo, runway two one right, via Foxtrot, Echo".

#### Arrival routes (recoveries)

A route is a chain of named fixes that ends at a reporting point, like the MINTT recovery to Nellis runway 03 (MINTT, GASS PEAK, SIMNS, then report CRAIG to the tower). You ask for it by name: "Nellis Approach, Enfield 1-1, inbound via MINTT" or "request MINTT recovery". You can add a runway ("inbound runway 03R via MINTT"). If you ask for a name that is not among the airfield's routes and departures, the controller says so: "Unable Dream departure, not on file."

- Approach answers "cleared Mintt recovery runway zero three right, proceed direct Mintt, cross Mintt at or above 15000 feet, Gass Peak at or above 9000 feet, Simns at 5500 feet, report Craig." You fly the route as on the chart.
- You may report the fixes ("Gass Peak"); Approach answers "roger, report Craig". If you don't, Approach follows you from fix to fix by itself.
- About two minutes before the last point Approach hands you to the tower, as with every reporting point. There you report the point ("Craig") and get the overhead or initial.
- A route only exists on request. Without one, an inbound call gets radar vectors as before.

```jsonc
"Nellis": {
  "crp": { "CRAIG": "36°15.25'N 115°08.27'W" },
  "rwy": {
    "03L": { "hand": "left", "side": "northwest", "initial_nm": 3,
             "entry": { "CRAIG": { "crs": 120, "via": "overhead" } }, "exit": { "CRAIG": { "crs": 300 } } },
    "03R": { "hand": "right", "side": "southeast", "initial_nm": 3,
             "entry": { "CRAIG": { "crs": 120, "via": "overhead" } }, "exit": { "CRAIG": { "crs": 300 } } }
  },
  "routes": {
    "MINTT": { "rwy": ["03L", "03R"], "to": "CRAIG", "pts": [
      { "fix": "MINTT",     "pos": "36°42.74'N 115°06.29'W", "above": 15000 },
      { "fix": "GASS_PEAK", "pos": "36°24.14'N 115°10.66'W", "above": 9000 },
      { "fix": "SIMNS",     "pos": "36°17.34'N 115°10.75'W", "at": 5500 } ] }
  }
}
```

- `"rwy"`: the runways the route serves. Asked for with another runway in use, Approach says which runways it is for.
- `"to"`: the reporting point at the end. It has to be an `entry` of each of these runways.
- `"pts"`: the fixes in order. `"above"` = at or above, `"at"` = at that altitude, `"below"` = at or below, in feet. Put `"above"` and `"below"` on the same fix and it means between the two, for example `"above": 5000, "below": 7000`; the controller then says "cross Flex between 5000 and 7000 feet". All can be left out.
- `"say"`: other names you can ask for the route with, for a name the speech recognition does not get: `"say": ["ECHO"]` lets "request Echo recovery" pick ARCOE. Optional, also for departure routes.

One name for several runways: write a list of variants instead of a single route. You ask for "STRYK" as usual, and DCS Theatre Control takes the variant for the runway in use.

```jsonc
"routes": {
  "STRYK": [
    { "rwy": ["03L", "03R"], "to": "CRAIG", "pts": [
      { "fix": "STRYK",     "pos": "36°31.420'N 115°32.110'W", "above": 9500 },
      { "fix": "GASS_PEAK", "pos": "36°24.14'N 115°10.66'W",   "above": 8500 },
      { "fix": "SIMNS",     "pos": "36°17.34'N 115°10.75'W",   "at": 5500 } ] },
    { "rwy": ["21L", "21R"], "to": "APEX", "pts": [
      { "fix": "STRYK",     "pos": "36°31.420'N 115°32.110'W", "above": 9500 },
      { "fix": "GASS_PEAK", "pos": "36°24.14'N 115°10.66'W",   "above": 8500 } ] }
  ]
}
```

#### Departure routes

A departure route is a chain of fixes you fly after takeoff, then own navigation. Name it with the taxi request ("request taxi, FLEX departure") or with "ready for departure, FLEX departure".

- The takeoff clearance carries it: "after departure Flex departure, proceed direct Flex, cross Flex at or below 5000 feet, Apex at or above 9000 feet, then own navigation, runway zero three left, wind …, cleared for takeoff." With an IFR clearance it ends with "then climb and maintain …" instead. If the IFR clearance already named the departure, the takeoff clearance only repeats the name ("after departure fly the Flex departure, runway …, cleared for takeoff"). The altitude in that IFR clearance is never below the highest "at or above" altitude of the departure, rounded up to the next 1000 ft (the "expect" part is left out when it is not higher).
- When you check in with Departure, the answer is "Continue Flex departure". Departure follows you from fix to fix; after the last fix you are on your own navigation.
- Asked for with another runway in use, Tower says which runways the departure is for.

```jsonc
"departures": {
  "FLEX": { "rwy": ["03L", "03R"], "pts": [
    { "fix": "FLEX", "pos": "36°18.238'N 115°02.218'W", "below": 5000 },
    { "fix": "APEX", "pos": "36°21.57'N 114°54.34'W",  "above": 9000 } ] }
}
```

`"departures"` sits next to `"routes"` in the airfield's entry. `"rwy"` and `"pts"` work as for arrival routes, and so does a list of variants under one name; there is no `"to"`. A point whose name starts with `_` (for example `"_ARC_SOUTH"`) or that has `"silent": true` is part of the route but never spoken; the controller names only the other points. The controller corrects you on a departure only when you are more than 4 NM off the route. The route runs straight between points, so for an arc add a few silent points along it.

If a VFR and an IFR departure share one name but differ, list them as variants and add `"ifr"` to each: `true` = only with an IFR clearance, `false` = only without, missing = both. The controller picks by the clearance you have when you name the departure (the IFR clearance request itself counts as IFR); if no variant fits the runway in use and the clearance, it takes the one for the runway anyway.

```jsonc
"FYTTR": [
  { "rwy": ["25"], "ifr": false, "pts": [ { "fix": "FYTTR", "pos": "36°18.2'N 115°02.2'W", "below": 5000 } ] },
  { "rwy": ["25"], "ifr": true,  "pts": [ { "fix": "FYTTR", "pos": "36°18.2'N 115°02.2'W" }, { "fix": "APEX", "pos": "36°21.57'N 114°54.34'W", "above": 9000 } ] }
]
```

To continue an existing departure or route instead of copying its points, add `"after": "FYTTR FIVE"` to the variant: the points of that entry (defined earlier in the file, same runway) come first, your `"pts"` follow. If there is no such entry the file is rejected with that message in the log.

```jsonc
"GATE 4": { "rwy": ["03L", "03R"], "after": "FYTTR FIVE", "pts": [ { "fix": "FLUSH", "pos": "36°50.816'N 116°20.559'W", "below": 18000 } ] }
```

A departure point can also be a heading leg instead of a fix: `{ "hdg": 266, "until": 5800 }` flies magnetic heading 266 until 5800 ft, `{ "hdg": 240, "turn": "left", "untilNm": 12 }` turns left to 240 and holds it until 12 NM from the field. `"turn"` is `"left"` or `"right"` and optional, one of `"until"` and `"untilNm"` is required, and legs work in departures only. The clearance reads them ("fly runway heading until 5800, then turn left heading two four zero until 12 miles, then proceed direct FYTTR"; the heading of the runway in use is said as "runway heading"). The leg is done at the altitude or distance, then the controller continues with the next point. A leg starts where you are when the one before it ends (`untilNm` always counts from the field), and while it is active Departure only checks that you hold its heading. On the F10 map the leg is a 5 NM stub on its heading with a label such as "HDG 208 left until 12 NM", the route continues from its end.

For a VFR flight on a chart departure say "request VFR clearance to Three Lakes Range via FYTTR" (or "request VFR departure to ..."). The controller answers "cleared VFR departure to Three Lakes Range via the FYTTR departure, radar service until Fyttr, squawk ...". There is no IFR lock and no cleared altitude. After the takeoff clearance Departure follows you along the departure and ends radar service at its last spoken point ("radar service terminated, squawk 7000, frequency change approved", or "contact" the AWACS when one is in range), not only at 15 NM. In instrument weather the request is refused.

#### Published instrument approaches (approaches)

`"approaches"` next to `"routes"` holds the published TACAN, VOR, NDB or RNAV approaches of an airfield, so Approach can clear you for the procedure from the plate instead of vectoring you. This is stage 1, suggested by rmac7664 (#91).

```jsonc
"approaches": {
  "HI-TACAN RWY 3R": {
    "rwy": ["03R"], "type": "TACAN", "say": ["high TACAN runway 3 right"],
    "iaf": { "fix": "LUCIL", "pos": "36°…'N 115°…'W", "at": 10000, "hold": { "inbound": 29 } },
    "pts": [
      { "fix": "HUSTS", "pos": "…", "at": 6300 },
      { "fix": "ENGLA", "pos": "…", "at": 3900 },
      { "fix": "WEBSO", "pos": "…", "at": 3200, "faf": true },
      { "fix": "CEDRU", "pos": "…", "map": true }
    ],
    "missed": [ { "fix": "VETTT", "pos": "…", "at": 9000, "hold": true } ]
  }
}
```

- `"rwy"`: the runways it serves. `"type"`: TACAN, VOR, NDB or RNAV (without it, taken from the name). `"say"`: optional spoken names; without it the name is read ("HI-TACAN Y RWY 21L" = "high TACAN Yankee runway two one left").
- `"iaf"`, `"pts"`, `"missed"`: points as in routes (`"pos"`, `"at"`, `"above"`, `"below"`). `"pos"` can be left out when the fix is already a point of this airfield's chart. `"faf": true` marks the final approach fix (without it: the last point before the `"map": true` point). `"hold"`: `{ "inbound": 29, "turn": "left" }` or `true` = published hold at that fix.
- Arc and heading legs (`{ "arc": … }`, `{ "hdg": … }`) are accepted but skipped in stage 1: you fly them from the plate.

How it sounds: "request TACAN approach" (or the name, "request high TACAN runway three right") while the approach's runway is in use gets "proceed direct Lucil, maintain 10000, expect high TACAN runway three right approach". Within 10 NM of the IAF: "cleared high TACAN runway three right approach", and Approach watches instead of vectoring. With traffic ahead you get "hold at Lucil as published" (only if the IAF has a hold). At the FAF (or established on final inside it) Approach hands you to the Tower. A missed approach after it is the published one ("fly the published missed approach"; Approach: "continue published missed approach, hold at Vettt as published"). "Request vectors", ILS and PAR keep the radar approach.

#### Chart editor

The chart editor is a page in the browser that writes reporting points and routes for `charts.jsonc`, so you don't have to measure coordinates by hand.

- **Open it:** Start menu → DCS Theatre Control → *Chart editor*, or `http://localhost:18600/chart` while DCS Theatre Control is running (the situation map has a link). Without a running mission it shows the airfields of the last mission.
- **Pick the airfield** at the top right. The map shows its runways, the reporting points and routes it already has (blue, green, orange) and the neighbouring airfields. Drag moves the map, the mouse wheel zooms. At the bottom left you see the magnetic bearing and distance of the mouse pointer from the airfield, to place a point from a real chart.
- **Reporting point:** click on the map and type the name. In the list, choose whether it is an entry (via initial or via overhead) and an exit. This applies to all runways of the airfield.
- **Arrival route:** type the route's name, click the fixes in order, then click the reporting point where the route ends, then *Finish route*. If you click on after a reporting point, the route goes past it and that point becomes one of its fixes. Set the altitude of each fix in the list (at or above, at, at or below, between, which takes a second altitude; empty = none). The route serves every runway that has the end point as an entry.
- **Departure route:** type the name, click the fixes in order, then *Finish route*.
- A click on a point that already exists uses that point, with its name and position.
- **Result:** the text box holds the airfield's complete entry: what it had so far (also the built-in Caucasus data with its taxiways) plus your additions. *Copy* it and paste it inside the outer `{ }` of `charts.jsonc`, in place of the airfield's entry if the file already has one. It applies from the next mission start. Positions are written as DCS coordinates `[x, z]`.
- A red line above the text names what is still missing, for example a runway without an entry or exit point. Every runway of an airfield with reporting points needs at least one of each.
- The page only reads; it does not change `charts.jsonc`. Your additions stay in the browser until you remove them (×).
- Finer differences (a point as entry for one runway only, the pattern side, taxiways) are edited in the text as described above.

### Map folders (maps\<map>\)

Everything for one map can live in its own folder next to `config.jsonc`: `%LOCALAPPDATA%\Programs\DCS Theatre Control\maps\<map>\`, for example `maps\Nevada\`. Name the folder as DCS names the map (`Caucasus`, `Nevada`, `PersianGulf`, `Syria`, `MarianaIslands`, `SinaiMap` ...) or as its folder in `Mods\terrains` (`Sinai`). Upper and lower case do not matter. Every file in it is optional:

| File | Content |
|---|---|
| `charts*.jsonc` | own procedures, same format as `charts.jsonc` |
| `frequencies.jsonc` | own frequencies, same format as `frequencies.jsonc`; no `// ===== map =====` heading needed, the whole file is for this map |
| `pronunciation.jsonc` | `{ "Ramstein": "Rahm-shtine" }`, like `Pronunciation` in the config |
| `flightplans.jsonc` | flight plans, same format as `flightplans.jsonc` (`callsigns`, `flightplans`, `points`) |
| `points.jsonc` | own waypoints for flight plan routes: `{ "BTY": "36°48.0'N 116°44.9'W", "GATE1": [x, z] }` |
| `preplanned.jsonc` | only the callsign assignments, like `"callsigns"`: `{ "SPEAR-6": "NORTH RANGES" }`. Also allowed next to `config.jsonc`. On a server you swap just this file from mission to mission and leave `flightplans.jsonc` alone; it wins over `"callsigns"` in `flightplans.jsonc` |

The shared files next to `config.jsonc` keep working. If the same airfield, word, flight plan or point is in both, the map folder wins. The files are only read while that map is running, changes apply like those of the shared files, and the diagnostics zip includes the map folders.

Files made by other users are in the [community files](https://github.com/Iceman1991/DCS-ATC-Release/discussions/categories/community-files) on GitHub. You can share your own map there too.

### Flight plans (flightplans.jsonc)

A flight plan tells ATC your whole route, so "request clearance" is enough and the controller follows you along it. This is stage 1, suggested by Lt_Jaeger (#79).

**Where plans come from**

- **`flightplans.jsonc`** next to `config.jsonc` (`%LOCALAPPDATA%\Programs\DCS Theatre Control\flightplans.jsonc`). Create it yourself; changes apply on the next clearance request, errors are listed in `atc-log.txt`.
- **The mission**, in the same format as `DCSTC_CONFIG.FlightPlans` (see [For mission builders](#for-mission-builders)). Mission plans win over plans with the same name in the file.

```jsonc
{
  "points": { "BTY": "36°48.0'N 116°44.9'W", "TOPGUN": [-284000, -450000] },   // own waypoints, see below
  "callsigns": { "SPEAR-6": "NORTH RANGES" },   // flight Spear 6 (Spear 6-1, 6-2 …) gets this plan without naming it; "Spear 6-1" = only that aircraft
  "flightplans": {
    "NORTH RANGES": {
      "rules": "IFR",                       // optional: IFR or VFR; without it your request decides ("request VFR clearance")
      "from": "Nellis",                     // airfield name or ICAO code; the plan is only cleared there
      "to": "Nellis",                       // optional, default = from
      "route": "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX",
      "level": 190,                         // cruise level (flight level), optional; VFR: { "below": 100 } = at or below 10000 ft
      "handover_agency": "Nellis Control",  // who takes you at the handover marker
      "handover_freq": 385.4,
      "tankers": ["AR641A"]                 // optional, stage 1: only noted
    }
  }
}
```

**The route string**

- `FLEX.FYTTR` at the start: departure procedure from the chart of the `from` airfield (charts.jsonc `departures`). If several names are departures, the last one is flown.
- `..BTY..`: direct leg to a named point. The point comes from `"points"` of the flight plans (file or mission, see below) or from any chart of the map (CRPs, route and departure points, holding points).
- `"points"`: own waypoints for the routes, so a point needs no chart entry (and does not widen a control zone as a CRP would). Position as printed (`"36°48.0'N 116°44.9'W"`) or DCS `[x, z]`. A point here wins over a chart point of the same name; mission points win over file points. A wrong entry is named in `atc-log.txt` and skipped. Suggested by Lt_Jaeger (#79).
- `*RANGE*`: handover marker. At the end of the departure, after the last point before the marker, Departure says "radar service terminated, contact Nellis Control three eight five decimal four".
- `*DOG-S..DOG-C..DOG-N..R-61*` (or `*DOG-S*..*DOG-C*..*R-61*`): handover block. Everything between the stars is flown under the agency; these names need not be on a chart or under "points". Only one block per route.
- `"level": { "below": 100 }` (or `"level": "below 100"`): the VFR clearance says "maintain at or below 10000".
- `"say": ["R61", "dogbone north"]`: short names for the radio. With "flight plan" anywhere in the call they pick the plan: "request clearance to R61, flight plan" or "request clearance, flight plan dogbone north".
- `"squawk": "4216"`, `"mode1": "23"`: IFF codes for this plan. The clearance then gives these instead of a random code: "squawk mode one two three, mode three four two one six" (without `"mode1"` just "squawk four two one six"). Mode 3: four digits 0-7, not 7500/7600/7700; Mode 1: two digits, 0-7 then 0-3. Every aircraft that gets the plan gets the same codes. The readback "squawk mode one 2 3, mode three 4 2 1 6" counts as correct.
  Codes per aircraft with a shared plan go under `"callsigns"` (or in `preplanned.jsonc`): `"Spear 6-1": { "plan": "KLSV-DESERT", "squawk": "4216", "mode1": "23" }`; they win over the plan's codes. Without a plan (`"plan": ""` or left out) only the codes count: `"Viking 1-1": { "plan": "", "squawk": "6101", "mode1": "21" }` gives any clearance of that aircraft these codes, with or without a flight plan.
- `"tankers"` is optional and only noted for now; a tanker track needs no place in the route. If you write it into the route outside the handover block, it must be a known point.
- `BTY.APEX` at the end: recovery from the chart of the `to` airfield (charts.jsonc `routes`), with `BTY` as its transition.

**How it sounds**

```
Nellis Ground, Spear 6-1, request clearance
  Spear six one, Nellis Ground, cleared to Bty via the Fyttr departure, then as filed, climb and maintain 7000,
  expect flight level one niner zero ten minutes after departure, departure frequency …, squawk …
Nellis Tower, Spear 6-1, ready for departure
  Spear six one, after departure fly the Fyttr departure, then flight plan route, runway two one left, … cleared for takeoff.
  … (Departure flies you to BTY) …
  Spear six one, radar service terminated, contact Nellis Control three eight five decimal four.
  … (range work) …
Nellis Approach, Spear 6-1, checking in, inbound
  Spear six one, Nellis Approach, …, cleared Apex recovery runway two one left, proceed direct …
```

The clearance says "as filed" instead of reading back the plan name and its points; the log names the plan. "request clearance, flight plan" (or "flight plan on request") without a name also gets the plan filed for your callsign. In `"callsigns"` a plan can be given by its name or by one of its `"say"` names. You can also name a plan: "request clearance, flight plan North Ranges" (digits may be spoken singly: "flight plan range two three four"). A plan whose points are on no chart, or that departs from another airfield, is refused with a hint in the text window. Stage 1 does not yet fly the points after the handover marker, does not use the transition fix of the recovery and only notes the tankers.

### Kneeboard pages

At every mission start DCS Theatre Control puts its kneeboard pages into `Saved Games\DCS\Kneeboard`. DCS shows them in the kneeboard of every aircraft. The pages: radio, airfields with frequencies, patterns and CRPs, arrival and departure routes, navaids, AWACS and tankers, and two pages with the radio phrases for tanker, carrier, wingmen, JTAC and range. The frequencies are those of the running mission.

- On every map, in the language of the interface (German or English). On maps with many airfields the tables run over several pages.
- Patterns, CRPs and routes are listed for the airfields with procedures: built in for the Caucasus, otherwise from your `charts.jsonc` (see [Own airfield procedures](#own-airfield-procedures-chartsjsonc)). The routes page gives the runways of each route, its fixes in order and their altitudes ("9000+" = at or above, "5000-" = at or below, "5000-7000" = between).
- Airfield pages: every airfield from your own `charts*.jsonc` files gets its own page `ATC-2-<airfield>` (for example `ATC-2-NellisAFB`) with runways and lengths, elevation, navaids, frequencies, pattern altitude and side per runway, arrival and departure ceiling, control zone, reporting points with the runways and entry they serve, initial distance, taxi routes per apron, vacate instructions and your notes. With many aprons it continues as `…_2` and `…_3`. At most 10 airfields per map. On the Caucasus Kutaisi always has its page; the other built-in airfields are on the airfields and patterns pages.
- Caucasus only: the notes on the map.
- DCS reads the page list when the mission loads. A page that did not exist before (another map, more table pages) therefore shows from the next mission on, and the first mission after a map change still shows the pages of the previous map. A page this mission does not need shows a note and is gone from the next mission on.
- Switch off: `"KneeboardPages": false` in `config.jsonc`.
- The files are named `ATC-*.png`. Uninstalling deletes them.

### Drawings on the F10 map

At every mission start DCS Theatre Control draws the airspace of the airfields on the F10 map. Every player sees them, with or without their own DCS Theatre Control.

- **Control zone:** a blue circle around every airfield with its name and top ("Kutaisi CTR 2700 ft"). This is the airspace Tower watches (see [Airspace](#airspace)).
- **Reporting points:** a small blue circle with the name ("CRP north", "CRAIG"), at airfields with procedures (built in for the Caucasus, otherwise from `charts.jsonc`).
- **Arrival routes** (`"routes"`): a green line from fix to fix, ending at the route's reporting point.
- **Departure routes** (`"departures"`): an orange dashed line from fix to fix.
- The drawings can't be moved or deleted on the map. After a change to `charts.jsonc` they apply from the next mission start.
- Switch off: `"F10Drawings": false` in `config.jsonc`, or in the settings window.

### Other maps than Caucasus

DCS Theatre Control works on any DCS map. It doesn't use a built-in airfield list. At mission start it reads the following from the mission and from your DCS installation:

- **Airfields and runways:** every DCS airfield on the map that has runways. FARPs and helipads are not included, and neither are airfields for which DCS reports no runways. Parking spots and coalition also come from DCS.
- **Frequencies and station names:** from the map's radio data in your DCS installation, the same frequencies as on the F10 map.
- **ILS, TACAN, VOR and NDB:** from the map's beacon data in your DCS installation.
- **Terrain, magnetic variation and local time** (for the Zulu time in the ATIS): from DCS and the map. On maps DCS Theatre Control doesn't know, the ATIS has no time.

DCS Theatre Control doesn't add any traffic of its own on any map.

#### Finding the exact airfield name

The generated lines in `frequencies.jsonc` already contain the airfield names. To recognise airfield names elsewhere, any of these show them:

- **The DCS Theatre Control window** (taskbar) lists all airfields when the mission starts:
  ```
  Airfields (12): Kutaisi, Nellis, North Las Vegas, Creech, …
  ```
- **`airfields.txt`** in `%LOCALAPPDATA%\Programs\DCS Theatre Control` holds the airfields of the last map you flew. Each airfield is a line starting with `A;`, for example `A;Anapa-Vityazevo;…`. The second field is the exact name.
- **The radio wheel:** General -> "Select airfield" lists the 8 nearest airfields.
- **The F10 menu:** `DCS Theatre Control -> Ground -> IFR clearance` lists up to 8 airfields of your side by name.
- **The F10 map** shows DCS's airfield names.
- **atc-log.txt:** if a `frequencies.jsonc` name matches more than one airfield, the log line lists the airfields it matched.

#### Limitations on other maps

- **Only Caucasus has been tested.** Every other map should work, but expect rough edges, and please report them.
- **Detailed procedures exist only on the Caucasus map, where they cover every airfield (Tbilisi-Lochini taxi routes only).** They cover reporting points, taxi routes with taxiway names and named holding points ("taxi to holding point Delta, runway three one"), backtrack on a runway with no taxiway to its end, and arrival and departure routes from the chart. Every airfield on another map is generic, unless you give it procedures in [charts.jsonc](#own-airfield-procedures-chartsjsonc):
  - Taxi clearances name the runway but no taxiways, for example "taxi to holding point runway one three".
  - The control zone is 5 NM around the airfield, up to 3000 ft above it.
  - The traffic pattern is on the left, unless terrain forces it to the right.
- **Station names on some maps sound odd.** On maps such as the Persian Gulf, the DCS radio data only has ICAO codes or run-together names. DCS Theatre Control then builds the station name from the DCS airfield name, for example "Al Dhafra AB Tower". Speech recognition expects you to say that name too.
- **Speech recognition and unusual names:** long or non-English airfield names are harder to recognise. If in doubt, use the radio wheel or the F10 menu.
- **Your DCS installation must be found.** Frequencies, station names and navaids come from it. If DCS Theatre Control can't find it, `atc-log.txt` says "DCS installation not found: frequencies from fallback data", and the shared fallback frequencies from config.jsonc are used.

### For mission builders

The Lua names changed from `DCSATC`, `DCSATC_CONFIG` and `DCSATC_OPTIONS` to `DCSTC`, `DCSTC_CONFIG` and `DCSTC_OPTIONS`; the old names keep working in existing missions.

A mission can make DCS Theatre Control speak: a coast guard station, a ship, a ground unit, a scripted warning. DCS Theatre Control speaks the call once over SRS on the frequency you give, with the voice you choose, and shows the text in the game.

In the mission editor create a trigger of type **ONCE** with the condition **TIME MORE** 10 (seconds) and the action **DO SCRIPT**:

```lua
if DCSTC then
  DCSTC.say{ text = "Batumi Coast Guard, vessel on your left, stay clear of the harbour.",
              freq = 251.0, from = "Batumi Coast Guard", voice = "bryce", side = 2 }
end
```

- `if DCSTC then ... end` keeps the mission running on a PC or server without DCS Theatre Control.
- The delay matters: DCS Theatre Control starts about one second after the mission, calls before that are ignored.
- It works on the PC or server where DCS Theatre Control runs (the mission host).

| Field | Meaning |
|---|---|
| `text` | what is said, required, at most 500 characters |
| `freq` | frequency in MHz (30 to 400), required |
| `from` | station name for the text in the game, default `Radio` |
| `voice` | an installed voice, short name is enough (`bryce`, `joe`, `ryan`, `ljspeech`, `alan`); without it DCS Theatre Control picks one |
| `side` | `1` red or `2` blue: only that coalition sees the text; without it everyone on the frequency |
| `group` | group name (or group ID): only that group sees the text |
| `fx` | `"radio"` (default, with the radio effect), `"none"` (clean), `"intercom"` (only the pilots of `group` or `side` hear it in their cockpit; `freq` is required but not used) |

Anything invalid (missing text or frequency, text too long, unknown group) is skipped and `dcs.log` gets a line starting `DCS Theatre Control: say verworfen`; the mission is not affected. Voices from your ElevenLabs account are used only through the voice table in the settings, not by name here.

#### Task zones for the tasking station (OCS)

Each task of the [tasking station](#tasking-station-ocs) is a trigger zone (circle or quad; a quad counts as the circle around it). No script is needed.

- **Name:** `TASK <type> <name>`, for example `TASK CAS Alpha`, `TASK SEAD Gori red`, `TASK_CAP_North_blue`. Types: `CAP`, `CAS`, `SEAD`, `STRIKE`, `RECON`, `CSAR`. A zone with any other type is ignored. `red` or `blue` anywhere in the name limits the task to that side; without it both sides can get it. Without a name the zones are called Alpha, Bravo … per type.
- **Properties** (Mission Editor, zone → properties, key and value):

| Key | Value |
|---|---|
| `brief` (also `briefing`, `description`) | Short briefing, spoken after the task name, for example `Support troops in contact near Gori` |
| `objective1`, `objective2` … | Objectives, spoken in the order of the keys |
| `flag` | A mission flag that switches the task on: while the flag is 0 (also at the start of the mission, before a trigger sets it) the task is not given out, and a pilot on it hears "task cancelled". Without this key the task is always active. |
| `doneflag` | A mission flag that DCS Theatre Control sets to 1 when a pilot reports the task complete. Use it in your own triggers (next phase, message, activate the next task's `flag`). |

- **Counting:** every 2 seconds the mission script counts the living ground units and statics of each side inside each task zone. That gives the "three enemy ground targets reported" in the briefing, the damage count on "task complete" and the "no further targets" call. SEAD also counts the enemy SAM sites the app knows. Units of both sides in a zone are counted separately, so a task zone over a front line works for both sides.
- **Completion** is the pilot's report. DCS Theatre Control does not decide whether a task was done, it only sets the `doneflag`.
- **Moving a task area at runtime:** a mission or game-master script can call `DCSTC.setTaskPosition("CAS", "Alpha", side, x, z, radius)` (side 1 red, 2 blue, `nil` any; radius optional, metres; x/z map coordinates like `trigger.misc.getZone`). It returns `true` when the task was found. Pilots get the new position from the next tasking on.
- **Reusing a completed task:** switch its `flag` to 0 for at least 5 seconds and back to 1 (for example after moving it and spawning new targets). The task is then open again for everyone. Reset the `doneflag` yourself if your triggers use it. The mission reports its tasks every 2 seconds, so a shorter switch can go unnoticed.

#### Options for this mission only

A mission can carry its own DCS Theatre Control settings, so the server owner does not have to edit `config.jsonc` per mission. They apply on top of `config.jsonc` while this mission runs; when it ends or another one starts they are gone, and the file on disk is never changed. Use a trigger of type **ONCE** (any time, before or after DCS Theatre Control has started) with the action **DO SCRIPT**. Set the separate variable `DCSTC_CONFIG`; do not create `DCSTC` yourself, that would stop DCS Theatre Control from starting.

```lua
DCSTC_CONFIG = {
  Frequencies = { AWACS = 252.5, Tanker = 256.0 },
  CenterSectors = {
    { Name = "Magic", Freq = 262.5, Lat = 42.2, Lon = 42.7, RadiusNm = 250, Side = "blue", Gci = true },
  },
  Notams = { Kutaisi = { "runway 07 closed", "bird activity" } },
}
```

| Key | Meaning |
|---|---|
| `Frequencies` | changes entries of the `Frequencies` table in `config.jsonc` (`AWACS`, `Tanker`, `Center`, `JTAC`, ...), 30 to 400 MHz; unknown names are ignored |
| `CenterSectors` | extra Center or GCI/CRC stations, same fields as `CenterSectors` in `config.jsonc` (`Name`, `Freq`, `Lat`/`Lon` or `X`/`Z`, `RadiusNm`, `Side` `blue`/`red`, `Gci`), at most 20 |
| `Notams` | NOTAM lines per airfield, as the `Notams` option in `config.jsonc`, at most 10 per airfield |
| `CarrierOps`, `CarrierWindowStart`, `CarrierWindowLength`, `CarrierCycle` | carrier recovery for this mission: `"flex"` or `"cyclic"` and the window minutes, as in `config.jsonc` (see [Recovery windows](#recovery-windows-cyclic-ops)) |
| `FlightPlans` | flight plans of this mission, same format as `flightplans.jsonc` (`callsigns`, `flightplans`, `points`); they win over plans with the same name in the file (see [Flight plans](#flight-plans-flightplansjsonc)) |

Everything else is ignored, with one line in `dcs.log` (`DCS Theatre Control: DCSTC_CONFIG ignored: ...`); wrong types or values only drop that entry. The change is sent once when `DCSTC_CONFIG` appears or changes (checked every 5 seconds). The log of DCS Theatre Control shows what was taken over in one line starting `[Mission] options from the mission:`. A frequency set this way is announced and used by the controllers; a new SRS frequency is only monitored after a restart of DCS Theatre Control, so prefer frequencies DCS Theatre Control already listens on.

#### Voice files for the mission editor

If you want a fixed call that also works without DCS Theatre Control (a "Sound to coalition" or "Transmit message" action), create an audio file with the DCS Theatre Control voices: settings window, **Voices** page, group *Voice file for the mission editor*. Enter the text, pick a voice, choose whether it gets the radio effect and click **Save as .ogg**. Add the file in the mission editor under *Sound to ...* or *Transmit message* (it is stored inside the .miz).

For many files at once click **Batch from text file**. The text file has one line per file, `file;voice;text`; empty lines and lines starting with `#` are skipped. Then pick a folder; files with the same name in it are replaced.

```
coast1;bryce;Batumi Coast Guard, vessel on your left, stay clear of the harbour.
coast2;joe;Batumi Coast Guard, harbour is closed until further notice.
```

Which voices may go into a mission file depends on their licence. Speaking live over SRS is not affected, every voice works there.

| Voice | Licence | In a mission file |
|---|---|---|
| joe | CC0 | yes |
| bryce | public domain | yes |
| ljspeech | public domain (LJ Speech) | yes |
| ryan | CC BY-NC-SA 4.0 (RyanSpeech) | only non-commercial, credit "RyanSpeech", share under the same licence; the window shows this notice |
| alan | all rights reserved (Mycroft AI), not for commercial use | not offered |
| ElevenLabs voices | terms of your ElevenLabs account | not offered |

## Appendix: settings, logs and troubleshooting

### The settings window

Open it from **Start menu → DCS Theatre Control → Settings** or from **Radio wheel → General → Settings**. **Save** writes your changes to `config.jsonc` and keeps the comments in that file. In the window, `Enter` saves and `Esc` cancels. Fields marked `*` take effect the next time DCS Theatre Control starts. The other fields take effect while DCS Theatre Control is running.

Pick the page on the left: General, Voices, Radio & traffic, AWACS, Frequencies, Keys & radio wheel, SRS, Modules, Advanced, Thanks (the people who support DCS Theatre Control). The search field above it jumps to the page with the field you are looking for and highlights it.

| Field | Values | config.jsonc key |
|---|---|---|
| **Your callsign** | Empty uses the callsign from your DCS slot. Otherwise a name and two digits, e.g. `Viper 1-1` (`viper11` is accepted and normalised). | `MyCallsign` |
| **Callsign from the mission unit name** | Off uses the DCS callsign. On uses the unit name when it looks like a callsign (`VICTORY 9-1` becomes "Victory 9-1"), otherwise the DCS callsign. | `CallsignFromUnit` |
| **Callsign from the DCS player name** | On uses the part of the player name before the bar (or the whole name) when it looks like a callsign (`GUARDIAN 1-1 \| Christian` becomes "Guardian 1-1"), before the unit name. | `CallsignFromPlayer` |
| **Interface language** `*` | Deutsch / English. Also switches the F10 menu language. | (language file) |
| **Controller volume** | 0–100 %, steps of 5 | `Volume` |
| **Speech pace** (1 = normal, higher = slower) | 0.70–1.50 | `SpeechRate` |
| **Pause between calls** | 0–5 s | `ReplyPause` |
| **Radio effect** | off / classic / realistic / strong / extreme | `RadioFx`, `RadioFxStyle` |
| **Radio calls also as text in the game** | on/off | `RadioText` |
| **Notes from DCS Theatre Control as text in the game** | on/off. Off: hints, error notes, landing grade and deviations no longer appear on screen (for VR without text in view). They stay in `atc-log.txt` and in the debriefing. | `HintText` |
| **Pilot voice (speaks your wheel requests)** | Pick a voice or *off*. Off sets the pilot voice to empty. | `PilotVoice` |
| **ElevenLabs (optional)** | API key, **Connect** (loads voices and quota), quota display, a voice or *Piper (as above)* per role with ▶ sample. | `ElevenLabsKey`, `ElevenVoices` |
| **Speed** per role in the ElevenLabs voice table (1 = normal, higher = faster) | 0.80–1.50 | `ElevenVoices` (`"id@1.3"`) |
| **AWACS picture as bullseye (instead of BRAA)** | on/off | `AwacsBullseye` |
| **AWACS calls new groups within** | 40–200 NM | `AwacsNewGroupNm` |
| **Hear AI traffic on frequency** | on/off | `AiChatter` |
| **AI flights in combat** | full / tactical / off | `AiFlightComms` |
| **ATIS broadcast** | on/off | `Atis` |
| **Controllers transmit with their position (SRS range and line of sight)** | on/off | `StationPositions` |
| **Check transponder (code, ident, Mode 4, via SRS)** | on/off | `IffCheck` |
| **Random NOTAMs (ILS out, runway closed, bird activity)** | on/off | `RandomNotams` |
| **Watch airspace (control zones, deviations, debriefing)** | on/off | `AirspaceWatch` |
| **Debug log for bug reports (atc-debug.txt)** | on/off | `DebugLog` |
| **Create diagnostics zip …** | button | writes `DCS-Theatre-Control-diagnostics-<date>-<time>.zip` to the desktop (see bug reports below) |
| **Create installation report …** | button | Writes a text file with the DCS Theatre Control version, Windows version, time and the installation status of the bundled speech components. |
| **Report a problem …** | button | Creates the diagnostics zip, shows it in Explorer and opens the bug report form on GitHub with version, map, aircraft and the time of your last log mark filled in. Attach the zip there yourself. |
| **Start radio self-test** | button | Checks microphone level, local speech recognition, speech synthesis and the local SRS port. |
| **Runway lights (at night)** | silent / with DCS controller (audible) / off. Takes effect the next time DCS Theatre Control starts. | `RunwayLights` |
| **Altimeter setting** | automatic (by aircraft type) / hPa (QNH) / inHg (altimeter) | `AltimeterUnit` |
| **Radio wheel in game (VR)** | text automatic (when DCS is in VR mode) / text always / off / wheel as a picture (test) | `WheelInGame` |
| **Monitor for the radio wheel** | automatic (middle of the DCS window, or on one monitor if DCS covers several) / one of the connected monitors | `WheelScreen` |
| **Fixed radio wheel numbers** | On: the top level always shows all entries of the enabled modules in the same order (for example for VoiceAttack). Switch off unused modules so they fit into keys 1-9. | `WheelFixed` |
| **Microphone (only without SRS)** `*` | Windows default or a specific device | `MicName` |
| **SRS folder** `*` | The path, with "…" to browse. It is checked for `ExternalAudio\DCS-SR-ExternalAudio.exe`. | `SrsPath` |
| **Set keys …** | Opens the key prompt (radio wheel, HOTAS, push-to-talk). | `WheelKey`, `PttKey`, … |
| **Modules** | One box per module, as in [setup](#choosing-modules). The F10 menu changes with the next mission. | (`modules.txt`, `DcsTheatreControlModules.txt`) |
| **DCS Theatre Control active** | on/off. Off: DCS Theatre Control no longer starts from the next mission, without uninstalling. No radio wheel, no F10 menu, the DCS AI radio works as without DCS Theatre Control. DCS is left clean: the hook, the scripts (with your `DcsTheatreControlOptions.lua`) and the Export.lua line move into the `dcs-off` folder of the app, the line in MissionScripting.lua and autoexec.lua comes out (admin prompt). Back on: tick the box; everything comes back (admin prompt again). Installing a new version also switches it back on. | (`DcsTheatreControlOff.txt`) |

| **Write kneeboard pages at mission start** `*` | on/off | `KneeboardPages` |
| **Draw control zones, reporting points and routes on the F10 map** `*` | on/off | `F10Drawings` |
| **Update** | Shows the installed version. *Check for updates* asks GitHub for the latest release. If there is a newer one the button becomes *Update now*: it downloads the update, checks size and checksum, runs the setup and opens this window again. The download is only the app (about 75 MB) when the speech model, voices and tools on your PC are the ones of the new release, otherwise the full release (about 850 MB); the window shows the size. Not while DCS is running. Your `config.jsonc` and keys stay. | |
| **Look for a new version at start** | on/off. On: one request to GitHub when DCS Theatre Control starts and when this window opens. A newer version is only announced (log line, this window), nothing is downloaded without the button. | `UpdateCheck` |
| **Voice per station** `*` | Per station: *Random* (one of the installed voices at each start, not the pilot voice) or a fixed voice from the `models` folder with its pitch (1.00 = unchanged, lower = deeper). With a second voice the airfields alternate. The button on the right plays a sample on the PC speakers. *All random* and *Defaults* set every row. Three or more voices from the file stay a text field. | `Voices` |
| **AI radio only within this range of players** | 10–200 NM | `AiFlightRadiusNm` |
| **Your AI wingmen transmit too** | on/off | `AiOwnWingmen` |
| **Tanker guides you to the join itself** | on/off | `TankerVectors` |
| **AI fighters fly the AWACS assignment** | on/off. Off: radio only. | `AiFollowAwacs` |
| **Station frequencies in MHz** `*` | One frequency per station, 30–400 MHz | `Frequencies` |
| **Modulation** `*`, **SRS side for stations without their own** `*` | AM / FM, blue / red | `Modulation`, `Coalition` |
| **frequencies.jsonc …** | Opens the file with your own frequencies per airfield. | (`frequencies.jsonc`) |
| **Radio wheel size** `*` | 25–95 % of the window height | `WheelSize` |
| **Talk via SRS on the controller frequency** `*`, **Connect the SRS client on start** `*` | on/off | `SrsListen`, `SrsAutoConnect` |
| **Speech recognition** `*` | Graphics card on/off, API URL, API key, API model | `AsrGpu`, `AsrApiUrl`, `AsrApiKey`, `AsrApiModel` |
| **Situation map in the browser** `*` | Port (0 = off), also from the network on/off | `MapPort`, `MapLan` |

On the *Advanced* page, **config.jsonc …** opens the file in Notepad. Center names and sectors, your own NOTAMs, the ATIS frequency per airfield and the on-speed AoA are only in that file.

### config.jsonc reference

The file is in the installation folder: `%LOCALAPPDATA%\Programs\DCS Theatre Control\config.jsonc`.

- **Format.** It is JSON, with `//` comments allowed.
- **Updates.** Setup never overwrites an existing `config.jsonc`, so your values survive updates.
- **Missing keys** use the defaults below.
- **When changes apply.** DCS Theatre Control notices when the file is saved while it is running. Settings that the settings window does not mark with `*` apply at once (except `RunwayLights`). Keys, joystick buttons, microphone, SRS and frequencies under `Frequencies` apply at the next start.

**Keys and radio wheel**

| Key | Default | Meaning |
|---|---|---|
| `PttKey` | `163` (right Ctrl) | Push-to-talk key as a Windows virtual-key code, e.g. 165 = right Alt, 161 = right Shift, 112–123 = F1–F12. Used only when SRS is not connected. |
| `PttJoystick` | `-1` (off) | Joystick ID for push-to-talk. Find it with `DcsTheatreControl.exe --buttons` or **Set keys**. |
| `PttButton` | `1` | Button number on that joystick. |
| `WheelKey` | `222` (`'` US / `Ä` German) | Opens and closes the radio wheel. `0` = no key. |
| `WheelJoystick` | `-1` (off) | Joystick ID for the wheel button. When it is set, the hat navigates the wheel. |
| `WheelButton` | `1` | Button number that opens the wheel. |
| `WheelSize` | `0.45` | Wheel size as a fraction of the DCS window height (0.25–0.95). `+`/`-` in the open wheel change it and save it. |
| `WheelScreen` | `""` | Monitor the wheel is shown on, for example `"DISPLAY2"` (choose it in the settings window). `""` = middle of the DCS window; if DCS covers several monitors, on the middle one, otherwise on the main monitor. Doesn't affect the wheel inside the game (`WheelInGame`). |
| `WheelInGame` | `"auto"` | Also show the wheel as text in the game: `"auto"` when DCS runs in VR (VR option or `--force_enable_VR`), `"on"`, `"off"`. `"window"` = the wheel as a picture in a DCS window instead (test). |
| `WheelFixed` | `false` | `true` = the top level of the radio wheel always shows all entries of the enabled modules in a fixed order, without filtering by flight phase or by whether AWACS, tanker, JTAC, carrier, range or Center are present, so Ground is always key 1. If more than 9 remain, Emergency and General stay last and entries in the middle drop out, so switch off modules you don't use. Submenus don't change; in General, Debriefing / Log is always key 7. |
| `CommsKey` | `43` (`\` US / `#` German) | Your DCS **communication menu** key as a keyboard scancode. DCS Theatre Control presses it to open DCS's own tanker menu (basket/boom) and, at dusk, at night or in poor visibility, to request runway lighting. `0` = off. |
| `MicName` | `""` | Part of the microphone name, e.g. `"FDUCE"`. Empty = Windows default. Used only without SRS. |

**Callsign and mode**

| Key | Default | Meaning |
|---|---|---|
| `Callsign` | `"Enfield 1-1"` | Used only without mission data, or for a slot without a western callsign. Normally the callsign comes from your DCS slot. |
| `MyCallsign` | `""` | Your own callsign instead of the slot callsign. `""` = from DCS. |
| `CallsignFromUnit` | `false` | Callsign from the mission unit name (`VICTORY 9-1`, `WOLF-2-1`) instead of the DCS slot. Other unit names keep the DCS callsign. |
| `CallsignFromPlayer` | `false` | Callsign from the DCS player name: the part before the bar (`GUARDIAN 1-1 \| Christian`) or the whole name (`Guardian 9-1`). Put spaces around the bar: DCS drops a bar without spaces (`WICHITA 5-1 | MONTY` works, `WICHITA 5-1|MONTY` does not). Before `CallsignFromUnit`; `MyCallsign` still wins for the host. Other names keep the unit name or the DCS callsign. |
| `Mode` | `"host"` | `"client"` = radio wheel only, with requests sent to the host through DCS. DCS Theatre Control switches to client mode by itself when you join someone else's server. |
| `Dedicated` | `false` | Dedicated server with nobody at the PC: no wheel, keys, microphone or SRS client. Switches on automatically when `DCS_server.exe` runs without `DCS.exe`. |

**Frequencies and SRS**

| Key | Default | Meaning |
|---|---|---|
| `Frequencies` | `{ "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5, "Range": 267.5, "Center": 268.5, "RedCrown": 252.5, "AWACS": 251.5, "Tanker": 255.5, "Carrier": 127.5, "JTAC": 133.5, "OCS": 258.5 }` | Station frequencies in MHz. **ATIS** is the shared ATIS frequency. **Range** is the range controller. **JTAC** is the frequency of a JTAC or FAC(A) that has none of its own in the mission. **OCS** is the [tasking station](#tasking-station-ocs). **Tanker** is DCS Theatre Control's tanker radio. **AWACS**, **Carrier** and **RedCrown** are used only when the mission unit has no frequency of its own. **Ground / Tower / Approach** are fallbacks for airfields without DCS frequency data; normally every airfield uses its own map frequency. DCS Theatre Control warns in its window if a station frequency is the same as an airfield frequency. |
| `AtisFreqs` | `{}` | Own ATIS frequency per airfield, e.g. `{ "Kutaisi": 262.0 }`. Airfields not listed use `Frequencies.ATIS`. Applies after a restart. |
| `Pronunciation` | `{}` | How the voice says single words, e.g. `{ "Ramstein": "Rahm-shtine" }`. The voices are English, so a German name is written the way an English speaker would read it. Whole words only, upper and lower case do not matter; the radio text stays as written. Applies to every voice, Piper and ElevenLabs. |
| `CenterNames` | `{}` | Center name per map, e.g. `{ "Nevada": "Seattle Center", "Caucasus:red": "Rostov Control" }`. Empty = built-in names (see [Center](#center)). |
| `CenterSectors` | `[]` | Several Center sectors per map, e.g. `[{ "Name": "Rostov Control", "Freq": 269.0, "Lat": 47.2, "Lon": 39.7, "RadiusNm": 120, "Side": "red" }]`. `Lat`/`Lon` on every map, or `X`/`Z` in metres. `"Gci": true` makes the entry a GCI/CRC (radar controller like the AWACS) instead of a Center. The nearest centre point whose radius you are inside wins. |
| `GciStyle` | `"auto"` | Wording of [intercept control](#intercept-control): `"nato"`, `"soviet"` (English, metres and kilometres) or `"auto"` = Soviet for red-side players in a MiG or Su without datalink. Warbirds always get the short form. |
| `OcsName` | `"Bossman"` | Callsign of the [tasking station](#tasking-station-ocs). It exists only when the mission has task zones (`TASK CAS Alpha` …); its frequency is `"OCS"` in `Frequencies`. |
| `WeaponZones` | `[]` | [Weapons status sectors](#weapons-status-sectors), e.g. `[{ "Name": "Batumi", "Status": "hold", "Lat": 41.6, "Lon": 41.6, "RadiusNm": 20, "Side": "blue" }]`; `Status` free, tight or hold, `X`/`Z` in metres instead of `Lat`/`Lon`, `RadiusNm` optional (default 20), `Side` blue, red or empty. |
| `Qra` | `[]` | Alert airfields for scrambles, e.g. `[{ "Field": "Kutaisi", "Side": "blue", "RangeNm": 80 }]`: players of that side parked at that field are scrambled when an enemy comes within `RangeNm` (optional, default 80). Module GCI / ground radar, see [Scramble](#scramble-quick-reaction-alert). |
| `Modulation` | `"AM"` | Modulation of all DCS Theatre Control transmissions. 30-88 and 156-174 MHz are always FM. |
| `Coalition` | `2` | SRS side (1 red, 2 blue) for stations without a side of their own. Airfields, AWACS, tankers and AI use their own side. |
| `SrsPath` | `"C:\\Program Files\\DCS-SimpleRadio-Standalone"` | SRS folder. If it is wrong, DCS Theatre Control uses the registry entry or the running SRS. |
| `SrsListen` | `true` | Hear all players' calls through SRS. With SRS connected, your own push-to-talk key is ignored. |
| `SrsAutoConnect` | `true` | Automatically connect an SRS client that isn't connected yet to the local SRS server. |
| `SrsStart` | `true` | Start the SRS server and client if they are not running. `false`: DCS Theatre Control starts neither, for a server whose SRS you start yourself. |
| `TelemetryPort` | `18500` | Local UDP port for your own aircraft's data. The export script sends to 18500, so leave this as it is. |

Own frequencies per airfield and controller are not in `config.jsonc` but in the separate file `frequencies.jsonc`; they apply as soon as you save it. See [Custom frequencies per airfield](#custom-frequencies-per-airfield).

**Voices and sound**

| Key | Default | Meaning |
|---|---|---|
| `Voices` | As installed: Tower `"en_US-ryan-medium\|en_US-ljspeech-medium"`, Ground `"en_US-bryce-medium"`, Approach `"en_US-ryan-medium@1.05"`, ATIS `"en_US-ryan-medium@0.94"`, Range `"en_US-ryan-medium@1.06"`, AWACS `"en_GB-alan-medium\|en_US-ljspeech-medium"`, Tanker `"en_US-bryce-medium"`, Crew `"en_US-ryan-medium"`. Carrier (added automatically) `"en_US-ryan-medium@0.97\|en_GB-alan-medium@1.02"` | Piper voice per controller, from the `models` folder. `@0.9` = lower pitch. If you give several voices separated by `\|`, each airfield or station is assigned one of them. More voices: huggingface.co/rhasspy/piper-voices. |
| `PilotVoice` | `"en_US-joe-medium"` | Speaks your wheel and F10 requests before the answer. `""` = off. |
| `ElevenLabsKey` | `""` | Your own ElevenLabs API key (permissions Text to Speech, Voices read, User read). Empty = Piper only. Removed from the diagnostics zip and the logs. |
| `ElevenVoices` | `{}` | Role → ElevenLabs voice ID, for example `{"Tower": "idA\|idB"}`. With `\|` each station keeps one. A missing role uses the Piper voice from `Voices`. |
| `RadioFx` | `true` | Radio sound on/off. |
| `RadioFxStyle` | `"realistic"` | Radio sound: `classic`, `realistic`, `strong`, `extreme`. |
| `RadioFxBand` | `[300, 2700]` | Band of the radio sound in Hz `[low cut, high cut]`, two filter stages each. Low cut 100–1000, high cut 1500–5000, otherwise the default applies. Wider = clearer, narrower = more radio. |
| `RadioFxRatio` | `6` | Compressor ratio of the radio sound (1 = off, higher = harder). Combat calls stay at 1:3. |
| `RadioText` | `true` | Radio calls also as DCS text on screen. `false` = speech only. |
| `HintText` | `true` | Notes from DCS Theatre Control (hints, errors, landing grade, deviations) as DCS text on screen. `false` = only in `atc-log.txt` and the debriefing. |
| `Volume` | `0.6` | Controller volume in SRS (0–1). |
| `ElevenLabsSpeed` | `1.1` | Default pace for ElevenLabs voices without their own `@speed` in `ElevenVoices`: 1 = normal, larger = faster (independent of `SpeechRate`). |
| `SpeechRate` | `0.85` | Speech pace: 1 = Piper standard, smaller = faster. |
| `ReplyPause` | `1.5` | Seconds between two calls on the same frequency. |

**Traffic, AWACS, tanker, carrier**

| Key | Default | Meaning |
|---|---|---|
| `AiChatter` | `true` | The mission's AI flights talk audibly with the airfield (request, answer, readback). |
| `AiFlightComms` | `"voll"` | AI flights in combat: `"voll"` (full: Fox, Splash, Tally …), `"taktisch"` (only fox, engaged, timeout, out, splash, trashed, bingo, defending, merged, down and Guard calls), `"aus"` (off). The values are German words; use them exactly as written. |
| `AiFlightRadiusNm` | `60` | AI combat chatter comes only from flights within this distance of a player of the same side. |
| `AiOwnWingmen` | `false` | Your own AI wingmen also talk. DCS already voices them. |
| `AiFollowAwacs` | `true` | Friendly AI fighters fly the group the AWACS commits them on. The AWACS evades threats. `false`: the AI flies its mission, the radio follows it. |
| `AwacsBullseye` | `true` | Picture and updates to everyone in bullseye format; `false` = everything in BRAA from you. |
| `AwacsBraaTypes` | `[]` | Aircraft types (start of the DCS type name, e.g. `["F-4E", "F-5E"]`, upper/lower case does not matter; `*` stands for any characters, `"F-14*"` or `"F-14A*"`; `!` in front excludes a type, `["F-14*", "!F-14B"]`) whose pilot gets the AWACS picture and replies in BRAA from him instead of bullseye. Situation updates to everyone stay bullseye. |
| `AwacsNewGroupNm` | `200` | AWACS calls new groups (and "picture clean") within this range, 40–200 NM. |
| `JtacKeypad` | `false` | `true` = the JTAC gives line 6 as a 1 km grid square with keypad (*"grid three seven tango, golf hotel, two six, two one, keypad seven"*) for every aircraft. The keypad splits the square into nine parts like a number pad: 7 8 9 in the north, 1 2 3 in the south. |
| `JtacMarkOffsetM` | `100` | Smoke and WP marks land this many metres beside the target and the JTAC gives direction and distance from the smoke to the target. `0` = smoke on the target. |
| `TankerVectors` | `false` | `true` = the tanker itself gives join vectors (heading, distance, altitude) until you call "visual". `false` = only the first bearing, vectors from AWACS or on "request vector". |
| `CarrierOps` | `"flex"` | Carrier recovery: `"flex"` = the ship turns into the wind on demand, land at any time; `"cyclic"` = fixed recovery windows (see [Recovery windows](#recovery-windows-cyclic-ops)). Also in the settings window. |
| `CarrierWindowStart` | `30` | Cyclic: windows start at this minute of mission time, counted in `CarrierCycle` steps from midnight. |
| `CarrierWindowLength` | `25` | Cyclic: window length in minutes. |
| `CarrierCycle` | `60` | Cyclic: minutes from window to window, e.g. `90`. |
| `CarrierWod` | `{ }` | Wind over deck in kt per aircraft type prefix the ship steers for, e.g. `{ "F-14": 30 }`; otherwise 27 kt (10–40). |
| `OnSpeedAoa` | `{ }` | LSO: on-speed angle of attack in degrees per aircraft type prefix, used for "you're fast/slow". Adds to the built-in values (FA-18 8.1, F-14 10.4, T-45 8.5, A-4E 8.75, AV8B 10.0) or replaces one. Other types get no speed calls. Derive values from the log line `[LSO] AoA im Mittel`. |

**Airfield behaviour and logging**

| Key | Default | Meaning |
|---|---|---|
| `Atis` | `true` | Continuous ATIS for airfields with a player within 40 NM. |
| `MapPort` | `18600` | Port of the [situation map in the browser](#situation-map-in-the-browser), 0 = off. Applies after a restart. |
| `MapLan` | `false` | `true` = the map can also be opened from other devices in the network (tablet). Applies after a restart. |
| `StationPositions` | `true` | Controllers transmit with their position (airfield, AWACS, tanker, JTAC, AI flights). If the SRS server has line of sight or distance limit on, they can't be heard behind terrain or too far away. See [Setting up SRS](#setting-up-srs). |
| `AssignParkingSpot` | `true` | `false` = after landing Ground names only the ramp from `charts.jsonc` (*"taxi to Ramp West via …"*) and no parking spot; park where you like on it. Airfields without a named ramp still get a parking spot. |
| `IffCheck` | `false` | Controllers check your transponder from SRS: code and *"squawk … and ident"* at radar contact, *"reset transponder"*, squawk 7600, AWACS *"parrot sour"* without Mode 4. See [Transponder (IFF)](#transponder-iff). Squawk 7700 is noticed even when it's off. |
| `RandomNotams` | `false` | At most one random NOTAM per airfield and day: ILS out of service, parallel runway closed, bird activity. See [NOTAMs](#notams). |
| `Notams` | `{}` | Your own NOTAMs per airfield, for example `{ "Kutaisi": ["ILS 25 unserviceable", "runway 07 closed"] }`. See [NOTAMs](#notams). |
| `AirspaceTerms` | `"auto"` | Airspace wording: `"auto"` = FAA terms ("Delta airspace", the controller calls the exit) on Nevada and the Marianas, ICAO "control zone" elsewhere; `"faa"`; `"icao"`. Per airfield: `"airspace"` in `charts.jsonc`. |
| `AirspaceWatch` | `true` | Watch control zones: entering without contact gets a call, and deviations such as a take-off without clearance are announced ("possible pilot deviation") and recorded for the debriefing. `false` = only safety warnings. |
| `RunwayLights` | `"silent"` | Runway lighting at dusk, at night or in poor visibility, through DCS's own ATC menu: `"silent"` (DCS controller stays muted), `"dcs"` (DCS controller audible for 15 s), `"off"`. |
| `FinalInterceptNm` | `0` | Approach lines you up on the final at least this many NM before the threshold (visual and overhead: before the initial point) and hands you to Tower there, for a longer final in larger aircraft such as the C-130. `0` = default (gate at about 8-10 NM, visual 4 NM before initial), at most 30. Where terrain does not allow it, Approach stays as far out as it can. |
| `AltimeterUnit` | `"auto"` | Altimeter setting in calls. `"auto"`: western types get "altimeter two niner niner two" (inHg), others "QNH one zero one three" (hPa); ATIS gives both. Or `"hpa"`, `"inhg"`. |
| `WarbirdCenter` | `false` | WWII maps: `true` adds an en-route controller "<sector> Control" next to Fighter Control (see "Warbirds / WWII"). |
| `Warbirds` | `"auto"` | Warbirds / WWII mode per pilot (see "Warbirds / WWII"): `"auto"` (WWII map or warbird type), `"on"`, `"off"`. |
| `DebugLog` | `true` | Write `atc-debug.txt`. |
| `AsrServer` | `true` | Speech recognition stays loaded in a background process while DCS Theatre Control runs (on the graphics card about 1 GB of video memory) and answers in well under a second, with no stutter from reloading the model for every call. Until it is ready, and if it fails, the call is recognised by the old per-call start. `false` = always the old per-call start. |
| `AsrApiUrl` | `""` | Speech recognition over an OpenAI-compatible service instead of the local whisper, e.g. `"https://api.openai.com/v1/audio/transcriptions"` or a whisper server on another PC with a graphics card. `""` = local. If the service fails, that call is recognised locally; after three failures in a row the rest of the session runs locally. Everything said on the monitored frequencies goes to that service. |
| `AsrApiKey` | `""` | Key for `AsrApiUrl` (sent as `Bearer`). Empty for a server without a key. |
| `AsrApiModel` | `"whisper-1"` | Model name at `AsrApiUrl`, e.g. `"whisper-1"` or `"gpt-4o-mini-transcribe"`. |
| `UpdateCheck` | `true` | Ask GitHub once at start for a newer release (notice only, the download starts from the settings window). `false` for a dedicated server or a PC without internet. |
| `KneeboardPages` | `true` | Kneeboard pages into `Saved Games\DCS\Kneeboard` at mission start (every map, interface language), see [Kneeboard pages](#kneeboard-pages). |
| `F10Drawings` | `true` | Draw control zones, reporting points and named routes on the F10 map at mission start, see [Drawings on the F10 map](#drawings-on-the-f10-map). |

**Per-mission options.** Ground crew (fuel/ammo trucks, fire service) is a mission option, not part of `config.jsonc`:

- **In the game:** F10 → DCS Theatre Control → Settings.
- **Default for all missions:** `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua` (`crew = false`).
- **Different values for one mission:** in the Mission Editor, add a trigger "Mission Start" → DO SCRIPT: `DCSTC_OPTIONS = { crew = true }`.

### Situation map in the browser

Open `http://localhost:18600/` in a browser on the PC running DCS Theatre Control, for example on a second monitor. The map shows the airfields and traffic within 150 NM of your aircraft (blue: your side, red: the other side, grey: unknown), with altitude and speed. Next to it are the airfield you are working with its controller phase, runway, ATIS letter and frequencies, the last call to you, and the last 15 radio calls. The buttons switch the range between 10 and 100 NM. On a dedicated server the map follows the first player.

- **Tablet or another PC:** set `"MapLan": true` and restart DCS Theatre Control. Windows asks once whether to allow the network access. Then open `http://<name or IP of the PC>:18600/`.
- **Other port or off:** `"MapPort"` in `config.jsonc` (0 = off). If the port is in use, the DCS Theatre Control window says so and there is no map.
- The page only reads. Nothing on it can change anything in DCS Theatre Control or the mission. In VR, use the kneeboard pages.
- **Chart editor:** `http://localhost:18600/chart` writes reporting points and routes for `charts.jsonc`, see [Chart editor](#chart-editor).
- **Radio wheel:** `http://localhost:18600/wheel` shows the open radio wheel as a picture, for an OpenKneeboard tab in VR or a tablet (see [Radio wheel as text in the game (VR)](#radio-wheel-as-text-in-the-game-vr)).

### Log files

All logs are in `%LOCALAPPDATA%\Programs\DCS Theatre Control`:

| File | Content |
|---|---|
| `atc-log.txt` | Everything the DCS Theatre Control window shows, with timestamps: radio calls, recognised speech, warnings, ignored config entries. |
| `atc-debug.txt` | Detailed log for bug reports: speech recognition, airfield choice, flight phases, aircraft data every 10 s. Written only when `DebugLog` is on. At 20 MB it is moved to `atc-debug.old.txt`, so it uses at most 2 × 20 MB. |
| `crash-log.txt` | Error details if DCS Theatre Control crashes. DCS Theatre Control then restarts itself, unless it crashed within its first minute. |

For an installation issue, choose **Advanced → Diagnostics → Create installation report …**. It checks whether Whisper, its model, Piper and the bundled FFmpeg are present. The text file also records the DCS Theatre Control version, Windows version and time.

If the radio stays silent, choose **Advanced → Diagnostics → Start radio self-test**. Say “Radio check” into the selected microphone during the four-second recording. The results show the peak input level and the words that local Whisper recognized. Piper and FFmpeg encode the test reply as an MP3 without playing it. The last step checks for SRS ExternalAudio and an open local TCP port. You can run the test before starting a mission. It sends no radio traffic or audio to a remote speech service.

To repeat the test with a file, use a WAV recording of “Radio check” (16 kHz, mono PCM16, up to 30 seconds). From the DCS Theatre Control folder, run `.\DcsTheatreControl.exe --radio-selftest "C:\path\radio-check.wav"` to see the results in the terminal.

If the settings window cannot open, start PowerShell in the DCS Theatre Control application folder. `.\DcsTheatreControl.exe --installation-report` prints the same report even if `config.jsonc` is invalid.

For a problem during a flight, include the time, the airfield, a short description and relevant excerpts from `atc-log.txt` and `atc-debug.txt`. For a problem with vectors or the way to the runway also add `airfields.txt` from the DCS Theatre Control folder, the files `DcsTheatreControl-Terrain-*.txt` from `%TEMP%` and your `charts.jsonc`: with them the flight from your log can be played again through the current version (`DcsTheatreControl.exe --replay atc-debug.txt`, the files next to the log; it lists the controller calls of the log next to the ones the current version makes).

Easier: under Advanced, Diagnostics, **Create diagnostics zip …** puts everything into one zip file on the desktop and shows it in Explorer: `atc-log.txt`, `atc-debug.txt`, `config.jsonc`, `frequencies.jsonc`, `flightplans.jsonc`, `modules.txt`, every `charts*.jsonc` (also from `charts\`), the map folders (`maps\`) and `info.txt` with the version, Windows and the time. The API keys (`AsrApiKey`, `ElevenLabsKey`) are removed from the copy; the file on disk stays unchanged. The logs contain callsigns and what was said on the radio, so check the zip before you pass it on. If a log is larger than 20 MB, only its end is included. The debug log no longer contains the API key either; older logs are cleaned at the next start. If you posted an `atc-debug.txt` while a key was set, replace that key.

Quickest: **Report a problem …** (same place) creates that zip, shows it in Explorer and opens the bug report form on GitHub with version, map, aircraft and the time of your last log mark already filled in. You only drag the zip into the form and describe what happened. Without a GitHub account, send the same zip in the forum or on Discord.

Mark the moment: when something goes wrong in flight, choose radio wheel or F10 **General → Debriefing / Log → Mark log**. DCS Theatre Control writes a `[MARK]` line with the time, your position, altitude, the controller phase and the last three radio calls into `atc-log.txt` and shows you the time. The marks of the run are also listed in `info.txt` inside the zip.

`atc-log.txt` also starts each run with the date and version, and at mission start it names the map, the mission, whether Easy Communication is on, and the AWACS, tankers and JTACs with their frequencies. If one of them sits on an airfield frequency, a line says so, for example *"Frequency clash: Tanker Texaco 251.0 = Krasnodar-Center UHF"*.

### Troubleshooting

**No answer at all**
- **Is the DCS Theatre Control window open?** It starts with the mission. If it didn't, use Start menu → Start DCS Theatre Control. The message "DCS Theatre Control is already running in another window" means a copy is already running.
- **Is your SRS client connected** to the SRS server on the PC running DCS Theatre Control, and is your radio set to the controller's frequency in AM? The radio wheel shows a station in red with ✗ when none of your radios is tuned to it.
- **Was your call understood?** Check `atc-log.txt` to see what was recognised.
  - Say the station, then your callsign, then the request.
  - Wait a moment after pressing PTT before you speak.
  - If you get "say again", repeat your call or use the radio wheel.
- **Text in the game but no voice?** If the DCS Theatre Control window shows "(SRS server not reachable)", the SRS server isn't running locally or is on another port. Your SRS client must be connected to the SRS server on the PC running DCS Theatre Control (`127.0.0.1`), not to another server; otherwise no voice goes either way. Both cases also show once as text in the game.
- **Antivirus or firewall:** these can block Piper and other parts of DCS Theatre Control, or SRS voice over UDP, while SRS still shows connected. If there is still no voice, add exceptions for the DCS Theatre Control folder and `C:\Program Files\DCS-SimpleRadio-Standalone`, in the firewall too.
- **"Spectators audio disabled" in the SRS server:** the server then drops everything a spectator transmits, and in single player your SRS client is often a spectator (coalition 0) even in the aircraft. Nobody hears you then, DCS Theatre Control included. Switch the setting off; the DCS Theatre Control window says so when it sees this.
- **VoiceAttack, VAICOM, WhisperAttack:** DCS Theatre Control doesn't need them, only SRS and your SRS push-to-talk. If you can't transmit, turn them off and test with SRS alone.
- **No F10 → DCS Theatre Control menu and the wrong callsign?** DCS Theatre Control has no mission data, which means `MissionScripting.lua` isn't patched. See "After a DCS update" below.

**Wrong frequency**
- **Airfield request on a station frequency.** If you ask for taxi or landing on the AWACS, tanker, range or carrier frequency, you get a text hint instead of an answer. Example: "You are transmitting on AWACS 251.5. Kutaisi Ground: 263.0 / 134.0".
- **Another airfield's frequency.** A call on a different airfield's frequency goes to that airfield.
- **Talking to an airfield you are not near.** Use Radio wheel → General → Select airfield.
- **Frequency clash in your config.** If a station frequency in `config.jsonc` is the same as an airfield frequency, the DCS Theatre Control window shows a warning at start ("⚠ config.jsonc: … change the frequency"). Change the frequency, otherwise calls go to the airfield.
- **Own airfield frequencies don't work.** Check `atc-log.txt` for `frequencies.jsonc` lines (ignored entries, invalid JSON, a frequency used at two airfields).

**Easy Communication**
- DCS Theatre Control's radio doesn't depend on DCS's Easy Communication option.
- The option matters for the DCS radio menu that DCS Theatre Control presses for you (runway lighting, tanker basket or boom). With Easy Communication off, DCS sends a menu call only if you open the menu with your radio's own menu key; the general communication-menu key opens it on the intercom, and nothing goes out.
- So with Easy Communication off DCS Theatre Control doesn't press anything (the log says why, and at the tanker a text in the game tells you). Request the lights and send *Intent to refuel* / *Ready pre-contact* yourself with your radio's menu key (or VAICOM). The DCS Theatre Control controllers talk you through it as usual.
- If the lights never come on, check that `CommsKey` matches your DCS communication-menu key.

**SRS not found**
- **SRS doesn't start, or the window says "SRS-Server/SRS-Client not found in …":** set the SRS folder in the settings window. It must contain `ExternalAudio\DCS-SR-ExternalAudio.exe`. Any drive or folder works.
- **SRS client stays disconnected:** enter `127.0.0.1` and the server port (normally 5002) in the client and press Connect.

**Windows SmartScreen blocks the setup**
- Click **More info**, then **Run anyway**. The setup is not code-signed.

**After a DCS update**
- **Why it breaks.** DCS updates reset `Scripts\MissionScripting.lua`.
- **Automatic fix.** DCS Theatre Control checks the file while running and asks once for admin rights to fix it ("A DCS update removed the DCS Theatre Control line from MissionScripting.lua -> admin prompt (UAC). Restart the mission afterwards.").
- **DCS Retribution / DCS Liberation.** While their app is open, they replace `MissionScripting.lua` with their own copy (`resources\scripts\MissionScripting.lua` in their folder) and put the original back when you close them. DCS Theatre Control adds its line to that copy too, also when Retribution or Liberation runs as administrator. The first time, it still asks for the admin prompt once (that also repairs their copy if DCS Theatre Control may not write there); restart the mission afterwards. Leave Retribution or Liberation open while you do this. After that, no more prompts, until you install a new Retribution version.
- **Manual fix.** Use Start menu → DCS Theatre Control → **Repair after DCS update**. The window shows which files were patched.
- **Edit the file yourself.** Open `<DCS folder>\Scripts\MissionScripting.lua` as administrator (dedicated server: the server's install folder). Add this line directly above `local function sanitizeModule`:
  ```lua
  pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)
  ```
  The mission script must be in `Saved Games\<DCS folder>\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua` (dedicated server: the server's Saved Games folder, setup option "Dedicated server").
- **Then restart the mission.**

**Radio wheel doesn't open**
- It opens only while DCS is the active window.
- In VR, use the in-game text wheel (`WheelInGame`).
- Check or change the key with **Set keys**.

**Answers are slow**
- Speech recognition runs on the CPU and needs a few seconds per call. The radio wheel is instant.
- The speech model is loaded when DCS Theatre Control starts, not on your first call.
- Several calls at once are recognised one after the other, not all together. `atc-debug.txt` shows the waiting time per call (`WHISPER … ms (davon … ms gewartet)`).
- On a server without a graphics card, `AsrApiUrl` sends the recognition to a service or to a whisper server on another PC (see the settings table).
