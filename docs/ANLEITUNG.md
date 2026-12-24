# DCS Theatre Control Handbuch

*Früher DCS-ATC.*

DCS Theatre Control ist ein Sprachfunk-Dienst für DCS World. Über SRS übernimmt es Ground, Tower, Approach/Departure, ATIS, AWACS, Tanker, Range, Träger und Crew Chief an jedem Flugplatz der Karte. Du sprichst auf Englisch über SRS, nutzt das Funkrad, das F10-Menü oder den Multiplayer-Chat, und DCS Theatre Control antwortet mit Stimmen über SRS und mit Text im Spiel. Spracherkennung und Stimmen laufen offline auf deinem PC.

DCS Theatre Control spawnt keine Flugzeuge. Es übernimmt nur den Funk für Einheiten, die schon in deiner Mission sind, auch für solche, die die Mission später spawnt.

Funk ist Englisch: Alle Funksprüche, die du sagst oder hörst, stehen in diesem Handbuch auf Englisch. Die Erklärungen sind deutsch, Funkrad- und Menüeinträge stehen so da, wie sie in der deutschen Oberfläche heißen.

*English version: [MANUAL.md](MANUAL.md).*

## Inhalt

1. [Erste Schritte](#erste-schritte)
   - [Was du brauchst](#was-du-brauchst) · [Installation](#installation) · [SRS einrichten](#srs-einrichten) · [Tasten im Überblick](#tasten-im-überblick) · [Dein erster Flug](#dein-erster-flug-kaltstart-in-kutaisi)
2. [Wege zu funken](#wege-zu-funken)
   - [Sprechen über SRS](#sprechen-über-srs) · [Grundlegende Phrasen](#grundlegende-phrasen) · [Funkrad](#funkrad) · [Funkrad in VR](#funkrad-als-text-im-spiel-vr) · [F10-Menü](#f10-menü) · [Chat](#tippen-im-chat-multiplayer) · [Text im Spiel](#text-im-spiel) · [Stimmen](#stimmen-funkklang-und-sprechtempo) · [Höhenmesser-Einheit](#höhenmesser-einstellung-hpa-oder-inhg) · [Bahnbefeuerung](#bahnbefeuerung)
3. [Flugplatz-ATC](#flugplatz-atc)
   - [Plätze, Rufnamen und Frequenzen](#plätze-rufnamen-und-frequenzen) · [ATIS](#atis) · [Bahnwahl](#bahnwahl) · [NOTAMs](#notams) · [Wetter: VFR und IFR](#wetter-vfr-und-ifr) · [Ground](#ground) · [Tower: Abflug](#tower-abflug) · [Tower: Ankunft](#tower-ankunft) · [Approach](#approach) · [Center](#center) · [Luftraum](#luftraum) · [Transponder (IFF)](#transponder-iff) · [Notfälle](#notfälle) · [Landebewertung und Debriefing](#landebewertung-und-debriefing) · [Prüfflug](#prüfflug) · [Meldepflicht](#meldepflicht) · [Phrasentabelle](#phrasentabelle)
4. [Carrier-Betrieb](#carrier-betrieb)
5. [AWACS, Tanker und Range](#awacs-tanker-und-range)
   - [AWACS](#awacs) · [Tanker](#tanker) · [Range](#range) · [JTAC und FAC(A)](#jtac-und-faca) · [KI-Flüge im Funk](#ki-flüge-im-funk) · [Deine KI-Rottenflieger befehlen](#deine-ki-rottenflieger-befehlen) · [CSAR (Hubschrauber)](#csar-hubschrauber) · [Bodenpersonal und Crew Chief](#bodenpersonal-und-crew-chief)
6. [Multiplayer, Dedicated Server, eigene Frequenzen und andere Karten](#multiplayer-dedicated-server-eigene-frequenzen-und-andere-karten)
   - [So funktioniert Multiplayer](#so-funktioniert-multiplayer) · [Dedicated Server einrichten](#dedicated-server-einrichten) · [Eigene Frequenzen je Platz](#eigene-frequenzen-je-platz) · [Eigene Platzverfahren](#eigene-platzverfahren-chartsjsonc) · [Kneeboard-Seiten](#kneeboard-seiten) · [Zeichnungen auf der F10-Karte](#zeichnungen-auf-der-f10-karte) · [Andere Karten als Kaukasus](#andere-karten-als-kaukasus) · [Für Missionsbauer](#für-missionsbauer)
7. [Anhang: Einstellungen, Logs und Fehlersuche](#anhang-einstellungen-logs-und-fehlersuche)
   - [Das Einstellungsfenster](#das-einstellungsfenster) · [config.jsonc-Referenz](#configjsonc-referenz) · [Lagebild im Browser](#lagebild-im-browser) · [Logdateien](#logdateien) · [Fehlersuche](#fehlersuche)

Die Beispiele verwenden das Rufzeichen Enfield 1-1 und schreiben viele Zahlen als Ziffern. Im Funk sprechen die Lotsen sie Ziffer für Ziffer (zum Beispiel „two five one decimal five“).

## Erste Schritte

### Was du brauchst

- Windows 10 oder 11, 64 Bit.
- DCS World. Alle Karten funktionieren, Kaukasus ist am besten getestet.
- **SRS (DCS-SimpleRadio-Standalone).** Standardordner ist `C:\Program Files\DCS-SimpleRadio-Standalone`. Liegt deins woanders, siehe [SRS einrichten](#srs-einrichten).
- Ein Mikrofon. Alle Funksprüche sind Englisch.
- Etwa 1,2 GB Speicherplatz. Die Spracherkennung läuft auf der CPU und braucht ein paar Sekunden pro Spruch.

### Installation

1. **DCS schließen** und `DCS-Theatre-Control-Setup.exe` starten.
   - **Windows SmartScreen** meldet eventuell „Der Computer wurde durch Windows geschützt“, weil das Setup neu und nicht signiert ist. Auf **Weitere Informationen** und dann **Trotzdem ausführen** klicken.
2. **Sprache wählen** (Deutsch oder Englisch). Sie gilt für das Programmfenster, das Einstellungsfenster und das F10-Menü im Spiel. Der Funk ist immer Englisch. Später ändern: Setup erneut ausführen und die andere Sprache wählen, oder im Einstellungsfenster.
3. **Admin-Abfrage für `MissionScripting.lua`.** Setup braucht Adminrechte nur für diese eine Windows-Abfrage (UAC). Damit fügt es eine Zeile in `<DCS-Ordner>\Scripts\MissionScripting.lua` ein. Diese Zeile lädt nur das DCS-Theatre-Control-Missionsskript. Missionen selbst bleiben gesperrt und haben weiter keinen Dateizugriff. Eine Sicherung liegt daneben als `MissionScripting.lua.vor-dcsatc`. Lehnst du ab, bekommt DCS Theatre Control keine Missionsdaten: kein F10-Menü, kein Rufzeichen aus dem Slot, kein KI-Verkehr. Nachholen mit **Startmenü → DCS Theatre Control → Nach DCS-Update reparieren**.
4. **Tasten festlegen.** Auf der letzten Setup-Seite ist das Kästchen „Tasten festlegen (Funkrad, Push-to-Talk – Tastatur oder HOTAS)“ angehakt. Ein kleines Fenster fragt dann nacheinander zwei Tasten ab:
   - **Funkrad öffnen/schließen.** Taste oder HOTAS-Knopf drücken.
   - **Push-to-Talk.** Nur nötig, wenn du nicht über SRS sprichst. Taste oder HOTAS-Knopf drücken.

   **Esc** behält jeweils den bisherigen Wert. Die neuen Tasten gelten ab dem nächsten Start von DCS Theatre Control. Jederzeit wiederholbar über **Startmenü → DCS Theatre Control → Tasten festlegen** oder das Einstellungsfenster.
5. **Einstellungen.** Ein zweites Häkchen, „Einstellungen öffnen (neue Optionen ansehen)“, öffnet am Ende das Einstellungsfenster, damit du nach einem Update neue Optionen siehst. Brauchst du es nicht, nimm das Häkchen weg.
6. **Fertig.** Ab jetzt startet DCS Theatre Control mit jeder Mission von selbst und erscheint als kleines Konsolenfenster in der Taskleiste. Es schließt sich, wenn du die Mission verlässt oder DCS beendest. Lass das Fenster beim Fliegen offen.

Setup installiert nach `%LOCALAPPDATA%\Programs\DCS Theatre Control` (eine von DCS-ATC aktualisierte Installation bleibt in `%LOCALAPPDATA%\Programs\DCS-ATC`) und legt diese Startmenü-Einträge an:

| Startmenü-Eintrag | Funktion |
|---|---|
| DCS Theatre Control starten | Startet die App von Hand. Normalerweise nicht nötig. |
| Tasten festlegen (Funkrad, Push-to-Talk) | Öffnet die Tastenabfrage aus Schritt 4. |
| Einstellungen (Rufzeichen, Lautstärke, Funk) | Öffnet das Einstellungsfenster. |
| Bodenpersonal (Standard) | Öffnet `DcsTheatreControlOptions.lua` im Editor. |
| Nach DCS-Update reparieren | Passt `MissionScripting.lua` und `autoexec.lua` erneut an (Admin-Abfrage). |
| Liesmich | Öffnet die kurze Liesmich-Datei. |
| DCS Theatre Control deinstallieren | Entfernt DCS Theatre Control, auch die Zeilen, die es in `MissionScripting.lua`, `autoexec.lua` und `Export.lua` eingefügt hat. |

Optional: Auf der Seite mit den Zusatzaufgaben legt das Kästchen „Desktop-Symbol für die Einstellungen“ eine Verknüpfung zum Einstellungsfenster auf den Desktop (standardmäßig nicht angehakt).

#### Module wählen

Setup fragt, welche Teile von DCS Theatre Control du willst. **Vollständig** hakt alles an, **Nur Flugsicherung** lässt Ground, Tower, Approach, ATIS und Center übrig, bei **Benutzerdefiniert** nimmst du raus, was du nicht brauchst:

| Modul | Umfang |
|---|---|
| Flugsicherung | Ground, Tower, Approach/Departure, ATIS, Luftraumüberwachung, Notfallmenü |
| Center | Streckenlotse nach dem Abflug: Flight Following, Direktrouten, Übergabe ans Ziel |
| Schießplatz | Range-Controller |
| AWACS | Lagebild, Bogey Dope, Luftkampf, Führung der KI-Jäger |
| Tanker | Rejoin, Pre-Contact, Hilfe beim Tanken |
| Flugzeugträger | Marshal, Tower und LSO |
| KI-Funk | KI-Verkehr spricht mit den Lotsen, Sprüche der KI-Flüge (Fox, Splash, Bingo) |
| JTAC / FAC(A) | Lage, 9-Liner, Markierung, Laser, Wirkungsmeldung |
| Bodenpersonal | Crew Chief, Tank- und Munitionswagen, Feuerwehr |
| GCI / Bodenradar | Die Bodenradarstationen der Mission (Übergabe, Abdeckungsmeldungen, eigene Stimmen, Kneeboard-Seite GCI), das GCI, das ohne AWACS antwortet, GCI-Sektoren aus der Config, die Ansagen zu Luftabwehrzonen (SAM-Zonen-Warnungen, Waffenstatus-Sektoren, der Abbruch der Abfangführung vor einer SAM-Zone, auch wenn ein AWACS sie sprechen würde) und Fighter Control auf den WWII-Karten. Ein AWACS in der Luft gehört zu „AWACS“ |
| CSAR | Abgeschossene Piloten, „will pick up“, Rauch und Leuchtkugel |
| Aufträge (OCS) | Die Auftragsstation „Bossman“ für Missionen mit Auftragszonen: Briefing, Führung ins Gebiet, Statusmeldungen |
| Prüfflug / Fluglehrer | Der Prüfflug mit dem Fluglehrer im Bordfunk |
| Wingman-Sprachbefehle | „Two, go trail“, „Flight, engage“ und die Funkrad-Seite Flight / Wingman |
| Missionsskripte | `DCSTC.say` und `DCSTC_CONFIG` einer Mission; abgewählt ignoriert die App sie und schreibt je Mal eine Logzeile |

Ein abgewähltes Modul schweigt, DCS Theatre Control hört seine Frequenz nicht ab, und es fehlt im Funkrad und im F10-Menü. Das passt, wenn im Mehrspieler ein echter Spieler AWACS oder Tower macht, oder wenn du nur Tanker und AWACS willst. Installiert werden immer alle Dateien. Radio Check, Say again und das Debriefing bleiben immer da.

Ändern kannst du die Module später im [Einstellungsfenster](#das-einstellungsfenster). Die App übernimmt das sofort, das F10-Menü ab der nächsten Mission. Ein Update behält deine Auswahl. Für eine stille Installation z. B. `DCS-Theatre-Control-Setup.exe /SILENT /COMPONENTS="atc,awacs"`. Ganz ausschalten ohne Deinstallieren: Haken **DCS Theatre Control aktiv** im Einstellungsfenster entfernen.

#### Was Setup an DCS ändert

- `Saved Games\DCS\Scripts\Hooks\DcsTheatreControlHook.lua` startet DCS Theatre Control mit jeder Mission und reicht Funkrad-Anfragen anderer Spieler an den Host weiter.
- `Saved Games\DCS\Scripts\DcsTheatreControl\` enthält das Missionsskript, die Standardoptionen (`DcsTheatreControlOptions.lua`), die Sprachdatei und die Modulliste (`DcsTheatreControlModules.txt`).
- `Saved Games\DCS\Scripts\DcsTheatreControlExport.lua` plus eine Zeile am Ende von `Export.lua` schickt die Daten deines eigenen Flugzeugs an DCS Theatre Control. Andere Export-Skripte wie SRS oder Tacview bleiben unberührt.
- Eine Zeile in `<DCS-Ordner>\Scripts\MissionScripting.lua` (siehe Schritt 3) und eine am Ende von `<DCS-Ordner>\Scripts\autoexec.lua` (Rottenflieger-Befehle per Sprache).

Ist dein Saved-Games-Ordner verschoben, etwa auf ein anderes Laufwerk, findet Setup ihn trotzdem. Findet Setup `Saved Games\DCS` gar nicht, fragt es nach deinem DCS-Ordner in Saved Games, also dem Ordner mit `Config` und `Scripts`. Gibt es nur `Saved Games\DCS.openbeta`, nimmt Setup diesen. Gibt es beide, nehmen Setup und DCS Theatre Control den, in den DCS zuletzt sein Log geschrieben hat (`Logs\dcs.log`).

#### Installation auf einem Dedicated Server

DCS Theatre Control läuft auch auf einem PC mit DCS Dedicated Server (`DCS_server.exe`), an dem niemand sitzt. Im Setup die Aufgabe **„Dedicated Server“** ankreuzen. Auf einem PC nur mit Dedicated Server wählt Setup sie selbst. Alle Schritte stehen unter [Dedicated Server einrichten](#dedicated-server-einrichten).

### SRS einrichten

**SRS muss auf dem PC installiert sein, auf dem DCS Theatre Control läuft, und dessen SRS-Server muss auf diesem PC laufen.** DCS Theatre Control hört alle Spieler über diesen lokalen SRS-Server und sendet seine Lotsen darüber.

- **SRS-Ordner finden.** DCS Theatre Control nimmt `SrsPath` aus `config.jsonc`, Standard `C:\Program Files\DCS-SimpleRadio-Standalone`. Ist das kein gültiger SRS-Ordner, versucht DCS Theatre Control der Reihe nach:
  1. die SRS-Installation aus der Registry,
  2. den Ordner eines laufenden SRS-Clients oder -Servers.

  Selbst wählen: **Einstellungen → SRS-Ordner → „…“**. Ein gültiger SRS-Ordner enthält `ExternalAudio\DCS-SR-ExternalAudio.exe`. Du kannst auch den Unterordner `Client` oder `Server` oder eine der SRS-`.exe` angeben und den Pfad mit Anführungszeichen einfügen. DCS Theatre Control erkennt den Aufbau ab SRS 2.2 (Unterordner `Client\`, `Server\`, `ExternalAudio\`) und den älteren mit allem in einem Ordner.
- **Server und Client starten.** Startet DCS Theatre Control als Host, startet es den SRS-Server und dann den SRS-Client, sofern sie nicht schon laufen. Fehlt einer davon im SRS-Ordner, meldet die Konsole: `SRS-Server nicht gefunden in "…" – SrsPath in config.jsonc bzw. Einstellungen prüfen.`
- **Automatisch verbinden.** Ist der SRS-Client noch nicht verbunden, lässt DCS Theatre Control ihn mit dem lokalen Server verbinden (`127.0.0.1`, Port aus der `server.cfg` des Servers, normalerweise 5002). Dazu nutzt es denselben Auto-Connect-Weg wie der SRS-DCS-Hook, bis zu drei Versuche. Einen schon verbundenen Client fasst es nie an, auch wenn er mit einem anderen Server verbunden ist.
  - Erfolg: `SRS-Client mit 127.0.0.1:5002 verbunden.`
  - Fehlschlag: `SRS-Client hat sich nicht verbunden – im Client 127.0.0.1:5002 eintragen und Connect drücken.`
  - Abschalten mit `"SrsAutoConnect": false`.
- **Eigener SRS-Server.** Startest du den SRS-Server selbst (Dedicated Server mit eigenem SRS), setze `"SrsStart": false` in `config.jsonc`. DCS Theatre Control startet dann weder SRS-Server noch SRS-Client und nutzt den laufenden Server. Dieselbe Option gibt es auch als Haken auf der Seite SRS der Einstellungen.
- **Multiplayer.** Alle verbinden ihren SRS-Client mit dem SRS-Server auf dem PC des Hosts, also dem PC mit DCS Theatre Control.
- **Frequenzen rasten.** Alle Frequenzen sind AM.
  - **Flugplätze** nutzen ihre eigene DCS-Frequenz, die auf der F10-Karte. Ground, Tower und Approach teilen sie sich, UHF oder VHF geht beides. Beispiele Kaukasus: Kutaisi 263.0 / 134.0, Senaki 261.0 / 132.0, Batumi 260.0 / 131.0.
  - **Andere Stationen** haben Standardwerte: ATIS 263.5, AWACS 251.5, Tanker 255.5, Range 267.5, Carrier 127.5, JTAC 133.5, OCS 258.5. Hat ein AWACS, Tanker, Träger, JTAC oder FAC(A) in der Mission eine eigene Frequenz, gilt diese. Mit `"AwacsMissionFreq": false` in der config.jsonc bleibt das AWACS von DCS Theatre Control auf seiner `"AWACS"`-Frequenz, egal was die Mission sagt. Das DCS-eigene AWACS behält die Missionsfrequenz, seine eingebauten Rufe mischen sich dann nicht mit DCS Theatre Control, und die AWACS-Wegpunktaktion (Datenlink) kann in der Mission bleiben. `"TankerMissionFreq": false` macht dasselbe für den Tanker: der Tanker von DCS Theatre Control bleibt auf seiner `"Tanker"`-Frequenz, DCS Theatre Control stellt beim Missionsstart auch den Tanker der Mission auf diese Frequenz, weil der DCS-Tanker „Intent to refuel“ nur auf seiner eigenen Frequenz hört und der Korb von ihm kommt. Den Funk (Communication) der Tankergruppe in der Mission eingeschaltet lassen, sonst kann sie den Korb nicht ausfahren.
  - **Das Funkrad** zeigt in der obersten Ebene die Frequenz jeder Station. Rot mit ✗ heißt: keines deiner SRS-Funkgeräte ist darauf gerastet.
- **Du hörst nur, worauf du gerastet bist.** Lotsen senden auf ihrer Frequenz. Ein Lotsenspruch erscheint zusätzlich als Text für deine Gruppe, aber nur, wenn eines deiner Funkgeräte auf dieser Frequenz steht. Kennt SRS deine Funkgeräte nicht, siehst du allen Text.
- **Reichweite und Sichtlinie.** Lotsen senden mit ihrem Standort: der Platz (Antenne 30 m darüber), die Einheit von AWACS, Tanker oder JTAC, KI-Flüge aus ihrem Flugzeug. Hat der SRS-Server *Sichtlinie* (line of sight) oder *Reichweite* (distance limit) an, hörst du einen Tower hinter dem Berg oder eine zu weit entfernte Station nicht. Sind beide aus, ändert sich nichts. Das Center hat keinen Standort (es steht für ein Netz aus Antennen), die Trägerstationen auch nicht. SRS prüft die Sichtlinie etwa zweimal pro Sekunde, der erste Moment eines Spruchs kann also noch durchkommen. Abschalten: **Einstellungen → Lotsen senden mit Standort** (`"StationPositions": false`).

### Tasten im Überblick

| Taste | Funktion |
|---|---|
| `'` (US-Tastatur) / `Ä` (deutsche Tastatur), Standard | Funkrad öffnen/schließen. Nur, wenn DCS das aktive Fenster ist. |
| `1`–`9` (auch Ziffernblock) | Eintrag wählen. |
| `Enter` oder `0` | Vorgeschlagenen Spruch senden. Hat ein Lotse dich gerade etwas gefragt oder eine Meldung verlangt, ist der Vorschlag die Antwort (nach „say airspeed“ etwa `<deine IAS> knots`). Sonst ist es der nächste normale Schritt deines Flugs. Die Radmitte zeigt ihn als `ENTER ▸ <Lotse>: <Spruch>`. |
| `Rücktaste` | Eine Ebene zurück. |
| `Esc` | Rad schließen. |
| `+` / `-` | Rad größer oder kleiner (wird gespeichert). |
| `Druck` (Rad offen) | Screenshot mit Rad, gespeichert in `Bilder\DCS Theatre Control`. |
| HOTAS (falls belegt) | Rad-Knopf öffnet und schließt das Rad. Hat hoch/runter bewegt die Markierung, rechts wählt, links geht zurück. |
| Push-to-Talk, Standard rechte `Strg` | Nur, wenn SRS nicht verbunden ist. Mit SRS sprichst du mit deiner normalen SRS-Sprechtaste. |

Alle Funkrad-Einträge stehen unter [Funkrad](#funkrad). Das F10-Funkmenü **DCS Theatre Control** bietet dieselben Einträge im Spiel. In VR siehst du das Desktop-Rad nicht, deshalb erscheint es zusätzlich als Text im Spiel (siehe [Funkrad als Text im Spiel](#funkrad-als-text-im-spiel-vr)).

### Dein erster Flug: Kaltstart in Kutaisi

Nimm eine beliebige Kaukasus-Mission mit Kaltstart auf dem Vorfeld in Kutaisi. Mit laufender Mission kommt dein Rufzeichen aus deinem DCS-Slot.

So funkst du:

- **Anrufen.** SRS-Sprechtaste auf der Lotsenfrequenz drücken und Station, dann Rufzeichen, dann Anliegen sagen, zum Beispiel: „Kutaisi Ground, Enfield 1-1, request startup“.
- **Ohne Sprechen.** Jeden Spruch unten kannst du auch aus dem Funkrad senden. Oft reicht **Enter**, weil es den nächsten Schritt vorschlägt.
- **Rufzeichen.** Du kannst „Enfield 1-1“ oder „Enfield one one“ sagen.

In Kutaisi teilen sich Ground, Tower und Approach die Platzfrequenz. Du kannst den ganzen Flug auf 263.0 (UHF) oder 134.0 (VHF) bleiben. Sagt ein Lotse „contact Kutaisi Tower“ ohne Frequenz, übernimmt ein anderer Lotse auf derselben Frequenz.

**1. Funkgeräte rasten.** Ein Gerät auf die ATIS 263.5, eins auf Kutaisi 263.0 oder 134.0, beide AM.

**2. ATIS hören.** Die ATIS sendet auf 263.5 dauerhaft für jeden Platz mit einem Spieler im Umkreis von 40 NM. Teilen sich mehrere Plätze die Frequenz, wechseln sie sich ab. Jede Sendung beginnt mit Platzname und Kennbuchstaben:

> Kutaisi information Alpha, time … Zulu. Runway two five in use, left hand pattern, … feet. Wind …. Visibility one zero kilometers or more, sky clear. Temperature …. QNH …, altimeter …. Tower one three four decimal zero, UHF two six three decimal zero. Advise on initial contact you have information Alpha.

Auf Wunsch spielt Funkrad → Allgemein → ATIS hören sie ab. Ändert sich der Kennbuchstabe, sagt der Platz es allen an („Attention all aircraft, Kutaisi information Bravo now current, …“).

**3. Anlassen (Ground).**

```
Du:     Kutaisi Ground, Enfield 1-1, request startup, information Alpha.
Ground: Enfield one one, Kutaisi Ground, start up approved. Report ready to taxi.
```

Nennst du den aktuellen ATIS-Buchstaben nicht, ergänzt Ground ihn mit Bahn und Höhenmessereinstellung. Die Antwort endet dann so: „…start up approved. Information Alpha is current, runway two five in use, altimeter …. Report ready to taxi.“

**4. Rollen (Ground).**

```
Du:     Kutaisi Ground, Enfield 1-1, ready to taxi.
Ground: Enfield one one, Kutaisi Ground, taxi to holding point runway two five via …. Squawk ….
        Hold short runway two five, report ready for departure.
```

- **Erkannte Formulierungen.** „request taxi“, „ready to taxi“ und „request startup and taxi“ gehen alle. Letzteres gibt Anlassen und Rollen zusammen frei.
- **Progressive Taxi.** Während du rollst, wiederholt „request progressive taxi“ die Rollroute. „Say again taxi“ macht dasselbe.
- **Bahnquerung.** Führt dein Weg über eine Bahn, frag vorher: „request crossing runway two one left“ (ohne Bahnnamen wird die nächste genommen). Ground prüft Bahn, Endanflug und Abflüge und antwortet „cross runway two one left, continue to holding point runway two one left“ oder „hold short runway two one left, traffic ...“. Nach einem „hold short“ kommt die Freigabe von selbst, sobald die Bahn frei ist. Sie gilt für eine Querung. Ohne sie gibt das Rollen auf die Bahn „not cleared onto runway“.

**5. Start (Tower).** Am Rollhalt:

```
Du:    Kutaisi Tower, Enfield 1-1, holding short runway 25, ready for departure.
Tower: Enfield one one, after departure exit via C R P west, not above … until leaving the control zone,
       runway two five, wind …, cleared for takeoff.
```

- **Ausflugrichtung wählen.** Mit Richtung bestimmst du den Meldepunkt: „ready for departure, north“.
- **Bahn nicht frei.** Mit Verkehr im Endanflug oder auf der Bahn kommt „hold short runway two five, traffic …“ oder „line up and wait“. Tower gibt dich von selbst frei, sobald die Bahn frei ist.
- **Zu früh.** Meldest du „ready“ vor dem Rollhalt, kommt „negative, you are not at the holding point“.
- **Parallelbahn kreuzen.** Liegt zwischen Vorfeld und Startbahn eine Parallelbahn (etwa 03L vor 03R), endet die Rollfreigabe mit „hold short runway zero three left“. Am Haltepunkt dort meldest du „holding short runway 03L, request crossing“ (das Funkrad schlägt es vor; „ready for departure“ dort bekommt dieselbe Antwort): „cross runway zero three left, hold short runway zero three right“. An der Parallelbahn gibt es keine Startfreigabe. Ist sie belegt, kommt „hold short runway zero three left, traffic …“ und die Freigabe zum Kreuzen folgt von selbst, sobald sie frei ist. Wer ohne Freigabe kreuzt, bekommt „You are not cleared onto runway …“.
- **Landebahn auf dem Weg zur Parkposition kreuzen.** Liegt deine Parkposition auf der anderen Seite der Bahn, auf der du gelandet bist (Plätze mit nur einer Bahn wie Nordholz), zählt diese Bahn als Querung, sobald du sie verlassen hast: Die Rollfreigabe endet mit „hold short runway …“, dort meldest du „holding short, request crossing“ (das Funkrad schlägt es vor).

**6. Abflug (Approach).** Beim Steigen durch etwa 500 ft über Grund:

```
Tower:    Enfield one one, contact Kutaisi Approach.
Du:       Kutaisi Approach, Enfield 1-1, airborne, climbing.
Approach: Enfield one one, Kutaisi Approach, radar contact, … miles … of the field.
          Continue as cleared, report leaving the control zone.
Du:       Kutaisi Approach, Enfield 1-1, leaving the control zone.
Approach: Enfield one one, roger, resume own navigation, … frequency change approved. Good day.
```

Bist du beim Melden schon außerhalb der Kontrollzone, kommt stattdessen „radar contact, …. Resume own navigation, maintain VFR.“

Den Check-in machst du selbst. Approach identifiziert dich nicht von sich aus. Hast du dich 60 s nach der Übergabe (oder am Rand der Kontrollzone) nicht gemeldet, erinnert dich Tower einmal: „Enfield one one, contact Kutaisi Approach now.“ Meldest du dich dann immer noch nicht, gibt es 60 s später keine Radarbetreuung: „no contact with Kutaisi Approach, radar service not provided, squawk 7000, frequency change approved.“ Unter IFR ist das zusätzlich ein Verstoß.

**7. Rückkehr (Approach).** Ruf Approach früh genug:

```
Du:       Kutaisi Approach, Enfield 1-1, 25 miles west, 6000 feet, inbound for landing, information Alpha.
Approach: Enfield one one, Kutaisi Approach, identified, 25 miles west. Runway two five in use, wind …, altimeter ….
          Expect vectors to initial runway two five for overhead break. Turn … heading …, descend and maintain ….
```

- **Radarführung.** Approach gibt dir nun Kurse, Höhen und bei Bedarf eine Geschwindigkeit. Du musst nicht alles zurücklesen, aber fliegen.
- **Warteschleife.** Ist die Platzrunde voll, kommst du in ein Holding mit erwarteter Anflugzeit („I will call you“).
- **Geradeaus-Anflug.** Sag „request straight in“ (oder „request ILS“). Bei schlechtem Wetter gibt es ohnehin einen Instrumenten- oder Geradeaus-Anflug.
- **Übergabe an Tower.** Sobald du auf Kurs zum Initial bist:

```
Approach: Enfield one one, on course, … miles from initial, maintain …, contact Kutaisi Tower,
          report initial for overhead break.
```

**8. Overhead Break und Landung (Tower).** **Das Initial meldest du selbst.** Tower gibt die Break-Freigabe nur als Antwort auf deinen Spruch:

```
Du:    Kutaisi Tower, Enfield 1-1, initial runway 25.
Tower: Enfield one one, runway two five, cleared break left hand. Report final.
```

Erreichst du das Initial ohne Meldung, fragt Tower einmal: „Enfield one one, Kutaisi Tower, report initial.“ Fliegst du ohne Freigabe weiter Richtung Break, kommt 1 NM später „no break clearance, continue straight through, re-enter initial runway two five, report initial.“

Nach dem Break meldest du Base (oder Final) mit ausgefahrenem Fahrwerk:

```
Du:    Kutaisi Tower, Enfield 1-1, base, gear down, full stop.
Tower: Enfield one one, runway two five, wind …, cleared to land.
```

- **Fahrwerksprüfung.** Ist das Fahrwerk noch oben und du hast nicht „gear down“ gesagt, antwortet Tower „check wheels down“.
- **Falsche Bahn.** Bist du auf die falsche Bahn ausgerichtet, ruft Tower „check runway!“.
- **Andere Optionen.** Statt „full stop“ geht „touch and go“, „low approach“ oder „the option“ (Funkrad → Tower → „Base, touch and go“). Mit „then departure“ („final, low approach, then departure to the north“) geht es danach zu Departure statt in die nächste Runde. Aus der Platzrunde: „request departure“ (Funkrad → Tower → Closed / SFO → „Request departure“).
- **Durchstarten.** Startest du durch, sag „going around“.

Base oder Final musst du selbst melden; ohne diese Meldung gibt Tower nie eine Landefreigabe. Meldest du nicht, fragt Tower bei etwa 2,5 NM (oder im Queranflug) einmal nach: „Enfield one one, report final.“ Hast du innerhalb 0,8 NM oder unter 300 ft immer noch keine Landefreigabe, wirst du zum Durchstarten geschickt: „go around, no landing clearance, climb and maintain 2000, join left hand downwind runway two five, report base.“ Das ist auch ein Verstoß im Debriefing.

**9. Nach der Landung (Tower, dann Ground).** Tower sagt dir, wo du abrollst, etwa „Vacate left via Whiskey. Report vacated.“ Dann Ground rufen:

```
Du:     Kutaisi Ground, Enfield 1-1, runway vacated, request taxi to parking.
Ground: Enfield one one, taxi to … via …, parking spot …, ….
```

Ground führt dich mit Richtung und Entfernung zurück zu deiner Startposition. Sag hier nicht nur „request taxi“, denn vor der Rollfreigabe zum Parkplatz gilt das als Rollanfrage für einen Abflug.

Rollst du ohne Rollfreigabe weiter (schneller als 5 kt und mehr als 150 m von der Bahn), bekommst du „hold position, you are not cleared to taxi. Request taxi.“ und einen Verstoß.

**10. Debriefing.** Funkrad → Allgemein → Debriefing / Log → Debriefing listet deinen Flug, auch Luftraumverstöße.

## Wege zu funken

Du kannst DCS Theatre Control auf vier Wegen ansprechen und sie im Flug beliebig mischen:

| Weg | Was du tust | Für wen |
|---|---|---|
| **Sprechen über SRS** | SRS-Sprechtaste auf der Lotsenfrequenz drücken und Englisch sprechen | Alle in der Mission, auch Multiplayer-Mitspieler |
| **Funkrad** | Rad-Taste drücken und einen Spruch mit Zifferntasten oder HOTAS wählen | Missions-Host und Einzelspieler (Mitspieler bekommen ein eingeschränktes Rad, siehe unten) |
| **F10-Menü** | DCS-Funkmenü → **F10 Andere → DCS Theatre Control** | Jeder Spieler-Slot der Mission |
| **Chat-Text** | Im Multiplayer-Chat `ATC>` und dann den Spruch tippen | Nur Multiplayer |

Egal welcher Weg: Die Lotsen antworten gleich, per Stimme über SRS auf ihrer Frequenz und als Text im Spiel.

### Sprechen über SRS

#### So funktioniert es

DCS Theatre Control hört über SRS mit. Funkgerät auf eine Lotsenfrequenz rasten, die normale **SRS-Sprechtaste** halten und sprechen. Eine eigene Taste brauchst du nicht. Die Spracherkennung läuft offline auf deiner CPU und braucht ein paar Sekunden pro Spruch.

- **Sprache:** nur Englisch.
- **Modulation:** AM (`"Modulation": "AM"`). Frequenzen von 30 bis 88 MHz und von 156 bis 174 MHz sind immer FM, wie an den echten Funkgeräten (ARC-182, ARC-210), zum Beispiel eine Range auf 173.3.
- **SRS wird für dich gestartet.** DCS Theatre Control startet SRS-Server und -Client, falls sie nicht laufen, und verbindet einen noch nicht verbundenen Client (siehe [SRS einrichten](#srs-einrichten)).
- `"SrsListen": true` schaltet das Mithören ein. Mit `false` geht nur die Sprechtaste unten.

#### Die Frequenz wählt den Lotsen

Die Frequenz, auf der du sendest, entscheidet, wer antwortet:

| Du sendest auf | Es antwortet |
|---|---|
| Einer **Platzfrequenz von der DCS-Karte** (UHF oder VHF, etwa Kutaisi 263.0 / 134.0) | Dieser Platz. Ground, Tower und Approach teilen sich die Frequenz, der Inhalt deines Spruchs wählt den Lotsen („request taxi“ → Ground, „ready for departure“ → Tower, „inbound for landing“ → Approach). Beginnst du mit einem Stationsnamen („Kutaisi Tower, …“), antwortet dieser Lotse. |
| Einer Frequenz aus `"Frequencies"` in config.jsonc | Der Lotse dieser Rolle an deinem aktuellen Platz. Standard: Ground 264.5, Tower 265.0, Approach 266.5, Range 267.5, AWACS 251.5, Tanker 255.5, JTAC 133.5, OCS 258.5 (MHz). |
| Der Frequenz eines **AWACS** oder **Trägers** der Mission | Dieses AWACS bzw. dieser Träger |
| Einer **eigenen Platzfrequenz** aus `frequencies.jsonc` | Genau dieser Lotse (eine Ground-Frequenz erreicht Ground). Siehe [Eigene Frequenzen je Platz](#eigene-frequenzen-je-platz). |

Ohne passende Frequenz leitet ein Stationsname im Spruch trotzdem weiter:

- **AWACS:** „Overlord“, „Magic“, „Darkstar“, „Wizard“, „Focus“, „Moscow“, „AWACS“, dazu „picture“, „bogey dope“, „request sort“, „declare“, „spike“
- **Tanker:** „Texaco“, „Shell“, „Arco“, „tanker“, „refuel“
- **JTAC:** „JTAC“, „FAC A“, „forward air controller“ und das Rufzeichen eines Lotsen deiner Seite (nur mit Lotse in der Mission)
- **OCS:** „Bossman“ (der `OcsName`), „request tasking“, „task complete“, „say available tasks“ (nur mit Auftragszonen in der Mission)
- **Range:** „Range …“ (nur mit Range in der Mission)
- **Träger:** „Marshal“, „Mother“, „Paddles“, „ball“, „Clara“, „pigeons“, „carrier“ (nur mit Träger in der Mission)

In manchen Fällen kommt statt einer Antwort eine Korrektur:

- **Anderer Platz auf dieser Frequenz.** Rufst du auf einer Platzfrequenz einen anderen Platz, wirst du zum Wechseln aufgefordert:
  > *Enfield one one, this is Kolkhi Tower, you are on Senaki Kolkhi frequency, contact Kutaisi Tower one three four decimal zero.*
- **Platzanfrage auf einer Stationsfrequenz.** Fragst du auf der AWACS-, Tanker-, Range- oder Trägerfrequenz nach Anlassen, Rollen, Start oder Landung, kommt ein Texthinweis im Spiel („Du funkst auf Tanker 255.5. Kutaisi Ground: 263.0 / 134.0“). Über Funk antwortet niemand.
- **Feindliche Plätze.** Feindliche Plätze antworten nicht. Ein Texthinweis nennt den nächsten eigenen Platz. MAYDAY oder PAN PAN übernimmt trotzdem ein eigener Platz.

Du hörst (und siehst) nur, worauf du gerastet bist. Lotsensprüche erscheinen als Text nur für Spieler, deren SRS-Funkgeräte auf dieser Frequenz stehen. Ausnahme Guard: den bekommen alle.

#### Dein Rufzeichen

- **Herkunft:** DCS Theatre Control nimmt dein Rufzeichen aus deinem **DCS-Slot**, aus „Enfield11“ wird **Enfield 1-1**. Lotsen sprechen es „Enfield one one“, in einer Rotte „Enfield one one flight“.
- **Slots ohne westliches Rufzeichen:** der erste solche Spieler bekommt `"Callsign"` aus config.jsonc (Standard `"Enfield 1-1"`). Weitere werden mit ihrem Spielernamen angesprochen.
- **Eigenes Rufzeichen:** `"MyCallsign"` setzen (Standard `""` = aus DCS) oder Einstellungsfenster → *Eigenes Rufzeichen*. Format: Name und zwei Ziffern, etwa `Viper 1-1`. Es ersetzt das Slot-Rufzeichen des Spielers an diesem PC (Host); andere Spieler behalten ihres.
- **Rufzeichen aus dem Unitnamen:** `"CallsignFromUnit": true` oder Einstellungsfenster → *Rufzeichen aus dem Unitnamen der Mission*. Heißt die Unit in der Mission wie ein Rufzeichen (`VICTORY 9-1`, `WOLF-2-1`), wirst du so gerufen („Victory 9-1“) statt mit dem DCS-Rufzeichen (etwa Pontiac). Andere Unitnamen (`Aerial-1-1`, `F-4E ADVERSARIES NELLIS 1-1`) behalten das DCS-Rufzeichen. Gilt für alle Spieler, „MyCallsign“ geht für den Host vor. Gilt auch für KI-Flugzeuge: Ein KI-Flug, AWACS oder Tanker, dessen Unit `SENTRY 1-1` heißt, wird Sentry gerufen, und du kannst ihn so anrufen („Sentry, Enfield 1-1, picture“).
- **Rufzeichen aus dem Spielernamen:** `"CallsignFromPlayer": true` oder Einstellungsfenster → *Rufzeichen aus dem DCS-Spielernamen*. Steht in deinem DCS-Spielernamen vor einem „|“ ein Rufzeichen (`GUARDIAN 1-1 | Christian`, `HOWLING PUPPIES 1-1 | RedButton`) oder ist er eins (`Guardian 9-1`), wirst du so gerufen („Guardian 1-1“), egal welchen Slot du nimmst. Praktisch auf Servern mit dynamischen Slots. Ein Name, der kein Rufzeichen ist (`GUARDIAN [TaktLwG66]`), fällt auf den Unitnamen oder das DCS-Rufzeichen zurück. Geht vor „CallsignFromUnit“; „MyCallsign“ gilt für den Host weiterhin zuerst.
- **Verhörer werden toleriert.** Dein Rufzeichen wird erkannt, wenn die Ziffern stimmen und das Wort nur leicht abweicht („Enfeld 1-1“ zählt als „Enfield 1-1“).
- **Was du sagst, ändert dein Rufzeichen nicht.** Liefert die Mission dein Rufzeichen (oder hast du eins gesetzt), benennt dich ein anderes Rufzeichen im Gesprochenen nicht um. Ein Spruch, der mit einem anderen Rufzeichen oder einer Rottennummer beginnt und deins nicht enthält („Enfield 1-2, check fuel“, „Two, go trail“), gilt als Rottenfunk, der Lotse ignoriert ihn. Ein Befehl wie „Two, go trail“ geht an deine KI-Rottenflieger (siehe [Deine KI-Rottenflieger befehlen](#deine-ki-rottenflieger-befehlen)).
- **Wer gesendet hat:** dein Spruch wird dir über deine SRS-/DCS-Einheit zugeordnet. Klappt das nicht, über das gesprochene Rufzeichen.
- **Ähnliches Rufzeichen:** hat ein KI-Flugzeug im Umkreis von 30 NM ein Rufzeichen mit gleichem Wort, aber anderer erster Ziffer, kommt einmal: „Caution similar callsign, Enfield five one is also on this frequency.“

#### Grundlegende Phrasen

Sprich im Standardformat: **Station, Rufzeichen, Nachricht.**

```
Kutaisi Ground, Enfield 1-1, request startup.
Kutaisi Tower, Enfield 1-1, ready for departure.
Overlord, Enfield 1-1, request picture.
```

Diese Sprüche gehen bei jedem Platzlotsen:

| Du sagst | Lotse |
|---|---|
| „… radio check“ / „how do you read“ | *„Enfield one one, Kutaisi Tower, read you five.“* |
| „say again“, „come again“, „repeat“, „say last“, „didn't copy“, „missed“, „pardon“ | Wiederholt die letzte Anweisung: *„Enfield one one, I say again, …“*. Unter Radarführung, im Holding oder auf dem Weg zum Initial gibt er neuen Kurs, Höhe und Fahrt ab deiner aktuellen Position. Gibt es nichts zu wiederholen: *„…, go ahead.“* Ein „say again“ ohne Stationsnamen geht an Range, AWACS oder Tanker, der zuletzt gesprochen hat (binnen 5 Minuten), sonst an den Platz. |
| „confirm …“ / „verify …“ (etwa „confirm heading 045“, „verify runway 25“) | Prüft den Wert gegen die letzte Anweisung: *„affirm, heading zero four five“* oder *„negative, heading zero five five“*. Eine Frage zu einer Freigabe („confirm cleared to land“) wiederholt den ganzen Spruch. |
| Nur Station und Rufzeichen („Kutaisi Tower, Enfield 1-1“) | *„Enfield one one, Kutaisi Tower.“* Dann sagst du dein Anliegen. Direkt nach einer Übergabe kommen gleich die Anweisungen. |
| „request weather“, „QNH“, „wind“, „altimeter“, „runway in use“, „which runway“ | *„Enfield one one, Kutaisi Tower, wind two five zero degrees, eight knots, altimeter two niner niner two, runway two five in use.“* |
| „unable“ (in der Luft) | *„…, roger, say intentions.“* Am Boden: *„…, roger, hold position.“* |
| „good day“, „thanks“, „bye“ | *„…, good day.“* |

Worauf der Lotse nicht antwortet:

- **„Disregard“ oder „correction“ allein nimmt deinen letzten Ruf zurück.** Der Lotse bleibt still und wartet auf deinen nächsten Ruf, kein „say again“.
- **„Standby“ (oder „stand by“) allein heißt „warte, ich melde mich“.** Der Lotse antwortet nicht und hält Erinnerungen und Rückfragen („contact Approach now“, „report off“, „how copy?“) bis zu 30 Sekunden zurück. „Go ahead“ oder „ready to copy“ holt die offene Anweisung oder Frage noch einmal. Dringende Rufe (Verkehr, go around, hold position, Bedrohungen) kommen weiter sofort.
- **Readbacks bleiben unbeantwortet.** Wie im echten Funk heißt Stille: Readback in Ordnung. Als Readback gilt ein Spruch mit „wilco“, „roger“, „copy“, „cleared“, „approved“ oder „report …“, einer, der die Werte des Lotsen wiederholt (hold short, contact, squawk, QNH bzw. altimeter, heading oder nur die Zahlen: „Tower 134.0, Enfield 1-1“), oder nur dein Rufzeichen, auch mit „starting up“, „taxiing“, „lining up“, „rolling“ oder „switching“ („Start up approved, Enfield 1-1“, „Enfield 1-1“). Ein Readback einer IFR-Freigabe mit richtigem Squawk bekommt *„readback correct.“*
- **Dieselbe Anfrage innerhalb von 30 Sekunden nach dem Ende der Lotsenantwort noch einmal gilt als Readback.**

Willst du eine Antwort, beginne mit dem Stationsnamen („Kutaisi Tower, …“) oder nimm „request“, „confirm“, „verify“, „say“ oder „again“ in den Spruch.

Wenn der Lotse dich nicht versteht:

| Lage | Antwort |
|---|---|
| Undeutliche Aufnahme (Erkennung unsicher) | *„Enfield one one, Kutaisi Tower, say again.“* Der Lotse tut nichts, bis du wiederholst. |
| Nachricht nicht verstanden, Rufzeichen gehört | *„Enfield one one, say again.“* |
| Kein Rufzeichen gehört | *„Station calling Kutaisi Tower, say again your callsign.“* |

**Wenn ein Lotse beschäftigt ist:** stehen vor deiner Antwort mehr als etwa 8 Sekunden andere Sprüche an, hörst du zuerst *„Enfield one one, stand by.“*, die Antwort folgt. Notfälle und Sicherheitssprüche (go around, traffic alert, threat) gehen vor.

#### Tipps für gute Erkennung

- Sprechtaste drücken, kurz warten, dann sprechen. Erst nach dem letzten Wort loslassen.
- Normal schnell, Mikrofon nah, ruhiger Raum.
- Mit dem Stationsnamen beginnen, dann das Rufzeichen. Die Erkennung kennt dein Rufzeichen, die Stationsnamen des aktuellen und der anderen Plätze der Karte. Nimm den Stationsnamen wie in DCS („Kutaisi Tower“, „Minvody Approach“).
- ICAO-Zahlen werden verstanden: „niner“, „tree“, „fower“, „fife“, „decimal“. Ziffernweise („two five“) und ganze Zahlen („25“) gehen beide, ebenso „6,000“, „flight level one five zero“, „angels 15“ und „cherubs 5“.
- Eine Nachricht pro Spruch. Kurz und Standard schlägt lang und kreativ.
- Klappt ein Spruch immer wieder nicht, nimm Funkrad oder F10-Menü. Sie senden genau den Text, den DCS Theatre Control erwartet.

#### Push-to-Talk ohne SRS

Ist SRS nicht verbunden, nimmt DCS Theatre Control mit eigener Taste vom Mikrofon auf:

| Einstellung | Standard | Bedeutung |
|---|---|---|
| `"PttKey"` | `163` | Virtual-Key-Code. 163 = rechte Strg, 165 = rechte Alt, 161 = rechte Umschalt, 112–123 = F1–F12. Tipp: dieselbe Taste wie deine SRS-Sprechtaste. |
| `"PttJoystick"` / `"PttButton"` | `-1` / `1` | HOTAS-Knopf. -1 = aus. Nummern herausfinden: `DcsTheatreControl.exe --buttons` starten und den Knopf drücken. |
| `"MicName"` | `""` | Teil des Mikrofonnamens (etwa `"FDUCE"`). Leer = Windows-Standard. Auch im Einstellungsfenster → *Mikrofon (nur ohne SRS)*. |

Aufnahmen unter einer halben Sekunde werden ignoriert. Ist SRS verbunden, wird diese Taste ignoriert, damit dein Spruch nicht doppelt verarbeitet wird.

Rad-Taste und Sprechtaste legst du per Tastendruck fest: Startmenü → **DCS Theatre Control → Tasten festlegen (Funkrad, Push-to-Talk)** oder Einstellungsfenster → *Tasten festlegen …*. Esc behält die bisherige Taste. Neue Tasten gelten ab dem nächsten Start von DCS Theatre Control.

### Funkrad

Das Funkrad ist ein Ringmenü über dem DCS-Fenster. Es sendet den exakten Spruchtext, die Erkennung kann also nicht danebenliegen. Standardmäßig spricht eine Pilotenstimme deinen Spruch auf der Frequenz, bevor der Lotse antwortet, so hören alle auf der Frequenz beide Seiten:

> **Enfield 1-1 (Pilotenstimme):** Kutaisi Tower, Enfield 1 1, ready for departure.
> **Kutaisi Tower:** Enfield one one, Kutaisi Tower, …

Das Rad ist ein eigenes Fenster, das immer im Vordergrund über dem DCS-Fenster liegt. Liegt DCS über mehreren Monitoren (Helios, exportierte Anzeigen), sitzt es auf einem davon: bei dreien auf dem mittleren, sonst auf dem Hauptmonitor. Unter **Einstellungen > Monitor für das Funkrad** (`"WheelScreen"`) kannst du einen anderen wählen. Mit DCS im exklusiven Vollbild ist es nicht getestet. Siehst du es nicht, lass DCS im Fenster oder randlos laufen oder schalte die Textfassung im Spiel ein (siehe [Funkrad als Text im Spiel (VR)](#funkrad-als-text-im-spiel-vr), `"WheelInGame": "on"`).

#### Tasten

| Taste | Aktion |
|---|---|
| Rad-Taste: `"WheelKey": 222` (die Taste `'` auf US-Tastaturen, `Ä` auf deutschen) | Öffnen / schließen. Nur, wenn DCS das aktive Fenster ist; in anderen Programmen tippt die Taste normal. `0` = aus. |
| `1`–`9` (obere Reihe oder Ziffernblock) | Eintrag wählen |
| `Enter`, `0`, Ziffernblock `0` | Den in der Mitte gezeigten **vorgeschlagenen Spruch** senden (ENTER) |
| `Rücktaste` | Eine Ebene zurück. In der obersten Ebene schließt sie das Rad. |
| `Esc` | Schließen |
| `+` / `-` (Haupttasten oder Ziffernblock) | Radgröße in Schritten von 0,05 zwischen 0,25 und 0,95 der DCS-Fensterhöhe. Die neue Größe wird als `"WheelSize"` gespeichert (Standard `0.45`). |
| `Druck` | Screenshot mit Rad, gespeichert als `Bilder\DCS Theatre Control\DCS-Theatre-Control-<Datum>-<Uhrzeit>.png`. Das Rad bleibt offen. |

Solange das Rad offen ist, gehen diese Tasten nur ans Rad, nicht an DCS. Wechselst du weg von DCS (Alt+Tab), schließt sich das Rad.

**HOTAS:** `"WheelJoystick"` (Standard `-1` = aus) und `"WheelButton"` (Standard `1`) setzen. Der Knopf öffnet und schließt das Rad. Am Coolie-Hat bewegt **hoch/runter** die Markierung, **rechts** wählt, **links** geht zurück. Meldet dein Coolie-Hat Knöpfe statt eines Hat-Schalters oder sitzt er an einem anderen Gerät, eigene Knöpfe setzen: `"WheelUpJoystick"`/`"WheelUpButton"`, `"WheelDown…"`, `"WheelSelect…"`, `"WheelBack…"` (Nummern mit `DcsTheatreControl.exe --buttons` herausfinden oder unter **Tasten festlegen** drücken). `"WheelUpKey"` usw. legen genauso Tastatur-Tasten fest.

#### Was du siehst

- **Oberste Ebene:** ein Segment je Lotse. Unter dem Namen steht die Frequenz für deinen aktuellen Platz: die Kartenfrequenz für Ground/Tower/Approach (nach dem Start die Departure-Frequenz, wenn der Platz eine eigene hat), die AWACS-Frequenz der Mission und die Frequenz des nächsten Trägers.
- **Rote Frequenz mit ✗:** keines deiner SRS-Funkgeräte ist darauf gerastet. Rasten, sonst hört dich niemand.
- **Orbit:** Der gewählte Lotse bleibt innen markiert. Außen erscheinen nur die verfügbaren Einträge, als Bogen um den Lotsen. Die Ziffern gelten für den Ring mit den Nummern. Weitere Untermenüs ersetzen den Bogen.
- **Mitte:** Platz, Auswahl und Frequenz. Bei einem Vorschlag siehst du unter **ENTER** den Lotsen und den Funkspruch. Der Vorschlag bleibt auch beim Wechsel des Menüs derselbe.
- **Bedienung:** Pfeil hoch/runter markiert, rechts wählt aus, links geht eine Ebene zurück. Im Desktop-Rad kannst du einen Lotsen oder Eintrag anklicken. Ein Klick in die Mitte sendet den angezeigten Vorschlag. Rechtsklick auf das Rad geht zurück. Mit `"WheelMouse": false` in der config.jsonc und einem Neustart gehen Klicks wieder direkt an DCS.
- **Markierung:** beim Öffnen ist der Lotse des Vorschlags markiert, im Untermenü der vorgeschlagene Eintrag.
- **Mit welchem Platz das Rad spricht:** mit dem Platz, dessen Frequenz du in SRS gerastet hast (etwa 260.0 → Batumi). Sonst mit dem Platz, mit dem du schon arbeitest, sonst mit dem nächsten. Allgemein → *Platz wählen* übersteuert das bis zur Landung.

#### ENTER: die erwartete Antwort

ENTER bietet immer den Spruch an, der als Nächstes von dir erwartet wird.

**1. Die Antwort auf die letzte Frage des Lotsen.** Fragt dich ein Lotse etwas oder verlangt eine Meldung, bietet ENTER die Antwort an. Eine Frage bleibt 90 Sekunden offen, eine „report …“-Aufforderung 5 Minuten, weil du erst meldest, wenn du dort bist. Sobald du selbst irgendeinen Spruch machst, ist die offene Frage erledigt. In einer Rotte bekommen die Rottenflieger auch die offene Frage ihres Leads.

| Lotse sagt | ENTER sendet (Beispiel) |
|---|---|
| „say airspeed“ | `Approach: 250 knots` (deine angezeigte Fahrt, auf 10 kt gerundet) |
| „say altitude“ | `3400 feet` |
| „say heading“ / „verify heading“ | `heading 275` |
| „say position“ | `12 miles west of Kutaisi` |
| „say intentions“ | In der Luft: `full stop`; unter IFR: `request vectors to Kutaisi, full stop`. Am Boden: dein nächster normaler Spruch. |
| „say state“ (Trägerflugzeuge) | `state 5.4` |
| „say needles“ | Etwa `down and left` |
| „say again.“ (der Lotse hat dich nicht verstanden) | Deine letzte Anfrage noch einmal |
| „call the ball“ | `Hornet ball, 5.4` |
| „report initial …“, „report overhead“, „report in hot or checking out“ … | `initial`, `overhead`, `in hot` … Werden mehrere Meldungen genannt, gilt die erste. Enthält der nächste Schritt deines Flugs (siehe 2.) die Meldung, sendet ENTER stattdessen diesen ganzen Spruch, etwa `four mile final, gear down`. |
| „report base“ / „report final“ / „report four miles final“ | `base, gear down` / `final, gear down` / `four mile final, gear down`. Ohne „gear down“ würde Tower „check wheels down“ antworten. |
| „report C R P north“ | `Approach: C R P north` |
| „report high key“ / „report low key“ | `high key` / `low key, gear down` |
| „I show you going around, confirm? … report base.“ | `Tower: going around` (die Base-Meldung kommt danach aus dem normalen Ablauf) |
| „report leaving the control zone“ / „report clear of the zone“ | `leaving the control zone` / `clear of the zone` |
| „contact Kutaisi Approach now“ (oder Tower / Departure) | Der versäumte Check-in aus dem normalen Ablauf, etwa `airborne, climbing`, `missed approach` oder `inbound` |
| „cleared pre-contact“ | `Tanker: pre contact` |
| „report visual“ (Tanker) | `Tanker: visual` |
| „report commencing“ | `Carrier: commencing, angels 6, state 5.4` |
| „report see me“ (Case I) | `Carrier: see you at angels 2` |
| „update state“ (Case I, Marshal) | `Carrier: state 5.4` |
| „report see you at ten“ (Case II) | `Carrier: see you at ten` |
| „report off“ / „Report IP.“ (Range) | `Range: off` / `Range: IP inbound` |

Kam die Frage mit einer Übergabe („contact Kutaisi Tower …, report initial for overhead break“), sendet ENTER die Antwort an den neuen Lotsen. Nach der Übergabe an eine eigene Departure-Frequenz des Platzes heißt der Vorschlag `Departure: …`, und ENTER sendet ihn an Departure.

**2. Sonst der nächste Schritt deines Flugs:**

- Geparkt: `request startup` (bei IFR-Wetter: `request IFR clearance`), dann `request taxi`
- Am Rollhalt: `ready for departure`
- Nach dem Start: `airborne, climbing`; nach „report leaving the control zone“ noch in der Zone: `leaving the control zone`
- Im Anflug: `inbound for landing`; nahe am CRP (Kutaisi): `C R P`; nach der Übergabe an Tower: ausgerichtet im langen Endanflug (bis 12 NM, auf der Mittellinie) `9 mile final, gear down, full stop` (mit deiner Entfernung; Tower antwortet mit der Landefreigabe bzw. mit Vordermann „number 2, …“); sonst `inbound`, solange du noch weit weg bist, dann `initial`, `overhead` oder `four mile final, gear down`. Die Übergabe von Approach an Tower im Geradeaus-Anflug nennt keinen Meldepunkt mehr („contact Kutaisi Tower.“), den gibt Tower; eine „final“-Meldung auf der verlängerten Mittellinie innerhalb 12 NM gilt als Endanflug
- In der Platzrunde: `base, gear down`, dann im Endanflug `final, gear down, full stop` (bzw. `final, touch and go` bei Platzrunden)
- Nach einem Fehlanflug: `missed approach`
- Nach der Landung: `runway vacated, request taxi to parking`
- Am Träger: `Marshal, checking in`, dann `see you at angels` (Case I) oder `commencing` (Case II/III), `platform`, `see you at ten` (Case II, innerhalb 12 NM), `ball` (nach „call the ball“)

Solange du eine Start- oder Landefreigabe hast, gibt es keinen Vorschlag, denn „request startup“ oder „inbound“ würden die Freigabe aufheben.

Das folgt der Meldepflicht (siehe [Meldepflicht](#meldepflicht)): Du meldest jede Position selbst, und ENTER bietet diese Meldung im richtigen Moment an. Meldest du nicht, fordert der Lotse sie zuerst an; meldest du dann immer noch nicht, folgt die echte Konsequenz: Durchstarten, Wave-off oder keine Freigabe.

#### Alle Funkrad-Einträge

Das Rad zeigt nur die Einträge, die gerade zu deiner Lage passen: „Fahrt melden“ erst nach „say airspeed“, „Airborne“ nur kurz nach dem Start. Die Nummern 1–9 zählen die sichtbaren Einträge. Wann ein Eintrag erscheint, steht unten in der Spalte „Sichtbar“. Hat ein Lotse keinen passenden Eintrag, fehlt er in der Oberebene (etwa Ground in der Luft, Tower nach der Landung). Ohne Flugzustand (noch nicht im Flugzeug, Vorschau) zeigt das Rad alles. Allgemein, Notfall und Platz wählen sind immer da.

Ganze Lotsen fehlen außerdem, wenn sie nicht passen:

- **Range:** nur mit Range in der Mission.
- **AWACS:** nur, wenn ein AWACS deiner Seite in der Luft ist oder deine Seite ein GCI-Radar hat.
- **Tanker:** nur, wenn ein Tanker deiner Seite in der Luft ist, bei dem dein Flugzeug tanken kann.
- **JTAC:** nur, wenn deine Seite einen JTAC oder FAC(A) hat, der noch lebt.
- **Tasking:** nur, wenn die Mission Auftragszonen für deine Seite hat.
- **Carrier:** nur mit Träger in der Mission.

Jede Ebene zeigt höchstens 9 Einträge.

**Ground**

| Eintrag | Sendet | Sichtbar |
|---|---|---|
| Request startup | `request startup` | Am Boden, geparkt |
| IFR clearance → *Nächster in Abflugrichtung* / *Platz …* | `request IFR clearance` / `request IFR clearance to <Platz>` | Am Boden vor dem Start |
| Request taxi | `request taxi` | Am Boden vor dem Rollhalt |
| Vacated, taxi to parking | `runway vacated, request taxi to parking` | Am Boden nach der Landung |
| Progressive taxi | `request progressive taxi` | Am Boden |
| Say again taxi | `say again taxi route` | Beim Rollen |
| Request runway crossing | `request runway crossing` | Beim Rollen |
| Hot brakes | `hot brakes` | Am Boden |
| Alert status | `alert five` | Vor dem Start, Modul GCI / Bodenradar (siehe [Alarmstart](#alarmstart-quick-reaction-alert)) |
| Closed / SFO → *Request scramble* | `request scramble departure` (auch `request scramble`, `request immediate departure`, `request priority departure`) | Vor dem Start, Startvorrang auf Anfrage (siehe [Alarmstart](#alarmstart-quick-reaction-alert)) |

Die IFR-Liste zeigt nahe Plätze; Träger und dein aktueller Platz stehen nicht darin.

**Tower**

| Eintrag | Sendet | Sichtbar |
|---|---|---|
| Ready for departure | `ready for departure` | Am Boden vor dem Start |
| Ready, closed pattern | `ready for departure, closed pattern` | Am Boden vor dem Start |
| Initial | `initial` | In der Luft |
| Overhead | `overhead` | In der Luft |
| Base, gear down | `base, gear down` (der Enter-Vorschlag ergänzt deine Absicht: `base, gear down, full stop` / `touch and go`) | In der Luft |
| Final, gear down, full stop | `final, gear down, full stop` | In der Luft |
| Base, touch and go | `base, gear down, touch and go` | In der Luft |
| Going around | `going around` | In der Luft |
| Closed / SFO → *Request closed / Request SFO* | `request closed traffic` / `request S F O` | In der Luft |
| Closed / SFO → *Request departure* | `request departure` | In der Platzrunde; auf dem Endanflug nach der Option |
| Closed / SFO → *High key / Low key, gear down* | `high key` / `low key, gear down` | Nach „request S F O“ (oder wenn danach gefragt) |
| Closed / SFO → *Ready, practice approach* | `ready for departure, practice approach` | Am Boden vor dem Start |
| Closed / SFO → *Ready, unrestricted climb / Ready, tactical departure* | `ready for departure, request unrestricted climb` (optional `flight level 250`) / `ready for departure, request tactical departure` | Am Boden vor dem Start; taktisch nur bei Bedrohung (Feindflugzeug oder Feindplatz ≤ 60 NM) |

**Approach**

| Eintrag | Sendet | Sichtbar |
|---|---|---|
| Airborne (nach Start) | `airborne, climbing` | Kurz nach dem Start, bis zum Check-in |
| Inbound for landing | `inbound for landing` | In der Luft |
| Inbound, pattern work | `inbound for pattern work, touch and go` | In der Luft |
| Request ILS / straight in | `request straight in` | In der Luft |
| Flight following | `request flight following` | In der Luft |
| Abmelden (cancel approach) | `cancel approach` | In der Luft, nicht vor dem Check-in nach dem Start |
| Verkehr → Traffic in sight | `traffic in sight` | Bis 2 Minuten nach einem Verkehrshinweis an dich |
| Verkehr → Negative contact | `negative contact` | Bis 2 Minuten nach einem Verkehrshinweis an dich |
| C R P | `C R P` | Nach „report C R P“ bzw. nahe dem CRP beim CRP-Anflug |
| Fahrt melden | Deine IAS auf 10 kt gerundet, etwa `250 knots` | Nach „say airspeed“ |
| Say again | `say again` (an Approach) | Immer, wenn Platz ist (max. 9) |
| Request higher | `request higher` | In der Luft, wenn Platz ist (max. 9) |

**Range:** Check in (`checking in`) in der Luft bis zum Check-in; danach IP inbound, In hot, Off safe, Check out (`checking out`), Check out, hung ordnance (`checking out, hung ordnance`).

**AWACS**

| Eintrag | Sendet | Sichtbar |
|---|---|---|
| Check in | `checking in` | In der Luft, nicht eingecheckt |
| Picture | `request picture` | In der Luft |
| Bogey dope | `bogey dope` | In der Luft |
| Sort | `request sort` | In der Luft |
| Nächster Tanker | `vector to tanker` (die Antwort nennt Tanker und Frequenz) | In der Luft |
| Vektor nächster Platz | `vector to nearest airfield` | In der Luft |
| Check out | `checking out` | Eingecheckt |

**JTAC:** Check in, Ready to copy, Readback (DCS Theatre Control ergänzt die Zeilen 4 und 6 und die Einschränkungen), Say again 9-line, Mark / laser (request mark, roter, grüner, weißer, oranger oder blauer Rauch, Illumination, Sparkle, Laser on; Farben und Illumination nur vom Boden-JTAC), Tally, In und Off (DCS Theatre Control ergänzt die Richtung), Check out. Für die Markierungsart muss nichts in die Mission. Details unter [JTAC und FAC(A)](#jtac-und-faca).

**Tanker:** Request rejoin (in der Luft, vor dem Rejoin), Visual (im Rejoin), Observation (im Rejoin und in der Beobachtung), Pre-contact (`pre contact`), Refuel complete (nach „cleared to join“), Abort (ab dem Rejoin, beendet das Betanken wie Refuel complete) und Say position (in der Luft).

**Carrier:** Marshal check in (in der Luft, DCS Theatre Control setzt deinen vollständigen Check-in ein) und Pigeons (in der Luft); nach dem Marshal-Check-in: See you at (`see you at angels`), Initial, Commencing, Platform, Ball, Clara. Einzelheiten unter [Carrier-Betrieb](#carrier-betrieb).

**Tasking:** Checking in, request tasking und Say available tasks (ohne Auftrag); mit Auftrag Request vector to task area, On station (in der Luft), Task complete, Unable, abort, Request new tasking und Winchester, RTB (in der Luft); Checking out (nach dem Check-in). Die Seite steht nach Carrier und kann bei vielen Stationen im Funkrad abgeschnitten werden; dann die Frequenz oder „Bossman“ per Sprache nehmen. Einzelheiten unter [Auftragsstation (OCS)](#auftragsstation-ocs).

**Notfall**

| Eintrag | Sendet |
|---|---|
| MAYDAY → *Triebwerksausfall / Treibstoff / Hydraulik / Gefechtsschaden / Medizinisch / Vogelschlag* | `mayday mayday mayday, <Art>, request immediate landing` (Treibstoff: `mayday mayday mayday fuel, emergency fuel, request immediate landing`) |
| PAN PAN → *dieselben Arten ohne Treibstoff* | `pan pan, pan pan, pan pan, <Art>, request priority landing` |
| Spritmangel | `minimum fuel` (kein Notfall, kein Vorrang) |
| Hung ordnance | `hung ordnance` (an Approach) |
| Flameout, high key | `flameout, high key` (an Tower; echter Flameout, gilt als Notfall; danach Enter: `low key, gear down`) |
| Notfall beenden | `cancel emergency` |

Die Pilotenstimme ergänzt Position, Höhe und Kurs, und DCS Theatre Control wählt den nächsten geeigneten eigenen Platz (möglichst mit mindestens 1800 m Bahn):

> *MAYDAY MAYDAY MAYDAY, Kutaisi Approach, Enfield 1 1, engine failure, 20 miles west of Kutaisi, 6000 feet, heading 090, request immediate landing.*

**Allgemein**

| Eintrag | Funktion |
|---|---|
| Platz wählen | Listet die nächsten Plätze und Träger. Das Rad spricht dann bis zur Landung mit dem gewählten (Text: „ATC: jetzt Batumi“). Ein Träger bringt dich zu seinem Marshal. Feindliche Plätze werden mit Texthinweis abgelehnt. |
| Radio check | `radio check` |
| Say again | `say again` |
| QNH / weather | `request weather` |
| ATIS hören | Liest die aktuelle ATIS deines Platzes. Ohne Wetterdaten in der Mission kommt stattdessen ein Texthinweis. |
| Request zone transit | `request zone transit` (an Approach) |
| Prüfflug an/aus | Startet oder beendet einen [Prüfflug](#prüfflug) |
| Debriefing / Log | **Debriefing** zeigt dein bisheriges Debriefing als Text im Spiel. **Log markieren** schreibt eine `[MARK]`-Zeile in `atc-log.txt` mit Uhrzeit, Position, Höhe, Phase beim Lotsen und den letzten drei Funksprüchen. Nutze es in dem Moment, in dem etwas schiefgeht, und nenne die Uhrzeit im Fehlerbericht. |
| Einstellungen | Öffnet das Einstellungsfenster |

#### Funkrad im Multiplayer (Mitspieler)

Mitspieler mit installiertem DCS Theatre Control bekommen das Rad auch (gleiche Taste). Ihre Anfragen gehen über den DCS-Chat an den Host, niemand sieht diese Chatzeilen. Das geht auch auf einem Dedicated Server. Das Mitspieler-Rad hat keinen ENTER-Vorschlag, zeigt keine Frequenzen (nur der Host kennt die Platz- und `frequencies.jsonc`-Frequenzen), hat keine Range- und Carrier-Einträge und keinen VR-Text im Spiel. Es kennt auch deinen Flugzustand nicht und zeigt deshalb alle Einträge wie bisher (Approach ohne Say again und Request higher, höchstens 9). Siehe [Client-Modus](#client-modus-mitspieler-mit-eigenem-dcs-theatre-control).

### Funkrad als Text im Spiel (VR)

Eine VR-Brille zeigt nur DCS, das Overlay siehst du dort nicht. DCS Theatre Control kann das Rad als Text oben im Spielbild spiegeln, nur für dein Flugzeug sichtbar:

```
ENTER ▸ Tower: ready for departure
DCS Theatre Control – Tower
   1 Ready for departure
> 2 Ready, closed pattern
   3 Initial
   ...
```

- Die erste Zeile ist der ENTER-Vorschlag.
- `>` markiert den gewählten Eintrag. In der obersten Ebene stehen die Frequenzen neben den Einträgen.
- Der Text folgt jedem Tastendruck und verschwindet beim Schließen des Rads.
- Bedienung mit denselben Tasten bzw. HOTAS wie das normale Rad. Für VR Rad-Taste und Hat auf das HOTAS legen.

| Einstellung | Standard | Werte |
|---|---|---|
| `"WheelInGame"` | `"auto"` | `"auto"` = wenn DCS im VR-Modus läuft (VR in den DCS-Optionen oder Startparameter `--force_enable_VR`), `"on"` = immer, `"off"`, `"window"` = das Rad als Bild im Spiel statt des Texts (Test, siehe unten) |

Dieselbe Wahl im Einstellungsfenster → *Funkrad im Spiel (VR)*: Text automatisch / Text immer / aus / Rad als Bild (Test).

**Das grafische Rad im Spiel (Test).** Mit `"WheelInGame": "window"` zeigt DCS selbst das Rad als Bild in der Bildschirmmitte, dasselbe Rad wie das Desktop-Overlay, anstelle des Texts. Es ist ein Fenster der DCS-Oberfläche, sollte also auch im Headset erscheinen, ohne ein weiteres Programm. Es zeigt das Rad nur an; bedient wird es mit denselben Tasten bzw. HOTAS wie bisher. DCS muss nach der Installation dieser Version gestartet worden sein. Das ist eine erste Fassung, in DCS und in VR noch nicht getestet: Erscheint nichts, steht in `dcs.log` eine Zeile, die mit `DcsTheatreControlHook: Rad-Fenster` beginnt.

**Das grafische Rad in VR (OpenKneeboard).** Die Seite `http://localhost:18600/wheel` zeigt dasselbe Rad wie das Desktop-Overlay, solange es offen ist, auf durchsichtigem Hintergrund, und nichts, solange es zu ist. In OpenKneeboard einen Tab vom Typ „Web Dashboard“ mit dieser Adresse anlegen. Bedient wird das Rad mit denselben Tasten bzw. HOTAS wie bisher. Wer es nutzt, kann *Funkrad im Spiel (VR)* auf aus stellen. Die Seite kommt vom Server des [Lagebilds](#lagebild-im-browser), `MapPort` darf also nicht 0 sein. Mit OpenKneeboard noch nicht getestet, Rückmeldungen sind willkommen.

### F10-Menü

In jeder Mission mit DCS Theatre Control bekommt jede Spielergruppe **F10 Andere → DCS Theatre Control**. Teilen sich mehrere Spieler eine Gruppe, bekommt jeder ein eigenes Untermenü mit seinem Rufzeichen. Die Menüsprache folgt deiner Wahl im Setup (Deutsch oder Englisch).

| Untermenü | Einträge |
|---|---|
| Ground | Request startup · Request taxi · Runway vacated, taxi to parking · Progressive taxi · Say again taxi · Request runway crossing · Hot brakes · Alert status · IFR clearance → *Nächster in Abflugrichtung* / bis zu 8 eigene oder neutrale Plätze, nächster zuerst |
| Tower | Ready for departure · Ready, closed pattern · Initial · Overhead · Base, gear down · Final, gear down, full stop · Base, touch and go · Going around · Closed / SFO → Request closed · Request SFO · High key · Low key, gear down · Ready, practice approach · Ready, unrestricted climb · Ready, tactical departure · Request scramble |
| Approach | Airborne (nach Start) · Inbound for landing · Inbound, pattern work · Request ILS / straight in · Flight following · Abmelden (cancel approach) · Verkehr → Traffic in sight / Negative contact · C R P · Mehr → Fahrt melden / Say again / Request higher |
| Range (nur wenn die Mission eine Range hat) | Check in · IP inbound · In hot · Off safe · Check out · Check out, hung ordnance |
| AWACS / Tanker / Center | AWACS → Check in · Picture · Bogey dope · Sort · Nächster Tanker · Vektor nächster Platz · Check out · Gefecht → Committing / Fox three / Splash / Defending / Request support / Unable / Winchester / Bingo, RTB / Say again. Tanker → Request rejoin · Visual · Observation · Pre-contact · Refuel complete · Abort · Say position · Center → Check in · Request altitude · Request direct · Leaving frequency |
| Carrier (nur wenn die Mission einen Träger hat) | Marshal check in · See you at · Initial · Commencing · Platform · Ball · Clara · Pigeons · Strike check in/out · Red Crown check in/out (nur mit eigenem Kreuzer) |
| Notfall | MAYDAY → Art · PAN PAN → Art · Spritmangel · Hung ordnance · Flameout, high key · Notfall beenden · CSAR übernehmen · CSAR Rauch/Leuchtkugel (Arten: Triebwerksausfall, Treibstoff (nur MAYDAY), Hydraulik, Gefechtsschaden, Medizinisch, Vogelschlag) |
| Allgemein | Radio check · Say again · QNH / weather · ATIS hören · Request zone transit · Prüfflug an/aus · Debriefing / Log |
| Einstellungen | Bodenpersonal an/aus · Anzeigen |

F10-Sprüche werden wie Rad-Sprüche behandelt, mit Pilotenstimme und Platzwahl. Das F10-Menü hat dieselben Gruppen, Namen und Texte wie das Rad, höchstens 9 Einträge je Ebene; *Allgemein → Platz wählen* listet die 8 nächsten eigenen oder neutralen Plätze, wie sie beim Aufbau deines Menüs lagen (Träger: das Rad nehmen oder den Namen sagen). Das Rad blendet Einträge aus, die zu deinem Flugzustand nicht passen, F10 zeigt immer alle; ein unpassender Ruf wird wie gewohnt beantwortet (z. B. *unable*).

Läuft DCS Theatre Control nicht, kommt *„DCS Theatre Control läuft nicht – Startmenü -> DCS Theatre Control starten, dann erneut senden.“*

### Tippen im Chat (Multiplayer)

In einer Multiplayer-Mission geht eine Chatnachricht, die mit `ATC>` beginnt, an DCS Theatre Control beim Host statt in den Chat. Es gehen dieselben Texte wie im Rad:

```
ATC>Ground: request taxi
ATC>Tower: ready for departure
ATC>radio check
ATC>debrief
```

Der Teil vor dem Doppelpunkt (`Ground:`, `Tower:`, `Approach:`, `AWACS:`, `Tanker:`, `Range:`, `Carrier:`) wählt den Lotsen. Ohne ihn entscheidet wie beim Sprechen der Text selbst. Der Chat ist für die Mitspieler gedacht; am Host-PC nimm das Rad oder das F10-Menü. `ATC>` im Chat als Host zu tippen ist nicht getestet.

### Text im Spiel

Jeder Lotsenspruch erscheint zusätzlich als DCS-Text:

```
>>> Kutaisi Tower (263.0): Enfield one one, Kutaisi Tower, runway two five, cleared for takeoff, wind calm.
Enfield 1-1: Kutaisi Tower, Enfield 1 1, ready for departure.
```

- **Format:** Station und Frequenz zuerst. `>>>` markiert Sprüche an deine eigene Gruppe. Deine eigenen Pilotenstimmen-Sprüche stehen mit deinem Rufzeichen da.
- **Wer ihn sieht:** nur Gruppen mit einem Spieler, der in SRS auf diese Frequenz gerastet ist. Kennt SRS deine Funkgeräte nicht, siehst du alles. Guard erreicht alle.
- **Wie lange:** mindestens 20 Sekunden, bei langen Texten länger. KI-Rottenfunk nur 6–8 Sekunden.
- **Hinweise sind nur Text, nie gesprochen:** falsche Frequenz, feindlicher Platz, „ATC: jetzt …“, Debriefing, Tanken über die DCS-Bodencrew und Ähnliches.
- **Verspätete Sprüche werden nur Text:** käme ein Spruch zu spät (mehr als 45 Sekunden in der Warteschlange, bei AWACS 20 Sekunden; bei AWACS-threat, merged, leaker und furball 12 Sekunden), siehst du ihn nur als Text. Ein AWACS-Spruch mit BRAA, der warten musste, nennt Richtung und Entfernung vom Moment des Sendens; nach einem *fox* oder *defensive* gehen 5 Sekunden lang nur dringende Sprüche raus.
- **Reihenfolge auf einer vollen Frequenz:** Notfälle und *defending* zuerst, dann die kurzen Gefechtssprüche der Flüge (*fox*, *pitbull*, *splash* …), dann AWACS-*threat*/*merged*/*leaker*/*furball*/*pop-up*, dann *commit*/*targeting* und Antworten, dann Picture, new group, faded und on station, dann übriger KI-Funk. Ein langes Picture in der Warteschlange hält ein *pitbull* nicht mehr auf.

### Stimmen, Funkklang und Sprechtempo

Die Stimmen sind Piper-Modelle im Ordner `models` der Installation (`%LOCALAPPDATA%\Programs\DCS Theatre Control\models`). Ändern in config.jsonc:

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

So funktionieren die Werte:

- **`@` setzt die Tonhöhe:** `@0.88` = tiefer, `@1.05` = höher.
- **`|` nennt mehrere Stimmen:** jede Station (etwa „Kolkhi Tower“) behält eine davon, benachbarte Plätze klingen verschieden.
- **`"random"` nimmt eine zufällige Stimme:** jede Station bekommt bei jedem Start eine der installierten Stimmen (ohne die Pilotenstimme) und behält sie, solange DCS Theatre Control läuft. Im Einstellungsfenster: *Zufällig*.
- **Fehlende Stimmen:** fehlt eine Stimmdatei, wird eine vorhandene genommen (sonst `en_US-ryan-medium`). Mehr Stimmen: huggingface.co/rhasspy/piper-voices.
- **Crew:** der Crew Chief am Parkplatz, der über deine Bordsprechanlage spricht.
- **Carrier:** nicht in der Vorlage; der Standard `"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02"` wird automatisch ergänzt.
- **`PilotVoice`:** spricht deine Rad-, F10- und Chat-Sprüche vor der Antwort. Jeder Spieler bekommt eine leicht andere Tonhöhe. `""` = aus, wie *aus* bei Einstellungsfenster → *Pilotenstimme*.

| Einstellung | Standard | Bedeutung |
|---|---|---|
| `"RadioFx"` | `true` | Funkklang an/aus. Im Gefecht kommen Sprüche schneller und klingen wie ein übersteuertes Maskenmikrofon. |
| `"RadioFxStyle"` | `"realistic"` | `"realistic"`: Kompressor und leicht übersteuerte Stimme wie der Sprachbegrenzer im Funkgerät, danach schmaler Bandpass (300–2700 Hz, je zwei Filterstufen) mit nasaler Anhebung bei 1,3 kHz, Rauschen im Band, kurzes Squelch-Rauschen am Anfang und Ende. `"classic"`: der klare Klang bis 0.23.29 (Bandpass, leises Rauschen, Squelch-Ende). `"strong"`: hart begrenzt, nasaler, schmaleres Band, das Rauschen wird leiser, während der Lotse spricht. `"extreme"`: wie strong, dazu Körnung, Knacken und leichtes Fading. Strong und extreme haben ein eigenes Band. |
| `"RadioText"` | `true` | Funksprüche auch als DCS-Text im Bild. Zahlen stehen dort als Ziffern (heading 045, 251.5, Enfield 1-1), die Stimme spricht sie weiter Ziffer für Ziffer. `false` = nur Stimme; Hinweise von DCS Theatre Control kommen weiter als Text. |
| `"Volume"` | `0.6` | Lautstärke der Lotsen in SRS (0–1). Senken, wenn die Stimmen zu laut sind. |
| `"ElevenLabsSpeed"` | `1.1` | Standard-Tempo der ElevenLabs-Stimmen ohne eigenes Tempo, unabhängig von `SpeechRate`: 1 = ElevenLabs-Normal, größer = schneller. Nur in der Config; das Tempo je Rolle steht in der Stimmentabelle (0,80 bis 1,50) und wird als `"id@1.3"` in `ElevenVoices` gespeichert. |
| `"SynthWorkers"` | `1` | Wie viele Funksprüche gleichzeitig erzeugt werden (1 bis 8). `1` = nacheinander wie bisher, richtig für Piper auf einem schwachen PC. Auf vollen Servern oder mit ElevenLabs-Stimmen 3 bis 4: eine Tower-Antwort wartet dann nicht mehr, bis ein langes AWACS-Bild fertig erzeugt ist. Auf einer Frequenz bleibt die Reihenfolge immer erhalten. Nur in der Config, wirkt nach einem Neustart. |
| `"SpeechRate"` | `0.85` | Sprechtempo: 1 = Piper-Standard, kleiner = schneller, größer = langsamer. Der Regler im Einstellungsfenster geht von 0,70 bis 1,50. Alle Stimmen sind auf dasselbe Tempo abgeglichen. |
| `"ReplyPause"` | `1.5` | Sekunden Pause zwischen zwei Sprüchen auf einer Frequenz (Pilot → Lotse → Readback). Regler im Einstellungsfenster: 0–5 s. |

Lautstärke, Tempo, Pause, Funkklang und Pilotenstimme gelten sofort nach dem Speichern im Einstellungsfenster (Startmenü → **DCS Theatre Control → Einstellungen**).

### ElevenLabs-Stimmen (optional)

Statt Piper kann eine Lotsenrolle mit einer Stimme aus deinem eigenen ElevenLabs-Konto sprechen. Standardmäßig ist das aus; ohne Schlüssel ändert sich nichts.

- **Eigenes Konto und Schlüssel:** Einen API-Schlüssel auf elevenlabs.io erstellen und im Einstellungsfenster eintragen (Seite Stimmen, Gruppe *ElevenLabs*) oder als `ElevenLabsKey` in der `config.jsonc`. Den ganzen Schlüssel (beginnt mit sk_) gleich kopieren, ElevenLabs zeigt ihn nur einmal. DCS Theatre Control nutzt den Schlüssel des PCs, auf dem es läuft, also des Mission-Hosts. Jede Installation hat ihren eigenen. Der Schlüssel braucht die Rechte *Text to Speech*, *Voices* (lesen) und *User* (lesen).
- **Stimmen wählen:** **Verbinden** lädt die Stimmen deines Kontos (auch Bibliotheksstimmen, die du hinzugefügt hast) und das Restkontingent. Je Rolle (Tower, Ground, Approach, …) eine Stimme oder *Piper (wie oben)* wählen. ▶ spricht eine Probe. In der `config.jsonc` stehen die Stimmen-IDs in `ElevenVoices`, etwa `"Tower": "idA|idB"`; mit `|` behält jede Station eine davon, wie bei `Voices`. Pilotenstimmen bleiben immer Piper.
- **Modell:** das Flash-Modell `eleven_flash_v2_5` (das schnellste ElevenLabs-Modell, in vielen Tarifen pro Zeichen günstiger als die anderen). Das Sprechtempo stellst du je Rolle in der Stimmentabelle ein (Spalte neben der Stimme, gespeichert als `"id@1.3"` in `ElevenVoices`; ohne eigenes Tempo gilt `ElevenLabsSpeed`; 1 = normal, größer = schneller; über den 1,2, die die API erlaubt, hilft DCS Theatre Control per ffmpeg nach), unabhängig von `SpeechRate`; Gefechts- und AWACS-Sprüche kommen schneller.
- **Kontingent:** Das Einstellungsfenster zeigt die verbleibenden Zeichen und das Rücksetzdatum. Bei jedem Start mit Schlüssel steht dasselbe als eine Zeile im Log.
- **Kosten:** ElevenLabs rechnet nach Zeichen ab. Der kostenlose Tarif mit 10.000 Zeichen im Monat reicht für etwa ein bis zwei Stunden Funk. Kurze feste Sätze werden während einer Sitzung zwischengespeichert.
- **Keine Mehrkosten:** DCS Theatre Control hört bei den im Tarif enthaltenen Zeichen auf und nutzt nie kostenpflichtige Zusatzzeichen. ElevenLabs wird nur genutzt, solange das Restkontingent bekannt ist (beim Start und alle 5 Minuten gelesen, mit jedem gesprochenen Text verringert). Ist das Kontingent nicht lesbar, etwa weil dem Key die Berechtigung *User (read)* fehlt, spricht Piper. Ein Text, der länger ist als der Rest, wird von Piper gesprochen; bleibt weniger als 1 % des Tarifs (mindestens 500 Zeichen), zeigt DCS Theatre Control einen Hinweis im Spiel und nutzt für den Rest der Sitzung Piper. Zusätzlich bei ElevenLabs ein Kreditlimit am API-Key setzen und die nutzungsbasierte Abrechnung im Konto aus lassen.
- **Ausweichen:** Ohne Internet spricht bei einem fehlgeschlagenen Aufruf die Piper-Stimme der Rolle. Wird der Schlüssel abgelehnt oder ist das Kontingent aufgebraucht, zeigt DCS Theatre Control einen Hinweis im Spiel und nutzt für den Rest der Sitzung Piper. Speichern im Einstellungsfenster versucht es erneut.
- **Datenschutz:** Der Text des Funkspruchs geht an ElevenLabs. Der Schlüssel wird aus dem Diagnose-Zip und aus den Logs entfernt.

### Höhenmesser-Einstellung: hPa oder inHg

Lotsen nennen die Höhenmessereinstellung in der Einheit deines Flugzeugs:

- **inHg:** *„altimeter two niner niner two“* für westliche Typen: F-14, F/A-18, F-16, F-15, F-4E, F-5, F-86, F-117, A-10, AV-8B, A-4, A-6, T-45, S-3, E-2, E-3, C-130, C-17, KC-135, B-1, B-52, AH-64, UH-1, UH-60, OH-58, CH-47, P-51/TF-51, P-47, F4U, Christen Eagle.
- **hPa:** *„QNH one zero one three“* für alle anderen (MiG, Su, Mirage, Viggen, JF-17, Ka, Mi, britische und deutsche Warbirds …).
- **ATIS** geht an alle und nennt deshalb beides: *„QNH one zero one three, altimeter two niner niner two“*.

| Einstellung | Standard | Werte |
|---|---|---|
| `"AltimeterUnit"` | `"auto"` | `"auto"` (nach Flugzeugtyp; ATIS nennt beides), `"hpa"`, `"inhg"` (alle Sprüche und die ATIS nur in dieser Einheit) |

Dieselbe Wahl im Einstellungsfenster → *Höhenmesser-Einstellung*: automatisch (nach Flugzeugtyp) / hPa (QNH) / inHg (altimeter).

### Bahnbefeuerung

DCS schaltet die Befeuerung eines Platzes erst ein, wenn jemand dessen eingebauten DCS-Lotsen anfunkt. Das erledigt DCS Theatre Control im Hintergrund, indem es kurz das DCS-Funkmenü bedient. Du musst den DCS-Lotsen nicht selbst rufen.

**Wann es passiert:**

- Du bist Missions-Host (oder fliegst allein) und arbeitest in DCS Theatre Control mit einem Platz.
- Du bist innerhalb von 20 NM um diesen Platz und im Anflug (Approach, Initial, Platzrunde, Landefreigabe) oder am Boden beim Rollen zum Start oder am Rollhalt.
- Es ist Dämmerung oder Nacht (Sonne tiefer als 6° über dem Horizont) oder IFR-Wetter.
- Höchstens einmal alle 15 Minuten je Platz und Lage.

**Andere Spieler (neu, auf einem Server noch nicht bestätigt):** Für jeden Spieler, für den dieser PC keine Tasten drücken kann (andere Spieler im Multiplayer, jeder Spieler auf einem Dedicated Server), lässt DCS Theatre Control stattdessen den Server denselben Ruf direkt senden: *Inbound* in der Luft, *Request startup* am Boden, vom Flugzeug des Spielers an den Platz. Dafür braucht es keine Funkmenü-Taste und kein Easy Communication. Jedes Senden hinterlässt eine Zeile in der `dcs.log` des Servers (`DcsTheatreControlHook: Befeuerung ...` oder den Fehler).

**Wann nicht:**

- Ein DCS-Lotsendialog ist schon offen, etwa nach einem Heißstart auf der Bahn.
- DCS „Easy Communication“ ist aus (siehe Easy Communication unten).
- Der Platz ist nicht unter den 10 Einträgen, die das DCS-Menü zeigt.

| Einstellung | Standard | Werte |
|---|---|---|
| `"RunwayLights"` | `"silent"` | `"silent"` = Licht an, der DCS-Lotse bleibt stumm. `"dcs"` = die Antwort des DCS-Lotsen ist 15 Sekunden hörbar. `"off"` = nie. |
| `"CommsKey"` | `43` | DCS-Funkmenü-Taste als Scancode (43 = `\` auf US-Tastaturen, `#` auf deutschen). `0` = aus. Diese Taste bedient auch das DCS-Tankermenü. |

Die Befeuerung gibt es auch im Einstellungsfenster → *Bahnbefeuerung (nachts)*: stumm / mit DCS-Lotse (hörbar) / aus. Sie gilt ab dem nächsten Start von DCS Theatre Control.

## Flugplatz-ATC

DCS Theatre Control stellt an jedem Platz der Karte ATIS, Ground, Tower, Approach und Departure. Es nutzt nur Einheiten, die schon in der Mission sind, und spawnt nie Flugzeuge. Dieses Kapitel deckt den Platzbetrieb vom Anlassen bis zum Parken ab.

### Plätze, Rufnamen und Frequenzen

**Welche Plätze ATC haben**

- **Jede Karte, jeder Platz mit Bahn.** Bahnen, Platzhöhe und Parkplätze kommen live aus DCS. Auf der Karte Kaukasus nutzen alle Plätze zusätzlich die DCS-Kneeboard-Karten: CRPs, Rollwege, benannte Warteplätze, Vorfelder, Seite und Höhe der Platzrunde und INITIAL je Bahn (nur Tbilisi-Lochini hat dort bloß Rollwege). Das Kneeboard hat dafür die Seite „ATC-3b-Platzrunden“. Andere Karten nutzen ein generisches Verfahren aus dem Gelände.
- **Nur eigene und neutrale Plätze antworten.** Ein feindlicher Platz schweigt. Stattdessen kommt ein Texthinweis mit dem nächsten eigenen Platz als missweisende Peilung und Entfernung, etwa `Senaki-Kolkhi 270/35 NM`. Wird ein Platz während deines Anflugs erobert, schickt Approach dich zum nächsten eigenen Platz („Kutaisi is closed, divert Senaki …“).
- **Stationsnamen** kommen aus den Funkdaten der Karte. Senaki-Kolkhi ist zum Beispiel „Kolkhi Tower“, Kutaisi „Kutaisi Tower“. Bindestriche in Platznamen werden als Leerzeichen gesprochen.

**Frequenzen**

- **Jeder Platz hat seine eigene Frequenz.** DCS Theatre Control liest UHF und VHF jedes Platzes von der DCS-Karte. Ground, Tower und Approach teilen sich diese Frequenzen, wie in DCS. Geben die Kartendateien einem Platz nur eine VHF-Frequenz (fast die ganze Karte Persischer Golf), kommt die UHF-Frequenz dazu, die DCS in F10-Karte und Briefing zeigt; so erreichen auch Flugzeuge nur mit UHF wie F-5E und F-4E den Platz. Plätze ganz ohne DCS-Frequenz nutzen die Lotsenfrequenzen aus `config.jsonc` (siehe unten).
  - Weil sie sich die Frequenz teilen, nennt eine Übergabe keine neue Frequenz: „contact Kutaisi Tower“.
  - Rufst du den falschen Lotsen, antwortet der richtige auf derselben Frequenz.
- **ATIS** sendet auf eigener Frequenz, Standard 263.5 (siehe [ATIS](#atis)).

| Lotse | Frequenz | Zuständig für |
|---|---|---|
| ATIS | `Frequencies.ATIS` (263.5) oder je Platz | Bahn, Wind, Sicht, Wolken, Temperatur, QNH und Altimeter, Kennbuchstabe. Dauersendung |
| Ground | Platzfrequenz | Anlassen, IFR-Freigabe, Rollen zum Start, Rollen zum Parkplatz |
| Tower | Platzfrequenz | Aufrollen, Start, Platzrunde, Landung, Zonenwache |
| Approach | Platzfrequenz | Radarführung, Warteschleife, Instrumentenanflüge, Abflug-Check-in, Flight Following, Zonendurchflug |
| Departure | Wie Approach, sofern nicht eigens gesetzt | Approach nach der Übergabe vom Tower (siehe unten) |

**Wenn die Karte keine Frequenzdaten hat**

Findet DCS Theatre Control deine DCS-Installation oder die Funkdaten der Karte nicht, nimmt es die Lotsenfrequenzen aus `config.jsonc`:

```jsonc
"Frequencies": { "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5, ... }
```

Diese gelten dann für jeden Platz gleich. Übergaben nennen dann die Frequenz: „contact Kutaisi Tower two six five decimal zero“.

**Eigene Frequenzen je Platz**

In `frequencies.jsonc` kannst du einem Platz für jeden Lotsen (ATIS, Ground, Tower, Departure, Approach) eine eigene Frequenz geben, zum Beispiel die echten. Ein Ruf auf so einer Frequenz geht immer an diesen Lotsen, egal was du sagst. Auf der Kartenfrequenz entscheidet weiter der Inhalt. Mit einem `Departure`-Eintrag übergibt Tower mit „contact Nellis Departure two seven three decimal five five“. Änderungen gelten sofort nach dem Speichern. Format und alle Regeln unter [Eigene Frequenzen je Platz](#eigene-frequenzen-je-platz).

**Mit welchem Platz du sprichst**

DCS Theatre Control wählt den Platz in dieser Reihenfolge:

1. Der Platz, den du nennst: „Batumi Tower, Enfield 1-1, …“. Ein Name nach „contact …“ zählt nicht.
2. Der Platz, den du im Funkrad unter **Allgemein → Platz wählen** gewählt hast. Die Wahl gilt bis zur Landung.
3. Der Platz, auf dessen Frequenz dein SRS-Funkgerät gerastet ist. Ein gerade neu gerasteter Platz hat Vorrang.
4. Der Platz, mit dem du schon arbeitest. Nach dem Abflug bis zur Abmeldung, höchstens 25 NM.
5. Der nächste eigene oder neutrale Platz.

Über SRS hört DCS Theatre Control auf den Frequenzen deines aktuellen Platzes und der zwei nächsten mit.

**Falsche Station gerufen**

- **Andere Frequenz** (nur, wenn die Lotsen getrennte Frequenzen haben, siehe oben): die Station sagt dir, wohin. „Enfield one one, Kutaisi Tower, contact Kutaisi Ground two six four decimal five.“
- **Anderer Platz auf dieser Frequenz:** „Enfield one one, this is Kolkhi Tower, you are on Senaki Kolkhi frequency, contact Kutaisi Tower one three four decimal zero.“

### Funk-Grundlagen

- **Format:** Station, dein Rufzeichen, Nachricht. „Kutaisi Ground, Enfield 1-1, request startup.“
- **Dein Rufzeichen** kommt aus deinem DCS-Slot oder aus `MyCallsign` in den Einstellungen.
- **Rotten:** Spieler derselben Gruppe im Verband werden als Rotte angesprochen („Enfield one one flight“). Freigaben gelten für die ganze Rotte.
- **KI-Verkehr am Platz:** KI-Flugzeuge und -Hubschrauber deiner Seite, deren Missionsroute an einem Platz beginnt oder mit einer Landung dort endet, funken mit Ground, Tower und Approach auf der Frequenz dieses Platzes: Rollanfrage, sobald sie losrollen, Startfreigabe, „inbound for landing“, Landefreigabe, Rollen zum Abstellplatz. Hubschrauber bekommen „air taxi“ und „cleared for takeoff from present position“ und landen ohne Bahn. DCS Theatre Control spricht nur für sie. Sie fliegen ihre Route aus dem Missionseditor und werden weder gestartet noch in die Warteschleife geschickt. Du hörst sie, wenn sie nah bei dir oder in der Landefolge direkt vor oder hinter dir sind, oder wenn du die Platzfrequenz in SRS eingestellt hast und höchstens 50 NM entfernt bist. Bei einem MAYDAY am Platz schweigen sie. Die Pilotenseite dieser Rufe folgt `"AiChatter"` (Standard `true`).
- **Readbacks, „say again“, „confirm“, Radio Check und „unable“** gehen bei jedem Lotsen gleich: siehe [Grundlegende Phrasen](#grundlegende-phrasen).
- **Wie du sendest** (SRS, Sprechtaste, Funkrad, F10, Chat): siehe [Wege zu funken](#wege-zu-funken).

### ATIS

Die ATIS sendet dauerhaft für jeden Platz mit einem Spieler im Umkreis von 40 NM. Teilen sich mehrere Plätze eine ATIS-Frequenz, wechseln sie sich ab. Das Wetter kommt aus der Mission.

Ändert sich die Meldung während der Spracherzeugung, verwirft die Dauersendung die überholte Aufnahme. Das gilt auch dann, wenn der Kennbuchstabe gleich bleibt. Mehrere ATIS-Frequenzen eines Platzes können denselben aktuellen Wetterbericht senden.

> **ATIS:** Kutaisi information Alpha, time zero eight zero zero Zulu. Runway two five in use, left hand pattern, 2000 feet. Wind two four zero degrees, eight knots. Visibility one zero kilometers or more, sky clear. Temperature one five. QNH one zero one three, altimeter two niner niner two. Tower one three four decimal zero, UHF two six three decimal zero. Advise on initial contact you have information Alpha.

- **Wolken** werden als Wolkenuntergrenze über dem Platz genannt („clouds 2500 feet“). **Wind** ist missweisend, unter 3 kt „wind calm“.
- **Höhenmessereinstellung:** die ATIS nennt QNH (hPa) und Altimeter (inHg). Lotsen nennen die passende für dein Flugzeug (siehe [Höhenmesser-Einstellung](#höhenmesser-einstellung-hpa-oder-inhg)).
- **Instrumentenwetter:** die ATIS ergänzt „Instrument conditions, expect vectors for ILS approach runway two five, localizer …“. Ohne ILS heißt es „P A R approach“. Wenn das Gelände es verlangt, kann es die Gegenbahn oder ein Circling sein.
- **Neuer Buchstabe:** der Buchstabe wechselt, wenn sich Bahn, Wind, QNH oder Sicht um eine Stufe ändern, oder zur vollen Missionsstunde. Alle am Platz (am Boden oder innerhalb 20 NM) hören: „Attention all aircraft, Kutaisi information Bravo now current, QNH …“.
- **ATIS melden:** den Buchstaben beim Erstanruf nennen („information Alpha“, „with Alpha“, „have Alpha“). Ohne oder mit altem Buchstaben ergänzt der Lotse „Information Bravo is current“ plus Bahn und QNH.
- **Auf Abruf:** Rad/F10 **Allgemein → ATIS hören** spielt die ATIS sofort ab.
- **Abschalten:** `"Atis": false`.

### Bahnwahl

- **Wind bis 3,5 m/s (etwa 7 kt):** die DCS-Hauptbahn ist aktiv. Nutzen KI-Flugzeuge bei schwachem Wind die Gegenrichtung, folgt DCS Theatre Control ihnen. Lande- und Startrichtung lernt DCS Theatre Control getrennt: landet die KI an einem Ende der Bahn und startet am anderen (Nellis: Landung 21, Start 03), macht DCS Theatre Control es genauso, und das ATIS nennt beide.
- **Stärkerer Wind:** die Bahn mit dem meisten Gegenwind. So landet auch die DCS-KI.
- **Parallelbahnen** heißen nach Lage L/R/C, etwa 30L/30R. Landungen gehen auf die Seite der Hauptbahn.
- **Wann die Bahn wechselt:** nur, solange du parkst oder nicht mit dem Platz arbeitest. Ein laufendes Verfahren behält seine Bahn.
- **Bahn anfordern:** „request runway 07“ oder „runway 30 left“. Am Boden mit Anlass-, Roll- oder Freigabeanfrage, in der Luft im Anflug. Du bekommst sie bei höchstens 10 kt Rückenwind:
  - Ground: „runway zero seven approved, …“
  - In der Luft: „runway zero seven approved“, Approach plant die Führung neu.
  - Mehr Rückenwind: „Unable runway zero seven, tailwind one two knots, runway two five in use.“
  - Eine Bahnanfrage für den Abflug gilt nicht für die Landung.
- **Platzrundenrichtung:**
  - Kaukasus (Plätze mit Karte): Seite und Richtung laut DCS-Karte, etwa Kutaisi südlich der Bahn (Bahn 07 rechts, Bahn 25 links). Alle Plätze stehen im Kneeboard auf „ATC-3b-Platzrunden“.
  - Sonst: links, außer das Gelände links ist mehr als 300 ft höher als rechts.
  - Lässt das Gelände gar keine Platzrunde zu (etwa Khasab), gibt es nur Geradeaus-Anflüge.

### NOTAMs

Plätze können NOTAMs haben. Die ATIS liest sie vor „Advise on initial contact“ vor, die Lotsen richten sich danach.

- **Zufällige NOTAMs:** mit **Einstellungen → Zufällige NOTAMs** (`"RandomNotams": true`, Standard aus) hat ein Platz höchstens ein NOTAM pro Tag. Es bleibt den ganzen Tag gleich, auch nach einem Neustart. Mögliche NOTAMs:
  - **ILS außer Betrieb:** „ILS runway two five unserviceable“. Bei Instrumentenwetter führt Approach dich auf einen PAR-Anflug, sonst bekommst du einen Geradeaus- oder Sichtanflug.
  - **Parallelbahn gesperrt:** „runway three zero right, one two left closed“. Gesperrt wird nur die Bahn, die die DCS-KI nicht benutzt. Fragst du danach: „Unable runway three zero right, runway closed, …“.
  - **Vogelschlaggefahr:** „caution, bird activity in the vicinity of the airfield“.
- **Eigene NOTAMs:** je Platz in der `config.jsonc`, zum Beispiel `"Notams": { "Kutaisi": ["ILS 25 unserviceable", "taxiway B closed"] }`.
  - `runway 07 closed` (oder `rwy 07/25 clsd`) sperrt die Bahn in beiden Richtungen, die Bahnwahl überspringt sie. Bleibt keine Bahn offen, gilt die Sperre für die Bahnwahl nicht. Die DCS-KI kennt keine NOTAMs und landet weiter dort, wohin DCS sie schickt.
  - `ILS 25 unserviceable` (oder `u/s`) schaltet das ILS ab.
  - Anderer Text wird so vorgelesen, wie er dasteht.
- Ein neues NOTAM gibt der ATIS eine neue Kennung. Im atc-log stehen die NOTAMs als `[NOTAM]`-Zeilen.

### Wetter: VFR und IFR

**IFR-Bedingungen**

Der Platz ist **IFR**, wenn die Missionssicht unter 5 km oder die Wolkenuntergrenze unter 600 m (etwa 2000 ft) über NN liegt. Unter IFR:

- Kein Initial und kein Overhead. „initial“ bekommt „negative, field is I F R. Expect vectors for ILS approach runway two five, localizer …, report inbound to Kutaisi Approach.“ „overhead“ bekommt „negative, field is I F R, no overhead.“
- Approach führt dich auf ein **ILS**, wenn die Bahn eins hat, sonst auf einen **PAR**-Anflug mit Gleitweg-Ansagen. Flugzeuge ohne ILS-Empfänger (F/A-18, F-14, AV-8B, F-5E, F-86, MiG-15/19, Warbirds) bekommen statt des ILS einen PAR-Anflug (VFR: Geradeausanflug).
- „cancel IFR“, „VFR“ und „request visual approach“ werden abgelehnt.
- Touch-and-go und Low Approach werden radargeführte Instrumentenrunden.

**Schlechtes Wetter beim Erstanruf**

Liegt die Sicht unter 5 km oder die Wolkenuntergrenze unter 1000 ft, ergänzt der Lotse beim Erstanruf: „Visibility 3 kilometers, ceiling 800 feet.“ Unter 550 m Sicht oder 200 ft Untergrenze zusätzlich „Say intentions.“

**Standardmäßig geradeaus**

**Nachts** (Sonne mehr als 6° unter dem Horizont) und für Typen ohne Overhead Break gibt „inbound“ einen Geradeaus- oder Instrumentenanflug. Das sind C-130/C-17, C-47, An-/Il-/Tu-, B-1/B-52, KC-Tanker, E-2/E-3 und S-3. Mit „overhead“, „VFR“ oder „cancel IFR“ gibt es trotzdem den Overhead Break. („request visual approach“ gibt einen Sichtanflug geradeaus.)

**Hubschrauber** fliegen keine Platzrunde an der Bahn. Auf „inbound for landing“ kommt *„proceed direct to the field, report two miles“*, danach *„wind calm, cleared to land at the ramp“*. Die Freigabe kommt bei zwei Meilen auch ohne Meldung und sofort, wenn du innerhalb von 5 NM rufst. Du stehst nicht in der Landereihenfolge und niemand sagt dir, die Bahn zu verlassen. Am Boden bei Ground *„air taxi to parking“* anfragen oder dort abstellen, wo du stehst. Zum Start vom Abstellplatz oder aus dem Air Taxi *„Tower, ready for departure“* oder *„request takeoff from present position“* sagen, Start- oder Rollanfrage sind nicht nötig: Tower prüft Bahn und Endanflug auf Verkehr und gibt *„cleared for takeoff from present position“*, sonst *„hold position, traffic ...“*, und die Freigabe folgt von selbst. Für einen Anflug auf die Bahn oder Platzrunden die Bahn oder den Anflug nennen („inbound for landing runway 25“, „request straight in“, „touch and go“). Bei Instrumentenwetter und im Notfall wird ein Hubschrauber wie ein Flugzeug geführt.

### Ground

Alle Ground-Anfragen gehen nur innerhalb von 5 km um den Platz. Weiter weg kommt der Hinweis, nach dem Start Approach zu rufen.

#### Anlassen

> **Du:** Kutaisi Ground, Enfield 1-1, request startup, information Alpha.  
> **Ground:** Enfield one one, Kutaisi Ground, start up approved. Report ready to taxi.

Nennst du beim ersten Anruf den aktuellen ATIS-Buchstaben nicht, ergänzt Ground: „Information Alpha is current, runway two five in use, QNH one zero one three.“

Als Anlassanfrage zählen: „request startup“, „start up“, „request engine start“, „ready to start“. „Engines started“ nicht.

#### IFR-Freigabe

> **Du:** Kutaisi Ground, Enfield 1-1, request IFR clearance to Batumi.  
> **Ground:** Enfield one one, Kutaisi Ground, cleared to Batumi airport via radar vectors, after departure fly runway heading, climb and maintain 3000, expect flight level one five zero ten minutes after departure, departure Kutaisi Approach, squawk four two one six.  
> **Du:** Cleared to Batumi, runway heading, 3000 feet, squawk 4216, Enfield 1-1.  
> **Ground:** Enfield one one, readback correct.

- **Freigabegrenze:** ohne Ziel der nächste eigene Platz in Abflugrichtung. Das F10-Menü **Ground → IFR clearance** listet Plätze nach Entfernung.
- **Reiseflughöhe** nach Halbkreisregel: FL150 ostwärts, 14.000 ft westwärts. Ein Ziel näher als 40 NM bekommt eine niedrige Höhe. Nie unter Gelände plus 2000 ft.
- **Ziel per ICAO-Code:** „request IFR clearance to Uniform Golf Sierra Bravo“ (oder „UGSB“) geht wie der Name, für Namen, die die Spracherkennung falsch versteht. Die Kaukasus-Plätze haben ihren Code eingebaut; auf anderen Karten trägst du `"icao": "ETMN"` in den Eintrag des Platzes in einer Kartendatei ein (siehe [Eigene Platzverfahren](#eigene-platzverfahren-chartsjsonc)).
- **Abflug aus der Kartendatei:** „request IFR clearance, Dream departure“ nimmt den Abflug in die Freigabe auf („cleared to Dream via the Dream departure, climb and maintain …“; der letzte Punkt des Abflugs ist das Freigabeende, mit genanntem Flugplatz bleibt es „cleared to Creech airport via radar vectors, after departure fly the Dream departure …“) und merkt ihn für die Startfreigabe, wie bei „request taxi, Dream departure“.
- **Range als Ziel:** „request clearance to Three Lakes Range, FYTTR departure“ macht die Range zum Freigabeende: „cleared to Three Lakes Range via the FYTTR departure, climb and maintain …“, ohne Abflug „cleared to Three Lakes Range via radar vectors, after departure fly runway heading, …“. Nach dem Start lenkt Departure dich zur Range. Sag den Zonennamen wie in der Mission oder ihr Rufzeichen mit „range“ („Dogbone Range“ für die Zone „R-62A Dogbone Range“). Die Range ist eine Triggerzone mit dem Wort Range im Namen, siehe [Range](#range). Ein genannter Flugplatz geht vor.
- **Feindliches Ziel:** „unable clearance to …, say alternate destination.“
- **Readback-Prüfung:** geprüft wird nur der Squawk im Readback („squawk 4216“).
- **Eigene Departure-Frequenz:** hat der Platz eine in `frequencies.jsonc`, sagt die Freigabe „departure frequency two seven three decimal five five“ statt „departure Kutaisi Approach“.
- **In der Luft:** „request IFR to Senaki“ gibt eine IFR-Freigabe von Approach.

#### Rollen zum Start

> **Du:** Kutaisi Ground, Enfield 1-1, request taxi, departure west.  
> **Ground:** Enfield one one, Kutaisi Ground, taxi to holding point runway two five via November, Delta. Squawk four two one six. Hold short runway two five, report ready for departure.

- **Route:** nur Kutaisi nennt Rollwege. Andere Plätze sagen „taxi to holding point runway two five“.
- **QNH:** nur beim ersten Anruf und nur ohne ATIS-Buchstaben. „request startup and taxi“ beantwortet beides auf einmal.
- **Squawk:** ein VFR-Squawk kommt mit der Rollfreigabe. Mit IFR-Freigabe hast du schon einen.
- **Eigene Tower-Frequenz:** „Hold short runway two five, contact Kutaisi Tower … when ready for departure.“
- **Progressive Taxi:** beim Rollen wiederholt „request progressive taxi“ die Rollroute. Hat DCS für den Platz ein Rollnetz (alle Kaukasus-Plätze), gibt Ground keine Uhrzeit-Richtungen, sondern meldet nur „wrong way, turn around“ mit der Route, wenn du dich vom Ziel wegbewegst, und fragt nach 90 Sekunden Stillstand auf dem Rollweg „say intentions, do you require assistance?“. Ohne Rollnetz kommen Richtungsangaben wie „holding point runway two five at your 2 o'clock, 450 meters“, erneuert bei jeder Halbierung der Entfernung, zum Schluss „…, hold short of runway two five“.

**Warnungen am Boden**

| Lage | Ground bzw. Tower sagt |
|---|---|
| Losrollen vom Parkplatz ohne Rollfreigabe (schneller als 5 kt, mehr als 100 m) | „hold position, say intentions.“ |
| Du verlässt den Rollweg zum Warteplatz deutlich (mehr als 75 m für 10 s) oder rollst über den Warteplatz auf die Bahn zu (nur mit DCS-Rollnetz und benanntem Warteplatz) | „hold position, say intentions.“ (einmal je Rollfreigabe) |
| Schneller als 30 kt auf dem Rollweg | „reduce taxi speed.“ |
| Kreuzender oder entgegenkommender Verkehr mit Vorfahrt (rechts vor links; der KI lässt du immer den Vortritt) | „hold position, give way to the Hornet on your right.“ … später: „continue taxi.“ |
| Verkehr voraus in gleicher Richtung | „follow the Viper ahead.“ |
| „ready“ vor der Rollfreigabe | „negative, you are not cleared to taxi. Request taxi.“ |
| „ready“ noch während des Rollens | „negative, you are not at the holding point. Continue taxi to holding point runway two five …, report ready for departure.“ |

#### Nach der Landung: Rollen zum Parkplatz

> **Tower:** Enfield one one, welcome to Kutaisi. Vacate right via Alpha or Bravo. Report vacated.  
> **Du:** Kutaisi Ground, Enfield 1-1, runway vacated, request taxi to parking.  
> **Ground:** Enfield one one, taxi to Ramp North via November, parking spot one two, at your 2 o'clock, 350 meters.

- **Abrollanweisung:** an Plätzen ohne Karte „Vacate runway when able“. Mit eigener Ground-Frequenz: „Contact Kutaisi Ground … when vacated.“
- **Verkehr hinter dir:** ist innerhalb 3 NM jemand im Endanflug hinter dir, ergänzt Tower „Expedite vacating, traffic F-16 on 2 mile final.“
- **Zu früh gefragt:** fragst du noch auf der Bahn nach Rollen, kommt „report runway vacated.“
- **Kein Anruf:** rufst du 30 s nach dem Abrollen nicht, erinnert Tower einmal: „contact Kutaisi Ground.“
- **Parkplatz:** dein eigener, wenn frei, sonst der nächste freie. Plätze anderer Spieler werden übersprungen. Ground gibt die Richtung einmal und erneut nur, wenn du abdriftest (oder mit „progressive“ bei jeder Halbierung der Entfernung).
- **Nur Rampe:** Mit `"AssignParkingSpot": false` in der `config.jsonc` nennt Ground nur die Rampe aus der `charts.jsonc` („taxi to Ramp West via Alpha“), und du parkst darauf, wo du willst. Plätze ohne benannte Rampe bekommen weiter einen Parkplatz. Nur für einen einzelnen Platz: `"ramp_only": true` in seinem `ground`-Abschnitt der `charts.jsonc`.
- **Auf deinem Platz:** „you are on your parking position, shut down at your discretion.“
- **Wann du als geparkt giltst:** nach 30 s Stillstand auf dem Vorfeld oder wenn du auf einem Parkplatz die Triebwerke abstellst. Das beendet den Flug und schreibt das Debriefing. Hat Ground dir einen Parkplatz genannt, zählt der Stillstand nur im Umkreis von 100 m um diesen Platz und erst nach der Rollfreigabe. Woanders geparkt, zum Beispiel auf dem Vorfeld deiner Staffel: melde „Nellis Ground, Enfield 1-1, at parking, shutting down“, Ground antwortet „roger“, und der Flug endet dort.

### Tower: Abflug

#### Startbereit

> **Du:** Kutaisi Tower, Enfield 1-1, holding short runway 25, ready for departure.  
> **Tower:** Enfield one one, after departure exit via C R P west, not above 2200 until leaving the control zone, runway two five, wind two four zero degrees, eight knots, cleared for takeoff.

Du kannst „ready“, „ready for departure“, „holding short“ oder „holding point“ sagen. Du musst innerhalb von 700 m vor der Schwelle oder auf einer Bahn sein.

**Varianten der Startfreigabe**

| Dein Plan | Teil nach dem Start |
|---|---|
| VFR, Platz mit Karte | „exit via C R P west, not above 2200 until leaving the control zone“. Der CRP ist der, den du genannt hast; ohne Angabe nimmt der Tower den Standard-CRP der Bahn (Kutaisi: Bahn 25 → West, 07 → Ost). Hinweise der Karte kommen dazu, etwa „stay exactly on track, restricted area UR-R one five two“ beim Ausflug Abinsk in Krymsk |
| VFR mit Richtung, andere Plätze („request taxi, departure north“) | „leave the control zone northbound, not above …“ |
| VFR ohne Richtung, andere Plätze | „own navigation, not above … until leaving the control zone“ |
| IFR-Freigabe | „fly runway heading, climb and maintain 3000“ |
| Platzrunde („ready for departure, closed pattern“) | „runway two five, wind …, cleared for takeoff, left closed traffic approved, report base.“ |
| Übungsanflüge bei Instrumentenwetter („ready for departure, practice approach“) | „after departure fly runway heading, climb and maintain 3000, …, cleared for takeoff“, nach dem Abheben „contact Approach“, nach „airborne, climbing“ Radarführung. Reines „closed pattern“: „closed traffic not approved, I F R conditions.“ |

**Wenn Tower dich warten lässt**

| Lage | Tower sagt | Was dann passiert |
|---|---|---|
| Landender Verkehr innerhalb 4 NM | „hold short runway two five, traffic Hornet on 3 mile final.“ | Tower gibt dich **automatisch** frei, sobald der Verkehr weiter als 4 NM ist, oder nach 3 min, wenn er weiter als 2,5 NM ist |
| Flugzeug rollt auf der Bahn, niemand im Endanflug | „runway two five, line up and wait, traffic on the runway.“ | Automatische Freigabe, wenn die Bahn frei ist. Mit Verkehr im Endanflug 2,5–6 NM: „cleared for immediate takeoff, traffic …“ |
| Landender Gegenverkehr | „hold short runway two five, opposite direction traffic, … runway zero seven.“ | Automatische Freigabe, wenn frei |
| Anderes Flugzeug schon freigegeben oder aufgerollt | „hold short runway two five, number 2 for departure.“ | Automatische Freigabe, wenn frei |
| MAYDAY-Verkehr innerhalb 15 NM | „hold short runway two five, emergency traffic inbound.“ | Automatische Freigabe, wenn frei |

Du musst nicht erneut rufen. Tower ruft dich.

**Was einen Start aufhebt oder stoppt**

| Lage | Tower sagt |
|---|---|
| Vor dem Startlauf (unter 30 kt): Verkehr rollt auf die Bahn, ein Landender ist innerhalb 1,5 NM oder Gegenverkehr innerhalb 4 NM | „hold position, cancel takeoff clearance, traffic on the runway.“ |
| Du rollst 30 s vom Rollhalt weg | „takeoff clearance cancelled, contact Kutaisi Ground.“ |
| Du sagst „abort“, „rejecting“, „stopping“ oder „cancel takeoff“ | „roger. Vacate … Report ready for departure.“ |
| Du rollst ohne Freigabe auf eine Bahn | „hold position! You are not cleared onto runway two five.“ (Verstoß) |
| Startlauf ohne Freigabe (über 30 kt; nach „line up and wait“ über 40 kt) | „stop immediately, I say again, stop immediately! You are not cleared for takeoff.“ (Verstoß) |
| In der Luft ohne Freigabe | „you departed without takeoff clearance. Report intentions.“ (Verstoß) |

**Spawn auf der Bahn**

Spawnst du auf der Bahn, giltst du als aufgerollt und wartend. Mit „ready for departure“ bekommst du die Freigabe; ohne diese Meldung gibt Tower sie nie, egal wie lange du wartest. Beginnst du den Startlauf ohne Freigabe, kommt über 40 kt „stop immediately, … You are not cleared for takeoff.“ und ein Verstoß (siehe [Meldepflicht](#meldepflicht)).

**Wirbelschleppen**

Ist ein schweres Flugzeug (KC-135, KC-10, E-3, A-50, Il-76/78, C-17, C-5, B-52, B-1B, Tu-95/142/160, An-124, KJ-2000) gerade auf derselben Bahnachse gestartet oder gelandet oder vor dir im Endanflug, ergänzt Tower „Caution wake turbulence.“

#### Übergabe und Departure-Check-in

Bei etwa 500 ft über dem Platz übergibt Tower an Departure (Approach oder die eigene Departure-Frequenz des Platzes):

> **Tower:** Enfield one one, contact Kutaisi Approach.  
> **Du:** Kutaisi Approach, Enfield 1-1, airborne, passing 1500.  
> **Approach:** Enfield one one, Kutaisi Approach, radar contact, 3 miles west of the field. Resume own navigation, maintain VFR.

- **Check-in-Sprüche:** „airborne“, „passing …“, „climbing …“, „departed“, „out of …“, „with you“ oder nur Station und Rufzeichen.
- **Noch kein Squawk:** Approach gibt erst „squawk …“, ein paar Sekunden später „radar contact“.
- **IFR:** „radar contact, … Fly heading 280, climb and maintain flight level one five zero.“
- **VFR noch in der Zone:** „Continue as cleared, report leaving the control zone.“ Sagst du dann „leaving the control zone“, kommt „roger, resume own navigation, squawk 7000, frequency change approved. Good day.“
- **Ohne Check-in:** Approach identifiziert dich nicht von selbst. 60 s nach der Übergabe, am Zonenrand oder am Ausflug-CRP erinnert dich Tower einmal: „contact Kutaisi Approach now“ (mit Frequenz, wenn sie sich von deiner unterscheidet; mit eigener Departure-Frequenz „contact Kutaisi Departure now, two seven three decimal five five“). 60 s später: „no contact with Kutaisi Approach, radar service not provided“ (VFR: dazu „squawk 7000, frequency change approved“; IFR: Verstoß). Siehe [Meldepflicht](#meldepflicht).
- **Zone vor der Übergabe verlassen** (etwa bei einem tiefen Abflug): „leaving control zone, squawk 7000, frequency change approved. Good day.“
- **VFR, nach „report leaving the control zone“:** meldest du nicht, kommt am Zonenrand oder am Ausflug-CRP „report leaving the control zone.“ 1 NM außerhalb der Zone (frühestens 30 s später): „I show you clear of the zone, radar service terminated, resume own navigation, squawk 7000, frequency change approved. Good day.“ und ein Verstoß.
- **15 NM vom Platz:** Departure meldet dich ab: „radar service terminated, squawk 7000, frequency change approved.“
  - IFR zu einem anderen Platz: stattdessen Übergabe an dessen Approach: „contact Batumi Approach …“
  - Mit eigenem AWACS in der Mission: „contact Overlord …“

**Anfragen im Abflug**

- **Höhe:** „request higher“ oder „request 8000 feet“. Approach: „climb and maintain …“ oder „unable, traffic“ / „unable, minimum altitude …“.
- **Kurs:** „request heading 270“ bekommt „fly heading two seven zero, approved.“
- **Direkt:** „request direct Batumi“ bekommt „cleared direct Batumi, turn left heading …, 45 miles.“

### Tower: Ankunft

#### Overhead Break: Initial und Break

Approach führt dich zum **Initial**: etwa 2 NM (4000 m) vor der Schwelle auf der verlängerten Mittellinie, in Platzrundenhöhe. Die Platzrundenhöhe ist Platzhöhe plus 1500 ft, auf 100 ft gerundet; in Kutaisi 2000 ft. Dann übergibt Approach an Tower:

> **Approach:** Enfield one one, turn left heading two five zero, on course, 6 miles from initial, maintain 2000, contact Kutaisi Tower, report initial for overhead break.  
> **Du:** Kutaisi Tower, Enfield 1-1, initial runway 25.  
> **Tower:** Enfield one one, runway two five, cleared break left hand. Report final.  
> **Du:** Enfield 1-1, base, gear down, full stop.  
> **Tower:** Enfield one one, runway two five, wind two four zero degrees, eight knots, cleared to land.

- **Wetter beim Erstanruf:** ist Tower dein erster Kontakt (keine Übergabe) und du hast keinen ATIS-Buchstaben genannt, enthält die Break-Freigabe auch Wind und QNH.
- **Reihenfolge:** „number 2, follow the F-16C on downwind, runway two five, cleared break left hand.“
- **Rotten:** „initial, 2 second break“ bekommt „2 second break approved.“
- **Zu weit weg:** „initial“ zählt nur auf der Mittellinie (innerhalb 0,5 NM) und nahe am Initial. Sonst: „negative, you are 8 miles from initial. Fly heading …, 2000 feet, report initial runway two five.“
- **Base-Meldung:** „base“ (oder „final“) nach dem Break ist deine Landemeldung. Zeigt die Telemetrie das Fahrwerk oben und du hast nicht „gear down“ gesagt, sagt Tower erst „check wheels down.“
- **„final“ am Initial** bekommt „roger, report base.“ Vor dem Break gibt Tower nie eine Landefreigabe.
- **Keine Initial-Meldung:** am Initial fragt Tower einmal „Enfield one one, Kutaisi Tower, report initial.“ Fliegst du ohne Meldung weiter, kommt 1 NM später „no break clearance, continue straight through, re-enter initial runway two five, report initial.“

**Prüfungen in der Platzrunde**

- Falsche Seite: „pattern is south of the runway, left hand pattern runway two five.“ An anderen Plätzen: „wrong side, …“
- Mehr als 500 ft neben der Platzrundenhöhe im Gegenanflug: „check altitude, pattern altitude 2000 feet.“
- Über der Zonengrenze (Platzrundenhöhe plus 500 ft): „check altitude, pattern altitude …“
- Verkehr vor dir im Endanflug: „extend downwind, number two, traffic …, I will call your base.“ Dann: „turn base now, number two, follow the traffic, report final.“

#### Overhead-Einflug

- **Kutaisi über CRP North:** „proceed overhead, 2000 feet, contact Kutaisi Tower, report overhead.“
- **„overhead“** innerhalb 2,5 NM um die Bahnmitte bekommt „join left hand downwind runway two five, 2000 feet, report final.“ Weiter weg: „negative, you are 4 miles north of the field. Fly heading …, report overhead.“
- **Gelände:** verbietet das Gelände den Anflug auf die aktive Bahn, kann Approach dich „for overhead join runway 31 via the extended centerline runway 13“ führen.
- **Andere Platzrunden-Meldungen:** „downwind“ oder „base“ in der Platzrunde bekommt „number one, report final“ (oder „number 2, follow the …“).

#### Geradeaus-Anflug

> **Du:** Kutaisi Approach, Enfield 1-1, request straight in.  
> **Approach:** Enfield one one, Kutaisi Approach, straight in approach runway two five approved, QNH one zero one three. Fly heading two four zero for six mile final. Maintain 2500. Contact Kutaisi Tower.  
> **Du:** Kutaisi Tower, Enfield 1-1, four miles final, gear down.  
> **Tower:** Enfield one one, runway two five, wind …, cleared to land.

- **Führung:** innerhalb 8 NM, bei freiem Gelände und von der Anflugseite direkt auf einen 6-NM-Endanflug. Sonst Radarführung zum Endanflug, auch wenn du hinter oder neben der Bahn bist (etwa direkt nach dem Start): Approach behält dich dann, bis du im Endanflug bist, und übergibt dort an Tower.
- **Höhe:** auf oder unter dem Gleitweg, aber nie unter der Geländefreiheit.
- **ILS-Bahnen:** „maintain 2500 until established, cleared ILS approach runway two five, localizer …“
- **„initial“ im Geradeaus-Anflug** bekommt „make straight in runway two five, report four miles final.“

#### Platzrundentraining

| Du sagst | Wirkung |
|---|---|
| „touch and go“, „closed pattern“, „pattern work“, „circuits“, „practice“ (allein oder mit „ready“ bzw. „inbound“) | Touch-and-go-Runden: „cleared touch and go, left closed traffic approved, report base.“ Du gehst direkt wieder in den Gegenanflug; die Runden werden gezählt (Text: Platzrunde 2 (Touch-and-go), beenden mit Tower → final, full stop) |
| „low approach“, „practice approach“, „practice ILS/TACAN/VOR/instrument“ | „cleared low approach“. Nach IFR- oder Geradeaus-Übung gibt Approach sofort neue Führung |
| „the option“ | „cleared for the option“: Touch-and-go oder Full Stop, nach deiner Wahl |
| „low pass“, „fly by“ | „cleared low pass, not below 500, after the pass fly runway heading, climb and maintain 3000“. Danach keine Platzrunde. Von außerhalb der Platzrunde: „report five miles final runway two five“ |
| „full stop“ | Beendet das Training; der nächste Anflug ist eine Landung |

#### Landefreigabe und Reihenfolge

- **Freigabe:** „Enfield one one, runway two five, wind …, cleared to land.“ (oder cleared touch and go, low approach, …)
- **Reihenfolge:** mit Verkehr voraus: „number 2, follow the Hornet on 3 mile final, continue approach.“
- **Bahn belegt:** „continue approach, traffic on runway.“
- **„final“, obwohl du nicht im Endanflug bist:** „negative, I don't have you on final. You are 6 miles north of the field. Report final runway two five when established.“
- **Auf andere Bahn ausgerichtet:** „check runway! You are lined up for runway zero seven, runway two five in use. Join left hand downwind runway two five, 2000 feet.“
- **Parallelbahnen:** bist du klar auf die Parallelbahn ausgerichtet (Kurs innerhalb 10°, im inneren Drittel des Abstands, innerhalb 5 NM), wechselt die Freigabe auf diese Bahn.
- **Fahrwerk im Endanflug noch oben:** zwischen 2,5 und 0,3 NM und unter etwa 800 ft (250 m) über Grund ruft Tower „check wheels down!“
- **Zu tief im Endanflug:** mehr als 200 ft unter dem 3°-Gleitweg innerhalb 2,5 NM gibt „low altitude alert, check your altitude immediately.“ Einmal je Anflug.
- **Ohne Landemeldung:** keine Landefreigabe. Tower fragt bei etwa 2,5 NM im Endanflug (oder im Queranflug) einmal „report final“. Immer noch ohne Meldung innerhalb 0,8 NM oder unter 300 ft: „go around, no landing clearance, …, report base“ (IFR oder geradeaus: Fehlanflug) und ein Verstoß. Nach deiner Meldung kommt die Freigabe, sobald Bahn und Vordermann es zulassen (siehe [Meldepflicht](#meldepflicht)).

#### Durchstarten

| Lage | Lotse |
|---|---|
| Du: „going around“ / „go around“ (VFR) | „roger, climb and maintain 2000, join left hand downwind runway two five, report base.“ (mit Platzrunden-Wunsch: „roger, left closed traffic approved, report base.“) |
| Du: „going around“ / „missed approach“ (IFR oder geradeaus) | „roger, go around. Fly runway heading, climb and maintain 3000, contact Kutaisi Approach.“ (siehe Fehlanflug unten) |
| Bahn blockiert oder MAYDAY-Verkehr innerhalb 4 NM, und du bist innerhalb 0,8 NM | „go around, I say again, go around, traffic on runway, climb and maintain 2000, join left hand downwind runway two five, report base.“ |
| Durchstarten ohne Meldung mit Landefreigabe (300 m hinter der Schwelle, noch über 200 ft) | „I show you going around, confirm? Climb and maintain 2000, join left hand downwind runway two five, report base.“ Die Landefreigabe ist aufgehoben, dazu ein Verstoß. IFR oder geradeaus: dieselbe Frage, dann der Fehlanflug. |
| Landung, nachdem Tower dich durchstarten ließ, oder ohne Freigabe | Verstoß im Debriefing |

„Go around“ wird nur während eines Anflugs auf diesen Platz angenommen. Sonst kommt „say intentions.“

### Approach

#### Check-in und Radarführung

> **Du:** Kutaisi Approach, Enfield 1-1, 25 miles west, 8000 feet, inbound for landing, information Alpha.  
> **Approach:** Enfield one one, Kutaisi Approach, identified, 25 miles west. Runway two five in use, wind two four zero degrees, eight knots, QNH one zero one three. Expect vectors to initial runway two five for overhead break. Turn left heading zero nine zero, 20 miles from initial, descend and maintain 5000, speed 300 knots, downwind.

- **Check-in-Sprüche:** „inbound“, „landing“, „recovery“, „rejoin“, „full stop“, „with you“ oder Station und Rufzeichen.
- **Innerhalb 4 NM um den Platz** antwortet stattdessen Tower: „runway two five, wind …, QNH …. Join left hand downwind, 2000 feet, report final.“
- **Der Führungsplan:** Approach führt dich über Gegen- und Queranflug mit 30° auf die Mittellinie.
  - VFR: zum Initial.
  - Geradeaus oder IFR: auf den Endanflugkurs, mit Gate bei 10, 8, 6 oder 4 NM.
- **Gelände:** der Plan nutzt die Geländekarte und sinkt dich nie unter die Mindestführungshöhe: Gelände plus 1000 ft, im Gebirge plus 2000 ft. Blockiert Gelände die aktive Bahn, kann der Plan die Gegenbahn (bis 10 kt Rückenwind) oder ein Circling nehmen: „Due to terrain, expect …“.
- **Wann Approach spricht:** jeder Spruch gibt einen Kurs. Entfernung, Höhe, Fahrt und Abschnitt nur, wenn sie sich ändern. Sinkflüge kommen stufenweise entlang eines 2,5°-Profils. Ändert sich die Reihenfolge, sagt Approach „No traffic ahead, you are number one“ oder „You are number 2, 1 aircraft ahead“.
- **Übergabe an Tower:** erst kurz vor dem Gate (bis 2 NM davor, höchstens 1000 ft über der Gate-Höhe) bzw. spätestens am Gate. Bist du schon weiter draußen auf der Mittellinie, behält dich Approach, gibt den Sinkflug weiter nach Profil („descend and maintain 4000“, die Gate-Höhe erst, wenn das Profil an deiner Position dort ist) und übergibt nahe am Gate. Auf der Mittellinie bekommt VFR-Verkehr „on course, 6 miles from initial, maintain 2000, contact Kutaisi Tower, report initial for overhead break.“ IFR-Verkehr bekommt die Anflugfreigabe (unten).
- **CRPs:** Welche CRPs je Bahn gelten, steht in der Karte des Platzes (Kneeboard „ATC-3b-Platzrunden“). In Kutaisi gehen North und South immer, West nur für Bahn 07, East nur für Bahn 25. Fliegst du selbst einen an, melde ihn („C R P south“, auch mehrere Wörter wie „C R P black sea“). Approach schickt dich dann zum Initial oder Overhead und übergibt an Tower, etwa zwei Minuten vor dem CRP. Ein nicht erlaubter CRP bekommt „negative, C R P east is not available for runway zero seven. Enter via C R P …“. CRPs, die nur für den Ausflug gelten (etwa Abinsk bei Krymsk), werden beim Einflug nicht angenommen. In Anapa heißt der Einflug-CRP im Süden „south“, der Ausflug „exit south“. Plätze ohne Karte und andere Karten haben keine CRPs: „negative, no reporting points at Senaki Kolkhi“, dann Führung.

#### Höhen- und Fahrtanweisungen

- **Höhe:** „descend and maintain …“, „climb and maintain …“ oder „maintain …“ für die gleiche Höhe. Alle Höhen sind Höhenmesseranzeige mit dem QNH des Platzes.
- **Fahrt:** nur innerhalb 25 NM, weiter draußen nur für die 250 kt unter 10.000 ft (mit der Sinkfreigabe genannt).

  | Flugzeug | Fahrt |
  |---|---|
  | Jets | VFR 300 kt. Geradeaus nach Reststrecke: 300 kt, unter 20 NM 250 kt, unter 10 NM 200 kt. Höchstens 250 kt unter 10.000 ft |
  | Propeller und Warbirds | 200 / 170 / 140 kt |
  | A-10, L-39, C-101 | 250 / 200 / 160 kt |
  | Hubschrauber | Keine Fahrtvorgaben |

  Bist du zu dicht hinter dem Vordermann (3 NM, hinter Heavy 5 NM): „reduce speed to 170 knots for spacing.“ Nahe am Gate: „reduce to final approach speed“.
- **Say airspeed:** nach einer Fahrtvorgabe hast du 90 s Zeit. Bist du dann noch mehr als 60 kt daneben und wirst nicht langsamer, fragt Approach „say airspeed.“ Antworte mit deiner Fahrt: „Kutaisi Approach, Enfield 1-1, 340 knots“, oder Rad **Approach → Fahrt melden**, oder Enter.

  | Deine Antwort | Approach |
  |---|---|
  | Innerhalb 30 kt der Vorgabe | „roger.“ |
  | Weiter daneben | „roger, reduce speed to 300 knots.“ (einmal) |
  | „unable“ | „roger, resume normal speed.“ |
  | Keine Antwort in 30 s | „resume normal speed.“ |

- **Say altitude / heading / position:** fragt ein Lotse danach, sendet Enter deinen aktuellen Wert.
- **Abweichungen** (mehr als 7°, 500 ft oder 30 kt daneben und keine Korrektur):

  | Abweichung | Approach sagt |
  |---|---|
  | Groß (mehr als 30° oder 1000 ft) | Wiederholt den Kurs oder sagt „check altitude, climb and maintain …“ bzw. bei zu hoch: ohne Freigabe gestiegen „verify altitude, maintain …“, beim zweiten Mal „climb not authorized, descend and maintain …“; aus einem Sinkflug noch nicht unten noch einmal „descend and maintain …“; „expedite descent, maintain …“ nur, wenn Verkehr auf deiner Höhe ist |
  | Dieselbe Korrektur dreimal oder öfter ignoriert | „verify heading/altitude“ → neue Führung oder „… immediately“ → „say intentions“ → „you are not following instructions, you are removed from the sequence. Approach cancelled …“ (Verstoß) |

#### Anfragen unter Radarführung

| Du sagst | Approach |
|---|---|
| „request direct“ | Nur, wenn du Nummer eins bist, das Gelände frei ist und du nicht zu hoch bist: „direct approved, turn left heading …“. Sonst „unable, …“ |
| „request heading 270“ unter Führung | „unable, …“ (Führung läuft weiter) |
| „request higher“ / „request lower“ / „request 6000 feet“ / „request flight level 200“ | „climb/descend and maintain …“. Höher unter Radarführung: weit draußen (mehr als 25 NM Weg bis zum Gate) in einem Block genehmigt – bist du schon darüber, deine jetzige Höhe („maintain 14000“), sonst bis FL200 (Props 10 000 ft), aber nur so hoch, dass du das Gate noch auf dem normalen Profil erreichst; die Höhe bleibt, bis das Profil den Sinkflug braucht, der kommt dann als „descend at pilot's discretion, maintain …“. Näher dran: „unable higher, expect lower shortly, maintain …“ (Verkehr: „unable higher, traffic, maintain …“); auf „höher“ kommt nie „descend“. „request descent at pilot's discretion“: „descend at pilot's discretion, maintain …“ (bis 1000 ft über die Gate-Höhe); bis 10 NM vor dem Gate sinkst du, wann du willst, ohne Mahnung. Oder „unable, minimum altitude …“ / „unable, traffic“. Im Holding: „unable, maintain … in the hold, I will call you.“ Nach der Übergabe an Tower: „negative, continue as cleared.“ |
| „request runway 07“ | „runway zero seven approved.“ Der Plan wird neu gebaut |
| „VFR“, „cancel IFR“, „visual recovery“ (VFR-Wetter) | „roger“ (mit „cancel IFR“: „roger, I F R cancelled“), dann „Expect vectors to initial …“ |
| „request straight in“ unter Führung | „roger, straight in approach approved.“ Der Plan wird neu gebaut |

#### ILS-, PAR- und Sichtanflüge

**ILS** (die Bahn hat in den Kartendaten einen Localizer):

> **Approach:** Enfield one one, 12 miles from touchdown, maintain 3000 until established, cleared ILS approach runway two five, QNH one zero one three, contact Kutaisi Tower.

- **Die Freigabe kommt mit der letzten Kurve zur Mittellinie** (ILS und PAR). Die Kurve ist höchstens 30° und trifft die Mittellinie mindestens 2 NM vor dem Gate. Näher am Gate gilt höchstens 20°, und nur bei einer Wolkenuntergrenze mindestens 500 ft über der Mindestführungshöhe und 3 Meilen Sicht. Bist du schon nahe der Mittellinie, bekommst du eine Kurve von 10 bis 30° darauf, nie einen Parallelkurs.

Flugzeuge ohne ILS-Empfänger (F/A-18, F-14, AV-8B, F-5E, F-86, MiG-15/19, Warbirds) bekommen keine ILS-Freigabe, sondern einen PAR-Anflug (VFR: Geradeausanflug).

Ein ILS-Anflug wird nur überwacht: keine Gleitweg-Ansagen, nur die eine Tiefflugwarnung.

**PAR** (IFR ohne ILS oder Notfall ohne ILS). Mit deinem ersten Ruf an Tower baut der Lotse den Talk-down auf und führt dich dann mit einem Ruf etwa alle 5 bis 10 Sekunden bis zur Schwelle, jeder 2,5 Sekunden nach dem Ende des vorigen:

> **Tower:** Enfield one one, Kutaisi Tower, P A R final. This will be a P A R approach to runway two five, decision height two hundred sixty feet. Do not acknowledge further transmissions. If no transmissions are received for five seconds on final approach, execute missed approach.  
> **Tower:** Enfield one one, on glidepath, begin descent, on course.  
> **Tower:** Enfield one one, five miles from touchdown, slightly above glidepath, coming down, slightly right of course, turn left heading two four eight.  
> **Tower:** Slightly above glidepath, on course.  
> **Tower:** Enfield one one, at decision height, on course.  
> **Tower:** Over landing threshold.

- **Nicht quittieren.** Einfach fliegen. Hörst du auf Final 5 Sekunden nichts, Fehlanflug fliegen (Funkausfall).
- **Ein PAR braucht einen langen Endanflug.** Approach bringt dich mindestens 8 NM vor der Schwelle auf den Endanflugkurs, eben auf der mit der Freigabe genannten Höhe („maintain ...“), und gibt die Freigabe einmal mit der letzten Kurve. Innerhalb von etwa 8 NM führt Approach dich erst hinaus, damit du den Gleitweg etwa 6-7 NM vor der Schwelle von unten triffst. Der Sinkflug beginnt mit „begin descent“ von Tower. Liegen Tower und Approach auf derselben Frequenz, beginnt der Talk-down nach der Übergabe von selbst, ohne Ruf an Tower; mit deinem ersten Ruf an Tower bekommst du immer die Einweisung, nie zuerst eine Landefreigabe.
- Bist du bei der letzten Kurve noch neben der Anfluglinie, gibt Approach einen Kurs, der auf sie zuläuft (10-30°, mit Windvorhalt); den Rest macht der Talk-down von Tower.
- Vor dem Gleitweg gibt es nur den Kurs und „approaching glidepath“, dann „on glidepath, begin descent“. Sinkst du vorher mehr als 200 ft unter die freigegebene Höhe, hörst du „check altitude, maintain ...“. Nach „begin descent“ hat jeder Ruf Gleitweg und Kurs, dazu die Entfernung bei jeder vollen Meile von 6 bis 1.
- Während des Talk-downs macht Tower keine allgemeinen Durchsagen auf der Frequenz (keine neue ATIS-Kennung); die neue Information bekommst du später.
- Begriffe: „slightly/well above/below glidepath“, „slightly/well left/right of course“, mit Tendenz „coming down“, „coming up“, „going further above/below/left/right“ oder „correcting“; „increase/reduce rate of descent“; „turn left/right heading ...“ (nur „heading ...“, wenn du schon darauf bist). Der Kurs ist exakt und berücksichtigt den Wind.
- Die Landefreigabe wird im Talk-down mitgegeben.
- **Sicherheitsgrenzen:** zwischen 3 NM und der Entscheidungshöhe mehr als 0,6° unter oder 1,2° über dem Gleitweg, oder innerhalb 2 NM mehr als 2,5° neben dem Kurs: „Enfield one one, too low for safe approach, if runway not in sight, execute missed approach.“ mit den Anweisungen für den Fehlanflug (ebenso „too high“, „too far left/right of course“).
- Ein Ruf alle 5 bis 10 s heißt etwa 30 bis 40 Rufe pro Anflug; bei ElevenLabs-Stimmen zählt das auf dein Zeichenkontingent.

**Sichtanflug** (nur VFR-Wetter):

> **Du:** Kutaisi Approach, Enfield 1-1, request visual approach.  
> **Approach:** Enfield one one, Kutaisi Approach, radar contact, 15 miles west of the field, QNH …. Expect visual approach runway two five, report field in sight.  
> **Du:** Field in sight.  
> **Approach:** Enfield one one, Kutaisi Approach, cleared visual approach runway two five, QNH …. Contact Kutaisi Tower.

- Hast du in der Anfrage schon „field in sight“ gesagt, kommt die Freigabe sofort.
- „negative field in sight“ bekommt „roger, report field in sight.“
- Hast du den Platz 4 NM vor der Schwelle noch nicht gemeldet, bekommst du den normalen Geradeaus- oder Instrumentenanflug.

#### Warteschleife und erwartete Anflugzeit

Approach schickt dich ins Holding, wenn eines davon zutrifft:

- Zwei oder mehr Flugzeuge sind in der Platzrunde (innerhalb 4 NM, unter etwa 3000 ft über dem Platz).
- Spieler kommen hintereinander und du bist nicht der nächste.
- Ein anderes Flugzeug hat MAYDAY erklärt.

> **Approach:** Enfield one one, Kutaisi Approach, identified, 30 miles west. Runway two five in use, … Fly heading zero eight five, descend and maintain 5000, speed 230 knots, hold on the two six zero radial, 15 DME, 14 miles to go, I will call you there. Expected approach time three five, you are number 3.  
> *(am Fix)* **Approach:** Enfield one one, hold on the two six zero radial, 15 DME, orbit left hand, maintain 5000, speed 230 knots.  
> *(später)* **Approach:** Enfield one one, leave the hold, turn right heading …

- **Holding-Fix:** 15 NM vom Platz, abseits von End- und Abflugweg, mit niedrigem Gelände. Als TACAN-Radial/DME, wenn der Platz TACAN hat. Sonst „hold at present position“ oder „… miles to the holding point“.
- **Höhe:** die unterste Stufe ist die Zonengrenze, auf volle 1000 ft aufgerundet, plus 1000 ft je Platz in der Reihenfolge. Zwei Flugzeuge nahe beieinander bekommen nie dieselbe Höhe. Verlassen Vordermänner das Holding, wirst du herabgestuft: „maintain 4000, you are number 2.“
- **Fahrt:** 230 kt, Propeller 200 kt, Hubschrauber keine.
- **Erwartete Anflugzeit:** einmal als Minute der Missionsuhr („expected approach time three five“). Erneut nur bei einer Änderung um 5 min oder mehr („revised expected approach time …“). Ohne Missionsuhr: „expect approach in 6 minutes“.
- **Prüfungen im Holding:** driftest du ab oder bist mehr als 30 kt neben der Fahrt, kommt eine Kurs- bzw. Fahrterinnerung. Mehr als 500 ft neben der Höhe: „check altitude, maintain 5000.“
- **Holding verlassen:** bist du dran, wirst du innerhalb 2 min mit einem Kurs grob Richtung Anflug entlassen.

#### Staffelung

Approach und Departure halten dich von anderem Verkehr fern, Spieler wie KI. Die Teile an einer Stelle:

- **Höhen:** Du bekommst nur eine Höhe, die frei ist: auf dem Weg dorthin kein Verkehr innerhalb 3 NM und 1000 ft und kein Konflikt in den nächsten 60 s. Sonst bleibst du, wo du bist, bis der Verkehr durch ist. Unter Radarführung kommt der nächste Sinkschritt später; auf eine Anfrage hörst du „unable higher, traffic, maintain 5000.“
- **Warteschleife:** Der Stapel ist mit 1000 ft je Flugzeug gestaffelt. Die nächsttiefere Höhe bekommst du, wenn der Vordermann sie verlassen hat.
- **Endanflug:** 3 NM hinter dem Vordermann, 5 NM hinter einem Heavy. Kommst du zu nah: „reduce speed to 170 knots for spacing.“ In der Platzrunde: „extend downwind, number two“, und „go around“, wenn die Bahn nicht rechtzeitig frei ist.
- **Reihenfolge:** Ab zwei Flugzeugen in der Platzrunde warten Anflüge in der Warteschleife mit erwarteter Anflugzeit.
- **Letztes Mittel:** die Verkehrswarnung mit Ausweichkurs und Ausweichhöhe, siehe unten.
- KI-Flugzeuge fliegen, wie DCS sie fliegt; DCS Theatre Control steuert sie im Flug nicht. Du wirst um sie herum gestaffelt.

#### Verkehrsinformationen und Verkehrswarnungen

| Wann | Spruch |
|---|---|
| Erstanruf, Radarführung | „Traffic, Viper, 3 miles south of the field, 1500 feet.“ |
| Konflikt innerhalb 60 s (näher als 1,5 NM und 700 ft) unter Führung oder im Anflug | „traffic alert, traffic 2 o'clock, 3 miles, same altitude. Turn right heading one two zero immediately, climb and maintain 5000.“ Die nächsten 30 s keine anderen Anweisungen. Die Ausweichhöhe gilt nur vorübergehend: danach geht Approach zurück auf deine Vektorhöhe (oder deine aktuelle Höhe, wenn du inzwischen tiefer bist) |
| KI-Abflug steigt in deinen Weg | „turn right heading …, traffic 11 o'clock, 4 miles, departing aircraft, climbing through 3000 feet.“ |
| In der Platzrunde: Verkehr ohne Kontakt zum Tower, innerhalb 30 s näher als 0,5 NM | „traffic 2 o'clock, 1 mile, FA-18C, 1500 feet, no contact with Tower.“ |

- **Antworten:** „traffic in sight“ bzw. „tally“, „looking“, „negative contact“ bzw. „no joy“. Approach antwortet „roger.“ Nach „traffic in sight“ kommen keine Ansagen mehr zu diesem Flugzeug, bis es mehr als 6 NM entfernt ist.
- **Wessen Verkehr:** Radarhinweise nur für die eigene Seite und Neutrale; Feinde sind Sache des AWACS. Tower meldet alle in der Platzrunde.
- **Begleitschutz und Verband:** Ein Flugzeug, das seit einer Minute bei dir bleibt (innerhalb 2,5 NM und 1500 ft, ungefähr gleiche Richtung), gilt als dein Begleitschutz oder Verbandspartner, zum Beispiel eine während der Mission erzeugte KI-Eskorte. Approach gibt darauf keine Verkehrshinweise und keine Traffic Alerts, bis es 20 s lang nicht mehr im Verband ist.

#### Geländewarnung

Diese Warnung kommt, wenn du Radarbetreuung hast (Führung, Holding, Abflug nach der Übergabe oder Flight Following), mehr als 5 NM vom Platz bist und jetzt oder in den nächsten 60 s weniger als 500 ft über Gelände bist:

> **Approach:** Enfield one one, low altitude alert, check your altitude immediately. The minimum altitude in your area is 4500 feet.

Einmal je Flug. Mit „terrain in sight“ quittierst du („roger“); danach keine Geländewarnungen mehr.

#### Fehlanflug und Übungsanflüge

Im IFR- oder Geradeaus-Anflug wird ein Durchstarten in zwei Schritten zum Fehlanflug:

> **Tower:** Enfield one one, roger, go around. Fly runway heading, climb and maintain 3000, contact Kutaisi Approach.  
> **Du:** Kutaisi Approach, Enfield 1-1, missed approach.  
> **Approach:** Enfield one one, Kutaisi Approach, identified. Turn right heading three four zero, climb and maintain 3000, … Say intentions.

- **Fehlanflughöhe:** Zonengrenze oder Gelände 10 NM voraus, auf volle Tausender gerundet.
- **Ohne Check-in:** Approach führt dich nicht ohne deinen Check-in. Nach 45 s erinnert Tower: „contact Kutaisi Approach now“. 60 s später: „no contact with Kutaisi Approach, continue runway heading, maintain 3000, contact Kutaisi Approach now“, dazu ein Verstoß. Ein später Check-in bekommt trotzdem noch Führung (siehe [Meldepflicht](#meldepflicht)).
- **Übungsanflüge** (Low Approach oder Touch-and-go unter IFR oder geradeaus) gehen ohne „say intentions“ direkt wieder in die Führung. Jeder Anflug wird gezählt (Text: Anflug 2 (Low Approach), beenden mit Approach → full stop).

#### Anflug abbrechen

- **Du:** „cancel approach“, „abort approach“, „cancel landing“, „leaving the pattern“.
- **Approach:** „roger, approach cancelled, resume own navigation, QNH …. Call me when ready for another approach.“
- **Ohne Meldung weg:** fliegst du aus einem Anflug weg, kommt zuerst „I show you leaving the control zone, say intentions.“ 3 NM später: „approach cancelled, frequency change approved.“

### Center

Nach dem Abflug fehlt oft eine Funkstelle für die Strecke. Das Center schließt die Lücke: Es führt dich unter eigenem Namen und eigener Frequenz (Standard 268,5), meldet Verkehr, gibt Direktrouten und übergibt dich 40 NM vor dem Ziel an dessen Approach. Es ist dasselbe Verfahren wie Flight Following, nur nicht mehr unter dem Namen des Platzes.

**Namen je Karte** (blau / rot):

| Karte | Blau | Rot |
|---|---|---|
| Kaukasus | Tbilisi Control | Rostov Control |
| Persischer Golf | Emirates Control | Tehran Control |
| Syrien | Nicosia Control | Damascus Control |
| Sinai | Tel Aviv Control | Cairo Control |
| Kola | Bodo Control | Murmansk Control |
| Deutschland Kalter Krieg | Langen Radar | Berlin Control |
| Falklands | Mount Pleasant Control | Comodoro Control |
| Nevada | Los Angeles Center | wie blau |
| Marianen | Guam Center | wie blau |
| Afghanistan | Kabul Center | wie blau |
| Irak | Baghdad Control | wie blau |

Auf Normandie, Ärmelkanal und den Weltkrieg-II-Karten gibt es kein Center, auf einer unbekannten Karte heißt es „Center“. Eigene Namen setzt `CenterNames` in der `config.jsonc`.

**Wann du zum Center kommst**

- **IFR:** Bei 15 NM übergibt Departure an das Center, wenn dein Ziel weiter als 50 NM entfernt ist oder fehlt. Liegt das Ziel näher, geht es wie bisher an dessen Approach.
- **Flight Following vom Platz:** Verlässt du den Anflugbereich (20 NM), übergibt der Platz: „contact Tbilisi Control two six eight decimal five for further flight following.“
- **VFR ohne Flight Following:** unverändert, Departure entlässt dich bei 15 NM.
- **Eigener AWACS:** Ist ein AWACS deiner Seite näher als 100 NM, hat er Vorrang: „contact Magic two five one decimal five.“

**Anfragen** (Funkrad „Center“, F10 `AWACS / Tanker / Center`, oder per Sprache):

- **Check in:** „Tbilisi Control, Enfield 1-1, checking in, flight level 250.“ Antwort: „radar contact“, danach meldet das Center Verkehr.
- **Request altitude:** „request higher“, „request lower“, „request flight level 280“.
- **Request direct:** „request direct Batumi“. Antwort: „cleared direct Batumi“.
- **Leaving frequency:** „Tbilisi Control, Enfield 1-1, leaving frequency.“ Antwort: „radar service terminated, frequency change approved.“

**Ende des Centers**

- **40 NM vor dem Ziel:** Sinkflug, Höhenmesser und „contact Batumi Approach“.
- **Sektorwechsel:** Gibt es mehrere Sektoren, kommt „contact Nellis Control two seven zero decimal zero“, sobald du in einen anderen fliegst.
- **Eigener AWACS in Reichweite:** siehe oben.

**Mehrere Sektoren** (`CenterSectors`): Jeder Eintrag hat Name, Frequenz, Mittelpunkt (`Lat`/`Lon` auf jeder Karte, oder `X`/`Z` in Metern), `RadiusNm` und wahlweise `Side` („blue“ oder „red“). Es gilt der nächste Mittelpunkt, in dessen Radius du bist. Ohne passenden Sektor gilt das Center der Karte. `Lat`/`Lon` sind im Kaukasus exakt; auf anderen Karten rechnet DCS Theatre Control sie mit den Koordinaten der Mission um (etwa 100 m genau), sie gelten also ab den ersten Missionsdaten. Sektoren können auch in `frequencies.jsonc` stehen, als `"CenterSectors": [ … ]` (Beispiele oben in der Datei), über den Karten-Überschriften für jede Karte oder unter einer Karten-Überschrift nur für diese. Sie kommen zu denen aus config.jsonc dazu.

**Eigener GCI oder CRC** (`"Gci": true` in einem `CenterSectors`-Eintrag): Der Eintrag ist dann ein Radarlotse am Boden statt eines Centers, zum Beispiel ein CRC auf Cold War Germany: `{ "Name": "Backlight", "Freq": 262.1, "Lat": 50.1, "Lon": 8.4, "RadiusNm": 120, "Side": "blue", "Gci": true }`. In seinem Radius arbeitet er wie das AWACS unter eigenem Namen und eigener Frequenz: Check-in, Picture, BOGEY DOPE, Vektoren, Übergabe nach dem Abflug. Er antwortet, wenn kein AWACS deiner Seite in der Luft ist, oder wenn du ihn bei laufendem AWACS auf seiner eigenen Frequenz rufst. Er sieht, was die Radare deiner Seite sehen (AWACS, Frühwarnradare der Mission).

Das Center ist ein eigenes Modul („Center“ im Setup und im Einstellungsfenster, Standard an). Abgewählt schweigt es und fehlt im Funkrad und im F10-Menü; Departure übergibt dann wie früher.

### Luftraum

#### Kontrollzone

- **Größe:** jeder Platz hat eine Kontrollzone mit 5 NM Radius. In Kutaisi reicht sie bis zu den CRPs, etwa 9 NM.
- **Höhe:** bis 3000 ft über dem Platz.
- **VFR-Grenze darin:** Platzrundenhöhe plus 500 ft.

#### Zonendurchflug

> **Du:** Kutaisi Approach, Enfield 1-1, 12 miles west, 3000 feet, request zone transit, eastbound.  
> **Approach:** Enfield one one, Kutaisi Approach, cleared to cross the Kutaisi control zone overhead, eastbound, not below 3500, QNH …, runway two five in use, report clear of the zone.  
> **Du:** Enfield 1-1, clear of the zone.  
> **Approach:** Enfield one one, frequency change approved.

- **Sprüche:** „transit“, „crossing“, „cross the …“, „overflight“, „pass through“. Innerhalb 5 NM antwortet Tower.
- **Durchflughöhe:** 1000 ft über der Platzrunde und über dem Gelände in der Zone, auf 500 ft aufgerundet.
- **Darunter:** „check altitude, not below 3500, pattern traffic below.“
- **Spieler in der Platzrunde** hören: „traffic, Viper crossing overhead eastbound, 3500 feet.“
- **Voller Platz:** „remain outside the control zone, expect transit in 4 minutes.“
- **Keine Meldung:** 1 NM hinter dem Zonenrand: „I show you clear of the zone, frequency change approved.“
- **Im Anflug oder in der Platzrunde:** „unable zone transit, say intentions.“ Der Rad-Eintrag erscheint nur im Flug außerhalb des Landeablaufs.

#### Flight Following

> **Du:** Kutaisi Approach, Enfield 1-1, request flight following.  
> **Approach:** Enfield one one, Kutaisi Approach, squawk five three two one.  
> **Approach:** Enfield one one, radar contact, 12 miles west of the field, QNH …. Flight following, report leaving frequency.

- **Was du bekommst:** Verkehrshinweise innerhalb 5 NM und ±1500 ft („traffic, 10 o'clock, 4 miles, southbound, 500 feet above, Hornet“) und „traffic no longer a factor“, wenn der Verkehr weg ist. Hast du „negative contact“ gesagt, kommt nach 30 s ein Update. Verkehrs- und Geländewarnungen gelten auch.
- **Es bleibt erhalten**, wenn du den Platz wechselst.
- **Beenden:** „cancel flight following“ oder „leaving frequency“ bekommt „radar service terminated, squawk 7000, frequency change approved.“

#### US-Luftraumbegriffe (FAA)

Auf den US-Karten (Nevada, Marianas) benutzen die Lotsen FAA-Begriffe statt der ICAO-„control zone“. Vorgeschlagen von rmac7664 (#90).

- Der Luftraum heißt „Delta airspace“ (Standard Klasse D): „after departure exit via Craig, remain at or below 5000 until clear of the Delta“.
- Das Verlassen meldest du nicht selbst, der Lotse sagt es an: „leaving Nellis Delta airspace, radar service terminated, squawk VFR, frequency change approved.“
- Durchflug: „transition approved, overhead the field northbound at or above 5000 …“, und wenn du durch bist, sagt der Lotse „clear of the Delta, frequency change approved“.
- Einflug ohne Kontakt: „you are entering Nellis Delta airspace, …“. Klasse C und D brauchen nur Funkkontakt, „without clearance“ kommt deshalb nur bei Klasse B.
- „Clear of the Delta“, „leaving the Delta“ und „leaving Nellis Delta airspace“ werden verstanden, das alte „leaving the control zone“ auch.
- Pro Platz in der `charts.jsonc`: `"airspace": "B"`, `"C"`, `"D"`, `"E"` oder `"CTR"` (ICAO-Kontrollzone). Für alle Plätze: `"AirspaceTerms"` in der `config.jsonc`, `"auto"` (Standard, FAA auf Nevada und den Marianas), `"faa"` oder `"icao"`.
- Die Kneeboard-Platzseite sagt „Luftraum Klasse D“ statt „Kontrollzone“.

#### Zonenwache

Mit `"AirspaceWatch": true` (Standard) überwacht Tower die Kontrollzone.

**Wer gerufen wird:** du, wenn du ohne Kontakt in die Zone fliegst und der Platzrunde, dem End- oder Abflugweg oder tatsächlich vorhandenem Verkehr in die Quere kommen kannst.

1. Tower sagt dir, wo du bist, und dreht dich weg oder lässt dich steigen:

   > **Tower:** Enfield one one, Kutaisi Tower, you are entering the Kutaisi control zone without clearance, 4 miles north of the field, crossing the final approach course runway two five, turn left heading zero one zero, remain clear of the control zone.

   Ein Texttipp zeigt den richtigen Weg hinein: Rad **Allgemein → Request zone transit** oder **Approach → Inbound for landing**.
2. Nach 30 s ohne Antwort, wenn du noch nah bist: „turn right heading three six zero, leave the control zone immediately, traffic in the pattern.“
3. Beim Verlassen: „leaving the control zone. Possible pilot deviation, advise you contact Kutaisi Tower after landing.“ Das kommt ins Debriefing.

**Weitere Fälle**

- **Aktive Bahn tief überflogen** ohne Freigabe: „you crossed the active runway without clearance.“ (Verstoß)
- **Auf diesem Flug gar kein ATC-Kontakt:** du wirst als „Unidentified aircraft 4 miles north of Kutaisi, heading 180, 2000 feet, …“ gerufen.
- **Nicht auf die Platzfrequenz gerastet (SRS):** der Ruf geht auf **Guard** (243.0 / 121.5): „…, Kutaisi Tower on guard, … Contact Kutaisi Tower one three four decimal zero.“
- **Landung:** landest du erkennbar (Fahrwerk unten oder langsam und sinkend im Endanflug), fragt Tower nur „say intentions“.

**Die Zonenwache schweigt:**

- bei Hubschraubern
- innerhalb 5 min nach irgendeinem ATC-Kontakt
- mit Flight Following oder während ein anderes Verfahren läuft
- in den ersten 60 s nach dem Start
- mit Feinden innerhalb 20 NM
- über der Zonenobergrenze

Bist du beim AWACS eingecheckt, werden nur Platzrunde und Bahn überwacht.

Mit `"AirspaceWatch": false` bleiben nur die Sicherheitssprüche. Keine „possible pilot deviation“-Rufe und keine Debriefing-Einträge.

### Transponder (IFF)

DCS Theatre Control liest deinen Transponder aus SRS: den Mode-3-Code, die IDENT-Taste und Mode 4. SRS bekommt ihn bei Modulen mit IFF-Export aus dem Cockpit, sonst aus dem SRS-Overlay. Ohne SRS entfällt alles hier.

- **Squawk 7700** wird immer bemerkt (nach 5 s, ein nur durchgedrehter Code zählt nicht): *„Enfield one one, Kutaisi Approach, observed squawk 7700, say nature of emergency.“* Danach erklärst du den Notfall wie gewohnt (siehe [Notfälle](#notfälle)). Hast du ihn schon erklärt, kommt nichts weiter.
- **VFR-Code** beim Abmelden: *„squawk 7000“*, auf den US-Karten (Nevada, Marianen) *„squawk VFR“* (1200).

Mit **Transponder prüfen** in den Einstellungen (`"IffCheck": true`, Standard aus, weil der Transponder in manchen Modulen wie der F-14 hinten sitzt):

- **Code-Prüfung:** Vergibt Approach oder Departure in der Luft einen Code, heißt es *„squawk 4521 and ident“*. Dein IDENT identifiziert dich sofort (*„radar contact, …“*). Ohne IDENT kommt der Radarkontakt nach 20 s, wenn der Code stimmt.
- **Falscher Code oder Transponder aus:** *„reset transponder, squawk 4521“* bzw. *„not observing your transponder, squawk 4521“*. Das kommt noch einmal, danach gibt es den Radarkontakt trotzdem. Unter Radarführung wird ein falscher Code nach 20 s erneut angesprochen, höchstens zweimal pro Flug. Das zweite Mal kommt ins Debriefing.
- **Squawk 7600** (Funkausfall): *„observed squawk 7600. If you read, squawk ident.“* Dein IDENT antwortet: *„ident observed. Continue, expect runway 25.“*
- **AWACS:** beim Check-in ohne Mode 4: *„radar contact, parrot sour, picture …“*. Mit Mode 4 kommt nichts dazu.

### Notfälle

| Du sagst | Reaktion |
|---|---|
| „mayday mayday mayday, engine failure, request immediate landing“ innerhalb 5 NM oder im Endanflug innerhalb 6 NM | **Tower:** „roger mayday, runway two five, wind …, QNH …, cleared to land, emergency services standing by.“ Du darfst auf jeder Bahn landen, auf die du ausgerichtet bist |
| Dasselbe weiter draußen | **Approach:** „roger mayday, all traffic is holding. Turn …, descend at your discretion, maintain … Runway two five available, QNH …, say souls on board and fuel remaining.“ (nicht nach einem Funkrad-/F10-Notruf, der nennt beides schon). Tower gibt bei etwa 5 NM die Landefreigabe. Jede Antwort auf die Frage bekommt „roger“; Enter schlägt „25 minutes fuel, one soul on board“ vor |
| Notruf am Boden | Der Funkrad-/F10-Notruf lautet „MAYDAY MAYDAY MAYDAY, Kutaisi Ground, Enfield 1 1, engine failure, shutting down.“ Antwort: „roger mayday, emergency services are on the way. Hold position.“ Ohne Art des Notfalls: „…, say nature of emergency.“ |
| „pan pan, pan pan, pan pan, …“ | Gleiches Verfahren: du hast Vorrang, aber anderer Verkehr wartet nicht |
| Zweiter Notruf während dein Notfall läuft | „roger mayday, continue as cleared.“ |
| „high key“ / „flameout, high key“ im eigenen Notfall (echter Flameout, auch im IMC) | „report low key.“ Bei „low key, gear down“: „runway two five, wind …, cleared to land.“ (SFO-Übung: nur VMC und ohne anderen Notfall) |
| „cancel emergency“ | Unter Radarführung: „roger, emergency cancelled, continue as cleared.“ Mit Landefreigabe: „roger, emergency cancelled, runway two five, cleared to land.“ Aus Initial oder Platzrunde: „Join left hand downwind, 2000 feet, report base.“ Sonst (weit draußen, kein Notfall) nur „roger.“ |
| „minimum fuel“, „low fuel“, „fuel critical“, „bingo“ | „roger minimum fuel, number 2, expect approach in 3 minutes.“ oder „…, expect no delay.“ Kein Vorrang |

- **Rad und F10:** **Notfall → MAYDAY / PAN PAN →** Triebwerksausfall, Treibstoff (nur MAYDAY), Hydraulik, Gefechtsschaden, Medizinisch, Vogelschlag.
- **Welcher Platz:** hast du keinen Platz genannt oder gewählt und bist auf keinen gerastet, geht der Notfall an den nächsten geeigneten eigenen oder neutralen Platz. Bahnen ab 1800 m werden bevorzugt.

**Was ein MAYDAY für alle anderen am Platz bedeutet**

| Wer | Was passiert |
|---|---|
| Flugzeuge innerhalb 15 NM, nicht im kurzen Endanflug | Platzrunde bzw. Führung verlassen und warten: „emergency in progress, leave the pattern, fly heading …, hold …, I will call you.“ |
| Abflüge | „hold short runway two five, emergency traffic inbound.“ |
| Landender Verkehr | Innerhalb 8 NM keine neuen Landefreigaben („continue approach, emergency traffic“). Innerhalb 4 NM: Durchstarten |
| Flugzeuge, die vor dem Notfall landen | „expedite vacating, emergency traffic 6 miles“ |

### Landebewertung und Debriefing

**Landebewertung**

Jedes Aufsetzen auf einer Bahn wird bewertet und als Text im Spiel gezeigt. Vier Teile bringen je bis zu 25 Punkte:

| Teil | 25 Punkte | Weniger |
|---|---|---|
| Gleitweg (mittlere Abweichung, Endanflug 0,3–3 NM) | ≤ 50 ft | ≤ 100 ft: 18, ≤ 200 ft: 10 |
| Mittellinie (Mittel, gleicher Abschnitt) | ≤ 15 m | ≤ 35 m: 18, ≤ 70 m: 10 |
| Aufsetzpunkt | 100–500 m hinter der Schwelle | ≤ 800 m: 15, weiter: 5, vor der Schwelle: 0 |
| Sinkrate | ≤ 300 ft/min | ≤ 500: 20, ≤ 700: 12 |

- Gleitweg und Mittellinie zählen nur, wenn du lang genug einen geraden Endanflug geflogen bist.
- **Ergebnis:** **OK** ab 85, **Fair** ab 70, **No grade** ab 50, sonst **Cut**. Die Zeile beginnt mit „Landebewertung Kutaisi Bahn 25: OK (88/100) – …“ und nennt Gleitweg, Mittellinie, Aufsetzpunkt und Sinkrate.

**Debriefing**

Das Debriefing sammelt:

- Landebewertungen und gezählte Platzrunden bzw. Übungsanflüge
- Anflüge ohne Initial-Meldung
- Verstöße mit Missionszeit, etwa „Verstoß: Start ohne Freigabe Kutaisi 25 (09:14)“
- die Zahl der vom Lotsen abgelehnten Sprüche
- Einträge von Range, Tanker, Träger und AWACS

Parkst du nach einem Flug, wird es automatisch gezeigt und unter `%LOCALAPPDATA%\Programs\DCS Theatre Control\debrief\<Datum>_<Uhrzeit>_<Rufzeichen>.txt` gespeichert. Jederzeit abrufbar über Rad oder F10 **Allgemein → Debriefing / Log → Debriefing**.

Gibt es den Dateinamen schon, erhält der nächste Bericht die Endung `-2.txt`, dann `-3.txt`. Ist der Zielordner gesperrt, legt DCS Theatre Control den fertigen Bericht unter `%LOCALAPPDATA%\DCS Theatre Control\pending-debriefs` ab. Die laufende App versucht den Export alle 30 Sekunden erneut, auch nach einem Neustart. Der Flug zählt dabei einmal im Logbuch. Meldet die App „nur im Arbeitsspeicher“, stelle vor dem Beenden den Schreibzugriff wieder her.

**Arten von Verstößen:** Start ohne Freigabe; Bahn ohne Freigabe betreten; Landung ohne Freigabe; Landung nach Durchstartanweisung; Luftraumverletzung; Bahn ohne Freigabe überquert; aus der Reihenfolge genommen; Rollen ohne Freigabe; Anflug ohne Kontakt; keine Landemeldung; Durchstarten ohne Meldung; kein Check-in bei Departure (IFR); kein Check-in bei Approach nach dem Fehlanflug; keine Meldung „leaving the control zone“; keine Meldung „clear of the zone“. Träger, Tanker und Range tragen eigene ein (Approach-Zeit ohne „commencing“ verstrichen, Kontakt bzw. Annäherung an einen Tanker ohne Freigabe, kein „off“ auf der Range).

**Logbuch**

Jeder Flug, der mit dem Debriefing endet, kommt ins Logbuch `%LOCALAPPDATA%\Programs\DCS Theatre Control\logbook.json`, eins je Spielername. Die letzte Zeile des Debriefings zeigt die Summen, zum Beispiel `Logbuch (12 Flüge): 9:40 h (FA-18C_hornet 7:10, F-16C_50 2:30), 23 Landungen (4 nachts) an 6 Plätzen, 9 Platzrunden, 11 Traps (3 nachts, 2 Case III), Boarding Rate 85 %, GPA 3.12, 2 Bolter, 5 Tankerkontakte, 1 Verstoß`.

- **Was zählt:** Flugzeit je Muster (vom ersten Mal über 30 m bis zum Debriefing), Landebewertungen je Platz, Platzrunden, LSO-Noten (ein Trap mit Seil, ein Bolter, GPA über alle benoteten Anflüge), Tankerkontakte, Range-Anflüge und Verstöße. Boarding Rate = Traps / (Traps + Bolter).
- **Nacht** ist nach dem Ende der bürgerlichen Dämmerung (Sonne mehr als 6° unter dem Horizont). Landebewertungen und LSO-Noten bei Nacht stehen im Debriefing mit „(Nacht)“, Case-III-Traps mit „(Case III)“.
- **Meilensteine** stehen als eigene Zeilen, zum Beispiel `Meilenstein: erste Nachtlandung`, `Meilenstein: erster Case-III-Trap`, `Meilenstein: 100. Landung`, `Meilenstein: erster Tankerkontakt`, `Meilenstein: erster Flug mit F-16C_50`, `Meilenstein: 10 Flugstunden`.
- **Neu anfangen:** `logbook.json` löschen. Ist die Datei nicht lesbar, lässt DCS Theatre Control sie unverändert und sagt das im Debriefing.

### Prüfflug

Ein Fluglehrer fliegt auf dem Bordfunk mit und prüft drei Platzrunden, einen Anflug mit Durchstarten und eine Landung. Start mit „request checkride“ auf einer beliebigen Lotsenfrequenz oder über Rad/F10 **Allgemein → Prüfflug an/aus**. Du musst allein fliegen und höchstens 10 NM vom gewählten Platz entfernt sein. Den Funk machst du selbst: Touch and go, Low Approach und Full Stop beim Tower anfragen.

1. **Drei Platzrunden mit Touch and go.** Im Gegenanflug: Platzrundenhöhe ±100 ft, Kurs über Grund höchstens 10° neben der Gegenrichtung, Fahrt höchstens ±10 kt um die Mitte des Abschnitts.
2. **Anflug mit Durchstarten.** Ein ILS, wenn die Bahn eins hat, sonst ein Geradeaus-Anflug auf einem 3°-Gleitweg. Spätestens 3 NM vor der Schwelle auf dem Endanflug. Von 3 bis 0,5 NM innerhalb von drei Vierteln des Vollausschlags: Landekurs 1,9°, Gleitweg 0,5°. Der Lehrer sagt bei 200 ft über dem Platz „Minimums“. Dann durchstarten, nicht unter 150 ft.
3. **Landung mit Full Stop in der Aufsetzzone:** hinter der Schwelle und innerhalb der ersten 900 m (bei kurzen Bahnen im ersten Drittel).

- Eine Abweichung zählt, wenn sie 5 s dauert. Der Lehrer sagt sie einmal pro Abschnitt an („Check altitude.“, „Check heading.“, „Check glide slope.“, „Check localizer.“).
- Nach der Landung hörst du „Checkride complete. Passed, well done.“ oder „Not passed:“ mit den Punkten. Im Debriefing stehen die Einzelheiten, zum Beispiel `Prüfflug Kutaisi: nicht bestanden – Platzrunde 2: Höhe +180 ft, Aufsetzen 1100 m hinter der Schwelle, Aufsetzzone bis 830 m`. Das Logbuch zählt Prüfflüge und wie viele bestanden sind.
- „cancel checkride“ oder der Rad-Eintrag noch einmal beendet ihn. Mehr als 15 NM vom Platz weg bricht ihn ebenfalls ab.

### Meldepflicht

**Grundsatz:** Du meldest deine Position selbst, wie im echten Militärflugbetrieb. Der Lotse meldet sie nicht für dich. Meldest du nicht, kommt zuerst eine Aufforderung. Meldest du dann immer noch nicht, folgt eine echte Konsequenz: keine Freigabe, Durchstarten, Wave-off oder keine Radarbetreuung. Verstöße stehen im Debriefing.

| Pflichtmeldung (was du sagst) | Aufforderung ohne Meldung | Konsequenz, wenn weiter keine kommt |
|---|---|---|
| **Initial:** „Kutaisi Tower, Enfield 1-1, initial runway 25“ | Am Initial: „report initial“ | 1 NM hinter dem Initial: „no break clearance, continue straight through, re-enter initial runway two five, report initial.“ |
| **Overhead:** „…, overhead“ | Über dem Platz (0,7 NM): „report overhead“ | 1,5 NM später: „no clearance to join, remain outside the pattern, say intentions.“ |
| **CRP** (Kutaisi): „…, C R P north“ | Erst wenn der CRP hinter dir liegt (du also ohne Meldung darüber weg bist), Approach: „report C R P north“. Melden kannst du ab 2,5 NM vor dem Punkt und auch genau darüber. | 2 NM danach: „say position, remain outside the control zone“ (keine Übergabe) |
| **Landemeldung:** Platzrunde „base, gear down (full stop)“; geradeaus oder ILS „four mile final, gear down“ | Bei etwa 2,5 NM im Endanflug oder im Queranflug: „report final“ | Innerhalb 0,8 NM bzw. unter 300 ft: „go around, no landing clearance, …, report base“ (IFR oder geradeaus: Fehlanflug), dazu ein Verstoß |
| **Erstanruf vor dem Einflug in die Zone** (Approach oder Tower) | Zonenwache: „…, say intentions“ | Innerhalb 1 NM im Endanflug: „go around, you are not cleared to land“, dazu ein Verstoß |
| **Tower-Check-in nach „contact Tower“** („…Tower, Enfield 1-1, initial / overhead / four mile final“) | Nur wenn Tower eine eigene Frequenz hat: nach 60 s oder innerhalb 5 NM vom Platz sagt Approach „contact Kutaisi Tower now, <Frequenz>“ (auf gemeinsamer Frequenz gelten die Aufforderungen oben) | Keine Landefreigabe; es gilt die Regel zur Landemeldung oben |
| **Durchstarten:** „…, going around“ | „I show you going around, confirm?“ | Landefreigabe aufgehoben, „…, report base“, dazu ein Verstoß |
| **Departure-Check-in:** „…Departure, Enfield 1-1, airborne, passing 2000“ | 60 s nach der Übergabe oder am Zonenrand, Tower: „contact Kutaisi Approach now“ (eigene Departure-Frequenz: „contact Kutaisi Departure now, <Frequenz>“) | 60 s später: „no contact with Kutaisi Approach, radar service not provided“. IFR: Verstoß. VFR: „…, squawk 7000, frequency change approved“ |
| **Check-in nach Fehlanflug:** „…Approach, missed approach, climbing 3000“ | Nach 45 s, Tower: „contact Kutaisi Approach now“ | 60 s später: „no contact with Kutaisi Approach, continue runway heading, maintain 3000, …“, keine Führung bis zu deinem Check-in, dazu ein Verstoß |
| **Verlassen der Kontrollzone** (nach „report leaving the control zone“): „…, leaving the control zone“ | Am Rand oder am Ausflug-CRP: „report leaving the control zone“ | 1 NM draußen: „I show you clear of the zone, radar service terminated, resume own navigation, squawk 7000, …“, dazu ein Verstoß |
| **Durchflug beendet:** „…, clear of the zone“ | 0,5 NM draußen: „report clear of the zone“ | 1 NM draußen: „I show you clear of the zone, frequency change approved“, dazu ein Verstoß |
| **Rollen zum Parkplatz:** „…Ground, runway vacated, request taxi to parking“ | „contact Kutaisi Ground“ (30 s nach dem Abrollen) | Schneller als 5 kt und mehr als 150 m von der Bahn ohne Freigabe: „hold position, you are not cleared to taxi. Request taxi.“, dazu ein Verstoß |
| **Startbereit** (auch nach Spawn auf der Bahn): „…, ready for departure“ | keine | Losrollen ohne Freigabe: „stop immediately, … You are not cleared for takeoff.“, dazu ein Verstoß |

In einem Holding am Platz meldest du „established“ nicht. Approach ruft dich zu deiner erwarteten Anflugzeit.

**Diese Sprüche bleiben Sache des Lotsen:** Radarführung, Verkehrsinformationen und Verkehrswarnungen, Tiefflugwarnungen, „check wheels down“, Durchstarten wegen belegter Bahn oder Notfall, die Startfreigabe nach „ready“, Stopp-Rufe, die Übergabe Tower → Departure bei etwa 500 ft, PAR-Korrekturen, Rollkonflikte, „extend downwind“ und „turn base“, Notlandefreigaben, die Anflugfreigabe, sobald du eingerichtet bist, und die Zonenwache.

Derselbe Grundsatz gilt am Träger (Ball-Call, commencing, see you at ten), am Tanker (visual, pre-contact) und auf der Range (in hot, off); siehe die jeweiligen Kapitel.

### Phrasentabelle

Schlüsselwörter werden überall im Spruch erkannt. Beginne mit „<Platz> <Lotse>, <Rufzeichen>, …“.

| Du sagst (Schlüsselwörter) | Wo | Was passiert |
|---|---|---|
| „request startup“, „start up“, „request engine start“, „ready to start“ | Ground | Anlassen frei (der erste Anruf ergänzt ATIS, Bahn und QNH) |
| „request taxi“ (+ „departure north“, + „runway 07“) | Ground | Rollen zum Rollhalt, Squawk, hold short |
| „request startup and taxi“ | Ground | Beides auf einmal |
| „request progressive taxi“ | Ground, beim Rollen | Richtungsangaben zum Rollhalt bzw. Parkplatz |
| „say again taxi route“ | Ground, beim Rollen | Wiederholt die Rollroute |
| „request crossing runway two one left“ | Ground, beim Rollen | Freigabe zum Queren dieser Bahn, oder „hold short“, bis sie frei ist |
| „request IFR clearance (to Batumi)“, „clearance“, „IFR to“ | Ground (in der Luft: Approach) | IFR-Freigabe mit Squawk; Code zurücklesen → „readback correct“ |
| „ready“, „ready for departure“, „holding short“ (+ „closed pattern“) | Tower | Startfreigabe, line up and wait oder hold short |
| „abort“, „rejecting“, „stopping“, „cancel takeoff“ | Tower, mit Freigabe oder aufgerollt | Freigabe aufgehoben, „vacate …, report ready for departure“ |
| „airborne“, „passing 2000“, „climbing“, „departed“, „out of“, „with you“ | Departure/Approach nach dem Start | Radar contact (bei Bedarf erst Squawk) |
| „leaving the control zone“ | Approach, nach Aufforderung | Abgemeldet, squawk 7000 |
| „inbound (for landing)“, „landing“, „recovery“, „rejoin“, „full stop“ | Approach (Tower innerhalb 4 NM) | Radarführung, Holding oder Einflug in die Platzrunde |
| „inbound for pattern work, touch and go“ | Approach | Führung, dann Platzrunden |
| „request straight in“, „VFR straight in“, „request vectors to final“, „ILS“, „instrument“, „TACAN/VOR/PAR approach“, „radar approach“, „IFR“ | Approach | Geradeaus- oder Instrumentenanflug |
| „request visual approach“ / „field in sight“, „runway in sight“, „have the field“ | Approach | Sichtanflug, sobald der Platz gemeldet ist |
| „VFR“, „cancel IFR“, „visual recovery“ | Approach | Overhead bzw. Initial statt Instrumentenanflug (nur VFR-Wetter) |
| „request runway 07“ / „runway 30 left“ | Alle | Bahnwunsch (bis 10 kt Rückenwind) |
| „request higher/lower“, „request 6000 feet“, „request flight level 200“ | Approach | Neue Höhe oder „unable“ |
| „request heading 270“, „request direct (Batumi)“ | Approach | Kurs genehmigt bzw. direkt / „unable“ |
| „<n> knots“, „airspeed 340“, „slowing“, „unable speed“ | Approach, nach „say airspeed“ | roger / eine Korrektur / resume normal speed |
| „C R P north/south/east/west“ | Approach (Kutaisi) | Zum Initial oder Overhead geschickt, Übergabe an Tower |
| „initial (runway 25)“ (+ „2 second break“) | Tower | Break-Freigabe oder „negative, … report initial“ |
| „overhead“ | Tower | Einflug in den Gegenanflug oder Führung zum Overhead |
| „downwind“, „base“, „break“ | Tower | Reihenfolge; „base“ nach dem Break = Landemeldung |
| „final“ (+ „full stop“ / „touch and go“ / „low approach“ / „the option“) | Tower | Lande- bzw. Optionsfreigabe, Reihenfolge oder „negative“ |
| „touch and go“, „closed pattern“, „pattern work“, „circuits“, „practice“ | Tower | Platzrunden genehmigt, Runden gezählt |
| „low approach“, „practice ILS“, „low pass“, „fly by“, „the option“, „full stop“ | Tower/Approach | Setzt die Option für den nächsten Anflug |
| „going around“, „go around“, „missed approach“, „going missed“ | Tower/Approach | Durchstarten in die Platzrunde oder Fehlanflug (IFR) |
| „cancel approach“, „abort landing“, „leaving the pattern“ | Approach/Tower | Anflug abgebrochen, eigene Navigation |
| „request zone transit“, „crossing“, „overflight“, „pass through“ / „clear of the zone“ | Approach (Tower innerhalb 5 NM) | Durchflugfreigabe / abgemeldet |
| „request checkride“ / „cancel checkride“ (beliebige Frequenz) | Fluglehrer (Bordfunk) | Prüfflug-Aufgaben / beendet |
| „request flight following“, „radar service“, „traffic advisories“ / „cancel flight following“, „leaving frequency“ | Approach | Flight Following an / aus |
| „traffic in sight“, „tally“, „looking“, „negative contact“, „no joy“, „blind“ | Approach/Tower | „roger“, Hinweisstatus vermerkt |
| „terrain in sight“ | Approach | Geländewarnung quittiert |
| „request separate landing“, „split“, „radar trail“ | Approach (Rotten) | Jedes Mitglied meldet einzeln |
| „runway vacated“, „clear of runway“, „taxi to parking“ | Ground nach der Landung | Rollen zum Parkplatz |
| „mayday“, „pan pan“ / „cancel emergency“ | Alle | Notfallverfahren / Notfall beendet |
| „minimum fuel“, „low fuel“, „fuel critical“, „bingo“ | Approach/Tower | Quittiert, Reihenfolge und Verzögerung |
| „unable“ | Alle | „roger, say intentions“ (am Boden: „hold position“) |
| „say again“, „repeat“, „say last“, „didn't copy“ | Alle | Letzter Spruch wiederholt bzw. aktualisiert |
| „confirm …“, „verify …“ | Alle | „affirm …“ / „negative …“ oder Wiederholung |
| „radio check“, „comm check“, „how do you read“ | Alle | „read you five“ |
| „request weather“, „QNH“, „wind“, „which runway“, „runway in use“ | Alle | Wind, QNH, aktive Bahn |
| „good day“, „thanks“, „bye“ | Alle | „good day“ |
| „roger“, „wilco“, „copy“, „start up approved“, nur das Rufzeichen, Readback von Zahlen | Alle | Keine Antwort |

Enter im Rad sendet immer den vorgeschlagenen nächsten Spruch oder die Antwort auf die letzte Frage des Lotsen.

### Warbirds / WWII

DCS Theatre Control hat einen 1944-Modus für Warbirds, gebaut aus dem Community-Addon DCS-ATC-WWII von boatmpls (GPL-3.0). Er gilt je Pilot: eine P-51 auf dem Kaukasus bekommt 1944-Funk, eine F-16 daneben bleibt modern. Die Einstellung `"Warbirds"` in der config.jsonc entscheidet, wer als Warbird-Pilot zählt:

- `"auto"` (Standard): die Karte ist Normandy, The Channel oder Marianas WWII, oder dein Flugzeugtyp ist P-51, TF-51, P-47, F4U, Bf 109, FW 190, Spitfire, I-16, Mosquito, C-47, A-20, B-17 oder Ju 88.
- `"on"`: immer. `"off"`: nie.

Was sich für einen Warbird-Piloten ändert (Teil 1 des Modus, nur Funk):

- **Einheiten:** Geschwindigkeiten vom Lotsen kommen in Meilen pro Stunde („reduce speed to 205 miles per hour“), der Höhenmesser in inHg („altimeter two niner niner two“), außer `"AltimeterUnit"` steht auf `"hpa"`.
- **Kein Instrumentenflug:** ein VFR-Abflug wird nie abgelehnt, weil der Platz IFR hat, und es gibt kein „advise ready to copy IFR clearance“, kein ILS und keine Instrumentenbedingungen in der ATIS.
- **Kein Radardienst:** keine Squawk-Codes, kein „radar service terminated“, keine Warnungen vor Mindesthöhe, Gelände oder „check altitude“. Aus „radar contact“ wird „receiving you“.
- **1944-Wortlaut:** Ground, Approach und Departure eines Platzes melden sich alle als „<Platz> Tower“, der AWACS oder die GCI als „Fighter Control“. Deine Sprüche und die Antworten nutzen die 1944-Phrasen, zum Beispiel „request permission to start engines“, „ready for takeoff“, „cleared to start engines“, „clear the runway when able“, „bandit“ statt „bogey“, „formation“ statt „group“. Das ändert, was du hörst und liest, nicht, was DCS Theatre Control versteht.
- **Platzrunde:** auf den WWII-Karten bekommt ein Platz ohne Chart-Daten 1000 ft über dem Platz als Platzrundenhöhe (sonst 1500 ft).
- **Erkennung:** „finals“, „tallyho“, „dispersal“, „injun“ und „request bandit dope“ werden verstanden (für alle).
- **Charts:** `charts\charts-warbirds.jsonc` (90 Plätze Normandy und Channel von boatmpls) wird wie deine eigenen `charts*.jsonc` geladen.

Teil 2, Funkrad und F10-Menü eines Warbird-Piloten:

- **1944-Beschriftungen:** „Request Engine Start“, „Request Taxi“, „Ready for Takeoff“, „Going Around“, „Request Tactical Picture“, „Request Bandit Dope“, „Mayday / Emergency“, „Altimeter & Weather“ und so weiter. Die Sprüche dahinter sind dieselben.
- **Nichts Modernes:** keine Einträge für IFR-Clearance, Progressive Taxi, ILS / Geradeausanflug, Platzrundenmeldungen (Initial, Overhead, Base), Tanker, Center, PAN PAN, ATIS und Prüfflug.
- **Ein „Tower“-Menü:** Ground, Tower und Approach sind zusammengelegt. In der Luft beginnt es mit **Inbound**, **Request Permission to Land** und **Clear of Traffic**; am Boden siehst du Start-up, Taxi und Ready for Takeoff. Die drei senden die vorhandenen Anrufe Inbound, Landeanfrage und „leaving the pattern“.
- **Flight / Wingman:** Rejoin Formation, Cover Me, Engage Bandits, Attack My Target, Attack Ground Targets, Finger Four und Return to Base gehen wie die gesprochenen Befehle an deine KI-Rottenflieger (nur auf diesem PC, derselbe Weg über das DCS-Funkmenü).
- **Streckenlotse (standardmäßig aus):** mit `"WarbirdCenter": true` in der config.jsonc bekommen die WWII-Karten einen Lotsen „Neptune Control“ (Normandy), „Channel Control“ (The Channel) oder „Forager Control“ (Marianas WWII), oder deinen eigenen `CenterSectors`-Eintrag ohne `"Gci"`. Er macht, was das Center auf anderen Karten macht: Check-in für Flight Following, Radarkontakt und die Übergabe an den Tower deines Ziels, im 1944-Wortlaut mit dem SCR-522-Klang. Die „Center“-Einträge erscheinen dann im Funkrad; fürs F10-Menü setze `warbirdCenter = true` in `DcsTheatreControlOptions.lua`. Fighter Control bleibt wie es ist.
- **Fighter Control:** der AWACS-Eintrag, mit den 1944-Namen und ohne Sort-, Tanker- und Gefechtsmeldungen.
- **F10-Menü:** gleiche Beschriftungen und dieselben ausgeblendeten Einträge, je Spieler beim Aufbau des Menüs entschieden (WWII-Karte oder Warbird-Typ). Das F10-Menü kennt die Einstellung `"Warbirds"` der config.jsonc nicht; um es dort zu erzwingen, setze `warbirds = "on"` oder `"off"` in `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`.
- Andere Flugzeuge behalten das normale Funkrad.

Teil 3, Anflug, Landung und Leuchtsignale:

- **Inbound** (*„inbound“*, *„returning to base“* oder der Funkrad-Eintrag): der Tower antwortet in einem Spruch, ohne Radarführung und ohne „contact Approach“. Du bekommst Entfernung und Kurs zum Platz (zwischen 1,5 und 120 NM), die Bahn in Benutzung, Linksplatzrunde oder Rechtsplatzrunde mit Höhe, Wind, Höhenmesser in inHg und den Verkehr in der Platzrunde innerhalb von 6 NM (*„Pattern is clear.“*, *„One aircraft in the pattern, 2 miles north of the field.“*, *„Two aircraft in the pattern.“*), dann *„Call for landing when in sight.“* Innerhalb von 4 NM geht der Anruf direkt in die Landefreigabe über.
- **Request Permission to Land** (*„permission to land“*, *„request landing“*, *„field in sight“* oder der Funkrad-Eintrag): *„cleared to land, green flare“* aus jeder Entfernung; die üblichen Prüfungen (Bahn belegt, Nummer zwei in der Folge, Notfallverkehr) liefern statt dessen die üblichen Antworten.
- **Clear of Traffic** (*„clear of traffic“*, *„leaving the pattern“*, *„leaving frequency“* nach dem Start): *„roger, clear of traffic, switch to Fighter Control“*. Du verlässt die Tower-Kontrolle.
- **Runway clear** nach der Landung (*„runway clear“*, *„clear of the runway“*): *„roger, clear of the runway, taxi to parking“* mit den normalen Rollanweisungen.
- **Very-Leuchtsignale** am Platz, 52 m neben der Bahnmitte, einige Sekunden nach der gesprochenen Freigabe: grün bei Start- und Landefreigabe und noch einmal im kurzen Endanflug (innerhalb von 1,8 NM, unter 950 ft), rot bei Durchstarten und „stop immediately“, gelb bei „hold short“ und „continue approach“. Dieselbe Farbe an einem Platz höchstens alle 8 Sekunden. Das Missionsskript feuert sie, dafür braucht es das DCS-Theatre-Control-Missionsskript (nicht nur die App).
- **Mayday:** die Antwort nennt zusätzlich den nächsten eigenen Flugplatz mit Entfernung und Kurs, und dieser Platz schießt drei rote Leuchtkugeln und orangen Rauch (einmal je Platz und 10 Minuten). Die Antwort endet mit „Switch to Channel B.“ und Kanal B wird auf diesen Platz gesetzt (siehe Teil 4).

Teil 4, Funkkristalle (SCR-522, Kanäle A bis D):

- **Woher die Kanäle kommen:** das Missionsskript liest die Kanäle 1 bis 4 des Funkgeräts deines Flugzeugs aus der Mission (A bis D); hat die Mission keine, nimmt es die Addon-Standardwerte je Typ (zum Beispiel 105,0 / 124,0 / 122,0 / 125,0 für die P-51D). Dazu findet es deinen Heimatplatz (der Flugplatz am nächsten zum Startpunkt, im Umkreis von 12 km) und das Ziel (der letzte Landepunkt deiner Route). Das gilt nur für Warbird-Slots.
- **Wer antwortet:** das wird je Pilot entschieden, die Platzfrequenzen der anderen Piloten ändern sich nicht. Ein Ruf auf **Kanal A** geht an den Tower deines Heimatplatzes, auf **Kanal B** an den Tower deines Zielplatzes, auf **Kanal C** an Fighter Control und auf **Kanal D** an deine Flight (Wingman-Befehle). Die Antwort kommt auf einem Kanal deines Funkgeräts, nie auf der UHF-Frequenz des Platzes: auf dem Kanal, auf dem du gerufen hast, sonst auf A für den Heimatplatz und B für den Zielplatz. Das SCR-522 kann nur VHF, eine UHF-Frequenz auf deinem anderen SRS-Funkgerät wählt deshalb keinen Platz. Ein eingestellter Kanal A oder B bestimmt den Platz, auch wenn ein anderer Platz dieselbe Frequenz benutzt. Kanal B, C und D werden ebenfalls abgehört. Ein Jet auf derselben Frequenz wird wie bisher behandelt. Teilen sich A und B eine Frequenz, zählt Kanal B, sobald du in der Luft und mehr als 3 NM von zu Hause weg bist, sonst Kanal A.
- **Zielplatz (Kanal B):** das Missionsziel, solange du es nicht änderst. Sage *„channel B Azeville“*, *„set arrival Azeville“* oder *„destination Azeville“*, oder nimm im Funkrad **Allgemein > Set Arrival (Ch B)** (ersetzt für Warbirds „Platz wählen“: **Nearest** listet die 8 nächsten Flugplätze, die alphabetischen Seiten danach jeden Flugplatz der Karte). Die Antwort ist *„Channel B set to Azeville Tower.“* Der Platzname wird wie in jedem anderen Funkspruch erkannt; ein leicht falsch verstandener Name (*„Asville“*) wird in diesem Ruf trotzdem angenommen.
- **Show Radio Crystals** (Funkrad-Eintrag in Allgemein, oder *„check crystals“*, *„radio card“*): *„Radio crystals: Channel A Kutaisi Tower, Channel B Senaki Tower, Channel C Fighter Control, Channel D Flight.“* Es wird gesprochen und als Text im Spiel angezeigt.
- **Mayday** setzt Kanal B auf den genannten nächsten eigenen Platz.

Teil 5, Fighter Control (GCI):

- **Küstenradar:** auf den WWII-Karten haben beide Seiten ohne Config-Eintrag einen Radarlotsen, 250 NM um dich herum. Nur Flugzeuge über etwa 90 m (300 ft) AGL erscheinen darauf, ein Jäger dicht über dem Boden fliegt also darunter durch. Fighter Control meldet dann Bandits wie das AWACS, der `CenterSectors`-Eintrag in der Config ist nicht nötig. Rufe ihn auf Kanal C.
- **Kürzere Meldungen:** *„two bandits“* statt Typ und Zusatzangaben, *„single bandit“*, *„N formations“*. Das Bild nennt die nächsten 2 Formationen (eine dritte nur innerhalb von 45 NM) und zählt den Rest: *„2 additional formations further out“*.
- **Weniger Meldungen:** ungefragte Warnungen kommen höchstens alle 10 Sekunden, wenn der Bandit innerhalb von 8 NM oder merged ist, sonst alle 25 Sekunden. Eine zurückgehaltene Warnung entfällt. Antworten auf deine eigenen Anfragen werden nie zurückgehalten. Am Boden und in der Landephase gibt es keine Threat- und Merged-Meldungen.
- **Ground Target Report** (Funkrad-Eintrag in Fighter Control, oder *„ground target report“*, *„any ground targets“*, *„enemy armor“*, *„enemy tanks“*): die nächste gegnerische Boden- oder Schiffsgruppe innerhalb von 60 NM, nach Hauptart (tanks, armor, flak, artillery, convoy, troops, ships), mit Richtung relativ zu deinem Kurs (ahead, to your left, to your right, behind you), Entfernung und, wenn sie sich bewegt, ihrem Kurs: *„Mustang one one, Fighter Control, we have a report of enemy tanks 4 miles to your left, heading two seven zero.“* Das Missionsskript schickt die Gruppen alle 30 Sekunden (nur wenn die Mission einen Warbird-Slot mit Funkkristallen hat). Im F10-Menü gibt es dafür keinen Eintrag.

Teil 6, Ton, Stimmen und Handbuch:

- **SCR-522-Klang:** jeder Funkspruch an oder von einem Warbird-Piloten bekommt den Röhrenfunk-Klang (Band 420 bis 2350 Hz, weiches Clipping, leichtes Flattern, Rauschen und ein Squelch-Klick am Ende) statt des normalen Funkeffekts. Er entfällt bei `"RadioFx": false`.
- **Stimmen:** Fighter Control spricht mit en_GB-alan-medium, der Tower jedes Platzes mit en_US-ryan-medium oder en_US-bryce-medium (eine Stimme je Platz), wenn das Modell installiert ist und du für die Rolle in `"Voices"` keine eigene Stimme gesetzt hast.
- **Kneeboard:** auf einer WWII-Karte oder wenn du einen Warbird fliegst, sind drei bebilderte Seiten von boatmpls (Funk und Rad, Flugablauf, Sprache und Brevity) die ersten Kneeboard-Seiten. Sie werden aus `kneeboard\warbirds` im Programmordner kopiert; angefasst werden nur Dateien, die DCS Theatre Control selbst schreibt.
- **Handbuch:** [Warbirds Pilot Manual 1944](warbirds/Warbirds_Pilot_Manual_1944.html) (druckbar, von boatmpls, englisch), auch in `docs\warbirds` im Programmordner.

Umstieg vom Addon DCS-ATC-WWII: das Addon muss nicht deinstalliert werden. Der Installer und das Update aus der App räumen seine Reste nach exakten Namen weg: `DcsAtcWarbirds.dll`, `FfmpegWarbirds.exe`, `DcsAtc.exe.bak` und die alte `charts-warbirds.jsonc` im Programmordner (sie würde vor `charts\charts-warbirds.jsonc` gelesen), `warbirds-kneeboard`, die Installer-Skripte des Addons, sein `DcsAtcWarbirds.lua`, `DcsAtcWarbirdsWing.lua` und die `.bak`-Dateien in `Scripts\DcsTheatreControl` und `Scripts\Hooks`, seine Kneeboard-Seiten `ATC-1-Radio.png`, `ATC-2-Flight.png` und `ATC-3-Voice.png` sowie seine Temp-Dateien. Das normale `ffmpeg.exe` kommt aus `ffmpeg-stock.exe` zurück. Deine Einstellungen bleiben (`config.jsonc`, `DcsTheatreControlOptions.lua`). Das Addon hat möglicherweise zwei `CenterSectors`-Einträge „Fighter Control“ (130.0 MHz, `"Gci": true`) in die config.jsonc geschrieben; sie werden statt des eingebauten Küstenradars genutzt, lösche sie also.

Das Crew-Chief-Menü des Addons folgt in einem späteren Teil.

## Carrier-Betrieb

DCS Theatre Control übernimmt den Funk für jeden eigenen Träger in der Mission: Marshal, Tower (Air Boss), Approach, Departure und Paddles (LSO). Der eingebaute DCS-Trägerfunk (Marshal, Air Boss, LSO) ist abgeschaltet, solange DCS Theatre Control läuft. DCS Theatre Control spawnt keine Schiffe oder Flugzeuge, es arbeitet nur mit Trägern und Flugzeugen, die schon in der Mission sind.

### Unterstützte Träger

Erkannt wird jede Schiffsgruppe, deren erste Einheit ein Supercarrier oder Träger ist: Nimitz-Klasse / CVN, Stennis, Forrestal, Kuznetsov und Tarawa. Bei Schrägdeck-Trägern liegt das Final Bearing links vom Schiffskurs (BRC): etwa 9° bei Nimitz-Klasse und Forrestal, etwa 8° bei der Kuznetsov. Jede Klasse hat für den LSO ihre eigene Deckhöhe, Seilpositionen und ihren Gleitwinkel (Kuznetsov 4°). Die Tarawa hat ein gerades Deck und keine Seile, ihr Final Bearing ist gleich dem BRC und die Note nennt kein Seil.

Die Seite **Carrier** im Funkrad erscheint nur, wenn die Mission einen Träger enthält.

### Frequenzen

Ohne weitere Einstellung teilen sich alle Trägerstationen eine Frequenz: Marshal, Tower, Approach, Departure, Paddles und Strike.

| Quelle | Frequenz |
|---|---|
| Funkfrequenz der Trägereinheit im Missionseditor | Gilt, wenn gesetzt |
| Eintrag `"Carrier"` in `"Frequencies"` in `config.jsonc` | Gilt, wenn die Mission keine setzt. Standard **127.5** |

Der Schlüssel `"Carrier"` steht nicht in der installierten `config.jsonc`-Vorlage, DCS Theatre Control ergänzt den Standard aber automatisch. Zum Ändern den Schlüssel selbst eintragen:

```jsonc
"Frequencies": { "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5,
                 "Range": 267.5, "AWACS": 251.5, "Tanker": 255.5, "Carrier": 127.5 },
```

**Eigene Frequenz je Station.** In `frequencies.jsonc` (siehe [Eigene Frequenzen je Platz](#eigene-frequenzen-je-platz)) gibt ein Eintrag `"Carrier"` jeder Station ihre eigene Frequenz, für alle Träger auf jeder Karte:

```jsonc
"Carrier": { "Marshal": 285.0, "Approach": 282.0, "Paddles": 282.0, "Tower": 308.0, "Departure": 297.6, "Strike": 271.0 },
```

Stationen ohne Eintrag bleiben auf der Trägerfrequenz. Jede Station sendet dann auf ihrer eigenen Frequenz, DCS Theatre Control hört alle ab, und die Übergaben nennen die Frequenz („switch Approach two eight two decimal zero“). Bei der Übergabe das Funkgerät umschalten. Das Funkrad zeigt weiter die Trägerfrequenz. Red Crown nimmt die Frequenz aus `"RedCrown"` in diesem Eintrag, sonst die des Kreuzers aus der Mission, sonst `"RedCrown"` aus config.jsonc. Der Eintrag gilt unter jeder Überschrift der Datei.

**Bordnummer (Modex).** Hat dein Flugzeug im Missionseditor eine Bordnummer, rufen dich die Trägerstationen damit statt mit dem Rufzeichen: „one zero three, Marshal, case one recovery …“. Genauso meldest du dich: „Marshal, 103, marking mom's 345 for 55, angels 17, low state 11.6“. Flugzeuge aus dynamischen Slots haben keine Bordnummer und behalten das Rufzeichen.

Mit SRS geht alles, was du auf einer Trägerfrequenz sendest, an den Träger. Ohne SRS (nur Sprechtaste) schickt DCS Theatre Control einen Spruch an den Träger, wenn:

- er *Marshal*, *mother*, *Paddles*, *ball*, *Clara*, *carrier* oder *pigeons* enthält, oder
- du schon eingecheckt bist und er *initial*, *see you at*, *commencing*, *Charlie*, *platform*, *state*, *radial*, *DME*, *needles*, *up and …*, *down and …* oder *on and on* enthält.

Du kannst den Träger auch unter Funkrad → Allgemein → **Platz wählen** auswählen. Sprüche ohne Stationsnamen gehen dann bis zur Landung an den Träger.

Die Trägerstimmen kommen aus `"Voices"` → `"Carrier"` in `config.jsonc`. Standard ist `"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02"`, jede Station bekommt eine der beiden Stimmen.

### Welcher Case geflogen wird

DCS Theatre Control wählt den Case beim Check-in nach Wetter und Tageszeit:

| Case | Bedingungen |
|---|---|
| **Case I** | Tag, Wolkenuntergrenze mindestens 3000 ft, Sicht mindestens 5 NM |
| **Case II** | Tag, Wolkenuntergrenze 1000–3000 ft |
| **Case III** | Nacht (von ½ Stunde nach Sonnenuntergang bis ½ Stunde vor Sonnenaufgang, wie in CV NATOPS), Wolkenuntergrenze unter 1000 ft oder Sicht unter 5 NM |

Der Case bleibt für deine ganze Recovery gleich. Mit Recovery-Fenstern (unten) wird der Case fürs ganze Fenster festgelegt, wenn das Schiff in den Wind dreht; wird das Wetter im Fenster schlechter, kann er strenger werden (I → II → III), nie milder.

### Das Schiff dreht in den Wind

Solange ein Spieler in der Recovery ist oder startet oder Missions-KI auf dem Schiff landet, steuert DCS Theatre Control die Trägergruppe in den Wind. Mit Recovery-Fenstern dreht das Schiff nur fürs Fenster (siehe unten). Kurs und Fahrt werden genau berechnet, mit dem Fahrtwind des Schiffs: Bei der Recovery kommt der Wind genau längs des Winkeldecks, bei einem Start ohne Recovery genau über den Bug (Bug-Katapulte). Ziel sind 27 kt Wind über Deck; `"CarrierWod"` in config.jsonc setzt den Wert je Flugzeugtyp (z. B. `{ "F-14": 30 }`), bei mehreren Typen in der Recovery gilt der höchste. Das Schiff läuft 5–30 kt (Tarawa höchstens 24 kt). Liegt innerhalb etwa 5 NM voraus Land, dreht das Schiff nicht, und Marshal nennt dir den tatsächlich gefahrenen Kurs. Etwa 3 Minuten nach der letzten Landung bzw. dem letzten Start kehrt das Schiff auf seine Missionsroute zurück.

### Recovery-Fenster (Cyclic Ops)

Echte Träger starten und landen in festen Zyklen. Zwischen den Fenstern fährt das Schiff seine geplante Route. `"CarrierOps"` wählt, wie DCS Theatre Control den Träger führt (auch im Einstellungsfenster, Seite *Funk & Verkehr*, und je Mission über `DCSTC_CONFIG`):

| `"CarrierOps"` | Verhalten |
|---|---|
| `"flex"` (Standard) | Recovery auf Abruf: Das Schiff dreht in den Wind, sobald sich jemand meldet oder rollt, landen geht jederzeit. |
| `"cyclic"` | Feste Recovery-Fenster, standardmäßig jede Stunde von xx:30 bis xx:55 Missionszeit (`"CarrierWindowStart"` 30, `"CarrierWindowLength"` 25, `"CarrierCycle"` 60). |

Mit `"cyclic"`:

- **10 Minuten vor dem Fenster** dreht das Schiff in den Wind, und der Case wird fürs Fenster festgelegt. Marshal sagt es einmal allen im Holding: „99, Marshal, case one recovery, expected BRC zero four zero, altimeter two niner niner two, Charlie time three zero.“
- **Check-in außerhalb des Fensters:** Du bekommst einen Platz im nächsten Fenster (Case I: Angels und eine Charlie-Zeit im Fenster, Case II/III: eine Anflugzeit, mit der du im Fenster an der Rampe bist). Ein Texthinweis nennt Fenster und Drehzeit: *Recovery-Fenster 10:30 bis 10:55: Das Schiff dreht ab 10:20 in den Wind.*
- **Fensterende:** Hat schon jemand den Stack oder den Marshal-Punkt verlassen, wird das Fenster um bis zu 10 Minuten verlängert. Danach kehrt das Schiff auf seine Route zurück.
- **Starts:** Auf dem Deck nennt ein Hinweis das nächste Fenster. Rollst du außerhalb des Fensters zum Katapult, dreht das Schiff trotzdem (ein Start ohne Wind wäre gefährlich).
- **Missions-KI**, die auf dem Schiff landet, dreht es immer in den Wind, auch außerhalb des Fensters (die DCS-KI wartet nicht).
- Wenig Sprit oder ein Notfall bekommt sofort eine Recovery, auch außerhalb des Fensters (siehe *Vorrang* unten).

Fenster brauchen die Missionsuhr aus dem Missionsskript. Ohne sie bleibt der Träger auf Abruf.

### Funkrad: Seite Carrier

| Rad-Eintrag | Gesendet wird |
|---|---|
| Marshal check in | `Marshal, Enfield 1 1, checking in, mother's 180 for 35, angels 18, state 6.2.` (Peilung und Entfernung vom Schiff, Höhe und Sprit werden automatisch eingesetzt) |
| See you at | `Enfield 1 1, see you at angels.` |
| Initial | `Enfield 1 1, initial.` (Case I: nur ein Texthinweis, siehe unten) |
| Commencing | `Enfield 1 1, commencing.` |
| Platform | `Enfield 1 1, platform.` |
| Ball | `Enfield 1 1, Hornet ball, 5.2.` (Typ und Sprit werden eingesetzt) |
| Clara | `Enfield 1 1, Hornet Clara, 5.2.` |
| Pigeons | `Enfield 1 1, pigeons.` |
| Strike check in / check out | `Strike, Enfield 1 1, checking in.` / `checking out.` (in der Luft, vor dem Marshal-Check-in) |
| Red Crown check in / check out | `Red Crown, Enfield 1 1, checking in.` / `checking out.` (nur mit eigenem Kreuzer in der Mission) |

**ENTER** (oder **0**) am offenen Rad sendet den Spruch, der zur Lage passt. Hat dich ein Lotse gerade etwas gefragt, sendet ENTER die Antwort:

- nach „call the ball“ deinen Ball-Call mit Typ und Sprit;
- nach „say needles“ das, was deine ACLS-Nadeln zeigen sollten;
- nach „report see me“ *see you at angels N*, nach „report commencing“ *commencing, angels N, state X*, nach „report see you at ten“ *see you at ten*.

Sonst folgt ENTER der Recovery: *Marshal, checking in* → *see you at angels* (Case I) bzw. *commencing* (Case II/III) → *platform* → *see you at ten* (Case II, innerhalb 12 NM vom Schiff) → *ball* (nach „call the ball“). Jede Meldung wird nur einmal angeboten: nach „see you at“ bietet ENTER im Holding nichts mehr an, *platform* nur bis zum Radarkontakt bei Approach (nach einem Bolter nicht wieder). Im Case I gibt es nach Charlie nichts zu senden (zip lip). Nach einem Katapultstart in Case II/III sendet ENTER *airborne*, dann *on top, angels N*. Auf dem Deck sendet es nichts.

Der Sprit in Check-in und Ball-Call wird nur für Trägertypen mit bekannter Tankgröße eingesetzt: Hornet, Tomcat, Viking, Hawkeye und Harrier.

### Check-in bei Marshal (alle Cases)

Check in etwa 50 NM vorher. Nenne deine Position vom Schiff, Höhe und Sprit:

> **Du:** "Marshal, Enfield 1-1, mother's 360 for 35, angels 18, state 6.2."

Wörter, die einen Check-in auslösen: *Marshal*, *mother*, *check in* / *checking in*, *inbound*, *recovery* oder *state*. Der gemeldete Sprit wird gegen Bingo geprüft (siehe unten).

**Antwort Case I:**

> **Marshal:** "Enfield one one, Marshal, case one recovery, expected BRC three five four, altimeter two niner niner two, hold angels 2, expected Charlie zero seven, report see me."

Dazu ein Texthinweis: *Holding über dem Schiff in Angels 2, Linkskreise (ca. 5 NM Ø). Warten auf „signal Charlie“.*

**Antwort Case II/III:**

> **Marshal:** "Enfield one one, Marshal, case three recovery, CV-1 approach, expected final bearing three four five, altimeter two niner niner two, mother's weather, ceiling 700 feet, visibility 3 miles. Marshal mother's one six five radial, 21 DME, angels 6. Expected approach time zero seven."

Das Schiffswetter nennt die Wolkenuntergrenze nur bei aufgelockerter oder geschlossener Bewölkung.

Dazu ein Texthinweis mit dem Weg zum Marshal-Punkt (Radial 165, 21 DME, TACAN 73X, Angels 6; dort Holding, zur Anflugzeit „commencing“ melden).

- **Holding-Höhen:** Case I ab Angels 2 aufwärts. Case II/III ab Angels 6 aufwärts, der Marshal-Punkt liegt bei (Angels + 15) DME auf dem Gegenkurs des Final Bearing. Jedes Flugzeug bekommt die nächste freie Höhe.
- **Zeiten:** als Minuten nach der vollen Stunde („zero seven“ heißt hh:07). Der Stack wird der Reihe nach abgearbeitet:
  - Case I: Die Charlie-Zeit ist die Zeit, zu der du **an der Rampe** erwartet wirst (CNATRA P-1211). Du verlässt den Stack etwa 3 Minuten vorher (20 s mehr je 1000 ft über Angels 2). Charlie-Zeiten im Abstand von 90 s, die erste mindestens 2 Minuten nach dem Check-in plus der Weg zur Rampe.
  - Case II/III: Anflugzeiten im Abstand von 1 Minute, die erste mindestens 5 Minuten nach dem Check-in, oder später, wenn du noch weit vom Marshal-Punkt bist.
  - **Vorrang:** Fiele dein Sprit vor deinem Platz unter Bingo, oder meldest du einen Notfall (*emergency*, *mayday*, *pan pan*, *minimum fuel*), bekommst du den frühesten Platz. Jeder, vor dem du landest, rückt einen Platz nach hinten und hört es einmal: „Enfield three three, Marshal, new expected Charlie three four.“
- **Höhenmesser** nach `"AltimeterUnit"` (Standard `"auto"`): westliche Typen hören inHg („altimeter two niner niner two“), andere hPa („QNH one zero one three“).

Sprüche im Holding:

| Du sagst | Antwort |
|---|---|
| Case I: "Enfield 1-1, see you at angels 2" (Antwort auf „report see me“) | "Enfield one one, update state, switch Tower." Dann deinen Sprit nennen: "Enfield 1-1, 5.9" → "Enfield one one, Marshal, roger, state five point niner." (ENTER bietet `state 5.9` an). Mit Sprit schon im Spruch („see you at angels 2, state 5.9“): "Enfield one one, roger, switch Tower." Ab dann antwortet dir der Tower (ein zweites „see you at“ bekommt „roger“). |
| Case II/III: "see you at angels 6", oder *established*, *holding*, *in the stack* | "Enfield one one, roger." |
| Case II/III, Rücklesen: "Enfield 1-1, 165 radial, 21 DME, angels 6" | "Enfield one one, readback correct." Ein falscher Wert wird korrigiert: "Enfield one one, negative, angels 6." Das Rücklesen ist kein neuer Check-in; deine EAT bleibt. |
| "Enfield 1-1, state 4.5" | "Enfield one one, Marshal, roger, state four point five." (unter Bingo: dein Bingo-Signal, siehe unten) |
| "Marshal, Enfield 1-1, pigeons" (auch *TACAN*, *say position*) | "Enfield one one, mother bears 180, 35 miles, expected BRC 354, TACAN seven three X-ray, ICLS channel one one." |

### Case I

**1. Holding und Charlie.** Kreise in deinen zugewiesenen Angels über dem Schiff links herum. Wird die Höhe unter dir frei (der dort hat Charlie bekommen oder ist weg), sinkst du selbst dorthin, ohne Funk; ein Texthinweis sagt es: *Angels 2 ist frei: im Holding auf Angels 2 sinken.* Tower gibt „signal Charlie“, wenn alles zutrifft:

- du bist Erster im Stack;
- du bist innerhalb 10 NM vom Schiff;
- es ist Zeit, den Stack zu verlassen, um zur Charlie-Zeit an der Rampe zu sein;
- das Schiff steht im Wind, oder seitdem sind 5 Minuten vergangen;
- weniger als zwei Missions-KI-Flugzeuge sind in der Landerunde.

> **Tower:** "Enfield one one, signal Charlie."
> *(Text: Sinkflug zum Initial: 3 NM achteraus, 800 ft, Kurs 354, 350 kt; Break links über dem Bug, Gegenanflug 600 ft.)*

Ist deine Charlie-Zeit 1 Minute vorbei, während du nicht im Holding bist (mehr als 10 NM weg), bekommt der Nächste Charlie und du rückst ans Ende des Stacks:

> **Marshal:** "Enfield one one, signal Delta, expected Charlie two zero."

Verzögert sich das Deck (das Schiff dreht noch in den Wind, oder zwei oder mehr KI-Flugzeuge sind im Muster), sagt Marshal es einmal allen: „99, signal Delta.“ Weiter halten: Reihenfolge im Stack und deine Charlie-Zeit bleiben.

**2. Initial und Break: zip lip.** Case I wird in Funkstille geflogen. Du meldest kein „initial“. DCS Theatre Control erkennt das Initial, wenn du 1,5–6 NM achteraus, innerhalb 1 NM der Schiffsachse und unter 1500 ft bist, und zeigt nur einen Texthinweis: *Initial: zip lip, kein Funk bis zum eigenen Ball-Call (ca. 3/4 NM: „Hornet ball, 5.2“).* Sagst oder wählst du nach Charlie „initial“, kommt derselbe Text und keine Funkantwort. Vor Charlie (noch im Holding) wird es abgelehnt, und du behältst deinen Platz: „Enfield one one, negative, not Charlie, hold angels 2, expected Charlie zero seven.“

**3. Groove und Ball-Call.** Roll in den Groove und melde den Ball selbst bei etwa ¾ NM:

> **Du:** "Enfield 1-1, Hornet ball, 5.2."
> **Paddles:** "Roger ball."

Hast du bis etwa ½ NM (im Groove, unter 600 ft, langsamer als 195 kt, Fahrwerk unten) keinen Ball gemeldet, fordert Paddles ihn an:

> **Paddles:** "Enfield one one, call the ball."

Meldest du „Clara“ (Ball nicht in Sicht), antwortet Paddles „Enfield one one, roger Clara, keep it coming.“

Ein Ball-Call zählt nur im Groove: bis 1,5 NM achteraus, innerhalb 0,3 NM der Mittellinie und unter 1500 ft. Anderswo gibt es keine Antwort. Im Groove zählt auch ein undeutlich verstandener Ball-Call.

**Ohne Ball-Call keine Landung.** Vor deinem Ball-Call (oder „Clara“) ruft Paddles nichts. Hast du nach „call the ball“ immer noch nicht gemeldet, kommt bei etwa 0,3 NM im Groove „Wave off, wave off.“ und die Note `WO (kein Ball-Call)`.

### Case II und Case III (CV-1-Anflug)

**1. Marshal-Punkt.** Flieg zu Radial, DME und Angels von Marshal und warte dort bis zu deiner erwarteten Anflugzeit (EAT). Bist du zur EAT nicht innerhalb 5 NM vom Marshal-Punkt, bekommst du eine neue Zeit:

> **Marshal:** "Enfield one one, Marshal, new expected approach time one two."

**2. Commencing.** Marshal ruft dich zur EAT nicht. Zur EAT verlässt du den Marshal-Punkt und meldest:

> **Du:** "Marshal, Enfield 1-1, commencing, angels 6, altimeter 29.92, state 5.2."
> **Marshal:** "Enfield one one, radar contact, final bearing three four five, switch Approach."
> *(Text: 4000 ft/min bis 5000 ft, dort „platform“ melden; dann 2000 ft/min bis 1200 ft; bei 10 DME Fahrwerk, Klappen, Haken.)*

Bist du am Marshal-Punkt, hast aber 60 s nach deiner EAT nicht gemeldet, fragt Marshal einmal: "Enfield one one, Marshal, report commencing." 2 Minuten nach deiner EAT bekommst du eine neue Zeit hinten im Stack („Enfield one one, Marshal, new expected approach time …“) und einen Verstoß. ENTER bietet *commencing* ab 15 s vor deiner EAT an, sobald Marshal es annimmt. Früher antwortet Marshal „Enfield one one, negative, your expected approach time is zero seven.“ und du hältst weiter.

**3. Platform.** Bei 5000 ft:

> **Du:** "Enfield 1-1, platform."
> **Approach:** "Enfield one one, Approach, radar contact, 19 miles." (spätere „platform“-Meldungen, z. B. nach einem Bolter: "Enfield one one, roger.")

Meldest du dich nicht bei Approach, identifiziert Approach dich von selbst, sobald du unter 4500 ft oder innerhalb 12 NM bist. Vor dem Radarkontakt gibt Approach keine Kurskorrekturen.

**4. Endanflug und ACLS.** Auf dem Final Bearing (innerhalb 2 NM davon und Richtung Schiff) führt dich Approach:

- **Mehr als 0,3 NM neben dem Final Bearing:** ein Kurs zum Einfangen, höchstens alle 30 s und nicht, wenn du schon zurückdrehst. Zum Beispiel: "Enfield one one, left of course, fly heading zero zero five."
- **Bei etwa 6 DME:** "Enfield one one, Approach, ACLS lock on, say needles."

  > **Du:** "Enfield 1-1, up and on." (je eins aus *up / down / on* **und** *left / right / on*)
  > **Approach:** "Enfield one one, concur."

  Die Nadeln zeigen, wohin du fliegen musst: Nadel oben heißt, du bist zu tief, Nadel links heißt, du bist rechts vom Kurs. Passt deine Meldung nicht zu deiner echten Lage, korrigiert Approach, etwa: "Enfield one one, disregard needles, below glidepath, on course."
- **Bei 3, 2 und 1½ Meilen:** "Enfield one one, three miles, on glidepath, left of course." (ebenso two miles und one and a half miles)
- **Bei ¾ Meile:** "Enfield one one, three quarter mile, call the ball." Ball melden wie im Case I: "Enfield 1-1, Hornet ball, 5.2." → "Roger ball." (Case III nennt dazu den Wind über Deck: "Roger ball, 25 knots, axial.")

**Case II: see you at ten.** Im Case II meldest du das Schiff selbst in Sicht, meist bei 10 DME:

> **Du:** "Enfield 1-1, see you at ten."
> **Approach:** "Enfield one one, roger, switch Tower."
> *(Text: Sinken zum Initial: 3 NM hinter dem Heck, 800 ft, Kurs 354, 350 kt; Break über dem Bug nach links, Downwind 600 ft.)*

Ab dem Initial fliegst du das Case-I-Muster (zip lip). Hast du innerhalb 10 NM nicht gemeldet, fragt Approach einmal: "Enfield one one, report see you at ten." Ohne die Meldung bleibst du im CV-1-Anflug bis „three quarter mile, call the ball“.

### LSO-Rufe (Paddles)

Paddles beobachtet deinen Groove ab etwa ¾ NM, solange du mit waagerechten Flächen, innerhalb 15° vom Final Bearing und langsamer als 195 kt fliegst. Paddles ruft höchstens etwa alle 3 s und nennt immer den größten Fehler zuerst. Vor deinem Ball-Call (oder „Clara“) schweigt Paddles, außer bei einem Wave-off.

| Ruf | Bedeutung |
|---|---|
| "Roger ball." | Ball-Call quittiert |
| "A little power." / "Power." / "Power, power." | Zu tief (leicht, deutlich, weit unter dem Gleitpfad) |
| "Don't settle." | Leicht zu tief und sinkt weiter |
| "Easy with it." | Kommt schnell wieder hoch |
| "You're high." | Über dem Gleitpfad |
| "Right for lineup." / "Come left." | Links / rechts der Mittellinie |
| "You're slow." / "You're fast." | Anstellwinkel neben On-Speed (siehe unten) |
| "Wave off, wave off." | Pflicht-Durchstarten |
| "Wave off, wave off, foul deck." | Landebereich nicht frei |
| "Bolter, bolter, bolter." | Haken hat die Seile verpasst: volle Leistung, abfliegen |

**Fahrt-Rufe** („slow“/„fast“) brauchen den On-Speed-AoA deines Typs und Anstellwinkeldaten, die es nur für das Flugzeug auf dem PC mit DCS Theatre Control gibt. Einstellung in `config.jsonc`:

```jsonc
"OnSpeedAoa": { "F-14": 10.6 },   // Grad je Typ-Präfix; ergänzt die eingebauten Werte oder ersetzt einen
```

Eingebaut: FA-18 8.1, F-14 10.4, T-45 8.5, A-4E 8.75, AV8B 10.0. Nur der Hornet-Wert ist im Spiel gemessen, die anderen sind Buchwerte. Andere Typen bekommen keine Fahrt-Rufe. Um einen Wert zu korrigieren oder einen Typ zu ergänzen: ein paar Anflüge fliegen und den Wert aus der Logzeile `[LSO] … AoA im Mittel …` ablesen.

### Wave-off und Bolter

Paddles schickt dich weg, wenn:

- **Foul Deck:** ein Flugzeug steht im Landebereich.
- **Fahrwerk oben:** dein Fahrwerk ist bekanntermaßen oben, irgendwo ab 0,6 NM bis zum Heck.
- **Kein Ball-Call:** du hast nach „call the ball“ bis etwa 0,3 NM nicht gemeldet.
- **Nah dran zu weit daneben** (0,04–0,25 NM): mehr als etwa 1,8° zu hoch, 1,2° zu tief oder 3° neben der Mittellinie.

Ein Wave-off ist Pflicht. Ignorierst du ihn, wiederholt Paddles ihn bis zum Heck höchstens zweimal, und ein Trap danach wird als **Cut Pass** bewertet (C, 0 Punkte).

Nach Bolter oder Wave-off:

- **Case I:** kein Funk. Steigen, wieder in die Landerunde und neu anfliegen. „Call the ball“ kommt wieder.
- **Case II/III:** Departure: "Enfield one one, Departure, radar contact, turn left heading 165, maintain 1200, downwind." Etwa 5 NM achteraus Approach: "Enfield one one, Approach, turn left heading 345, intercept final." ACLS und Meilen-Ansagen beginnen dann von vorn.

### Strike und Red Crown

Beide sind freiwillig. Du kannst weiter direkt „Marshal, checking in“ rufen und ohne Meldung starten.

**Strike** (CATCC) sitzt auf der Schiffsfrequenz, wie Marshal und Departure. Er führt Pakete beim Ab- und Rückflug:

- **Abflug:** „Strike, Enfield 1-1, checking out“ (Case I gleich nach dem Start, Case II/III nach der Übergabe von Departure). Antwort: „radar contact“ und die Übergabe an Red Crown, wenn die Mission einen eigenen Kreuzer hat, sonst an den AWACS in der Nähe, das Center der Karte oder „frequency change approved“.
- **Rückflug:** „Strike, Enfield 1-1, checking in“. Antwort: „Enfield one one, Strike, radar contact, switch Marshal.“ Danach rufst du wie bisher Marshal.

**Red Crown** ist der Luftraumüberwacher eines eigenen Kreuzers oder Zerstörers in der Mission (Ticonderoga, Arleigh Burke, Perry). Er hat eine eigene Frequenz: die des Schiffs im Missionseditor, sonst `"RedCrown"` in `"Frequencies"` (Standard 252,5). Ohne solches Schiff in der Mission gibt es keinen Red Crown, die Einträge im Funkrad fehlen dann.

- **Check in:** „Red Crown, Enfield 1-1, checking in.“ Antwort: „Enfield one one, Red Crown, radar contact, identified, switch Strike one two seven decimal five.“
- **Check out:** „Red Crown, Enfield 1-1, checking out.“ Antwort: „roger“ oder „copy“ und die Übergabe an AWACS oder Center, sonst „frequency change approved“.

Red Crown macht nur Check-in, Identifizierung und Übergabe, keine Luftlage.

Funkrad: Seite **Carrier** (Strike check in / check out, Red Crown check in / check out), F10: `DCS Theatre Control → Carrier → Strike / Red Crown`. Die Einträge erscheinen in der Luft, solange du noch nicht bei Marshal eingecheckt bist. Die Frequenz steht auf dem Kniebrett. Strike und Red Crown gehören zum Modul „Carrier“.

### Bingo und Ausweichen

Du bekommst ein Signal zum Ausweichen, und deine Recovery endet, wenn:

- dein Sprit unter Bingo liegt oder
- du den dritten Bolter oder Wave-off hast.

Bingo wird gegen deine Tankanzeige oder den gemeldeten State geprüft. Es ist etwa 1500 lb plus 20 lb je NM bis zum nächsten eigenen oder neutralen Platz mit langer Bahn.

> **Tower/Approach:** "Enfield one one, your signal is bingo, pigeons Kobuleti 084, 44 miles." / "…, your signal is divert, pigeons …"

**Signal Tank.** Nach dem ersten oder zweiten Bolter oder Wave-off mit Sprit unter dem Tank-State (etwa Bingo plus zwei weitere Anflüge) und einem eigenen Tanker innerhalb 30 NM vom Schiff wirst du stattdessen zum Tanker geschickt. Deine Recovery endet; nach dem Tanken meldest du dich neu bei Marshal.

> **Tower/Approach:** "Enfield one one, your signal is tank, Texaco overhead, angels 6."

Hat der Tanker eine andere Frequenz, kommt „switch Texaco …“ dazu.

**Neues Final Bearing.** Ändert sich im Case II/III das Final Bearing, während du im Holding bist, sagt Marshal es einmal allen: „99, Marshal, final bearing three four eight.“

Die Recovery endet auch, wenn du mehr als 50 NM vom Schiff wegfliegst (bzw. 10 NM über deinen nächsten Punkt hinaus, wenn du von weiter draußen eingecheckt hast) oder an Land landest. Mit eigenem AWACS in der Luft übergibt Marshal: "Enfield one one, Marshal, switch Overlord 251.5.", sonst "Enfield one one, Marshal, switch Strike."

### Benotung

Nach jedem Anflug erscheint die Note als Text im Spiel, zum Beispiel:

`LSO: (OK) 3-wire, groove 14 s, HIM SLOIC NESA (3 Punkte)`

| Note | Punkte | Bedeutung |
|---|---|---|
| `_OK_` | 5 | Perfekter Anflug: nur winzige Abweichungen und richtige Groove-Zeit |
| `OK` | 4 | Vertretbare Abweichungen |
| `(OK)` | 3 | Ordentlich. Ein 1-Wire-Trap wird nie besser bewertet |
| `--` | 2 | No grade (große Abweichungen) |
| `B` | 2.5 | Bolter |
| `OWO` | 2 | Eigener Wave-off (du bist selbst durchgestartet) |
| `WO` | 1 | Weggeschickt (mit Zusatz für eingefahrenes Fahrwerk, wenn das der Grund war; `WO (kein Ball-Call)` bei fehlendem Ball-Call) |
| `C` | 0 | Cut Pass (Wave-off missachtet) |
| `WOFD` | – | Wave-off wegen Foul Deck, nicht bewertet |

**Kommentare:**

- **Fehler:** `H` hoch, `LO` tief, `LUL` / `LUR` links / rechts ausgerichtet, `SLO` langsam, `F` schnell.
- **Wo:** `X` am Anfang (¾–½ NM), `IM` in der Mitte, `IC` nah dran, `AR` am Heck.
- **Wie stark:** `(…)` leicht, ohne Zeichen = deutlich, `_…_` stark.
- **Case-I-Groove-Zeit** (ab ½ NM): `NESA` unter 15 s, `LIG` (long in groove) über 18 s.

Das Seil kommt aus dem DCS-Landeereignis, wenn die Mission es meldet. Sonst schätzt DCS Theatre Control es aus deinem Aufsetzpunkt.

### Start vom Träger

Auf dem Deck gibt es **keinen Funk**. Jeder Spruch auf dem Deck zeigt nur einen Hinweis: kein Land-Tower, Anlassen, Rollen und Katapult nach den Zeichen der Deckcrew. Keine Platz-ATIS und kein Ground antwortet dir auf dem Deck. Das Schiff dreht zum Start in den Wind (Wind über den Bug, solange niemand in der Recovery ist). Mit Recovery-Fenstern nennt ein Hinweis das nächste Fenster: *Nächstes Recovery-Fenster 10:30 bis 10:55: Das Schiff dreht ab 10:20 in den Wind, Start, sobald es im Wind ist.*

**Case-I-Abflug:** nach dem Katapult nur Text: geradeaus parallel zum BRC, 500 ft bis 7 NM, dann frei steigen, kein Funk.

**Case-II/III-Abflug:**

> *(Text Case III: „airborne“ melden, geradeaus steigen, bei 7 DME auf den 10-DME-Bogen zum Abflugradial 024, darauf auswärts, über den Wolken „on top“ melden.)*
> *(Text Case II: „airborne“ melden, geradeaus parallel zum BRC 354 in Sicht bleiben, bei 7 DME auf den 10-DME-Bogen zum Abflugradial 024, erst darauf durch die Wolken steigen, über den Wolken „on top“ melden.)*
> **Du:** "Enfield 1-1, airborne."
> **Departure:** "Enfield one one, Departure, radar contact, departure radial zero two four."

Das Abflugradial ist bei DCS Theatre Control immer BRC + 30°, damit der Bogen nicht zu dem Radial führt, auf dem du nach dem Start ohnehin schon bist.
> **Du:** "Enfield 1-1, on top, angels 8."
> **Departure:** "Enfield one one, Departure, switch Overlord 251.5." (ohne AWACS: „Enfield one one, Departure, switch Strike.“, siehe [Strike und Red Crown](#strike-und-red-crown))

Andere Abflugmeldungen unterwegs („passing 2.5“, „arcing“, „established outbound“, „Kilo“) quittiert Departure mit „Enfield one one, roger.“ Meldest du kein „on top“, kommt die Übergabe bei 20 NM automatisch. Nach einem Trägerstart erreicht auch der Approach-Eintrag **Airborne (nach Start)** im Rad Departure.

### Rotten und anderer Verkehr

- **Rottenflieger:** im Verband mit dem Lead (in der Luft, nicht auf dem Deck) teilen sie im Case I Marshal-Check-in und Charlie-Zeit des Leads. Danach fliegt jeder Rottenflieger Break und Groove selbst und bekommt eigene LSO-Rufe und Note. Verlässt ein Rottenflieger im Holding den Verband, bekommt er einen eigenen Platz im Stack. Case II/III wird einzeln angeflogen: Checkt der Lead ein, bekommt jeder Rottenflieger eine eigene Marshal-Zuweisung (nächste Angels, Marshal-Punkt 1 DME weiter draußen, Anflugzeit 1 Minute nach dem Lead) und meldet „commencing“ selbst.
- **Ohne Check-in:** jedes eigene Flugzeug im Groove mit Fahrwerk unten bekommt den LSO („Enfield one two, call the ball.“, Rufe und Note), auch ohne Check-in.
- **Missions-KI:** KI-Flugzeuge der Mission mit Landewegpunkt auf dem Träger machen ihren Ball-Call selbst („Hornet ball, 5.4.“ → „Roger ball.“). Sie schweigen, solange ein Spieler im Groove ist. Ein KI-Flugzeug, das dreimal durchstartet, wird zum nächsten Platz geschickt. Dieser Funk folgt `"AiChatter"` (Standard `true`).
- **Luftraumwache:** fliegst du ohne Check-in auf einen eigenen Träger zu, warnt Marshal dich. Das passiert unter 2500 ft innerhalb 5 NM mit Kurs aufs Schiff oder unter 1500 ft im Anflugsektor achteraus (±30° vom Final Bearing, bis 10 NM). Zum Beispiel: "Enfield one one, Marshal, you are approaching a warship, turn left heading 260, remain clear of the carrier by 5 miles." Hat in deiner Rotte noch niemand mit einem Lotsen gesprochen, beginnt der Ruf mit „Unidentified aircraft …“ und fordert dich auf, dich zu identifizieren. Bist du nicht auf den Träger gerastet, geht der Ruf auf Guard. Schalter: `"AirspaceWatch"` (Standard `true`).

### Phrasen am Träger

| Phase | Du sagst (erkannte Wörter) | Station antwortet |
|---|---|---|
| Check-in | "Marshal, Enfield 1-1, mother's 360 for 35, angels 18, state 6.2" (*Marshal / mother / checking in / inbound / recovery / state*) | Marshal: Case, BRC bzw. Final Bearing, Höhenmesser, Angels, Charlie-Zeit bzw. EAT (Case I: "…, report see me") |
| Holding Case I | "see you at angels 2" | Marshal: "update state, switch Tower" |
| Holding Case II/III | "see you at angels 6" (*see you at / established / holding / in the stack*) | Marshal: "roger" |
| Holding Case II/III | Rücklesen "165 radial, 21 DME, angels 6" | Marshal: "readback correct" (oder "negative, …" mit dem richtigen Wert) |
| Holding | "state 4.5" | Marshal: "roger, state four point five" (oder Bingo-Signal) |
| Jederzeit | "pigeons" / "TACAN" / "say position" | Marshal: Peilung und Entfernung zum Schiff, BRC, TACAN, ICLS |
| Case I | (nichts, warten) | Tower: "signal Charlie" (oder Marshal: "signal Delta, expected Charlie …"; Deck verzögert: "99, signal Delta") |
| Case-I-Initial | (zip lip; „initial“ gibt nur einen Texthinweis) | – (vor Charlie: "negative, not Charlie, hold angels 2, expected Charlie …") |
| Case II/III | "commencing, angels 6, state 5.2" | Marshal: "radar contact, final bearing …, switch Approach" |
| Case II/III | "platform" | Approach: "Approach, radar contact, N miles" (danach: "roger") |
| Case II/III | "up and on" / "down and left" / "on and on" / "needles centered" … | Approach: "concur" oder "disregard needles, …" |
| Case II | "see you at ten" | Approach: "roger, switch Tower" |
| Groove | "Hornet ball, 5.2" (*ball*) | Paddles: "Roger ball." (Case III: "Roger ball, 25 knots, axial.") |
| Groove | "Clara" (*Clara / Clarence*) | Paddles: "roger Clara, keep it coming." |
| Start II/III | "airborne" | Departure: "radar contact, departure radial …" |
| Start II/III | "passing 2.5" / "arcing" / "established outbound" / "Kilo" | Departure: "roger" |
| Start II/III | "on top, angels 8" | Departure: "switch Overlord 251.5" (ohne AWACS: "switch Strike") |
| Unklarer Spruch | – | Marshal: "Enfield one one, say again." (im Groove: keine Antwort, außer bei einem undeutlichen Ball-Call, der zählt) |

### Beispiel: Case-I-Recovery

```
Du:       Marshal, Enfield 1 1, checking in, mother's 352 for 38, angels 18, state 6.4.
Marshal:  Enfield one one, Marshal, case one recovery, expected BRC three five four,
          altimeter two niner niner two, hold angels 2, expected Charlie one five, report see me.
          (Text: Holding über dem Schiff in Angels 2, Linkskreise)
Du:       Enfield 1 1, see you at angels 2.
Marshal:  Enfield one one, update state, switch Tower.
Du:       Enfield 1 1, 6.1.
Marshal:  Enfield one one, Marshal, roger, state six point one.
   ... Holding über dem Schiff ...
Tower:    Enfield one one, signal Charlie.
          (Text: Sinkflug zum Initial: 3 NM achteraus, 800 ft, Kurs 354, 350 kt)
   ... Initial, Break, Gegenanflug, 180 – kein Funk (zip lip) ...
Du:       Enfield 1 1, Hornet ball, 5.1.
Paddles:  Roger ball.
Paddles:  A little power.
Paddles:  Right for lineup.
   ... Trap ...
          (Text: LSO: OK 3-wire, groove 16 s, (LUL)IC (4 Punkte))
```

### Beispiel: Case-III-Recovery

```
Du:       Marshal, Enfield 1 1, checking in, mother's 170 for 45, angels 20, state 6.0.
Marshal:  Enfield one one, Marshal, case three recovery, CV-1 approach, expected final
          bearing three four five, altimeter two niner niner two. Marshal mother's
          one six five radial, 21 DME, angels 6. Expected approach time two two.
   ... Warten am Marshal-Punkt ...
Du:       Marshal, Enfield 1 1, commencing, angels 6, state 5.2.
Marshal:  Enfield one one, radar contact, final bearing three four five, switch Approach.
Du:       Enfield 1 1, platform.
Approach: Enfield one one, Approach, radar contact, 19 miles.
Approach: Enfield one one, left of course, fly heading three five five.
Approach: Enfield one one, Approach, ACLS lock on, say needles.
Du:       Enfield 1 1, up and on.
Approach: Enfield one one, concur.
Approach: Enfield one one, three miles, on glidepath, on course.
Approach: Enfield one one, two miles, below glidepath, on course.
Approach: Enfield one one, one and a half miles, on glidepath, on course.
Approach: Enfield one one, three quarter mile, call the ball.
Du:       Enfield 1 1, Hornet ball, 4.6.
Paddles:  Roger ball, 25 knots, axial.
   ... Aufsetzen, Haken springt ...
Paddles:  Bolter, bolter, bolter.
          (Text: LSO: B, groove 12 s (2.5 Punkte))
Departure: Enfield one one, Departure, radar contact, turn left heading one six five,
          maintain 1200, downwind.
Approach: Enfield one one, Approach, turn left heading three four five, intercept final.
```

## AWACS, Tanker und Range

Neben den Platzlotsen spricht DCS Theatre Control auch für das **AWACS** der Mission (oder ein Bodenradar als GCI), ihre **Tanker**, eine **Bombing Range** und den **JTAC** oder **FAC(A)** einer Luftnahunterstützungs-Mission. Dazu kommen ein **Crew Chief** auf der Bordsprechanlage und **Funksprüche von KI-Flügen** im Gefecht. DCS Theatre Control spawnt keine Flugzeuge, es spricht nur für AWACS, Tanker und Lotsen, die der Missionsbauer gesetzt hat. Fehlt eine Station in der Mission, antwortet niemand und ihr Eintrag im Funkrad bleibt ausgeblendet.

### So erreichst du diese Stationen

| Station | Wer antwortet | Standardfrequenz (`config.jsonc` → `Frequencies`) | Wann es sie gibt |
|---|---|---|---|
| AWACS | Nächstes eigenes E-3, E-2, A-50 oder KJ-2000 der Mission in der Luft | Die AWACS-Frequenz der Mission, wenn die AWACS-Gruppe eine hat, sonst `"AWACS": 251.5` | Ein AWACS deiner Seite ist in der Luft oder deine Seite hat ein Frühwarnradar (GCI) |
| Tanker | Nächster passender eigener Tanker (KC-135, KC-135MPRS, KC-10, IL-78 …) | `"Tanker": 255.5` | Ein Tanker deiner Seite ist in der Luft |
| Range | „Range Alpha“ | `"Range": 267.5` | Die Mission hat eine Triggerzone, deren Name mit `Range` beginnt |
| JTAC | Der JTAC oder FAC(A) deiner Seite, mit seinem Rufzeichen (Axeman, Darknight …) | Die Frequenz, die der Lotse in der Mission hat, sonst `"JTAC": 133.5` | Die Mission hat eine Boden- oder Luftgruppe deiner Seite, die als JTAC oder FAC(A) arbeitet (siehe [JTAC und FAC(A)](#jtac-und-faca)) |
| OCS | „Bossman“, die Auftragsstation | `"OCS": 258.5` | Die Mission hat eine Triggerzone `TASK <Typ> …` für deine Seite (siehe [Auftragsstation (OCS)](#auftragsstation-ocs)) |

Du erreichst eine Station auf drei Wegen:

- **SRS (Stimme):** Frequenz der Station rasten und senden. DCS Theatre Control leitet jeden Spruch nach deiner Frequenz.
- **Stationsname im Spruch:** auf einer Platzfrequenz oder mit Sprechtaste ohne SRS erreicht ein Spruch mit Stationsnamen sie trotzdem: *Overlord / AWACS / Magic / Moscow / Darkstar / Wizard / Focus*, *Texaco / Shell / Arco / Tanker* (auch *refuel*), *Range Alpha / Range control*, *JTAC / FAC A / forward air controller* oder das Rufzeichen des Lotsen (*Axeman one one*). Manche Wörter gehen direkt ans AWACS: *picture*, *bogey dope*, *declare*, *spike*, *request sort*.
- **Funkrad** oder F10-Menü **DCS Theatre Control → AWACS / Tanker / Center**. Ist die Pilotenstimme an (`"PilotVoice"`), wird deine Anfrage zuerst vorgesprochen, etwa *„Overlord, Enfield 1-1, request picture.“*

Funkrad-Einträge:

| Untermenü | Einträge |
|---|---|
| Range | Check in · In hot · Off safe · Check out |
| AWACS | Check in · Picture · Bogey dope · Sort · Nächster Tanker · Vektor nächster Platz · Check out · Gefecht (Committing · Fox three · Splash · Defending · Request support · Unable · Winchester · Bingo, RTB · Say again) · Abfangführung (Request vectors · Stern conversion · Judy · Tally · Abort · Identify bogey · Visual ID) |
| Tanker | Request rejoin · Visual · Observation · Pre-contact · Refuel complete · Abort |
| JTAC | Check in · Ready to copy · Readback · Say again 9-line · Mark / laser (Request mark · Red / Green / White / Orange / Blue smoke · Illumination · Sparkle (IR) · Laser on) · Tally · In · Off · Check out |
| Tasking | Check in, request tasking · Say available tasks · Request vector · On station · Task complete · Unable, abort · Request new tasking · Winchester, RTB · Check out |

Die Radmitte schlägt die Antwort auf das vor, was der Lotse gerade verlangt hat. Nach *„Report in hot“* etwa **Range: in hot**, nach *„cleared pre-contact“* **Tanker: pre contact**, nach *„report complete or request more“* **Tanker: complete**.

Sagst du *„radio check“* oder *„how do you read“* zu einer dieser Stationen, kommt etwa *„Enfield one one, Overlord, read you five.“* War die Erkennung unsicher, antwortet die Station *„say again“* und tut nichts. Ein genuscheltes „in hot“ bringt nie ein „cleared hot“.

### AWACS

#### Name und Frequenz

- **Rufname:** aus dem DCS-Rufzeichen des Missions-AWACS (Magic, Overlord, Darkstar, Wizard, Focus …). Ein Zahlen-Rufzeichen wird ziffernweise gesprochen („two four seven“). Ohne Rufzeichen heißt das AWACS **Overlord**.
- **GCI:** hat deine Seite kein AWACS, aber ein Frühwarnradar, antwortet ein GCI: **Magic** für Blau, **Moscow** für Rot. Wird das AWACS abgeschossen oder landet es, übernimmt das GCI und gibt jedem Eingecheckten *„radar contact“* und ein Picture.
- **Radarstationen:** Jede Bodengruppe mit Frühwarnradar (EWR) ist eine eigene Station. Sie heißt wie die Gruppe, wenn der Name wie ein Rufname aussieht („Kingpin“, „Moscow 2“, nicht „Group-1“ oder „EWR-2“), sonst „<nächster Platz> Radar“, sonst Magic / Moscow. Sie nutzt die Funkfrequenz der Gruppe, wenn die Mission eine gesetzt hat, sonst `"AWACS"`. Du gehörst zu der Station, die dich sieht und dir am nächsten ist; wechselt das, übergibt sie dich einmal („Enfield one one, Kingpin, contact Darkstar two six two decimal one“). Wird eine Station zerstört, meldet es die nächste („Kingpin off the air, Darkstar has control“). Ein `CenterSectors`-Eintrag mit `"Gci": true` hat weiter Vorrang.
- **Radarabdeckung:** Gelände und Radarhorizont liefert DCS. Dazu hat jeder Radartyp eine Mindesthöhe über Grund (ein Tiefflieger darunter wird nicht gesehen), eine Sweepzeit (ein Kontakt wird nach zwei Sweeps gemeldet und nach zwei verpassten verloren) und ist 2D oder 3D. Sehen einen Kontakt nur 2D-Radare (1L13, 55G6, P-19, Dog Ear), heißt die Höhe „low / medium / high altitude“ statt einer Zahl. Sieht dich keine Station, wird der Check-in mit „no radar contact, climb angels 5 for contact“ beantwortet; später folgen „radar contact lost“ und „radar contact“. Eine verschwundene feindliche Gruppe wird wie bisher als „faded“ gemeldet.
- **Stationsstimmen, Ära und Kneeboard:** Jede Radarstation spricht mit einer eigenen Stimme (aus allen installierten Stimmen, je Station für die ganze Sitzung fest; mit `"GCI"` unter `Voices` oder einer eigenen `"AWACS"`-Stimme änderst du den Pool), eine Übergabe klingt also nach einem anderen Lotsen. In einer Mission mit Datum vor 1970 klingen die Stationen nach älterem, engerem Röhrenfunk (SCR-522-Filter) und nennen den Heimweg als *„pigeons Kutaisi 240, 45 miles“* statt *„Kutaisi bears 240, 45 miles“*. Hat deine Seite Radarstationen am Boden, listet die Kneeboard-Seite **GCI** (ATC-5d-GCI) sie mit Frequenz und Radartyp, dazu die Anrufe: Check-in, picture, bogey dope, request vectors (Abfangführung), request stern conversion, judy / tally / abort, request identify, visual ID, request vectors home, checking out. Die Seite füllt sich, sobald die Missionsdaten da sind.
- **Radarumlauf:** neue und verschwundene Gruppen meldet das AWACS mit dem nächsten Umlauf seines Radars (alle 10 s); eine pop-up group nahe bei dir sofort.
- **Was es sieht:** nur Flugzeuge, die die Sensoren deiner Seite tatsächlich erfasst haben, innerhalb 250 NM um dich. Ein erfasster, aber nicht identifizierter Kontakt heißt **bogey** und hat keinen Typ.
- **Erst bogey, dann hostile:** Jeder neue Kontakt ist zuerst **bogey**. Ist sein Typ erkannt und verfolgt ihn das AWACS etwa 40 s (die ID-Kriterien), oder sofort, wenn er auf deine Seite schießt, erklärt das AWACS ihn für alle auf der Frequenz: *„Overlord, north group, hostile.“* Ein *declare* antwortet mit dem aktuellen Stand.
- **Übergabe nach dem Abflug:** ist ein AWACS oder GCI aktiv, übergibt Tower bzw. Departure mit *„leaving control zone, contact Overlord 251.5.“*

#### Alarmstart (Quick-Reaction-Alert)

Modul GCI / Bodenradar, braucht eine Radarstation, ein GCI oder ein AWACS deiner Seite. Nicht für Hubschrauber.

- **In Bereitschaft:** entweder steht der Platz in `"Qra"` in der `config.jsonc` (`[{ "Field": "Kutaisi", "Side": "blue", "RangeNm": 80 }]`; `Side` blue, red oder leer für beide, `RangeNm` optional, Standard 80), dann ist jeder Spieler dieser Seite in Bereitschaft, der dort steht oder vor dem Start dort rollt; oder du sagst auf dem Platz, auf dem du stehst, *„Kutaisi Tower, Enfield 1-1, alert five“* (auch *„set alert status“*; Funkrad und F10: Ground → Alert status). *„Cancel alert“* nimmt es zurück. Mit dem Start endet die Bereitschaft.
- **Der Ruf:** kommt ein Feindflugzeug aus dem Radarbild deiner Seite in die Reichweite des Platzes, hörst du auf der Tower-Frequenz (oder über Bordsprechanlage, wenn du sie nicht eingestellt hast) *„Enfield one one, scramble, scramble, vector three five four, angels 20, buster, contact Moscow two six two decimal one.“* Der Vektor ist die magnetische Peilung vom Platz zum Kontakt, die Angels seine Höhe. Warbirds hören *„Mustang one one, scramble! Angels one-five, vector two-seven-zero, bandits 40 miles.“*
- **Tower:** sofort *„Enfield one one, scramble departure, runway 25, cleared for takeoff, contact Moscow airborne.“* Die Freigabe gilt, bis du abgehoben hast, andere Spieler am Platz warten (*„scramble departure in progress“*), KI-Verkehr wartet.
- **Nach dem Start:** die für dich zuständige Radarstation meldet dich an, als hättest du gerufen, *„Enfield one one, Moscow, radar contact, picture ...“*.
- **Einmal je Kontakt:** eine Gruppe löst nur einen Alarmstart aus, danach zehn Minuten Pause.
- **Debriefing:** eine Zeile mit der Uhrzeit des Alarmstarts und der Zeit bis zum Abheben.
- **Startvorrang auf Anfrage:** du musst nicht in Bereitschaft sein und es braucht keinen Radarruf. Sag vor dem Start *„Kutaisi Tower, Enfield 1-1, request scramble departure“* (auch *„request scramble“*, *„request immediate departure“*, *„request priority departure“*; Funkrad und F10: Tower, Closed / SFO, Request scramble), auch als Hubschrauber. Der Tower antwortet wie beim Alarmstart: *„Enfield one one, scramble departure approved, taxi runway 25, cleared for takeoff, contact Kutaisi Approach airborne.“*, am Rollhalt *„scramble departure, runway 25, cleared for takeoff“*, anderer Verkehr wartet, bis du abgehoben hast. Zeigt das Radarbild deiner Seite einen Feindkontakt, trägt die Freigabe den Vektor wie der Scramble-Ruf und du wirst an die Radarstation übergeben (nur mit Modul GCI). Ein Notfall am Platz geht vor: *„unable, emergency in progress, expect delay“*, die Anfrage bleibt vorgemerkt und wird freigegeben, sobald der Notfall vorbei ist. Warbirds: *„Kutaisi Tower, scramble, cleared to take off.“*
- DCS Theatre Control startet keine KI-Flugzeuge. Nach der Übergabe forderst du mit *„request vectors“* die [Abfangführung](#abfangführung) an.

#### Abfangführung

Der Lotse (Radarstation am Boden, GCI oder AWACS) führt dich an eine Feindgruppe heran. Er spricht nur: in DCS wird nichts gesteuert.

- **Start:** *„Magic, Enfield 1-1, request vectors“* (auch *„vector for intercept“*, *„vectors to the bandit“*, *„steer me“*, *„request intercept“*), während ein Feind im Radarbild deiner Seite ist. Unter einem Bodenradar (kein AWACS in der Luft) startet auch *„committing“* die Führung. Er nimmt die Gruppe, die du nennst, sonst die dir zugewiesene, sonst die nächste, die kein anderer Flug hat; hat sie schon ein anderer: *„skip it, north group Ford one targeted.“*
- **Erster Spruch:** *„Enfield one one, Magic, vector zero four seven for intercept, single group bearing three five four, 40, 20 thousand, beam east.“* Der Vektor ist ein missweisender Vorhaltekurs aus Position und Geschwindigkeit der Gruppe und deiner Geschwindigkeit.
- **Alle 12 Sekunden:** *„come right zero four seven“* (oder *„steady …“*), *„target 12 o'clock, 40 miles“*, der Aspekt, *„climb angels 25“* oder *„descend angels 10“*, wenn du mehr als 2000 ft abweichst, und jeweils einmal beim Wechsel *„buster“* (du bist langsam), *„gate“* (kein Vorhalt möglich) oder *„reduce speed“* (nah dahinter mit Überschuss).
- **Nah dran:** innerhalb 10 Meilen *„…, level / slightly high / low, judy?“*, innerhalb 5 Meilen *„…, call tally.“*, dann *„merged.“*
- **Ende:** *„judy“* oder *„tally“* (du hast ihn), *„abort“* (*„copy, intercept cancelled.“*), *fox*, *defending*, *unable*, *RTB*, *bingo*, Check-out, Landung. Ein Readback eines Vektors bekommt keine Antwort.
- **Er bricht selbst ab:** unter 20 % internem Sprit *„abort, bingo for intercept, RTB.“* (fragst du so an: *„negative, bingo for intercept, RTB.“*; den Sprit kennt DCS Theatre Control nur für den Spieler am PC, auf dem es läuft), ist das Ziel 30 s vom Schirm *„abort intercept, target lost.“*, ist es abgeschossen *„target destroyed, intercept complete.“* Führt der Weg zum Ziel innerhalb 10 Meilen in eine [Raketenzone deiner eigenen Seite](#eigene-sam-zonen) (und bist du noch nicht darin): *„abort, abort, friendly SAM zone, out right one seven four.“* (Modul GCI / Bodenradar)
- **Debriefing:** eine Zeile je Abfangführung mit Dauer, Zahl der Sprüche und dem Grund des Endes.
- **Funkrad und F10:** AWACS → Abfangführung (Request vectors, Stern conversion, Judy, Tally, Abort, Identify bogey, Visual ID).
- **Stern Conversion:** *„request stern conversion“* oder *„request guns attack“* bringt dich ins Heck des Ziels: *„vector … for stern conversion, …“*, etwa 5 Meilen seitlicher Versatz, solange du vor seiner Flügellinie bist, dann sofort *„turn right zero eight niner, converting, target 3 o'clock, 5 miles“*, hinter ihm innerhalb 5 Meilen *„…, judy?“*, und sobald du innerhalb 3 Meilen und 30 Grad um sein Heck bist *„target 12 o'clock, 3 miles, level, call tally.“* Du musst schneller sein als das Ziel; ohne Ziel: *„clean.“*
- **Sowjetischer Stil** (`"GciStyle"`, Standard für rote MiG-15/17/19/21/23/25 und Su-7/17/22/24/25): englisch, aber metrisch. *„Enfield one one, Moscow, heading zero four seven, altitude 6100, speed 650, target ahead 74 kilometers, same altitude.“*, danach *„turn right heading …“* oder *„hold heading …“* mit *„target left 30 degrees, 40 kilometers, lower 1000“*, *„climb 6100“*, *„afterburner“*, *„increase speed“*, *„reduce speed“*, einmal innerhalb 25 km *„drop tanks“*, und innerhalb 8 km mit dem Ziel voraus *„launch authorised“* (bei hostile) oder *„identify target“* (noch bogey). Die Geschwindigkeit ist angezeigte km/h.
- **Warbirds** hören die Kurzform: *„Mustang one one, Fighter Control, vector zero-four-seven, angels two-zero, bandits 40 miles.“*, *„steer …, bandits 12 o'clock, 8 miles, above“*, innerhalb 5 Meilen *„call tally ho“*.
- Ohne Feind im Radarbild und bei *„request vectors home“* oder *„request vectors Kobuleti“* kommt wie bisher der Heimweg.
- Radare, die nur 2D sehen, geben keine Höhenanweisung.

#### Eigene SAM-Zonen

Modul GCI / Bodenradar: abgewählt gibt es keine Zonenwarnung, kein *„SAM threat“* und keinen Abbruch der Abfangführung vor einer Zone, auch mit einem AWACS in der Luft.

Jede Bodengruppe deiner Seite mit Flugabwehrraketen ab 10 km Reichweite gilt als Raketenzone, mit der Reichweite ihrer weitesten Rakete als Radius (MANPADS und kurze IR-Werfer zählen nicht). Bist du eingecheckt und in der Luft und führt dein Kurs in so eine Zone, warnt dich der Lotse einmal, 10 Meilen vor ihrem Rand: *„Enfield one one, Overlord, caution, friendly SAM zone 10 miles ahead, weapons tight.“* Überlappende Stellungen geben eine Warnung, eine Zone, in der du schon bist (Start von einem verteidigten Platz), wird nicht angesagt, und dieselbe Zone warnt erst wieder, nachdem du 20 Meilen Abstand hattest. Feindstellungen werden so nicht angesagt. Der Status in der Warnung ist der des Waffensektors, in dem die Stellung steht, sonst *tight*.

**Feindstellungen** sind erst bekannt, wenn eines ihrer Radare jemanden deiner Seite aufgeschaltet hat (Spieler oder KI); ab dann bleiben sie für die Mission bekannt, an dem Ort, an dem das Radar beim letzten Aufschalten stand. Fliegst du auf eine bekannte zu (10 Meilen vor ihrem Rand) oder bist du drin, hörst du einmal: *„Enfield one one, Overlord, SAM threat, SA-6, bullseye zero eight four, 10.“* Ohne Bullseye nennt der Lotse *„bearing …, Entfernung“* von dir aus. Das System wird genannt, wenn der Radartyp bekannt ist. Dieselbe Stellung warnt erst wieder, nachdem du 20 Meilen Abstand hattest.

#### Waffenstatus-Sektoren

Modul GCI / Bodenradar: abgewählt wird der Einflug in einen Sektor nicht angesagt.

Ein Sektor kann *weapons free*, *tight* oder *hold* sein. Du legst ihn entweder in der Mission an, als Triggerzone mit *„WEAPONS FREE“*, *„WEAPONS TIGHT“* oder *„WEAPONS HOLD“* im Namen (der Rest des Namens ist der Sektorname, *blue* oder *red* darin beschränkt ihn auf diese Seite, z. B. *„WEAPONS HOLD blue Kobuleti“*; eine Vierecks-Zone zählt als der Kreis darum), oder in der `config.jsonc` unter [`WeaponZones`](#configjsonc-referenz). Bist du eingecheckt und in der Luft und fliegst hinein, sagt der Lotse *„Enfield one one, Overlord, entering Kobuleti sector, weapons hold.“* (Zone ohne Namen: *„weapons hold in this sector“*). Überlappen sich Sektoren, zählt der strengste. Denselben Sektor sagt er erst wieder an, nachdem du zwei Minuten außerhalb aller Sektoren warst. In einem *hold*-Sektor (du oder dein Ziel) sagt die sowjetische Abfangführung *„weapons hold“* statt *„launch authorised“*. Nur Sprache: an den Einsatzregeln in DCS ändert sich nichts.

#### Sichtidentifikation

Ein Kontakt bleibt *bogey*, bis er identifiziert ist. *„Magic, Enfield 1-1, request identify“* (auch *„identify“*, *„request visual ID“*) startet eine Abfangführung auf den genannten, zugewiesenen oder nächsten bogey: *„Enfield one one, Magic, intercept and identify, report type, vector zero four seven for intercept, …“*; nah dran endet sie mit *„merged, report type.“* Bist du innerhalb 5 Meilen, sag *„visual ID, hostile“* (auch *„identified“*, *„VID complete“*): alle auf der Frequenz hören *„Magic, single group, visual ID, hostile, MiG 21Bis.“*, und ab dann ist die Gruppe für deine ganze Seite hostile. Der Typ kommt aus der Mission, nicht aus dem, was du sagst. Weiter weg: *„negative, single group 12 miles, close for visual ID.“*; ist nichts Unbekanntes da: *„negative, no bogey.“*

#### Check-in und Check-out

Das AWACS ruft dich von sich aus erst nach dem Check-in. Ein Check-in am Boden bekommt *„check in airborne“* und zählt nicht. Stellst du nach der Landung ab, ist dein Check-in gelöscht. Ein Touch-and-go behält ihn.

| Du sagst | AWACS antwortet |
|---|---|
| „Overlord, Enfield 1-1, **checking in**“ (auch *check in*, *with you*, *on station*; ein Sprit-State darf folgen) | *„Enfield one one, Overlord, radar contact, picture, …“*. Ist eine heiße Gruppe innerhalb 30 NM, kommt die Bedrohung zuerst: *„threat, group BRAA …“* |
| „Overlord, Enfield 1-1“ (nur Rufzeichen) | Noch nicht eingecheckt: Check-in mit Picture. Schon eingecheckt: *„go ahead.“* |
| „**checking out**“ / „check out“ | *„copy checking out, good day.“* Danach keine Rufe mehr von sich aus. |

Checkst du direkt nach dem Start tief ein, hörst du „radar contact“ genau einmal. Bist du eingecheckt, aber das AWACS hat noch keinen Radarkontakt gemeldet, holt es das mit Picture nach, sobald du durch etwa 3000 ft über Grund steigst.

Solange du beim AWACS eingecheckt bist, überwacht die Zonenwache des Platzes nur Platzrunde und Bahn.

#### Deine Sprüche

| Du sagst (erkannte Wörter) | Antwort |
|---|---|
| **picture** | Bild der drei nächsten Gruppen (Format unten). *„picture clean“*, wenn nichts da ist. |
| **bogey dope**, **braa**, **threat**, **nearest bandit**, **nearest group**, **snap** | Nächste Gruppe: *„Enfield one one, Overlord, group BRAA 354, 20, 20 thousand, hot, hostile, single, Fulcrum.“* Ohne etwas: *„clean.“* |
| **declare** + Position: *„declare bullseye 030 45“* oder *„declare 0 3 0 for 4 5“* (Peilung/Entfernung von dir) | Sucht im Umkreis von 5 NM um diesen Punkt und antwortet *„bullseye 030, 45, hostile, single, Fulcrum“*, *„friendly“*, *„furball“* (Feind und Freund gemischt), *„neutral …“* oder *„clean“*. |
| **declare** ohne Position, mit Radar-Lock | Dein aufgeschaltetes Ziel, innerhalb 3 NM und ±5000 ft. Kann auch *„bogey“* liefern (da ist ein Flugzeug, aber das AWACS hat es nicht erfasst). Nur für den Spieler am PC mit DCS Theatre Control. |
| **declare** ohne Position und ohne Lock | Nächste Gruppe, auch neutrale Flugzeuge. |
| **spike** / **spiked 270** (missweisende Peilung; Ziffern einzeln sprechen geht) | *„spike 270, group BRAA …, hostile …“* oder *„spike 270, nothing known.“* Ein eigener Jäger in der Richtung: *„spike 270, buddy spike, BRAA 265, 15, 25 thousand, hot.“* Ohne Peilung: *„say spike bearing.“* |
| **sort**, **request sort**, **targeting**, **request target** | Ziele je Element von links nach rechts: *„Enfield one one, Overlord, target lead group BRAA … Enfield one three, target trail group BRAA …“*. Eine Zweierrotte bekommt eine Gruppe, eine Viererrotte zwei. |
| **committing**, **targeting**, **targeted**, **engaged**, **engaging** (optional mit Gruppenname wie *„north group“* oder Richtung *north/south/east/west*) | Bestätigt diese Gruppe mit BRAA, sonst die nächste: *„Enfield one one, Overlord, north group BRAA 354, 20, 20 thousand, hot.“* Benennst du eine namenlose Gruppe zuerst nach ihrer Richtung, gilt dieser Name. Ab dann ist die Gruppe deine: keine Threat-Rufe mehr zu ihr, nur kurze Ziel-Updates bei 20 und 10 NM. Hat ein anderer eigener Flug (Spieler oder KI) die Gruppe schon, lehnt das AWACS ab: *„Enfield one one, Overlord, skip it, north group Ford one targeted.“* |
| **splash** / **splash 2** / **kill** | *„Overlord copies splash two, west group. East group remains.“* (die abgeschossene Gruppe, dann was bleibt: ein oder zwei Gruppennamen oder *„3 groups remain“*), oder *„Overlord copies splash two, picture clean.“*, wenn nichts mehr da ist. Das *picture clean* wiederholt danach niemand, auch nicht nach dem *„Overlord copies, splash, picture clean.“* eines eigenen KI-Jägers. |
| **winchester**, **RTB**, **tally** | *„Overlord copies.“* | winchester gibt außerdem deine Zuweisung frei.
| **unable** (mit Grund: *„unable, winchester / bingo / defensive“*) | *„copy.“* Die Gruppe geht an den nächsten freien Flug; bei winchester oder bingo wirst du nicht mehr verplant. Antwortest du auf ein commit nicht, fragt das AWACS nach 10 s einmal nach (*„commit north group, how copy?“*) und gibt die Gruppe nach 25 s dem nächsten Flug; nach zwei unbeantworteten commits wirst du nicht mehr verplant, bis du wieder sprichst. Eine kurze Quittung (*„Enfield one one.“*, *„resetting“*, *„copy“*) auf eine Weisung bekommt keine Antwort, *„committing“* direkt nach dem commit auch nicht (kein Echo). |
| **fox one/two/three**, **pitbull** (optional mit Gruppe) | Keine Antwort. Die Gruppe gehört dir: Ein eigener KI-Flug darauf hört *„Ford one, Overlord, skip it, north group Enfield one targeted.“* |
| **defensive** / **defending** / **missile** | Keine Antwort; deine Gruppe bekommt einen zweiten Flug. |
| **request support** (optional mit Gruppe) | *„copy, north group.“* und ein zweiter Flug wird angesetzt. |
| **judy** (oder *„targeted north group“*) | *judy*: keine Antwort. Danach keine Entfernungs-Updates mehr zu dieser Gruppe – du führst den Abfang selbst, das AWACS hält die Frequenz frei. |
| **merged** | keine Antwort, und das AWACS sagt für diese Gruppe nicht mehr selbst *„merged“*. |
| **fox …** / **defensive** | 5 s lang gehen auf der Frequenz nur dringende Sprüche (Threat, defending) raus; Lagebild, Antworten und Geplauder warten. |
| **say again** | Der letzte AWACS-Spruch an dich noch einmal. |
| **tanker**, **texaco**, **shell**, **arco** (etwa *„request nearest tanker“*) | *„nearest tanker Texaco, bearing 084, 30 miles, angels 22, TACAN 52 X-ray, contact Texaco 255.5.“* Weitere mögliche Antworten: *„no tanker airborne“* oder *„negative, no compatible tanker airborne“*, wenn kein Tanker zu deinem Flugzeug passt (Boom oder Korb). |
| **request vectors**, **vector for intercept**, **steer me** (mit Feind im Radarbild) | [Abfangführung](#abfangführung). |
| **request identify**, **identify**, **visual ID**, **identified** | [Sichtidentifikation](#sichtidentifikation) eines bogey. |
| **vector**, **home plate**, **bingo**, **nearest airfield**, **recovery**, **divert** (Platzname optional) | *„Kutaisi bears 245, 38 miles.“* Nur eigene oder neutrale Plätze. Mit Platzname dieser, sonst der nächste. |
| **mayday** / **pan pan** | *„roger mayday. Nearest friendly field Kutaisi, bearing 245, 38 miles, contact Kutaisi Approach two six three decimal zero. Say intentions.“* DCS Theatre Control wählt dann diesen Platz für dich, dessen Approach übernimmt den Notfall. |
| alles andere | *„say again.“* |

#### Format des Picture

- **BRAA** ab deiner Position: missweisende Peilung ziffernweise, Entfernung in NM, Höhe („20 thousand“, „5 hundred“), dann der Aspekt: **hot**, **flank** + Richtung, **beam** + Richtung, **drag** + Richtung.
- **Bullseye für alle, BRAA für dich:** Picture und Lage-Updates (new group, split, combined, picture clean) gehen an alle auf der Frequenz im Bullseye-Format mit Flugrichtung, *„Overlord, new group, bullseye 030, 45, 20 thousand, track south, hostile, single.“* Sprüche für einen Flug (threat, bogey dope, snap, spike, commit, pop-up) bleiben BRAA von dir aus. Braucht einen Bullseye in der Mission, sonst ist alles BRAA. `"AwacsBullseye": false` (Standard `true`) stellt alles auf BRAA von dir zurück.
- **Gruppen:** Kontakte innerhalb 3 NM zueinander bilden eine Gruppe. Das Picture nennt bis zu drei Gruppen:
  - 1 Gruppe: *single group*
  - 2 Gruppen: *azimuth* (nebeneinander) oder *range* (hintereinander)
  - 3 Gruppen: *wall*, *ladder*, *vic* oder *champagne*
  - mehr als 3: *„5 groups“*, dann die drei nächsten
- **Gruppennamen** (north group, lead group, trail group, east lead group …) gelten in späteren Sprüchen bis zum nächsten Picture. Sie gehören deiner Seite, nicht dir: Alle Spieler und alle eigenen KI-Flüge an diesem AWACS nennen dieselbe Gruppe gleich. Die einzige Gruppe im Radarbild ist die *single group*; eine Gruppe, die in keinem Picture benannt wurde, bekommt beim ersten Ansprechen einen Namen nach ihrer Lage zu den anderen (*„north group“*) und behält ihn.
- **Zusätze:** *hostile / bogey / neutral*; *single / two contacts / heavy, N contacts*; *fast* (ab 600 kt) / *very fast* (über 900 kt); *high* (über 40.000 ft) / *low* (unter 1000 ft über Grund). Der Typ kommt zuletzt: NATO-Namen für östliche Typen (Flanker, Fulcrum, Fishbed …), Spitznamen für westliche (Hornet, Viper, Eagle …).
- **Wer welche Gruppe hat:** Hat ein anderer eigener Flug eine Gruppe, sagen Picture, bogey dope und snap das am Ende: *„…, hostile, single, Fishbed, Ford one targeted.“*
- **Kurze Folgemeldungen:** Alle Zusätze hörst du beim ersten Ruf zu einer Gruppe, in jedem Picture und in jeder Antwort auf bogey dope, declare, snap und spike. Folgemeldungen von selbst (threat, commit, split …) nennen nur Name, Ort, Höhe und Aspekt, *„threat, north group BRAA 354, 15, 20 thousand, hot.“*, dazu nur, was sich geändert hat (*„single“* nach einem Abschuss, ein neuer Typ, *„hostile“* nach der Erklärung). Die AWACS-Stimme spricht zügig; eine Folgemeldung dauert etwa 5 Sekunden.

#### Rufe des AWACS von sich aus (nur nach Check-in)

| Ruf | Wann |
|---|---|
| *„threat, group BRAA …, hot, hostile …“* | Eine **nicht vergebene** Gruppe zeigt innerhalb 30 NM auf dich (hot oder flank). Erneut bei jeder Annäherungsstufe (20/10/5 NM) und alle 45 s, solange sie innerhalb 10 NM hot bleibt. Keine Threat-Rufe zu einer Gruppe, auf die du oder ein anderer eigener Flug committed hat oder die er targeted. |
| *„commit east group, BRAA …“* / *„maintain CAP.“* | Das AWACS führt als Air Battle Manager den Luftkampf deiner Seite: Es verteilt die Feindgruppen auf die Jäger auf Station, also eigene KI-Jäger und Spieler, die **on station** gemeldet haben (CAP-Auftrag, z. B. *„Overlord, Enfield 1-1, on station“*). Jede Gruppe, die innerhalb 60 NM hot wird (40 NM bei einem Flug nur mit Fox 2), bekommt einen Flug, ein Leaker unabhÃ¤ngig vom Aspekt, eine große Gruppe (ab 3 Kontakten) zwei; das AWACS nimmt den nächsten Flug mit Raketen (Fox 3 zuerst) und Sprit. Die anderen Flüge hören *„maintain CAP.“* Die Zuweisung gilt, bis die Gruppe abgeschossen oder verschwunden ist oder der Flug RTB, bingo oder winchester ist. Ohne „on station“ gibt es nur Threat-Rufe, und du hörst die Zuweisungen der anderen. „RTB“, „bingo“, „off station“ oder „checking out“ beenden den Auftrag. |
| *„east group BRAA 012, 19, 26 thousand, hot.“* | Kurzes Ziel-Update zu **deiner** Gruppe (committed oder targeted) bei 20 und 10 NM, ohne Zusätze. |
| *„reset.“* / *„picture clean, reset.“* | Deine Gruppe ist abgeschossen oder verschwunden – oder zieht seit 2 Minuten jenseits deiner Commit-Reichweite + 10 NM ab: zurück auf deine CAP. Etwa eine Minute später kannst du die nächste offene Gruppe bekommen: *„recommit west group, BRAA …“* |
| *„north group, flank west.“* | Deine Gruppe hat um 45° oder mehr gedreht: ihr neuer Aspekt zu dir (hot, flank, beam, drag und ihr Kurs). |
| *„Overlord, north group, 45 miles from Overlord, hot, Overlord moving south.“* (an alle) | Eine Gruppe fliegt unter 50 NM auf das AWACS zu: sie wird zuerst verplant (wie ein leaker), und das AWACS weicht 10 Minuten lang 40 NM aus. |
| *„picture, 2 groups …“* (statt *„new group“*) | Eine zweite Gruppe ist aufgetaucht und deine *„single group“* hat einen neuen Namen (z. B. *„west group“*); höchstens einmal pro Minute. |
| *„Overlord, new group, bullseye …“* (an alle) / *„pop-up group, BRAA …“* (an dich) | Eine Gruppe wird erstmals innerhalb `"AwacsNewGroupNm"` erfasst (Standard 200, Bereich 40–200). Pop-up, wenn sie erstmals innerhalb 30 NM um dich auftaucht. |
| *„Overlord, west group split, 2 groups azimuth 6, east group bullseye …, west group bullseye …“* / *„Overlord, north and south groups combined, bullseye …“* (an alle) | Wenn die Änderung 12 s stabil ist, höchstens einmal pro Minute je Gruppe. |
| *„north group merged.“* | Eine Gruppe innerhalb 3 NM um dich und weniger als 5000 ft über oder unter dir. Mit dem Gruppennamen aus dem Picture; eine Gruppe ohne Namen nur *„merged.“* |
| *„Overlord, west group faded, last known bullseye 336, 63.“* (an alle) | Eine gemeldete Gruppe ist seit 30 s nicht mehr erfasst und wurde nicht abgeschossen. Taucht sie wieder auf, ist sie wieder *new group* (bzw. *pop-up*). |
| *„Overlord, furball, bullseye 354, 20.“* (an alle; ohne Bullseye an dich in BRAA) | Ein eigener Jäger und eine Feindgruppe sind innerhalb 5 NM beieinander. Je Gruppe einmal in 2 Minuten; solange es dauert, gibt es zu dieser Gruppe keine einzelnen Threat-Rufe. |
| *„Overlord, leaker, north group, bullseye 040, 20, 15 thousand, track east, hostile.“* (an alle) | Eine Feindgruppe, die niemand targeted hat, ist an der CAP vorbei (näher am nächsten eigenen Platz als jeder Jäger auf Station) und hält auf diesen Platz zu. Je Gruppe einmal; nur, wenn es eine CAP gibt. |
| *„Overlord, picture clean.“* (an alle) | Seit 2 Minuten keine Gruppe auf dem Radar. Danach zählt jede Gruppe wieder als „new“. Nicht, wenn *picture clean* eben nach einem splash gesagt wurde. |

- **Dringendes auf Guard:** bist du nicht auf die AWACS-Frequenz gerastet, werden Threat- und Merged-Rufe auf Guard (243.0 / 121.5) wiederholt, höchstens einmal pro Minute: *„Enfield one one, Overlord on guard, threat, … Contact Overlord 251.5.“*
- **Mehrere Spieler auf derselben AWACS-Frequenz:** einen „new group“- oder „picture clean“-Ruf, den ein anderer Spieler gerade gehört hat, bekommst du nicht noch einmal.
- **Rotten mit mehreren Spielern:** Rufe von sich aus gehen an den Lead.
- **Debriefing:** AWACS-Check-in, Check-out, Threat- und Merged-Rufe kommen ins Debriefing, bis zu 10 Zeilen.

#### Beispiel

```
Du:       Overlord, Enfield 1-1, on station, angels 22.
Overlord: Enfield one one, Overlord, radar contact, picture, 2 groups azimuth 10.
          East group, bullseye 040, 60, 26 thousand, track west, hostile, two contacts, Flanker.
          West group, bullseye 020, 58, 25 thousand, track south, hostile, single, Fulcrum.
...
Overlord: Ford one, Overlord, commit west group, BRAA 290, 35, 25 thousand, hot.
Overlord: Enfield one one, Overlord, commit east group, BRAA 012, 38, 26 thousand, hot.
Du:       Overlord, Enfield 1-1, committing east group.
Overlord: Enfield one one, Overlord, east group BRAA 012, 36, 26 thousand, hot.
Overlord: Enfield one one, Overlord, east group BRAA 013, 19, 26 thousand, hot.
Du:       Overlord, Enfield 1-1, splash two.
Overlord: Enfield one one, Overlord copies splash two.
Overlord: Enfield one one, Overlord, reset.
Du:       Overlord, Enfield 1-1, bingo, request vectors to Kutaisi.
Overlord: Enfield one one, Overlord, Kutaisi bears 245, 62 miles.
```

### Tanker

#### Welcher Tanker antwortet

- **Name:** das DCS-Rufzeichen des Tankers (Texaco, Shell, Arco …), nicht der Gruppenname.
- **Zwei Tanker gleichen Namens:** sind zwei in der Luft (etwa Texaco 1-1 und Texaco 2-1), wird jeder mit Nummer angesprochen, *„Texaco two one“*. Jeder hat eigene Warteschlange und eigene Kurvenrufe. Mit *„Texaco 2-1, …“* wählst du einen.
- **Auswahl:** der Tanker, den du nennst. Sonst der, mit dem du schon arbeitest, sonst der nächste passende.
- **Boom oder Korb:** Boom-Tanker (KC-135, KC-10) bedienen F-16, F-15, F-4, A-10, B-1, B-52, C-17 und E-3. Korb-Tanker (KC-135MPRS, KC-10 mit Drogue und andere) alle anderen. Rufst du einen Tanker der falschen Art, lehnt er sofort ab und nennt den passenden, ohne Join: *„Enfield one one, Texaco, negative, basket only, Shell two one has the boom, bearing 264, 30 miles, angels 22.“*
- **Keine Luftbetankung:** Flugzeuge ohne Tanksonde bzw. Aufnahme bekommen *„negative, no compatible tanker“*. Dazu zählen Hubschrauber, MiG-15/19/21/29, F-5, F-86, Su-27, Su-25 (nicht die Su-25T), Trainer und Warbirds.

#### Wer spricht, Korb und Boom

Es spricht immer der **DCS-Theatre-Control-Tanker**, auch wenn die Mission einen eigenen DCS-Tanker hat. Er führt den ganzen Ablauf wie unten beschrieben.

DCS bedient Korb bzw. Boom aber nur über seinen eigenen Tankerdialog im F-Menü. Für **den Spieler am PC mit DCS Theatre Control** drückt DCS Theatre Control deshalb im Hintergrund das DCS-Funkmenü für dich: *Intent to refuel* erst beim Join (*„cleared to join“*), nicht schon bei der Anfrage, *Ready pre-contact* bei deinem „pre-contact“. Darauf muss der DCS-Tanker selbst antworten, sonst fährt DCS Korb oder Boom nicht aus, und ein stummer DCS-Tanker reagiert auf das Menü gar nicht. Bis zum Join schweigt der DCS-Tanker der Mission deshalb, ab *„cleared to join“* hörst du ihn zusätzlich zum DCS-Theatre-Control-Tanker. Direkt nach dem Hörbarschalten ignoriert DCS das Menü, deshalb geht das erste *Intent to refuel* 5 Sekunden nach *„cleared to join“* raus. 15 Minuten nach dem letzten dieser Schritte schweigt er wieder.

- Der DCS-Theatre-Control-Tanker hört und spricht auf der Missionsfrequenz des Tankers (AWACS und Funkrad nennen sie) und auf dem Standard 255.5. Mit Easy Communication rastet DCS dein Funkgerät selbst auf die Missionsfrequenz. Teilt sie sich der Tanker mit einem Platz (etwa 261.0 = Senaki UHF), wechselt DCS Theatre Control deshalb nicht den Platz.
- Das nutzt `"CommsKey"` (DCS-Funkmenü-Taste als Scancode, Standard `43`, also `\` auf US- und `#` auf deutschen Tastaturen). Mit `0` drückt DCS Theatre Control das Menü nicht. Ältere `config.jsonc` enthalten die Zeile nicht, dann gilt der Standard. Ist deine Menütaste eine andere, die Zeile ergänzen, z. B. `"CommsKey": 43,`.
- Das DCS-Funkmenü muss zu sein, wenn DCS Theatre Control drückt. Leg die SRS-PTT nicht auf dieselben Knöpfe wie eine DCS-Funk-PTT, die das Menü öffnet (z. B. COMM 1 / COMM 2 der Hornet mit Easy Communication): Der Druck von DCS Theatre Control landet sonst im offenen Menü und schließt es.
- DCS Theatre Control fragt DCS, in welcher Stufe sein Tankerdialog steht, und drückt nur, was dazu passt: *Intent to refuel*, wenn es keinen Tankerdialog gibt, *Ready pre-contact*, wenn DCS darauf wartet und du „pre-contact“ gemeldet hast, ab *cleared contact* nichts, denn F1 wäre dann *Abort refuel*. Antwortet der DCS-Tanker nicht innerhalb von etwa 25 Sekunden auf *Intent to refuel*, schickt DCS Theatre Control ihn noch einmal. Ein weiteres „pre-contact“ nach dem Abrutschen vom Korb drückt deshalb nichts; einfach wieder andocken. Nach vollem Tank beendet DCS seinen Dialog, und ein neues „pre-contact“ sendet wieder *Intent to refuel*. Ohne den KI-Wingmen-Teil des Mods (`DcsTheatreControlWing.lua`) kann DCS Theatre Control nicht fragen und rät nach dem, was es vorher gedrückt hat.
- Ist das DCS-Funkmenü offen, wenn DCS Theatre Control es drücken will, schließt DCS Theatre Control es zuerst. Bleibt das Hauptmenü danach offen, weil DCS eine Taste verpasst hat, schließt es DCS Theatre Control und drückt die Tasten noch einmal. Zeigt DCS stattdessen einen eigenen Dialog (oder fehlt `DcsTheatreControlWing.lua`), wird nichts mehr gedrückt.
- Mit Easy Communication aus drückt DCS Theatre Control das Menü auch nicht: *Intent to refuel* und *Ready pre-contact* sendest du dann selbst mit der Menütaste deines Funkgeräts (oder VAICOM).
- **Andere Spieler** im Multiplayer (auf einem dedizierten Server: alle Spieler) brauchen das DCS-Tankermenü nicht: DCS Theatre Control lässt den Server *Intent to refuel* nach *„cleared to join“* und *Ready pre-contact* bei Pre-contact für sie senden (das Menü selbst zu drücken geht weiterhin). DCS Theatre Control hält den DCS-Tanker für sie ab *„cleared to join“* 15 Minuten lang hörbar, sonst würde er die Meldungen ignorieren. Dasselbe gilt für dich mit `"CommsKey": 0`. Auf einem dedizierten Server getestet, andere Aufbauten sind ungeprüft.

#### Deine Sprüche

| Du sagst (erkannte Wörter) | Tanker antwortet |
|---|---|
| **request rejoin**, *join*, *rendezvous*, *refuel*, *fuel*, *tank*, *gas*, *AAR*, *checking in* | Treffpunkt: *„Enfield one one, Texaco, bearing 084, 30 miles, angels 22, track north, 280 knots, TACAN 52 X-ray. Expect the join in 5 minutes, 1000 feet below, report visual.“* |
| noch einmal **request rejoin** während des Treffens | *„continue, bearing 084, 18 miles, report visual.“* Das Treffen beginnt nicht neu. |
| **say altitude** / *angels* / *block*, **say speed** / *airspeed* / *knots*, **say track** / *heading* / *course*, **say TACAN** (auch mit *request*, *confirm*, *what*) | Nur das Gefragte, mehreres in einem Spruch: *„Enfield one one, Texaco, angels 22, 280 knots.“* Ohne Bake: *„negative TACAN“*. Ändert nichts am Ablauf, geht in jedem Zustand. |
| **say position** / *status* / *bearing* / *range* / *where* | Alles: *„bearing 084, 18 miles, angels 22, track north, 280 knots, TACAN 52 X-ray.“* Funkrad: Tanker → Say position. |
| **request vector** (während des Treffens) | Sofort ein neuer Vektor mit Kurs. |
| **judy** / *radar contact* | *„roger, report visual.“* Die Join-Führung endet, der Join selbst braucht weiter „visual“. *negative visual* oder *no joy* bekommt dieselbe Antwort, die Führung läuft weiter. |
| **visual** (*tally*, *in sight*), mehr als 8 NM weg | *„continue, 20 miles, report visual.“* |
| **visual**, innerhalb 8 NM | *„cleared to join, observation left wing, number 1.“* Warten mehrere: *„number 2. Enfield one two first, then Enfield one one.“* Vor der 3-9-Linie des Tankers (mehr als 0,5 NM vor ihm): gibt er den Join trotzdem frei, mit Hinweis: *„cleared to join, left observation, number 1. Rejoin from astern, Texaco one one 6 o'clock, 2 miles.“* Angeschlossen wird weiter von hinten, darum kümmerst du dich selbst. |
| **moving to …** (*moving to pre-contact*, *moving into left observation*, *moving to the right wing*) | Keine Antwort. Das ist deine Rücklesung, melde dich, wenn du dort bist. |
| **observation** / **left wing** / **joined** / **stabilized left observation** | Nach dem Join: *„cleared pre-contact.“* Sind andere vor dir: *„stabilize observation left wing, number 2.“* Noch ohne Join-Freigabe (innerhalb 2 NM): *„cleared to join, left observation, number 1.“* |
| **pre-contact** (*precontact*, *in position*, *ready for contact*, *stabilized*, *ready to refuel*) | *„Enfield one one, cleared contact, basket ready.“* bzw. *„boom ready“*. Mehr als 2 NM weg: *„negative, bearing 084, 12 miles, report visual.“* Noch nicht dran: *„negative, hold observation left wing, number 2.“* Noch ohne Join-Freigabe: *„negative, not cleared pre-contact, cleared to join, left observation, number 1.“* |
| **disconnect** | *„copy disconnect, move to the right wing.“* |
| **right wing** | *„roger, report complete or request more.“* |
| **complete** / *thanks* / *good day* / *departing* / *leaving* | *„total offload 5.4, cleared to depart, contact Overlord 251.5.“* (Abgabe in tausend lb). Ohne AWACS: *„… frequency change approved.“* |
| alles andere | *„say again.“* Anderes Gerede am Tanker, etwa ein Sprit-State, setzt deinen Kontakt nie zurück. |

#### Was am Boom bzw. Korb passiert

DCS Theatre Control reagiert auf den echten DCS-Tankkontakt:

- **Kontakt:** *„Contact.“*
- **Trennung vor vollem Tank** (vom Korb gefallen): *„disconnect, return to pre-contact.“* Du behältst deinen Platz, und koppelst du innerhalb 2 Minuten wieder an, geht dieselbe Betankung weiter.
- **Trennung mit vollem Tank:** *„Enfield one one, disconnect, you received 6200 pounds. Clear right wing. Report complete, or pre-contact for more.“* Der Nächste in der Reihe bekommt dann sein eigenes *„Enfield one two, Texaco, cleared pre-contact.“*
- **Reihenfolge:** wer zuerst am Tanker war, nicht wer zuerst gefragt hat.

#### Join-Führung und Coaching

- **Join-Führung**: bist du beim AWACS eingecheckt, führt dich nach deiner Tankeranfrage das AWACS auf einen Abfangkurs 1000 ft unter ihm. Zum Beispiel: *„Enfield one one, Texaco, turn left heading 040 for the join, Texaco 11 o'clock, 25 miles, maintain angels 21.“* Ziel ist ein Punkt 2 NM hinter dem Tanker. Kommst du von vorn, führt der Kurs mit 2 NM Versatz an deiner Seite vorbei und danach hinter den Tanker, nicht in seine Nase. Der erste Vektor kommt 30 s nach der Anfrage. Danach nur bei 10 NM oder wenn du mehr als 30° daneben bist, höchstens einmal pro Minute (beim Eindrehen hinter den Tanker alle 30 s). Innerhalb 5 NM hinter dem Tanker: *„Enfield one one, Texaco 12 o'clock, 5 miles, report visual.“* *„judy“* oder Wegdrehen beendet die Führung, *„request vector“* holt sofort einen neuen Vektor. Bist du beim AWACS eingecheckt, gibt das AWACS die Vektoren auf seiner Frequenz, wie in echt (*„Enfield one one, Overlord, turn left heading 040 for the join, …“*, zum Schluss *„… report visual to Texaco.“*). *„judy“* geht dann ans AWACS, *„visual“* an den Tanker. Ohne AWACS bekommst du nur die erste Peilung und fliegst den Join selbst (A/A-TACAN, Radar), wie in echt, wo der Tanker nicht vektoriert. *„request vector“* holt einen Vektor vom Tanker. Mit `"TankerVectors": true` führt dich der Tanker wie beschrieben selbst.
- **Coaching** hinter dem Tanker:
  - *„slow closure.“*
  - *„stabilize.“*
  - Nur Boom: *„forward 80.“* (Fuß)
- **Tankerkurven:** einmal an alle Empfänger: *„Texaco, turning right.“*
- **Breakaway:** *„breakaway, breakaway, breakaway.“*, wenn du zu nah kommst, zu schnell aufschließt oder im Kontakt den Tankbereich verlässt. Alle 15 s wiederholt und im Debriefing gezählt. Danach bist du zurück in der Beobachtung: kein *„return to pre-contact“*, für ein neues *„cleared contact“* wieder *pre-contact* melden.
- **Annäherung ohne Freigabe:** hast du keine Betankung angefragt und kommst innerhalb 3 NM und ±1000 ft an einen eigenen Tanker, hörst du *„Enfield one one, Texaco, you are not cleared to join, remain 1000 feet below, report ready for rejoin.“* Höchstens einmal alle 3 Minuten, als Verstoß im Debriefing. Nicht in diesen Fällen:
  - Du schließt von hinten auf Tankerkurs auf.
  - Dein Rottenführer ist schon freigegeben.
  - Du bleibst direkt nach „complete“ im Block.
- **Tanker verlassen:** fliegst du mehr als 10 NM weg, endet deine Betankung.

**Kontakt und Anschluss nur mit Freigabe** (Tanker-Stimme von DCS Theatre Control, siehe oben):

- **Kontakt ohne „cleared contact“:** *„Enfield one one, Texaco, you are not cleared contact, disconnect, return to pre-contact.“* (*„... return to left observation.“*, wenn du noch nicht gejoint hast oder nicht an erster Stelle stehst) und ein Verstoß. Hängt schon ein anderer Empfänger an diesem Tanker, kommt stattdessen *„breakaway, breakaway, breakaway.“*
- **Zu nah vor „cleared to join“:** hast du ums Tanken gebeten, aber noch keine Anschlussfreigabe, und kommst innerhalb 1 NM und ±500 ft an den Tanker: *„Enfield one one, Texaco, not cleared to join, remain 1000 feet below, report visual.“* Bist du 30 s später noch dort: Verstoß.

#### Beispiel (Multiplayer-Mitspieler, DCS-Theatre-Control-Tankerstimme)

```
Du:      Texaco, Enfield 1-1, request rejoin.
Texaco:  Enfield one one, Texaco, bearing 084, 30 miles, angels 22, track north, 280 knots, TACAN 52 X-ray.
         Expect the join in 5 minutes, 1000 feet below, report visual.
Texaco:  Enfield one one, Texaco, turn right heading 095 for the join, Texaco 1 o'clock, 30 miles, maintain angels 21.
Du:      Texaco, Enfield 1-1, say speed.
Texaco:  Enfield one one, Texaco, 280 knots.
Texaco:  Enfield one one, Texaco 12 o'clock, 5 miles, report visual.
Du:      Texaco, Enfield 1-1, visual.
Texaco:  Enfield one one, Texaco, cleared to join, observation left wing, number 1.
Du:      Texaco, Enfield 1-1, observation left wing.
Texaco:  Enfield one one, Texaco, cleared pre-contact.
Du:      Texaco, Enfield 1-1, pre-contact.
Texaco:  Enfield one one, cleared contact, basket ready.
Texaco:  Contact.
Texaco:  Enfield one one, disconnect, you received 6200 pounds. Clear right wing. Report complete, or pre-contact for more.
Du:      Texaco, Enfield 1-1, refuel complete.
Texaco:  Enfield one one, Texaco, total offload 6.2, cleared to depart, contact Overlord 251.5.
```

### Range

Einen Range-Lotsen gibt es nur, wenn die Mission eine Triggerzone mit dem Wort **Range** im Namen hat (an beliebiger Stelle: *Range 62*, *Dogbone Range*; nicht *Orange*). Jede solche Zone ist eine eigene Range, eine Mission kann also mehrere haben.

- **Name:** der Zonenname ist der gesprochene Name. Heißt die Zone nur *Range* (oder ist der Name sehr kurz), wird sie nach der Reihenfolge *Range Alpha*, *Range Bravo* usw. genannt. Mit einem Namen wie *Range 62* oder *Range Nord* (`_` wird zum Leerzeichen) heißt der Lotse so.
- **Rufzeichen:** steht Range nicht am Anfang, sind die Wörter davor das Rufzeichen der Range. Eine Zone *Dogbone Range 268.5* meldet sich als *Dogbone Range*, rufen kannst du sie mit *„Dogbone, Enfield 1-1, checking in“* oder *„Dogbone Range, Enfield 1-1, checking in“*.
- **Frequenz:** steht im Zonennamen eine Frequenz zwischen 108 und 399 MHz (*Range 62 268.5*), hat diese Range ihre eigene Frequenz. Sonst gilt `"Range"` aus config.jsonc.
- **Welche Range antwortet:** der genannte Name, sonst die Range, bei der du eingecheckt bist, sonst die zur gesendeten Frequenz, sonst die nächste zu deiner Position.
- **Hot und Treffer** gelten je Range: ein Flugzeug in einer Range sperrt die andere nicht, Einschläge zählen nur für die Range, in der sie fallen.
- **Threat Range** (#92, Stufe 1): steht im Zonennamen das Wort **Threat** (*Threat Range 270.5*), schießt die Range zurück. Bodeneinheiten in der Zone halten das Feuer, und die Gruppen mit Boden-Luft-Raketen richten sich nach deinen Rufen:
  - Niemand eingecheckt: Die Stellung ist abgeschaltet.
  - **checking in**: Die Stellung ist an (Radar läuft), hält aber das Feuer.
  - **in hot**: Feuer frei, die Stellung bekämpft dich (*„cleared hot, threats are live.“*).
  - **off**: Die Stellung bleibt an und hält wieder das Feuer (*„Threats on hold.“*).
  - **checking out** (*checking off*): Die Stellung schaltet ab.
  - **abort** (*abort, abort, abort*, *knock it off*): Die Übung ist sofort für alle auf dieser Range beendet. Die Stellung schaltet ab, niemand ist mehr hot oder eingecheckt, und die Range sagt *„abort, abort, abort. All aircraft weapons safe, threats cold, maintain separation. Exercise terminated, report check in to continue.“*

  Ein Ruf, der nicht passt, ändert nichts: Die Range nennt dir deinen Status und die Rufe, die jetzt passen, zum Beispiel *„you are off already, threats are on hold. Report in hot or checking out.“* oder *„you are cleared hot already, threats are live. Report off.“* Auschecken kannst du jederzeit, auch wenn du hot bist.

  Jede ihrer Raketen wird 200 m vor dir zerstört, und die Range sagt „missile kill, you are dead. Simulated, continue.“ Weichst du aus, hörst du „missile defeated“ (oder „2 missiles defeated“), sobald die letzte auf dich gelenkte Rakete weg ist. Beides steht auch im Debriefing. Rohrwaffen (Flak) bleiben auf Feuer halten, weil sich ihre Treffer nicht rückgängig machen lassen. „in hot“ wird aus jeder Entfernung freigegeben, „IP inbound“ ist nicht nötig, und der Anflug hat kein Zeitlimit: „report off“ kommt erst, wenn du 60 s lang mehr als 10 NM außerhalb der Zone bist und wegfliegst. Ohne Check-in bist du nicht geschützt, dann sind die Raketen echt. Die SAM-Stellung stellst du im Missionseditor in die Zone. Die Range spawnt nichts und baut zerstörte Stellungen noch nicht neu auf.

- **Ziele:** feindliche Bodeneinheiten in der Zone. DCS Theatre Control misst deine Treffer, spawnt aber nichts.
- **Gewertete Waffen:** deine Bomben, Raketen und Luft-Boden-Flugkörper werden gegen die nächste feindliche Bodeneinheit in der Zone gemessen. Ein Einschlag innerhalb 500 m zählt.
- **Uhrzeit-Angabe:** 12 Uhr ist dein Kurs beim Auslösen, 6 Uhr heißt also zu kurz.

#### Deine Sprüche

| Du sagst (erkannte Wörter) | Range antwortet |
|---|---|
| **checking in** (*check in*, *inbound*, *request entry*, *entering*, *with you*, *request range*) | *„Enfield one one, Range Alpha, altimeter two niner niner two, wind on target two seven zero at one zero, range is cold. Range bears one eight zero, 12 miles. Enter from the north, run-in headings one six zero to two zero zero, minimum altitude 1500 feet AGL. Report IP.“* Ist ein anderes Flugzeug hot: *„…, one aircraft in.“* statt *„range is cold“*. |
| **IP inbound** (nach dem Check-in) | *„Enfield one one, continue.“* Vor dem Check-in: *„negative, you are not checked in. Report check in.“* |
| **in hot** (*rolling in*, *inbound hot*, *in from the north*, *in heading 360*, *in now*, *ready in* oder ein Spruch, der auf „in“ endet) | *„cleared hot.“* (Bedingungen unten) |
| **in dry** | *„cleared dry.“* Gleiche Bedingungen wie für „cleared hot“ (unten). Ein trockener Anflug belegt die Range bis *off* (oder bis sie wie bei einem heißen Anflug von selbst frei wird), wird aber nicht gewertet. |
| **off** (*off safe*, *off west* …) | *„Enfield one one, pass 2, 3 impacts, best 40 feet at 6 o'clock, 2 gun hits. Report in hot or checking out.“* Warst du nicht hot (oder trocken): *„roger, range is cold.“* Mit *hung ordnance* oder *hot gun* in diesem oder einem früheren Spruch: *„pass 2, copy hung ordnance, check switches safe, no further hot passes, report checking out.“* |
| **winchester** | *„pass 2, …, check switches safe, report checking out.“* |
| **checking out** (*check out*, *leaving*, *departing*, *good day*) | *„check switches safe. 2 passes, best impact 40 feet at 6 o'clock. Cleared off the range to the north, contact Overlord 251.5, good day.“* Mit *hung ordnance* oder *hot gun* im Spruch (oder früher in diesem Besuch gemeldet): *„copy hung ordnance, check switches safe. … Cleared off the range to the north via the hung ordnance route, advise Approach, good day.“* |
| **checking in** zum zweiten Mal bei derselben Range | *„you are checked in already“* und noch einmal die Range-Daten, dann *„Report in hot or checking out.“* Durchgänge und Wertung bleiben. Bist du hot oder dry: *„you are checked in and cleared hot already. Report off.“* |
| **abort** (*aborting*) | beendet deinen Durchgang wie *off*. Auf einer Threat Range endet damit die Übung für alle (siehe oben). |
| **off** oder **abort** ohne Check-in | *„negative, you are not checked in. Report check in.“* |
| alles andere | *„say again.“* und die Rufe, die jetzt passen: *„Report check in.“*, *„Report in hot or checking out.“* oder, solange du hot oder dry bist, *„Report off.“* |

Zur Check-in-Antwort:

- Die Höhenmessereinstellung kommt vom nächsten Platz mit Wetterdaten, in inHg für westliche Typen und in hPa (*„QNH one zero one three“*) für andere (siehe `"AltimeterUnit"`).
- *Wind on target* kommt vom selben Platz. Ohne Wetterdaten fehlt er, unter 3 kt heißt es *„calm“*.
- Peilung, Entfernung und Einflugrichtung nur, wenn du mehr als 3 NM weg bist. Die Anflugkurse sind die Peilung zur Range ±20°; näher dran heißt es „run-in headings any“.

**Bedingungen für „cleared hot“:**

| Lage | Antwort |
|---|---|
| Nicht eingecheckt | *„negative, you are not checked in. Report check in.“* |
| Hung ordnance oder hot gun gemeldet | *„negative, hung ordnance, report checking out.“* |
| Am Boden oder mehr als 10 NM weg | *„continue, report in inside 10 miles.“* |
| Außerhalb der Zone und nicht auf sie zu | *„continue dry.“* |
| Ein anderes Flugzeug ist hot oder trocken drin | *„continue, one aircraft in.“* Sobald die Range frei ist, kommt *„cleared hot“* (bzw. *„cleared dry“*) ohne neuen Ruf, wenn Lage und Kurs noch passen. |

#### Wertung und Durchsetzung

- **Treffermeldung:** etwa 3 s nach dem letzten Einschlag einer Auslösung kommt ein Spruch:
  - *„Enfield one one, 40 feet at 6 o'clock.“*
  - *„rockets, best 100 feet at 7 o'clock.“*
  - *„direct hit.“*
  - *„no score.“* (kein Ziel innerhalb 500 m)
- **Zerstört:** ein zerstörtes Ziel bekommt einmal je Anflug *„good hits, target destroyed.“*
- **Auslösen ohne Freigabe:** *„check fire, check fire, check fire. Release without clearance, switches safe.“* Höchstens alle 30 s, der Anflug wird nicht gewertet, ein Verstoß kommt ins Debriefing. Entscheidend ist die Freigabe beim Auslösen, nicht beim Einschlag. Lang fallende Waffen, die mit Freigabe ausgelöst wurden, zählen.
- **Automatisches Ende eines Anflugs:**
  - Mehr als 10 NM aus der Zone, während du hot bist: *„Range Alpha, leaving the range, range is cold, pass 1. Report in hot or checking out.“*
  - Kein „off“ 60 s nach dem letzten Einschlag (180 s ohne jeden Einschlag) oder 60 s mehr als 3 NM draußen und abfliegend: zuerst *„Enfield one one, Range Alpha, report off.“* Kommt 30 s später immer noch kein „off“: *„Range Alpha, assuming you are off, range is cold, pass 1. …“* und ein Verstoß.
- **Neuer Besuch:** jeder Check-in beginnt wieder bei Pass 1. Landen und Abstellen beendet den Check-in; ein Touch-and-go behält ihn.
- **Debriefing:** jeder Anflug und eine Gesamtsumme über alle Besuche.

#### Beispiel

```
Du:     Range Alpha, Enfield 1-1, checking in from the north, angels 10.
Range:  Enfield one one, Range Alpha, altimeter two niner niner two, wind on target two seven zero
        at one zero, range is cold. Range bears one eight zero, 9 miles. Enter from the north,
        run-in headings one six zero to two zero zero, minimum altitude 1500 feet AGL. Report IP.
Du:     Range Alpha, Enfield 1-1, IP inbound.
Range:  Enfield one one, continue.
Du:     Range Alpha, Enfield 1-1, in hot.
Range:  Enfield one one, cleared hot.
Range:  Enfield one one, 40 feet at 6 o'clock.
Du:     Enfield 1-1, off safe.
Range:  Enfield one one, pass 1, impact 40 feet at 6 o'clock. Report in hot or checking out.
Du:     Range Alpha, Enfield 1-1, checking out.
Range:  Enfield one one, Range Alpha, check switches safe. 1 pass, best impact 40 feet at 6 o'clock.
        Cleared off the range to the north, contact Overlord 251.5, good day.
```

### JTAC und FAC(A)

Ein JTAC ist ein Lotse am Boden, ein FAC(A) einer in der Luft. Beide sprechen dich auf ein Bodenziel ein: Lage, 9-Liner, Readback, Markierung, Freigabe und Wirkungsmeldung. DCS Theatre Control liefert nur die Stimme. Der Lotse muss in der Mission vorhanden sein, und der Feind muss in seiner Sicht liegen.

- **Was als Lotse zählt:** eine Bodengruppe mit FAC-Aufgabe oder „JTAC“ im Namen ist ein JTAC. Eine Flugzeug- oder Hubschraubergruppe mit FAC-Aufgabe, der Aufgabe AFAC oder „JTAC“ im Namen ist ein FAC(A). „FACA“ im Gruppennamen macht sie immer zum FAC(A). Eine Gruppe, die ein Spieler fliegt, ist nie ein Lotse. Auch eine Gruppe, die ein Skript während der Mission erzeugt, zählt, wenn „JTAC“ oder „FACA“ in ihrem Gruppennamen steht oder wenn sie die Kopie einer Lotsengruppe der Mission ist (ihr Name beginnt mit dem Namen dieser Gruppe, etwa „Reaper#001“), denn DCS sagt einem Skript die Aufgabe einer erzeugten Gruppe nicht. Ein solcher Lotse nimmt das Rufzeichen seines Flugzeugs, wenn es eines hat, sonst einen Namen aus der JTAC-Liste von DCS, und die Konsolenzeile zeigt es. Eine Gruppe der Mission mit späterer Aktivierung braucht nichts Zusätzliches.
- **Rufzeichen und Frequenz:** das Rufzeichen ist der FAC-Callname aus dem Mission Editor (Axeman, Darknight, Warrior …). Die Frequenz ist die an der FAC-Aufgabe eingestellte, sonst `"JTAC": 133.5`. Auf der eigenen Missionsfrequenz sendet der Lotse in der Modulation aus der Mission (AM oder FM; das Funkgerät passend einstellen), auf der Config-Frequenz in `Modulation`. Der Laser-Code ist der an der Aufgabe, sonst 1688.
- **Was er sieht:** ein JTAC sieht feindliche Gruppen bis 8 km, ein FAC(A) bis 15 km, jeweils nur mit Sichtlinie. Er weist eine Gruppe nach der anderen ein: erst Luftabwehr, dann bewegte Gruppen, dann die nächste.
- **IP:** ein Navigationspunkt der Mission auf deiner Seite, der 3 bis 60 km vom Ziel liegt, dient als IP in Zeile 1.
- **Konsole:** das DCS-Theatre-Control-Fenster schreibt für jeden gefundenen Lotsen eine Zeile, auch für einen, den ein Skript später erzeugt, mit Rufzeichen und Frequenz.
- **Ohne Lotse** auf deiner Seite antwortet niemand und der Eintrag **JTAC** im Funkrad bleibt ausgeblendet. Das Modul lässt sich auch im Setup abwählen.

#### Deine Sprüche

Nenne das Rufzeichen des Lotsen (*Axeman one one*) oder *JTAC* / *FAC A* im Spruch. Über SRS reicht die Frequenz: es antwortet der Lotse auf dieser Frequenz. Teilen sich zwei Lotsen eine Frequenz, entscheidet das Rufzeichen im Spruch, sonst der, mit dem du gerade arbeitest, sonst der nächste. Im Funkrad listet „Check in“ die Lotsen, wenn deine Seite mehrere hat, den nächsten zuerst, mit Name und Frequenz. Das F10-Menü hat keine solche Liste: dort erreicht „Check in“ den nächstgelegenen Lotsen, und „Check in“ noch einmal, solange du eingecheckt bist, geht an den folgenden; eine Textzeile nennt ihn und seine Frequenz. Spätere Sprüche gehen an den, bei dem du eingecheckt hast.

| Du sagst (erkannte Wörter) | JTAC / FAC(A) antwortet |
|---|---|
| **checking in** (jeder erste Spruch; mit Bewaffnung und Playtime, z. B. *„checking in, 4 GBU-12, 2 Mavericks, playtime 30 minutes“*) | Mit Bewaffnung und Playtime bestätigt die Leitstelle beides zuerst (*„copy GBU 12, Maverick, playtime three zero minutes.“*), wählt die Waffe für den 9-Liner (Bomben, lasergelenkte zuerst, auf ein stehendes Ziel; Flugkörper, Raketen oder Bordkanone auf ein fahrendes; Bemerkung *„ordnance GBU 12“*, Zeile 7 Laser) und meldet *„your playtime is up, say intentions“*, wenn sie abläuft. *„playtime 20“* setzt später eine neue. *„Enfield one one, Axeman one one, situation update, enemy four tanks stationary, three zero zero zero meters east of my position, friendlies at my position. Type 2 control, bomb on target. Advise when ready for 9-line.“* Ein FAC(A) nennt stattdessen den Abstand der eigenen Truppen zum Ziel oder *„friendlies none known“*. Ohne Ziel: *„no enemy observed at this time, stand by. I'll call when I have a target.“* |
| **ready to copy** (*go ahead*, *ready for 9 line*, *ready for tasking*, *ready for next*, *next target*, *send it*, *ready for re-attack*) | Der 9-Liner (unten). *request re-attack* auf dasselbe Ziel nach dem BDA: *„re-attack approved, same 9-line, final attack heading …, advise IN“*, ohne neuen 9-Liner. Solange du in der Warteschleife bist: *„stand by, hold as directed.“* |
| **readback** (Zeilen 4 und 6 und die Einschränkungen) | *„readback correct, push when ready, advise IN.“* Bei *danger close* nennen die Bemerkungen das Kürzel des Bodenkommandeurs (*„danger close, ground commander's initials whiskey golf“*); es muss im Readback zurückkommen (das Funkrad ergänzt es), sonst *„negative initials, ...“*. Eine falsche Zeile wird einzeln berichtigt: *„negative line 4, line 4 elevation six six zero feet. Say again your readback.“* |
| **say again 9-line** (*repeat the 9-line*, *say again all*) | Der ganze 9-Liner noch einmal, beim Readback mit der Readback-Aufforderung. |
| **say again line 6** (jede Zeile 1 bis 9) | Die Zeile noch einmal; *„say again remarks“* gibt die Remarks. *„say again in MGRS“*, *„in lat long“* oder *„in keypad“* gibt Zeile 6 in diesem Format. |
| **laser code** | *„laser code one six eight eight.“* |
| **threats** (*air defense*) | Die bekannte Luftabwehr oder *„no threats observed.“* |
| **request mark** (*mark the target*, *smoke*, *request smoke*, *request WP*) | JTAC: *„mark on the way, three zero seconds.“*, danach *„mark is red smoke, advise contact.“* FAC(A): bei laserfähigem Flugzeug (Hornet, F-16, A-10, Harrier, Apache …) oder lasergelenkten Bomben *„laser mark, code one six eight eight, advise spot.“* (auch Zeile 7 ist dann der Laser), sonst oder auf *request smoke* *„rocket away, mark is white phosphorus.“* Wunsch: *request green smoke* (red, green, white, orange, blue; nur JTAC), *request illum* (Leuchtgranate, JTAC), *request sparkle* oder *IR pointer* (sofort: *„sparkle, advise contact sparkle“*). *„contact smoke“* / *„contact sparkle“* ist das Tally. Vor dem Readback: *„negative, readback first.“* |
| **laser on** (*request laser*) / **laser off** (*terminate*) | *„lasing, code one six eight eight.“* / *„laser off.“* Verliert der Lotse das Ziel: *„lost the target, laser off.“* |
| **tally** (*visual*, *target in sight*, *eyes on*, *contact the mark*, *have the target*) | *„roger, advise IN.“* |
| **in from the west** (*in*, *in from the south* …) | Cleared hot, continue oder abort (unten). |
| **IP inbound** (*inbound*, *pushing*) | *„continue, advise IN“* (oder *„advise tally target“*). |
| **in from the south, dry** | *„continue dry“*, ein Übungsanflug ohne Freigabe. Liest du *„cleared hot“* zurück, kommt keine Antwort. |
| **bombs away** (*weapons away*, *rifle*, *guns*, *rockets away*, *pickle*) | Nach *cleared hot*: *„copy“* (mit Laser *„copy, lasing“*). Ohne Freigabe: *„you were not cleared hot.“* |
| **request talk on** (*describe the target*) | Die Zielbeschreibung wie bei *no joy*. |
| **off** (*off north*, *winchester*, *complete*) | Die Wirkungsmeldung (unten). |
| **bda** (*status*, *did I hit*) | Die Wirkungsmeldung oder *„no attack yet.“* |
| **abort** | *„copy abort, standing by.“* |
| **checking out** (*off station*, *departing station*, *signing off*, *bingo*, *RTB*) | *„copy checking out, 3 destroyed in total. Good work.“* |
| **radio check** | *„read you five.“* |
| alles andere | *„say again.“* |

#### Der 9-Liner

Nach *ready to copy* kommt *„standby for 9-line“*, die Zeilen 1 bis 9 und die Remarks. Der Funkrad-Eintrag **Readback** liest die Zeilen 4 und 6 und die Einschränkungen für dich zurück. Per Stimme sagst du sie selbst.

| Zeile | Inhalt |
|---|---|
| 1 bis 3 | IP, Kurs vom IP zum Ziel (mit *offset left* oder *right*, wenn eigene Truppen nah sind), Entfernung IP zum Ziel. Ohne IP: *„IP none, from your position“*, die Zeilen 2 und 3 entfallen. |
| 4 | Zielhöhe in Fuß |
| 5 | Anzahl und Typ, *moving* oder *stationary* |
| 6 | Zielposition |
| 7 | Markierung. JTAC: *laser* und der Code für laserfähige Typen (A-10, F/A-18, F-16, AV-8B, AH-64, F-15E, F-14, Ka-50), sonst *red smoke*. FAC(A): *WP* |
| 8 | Eigene Truppen: Abstand und Richtung vom Ziel oder *„none within five kilometers“* |
| 9 | Egress-Richtung, weg von den eigenen Truppen |
| Remarks | *final attack heading*, *danger close* (eigene Truppen unter 1000 m), *laser to target line* (nur JTAC), *threats* |

Zeile 6 hängt vom Flugzeug ab. A-10, AH-64 und Ka-50 bekommen MGRS (*„MGRS three seven tango, golf golf, one two three four five, six seven eight nine zero“*), alle anderen Breite und Länge in Grad und Dezimalminuten. Kürzer: mit `"JtacKeypad": true` in der `config.jsonc` oder auf *„say again in keypad“* ist Zeile 6 das 1-km-Gitterquadrat und eine Keypad-Zahl (*„grid three seven tango, golf hotel, two six, two one, keypad seven“*; 7 8 9 sind das nördliche Drittel des Quadrats, 1 2 3 das südliche).

Rauch und WP landen nicht auf dem Ziel, sondern 100 m daneben, und der JTAC sagt, wo das Ziel vom Rauch aus liegt: *„mark is red smoke, target from the smoke west one zero zero meters“*. Entfernung: `JtacMarkOffsetM` in der `config.jsonc`, mit `0` liegt der Rauch auf dem Ziel.

#### Kontrollart

| Typ | Wann | Bedeutung |
|---|---|---|
| 1 | FAC(A) mit dir innerhalb 15 km um sich | Cleared hot ohne Tally oder Markierung. |
| 2 | Standard | *„bomb on target.“* Cleared hot braucht Tally auf das Ziel oder die Markierung. |
| 3 | Der Lotse sieht zwei oder mehr Gruppen | Nach dem Readback: *„you are cleared to engage when ready.“* |

#### Angriff und Wirkungsmeldung

Sag *in from the south* (die Seite, von der du anfliegst). Dein Angriffskurs ist das Gegenteil dieser Seite. Er wird mit dem Final Attack Heading verglichen:

- Mehr als 90 Grad daneben: *„abort, abort, abort, final attack heading …“*
- Mehr als 40 Grad daneben: *„continue, fly final attack heading …“*
- Typ 2 oder 3 ohne Tally: *„continue, advise tally target or mark.“*
- Sonst: *„cleared hot.“* (*„danger close, cleared hot.“* bei eigenen Truppen unter 1000 m)

Ist die Zielgruppe zerstört oder nach *off*, kommt die Meldung: *„good hits, one tank destroyed, three remaining. Advise ready for re-attack.“* oder *„good hits, … destroyed. Advise ready for the next 9-line.“* Ohne Abschuss: *„no damage observed, target still active. Advise ready for re-attack.“* Trifft eine Waffe nach der Meldung, kommt eine berichtigte Meldung. Nach der Meldung gilt *in* auf dasselbe Ziel als *request re-attack*. Eine Gruppe aus gemischten Fahrzeugen heißt *„SA-6 site“* oder *„mixed group“* plus Fahrzeugzahl und bleibt nach Abschüssen so. Ist das Ziel erledigt und eine neue Feindgruppe in Sicht, gibt der Controller die Lagemeldung von selbst. Sag für das nächste Ziel wieder *ready to copy*.

**Check fire:** triffst oder zerstörst du mit deinen Waffen während eines Angriffs eine Einheit der eigenen Seite, hörst du *„check fire, check fire, check fire, abort, abort, abort“* und die Freigabe ist zurückgenommen. Ist die Zielgruppe 10 s lang verschwunden, sagt der Lotse *„target no longer observed, stand by for an update.“*

#### Mehrere Spieler und Übergabe

- **Warteschleife:** es greift immer nur ein Spieler an. Ein zweiter Spieler beim Check-in hört *„hold at IP Hammer, angels 10, I'll call you when I'm ready for you.“* (*„present position“*, wenn es keinen IP gibt). Jeder weitere Spieler wird 1000 ft höher gestaffelt. Ist der Angriff beendet, bekommt der nächste Spieler die Lage ohne neuen Ruf.
- **Übergabe:** fällt der FAC(A) aus, übernimmt ein JTAC deiner Seite: *„I have control.“* und eine neue Lage. Ist kein Lotse mehr da, endet der Kontakt mit einer Textmeldung.

#### Beispiel

```
Du:     Axeman one one, Enfield 1-1, checking in.
JTAC:   Enfield one one, Axeman one one, situation update, enemy four tanks stationary, three zero zero zero
        meters east of my position, friendlies at my position. Type 2 control, bomb on target.
        Advise when ready for 9-line.
Du:     Axeman one one, Enfield 1-1, ready to copy.
JTAC:   Enfield one one, Axeman one one, standby for 9-line. Line 1, IP Hammer. Line 2, heading zero nine zero.
        Line 3, 6 miles. Line 4, elevation six six zero feet. Line 5, four tanks, stationary. Line 6, north four two
        degrees zero seven decimal four zero minutes, east zero four two degrees three four decimal zero seven
        minutes. Line 7, laser one six eight eight. Line 8, friendlies none within five kilometers. Line 9,
        egress east. Remarks, final attack heading zero nine zero. Read back lines 4, 6 and restrictions.
Du:     Axeman one one, Enfield 1-1, readback, line 4 six six zero, line 6 north four two degrees zero seven
        decimal four zero minutes, east zero four two degrees three four decimal zero seven minutes,
        restrictions final attack heading zero nine zero.
JTAC:   Enfield one one, Axeman one one, readback correct, advise when ready for mark or IN.
Du:     Axeman one one, Enfield 1-1, request mark.
JTAC:   Enfield one one, Axeman one one, mark on the way, three zero seconds.
JTAC:   Enfield one one, Axeman one one, mark is red smoke, target from the smoke west one zero zero meters, advise contact.
Du:     Axeman one one, Enfield 1-1, tally target.
JTAC:   Enfield one one, Axeman one one, roger, advise IN.
Du:     Axeman one one, Enfield 1-1, in from the west.
JTAC:   Enfield one one, Axeman one one, cleared hot.
JTAC:   Enfield one one, Axeman one one, good hits, two tanks destroyed, two remaining. Advise ready for re-attack.
Du:     Axeman one one, Enfield 1-1, checking out.
JTAC:   Enfield one one, Axeman one one, copy checking out, 2 destroyed in total. Good work.
```

### KI-Flüge im Funk

Eigene KI-Flüge innerhalb 60 NM um einen Spieler ihrer Seite funken im Gefecht. Das sind die Flüge der Mission, nicht Platzverkehr und nicht deine eigenen KI-Rottenflieger. Sie sprechen im taktischen Netz, also auf der AWACS-Frequenz (aus Mission oder Config). Sprüche innerhalb der eigenen Rotte (defending, spike, naked, hit, joker, ops check) gehen nur auf der Rottenfrequenz aus dem Missionseditor raus, und nur, wenn sie sich von der AWACS-Frequenz unterscheidet. Ist AWACS oder GCI der Mission aktiv, quittiert es.

| Ereignis | KI-Spruch |
|---|---|
| Jägerflug hat eingependelt (erstmals 60 s auf ±500 ft über 10.000 ft; nur mit AWACS/GCI) | *„Overlord, Ford one, on station, bullseye 040, 35, angels 25.“* → AWACS: *„Ford one, Overlord, picture clean.“* (oder *„picture, single group BRAA …“*); vorher sagt der Lead auf der Rottenfrequenz *„Ford, fence in.“* (heimwärts *„fence out.“*) |
| Feindgruppe hot unter 40 NM (das AWACS weist zu: jede Gruppe an den passendsten freien Flug auf Station, eine große an zwei, kein Hin und Her) | AWACS: *„Ford one, Overlord, commit north group, bullseye 040, 65, 23 thousand, hostile, two contacts, Flanker.“* → *„Ford one, committing.“* → *„Ford one, targeted north group.“* (den Ort nannte schon das commit); mit zwei oder mehr Kontakten in der Gruppe danach *„Ford one, sorted.“* (jedes Element hat ein eigenes Ziel). Ist eine weitere freie Gruppe hot unter 40 NM, nimmt das zweite Element sie: *„Ford one one, targeted north group.“* / *„Ford one two, targeted south group.“* (im Vierer *„Ford one three“*). Andere Flüge nahe einer vergebenen Gruppe: *„Dodge one, Overlord, maintain CAP.“* → *„Dodge one.“*; ein Flug, der eine vergebene Gruppe will: *„skip it, north group Ford one targeted.“* → *„Dodge one.“*; Gruppe weg: *„Ford one, Overlord, reset.“* (oder *„picture clean, reset.“*) → *„Ford one, resetting.“*, später zurück auf Station *„recommit …“*. Die Gruppennamen sind die AWACS-Namen deiner Seite (wie im Picture); ohne Namen *„commit group, …“* und *„Ford one, targeted.“*. Ohne AWACS committet der Flug selbst: *„Ford one, committing.“* → *„Ford one, targeted group bullseye …“*. Committing/targeted entfallen, wenn sie vorher schießen; bingo, winchester und RTB geben die Zuweisung frei. |
| Luft-Luft-Start | *„Viper one one, fox three, north group.“* (fox one / fox two / fox three; der AWACS-Gruppenname; bei nur einer Gruppe nur *„fox three.“*; ohne Namen aus dem Picture die Richtung, *„fox three, north.“*). Vor dem ersten Schuss auf eine Gruppe, die der Flug nicht schon mit targeted übernommen hat: *„Viper one, engaged north group.“* als eigener Spruch (je Gruppe einmal in 3 min) · *„maddog.“* (aktiver Flugkörper ohne Ziel) |
| Luft-Boden-Start | *„magnum“* (Anti-Radar), *„bruiser“* (Anti-Schiff), *„rifle“* (andere Flugkörper), *„bombs away“* · *„guns.“* · *„shack.“* (Bombentreffer auf Bodenziel) |
| Flugkörper wird aktiv / ausmanövriert / Zeit um | *„pitbull.“* · *„trashed.“* · *„timeout.“* (erwartete Flugzeit ohne Treffer um, grob 5 s + 3 s je NM Entfernung beim Schuss; danach kein „trashed“ für diese Rakete) · Lead dreht binnen 2 min nach dem Schuss mehr als 120° vom Ziel weg: *„Ford one, pump south.“* (Sprit über joker und Fox 3 übrig: er kommt wieder) bzw. *„Ford one, out south.“* |
| Feindradar schaltet sie auf (Radarwarner, Rottenfrequenz) | Luft: *„Viper one two, spike two six four, Flanker.“* (missweisende Peilung, Typ wenn bekannt) · Boden: *„Viper one two, mud spike, SA-6, east.“* · Lock weg: *„naked.“* (ist der Lock weg, bevor der Spruch gesagt ist, kommt keiner von beiden) |
| Auf sie geschossen | *„Viper one two, SAM west, defending.“* / *„launch north, defending.“* |
| Abschuss | *„Viper one one, splash two, Flanker.“* → AWACS: *„Overlord copies, splash, picture clean.“* |
| Treffer | *„I'm hit.“* · schwer getroffen, auf Guard: *„Mayday, mayday, mayday, Viper one two, hit, RTB, bullseye 084, 12.“* |
| Abgeschossen / Ausstieg | *„one two is down, good chute, bullseye …“* oder *„no chute“* · *„ejecting, ejecting.“* · Notsender auf Guard · 90 s später auf Guard: *„Mayday …, on the ground, bullseye …, uninjured.“* → AWACS: *„copy, SAR notified, monitor guard.“* (passiert auch, wenn **du** aussteigst) |
| Sprit / Waffen | *„joker.“* (unter 35 %) · *„bingo.“* eines Elements auf der Rottenfrequenz, dann der Lead für den ganzen Flug *„Ford one, bingo, RTB.“* (unter 22 %) → AWACS: *„Ford one, Overlord, copy bingo.“* · *„winchester.“* |
| Alle 15 min in der Luft (Rottenfrequenz; nicht direkt nach eigenem Schuss) | *„Ford, ops check, one, six point two, four and two.“* – *„two, five point nine, four and two.“* (Sprit in Tausend lb, dann Fox-3 und Fox-2) |
| Du fragst: *„Ford one, say status“* (oder *„Ford one two, say status“* für ein Element; im Funk an AWACS/taktisch) | taktische Frequenz: *„Ford one, engaged north group, six point two, four and two.“* (engaged / targeted / on station, niedrigster Sprit des Flugs, Fox-3 und Fox-2 zusammen) |
| Du fragst: *„Ford one, Dagger one, say position“* | *„Ford one, bullseye 260, 25, angels 25.“* |
| Lead an Lead: *„Ford one, Dagger one, targeted south group.“* | *„Ford one.“* – die south group gehört dir, Ford gibt sie ab (*„skip it“*) und nimmt eine andere; hat Ford schon eine andere Gruppe: *„Ford one, targeted north group.“* |
| Heimweg (nach „on station“: 60 s lang über 40 NM von der Station, Kurs auf den nächsten eigenen Platz und ihm 20 NM näher; nicht nach Bingo oder einem Schuss in den letzten 5 min) | *„Overlord, Ford one, RTB, checking out.“* → AWACS: *„Ford one, Overlord, check out approved.“* Danach landet der Flug als Anflug unter DCS Theatre Control am nächsten eigenen Platz (Approach, Tower; auch nach Bingo). |
| Steigflug durch 10.000 ft (mit AWACS) | *„Overlord, Ford one, checking in as fragged, flight of two, angels 20, playtime 55.“* (playtime: Minuten bis Bingo) → AWACS: *„Ford one, Overlord, radar contact.“* |
| Merge | *„merged.“* (innerhalb 3 NM und weniger als 5000 ft Höhenunterschied) |

**Einstellungen** (`config.jsonc` oder „KI-Flüge im Gefecht“ im Einstellungsfenster):

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `"AiFlightComms"` | `"voll"` | `"voll"` = alle Sprüche; `"taktisch"` = nur fox, engaged, timeout, out, splash, trashed, bingo, defending, merged, down und Guard-Sprüche; `"aus"` = aus |
| `"AiFlightRadiusNm"` | `60` | Nur KI-Flüge in diesem Abstand zu einem Spieler ihrer Seite funken |
| `"AiOwnWingmen"` | `false` | Auch deine eigenen KI-Rottenflieger funken (DCS vertont sie schon) |
| `"AiFollowAwacs"` | `true` | Eigene KI-Jäger fliegen die Gruppe wirklich an, auf die das AWACS sie ansetzt (AttackGroup im Missionsskript); *skip it* / *reset* nimmt sie wieder weg. Außerdem weicht das AWACS einer Gruppe, die auf es zufliegt, 40 NM aus (10 min). Ein beschossener Jäger greift sofort die Gruppe des Schützen an. `false`: die KI fliegt ihre Mission; das AWACS setzt KI-Flüge nicht an, ein Flug meldet selbst „Overlord, Ford one, committing.“, wenn eine Gruppe unter 40 NM hot ist |

Damit die Frequenz brauchbar bleibt, gehen je Frequenz höchstens 10 niedrig priorisierte und 16 normale Sprüche pro Minute raus. Überzählige niedrig priorisierte fallen weg.

### Deine KI-Rottenflieger befehlen

Deine KI-Rottenflieger nehmen Befehle per Sprache an, wie im DCS-Funkmenü (Wingman / Flight). Fang mit der Nummer des Rottenfliegers oder „Flight“ an, wahlweise mit dem Rufzeichen deines Flugs davor: *„Two, go trail.“* · *„Enfield one three, rejoin.“* · *„Flight, engage bandits.“* DCS Theatre Control wählt dann genau diesen Punkt im DCS-Funkmenü für dich. Es drückt keine Tasten, deshalb geht das auch mit Easy Communication aus, in jedem Flugzeug und in jeder DCS-Sprache. Den Befehl und die Antwort des Rottenfliegers spricht DCS selbst, wie beim Menü.

**Welche Frequenz:** Sag den Befehl auf der eigenen Frequenz deines Flights (die Frequenz deiner Gruppe im Missionseditor, auf der du deine Rottenflieger hörst) oder auf irgendeiner Frequenz, auf der ein DCS-Theatre-Control-Lotse sitzt. Auf der Flight-Frequenz reagiert DCS Theatre Control nur auf Wingman-Befehle; alles andere dort ist Rottenfunk, kein Lotse antwortet. Die Flight-Frequenz muss AM sein.

**Voraussetzung: eine Zeile in `autoexec.lua`.** Das Funkmenü liegt in der Skriptumgebung der Simulation, nicht in der des DCS-Theatre-Control-Hooks. Setup fügt deshalb bei der Admin-Abfrage auch eine Zeile ans Ende von `<DCS-Ordner>\Scripts\autoexec.lua` an, die nur `Scripts\DcsTheatreControl\DcsTheatreControlWing.lua` aus Saved Games lädt. DCS liest diese Datei nur beim Start: nach der Installation DCS einmal neu starten. Kommt der Befehl nicht an, sagt DCS Theatre Control *„Wingman: Befehl nicht angekommen …“*; dann **Startmenü → DCS Theatre Control → Nach DCS-Update reparieren** und DCS neu starten. Deinstallieren entfernt die Zeile wieder.

**Andere Spieler (neu, in DCS noch nicht getestet):** jeder Spieler, für den dieser PC keine Tasten drücken kann (andere Multiplayer-Spieler, alle Spieler auf einem dedizierten Server), bekommt dieselben gesprochenen Befehle nativ: DCS Theatre Control lässt den Server den Befehl vom Flugzeug des Spielers an die Rottenflieger seiner Gruppe senden („Flight“ erreicht alle), ohne Menü und ohne `autoexec.lua`-Zeile bei ihm. Dasselbe gilt für „abort refuel“ und „complete“ an den Tanker, die den DCS-Tanker freigeben. Die DCS-Bodencrew (Aufmunitionieren, Bodenstrom, Reparatur) ist nicht dabei: diese Einträge gehen an die Bodencrew des Platzes, und DCS Theatre Control weiß nicht, wie man sie vom Server aus anspricht.

| Sag | Befehl im DCS-Menü |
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

- **Nur was das Menü deines Flugzeugs anbietet.** In der F-16C zum Beispiel gibt es Formationen nur im Flight-Menü. Steht ein Befehl nicht im Menü, sagt dir ein Text im Spiel das.
- **Zweierrotte:** Manche Module (F-16C, F/A-18C) listen „Wingman 2“ nicht, wenn ihr zu zweit fliegt. „Two, …“ geht dann über Flight, das nur ihn erreicht. Aus demselben Grund erreichst du dort den letzten Rottenflieger eines größeren Flugs nur über Flight.
- **Nur für den Spieler am PC mit DCS Theatre Control** (Einzelspieler oder der Host im Mehrspieler). Deine Rottenflieger müssen auf der Frequenz deines Funkgeräts sein, wie beim Menü.
- **Ein anderes Rufzeichen davor** ist kein Befehl: *„Texaco one two, Enfield one one, request rejoin“* geht an den Tanker.

### CSAR (Hubschrauber)

Steigt ein Pilot deiner Seite über Land aus, kann ein Hubschrauber-Spieler ihn holen (KI-Piloten zählen bis etwa 120 NM um einen Spieler). Gespawnt wird nichts: Den Überlebenden gibt es nur in DCS Theatre Control und im Funk.

- **Überlebender:** dort, wo der Fallschirm gelandet ist (DCS-Ereignis), sonst am Ausstiegspunkt. Aus dem Wasser gibt es keine Rettung.
- **Ruf an die Hubschrauber:** Sobald ein Hubschrauber-Spieler dieser Seite in der Mission ist, ruft das AWACS auf Guard: „Any helicopter, Overlord, downed pilot Enfield one two, bullseye two seven zero, 25 miles.“
- **Übernehmen:** „Overlord, Pedro 1-1, will pick up“ (oder „request CSAR“, „en route to the survivor“, oder Rad/F10 **Notfall → CSAR übernehmen**). Du bekommst den nächsten Überlebenden deiner Seite innerhalb 100 NM: „Pedro one one, Overlord, copy, downed pilot Enfield one two, bearing two seven zero, 12 miles. Contact him on guard.“ Ohne AWACS antwortet der Überlebende selbst.
- **Auf Guard:** Ab 3 NM hört er dich: „Pedro one one, Enfield one two, I hear you, you are north of me.“ Ein Signal forderst du mit seinem Rufzeichen an, „Enfield 1-2, Pedro, pop smoke“, oder mit **Notfall → CSAR Rauch/Leuchtkugel**. Tagsüber kommt orangefarbener Rauch, nachts eine rote Leuchtkugel, wenn du höchstens 5 NM entfernt bist, und höchstens einmal pro Minute.
- **Aufnehmen:** höchstens 50 m neben ihm landen und 30 s am Boden bleiben. Die Besatzung meldet auf dem Bordfunk „Survivor in sight, he's coming to us.“, dann „Survivor on board, door closed. Clear to lift.“ Landest du 50–300 m entfernt, sagt sie dir, wo er ist.
- **Gerettet:** mindestens 3 NM vom Aufnahmepunkt wieder landen (Platz, FARP, Schiff) und 10 s stehen: „Survivor delivered.“ Im Debriefing steht `CSAR: Enfield one two gerettet, 25 min nach dem Ausstieg`, das Logbuch zählt es.
- Geht dein Hubschrauber verloren oder verlässt du den Slot, wartet der Überlebende auf den nächsten Hubschrauber. Wer an Bord ist, geht mit dem Hubschrauber verloren. Ein toter Pilot oder ein Spieler, der neu einsteigt, ist kein Überlebender mehr.

### Auftragsstation (OCS)

Eine Mission kann Aufträge für Spieler enthalten: Luftnahunterstützung in einem Tal, eine SAM-Stellung zum Niederhalten, eine CAP-Station. Der **Operation Command Service** (OCS) vergibt sie per Funk, führt dich ins Gebiet und nimmt deine Statusmeldungen an. Wie die anderen Stationen gibt es ihn nur, wenn die Mission Auftragszonen hat (siehe [Auftragszonen](#auftragszonen-für-die-auftragsstation-ocs) für Missionsbauer). Er spawnt nichts und prüft nicht selbst, ob ein Auftrag erledigt ist: das meldest du.

- **Rufzeichen und Frequenz:** „Bossman“ auf 258.5 MHz. Änderbar in der config.jsonc mit `"OcsName"` und `"Frequencies"` → `"OCS"`. Beide Seiten nutzen dieselbe Station, jede Seite hört nur ihre eigenen Aufträge.
- **Rufen:** über SRS 258.5 rasten, oder „Bossman“ bzw. „request tasking“ im Spruch sagen, oder die Funkrad-Seite **Tasking** nehmen. Die Seite gibt es nur, wenn die Mission Auftragszonen für deine Seite hat. Dieselben Einträge stehen im F10-Menü unter **AWACS / Tanker / Center → Tasking** (F10 erlaubt nur 9 Gruppen je Ebene).
- **Welchen Auftrag du bekommst:** den Typ, den du nennst (*„Bossman, Hawg 1-1, request CAS tasking“*), sonst den nächsten offenen Auftrag, der zu deinem Flugzeug passt. Reine Jäger (F-15C, Su-27, Su-33, J-11A, MiG-29, MiG-15, F-86, MiG-19) bekommen CAP, Hubschrauber CAS, Strike, Recon oder CSAR, alle anderen alles außer CSAR. Unter den offenen Aufträgen kommt der mit den wenigsten Piloten zuerst.
- **Briefing:** Auftragsname, das Kurzbriefing der Mission, die Ziele, Richtung und Entfernung zum Gebiet, was die Mission in der Zone hat (feindliche Bodeneinheiten und Statics bei CAS, Strike und SEAD, bekannte feindliche SAM-Stellungen bei SEAD, Überlebende bei CSAR) und wer dich dort führt: bei CAS ein JTAC oder FAC(A) deiner Seite bis 10 NM um die Zone, bei CAP dein AWACS oder GCI.

> *„Hawg one one, Bossman, tasking CAS Alpha. Support troops in contact near Gori. Objective one: Destroy the armour. Objective two: Return safely. Task area bears three five four, 40 miles. Three enemy ground targets reported in the area. Contact Axeman one one, one three three decimal five, for terminal control. Report on station.“*

| Du sagst (erkannte Wörter) | OCS antwortet |
|---|---|
| **checking in, request tasking** (*request tasking*, *ready for tasking*, *request CAS / SEAD / CAP / strike / recon / CSAR*) | Das Briefing oben. Hast du schon einen Auftrag, das Briefing noch einmal. Ohne passenden Auftrag: *„no tasking for you at this time.“* mit den offenen Aufträgen. |
| **say available tasks** | *„tasks available: CAS Alpha, CAP North.“* (nur die aktiven Aufträge deiner Seite) |
| **request vector to task area** | *„CAS Alpha. Task area bears three five four, 40 miles.“* |
| **on station** (*established*, *in the area*, *on task*) | *„copy on station CAS Alpha. Three enemy ground targets reported in the area. Report task complete.“* Mehr als 5 NM außerhalb der Zone: *„negative, task area bears …“* |
| **task complete** (*mission complete*, *target destroyed*) | *„copy task CAS Alpha complete. Three targets destroyed. Good work. Report ready for further tasking or RTB.“* Der Auftrag ist danach für deine Seite bis zum Missionsneustart geschlossen, die anderen Piloten darauf erfahren es, und die Mission bekommt ihr `doneflag`. |
| **unable** (*abort*, *cancel*) / **winchester** (*bingo*, *RTB*) | *„copy, task CAS Alpha cancelled. Report ready for further tasking.“* / *„copy winchester, task CAS Alpha remains open. RTB.“* |
| **request new tasking** (*new task*, *next task*) | Den nächsten Auftrag, nicht den, den du hast. |
| **checking out** | *„copy checking out. Good day.“* Ein Auftrag, den du noch hattest, bleibt für andere offen. |

Der OCS ruft dich auch von selbst, höchstens ein Spruch auf einmal: *„entering task area CAS Alpha, report on station“*, *„no further enemy ground targets reported in task area CAS Alpha. Report task complete.“* (CAS und Strike), *„task CAS Alpha cancelled“*, wenn die Mission den Auftrag abschaltet, *„task CAS Alpha is complete, Hawg one two reported it“* und, wenn du keinen Auftrag hast, *„new tasking available, STRIKE Delta“*. Diese Sprüche gehen an den Flight Lead. Nach Landung und Stillstand außerhalb des Auftragsgebiets endet dein Check-in. Das Debriefing listet jeden Schritt (erhalten, on station, erledigt mit Zeit und zerstörten Zielen, abgebrochen). Das Modul **Aufträge (OCS)** lässt sich in Setup oder Einstellungsfenster abschalten.

### Bodenpersonal und Crew Chief

Das Bodenpersonal ist **standardmäßig aus**. Einschalten im F10-Menü **DCS Theatre Control → Einstellungen → Bodenpersonal an/aus** (*Anzeigen* zeigt den aktuellen Stand). Als Standard für alle Missionen `crew = true` in `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua` setzen. Eine einzelne Mission kann das per Trigger *Mission Start* mit Aktion *DO SCRIPT* und dem Code `DCSTC_OPTIONS = { crew = true }` überschreiben. Das Bodenpersonal besteht nur aus Soldaten und Fahrzeugen; DCS Theatre Control spawnt weiterhin keine Flugzeuge.

Was passiert:

- **Geparkt:** stehst du 10 s still auf einem Parkplatz, erscheinen vorne links ein Crew Chief und vorne rechts ein Brandposten. Der Crew Chief spricht über SRS auf der **Bordsprechanlage** deines Flugzeugs. Ohne SRS siehst du nur den Text.
- **Nach der Landung:** ein Tank- und ein Munitionswagen kommen von einem freien Platz in der Nähe und bleiben 4 Minuten. Sie sind nur Kulisse. Tanken und Aufmunitionieren laufen weiter über die DCS-Bodencrew (`\` → F8), ein Texthinweis erinnert daran.
- **Losrollen:** sobald du anrollst, geht jeder Soldat seitlich aus deinem Weg. Die Wagen bleiben stehen, alles verschwindet, wenn du weg bist. Nach ihren 4 Minuten fahren die Wagen seitlich vom Flugzeug weg.
- **Absturz oder schwer beschädigte Landung:** ein Feuerwehrwagen kommt und fährt nach 5 Minuten wieder.

| Wann | Crew Chief (Bordsprechanlage) |
|---|---|
| Geparkt vor dem Flug | *„Crew chief on the headset, ready when you are.“* |
| Geparkt nach der Landung | *„Welcome back! Chocks in, clear to shut down.“* |
| Wagen kommen | *„Fuel and ammo trucks standing by.“* |
| Ground gibt Anlassen frei | *„Clear on the left, clear on the right, fire guard posted. Cleared to start engines.“* |
| Losrollen | *„Chocks removed, pins pulled. You're clear of the area, have a good flight!“* |

Die Stimme des Crew Chiefs steht in `config.jsonc` → `"Voices"` → `"Crew"` (Standard `"en_US-ryan-medium"`).

### Kurzübersicht: Sprüche

| Station | Sagen | Ergebnis |
|---|---|---|
| AWACS | checking in · picture · bogey dope · declare [bullseye 030 45] · spiked 270 · request sort · committing north group · splash one · request nearest tanker · bingo, vectors to Kutaisi · mayday · checking out · Ford one, say status (KI-Flug) | Check-in mit Picture · Picture · nächste Gruppe BRAA · Identifizierung · Quelle des Spikes · Ziele je Element · Bestätigung · copy · Tankerposition und TACAN · Peilung und Entfernung zum Platz · nächster Platz und Übergabe · keine Rufe mehr von sich aus · der KI-Flug meldet seinen Status |
| Tanker | request rejoin · visual · observation · pre-contact · disconnect · right wing · refuel complete · abort | Treffpunkt · cleared to join / Nummer · cleared pre-contact · cleared contact · zum rechten Flügel · report complete or request more · total offload, cleared to depart |
| Range | checking in · in hot · in dry · off safe · winchester · checking out | Range-Briefing · cleared hot · cleared dry · Anflugergebnis · switches safe · Zusammenfassung und Abflug |
| JTAC / FAC(A) | checking in · ready to copy · readback · request mark · laser on · tally target · in from the west · off north · checking out | Lage · 9-Liner · Readback-Prüfung · Markierung · Laser · advise IN · cleared hot / continue / abort · Wirkungsmeldung · copy checking out |
| OCS | checking in, request tasking · say available tasks · request vector to task area · on station · task complete · unable · winchester · request new tasking · checking out | Briefing mit Zielen, Gebiet und Übergabe · offene Aufträge · Richtung und Entfernung · Ziele im Gebiet · Wirkungszahl, Auftrag geschlossen · Auftrag abgebrochen · Auftrag bleibt offen, RTB · nächster Auftrag · copy checking out |

Die Einstellungen dieser Stationen (`AwacsBullseye`, `AwacsNewGroupNm`, `TankerVectors`, `CommsKey`, Stimmen) stehen in der [config.jsonc-Referenz](#configjsonc-referenz) · [Lagebild im Browser](#lagebild-im-browser).

## Multiplayer, Dedicated Server, eigene Frequenzen und andere Karten

### So funktioniert Multiplayer

DCS Theatre Control läuft auf **einem** PC je Sitzung: dem PC dessen, der die Mission hostet. Dort laufen alle Lotsen: Ground, Tower, Approach, ATIS, AWACS, Tanker, Range und Träger. Alle Spieler der Mission, Mensch oder KI, sind Verkehr für diese Lotsen.

Wer Host und wer Mitspieler ist, entscheidet sich beim Missionsstart automatisch:

| Du bist … | DCS Theatre Control läuft als | Was es tut |
|---|---|---|
| Einzelspieler | Host | Alles, für dich |
| Host einer Multiplayer-Mission aus dem Spiel | Host | Alles, für dich und alle anderen |
| Mitspieler auf fremdem Server, mit installiertem DCS Theatre Control | Client | Nur Funkrad. Deine Anfragen gehen an den Host. |
| Betreiber eines Dedicated Servers (`DCS_server.exe`) | Host, im Hintergrund | Alles, für alle Spieler. Am Server-PC sitzt niemand. |

Dafür musst du nichts einstellen. DCS Theatre Control startet mit jeder Mission und wählt seine Rolle.

### Host-Modus: jeder Spieler hat seine eigene Lotsenfolge

Als Host behandelt DCS Theatre Control jeden menschlichen Spieler der Mission getrennt:

- **Jeder hat seine eigene Folge.** Einer rollt, ein anderer ist unter Radarführung, ein dritter im Overhead. Jeder spricht mit den Lotsen des Platzes, dessen Frequenz er in SRS gerastet hat. Ohne gerastete Platzfrequenz mit dem nächsten Platz.
- **Spieler sind füreinander Verkehr.** Verkehrshinweise, Rollkonflikte („give way to the FA-18C on your right“), Landereihenfolge und Abstände in der Platzrunde berücksichtigen andere Spieler und die KI der Mission.
- **Rotten bilden sich automatisch.** Spieler derselben DCS-Gruppe innerhalb 1 NM zueinander fliegen als eine Rotte mit der Folge des Leads. Lead ist der Spieler mit dem niedrigsten Rufzeichen. Ground, Tower und Approach behandeln die Rotte dann als Einheit. Ein Rottenflieger, der sich mehr als 3 NM entfernt, bekommt wieder seine eigene Folge.
- **Rufzeichen kommen aus dem DCS-Slot jedes Spielers** (aus `Enfield11` wird „Enfield 1-1“). „MyCallsign“ in den Einstellungen ändert nur das Rufzeichen des Hosts. Sitzen mehrere Spieler in Slots ohne westliches Rufzeichen, bekommt der erste „Callsign“ aus config.jsonc und die anderen werden mit ihrem Spielernamen gerufen.
- Mit „CallsignFromUnit“ wird jeder Spieler mit dem Unitnamen seines Slots gerufen, wenn der wie ein Rufzeichen aussieht (`VICTORY 9-1` wird „Victory 9-1“).
- Mit „CallsignFromPlayer“ wird jeder Spieler, dessen DCS-Spielername vor einem „|“ ein Rufzeichen trägt (`GUARDIAN 1-1 | Christian`), so gerufen, unabhängig vom Slot. Das geht auch auf einem Dedicated Server.
- **Textmeldungen gehen an die eigene Gruppe jedes Spielers**, du siehst also nur Lotsentext für deine Gruppe (und nur, wenn du auf die Frequenz gerastet bist). Die Stimme geht über SRS auf der Lotsenfrequenz, du hörst also genau, was du auf dieser Frequenz in echt hören würdest, auch die Sprüche an andere Spieler.
- **Lotsen arbeiten nur für ihre Seite.** Ein Platz der Gegenseite hat für dich keinen Lotsen.

Zwei Voraussetzungen:

1. **Alle nutzen den SRS-Server des Hosts.** DCS Theatre Control startet den SRS-Server auf dem Host-PC selbst und hört lokal mit. Jeder Spieler verbindet seinen SRS-Client mit diesem Server über die IP des Hosts und den SRS-Port (Standard 5002).
2. **Nur das DCS Theatre Control des Hosts steuert.** Einstellungen in config.jsonc, die das Lotsenverhalten ändern, etwa Frequenzen, Stimmen und AWACS-Optionen, und die eigenen Platzfrequenzen in `frequencies.jsonc` gelten vom Host-PC.

Auch im Multiplayer spawnt DCS Theatre Control keine Flugzeuge. Es übernimmt nur den Funk für Einheiten der Mission, auch für AWACS, Tanker und KI-Flüge, die die Mission später spawnt.

### Client-Modus: Mitspieler mit eigenem DCS Theatre Control

Trittst du einer fremden Multiplayer-Mission bei und hast DCS Theatre Control installiert, erkennt es das beim Missionsstart und wechselt in den Client-Modus. Ein kleines Fenster zeigt:

```
DCS Theatre Control Mitspieler: Funkrad mit Taste ' (Apostroph, rechts neben Ö/;) (DCS vorn). Anfragen gehen per DCS an den Host.
Sprechen: einfach über SRS auf der Lotsen-Frequenz. Fenster offen lassen.
```

Im Client-Modus:

- **Das Funkrad geht.** Öffnen mit deiner Rad-Taste (Standard `'`, der Apostroph; DCS muss das aktive Fenster sein). Wählen mit `1`–`9`, zurück mit `Rücktaste`, schließen mit `Esc`. Jede Anfrage geht als DCS-Chatnachricht mit `ATC>` an das DCS Theatre Control des Hosts. Der Host fängt sie ab, niemand sieht sie im Chat. Der Host antwortet, als hättest du selbst gefunkt, über SRS und als Text an deine Gruppe.
- **Sprechen geht wie gewohnt.** SRS-Sprechtaste auf der Lotsenfrequenz drücken und sprechen.
- **Was Mitspieler nicht bekommen.** Dein lokales DCS Theatre Control startet kein SRS, macht keine Spracherkennung und betreibt keine Lotsen. Der ENTER-Vorschlag in der Radmitte geht nur beim Host, weil der Mitspieler keinen Flugzustand hat. Das Mitspieler-Rad zeigt keine Frequenzen, weil nur der Host sie kennt (Karte und `frequencies.jsonc`). Auch den Rad-Text im Spiel (VR) bekommt der Mitspieler nicht; den schreibt das DCS Theatre Control des Hosts nur für sein eigenes Flugzeug.
- **Der Host muss DCS Theatre Control laufen haben.** Sonst fängt niemand deine `ATC>`-Anfragen ab und nichts antwortet.
- **Versionen.** Nimmst du einen Slot, schreibt dir der Server eine Chatzeile: „This server runs DCS Theatre Control 1.0.1. ...“. Hat dein DCS Theatre Control eine andere Version, bekommst du eine zweite Zeile, ob deine älter ist (updaten) oder neuer (manche Funkrad-Einträge kommen beim Server nicht an). Deine Version landet auch in der `atc-log.txt` des Servers („[ATC] Mitspieler Hawk: DCS Theatre Control 1.0.0 (Server 1.0.1, älter)“). Die Prüfung braucht auf beiden Seiten 0.23.21 oder neuer. Unterschiedliche Versionen gehen trotzdem: Lotsen, Stimmen und Logik sind die des Servers.

### Spieler ohne DCS Theatre Control

Spieler müssen DCS Theatre Control gar nicht installieren. Läuft es beim Host (oder auf dem Dedicated Server), kann jeder Spieler der Mission es so nutzen:

- **Sprechen über SRS.** Mit dem SRS-Server des Hosts verbinden, Lotsenfrequenz rasten und auf Englisch sprechen. Beispiel:
  > "Kutaisi Ground, Enfield 1-2, request startup"
- **F10-Menü.** `F10 -> DCS Theatre Control` hat dieselben Anfragen wie das Funkrad (Ground, Tower, Approach, AWACS / Tanker / Center, Allgemein, Notfall …). Jeder Spieler bekommt sein eigenes `DCS Theatre Control`-Menü. Teilen sich mehrere Spieler eine Gruppe, hat das `DCS Theatre Control`-Menü je Spieler ein Untermenü mit seinem Rufzeichen.
- **Lotsentext** erscheint im Spiel für deine Gruppe, die Stimme kommt über SRS.

Funkrad und ENTER-Vorschlag bekommen sie nicht. Ihre F10-Anfragen spricht trotzdem die Pilotenstimme, wie bei allen anderen.

Läuft DCS Theatre Control beim Host nicht, antwortet das F10-Menü:

> DCS Theatre Control läuft nicht – Startmenü -> DCS Theatre Control starten, dann erneut senden.

### Dedicated Server einrichten

DCS Theatre Control kann auf dem PC eines DCS Dedicated Servers (`DCS_server.exe`) laufen, ohne dass dort ein Spieler sitzt.

**Vor der Installation**

1. DCS Dedicated Server installieren und **einmal** starten, damit er seinen Saved-Games-Ordner anlegt: `Saved Games\DCS.server`, `DCS.dcs_serverrelease`, `DCS.release_server`, `DCS.openbeta_server` oder der Name nach `-w <Name>`.
2. SRS auf **demselben PC** installieren. DCS Theatre Control startet den SRS-Server, wenn er nicht schon läuft. Ein Kommandozeilen-SRS-Server, der schon auf seinem Port lauscht, zählt als laufend.
3. DCS Theatre Control **unter demselben Windows-Benutzer installieren, der `DCS_server.exe` ausführt**. DCS Theatre Control und der Server tauschen Daten über Temp-Ordner, Einstellungen und Registry dieses Benutzers aus. Unter verschiedenen Benutzern sehen sie sich nicht.

**Setup**

4. `DCS-Theatre-Control-Setup.exe` starten. Auf der Aufgabenseite **„Dedicated Server“** ankreuzen:
   - Auf einem PC **nur** mit Dedicated Server (kein `Saved Games\DCS`) ist das Kästchen schon angekreuzt, und Setup installiert nur für den Server.
   - Auf einem PC, der auch das Spiel hat, selbst ankreuzen. Die Spielinstallation wird wie gewohnt mit eingerichtet.
   - Später wieder abgewählt, entfernt Setup DCS Theatre Control aus allen Server-Instanzen und nimmt seine Zeile aus der `MissionScripting.lua` des Servers.
5. Auf der nächsten Seite **„Server-Instanzen“** den Saved-Games-Ordner jeder Server-Instanz anhaken, in der DCS Theatre Control laufen soll. Jede Instanz, die du mit `-w <Name>` startest, hat einen eigenen Ordner `Saved Games\<Name>`. Setup listet jeden Server-Ordner, den es dort findet; **„Ordner hinzufügen ...“** ergänzt einen, den es nicht gefunden hat. Abwählen entfernt DCS Theatre Control wieder aus der Instanz (Hook, Missionsskript und die Dateien von Setup; deine `DcsTheatreControlOptions.lua` bleibt). Setup jederzeit erneut ausführen, um die Liste zu ändern. Jede Instanz bekommt ihr eigenes DCS Theatre Control.
   - **Mehrere Instanzen gleichzeitig:** gib jeder einen Namen in ihrer `Saved Games\<Name>\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`, z. B. `instance = "server2",` (Buchstaben, Ziffern, `-` und `_`). Das Setup erledigt das selbst, wenn du auf seiner Seite „Server-Instanzen“ mehrere Instanzen anhakst: jede Instanz nach der ersten bekommt ihren Ordnernamen (`DCS.server2` wird `instance = "server2"`); eine Datei, die schon eine instance-Zeile hat, bleibt unverändert. Beim Missionsstart startet diese Instanz dann ihr eigenes DCS Theatre Control mit `--instance server2`, und die beiden sehen den Verkehr der anderen nicht. Jede hat einen eigenen Austauschordner `%TEMP%\DcsTheatreControl-server2`, eigene Einstellungen `config-server2.jsonc` (beim ersten Start eine Kopie der `config.jsonc`, dort also den SRS-Port dieses Servers eintragen) und eigene Logs `atc-log-server2.txt` / `atc-debug-server2.txt`. Das Lagebild nimmt den nächsten freien Port (18601, ...). Der Fenstertitel zeigt `[server2]`. Von Hand starten: `DcsTheatreControl.exe --instance server2`. Eine Instanz darf ohne Namen bleiben, die läuft dann wie bisher. Jede laufende Instanz braucht eigenen Speicher für die Spracherkennung.
6. Findet Setup den Installationsordner des Servers nicht (den mit `bin\DCS_server.exe`), fragt es danach.
7. Setup legt Hook und Missionsskript in den Saved-Games-Ordner jeder angehakten Instanz, unter `Scripts\Hooks` und `Scripts\DcsTheatreControl`, und fügt eine Zeile in `Scripts\MissionScripting.lua` des Servers ein, die nur das DCS-Theatre-Control-Skript lädt. Die Tastenabfrage für Rad und Sprechtaste entfällt, wenn kein Spiel installiert ist.

**Betrieb**

8. Server starten und eine Mission laden. DCS Theatre Control startet mit jeder Servermission minimiert und läuft im Hintergrund:
   - kein Funkrad, kein Overlay, keine Tasten, kein Mikrofon und kein SRS-Client (nur der SRS-Server)
   - kein eigenes Flugzeug: alle Spieler sind Verkehr
   - die Lotsen hören die Spieler über SRS und bekommen ihre Positionen aus der Mission
   - Text geht an die Gruppe jedes Spielers im Spiel
9. Spieler verbinden SRS mit dem SRS-Server auf dem Server-PC und nutzen DCS Theatre Control wie oben: Stimme, F10-Menü und, wer DCS Theatre Control installiert hat, das Funkrad (Client-Modus).

Der Hintergrundbetrieb schaltet sich automatisch ein, wenn `DCS_server.exe` **ohne** `DCS.exe` auf demselben PC läuft. Läuft auf dem Server-PC auch das Spiel, kannst du ihn in config.jsonc erzwingen:

```jsonc
"Dedicated": true,   // Standard false
```

Auf einem Dedicated Server gelten diese Dateien für alle Spieler:

- `%LOCALAPPDATA%\Programs\DCS Theatre Control\config.jsonc` auf dem Server-PC: Frequenzen, Stimmen, AWACS-Optionen
- `%LOCALAPPDATA%\Programs\DCS Theatre Control\frequencies.jsonc` auf dem Server-PC: eigene Platzfrequenzen
- `<Server-Saved-Games>\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua`: Standard-Missionsoptionen (Bodenpersonal)

**Nach einem DCS-Server-Update**

DCS setzt `MissionScripting.lua` zurück. Reparieren mit **Startmenü -> DCS Theatre Control -> „Nach DCS-Update reparieren“**. Das repariert auch die im Setup gewählte Serverinstallation.

**Einschränkungen**

- Der SRS-Server muss auf demselben PC wie DCS Theatre Control laufen. DCS Theatre Control verbindet sich lokal und kann keinen SRS-Server auf einem anderen Rechner nutzen.
- Auf dem Server ist niemand „du“. Einstellungen, die nur das eigene Flugzeug des Hosts betreffen, wirken nicht, etwa „MyCallsign“, die DCS-Funkmenü-Taste und die Bahnbefeuerung über das Menü.

### Eigene Frequenzen je Platz

Standardmäßig nutzt jeder Platz die Frequenz, die DCS ihm auf der Karte gibt, die auf der F10-Karte. Ground, Tower und Approach teilen sie sich, auf UHF und VHF. In der Datei **`frequencies.jsonc`** im DCS-Theatre-Control-Ordner (`%LOCALAPPDATA%\Programs\DCS Theatre Control\frequencies.jsonc`, neben `config.jsonc`) kannst du einem Platz für jeden Lotsen eine eigene Frequenz geben.

**Die Datei**

- **DCS Theatre Control legt sie selbst an**, wenn es die Plätze lädt (beim ersten Start mit einer Mission und bei jedem Kartenwechsel). Setup installiert sie nicht, und beim Deinstallieren bleibt sie wie `config.jsonc` erhalten. Auf einem Server kannst du sie auch ohne laufendes DCS mit `DcsTheatreControl.exe --frequencies` anlegen oder ergänzen.
- **Sie enthält schon jeden Platz jeder installierten Karte**, je Karte ein Abschnitt mit einer auskommentierten Zeile je Platz, die zeigt, was DCS Theatre Control heute nutzt (DCS-Karte, ATIS und config.jsonc):

  ```jsonc
  {
    // ===== Caucasus =====
    // "Kutaisi": { "ATIS": 263.5, "Ground": [263.0, 134.0], "Tower": [263.0, 134.0], "Departure": [263.0, 134.0], "Approach": [263.0, 134.0] },   // id …
    // ===== Nevada =====
    "Nellis": { "ATIS": 270.1, "Ground": 275.8, "Tower": 327.0, "Departure": 273.55, "Approach": 379.0 },   // id …
  }
  ```

  Für eigene Frequenzen die `//` vor einer Platzzeile entfernen und die Zahlen ändern, wie oben bei Nellis. Den Kommentar `// id …` am Zeilenende stehen lassen; daran erkennt DCS Theatre Control den Platz, wenn es neue ergänzt.
- **Plätze mit einer UHF-Frequenz, die nicht in den Kartendateien steht** (fast die ganze Karte Persischer Golf), bekommen sie von DCS selbst, denselben UHF-Wert wie F10-Karte und Briefing, sobald eine Mission läuft. Zeilen für sie, die danach in die Datei kommen, zeigen beide Werte, etwa `"Tower": [251.1, 126.5]`; Zeilen, die schon in der Datei stehen, bleiben wie sie sind. Nur Plätze, die in DCS wirklich keine Frequenz haben, zeigen einen einzelnen Wert. Plätze ganz ohne DCS-Frequenz zeigen die Frequenzen aus `config.jsonc` (Standard `"Ground": 264.5, "Tower": 265.0, "Departure": 266.5, "Approach": 266.5`).
- **Neue Karten und Plätze** werden als auskommentierte Zeilen ergänzt. Deine eigenen Zeilen bleiben unverändert.
- **Beispiele oben** in der Datei zeigen einen Eintrag `"Carrier"` mit Red Crown und eine Liste `"CenterSectors"` mit Center und GCI. `//` entfernen und die Werte ändern. Ältere Dateien bekommen die Beispiele ergänzt.

**Regeln**

- **Lotsen:** `ATIS`, `Ground`, `Tower`, `Departure`, `Approach`. Groß-/Kleinschreibung egal.
- **Werte:** eine Frequenz in MHz oder eine Liste wie `"Ground": [275.8, 121.8]` (UHF und VHF). Jeder Wert muss zwischen 30 und 400 MHz liegen.
- **Platzname:** wie in DCS. Groß-/Kleinschreibung, Bindestriche, Leerzeichen und Satzzeichen sind egal, `"senaki kolkhi"` passt also zu `Senaki-Kolkhi`. Ein eindeutiger Teil des Namens reicht. Passt der Teil zu mehreren Plätzen, wird der Eintrag ignoriert.
- **Kartenabschnitte:** Zeilen unter `// ===== <Karte> =====` gelten nur auf dieser Karte, benannt nach ihrem Ordner in `Mods\terrains`, wie die Datei ihn aufführt (`Sinai`, `GermanyColdWar`). Zeilen vor dem ersten Abschnitt gelten auf jeder Karte.
- **Nur die gelisteten Plätze:** Mit `"OnlyListed": true,` arbeitet DCS Theatre Control nur an den Plätzen, die in der Datei eine aktive Zeile haben. Alle anderen Plätze bleiben stumm: kein Ground, Tower, Approach oder ATIS, keine Ansagen zu Kontrollzone oder Bahn, kein Eintrag im Funkrad oder auf dem Kneeboard, und sie werden nicht als Ziel-, Ausweich- oder Notlandeplatz genommen. Ein Ruf an einen davon bekommt keine Antwort (atc-log.txt vermerkt ihn). KI-Abflüge dort starten, ohne auf eine Freigabe zu warten. Center, AWACS, Tanker, Träger und Schießplätze sind nicht betroffen. Unter einer Kartenüberschrift gilt die Zeile nur für diese Karte, vor der ersten Überschrift für jede Karte. Steht kein Platz der Karte in der Datei, sind alle stumm. Oben in der Datei steht ein auskommentiertes Beispiel. Beispiel für eine Staffel, die auf Germany Cold War nur ein paar Plätze betreibt:
  ```jsonc
  // ===== GermanyColdWar =====
  "OnlyListed": true,
  "Nordholz": { "Ground": 251.0, "Tower": 257.8 },
  "Wunstorf": { "Tower": 250.5 },
  ```
- **Nicht genannte Lotsen bleiben auf der Kartenfrequenz.** Ohne Departure übernimmt Approach die Abflüge wie bisher.
- **Eigene Stationsnamen:** `"Names": { "Approach": "Nellis Control" }` in einer Platzzeile gibt einem Lotsen (Ground, Tower, Approach, Departure) einen eigenen Namen. Der Lotse spricht dann mit diesem Namen („Enfield one one, Nellis Control, identified …"), der Tower übergibt an ihn („contact Nellis Control three eight five decimal four"), und ein Ruf, der mit dem Namen beginnt („Nellis Control, Enfield 1-1, inbound"), erreicht ihn. Departure ohne eigenen Namen und ohne eigene Frequenz nutzt den Approach-Namen. Beispiel für Creech, das nur einen Tower hat, während Nellis Control Approach und Departure macht:
  ```jsonc
  // ===== Nevada =====
  "Nellis": { "Approach": 385.4, "Names": { "Approach": "Nellis Control" } },
  "Creech": { "Tower": 360.6, "Approach": 385.4, "Names": { "Approach": "Nellis Control" } },
  ```
  Mehrere Plätze mit gleichem Namen und gleicher Frequenz sind ein Radar: Ein Ruf darauf geht an den Platz, mit dem du gerade arbeitest (sonst an den nächsten). Namen bestehen aus Buchstaben, Ziffern, Leerzeichen, Apostroph und Bindestrich, 2 bis 40 Zeichen.
- **Änderungen gelten sofort nach dem Speichern** der Datei, ohne Neustart.
- **Ungültige Einträge werden ignoriert**, jeder mit einer Zeile in `atc-log.txt`, zum Beispiel:
  ```
  [ATC] frequencies.jsonc: Platz "Groom Lake" nicht auf dieser Karte – ignoriert
  [ATC] frequencies.jsonc: Nellis "Clearance": … – unbekannter Lotse (ATIS, Ground, Tower, Departure, Approach), ignoriert
  ```
  Ist die Datei gar kein gültiges JSON, gelten keine eigenen Frequenzen, und `atc-log.txt` meldet `frequencies.jsonc: Fehler (…) – keine eigenen Frequenzen`.
- **Dieselbe Frequenz an zwei Plätzen:** ist kein Problem, auch wenn die Stationen verschieden heißen (Bitburg Tower und Hahn Tower auf 122.1). Am Boden antwortet immer der Platz, an dem du stehst. In der Luft antwortet der Platz, den du im Ruf nennst, sonst der, mit dem du gerade arbeitest, sonst der, von dem du gestartet bist (außer er ist mehr als 25 NM weg und du bist näher als 10 NM an einem anderen), sonst der nächste. Feindliche Plätze zählen nicht.

**Was sich mit eigenen Frequenzen ändert**

- **Ein Ruf auf einer Frequenz erreicht diesen Lotsen.** Ein Ruf auf der Ground-Frequenz geht an Ground, einer auf der Tower-Frequenz an Tower, egal was du sagst. Auf einer gemeinsamen Kartenfrequenz bestimmt DCS Theatre Control den Lotsen weiter aus dem Inhalt.
- **Übergaben nennen die richtige Frequenz.** Die Rollfreigabe von Ground endet etwa mit „Hold short runway zero three right, contact Nellis Tower three two seven decimal zero when ready for departure.“ Auch Lotsen, die dir sagen, dass du die falsche Station gerufen hast, nennen die richtige Frequenz.
- **Departure wird ein eigener Lotse.** Nach dem Start sagt Tower „…contact Nellis Departure two seven three decimal five five“. Departure betreut dich dann auf 273.55, gibt „radar contact“ und entlässt dich am Rand seines Luftraums. Departure spricht mit der Approach-Stimme. Eine IFR-Freigabe nennt „departure frequency two seven three decimal five five“.
- **ATIS** sendet auf eigener Frequenz und nennt die Tower-Frequenz.
- **Funkrad, Kneeboard und SRS-Mithören** nutzen die neuen Frequenzen. Im Abflug zeigt das Rad die Departure-Frequenz, und der ENTER-Vorschlag heißt dann `Departure: …`.

Beispiel in Nellis mit der Datei oben:

```
(auf 275.8)  Nellis Ground, Enfield 1-1, radio check
             Enfield one one, Nellis Ground, read you five.          ← Ground antwortet auf 275.8
             …
             Ground: … Hold short runway zero three right, contact Nellis Tower three two seven decimal zero when ready for departure.
(auf 327.0)  Nellis Tower, Enfield 1-1, holding short runway …, ready for departure
             …
             Tower: … contact Nellis Departure two seven three decimal five five
(auf 273.55) Nellis Departure, Enfield 1-1, airborne …
             Enfield one one, Nellis Departure, radar contact …
```

**Im Multiplayer und auf einem Dedicated Server** zählt nur die `frequencies.jsonc` des Hosts (bzw. Servers), und sie gilt für alle Spieler. Die Datei eines Mitspielers wirkt nicht auf die Lotsen.

**Die eingebaute DCS-Flugsicherung** kennt eigene Frequenzen nicht. DCS Theatre Control bringt sie an jedem Platz zum Schweigen, es betrifft also nur Funktionen, die auf DCS selbst bauen: die Anforderung der Bahnbefeuerung prüft weiter, ob du auf die Kartenfrequenz des Platzes gerastet bist.

Die älteren Einstellungen „Frequencies“ (gemeinsame Lotsenfrequenzen) und „AtisFreqs“ (eine ATIS-Frequenz je Platz, braucht Neustart) in config.jsonc gelten weiter. Für einen einzelnen Platz hat ein Eintrag in `frequencies.jsonc` Vorrang vor beiden.

### Eigene Platzverfahren (charts.jsonc)

Die Platzverfahren im Kaukasus (CRPs, Ein- und Ausflug je Bahn, Platzrundenhöhe, Rollwege, Warteplätze) stammen aus den DCS-Kneeboard-Karten und sind eingebaut. Eigene oder aktuellere Verfahren trägst du in einer Datei `charts.jsonc` im DCS-Theatre-Control-Ordner ein (`%LOCALAPPDATA%\Programs\DCS Theatre Control`, dort liegt auch `config.jsonc`). Die Datei gibt es erst, wenn du sie anlegst.

- Ein Platz in `charts.jsonc` ersetzt den eingebauten Eintrag ganz. Plätze, die nicht drinstehen, behalten die eingebauten Verfahren.
- Vorlage ist `charts\caucasus.jsonc` im DCS-Theatre-Control-Ordner, die eingebauten Daten aller Plätze mit Erklärungen. Am einfachsten kopierst du den Eintrag eines Platzes in deine `charts.jsonc` und änderst ihn dort. Die Vorlage selbst wird bei jedem Update überschrieben.
- Platzname wie in DCS (`Kutaisi`, `Sochi-Adler`, `Senaki-Kolkhi`). Ein Name, der den DCS-Namen enthält oder in ihm steckt, geht auch, solange er genau einen Platz trifft (`Nellis AFB` für `Nellis`). Das DCS-Theatre-Control-Fenster zeigt, welchem DCS-Platz jeder Eintrag zugeordnet wurde, und nennt die Einträge, die nicht auf der aktuellen Karte liegen.
- Meldepunkte in Kleinbuchstaben heißen CRP („report CRP north“). Schreibst du einen Punkt in Großbuchstaben (`CRAIG`, `GASS_PEAK`), sagt der Lotse stattdessen seinen Namen („report Craig“, „Gass Peak“). Der Unterstrich steht für ein Leerzeichen.
- `"via"` ist `"overhead"` oder `"initial"`, `"hand"` ist `"left"` oder `"right"`. Alles andere, oder ein Ein- oder Ausflugpunkt, der in `"crp"` fehlt, macht die Datei fehlerhaft, und das DCS-Theatre-Control-Fenster nennt die Stelle.
- Koordinaten wie auf der Karte gedruckt (`"42°15.924'N 042°30.086'E"`) oder als DCS-Koordinaten `[x, z]`. Kurse in Grad missweisend.
- Weitere Dateien `charts-*.jsonc` (eine je Karte oder Autor, etwa `charts-NTTR.jsonc`) liegen im DCS-Theatre-Control-Ordner oder im Unterordner `charts`. Steht ein Platz in mehreren Dateien, gilt `charts.jsonc`, dann die übrigen im DCS-Theatre-Control-Ordner nach Namen, zuletzt die im Unterordner `charts`.
- Gelesen wird die Datei bei jedem Missionsstart. Ist sie fehlerhaft, meldet das DCS-Theatre-Control-Fenster den Fehler, und es gelten die eingebauten Verfahren.
- Gilt auf jeder Karte. Eingebaute Verfahren hat nur der Kaukasus, auf anderen Karten hat ein Platz nur welche, wenn er in `charts.jsonc` steht. Breite/Länge braucht dort die installierte Karte, weil DCS Theatre Control die Kartenprojektion aus ihren Funkfeuerdaten nimmt. DCS-Koordinaten `[x, z]` gehen immer.
- Die Kontrollzone reicht 0,5 NM über den entferntesten CRP hinaus und bis `ctr_top_ft` (ohne CRPs: 5 NM um den Platz, bis 3000 ft darüber). Diesen Luftraum überwacht DCS Theatre Control auf Verstöße.
- Parallelbahnen: `"land_rwy": "21L"` legt fest, auf welcher du landest, `"dep_rwy": "21R"`, von welcher du startest. Du nennst die Bahn selbst, die Richtung richtet sich weiter nach dem Wind: bei Nordwind heißt `"21L"` dann 03R. Ohne diese Schlüssel nimmt DCS Theatre Control die Bahn der DCS-KI. Die KI behält ihre Bahn, und „request runway 21 left“ geht für einen einzelnen Flug weiterhin. Bei verschiedenen Bahnen sagt die ATIS „landing runway 21L, departure runway 21R“.
- Feste Bahnrichtung: mit `"tailwind_kt": 10` behalten `land_rwy`/`dep_rwy` ihre Richtung, solange der Rückenwind auf dieser Bahn höchstens 10 kt beträgt. Nellis mit `"land_rwy": "21R", "dep_rwy": "03L", "tailwind_kt": 10` landet auf 21R und startet von 03L; ab mehr als 10 kt Rückenwind entscheidet wieder der Wind. Die DCS-KI nimmt weiter ihre eigene Bahn.
- Echte SIDs und STARs mit Wegpunktfolgen kennt DCS Theatre Control nicht, es geht um die Sichtflugverfahren.

Beispiel: Kutaisi mit Platzrunde 1500 ft und nur zwei CRPs.

```jsonc
{
  "Kutaisi": {
    "pattern_ft": 1500, "arrdep_max_ft": 2200, "ctr_top_ft": 2700,
    // "overhead_kt": 300,   // optional: Fahrt für Vektoren zum Overhead/Initial unter 10.000 ft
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

Ohne Abschnitt `ground` gibt es für den Platz keine Rollwegnamen und Warteplätze aus der Karte. Willst du sie behalten, kopiere `ground` aus der Vorlage mit.

#### Mehrere Dateien, eine je Karte

Neben `charts.jsonc` liest DCS Theatre Control jede Datei im selben Ordner, deren Name mit `charts` beginnt und auf `.jsonc` endet, zum Beispiel `charts-nevada.jsonc` oder `charts-syria.jsonc`. Jede Datei ist aufgebaut wie `charts.jsonc`.

- Eine Datei je Karte oder je Autor geht, und du kannst eine Datei weitergeben, ohne sie mit einer anderen zusammenzuführen.
- Steht derselbe Platz in zwei Dateien, gilt `charts.jsonc`, danach die übrigen Dateien in alphabetischer Reihenfolge.
- Eine fehlerhafte Datei wird übersprungen und im DCS-Theatre-Control-Fenster genannt. Die anderen Dateien gelten trotzdem.
- Plätze einer anderen Karte in einer Datei schaden nicht; das Fenster nennt sie als nicht auf dieser Karte.

#### Schritt für Schritt: Verfahren für einen neuen Platz

1. Flieg einmal irgendeine Mission auf der Karte. Danach kennt DCS Theatre Control ihre Plätze, Bahnen und Parkplätze, auch ohne laufende Mission.
2. Öffne den [Verfahrens-Editor](#verfahrens-editor) und wähle den Platz. Er zeigt die Bahnen mit ihren DCS-Namen. Klick die Meldepunkte und, wenn du willst, die Routen an.
3. Kopiere das Ergebnis in `charts.jsonc` oder in eine eigene Datei wie `charts-nevada.jsonc`. Das ist schon ein vollständiger Eintrag.
4. Ergänze von Hand, was der Editor nicht kennt. Die Tabelle zeigt, was jeder Schlüssel bedeutet und woher der Wert kommt.
5. Starte eine Mission. Das DCS-Theatre-Control-Fenster nennt die Plätze, die es aus jeder Datei übernommen hat, oder die Stelle eines Fehlers.

| Schlüssel | Bedeutung | Woher |
|---|---|---|
| Platzname | Wie in DCS; ein eindeutiger Teil genügt (`Nellis AFB`) | Verfahrens-Editor, F10-Karte |
| `icao` | ICAO-Code, für „request IFR clearance to Echo Tango Mike November“ | Platzkarte |
| `airspace` | Optional. `"B"`, `"C"`, `"D"` oder `"E"` = FAA-Luftraumklasse (US-Begriffe, siehe [US-Luftraumbegriffe](#us-luftraumbegriffe-faa)), `"CTR"` = ICAO-Kontrollzone. Ohne: `AirspaceTerms` in der `config.jsonc` | Platzkarte, Sectional |
| `pattern_ft` | Platzrundenhöhe, Fuß über Meer | Platzkarte; sonst Platzhöhe plus 1000 bis 1500 ft |
| `arrdep_max_ft` | Größte Höhe für An- und Abflug nach Sicht in der Zone („not above“) | Platzkarte |
| `ctr_top_ft` | Obergrenze der Kontrollzone, Fuß über Meer | Platzkarte |
| `overhead_kt` | Optional. Fahrt, die Approach für Vektoren zum Initial oder Overhead unter 10.000 ft nennt, statt der 250-kt-Grenze. Nur schnelle Jets; langsame Typen behalten ihre eigenen Fahrten, der Endanflug bleibt wie er ist | Platzkarte; zum Beispiel `300` |
| `crp` | Meldepunkte: Name und Position | Verfahrens-Editor; gedruckte Koordinaten einer Karte; die F10-Karte zeigt die Position unter dem Mauszeiger (LAlt+Y wechselt das Format) |
| `rwy` → `"03L"` | Ein Block je Bahnrichtung, benannt wie in DCS | Verfahrens-Editor |
| `hand` | Richtung der Platzrunde: `"left"` oder `"right"` | Platzkarte |
| `side` | Seite der Bahn, auf der die Platzrunde liegt, so wie der Lotse sie sagt (`"south"`) | Platzkarte |
| `initial_nm` | Abstand des Initial von der Schwelle in NM | Platzkarte; üblich sind 2 bis 3 NM |
| `entry` | Meldepunkte für den Einflug, jeder mit `"via": "overhead"` oder `"initial"`. Der letzte ist der Standard, wenn deine Position nicht entscheidet | Platzkarte |
| `exit` | Meldepunkte für den Ausflug. Der erste ist der Standard | Platzkarte |
| `ground` → `ramps` | Benannte Vorfelder. `pts`: ein oder mehrere Punkte auf dem Vorfeld; ein Parkplatz gehört zum Vorfeld mit dem nächsten Punkt. `to`: Rollwege zur Bahn, je Bahn. `in`: Rollwege nach der Landung, je Bahn (`"*"` = jede Bahn). `vacate`: wie du die Bahn verlässt | Platzkarte; Positionen von der F10-Karte |
| `ground` → `holds` | Benannte Warteplätze: `pos` und die Bahnen `rwy`. Ein Vorfeld verweist darauf mit `"hold": { "03L": "Alpha" }` | Platzkarte; Position von der F10-Karte |
| `ground` → `ramp_only` | `true` = nach der Landung nennt Ground an diesem Platz nur das Vorfeld, keinen Parkplatz | Deine Entscheidung |
| `ground` → `stands` | Parkplatznummer in DCS und ihr Name auf der Karte. Brauchst du nicht: DCS Theatre Control sagt die Parkplatznamen, die DCS selbst zeigt | – |

`"crs"` in der Vorlage ist nur eine Notiz des gedruckten Kurses, DCS Theatre Control liest es nicht. Schlüssel, die du weglässt, behalten ihren allgemeinen Wert. Ein Platz mit Meldepunkten braucht je Bahn mindestens einen `entry`. Ohne `exit` wird der Abflug wie an einem Platz ohne Verfahren freigegeben; eine Bahn ohne `entry` wird wie an einem Platz ohne Verfahren behandelt (Radar-Vektoren zum Initial).

#### Rollwege hin und zurück (Vorfelder)

Ground nennt nur Rollwege, die du im `ramps`-Eintrag des Platzes festlegst. DCS Theatre Control kennt die Namen der Rollwege in DCS nicht. Derselbe Eintrag gilt für beide Richtungen:

- `to` gilt für die Rollfreigabe zur Bahn: „taxi to holding point runway zero three right via Foxtrot, Alpha“. Schreibe **jede Bahn, die du benutzt,** als eigenen Schlüssel, so benannt wie in DCS (`"03L"`, `"03R"`, `"21L"`, `"21R"`). `to` kennt kein `"*"`: eine Bahn ohne Schlüssel bekommt „taxi to holding point runway two one left“ ohne Route.
- `in` gilt nach der Landung: „taxi to Ramp West via Alpha, Foxtrot“. `"*"` heißt jede Bahn.
- `pts` braucht mindestens einen Punkt. Ein Vorfeld mit `"pts": []` wird ignoriert, Ground nennt dafür gar keine Rollwege.
- Das Vorfeld wird nach Position gewählt: das mit dem Punkt am nächsten an deinem Flugzeug (Rollen zur Bahn) oder an deinem Parkplatz (Rollen zum Vorfeld).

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

Mit benanntem Warteplatz (`"hold": { "21R": "Echo" }`) lautet die Freigabe „taxi to holding point Echo, runway two one right, via Foxtrot, Echo“.

#### Anflugrouten (Recoveries)

Eine Route ist eine Kette benannter Fixes, die an einem Meldepunkt endet, etwa die MINTT-Recovery auf Nellis Bahn 03 (MINTT, GASS PEAK, SIMNS, dann CRAIG an den Tower melden). Du forderst sie mit Namen an: „Nellis Approach, Enfield 1-1, inbound via MINTT“ oder „request MINTT recovery“. Eine Bahn kannst du dazusagen („inbound runway 03R via MINTT“). Fragst du nach einem Namen, der nicht unter den Routen und Departures des Platzes ist, sagt der Lotse das: „Unable Dream departure, not on file.“

- Approach antwortet „cleared Mintt recovery runway zero three right, proceed direct Mintt, cross Mintt at or above 15000 feet, Gass Peak at or above 9000 feet, Simns at 5500 feet, report Craig.“ Du fliegst die Route wie auf der Karte.
- Die Fixes darfst du melden („Gass Peak“), Approach antwortet „roger, report Craig“. Meldest du nicht, verfolgt Approach dich trotzdem von Fix zu Fix.
- Etwa zwei Minuten vor dem letzten Punkt übergibt Approach an den Tower, wie bei jedem Meldepunkt. Dort meldest du den Punkt („Craig“) und bekommst Overhead oder Initial.
- Eine Route gibt es nur auf Anfrage. Ohne sie bekommt ein „inbound“ wie bisher Radarführung.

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

- `"rwy"`: die Bahnen, für die die Route gilt. Fragst du sie an, während eine andere Bahn in Betrieb ist, nennt Approach die passenden Bahnen.
- `"to"`: der Meldepunkt am Ende. Er muss für jede dieser Bahnen ein `entry` sein.
- `"pts"`: die Fixes der Reihe nach. `"above"` = in oder über, `"at"` = in dieser Höhe, `"below"` = in oder unter, jeweils in Fuß. Steht `"above"` zusammen mit `"below"` am selben Fix, heißt das zwischen den beiden Höhen, etwa `"above": 5000, "below": 7000`; der Lotse sagt dann „cross Flex between 5000 and 7000 feet“. Alles darf fehlen.
- `"say"`: weitere Namen, mit denen du die Route anfordern kannst, für einen Namen, den die Spracherkennung nicht versteht: `"say": ["ECHO"]` lässt „request Echo recovery“ ARCOE wählen. Optional, auch für Abflugrouten.

Ein Name für mehrere Bahnen: statt einer Route eine Liste von Varianten. Du fragst wie gewohnt nach „STRYK“, DCS Theatre Control nimmt die Variante für die Bahn in Betrieb.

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

#### Abflugrouten

Eine Abflugroute ist eine Kette von Fixes, die du nach dem Start abfliegst, danach eigene Navigation. Du nennst sie mit der Rollanfrage („request taxi, FLEX departure“) oder mit „ready for departure, FLEX departure“.

- Die Startfreigabe enthält sie: „after departure Flex departure, proceed direct Flex, cross Flex at or below 5000 feet, Apex at or above 9000 feet, then own navigation, runway zero three left, wind …, cleared for takeoff.“ Mit IFR-Freigabe endet sie stattdessen mit „then climb and maintain …“. Hat schon die IFR-Freigabe den Abflug genannt, wiederholt die Startfreigabe nur den Namen („after departure fly the Flex departure, runway …, cleared for takeoff“). Die Höhe in dieser IFR-Freigabe liegt nie unter der höchsten „at or above“-Höhe des Abflugs, aufgerundet auf die nächsten 1000 ft („expect“ entfällt, wenn sie nicht höher ist).
- Beim Check-in bei Departure lautet die Antwort „Continue Flex departure“. Departure verfolgt dich von Fix zu Fix, nach dem letzten Fix fliegst du eigene Navigation.
- Fragst du sie an, während eine andere Bahn in Betrieb ist, nennt der Tower die passenden Bahnen.

```jsonc
"departures": {
  "FLEX": { "rwy": ["03L", "03R"], "pts": [
    { "fix": "FLEX", "pos": "36°18.238'N 115°02.218'W", "below": 5000 },
    { "fix": "APEX", "pos": "36°21.57'N 114°54.34'W",  "above": 9000 } ] }
}
```

`"departures"` steht im Eintrag des Platzes neben `"routes"`. `"rwy"` und `"pts"` funktionieren wie bei Anflugrouten, ebenso eine Liste von Varianten unter einem Namen; ein `"to"` gibt es nicht. Ein Punkt, dessen Name mit `_` beginnt (etwa `"_ARC_SOUTH"`) oder der `"silent": true` hat, gehört zur Route, wird aber nie angesagt; der Lotse nennt nur die übrigen Punkte. Auf einem Abflug korrigiert er dich erst, wenn du mehr als 4 NM neben der Route fliegst. Die Route verläuft zwischen den Punkten geradlinig, für einen Bogen setzt du deshalb mehrere stille Punkte entlang des Bogens.

Haben ein VFR- und ein IFR-Abflug denselben Namen, aber verschiedene Routen, legst du sie als Varianten an und gibst jeder `"ifr"` mit: `true` = nur mit IFR-Freigabe, `false` = nur ohne, fehlt es = beides. Der Lotse wählt nach der Freigabe, die du beim Nennen des Abflugs hast (die IFR-Freigabeanfrage selbst zählt als IFR); passt keine Variante zu Bahn und Freigabe, nimmt er trotzdem die für die Bahn.

```jsonc
"FYTTR": [
  { "rwy": ["25"], "ifr": false, "pts": [ { "fix": "FYTTR", "pos": "36°18.2'N 115°02.2'W", "below": 5000 } ] },
  { "rwy": ["25"], "ifr": true,  "pts": [ { "fix": "FYTTR", "pos": "36°18.2'N 115°02.2'W" }, { "fix": "APEX", "pos": "36°21.57'N 114°54.34'W", "above": 9000 } ] }
]
```

Um einen bestehenden Abflug oder eine Route fortzusetzen, statt ihre Punkte zu kopieren, schreibst du `"after": "FYTTR FIVE"` in die Variante: Zuerst kommen die Punkte dieses Eintrags (weiter oben in der Datei, gleiche Bahn), danach deine `"pts"`. Gibt es den Eintrag nicht, wird die Datei mit dieser Meldung im Log abgelehnt.

```jsonc
"GATE 4": { "rwy": ["03L", "03R"], "after": "FYTTR FIVE", "pts": [ { "fix": "FLUSH", "pos": "36°50.816'N 116°20.559'W", "below": 18000 } ] }
```

Ein Abflugpunkt kann auch eine Kursstrecke statt eines Fixes sein: `{ "hdg": 266, "until": 5800 }` fliegt den magnetischen Kurs 266 bis 5800 ft, `{ "hdg": 240, "turn": "left", "untilNm": 12 }` dreht links auf 240 und hält ihn bis 12 NM vom Platz. `"turn"` ist `"left"` oder `"right"` und optional, `"until"` oder `"untilNm"` ist Pflicht, und Kursstrecken gibt es nur bei Abflügen. Die Freigabe liest sie vor („fly runway heading until 5800, then turn left heading two four zero until 12 miles, then proceed direct FYTTR“; der Kurs der Landebahn in Benutzung heißt „runway heading“). Bei Höhe oder Entfernung ist die Strecke erledigt, danach führt der Lotse zum nächsten Punkt. Eine Strecke beginnt dort, wo du bist, wenn die davor endet (`untilNm` zählt immer vom Platz), und solange sie aktiv ist, prüft Departure nur, dass du ihren Kurs hältst. Auf der F10-Karte ist die Strecke ein 5-NM-Strich auf ihrem Kurs mit einer Beschriftung wie „HDG 208 left until 12 NM“, die Route geht von seinem Ende weiter.

Für einen VFR-Flug auf einem Chart-Abflug sagst du „request VFR clearance to Three Lakes Range via FYTTR“ (oder „request VFR departure to ...“). Der Lotse antwortet „cleared VFR departure to Three Lakes Range via the FYTTR departure, radar service until Fyttr, squawk ...“. Es gibt keine IFR-Bindung und keine Freigabehöhe. Nach der Startfreigabe begleitet dich Departure entlang des Abflugs und beendet den Radardienst am letzten gesprochenen Punkt („radar service terminated, squawk 7000, frequency change approved“, oder „contact“ der AWACS, wenn eine in Reichweite ist), nicht erst bei 15 NM. Bei Instrumentenwetter wird die Anfrage abgelehnt.

#### Veröffentlichte Instrumentenanflüge (approaches)

`"approaches"` neben `"routes"` enthält die veröffentlichten TACAN-, VOR-, NDB- oder RNAV-Anflüge eines Platzes. Approach gibt dir dann die Freigabe für das Verfahren von der Anflugkarte, statt dich zu vektorieren. Das ist Stufe 1, vorgeschlagen von rmac7664 (#91).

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

- `"rwy"`: die Bahnen, für die es gilt. `"type"`: TACAN, VOR, NDB oder RNAV (ohne: aus dem Namen). `"say"`: optionale gesprochene Namen; ohne wird der Name vorgelesen („HI-TACAN Y RWY 21L“ = „high TACAN Yankee runway two one left“).
- `"iaf"`, `"pts"`, `"missed"`: Punkte wie bei Routen (`"pos"`, `"at"`, `"above"`, `"below"`). `"pos"` darf fehlen, wenn der Fix schon ein Punkt in der Karte dieses Platzes ist. `"faf": true` markiert den Final Approach Fix (ohne: der letzte Punkt vor dem Punkt mit `"map": true`). `"hold"`: `{ "inbound": 29, "turn": "left" }` oder `true` = veröffentlichtes Warteverfahren an diesem Fix.
- Bogen- und Kursstrecken (`{ "arc": … }`, `{ "hdg": … }`) werden angenommen, in Stufe 1 aber übersprungen: du fliegst sie nach der Karte.

So klingt es: „request TACAN approach“ (oder der Name, „request high TACAN runway three right“), während die Bahn des Anflugs in Benutzung ist, bekommt „proceed direct Lucil, maintain 10000, expect high TACAN runway three right approach“. Innerhalb 10 NM vor dem IAF: „cleared high TACAN runway three right approach“, und Approach beobachtet nur noch, statt zu vektorieren. Mit Verkehr vor dir kommt „hold at Lucil as published“ (nur wenn der IAF ein Warteverfahren hat). Am FAF (oder auf dem Endanflug innerhalb davon) übergibt Approach an den Tower. Ein Fehlanflug danach ist der veröffentlichte („fly the published missed approach“; Approach: „continue published missed approach, hold at Vettt as published“). „Request vectors“, ILS und PAR bleiben Radaranflüge.

#### Verfahrens-Editor

Der Verfahrens-Editor ist eine Seite im Browser, die Meldepunkte und Routen für `charts.jsonc` schreibt. Koordinaten musst du damit nicht mehr von Hand messen.

- **Öffnen:** Startmenü → DCS Theatre Control → *Verfahrens-Editor*, oder `http://localhost:18600/chart`, während DCS Theatre Control läuft (das Lagebild hat einen Link). Ohne laufende Mission zeigt er die Plätze der letzten Mission.
- **Platz wählen** oben rechts. Die Karte zeigt seine Bahnen, die Meldepunkte und Routen, die er schon hat (blau, grün, orange), und die Nachbarplätze. Ziehen verschiebt die Karte, das Mausrad zoomt. Unten links stehen missweisende Peilung und Entfernung des Mauszeigers vom Platz, um einen Punkt von einer echten Karte zu setzen.
- **Meldepunkt:** auf die Karte klicken und den Namen eintippen. In der Liste wählst du, ob er Einflug (über Initial oder Overhead) und Ausflug ist. Das gilt für alle Bahnen des Platzes.
- **Anflugroute:** Namen der Route eintippen, die Fixes der Reihe nach anklicken, dann den Meldepunkt anklicken, an dem die Route endet, dann *Finish route*. Klickst du nach einem Meldepunkt weiter, geht die Route über ihn hinaus, und der Punkt wird einer ihrer Fixes. Die Höhe je Fix stellst du in der Liste ein (oder höher, genau, oder tiefer, zwischen mit einer zweiten Höhe; leer = keine). Die Route gilt für jede Bahn, die den Endpunkt als Einflug hat.
- **Abflugroute:** Namen eintippen, die Fixes der Reihe nach anklicken, dann *Finish route*.
- Ein Klick auf einen Punkt, den es schon gibt, nimmt diesen Punkt mit Namen und Position.
- **Ergebnis:** Im Textfeld steht der vollständige Eintrag des Platzes: was er bisher hatte (auch die eingebauten Kaukasus-Daten mit den Rollwegen) plus deine Ergänzungen. Mit *Copy* kopieren und in `charts.jsonc` innerhalb der äußeren `{ }` einfügen, anstelle des Eintrags des Platzes, falls die Datei schon einen hat. Gilt ab dem nächsten Missionsstart. Positionen stehen als DCS-Koordinaten `[x, z]` drin.
- Eine rote Zeile über dem Text nennt, was noch fehlt, zum Beispiel eine Bahn ohne Einflug- oder Ausflugpunkt. Jede Bahn eines Platzes mit Meldepunkten braucht mindestens einen von jedem.
- Die Seite liest nur, sie ändert `charts.jsonc` nicht. Deine Ergänzungen bleiben im Browser, bis du sie entfernst (×).
- Feinheiten (ein Punkt als Einflug nur für eine Bahn, Seite der Platzrunde, Rollwege) änderst du im Text wie oben beschrieben.
- Die Seite ist auf Englisch.

### Kartenordner (maps\<Karte>\)

Alles für eine Karte kann in einem eigenen Ordner neben der `config.jsonc` liegen: `%LOCALAPPDATA%\Programs\DCS Theatre Control\maps\<Karte>\`, zum Beispiel `maps\Nevada\`. Der Ordner heißt wie die Karte in DCS (`Caucasus`, `Nevada`, `PersianGulf`, `Syria`, `MarianaIslands`, `SinaiMap` ...) oder wie ihr Ordner in `Mods\terrains` (`Sinai`). Groß- und Kleinschreibung egal. Jede Datei darin ist freiwillig:

| Datei | Inhalt |
|---|---|
| `charts*.jsonc` | eigene Verfahren, Format wie `charts.jsonc` |
| `frequencies.jsonc` | eigene Frequenzen, Format wie `frequencies.jsonc`; keine Überschrift `// ===== Karte =====` nötig, die ganze Datei gilt für diese Karte |
| `pronunciation.jsonc` | `{ "Ramstein": "Rahm-shtine" }`, wie `Pronunciation` in der Konfiguration |
| `flightplans.jsonc` | Flugpläne, Format wie `flightplans.jsonc` (`callsigns`, `flightplans`, `points`) |
| `points.jsonc` | eigene Wegpunkte für Flugplan-Routen: `{ "BTY": "36°48.0'N 116°44.9'W", "GATE1": [x, z] }` |
| `preplanned.jsonc` | nur die Zuordnung Rufzeichen zu Plan, wie `"callsigns"`: `{ "SPEAR-6": "NORTH RANGES" }`. Auch neben `config.jsonc` möglich. Auf einem Server tauschst du von Mission zu Mission nur diese Datei und lässt `flightplans.jsonc` in Ruhe; sie gewinnt gegen `"callsigns"` in `flightplans.jsonc` |

Die gemeinsamen Dateien neben der `config.jsonc` gelten weiter. Steht derselbe Platz, dasselbe Wort, derselbe Flugplan oder Punkt in beiden, gewinnt der Kartenordner. Die Dateien werden nur gelesen, solange diese Karte läuft, Änderungen gelten wie bei den gemeinsamen Dateien, und die Diagnose-Zip enthält die Kartenordner.

Dateien anderer Nutzer liegen auf GitHub in den [Community files](https://github.com/Iceman1991/DCS-ATC-Release/discussions/categories/community-files). Dort kannst du auch deine eigene Karte teilen.

### Flugpläne (flightplans.jsonc)

Ein Flugplan sagt der Flugsicherung deine ganze Route, dann reicht „request clearance“, und der Lotse führt dich entlang. Das ist Stufe 1, vorgeschlagen von Lt_Jaeger (#79).

**Woher die Pläne kommen**

- **`flightplans.jsonc`** neben der `config.jsonc` (`%LOCALAPPDATA%\Programs\DCS Theatre Control\flightplans.jsonc`). Du legst sie selbst an; Änderungen gelten bei der nächsten Freigabeanfrage, Fehler stehen in `atc-log.txt`.
- **Die Mission**, im selben Format als `DCSTC_CONFIG.FlightPlans` (siehe Missionsbauer-Abschnitt). Pläne der Mission gewinnen gegen gleichnamige Pläne der Datei.

```jsonc
{
  "points": { "BTY": "36°48.0'N 116°44.9'W", "TOPGUN": [-284000, -450000] },   // eigene Wegpunkte, siehe unten
  "callsigns": { "SPEAR-6": "NORTH RANGES" },   // Flug Spear 6 (Spear 6-1, 6-2 …) bekommt diesen Plan, ohne ihn zu nennen; "Spear 6-1" = nur dieses Flugzeug
  "flightplans": {
    "NORTH RANGES": {
      "rules": "IFR",                       // optional: IFR oder VFR; ohne entscheidet deine Anfrage ("request VFR clearance")
      "from": "Nellis",                     // Platzname oder ICAO-Code; nur dort wird der Plan freigegeben
      "to": "Nellis",                       // optional, Standard = from
      "route": "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX",
      "level": 190,                         // Reiseflughöhe (Flight Level), optional; VFR: { "below": 100 } = at or below 10000 ft
      "handover_agency": "Nellis Control",  // wer dich an der Übergabemarke übernimmt
      "handover_freq": 385.4,
      "tankers": ["AR641A"]                 // optional, Stufe 1: nur vermerkt
    }
  }
}
```

**Die Routenzeichenkette**

- `FLEX.FYTTR` am Anfang: Abflugverfahren aus der Karte des `from`-Platzes (charts.jsonc `departures`). Sind mehrere Namen Abflüge, wird der letzte geflogen.
- `..BTY..`: Direktstrecke zu einem benannten Punkt. Der Punkt kommt aus `"points"` der Flugpläne (Datei oder Mission, siehe unten) oder aus einer Karte der Map (CRPs, Routen- und Abflugpunkte, Warteplätze).
- `"points"`: eigene Wegpunkte für die Routen, so braucht ein Punkt keinen Karteneintrag (und vergrößert keine Kontrollzone wie ein CRP). Position wie auf der Karte gedruckt (`"36°48.0'N 116°44.9'W"`) oder DCS `[x, z]`. Ein Punkt hier gewinnt gegen einen gleichnamigen Kartenpunkt, Punkte der Mission gegen Punkte der Datei. Ein falscher Eintrag steht in `atc-log.txt` und wird übersprungen. Vorgeschlagen von Lt_Jaeger (#79).
- `*RANGE*`: Übergabemarke. Am Ende des Abflugs, nach dem letzten Punkt vor der Marke, sagt Departure „radar service terminated, contact Nellis Control three eight five decimal four“.
- `*DOG-S..DOG-C..DOG-N..R-61*` (oder `*DOG-S*..*DOG-C*..*R-61*`): Übergabeblock. Alles zwischen den Sternen fliegst du unter der Agency; diese Namen müssen in keiner Karte und nicht unter "points" stehen. Nur ein Block pro Route.
- `"level": { "below": 100 }` (oder `"level": "below 100"`): die VFR-Freigabe sagt „maintain at or below 10000“.
- `"say": ["R61", "dogbone north"]`: Kurznamen für den Funk. Mit „flight plan“ irgendwo im Ruf wählen sie den Plan: „request clearance to R61, flight plan“ oder „request clearance, flight plan dogbone north“.
- `"squawk": "4216"`, `"mode1": "23"`: IFF-Codes für diesen Plan. Die Freigabe nennt dann diese statt eines zufälligen Codes: „squawk mode one two three, mode three four two one six“ (ohne `"mode1"` nur „squawk four two one six“). Mode 3: vier Ziffern 0-7, nicht 7500/7600/7700; Mode 1: zwei Ziffern, 0-7 und 0-3. Jedes Flugzeug, das den Plan bekommt, bekommt dieselben Codes. Die Rücklesung „squawk mode one 2 3, mode three 4 2 1 6“ gilt als korrekt.
  Codes je Flugzeug bei gemeinsamem Plan stehen unter `"callsigns"` (oder in `preplanned.jsonc`): `"Spear 6-1": { "plan": "KLSV-DESERT", "squawk": "4216", "mode1": "23" }`; sie gewinnen gegen die Codes des Plans. Ohne Plan (`"plan": ""` oder weggelassen) zählen nur die Codes: `"Viking 1-1": { "plan": "", "squawk": "6101", "mode1": "21" }` gibt jeder Freigabe dieses Flugzeugs diese Codes, mit oder ohne Flugplan.
- `"tankers"` ist optional und wird vorerst nur vermerkt; eine Tankerstrecke braucht keinen Platz in der Route. Steht sie außerhalb des Übergabeblocks in der Route, muss sie ein bekannter Punkt sein.
- `BTY.APEX` am Ende: Recovery aus der Karte des `to`-Platzes (charts.jsonc `routes`), mit `BTY` als Übergang.

**So klingt es**

```
Nellis Ground, Spear 6-1, request clearance
  Spear six one, Nellis Ground, cleared to Bty via the Fyttr departure, then as filed, climb and maintain 7000,
  expect flight level one niner zero ten minutes after departure, departure frequency …, squawk …
Nellis Tower, Spear 6-1, ready for departure
  Spear six one, after departure fly the Fyttr departure, then flight plan route, runway two one left, … cleared for takeoff.
  … (Departure führt dich nach BTY) …
  Spear six one, radar service terminated, contact Nellis Control three eight five decimal four.
  … (Range-Arbeit) …
Nellis Approach, Spear 6-1, checking in, inbound
  Spear six one, Nellis Approach, …, cleared Apex recovery runway two one left, proceed direct …
```

Die Freigabe sagt „as filed“, statt Plannamen und Punkte vorzulesen; das Log nennt den Plan. „request clearance, flight plan“ (oder „flight plan on request“) ohne Namen bekommt ebenfalls den Plan, der für dein Rufzeichen hinterlegt ist. Unter `"callsigns"` darf ein Plan mit seinem Namen oder einem seiner `"say"`-Namen stehen. Du kannst einen Plan auch nennen: „request clearance, flight plan North Ranges“ (Ziffern auch einzeln: „flight plan range two three four“). Ein Plan, dessen Punkte in keiner Karte stehen oder der von einem anderen Platz startet, wird mit einem Hinweis im Textfenster abgelehnt. Stufe 1 fliegt die Punkte nach der Übergabemarke noch nicht ab, nutzt den Übergangspunkt der Recovery noch nicht und vermerkt die Tanker nur.

### Kneeboard-Seiten

Bei jedem Missionsstart legt DCS Theatre Control seine Kneeboard-Seiten in `Saved Games\DCS\Kneeboard` ab. DCS zeigt sie im Kneeboard jedes Flugzeugs. Die Seiten: Funk, Plätze mit Frequenzen, Platzrunden und CRPs, An- und Abflugrouten, Navigationsanlagen, AWACS und Tanker, dazu zwei Seiten mit den Funksprüchen für Tanker, Träger, Wingmen, JTAC und Range. Die Frequenzen sind die der laufenden Mission.

- Auf jeder Karte, in der Sprache der Oberfläche (Deutsch oder Englisch). Auf Karten mit vielen Plätzen laufen die Tabellen über mehrere Seiten.
- Platzrunden, CRPs und Routen stehen für die Plätze mit Verfahren drin: Kaukasus eingebaut, sonst aus deiner `charts.jsonc` (siehe [Eigene Platzverfahren](#eigene-platzverfahren-chartsjsonc)). Die Routen-Seite nennt je Route die Bahnen, die Fixes in Reihenfolge und ihre Höhen („9000+“ = oder höher, „5000-“ = oder tiefer, „5000-7000“ = zwischen).
- Platzseiten: Jeder Platz aus deinen `charts*.jsonc`-Dateien bekommt eine eigene Seite `ATC-2-<Platz>` (etwa `ATC-2-NellisAFB`) mit Bahnen und Längen, Elevation, Navhilfen, Frequenzen, Platzrundenhöhe und -seite je Bahn, An- und Abflughöhe, Kontrollzone, Meldepunkten mit den Bahnen und dem Einflug, den sie bedienen, Initial-Abstand, Rollwegen je Vorfeld, Abrollhinweisen und deinen Hinweisen. Bei vielen Vorfeldern geht sie auf `…_2` und `…_3` weiter. Höchstens 10 Plätze je Karte. Im Kaukasus hat Kutaisi immer seine Seite; die übrigen eingebauten Plätze stehen auf den Platz- und Platzrunden-Seiten.
- Nur im Kaukasus: die Hinweise zur Karte.
- DCS liest die Seitenliste beim Laden der Mission. Eine Seite, die es bisher nicht gab (andere Karte, mehr Tabellenseiten), erscheint deshalb erst ab der nächsten Mission, und die erste Mission nach einem Kartenwechsel zeigt noch die Seiten der vorherigen Karte. Eine Seite, die diese Mission nicht braucht, zeigt einen Hinweis und ist ab der nächsten Mission weg.
- Ausschalten: `"KneeboardPages": false` in `config.jsonc`.
- Die Dateien heißen `ATC-*.png`. Beim Deinstallieren werden sie gelöscht.

### Zeichnungen auf der F10-Karte

Bei jedem Missionsstart zeichnet DCS Theatre Control die Lufträume der Plätze auf die F10-Karte. Alle Spieler sehen sie, auch ohne eigenes DCS Theatre Control.

- **Kontrollzone:** blauer Kreis um jeden Platz mit Namen und Obergrenze („Kutaisi CTR 2700 ft“). Das ist der Luftraum, den der Tower überwacht (siehe [Luftraum](#luftraum)).
- **Meldepunkte:** kleiner blauer Kreis mit Namen („CRP north“, „CRAIG“), bei Plätzen mit Verfahren (Kaukasus eingebaut, sonst aus `charts.jsonc`).
- **Anflugrouten** (`"routes"`): grüne Linie von Fix zu Fix bis zum Meldepunkt am Ende.
- **Abflugrouten** (`"departures"`): orange gestrichelte Linie von Fix zu Fix.
- Die Zeichnungen lassen sich in der Karte nicht verschieben oder löschen. Nach einer Änderung an `charts.jsonc` gelten sie ab dem nächsten Missionsstart.
- Ausschalten: `"F10Drawings": false` in `config.jsonc` oder im Einstellungsfenster.

### Andere Karten als Kaukasus

DCS Theatre Control läuft auf jeder DCS-Karte. Es hat keine eingebaute Platzliste, sondern liest beim Missionsstart aus der Mission und deiner DCS-Installation:

- **Plätze und Bahnen:** jeder DCS-Platz der Karte mit Bahnen. FARPs und Hubschrauberlandeplätze nicht, ebenso keine Plätze, für die DCS keine Bahnen meldet. Parkplätze und Seite kommen auch aus DCS.
- **Frequenzen und Stationsnamen:** aus den Funkdaten der Karte in deiner DCS-Installation, dieselben Frequenzen wie auf der F10-Karte.
- **ILS, TACAN, VOR und NDB:** aus den Funkfeuerdaten der Karte in deiner DCS-Installation.
- **Gelände, Missweisung und Ortszeit** (für die Zulu-Zeit in der ATIS): aus DCS und der Karte. Auf Karten, die DCS Theatre Control nicht kennt, hat die ATIS keine Uhrzeit.

DCS Theatre Control fügt auf keiner Karte eigenen Verkehr hinzu.

#### Den genauen Platznamen finden

Die erzeugten Zeilen in `frequencies.jsonc` enthalten die Platznamen schon. Sonst zeigen sie:

- **Das DCS-Theatre-Control-Fenster** (Taskleiste) listet beim Missionsstart alle Plätze, etwa:
  ```
  Airfields (12): Kutaisi, Nellis, North Las Vegas, Creech, …
  ```
- **`airfields.txt`** in `%LOCALAPPDATA%\Programs\DCS Theatre Control` enthält die Plätze der zuletzt geflogenen Karte. Jeder Platz ist eine Zeile mit `A;` am Anfang, etwa `A;Anapa-Vityazevo;…`. Das zweite Feld ist der genaue Name.
- **Das Funkrad:** Allgemein -> „Platz wählen“ listet die 8 nächsten Plätze.
- **Das F10-Menü:** `DCS Theatre Control -> Ground -> IFR clearance` listet bis zu 8 Plätze deiner Seite mit Namen.
- **Die F10-Karte** zeigt die DCS-Platznamen.
- **atc-log.txt:** passt ein Name in `frequencies.jsonc` zu mehreren Plätzen, nennt die Logzeile die getroffenen Plätze.

#### Einschränkungen auf anderen Karten

- **Nur Kaukasus ist getestet.** Jede andere Karte sollte gehen, aber rechne mit Ecken und Kanten und melde sie bitte.
- **Detaillierte Verfahren gibt es nur auf der Karte Kaukasus, dort für alle Plätze (Tbilisi-Lochini nur Rollwege).** Meldepunkte, Rollwege mit Namen und benannte Warteplätze („taxi to holding point Delta, runway three one“), Backtrack auf einer Bahn ohne Rollweg bis zum Ende sowie An- und Abflugwege aus der Karte. Jeder Platz auf einer anderen Karte ist generisch, außer du gibst ihm Verfahren in [charts.jsonc](#eigene-platzverfahren-chartsjsonc):
  - Rollfreigaben nennen die Bahn, aber keine Rollwege, etwa „taxi to holding point runway one three“.
  - Die Kontrollzone ist 5 NM um den Platz, bis 3000 ft darüber.
  - Die Platzrunde liegt links, außer das Gelände erzwingt rechts.
- **Stationsnamen klingen auf manchen Karten seltsam.** Auf Karten wie dem Persischen Golf haben die DCS-Funkdaten nur ICAO-Codes oder zusammengeschriebene Namen. DCS Theatre Control bildet den Stationsnamen dann aus dem DCS-Platznamen, etwa „Al Dhafra AB Tower“. Die Spracherkennung erwartet, dass du auch diesen Namen sagst.
- **Spracherkennung und ungewöhnliche Namen:** lange oder nicht-englische Platznamen werden schlechter erkannt. Im Zweifel Funkrad oder F10-Menü nehmen.
- **Deine DCS-Installation muss gefunden werden.** Frequenzen, Stationsnamen und Funkfeuer kommen daher. Findet DCS Theatre Control sie nicht, meldet `atc-log.txt` „DCS-Installation nicht gefunden: Frequenzen aus Ersatzdaten“, und es gelten die gemeinsamen Ersatzfrequenzen aus config.jsonc.

### Für Missionsbauer

Die Lua-Namen heißen jetzt `DCSTC`, `DCSTC_CONFIG` und `DCSTC_OPTIONS` (vorher `DCSATC`, `DCSATC_CONFIG`, `DCSATC_OPTIONS`); die alten Namen funktionieren in bestehenden Missionen weiter.

Eine Mission kann DCS Theatre Control sprechen lassen: eine Küstenwache, ein Schiff, eine Bodentruppe, eine geskriptete Warnung. DCS Theatre Control spricht den Funkspruch einmal über SRS auf der angegebenen Frequenz mit der gewählten Stimme und zeigt den Text im Spiel.

Im Missionseditor einen Trigger vom Typ **ONCE** mit der Bedingung **TIME MORE** 10 (Sekunden) und der Aktion **DO SCRIPT** anlegen:

```lua
if DCSTC then
  DCSTC.say{ text = "Batumi Coast Guard, vessel on your left, stay clear of the harbour.",
              freq = 251.0, from = "Batumi Coast Guard", voice = "bryce", side = 2 }
end
```

- `if DCSTC then ... end` lässt die Mission auf einem PC oder Server ohne DCS Theatre Control einfach weiterlaufen.
- Die Verzögerung ist wichtig: DCS Theatre Control startet etwa eine Sekunde nach der Mission, frühere Aufrufe werden ignoriert.
- Es funktioniert auf dem PC oder Server, auf dem DCS Theatre Control läuft (Mission-Host).

| Feld | Bedeutung |
|---|---|
| `text` | was gesagt wird, Pflicht, höchstens 500 Zeichen |
| `freq` | Frequenz in MHz (30 bis 400), Pflicht |
| `from` | Stationsname für den Text im Spiel, Standard `Radio` |
| `voice` | eine installierte Stimme, der Kurzname genügt (`bryce`, `joe`, `ryan`, `ljspeech`, `alan`); ohne Angabe wählt DCS Theatre Control eine |
| `side` | `1` Rot oder `2` Blau: nur diese Koalition sieht den Text; ohne Angabe alle auf der Frequenz |
| `group` | Gruppenname (oder Gruppen-ID): nur diese Gruppe sieht den Text |
| `fx` | `"radio"` (Standard, mit Funkklang), `"none"` (klar), `"intercom"` (nur die Piloten von `group` oder `side` hören es im Cockpit; `freq` ist Pflicht, wird aber nicht benutzt) |

Ungültige Angaben (Text oder Frequenz fehlt, Text zu lang, unbekannte Gruppe) werden übersprungen, `dcs.log` bekommt eine Zeile mit `DCS Theatre Control: say verworfen`; die Mission läuft unverändert weiter. Stimmen aus deinem ElevenLabs-Konto gelten nur über die Stimmentabelle in den Einstellungen, nicht per Name hier.

#### Auftragszonen für die Auftragsstation (OCS)

Jeder Auftrag der [Auftragsstation](#auftragsstation-ocs) ist eine Triggerzone (Kreis oder Viereck; ein Viereck zählt als der Kreis darum). Ein Skript braucht es nicht.

- **Name:** `TASK <Typ> <Name>`, zum Beispiel `TASK CAS Alpha`, `TASK SEAD Gori red`, `TASK_CAP_North_blue`. Typen: `CAP`, `CAS`, `SEAD`, `STRIKE`, `RECON`, `CSAR`. Eine Zone mit anderem Typ wird übergangen. `red` oder `blue` irgendwo im Namen beschränkt den Auftrag auf diese Seite, ohne das können ihn beide Seiten bekommen. Ohne Namen heißen die Zonen je Typ Alpha, Bravo …
- **Eigenschaften** (Mission Editor, Zone → Properties, Schlüssel und Wert):

| Schlüssel | Wert |
|---|---|
| `brief` (auch `briefing`, `description`) | Kurzbriefing, nach dem Auftragsnamen gesprochen, zum Beispiel `Support troops in contact near Gori` (englisch, die Stimme spricht Englisch) |
| `objective1`, `objective2` … | Ziele, in der Reihenfolge der Schlüssel gesprochen |
| `flag` | Ein Missions-Flag, das den Auftrag anschaltet: solange das Flag 0 ist (auch beim Missionsstart, bevor ein Trigger es setzt), wird der Auftrag nicht vergeben, und ein Pilot darauf hört „task cancelled“. Ohne diesen Schlüssel ist der Auftrag immer aktiv. |
| `doneflag` | Ein Missions-Flag, das DCS Theatre Control auf 1 setzt, wenn ein Pilot den Auftrag als erledigt meldet. Für eigene Trigger (nächste Phase, Meldung, das `flag` des nächsten Auftrags setzen). |

- **Zählen:** alle 2 Sekunden zählt das Missionsskript die lebenden Bodeneinheiten und Statics jeder Seite in jeder Auftragszone. Daraus kommen das „three enemy ground targets reported“ im Briefing, die Wirkungszahl bei „task complete“ und der Hinweis „no further targets“. Bei SEAD zählen zusätzlich die feindlichen SAM-Stellungen, die die App kennt. Einheiten beider Seiten in einer Zone werden getrennt gezählt, eine Auftragszone über einer Frontlinie funktioniert also für beide Seiten.
- **Erledigt** ist ein Auftrag durch die Meldung des Piloten. DCS Theatre Control entscheidet nicht, ob er erfüllt wurde, es setzt nur das `doneflag`.
- **Auftragsgebiet zur Laufzeit verschieben:** Ein Missions- oder Spielleiter-Skript kann `DCSTC.setTaskPosition("CAS", "Alpha", side, x, z, radius)` aufrufen (side 1 rot, 2 blau, `nil` beliebig; Radius optional, Meter; x/z Kartenkoordinaten wie bei `trigger.misc.getZone`). Es gibt `true` zurück, wenn der Auftrag gefunden wurde. Piloten bekommen ab der nächsten Auftragsvergabe die neue Position.
- **Erledigten Auftrag wiederverwenden:** sein `flag` für mindestens 5 Sekunden auf 0 und dann wieder auf 1 setzen (etwa nach dem Verschieben und neuen Zielen). Dann ist der Auftrag für alle wieder offen. Das `doneflag` setzt du selbst zurück, wenn deine Trigger es nutzen. Die Mission meldet ihre Aufträge alle 2 Sekunden, ein kürzeres Aus kann daher untergehen.

#### Optionen nur für diese Mission

Eine Mission kann eigene DCS-Theatre-Control-Einstellungen mitbringen, damit der Serverbetreiber `config.jsonc` nicht pro Mission anpassen muss. Sie gelten zusätzlich zur `config.jsonc`, solange diese Mission läuft; mit ihrem Ende oder dem Start einer anderen sind sie weg, die Datei auf der Platte wird nie verändert. Nimm einen Trigger vom Typ **ONCE** (beliebige Zeit, vor oder nach dem Start von DCS Theatre Control) mit der Aktion **DO SCRIPT**. Gesetzt wird die eigene Variable `DCSTC_CONFIG`; lege `DCSTC` nicht selbst an, sonst startet DCS Theatre Control nicht.

```lua
DCSTC_CONFIG = {
  Frequencies = { AWACS = 252.5, Tanker = 256.0 },
  CenterSectors = {
    { Name = "Magic", Freq = 262.5, Lat = 42.2, Lon = 42.7, RadiusNm = 250, Side = "blue", Gci = true },
  },
  Notams = { Kutaisi = { "runway 07 closed", "bird activity" } },
}
```

| Schlüssel | Bedeutung |
|---|---|
| `Frequencies` | ändert Einträge der Tabelle `Frequencies` aus `config.jsonc` (`AWACS`, `Tanker`, `Center`, `JTAC`, ...), 30 bis 400 MHz; unbekannte Namen werden ignoriert |
| `CenterSectors` | zusätzliche Center- oder GCI/CRC-Stationen, gleiche Felder wie `CenterSectors` in `config.jsonc` (`Name`, `Freq`, `Lat`/`Lon` oder `X`/`Z`, `RadiusNm`, `Side` `blue`/`red`, `Gci`), höchstens 20 |
| `Notams` | NOTAM-Zeilen je Platz, wie die Option `Notams` in `config.jsonc`, höchstens 10 je Platz |
| `CarrierOps`, `CarrierWindowStart`, `CarrierWindowLength`, `CarrierCycle` | Träger-Recovery für diese Mission: `"flex"` oder `"cyclic"` und die Fenster-Minuten, wie in `config.jsonc` (siehe [Recovery-Fenster](#recovery-fenster-cyclic-ops)) |
| `FlightPlans` | Flugpläne dieser Mission, im selben Format wie `flightplans.jsonc` (`callsigns`, `flightplans`, `points`); sie gewinnen gegen gleichnamige Pläne der Datei (siehe [Flugpläne](#flugpläne-flightplansjsonc)) |

Alles andere wird ignoriert, mit einer Zeile in `dcs.log` (`DCS Theatre Control: DCSTC_CONFIG ignored: ...`); falsche Typen oder Werte lassen nur diesen Eintrag weg. Die Änderung wird einmal gesendet, wenn `DCSTC_CONFIG` erscheint oder sich ändert (Prüfung alle 5 Sekunden). Das DCS-Theatre-Control-Log zeigt in einer Zeile mit `[Mission] options from the mission:`, was übernommen wurde. Eine so gesetzte Frequenz wird von den Lotsen genannt und genutzt; eine neue SRS-Frequenz wird aber erst nach einem Neustart von DCS Theatre Control mitgehört, nimm daher möglichst Frequenzen, auf denen DCS Theatre Control schon hört.

#### Sprachdateien für den Missionseditor

Für feste Durchsagen, die auch ohne DCS Theatre Control laufen (Aktion „Sound to coalition“ oder „Transmit message“), erzeugst du eine Audiodatei mit den DCS-Theatre-Control-Stimmen: Einstellungsfenster, Seite **Stimmen**, Gruppe *Sprachdatei für den Missionseditor*. Text eingeben, Stimme wählen, Funkklang an oder aus und **Als .ogg speichern**. Die Datei fügst du im Missionseditor bei *Sound to ...* oder *Transmit message* hinzu (sie liegt dann in der .miz).

Für viele Dateien auf einmal **Stapel aus Textdatei**. Die Textdatei hat eine Zeile je Datei, `datei;stimme;text`; leere Zeilen und Zeilen mit `#` am Anfang werden übersprungen. Danach wählst du einen Ordner; gleichnamige Dateien darin werden ersetzt.

```
coast1;bryce;Batumi Coast Guard, vessel on your left, stay clear of the harbour.
coast2;joe;Batumi Coast Guard, harbour is closed until further notice.
```

Welche Stimmen in eine Missionsdatei dürfen, hängt von ihrer Lizenz ab. Live über SRS sprechen ist davon nicht betroffen, dort geht jede Stimme.

| Stimme | Lizenz | In einer Missionsdatei |
|---|---|---|
| joe | CC0 | ja |
| bryce | Public Domain | ja |
| ljspeech | Public Domain (LJ Speech) | ja |
| ryan | CC BY-NC-SA 4.0 (RyanSpeech) | nur nicht kommerziell, Namensnennung „RyanSpeech“, unter derselben Lizenz weitergeben; das Fenster zeigt diesen Hinweis |
| alan | alle Rechte vorbehalten (Mycroft AI), nicht für kommerzielle Nutzung | wird nicht angeboten |
| ElevenLabs-Stimmen | Bedingungen deines ElevenLabs-Kontos | wird nicht angeboten |

## Anhang: Einstellungen, Logs und Fehlersuche

### Das Einstellungsfenster

Öffnen über **Startmenü → DCS Theatre Control → Einstellungen** oder **Funkrad → Allgemein → Einstellungen**. **Speichern** schreibt deine Änderungen in `config.jsonc` und behält die Kommentare der Datei. Im Fenster speichert `Enter`, `Esc` bricht ab. Mit `*` markierte Felder gelten ab dem nächsten Start von DCS Theatre Control, alle anderen schon während es läuft.

Links wählst du die Seite: Allgemein, Stimmen, Funk & Verkehr, AWACS, Frequenzen, Tasten & Funkrad, SRS, Module, Erweitert, Danke (die Unterstützer von DCS Theatre Control). Das Suchfeld darüber springt zur Seite mit dem gesuchten Feld und hebt es hervor.

| Feld | Werte | config.jsonc-Schlüssel |
|---|---|---|
| **Eigenes Rufzeichen** | Leer = Rufzeichen aus dem DCS-Slot. Sonst Name und zwei Ziffern, etwa `Viper 1-1` (`viper11` wird angenommen und vereinheitlicht). | `MyCallsign` |
| **Rufzeichen aus dem Unitnamen der Mission** | Aus = DCS-Rufzeichen. An = Unitname, wenn er wie ein Rufzeichen aussieht (`VICTORY 9-1` wird „Victory 9-1“), sonst DCS-Rufzeichen. | `CallsignFromUnit` |
| **Rufzeichen aus dem DCS-Spielernamen** | An = Teil des Spielernamens vor dem Strich (oder ganzer Name), wenn er wie ein Rufzeichen aussieht (`GUARDIAN 1-1 \| Christian` wird „Guardian 1-1“), vor dem Unitnamen. | `CallsignFromPlayer` |
| **Sprache der Oberfläche** `*` | Deutsch / English. Schaltet auch die Sprache des F10-Menüs um. | (Sprachdatei) |
| **Lautstärke Lotsen** | 0–100 %, in 5er-Schritten | `Volume` |
| **Sprechtempo** (1 = normal, größer = langsamer) | 0,70–1,50 | `SpeechRate` |
| **Pause zwischen Funksprüchen** | 0–5 s | `ReplyPause` |
| **Funkklang** | aus / klassisch / realistisch / stark / extrem | `RadioFx`, `RadioFxStyle` |
| **Funksprüche auch als Text im Spiel** | an/aus | `RadioText` |
| **Hinweise von DCS Theatre Control als Text im Spiel** | an/aus. Aus: Hinweise, Fehlermeldungen, Landebewertung und Verstöße erscheinen nicht mehr im Bild (für VR ohne Text im Sichtfeld). Sie stehen weiter in `atc-log.txt` und im Debriefing. | `HintText` |
| **Pilotenstimme (spricht eigene Anfragen vor)** | Stimme wählen oder *aus*. Aus setzt die Pilotenstimme auf leer. | `PilotVoice` |
| **ElevenLabs (optional)** | API-Schlüssel, **Verbinden** (lädt Stimmen und Kontingent), Kontingentanzeige, je Rolle eine Stimme oder *Piper (wie oben)* mit ▶ Probe. | `ElevenLabsKey`, `ElevenVoices` |
| **Tempo** je Rolle in der ElevenLabs-Stimmentabelle (1 = normal, größer = schneller) | 0,80–1,50 | `ElevenVoices` (`"id@1.3"`) |
| **AWACS-Picture als Bullseye (statt BRAA)** | an/aus | `AwacsBullseye` |
| **AWACS meldet neue Gruppen bis** | 40–200 NM | `AwacsNewGroupNm` |
| **KI-Verkehr funkt hörbar mit** | an/aus | `AiChatter` |
| **KI-Flüge im Gefecht** | voll / taktisch / aus | `AiFlightComms` |
| **ATIS-Dauersendung** | an/aus | `Atis` |
| **Lotsen senden mit Standort (SRS-Reichweite und Sichtlinie)** | an/aus | `StationPositions` |
| **Transponder prüfen (Code, Ident, Mode 4, über SRS)** | an/aus | `IffCheck` |
| **Zufällige NOTAMs (ILS aus, Bahn gesperrt, Vogelschlag)** | an/aus | `RandomNotams` |
| **Luftraum überwachen (Kontrollzonen, Verstöße, Debriefing)** | an/aus | `AirspaceWatch` |
| **Debug-Log für Fehlerberichte (atc-debug.txt)** | an/aus | `DebugLog` |
| **Diagnose-Zip erstellen …** | Knopf | legt `DCS-Theatre-Control-diagnostics-<Datum>-<Uhrzeit>.zip` auf den Desktop (siehe Fehlerbericht unten) |
| **Installationsbericht erstellen …** | Knopf | Erstellt eine Textdatei mit DCS-Theatre-Control-Version, Windows-Version, Zeitpunkt und dem Installationsstatus der mitgelieferten Sprachkomponenten. |
| **Problem melden …** | Knopf | Erstellt die Diagnose-Zip, zeigt sie im Explorer und öffnet das Formular für den Fehlerbericht auf GitHub, vorausgefüllt mit Version, Karte, Flugzeug und der Uhrzeit deiner letzten Log-Markierung. Die Zip hängst du dort selbst an. |
| **Funk-Selbsttest starten** | Knopf | Prüft Mikrofonpegel, lokale Spracherkennung, Erzeugung der Sprachantwort und den lokalen SRS-Port. |
| **Bahnbefeuerung (nachts)** | stumm / mit DCS-Lotse (hörbar) / aus. Gilt ab dem nächsten Start. | `RunwayLights` |
| **Höhenmesser-Einstellung** | automatisch (nach Flugzeugtyp) / hPa (QNH) / inHg (altimeter) | `AltimeterUnit` |
| **Funkrad im Spiel (VR)** | Text automatisch (wenn DCS im VR-Modus) / Text immer / aus / Rad als Bild (Test) | `WheelInGame` |
| **Monitor für das Funkrad** | automatisch (Mitte des DCS-Fensters, bei DCS über mehreren Monitoren auf einem davon) / einer der angeschlossenen Monitore | `WheelScreen` |
| **Feste Nummern im Funkrad** | An: Die oberste Ebene zeigt immer alle Einträge der gewählten Module in derselben Reihenfolge (etwa für VoiceAttack). Nicht benutzte Module abwählen, damit alles auf die Tasten 1-9 passt. | `WheelFixed` |
| **Mikrofon (nur ohne SRS)** `*` | Windows-Standard oder ein bestimmtes Gerät | `MicName` |
| **SRS-Ordner** `*` | Der Pfad, mit „…“ zum Durchsuchen. Geprüft wird auf `ExternalAudio\DCS-SR-ExternalAudio.exe`. | `SrsPath` |
| **Tasten festlegen …** | Öffnet die Tastenabfrage (Funkrad, HOTAS, Sprechtaste). | `WheelKey`, `PttKey`, … |
| **Module** | Ein Kästchen pro Modul, wie im [Setup](#module-wählen). Das F10-Menü ändert sich ab der nächsten Mission. | (`modules.txt`, `DcsTheatreControlModules.txt`) |
| **DCS Theatre Control aktiv** | an/aus. Aus: DCS Theatre Control startet ab der nächsten Mission nicht mehr, ohne Deinstallieren. Kein Funkrad, kein F10-Menü, der KI-Funk von DCS läuft wie ohne DCS Theatre Control. Wieder an: Haken setzen. DCS bleibt sauber: Hook, Skripte (mit deiner `DcsTheatreControlOptions.lua`) und die Export.lua-Zeile wandern in den Ordner `dcs-off` des Programms, die Zeile in MissionScripting.lua und autoexec.lua kommt heraus (Admin-Abfrage). Wieder an: Haken setzen; alles kommt zurück (wieder mit Admin-Abfrage). Eine neue Version zu installieren schaltet ebenfalls wieder an. | (`DcsTheatreControlOff.txt`) |

| **Kneeboard-Seiten bei Missionsstart schreiben** `*` | an/aus | `KneeboardPages` |
| **Kontrollzonen, Meldepunkte und Routen auf die F10-Karte zeichnen** `*` | an/aus | `F10Drawings` |
| **Update** | Zeigt die installierte Version. *Nach Updates suchen* fragt GitHub nach dem neuesten Release. Gibt es ein neueres, wird der Knopf zu *Jetzt aktualisieren*: lädt das Update, prüft Größe und Prüfsumme, führt das Setup aus und öffnet dieses Fenster wieder. Geladen wird nur das Programm (rund 75 MB), wenn Sprachmodell, Stimmen und Werkzeuge auf deinem PC die des neuen Release sind, sonst das volle Release (rund 850 MB); das Fenster zeigt die Größe. Nicht, solange DCS läuft. `config.jsonc` und Tasten bleiben erhalten. | |
| **Beim Start nach einer neuen Version suchen** | an/aus. An: eine Anfrage an GitHub beim Start von DCS Theatre Control und beim Öffnen dieses Fensters. Eine neuere Version wird nur gemeldet (Zeile im Log, dieses Fenster), geladen wird nichts ohne den Knopf. | `UpdateCheck` |
| **Stimme je Station** `*` | Je Station: *Zufällig* (bei jedem Start eine der installierten Stimmen, ohne die Pilotenstimme) oder eine feste Stimme aus dem Ordner `models` mit Tonhöhe (1.00 = unverändert, kleiner = tiefer). Mit einer zweiten Stimme wechseln sich die Plätze ab. Der Knopf rechts spricht eine Probe über die PC-Lautsprecher. *Alle zufällig* und *Standard* setzen alle Zeilen. Drei und mehr Stimmen aus der Datei bleiben ein Textfeld. | `Voices` |
| **KI-Funk nur im Umkreis eigener Spieler** | 10–200 NM | `AiFlightRadiusNm` |
| **Eigene KI-Wingmen funken mit** | an/aus | `AiOwnWingmen` |
| **Tanker führt selbst zum Join** | an/aus | `TankerVectors` |
| **KI-Jäger fliegen die AWACS-Zuweisung** | an/aus. Aus: nur Funk. | `AiFollowAwacs` |
| **Funktionsfrequenzen in MHz** `*` | Je Station eine Frequenz, 30–400 MHz | `Frequencies` |
| **Modulation** `*`, **SRS-Seite für Stationen ohne eigene Seite** `*` | AM / FM, blau / rot | `Modulation`, `Coalition` |
| **frequencies.jsonc …** | Öffnet die Datei mit den eigenen Frequenzen je Platz. | (`frequencies.jsonc`) |
| **Größe des Funkrads** `*` | 25–95 % der Fensterhöhe | `WheelSize` |
| **Über SRS auf der Lotsen-Frequenz sprechen** `*`, **SRS-Client beim Start verbinden** `*` | an/aus | `SrsListen`, `SrsAutoConnect` |
| **Spracherkennung** `*` | Grafikkarte an/aus, API-Adresse, API-Schlüssel, API-Modell | `AsrGpu`, `AsrApiUrl`, `AsrApiKey`, `AsrApiModel` |
| **Lagekarte im Browser** `*` | Port (0 = aus), auch aus dem Netzwerk an/aus | `MapPort`, `MapLan` |

Auf der Seite *Erweitert* öffnet **config.jsonc …** die Datei im Editor. Nur dort stehen Center-Namen und -Sektoren, eigene NOTAMs, die ATIS-Frequenz je Platz und der On-speed-AoA.

### config.jsonc-Referenz

Die Datei liegt im Installationsordner: `%LOCALAPPDATA%\Programs\DCS Theatre Control\config.jsonc`.

- **Format.** JSON, `//`-Kommentare erlaubt.
- **Updates.** Setup überschreibt eine vorhandene `config.jsonc` nie, deine Werte überleben Updates.
- **Fehlende Schlüssel** nehmen die Standardwerte unten.
- **Wann Änderungen gelten.** DCS Theatre Control merkt, wenn die Datei im laufenden Betrieb gespeichert wird. Was das Einstellungsfenster nicht mit `*` markiert, gilt sofort (außer `RunwayLights`). Tasten, Joystick-Knöpfe, Mikrofon, SRS und die Frequenzen unter `Frequencies` gelten ab dem nächsten Start.

**Tasten und Funkrad**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `PttKey` | `163` (rechte Strg) | Sprechtaste als Windows-Virtual-Key-Code, etwa 165 = rechte Alt, 161 = rechte Umschalt, 112–123 = F1–F12. Nur ohne SRS-Verbindung. |
| `PttJoystick` | `-1` (aus) | Joystick-ID für die Sprechtaste. Herausfinden mit `DcsTheatreControl.exe --buttons` oder **Tasten festlegen**. |
| `PttButton` | `1` | Knopfnummer an diesem Joystick. |
| `WheelKey` | `222` (`'` US / `Ä` deutsch) | Öffnet und schließt das Funkrad. `0` = keine Taste. |
| `WheelJoystick` | `-1` (aus) | Joystick-ID für den Rad-Knopf. Ist sie gesetzt, bedient der Hat das Rad. |
| `WheelButton` | `1` | Knopfnummer, die das Rad öffnet. |
| `WheelSize` | `0.45` | Radgröße als Anteil der DCS-Fensterhöhe (0,25–0,95). `+`/`-` im offenen Rad ändern und speichern sie. |
| `WheelScreen` | `""` | Monitor für das Rad, zum Beispiel `"DISPLAY2"` (Auswahl im Einstellungsfenster). `""` = Mitte des DCS-Fensters; liegt DCS über mehreren Monitoren, auf dem mittleren, sonst auf dem Hauptmonitor. Gilt nicht für das Rad im Spiel (`WheelInGame`). |
| `WheelInGame` | `"auto"` | Rad zusätzlich als Text im Spiel: `"auto"`, wenn DCS in VR läuft (VR-Option oder `--force_enable_VR`), `"on"`, `"off"`. `"window"` = stattdessen das Rad als Bild in einem DCS-Fenster (Test). |
| `WheelFixed` | `false` | `true` = die oberste Ebene des Funkrads zeigt immer alle Einträge der gewählten Module in fester Reihenfolge, ohne Filter nach Flugphase oder Anwesenheit von AWACS, Tanker, JTAC, Träger, Schießplatz oder Center; Ground ist also immer Taste 1. Bleiben mehr als 9, bleiben Notfall und Allgemein hinten und Einträge aus der Mitte entfallen, deshalb nicht benutzte Module abwählen. Untermenüs bleiben; in Allgemein ist Debriefing / Log immer Taste 7. |
| `CommsKey` | `43` (`\` US / `#` deutsch) | Deine DCS-Taste für das **Kommunikationsmenü** als Scancode. DCS Theatre Control drückt sie, um das DCS-Tankermenü (Korb/Boom) zu öffnen und in Dämmerung, Nacht oder schlechter Sicht die Bahnbefeuerung anzufordern. `0` = aus. |
| `MicName` | `""` | Teil des Mikrofonnamens, etwa `"FDUCE"`. Leer = Windows-Standard. Nur ohne SRS. |

**Rufzeichen und Modus**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `Callsign` | `"Enfield 1-1"` | Nur ohne Missionsdaten oder für einen Slot ohne westliches Rufzeichen. Normalerweise kommt das Rufzeichen aus deinem DCS-Slot. |
| `MyCallsign` | `""` | Eigenes Rufzeichen statt des Slot-Rufzeichens. `""` = aus DCS. |
| `CallsignFromUnit` | `false` | Rufzeichen aus dem Unitnamen der Mission (`VICTORY 9-1`, `WOLF-2-1`) statt aus dem DCS-Slot. Andere Unitnamen behalten das DCS-Rufzeichen. |
| `CallsignFromPlayer` | `false` | Rufzeichen aus dem DCS-Spielernamen: Teil vor dem Strich (`GUARDIAN 1-1 \| Christian`) oder ganzer Name (`Guardian 9-1`). Leerzeichen um den Strich setzen: DCS entfernt einen Strich ohne Leerzeichen (`WICHITA 5-1 | MONTY` geht, `WICHITA 5-1|MONTY` nicht). Vor `CallsignFromUnit`; `MyCallsign` gilt für den Host zuerst. Andere Namen behalten Unitnamen oder DCS-Rufzeichen. |
| `Mode` | `"host"` | `"client"` = nur Funkrad, Anfragen gehen über DCS an den Host. DCS Theatre Control schaltet von selbst in den Client-Modus, wenn du einem fremden Server beitrittst. |
| `Dedicated` | `false` | Dedicated Server ohne jemanden am PC: kein Rad, keine Tasten, kein Mikrofon, kein SRS-Client. Schaltet sich automatisch ein, wenn `DCS_server.exe` ohne `DCS.exe` läuft. |

**Frequenzen und SRS**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `Frequencies` | `{ "ATIS": 263.5, "Ground": 264.5, "Tower": 265.0, "Approach": 266.5, "Range": 267.5, "Center": 268.5, "RedCrown": 252.5, "AWACS": 251.5, "Tanker": 255.5, "Carrier": 127.5, "JTAC": 133.5, "OCS": 258.5 }` | Stationsfrequenzen in MHz. **ATIS** ist die gemeinsame ATIS-Frequenz. **Range** ist der Range-Lotse. **JTAC** ist die Frequenz eines JTAC oder FAC(A), der in der Mission keine eigene hat. **OCS** ist die [Auftragsstation](#auftragsstation-ocs). **Tanker** ist der Tankerfunk von DCS Theatre Control. **AWACS**, **Carrier** und **RedCrown** gelten nur, wenn die Missionseinheit keine eigene Frequenz hat. **Ground / Tower / Approach** sind Ersatz für Plätze ohne DCS-Frequenzdaten; normalerweise nutzt jeder Platz seine Kartenfrequenz. DCS Theatre Control warnt im Fenster, wenn eine Stationsfrequenz gleich einer Platzfrequenz ist. |
| `AtisFreqs` | `{}` | Eigene ATIS-Frequenz je Platz, etwa `{ "Kutaisi": 262.0 }`. Nicht genannte Plätze nutzen `Frequencies.ATIS`. Gilt nach Neustart. |
| `Pronunciation` | `{}` | Aussprache einzelner Wörter durch die Stimme, z. B. `{ "Ramstein": "Rahm-shtine" }`. Die Stimmen sind englisch, ein deutscher Name wird also so geschrieben, wie ihn ein Englischsprecher lesen würde. Nur ganze Wörter, Groß- und Kleinschreibung egal; der Funktext bleibt wie geschrieben. Gilt für jede Stimme, Piper und ElevenLabs. |
| `CenterNames` | `{}` | Center-Name je Karte, z. B. `{ "Nevada": "Seattle Center", "Caucasus:red": "Rostov Control" }`. Leer = eingebaute Namen (siehe [Center](#center)). |
| `CenterSectors` | `[]` | Mehrere Center-Sektoren je Karte, z. B. `[{ "Name": "Rostov Control", "Freq": 269.0, "Lat": 47.2, "Lon": 39.7, "RadiusNm": 120, "Side": "red" }]`. `Lat`/`Lon` auf jeder Karte, oder `X`/`Z` in Metern. `"Gci": true` macht den Eintrag zum GCI/CRC (Radarlotse wie das AWACS) statt zum Center. Der nächste Mittelpunkt, in dessen Radius du liegst, gilt. |
| `GciStyle` | `"auto"` | Wortlaut der [Abfangführung](#abfangführung): `"nato"`, `"soviet"` (englisch, Meter und Kilometer) oder `"auto"` = sowjetisch für rote Spieler in einer MiG oder Su ohne Datalink. Warbirds hören immer die Kurzform. |
| `OcsName` | `"Bossman"` | Rufzeichen der [Auftragsstation](#auftragsstation-ocs). Es gibt sie nur, wenn die Mission Auftragszonen hat (`TASK CAS Alpha` …); ihre Frequenz ist `"OCS"` unter `Frequencies`. |
| `WeaponZones` | `[]` | [Waffenstatus-Sektoren](#waffenstatus-sektoren), z. B. `[{ "Name": "Batumi", "Status": "hold", "Lat": 41.6, "Lon": 41.6, "RadiusNm": 20, "Side": "blue" }]`; `Status` free, tight oder hold, statt `Lat`/`Lon` auch `X`/`Z` in Metern, `RadiusNm` optional (Standard 20), `Side` blue, red oder leer. |
| `Qra` | `[]` | Alarmplätze für Alarmstarts, z. B. `[{ "Field": "Kutaisi", "Side": "blue", "RangeNm": 80 }]`: Spieler dieser Seite, die an dem Platz stehen, werden alarmiert, wenn ein Feind in `RangeNm` (optional, Standard 80) kommt. Modul GCI / Bodenradar, siehe [Alarmstart](#alarmstart-quick-reaction-alert). |
| `Modulation` | `"AM"` | Modulation aller DCS-Theatre-Control-Sendungen. 30-88 und 156-174 MHz sind immer FM. |
| `Coalition` | `2` | SRS-Seite (1 rot, 2 blau) für Stationen ohne eigene Seite. Plätze, AWACS, Tanker und KI nutzen ihre eigene Seite. |
| `SrsPath` | `"C:\\Program Files\\DCS-SimpleRadio-Standalone"` | SRS-Ordner. Stimmt er nicht, nimmt DCS Theatre Control den Registry-Eintrag oder das laufende SRS. |
| `SrsListen` | `true` | Sprüche aller Spieler über SRS hören. Mit SRS-Verbindung wird deine eigene Sprechtaste ignoriert. |
| `SrsAutoConnect` | `true` | Einen noch nicht verbundenen SRS-Client automatisch mit dem lokalen SRS-Server verbinden. |
| `SrsStart` | `true` | SRS-Server und -Client starten, wenn sie nicht laufen. `false`: DCS Theatre Control startet keinen von beiden, für einen Server, dessen SRS du selbst startest. |
| `TelemetryPort` | `18500` | Lokaler UDP-Port für die Daten deines Flugzeugs. Das Export-Skript sendet an 18500, also so lassen. |

Eigene Frequenzen je Platz und Lotse stehen nicht in `config.jsonc`, sondern in der eigenen Datei `frequencies.jsonc`; sie gelten sofort nach dem Speichern. Siehe [Eigene Frequenzen je Platz](#eigene-frequenzen-je-platz).

**Stimmen und Klang**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `Voices` | Wie installiert: Tower `"en_US-ryan-medium\|en_US-ljspeech-medium"`, Ground `"en_US-bryce-medium"`, Approach `"en_US-ryan-medium@1.05"`, ATIS `"en_US-ryan-medium@0.94"`, Range `"en_US-ryan-medium@1.06"`, AWACS `"en_GB-alan-medium\|en_US-ljspeech-medium"`, Tanker `"en_US-bryce-medium"`, Crew `"en_US-ryan-medium"`. Carrier (automatisch ergänzt) `"en_US-ryan-medium@0.97\|en_GB-alan-medium@1.02"` | Piper-Stimme je Lotse aus dem Ordner `models`. `@0.9` = tiefer. Mehrere Stimmen mit `\|` getrennt: jeder Platz bzw. jede Station bekommt eine davon. Mehr Stimmen: huggingface.co/rhasspy/piper-voices. |
| `PilotVoice` | `"en_US-joe-medium"` | Spricht deine Rad- und F10-Anfragen vor der Antwort. `""` = aus. |
| `ElevenLabsKey` | `""` | Dein eigener ElevenLabs-API-Schlüssel (Rechte Text to Speech, Voices lesen, User lesen). Leer = nur Piper. Wird aus Diagnose-Zip und Logs entfernt. |
| `ElevenVoices` | `{}` | Rolle → ElevenLabs-Stimmen-ID, etwa `{"Tower": "idA\|idB"}`. Mit `\|` behält jede Station eine. Fehlt die Rolle, gilt die Piper-Stimme aus `Voices`. |
| `RadioFx` | `true` | Funkklang an/aus. |
| `RadioFxStyle` | `"realistic"` | Funkklang: `classic`, `realistic`, `strong`, `extreme`. |
| `RadioFxBand` | `[300, 2700]` | Band des Funkklangs in Hz `[untere, obere Grenze]`, je zwei Filterstufen. Untere 100–1000, obere 1500–5000, sonst gilt der Standard. Breiter = klarer, schmaler = mehr Funkgerät. |
| `RadioFxRatio` | `6` | Kompressor-Verhältnis des Funkklangs (1 = aus, höher = härter). Gefechtssprüche bleiben bei 1:3. |
| `RadioText` | `true` | Funksprüche auch als DCS-Text im Bild. `false` = nur Stimme. |
| `HintText` | `true` | Hinweise von DCS Theatre Control (Hinweise, Fehler, Landebewertung, Verstöße) als DCS-Text im Bild. `false` = nur in `atc-log.txt` und im Debriefing. |
| `Volume` | `0.6` | Lautstärke der Lotsen in SRS (0–1). |
| `ElevenLabsSpeed` | `1.1` | Standard-Tempo für ElevenLabs-Stimmen ohne eigenes `@Tempo` in `ElevenVoices`: 1 = normal, größer = schneller (unabhängig von `SpeechRate`). |
| `SpeechRate` | `0.85` | Sprechtempo: 1 = Piper-Standard, kleiner = schneller. |
| `ReplyPause` | `1.5` | Sekunden zwischen zwei Sprüchen auf derselben Frequenz. |

**Verkehr, AWACS, Tanker, Träger**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `AiChatter` | `true` | KI-Flüge der Mission funken hörbar mit dem Platz (Anfrage, Antwort, Readback). |
| `AiFlightComms` | `"voll"` | KI-Flüge im Gefecht: `"voll"` (alles: Fox, Splash, Tally …), `"taktisch"` (nur fox, engaged, timeout, out, splash, trashed, bingo, defending, merged, down und Guard-Sprüche), `"aus"`. |
| `AiFlightRadiusNm` | `60` | KI-Gefechtsfunk nur von Flügen in diesem Abstand zu einem Spieler derselben Seite. |
| `AiOwnWingmen` | `false` | Auch deine eigenen KI-Rottenflieger funken. DCS vertont sie schon. |
| `AiFollowAwacs` | `true` | Eigene KI-Jäger fliegen die Gruppe an, auf die das AWACS sie ansetzt. Das AWACS weicht Bedrohungen aus. `false`: die KI fliegt ihre Mission, der Funk folgt ihr. |
| `AwacsBullseye` | `true` | Picture und Updates an alle im Bullseye-Format; `false` = alles BRAA von dir. |
| `AwacsBraaTypes` | `[]` | Flugzeugtypen (Anfang des DCS-Typnamens, z. B. `["F-4E", "F-5E"]`, Groß-/Kleinschreibung egal; `*` steht für beliebige Zeichen, `"F-14*"` oder `"F-14A*"`; `!` davor schließt einen Typ aus, `["F-14*", "!F-14B"]`), deren Pilot Picture und Antworten des AWACS in BRAA von ihm statt im Bullseye bekommt. Lage-Updates an alle bleiben Bullseye. |
| `AwacsNewGroupNm` | `200` | AWACS meldet neue Gruppen (und „picture clean“) bis zu dieser Entfernung, 40–200 NM. |
| `JtacKeypad` | `false` | `true` = der JTAC gibt Zeile 6 für jedes Flugzeug als 1-km-Gitterquadrat mit Keypad (*„grid three seven tango, golf hotel, two six, two one, keypad seven“*). Das Keypad teilt das Quadrat in neun Felder wie ein Ziffernblock: 7 8 9 im Norden, 1 2 3 im Süden. |
| `JtacMarkOffsetM` | `100` | Rauch- und WP-Markierungen landen so viele Meter neben dem Ziel, der JTAC nennt Richtung und Entfernung vom Rauch zum Ziel. `0` = Rauch direkt auf dem Ziel. |
| `TankerVectors` | `false` | `true` = der Tanker führt dich selbst zum Join (Kurs, Entfernung, Höhe), bis du „visual“ meldest. `false` = nur die erste Peilung, Vektoren vom AWACS oder auf „request vector“. |
| `CarrierOps` | `"flex"` | Träger-Recovery: `"flex"` = das Schiff dreht bei Bedarf in den Wind, landen jederzeit; `"cyclic"` = feste Recovery-Fenster (siehe [Recovery-Fenster](#recovery-fenster-cyclic-ops)). Auch im Einstellungsfenster. |
| `CarrierWindowStart` | `30` | Cyclic: Fenster beginnen zu dieser Minute der Missionszeit, gezählt in `CarrierCycle`-Schritten ab Mitternacht. |
| `CarrierWindowLength` | `25` | Cyclic: Fensterlänge in Minuten. |
| `CarrierCycle` | `60` | Cyclic: Minuten von Fenster zu Fenster, z. B. `90`. |
| `CarrierWod` | `{ }` | Wind über Deck in kt je Typ-Präfix, auf den das Schiff fährt, z. B. `{ "F-14": 30 }`; sonst 27 kt (10–40). |
| `OnSpeedAoa` | `{ }` | LSO: On-Speed-Anstellwinkel in Grad je Typ-Präfix für „you're fast/slow“. Ergänzt die eingebauten Werte (FA-18 8.1, F-14 10.4, T-45 8.5, A-4E 8.75, AV8B 10.0) oder ersetzt einen. Andere Typen bekommen keine Fahrt-Rufe. Werte aus der Logzeile `[LSO] AoA im Mittel` ableiten. |

**Platzverhalten und Logs**

| Schlüssel | Standard | Bedeutung |
|---|---|---|
| `Atis` | `true` | ATIS-Dauersendung für Plätze mit einem Spieler innerhalb 40 NM. |
| `MapPort` | `18600` | Port des [Lagebilds im Browser](#lagebild-im-browser), 0 = aus. Gilt nach einem Neustart. |
| `MapLan` | `false` | `true` = das Lagebild lässt sich auch von anderen Geräten im Netz öffnen (Tablet). Gilt nach einem Neustart. |
| `StationPositions` | `true` | Lotsen senden mit Standort (Platz, AWACS, Tanker, JTAC, KI-Flüge). Hat der SRS-Server Sichtlinie oder Reichweite an, hört man sie hinter Gelände oder zu weit weg nicht. Siehe [SRS einrichten](#srs-einrichten). |
| `AssignParkingSpot` | `true` | `false` = Ground nennt nach der Landung nur die Rampe aus der `charts.jsonc` (*„taxi to Ramp West via …“*) und keinen Stellplatz; du parkst darauf, wo du willst. Plätze ohne benannte Rampe bekommen weiter einen Stellplatz. |
| `IffCheck` | `false` | Lotsen prüfen deinen Transponder aus SRS: Code und *„squawk … and ident“* beim Radarkontakt, *„reset transponder“*, Squawk 7600, AWACS *„parrot sour“* ohne Mode 4. Siehe [Transponder (IFF)](#transponder-iff). Squawk 7700 wird auch ohne die Einstellung bemerkt. |
| `RandomNotams` | `false` | Höchstens ein zufälliges NOTAM pro Platz und Tag: ILS außer Betrieb, Parallelbahn gesperrt, Vogelschlaggefahr. Siehe [NOTAMs](#notams). |
| `Notams` | `{}` | Eigene NOTAMs je Platz, zum Beispiel `{ "Kutaisi": ["ILS 25 unserviceable", "runway 07 closed"] }`. Siehe [NOTAMs](#notams). |
| `AirspaceTerms` | `"auto"` | Luftraum-Wortlaut: `"auto"` = FAA-Begriffe („Delta airspace“, der Lotse sagt das Verlassen an) auf Nevada und den Marianas, sonst ICAO-„control zone“; `"faa"`; `"icao"`. Pro Platz: `"airspace"` in der `charts.jsonc`. |
| `AirspaceWatch` | `true` | Kontrollzonen überwachen: Einflug ohne Kontakt wird angesprochen, Verstöße wie ein Start ohne Freigabe werden angesagt („possible pilot deviation“) und fürs Debriefing vermerkt. `false` = nur Sicherheitswarnungen. |
| `RunwayLights` | `"silent"` | Bahnbefeuerung in Dämmerung, Nacht oder schlechter Sicht über das DCS-eigene ATC-Menü: `"silent"` (DCS-Lotse bleibt stumm), `"dcs"` (DCS-Lotse 15 s hörbar), `"off"`. |
| `FinalInterceptNm` | `0` | Approach bringt dich mindestens so viele NM vor der Schwelle (Sichtanflug und Overhead: vor dem Initial-Punkt) auf den Endanflug und übergibt dort an den Tower, für einen längeren Endanflug mit größeren Flugzeugen wie der C-130. `0` = Standard (Abfangpunkt etwa 8-10 NM, Sicht 4 NM vor Initial), höchstens 30. Wo das Gelände es nicht zulässt, bleibt Approach so weit draußen wie möglich. |
| `AltimeterUnit` | `"auto"` | Höhenmessereinstellung in Sprüchen. `"auto"`: westliche Typen „altimeter two niner niner two“ (inHg), andere „QNH one zero one three“ (hPa); die ATIS nennt beides. Oder `"hpa"`, `"inhg"`. |
| `WarbirdCenter` | `false` | WWII-Karten: `true` ergänzt neben Fighter Control einen Streckenlotsen „<Sektor> Control“ (siehe „Warbirds / WWII“). |
| `Warbirds` | `"auto"` | Warbirds-/WWII-Modus je Pilot (siehe „Warbirds / WWII“): `"auto"` (WWII-Karte oder Warbird-Typ), `"on"`, `"off"`. |
| `DebugLog` | `true` | `atc-debug.txt` schreiben. |
| `AsrServer` | `true` | Die Spracherkennung bleibt, solange DCS Theatre Control läuft, in einem Hintergrundprozess geladen (auf der Grafikkarte etwa 1 GB Grafikspeicher) und antwortet in deutlich unter einer Sekunde, ohne das Ruckeln durch Modell-Neuladen bei jedem Funkspruch. Bis sie bereit ist und bei einem Fehler wird der Spruch über den alten Start je Funkspruch erkannt. `false` = immer der alte Start je Funkspruch. |
| `AsrApiUrl` | `""` | Spracherkennung über einen OpenAI-kompatiblen Dienst statt des lokalen Whisper, z. B. `"https://api.openai.com/v1/audio/transcriptions"` oder ein Whisper-Server auf einem anderen PC mit Grafikkarte. `""` = lokal. Fällt der Dienst aus, wird dieser Spruch lokal erkannt; nach drei Fehlern in Folge läuft der Rest der Sitzung lokal. Alles, was auf den abgehörten Frequenzen gesprochen wird, geht an diesen Dienst. |
| `AsrApiKey` | `""` | Schlüssel für `AsrApiUrl` (als `Bearer`). Leer für einen Server ohne Schlüssel. |
| `AsrApiModel` | `"whisper-1"` | Modellname bei `AsrApiUrl`, z. B. `"whisper-1"` oder `"gpt-4o-mini-transcribe"`. |
| `LlmFallback` | `false` | Für Rufe an den Platzlotsen, die DCS Theatre Control nicht versteht: statt „say again“ ordnet ein KI-Modell den Ruf einem Funkrad-Eintrag zu, der gerade passt (dieselbe Liste wie im Funkrad). Über `LlmMinConfidence` läuft der Eintrag genau wie aus dem Funkrad, sonst bleibt es bei „say again“. Das Modell kann keine Freigabe erfinden, es wählt nur aus den vorhandenen Einträgen. Jeder Fall steht als `[LLM]`-Zeile im Log. **Datenschutz:** das Transkript, Platz, Phase und die Einträge gehen an den Anbieter von `LlmApiUrl`. |
| `LlmApiUrl` | `"https://api.openai.com/v1/chat/completions"` | OpenAI-kompatibler Chat-Endpunkt, auch ein eigener Server. |
| `LlmApiKey` | `""` | Schlüssel für `LlmApiUrl`. Leer = der `AsrApiKey`. |
| `LlmModel` | `"gpt-6-luna"` | Modellname. Ein kleines Modell reicht, es läuft nur bei nicht verstandenen Rufen. |
| `LlmMinConfidence` | `0.6` | Mindest-Sicherheit des Modells (0 bis 1). |
| `LlmTimeoutMs` | `3000` | Antwortet das Modell nicht in dieser Zeit (Millisekunden), kommt „say again“. |
| `UpdateCheck` | `true` | Beim Start einmal bei GitHub nach einem neueren Release fragen (nur Hinweis, geladen wird aus dem Einstellungsfenster). `false` für Dedicated Server oder PC ohne Internet. |
| `KneeboardPages` | `true` | Kneeboard-Seiten bei Missionsstart nach `Saved Games\DCS\Kneeboard` (jede Karte, Sprache der Oberfläche), siehe [Kneeboard-Seiten](#kneeboard-seiten). |
| `F10Drawings` | `true` | Kontrollzonen, Meldepunkte und benannte Routen bei Missionsstart auf die F10-Karte zeichnen, siehe [Zeichnungen auf der F10-Karte](#zeichnungen-auf-der-f10-karte). |

**Optionen je Mission.** Bodenpersonal (Tank-/Munitionswagen, Feuerwehr) ist eine Missionsoption, nicht Teil von `config.jsonc`:

- **Im Spiel:** F10 → DCS Theatre Control → Einstellungen.
- **Standard für alle Missionen:** `Saved Games\DCS\Scripts\DcsTheatreControl\DcsTheatreControlOptions.lua` (`crew = false`).
- **Andere Werte für eine Mission:** im Missionseditor einen Trigger „Mission Start“ → DO SCRIPT: `DCSTC_OPTIONS = { crew = true }`.

### Lagebild im Browser

Öffne `http://localhost:18600/` in einem Browser auf dem PC, auf dem DCS Theatre Control läuft, zum Beispiel auf einem zweiten Monitor. Die Karte zeigt die Plätze und den Verkehr bis 150 NM um dein Flugzeug (blau: deine Seite, rot: die andere Seite, grau: unbekannt), mit Höhe und Fahrt. Daneben stehen der Platz, mit dem du arbeitest, mit Phase, Bahn, ATIS-Kennung und Frequenzen, der letzte Funkspruch an dich und die letzten 15 Funksprüche. Die Knöpfe stellen den Bereich zwischen 10 und 100 NM ein. Auf einem Dedicated Server folgt die Karte dem ersten Spieler.

- **Tablet oder anderer PC:** `"MapLan": true` setzen und DCS Theatre Control neu starten. Windows fragt einmal, ob der Netzzugriff erlaubt ist. Dann `http://<Name oder IP des PCs>:18600/` öffnen.
- **Anderer Port oder aus:** `"MapPort"` in der `config.jsonc` (0 = aus). Ist der Port belegt, sagt das DCS-Theatre-Control-Fenster das, und es gibt kein Lagebild.
- Die Seite liest nur. Über sie lässt sich in DCS Theatre Control und in der Mission nichts ändern. In VR gibt es dafür die Kneeboard-Seiten.
- **Verfahrens-Editor:** `http://localhost:18600/chart` schreibt Meldepunkte und Routen für `charts.jsonc`, siehe [Verfahrens-Editor](#verfahrens-editor).
- **Funkrad:** `http://localhost:18600/wheel` zeigt das offene Funkrad als Bild, für einen OpenKneeboard-Tab in VR oder ein Tablet (siehe [Funkrad als Text im Spiel (VR)](#funkrad-als-text-im-spiel-vr)).

### Logdateien

Alle Logs liegen in `%LOCALAPPDATA%\Programs\DCS Theatre Control`:

| Datei | Inhalt |
|---|---|
| `atc-log.txt` | Alles, was das DCS-Theatre-Control-Fenster zeigt, mit Zeitstempel: Funksprüche, erkannte Sprache, Warnungen, ignorierte Config-Einträge. |
| `atc-debug.txt` | Ausführliches Log für Fehlerberichte: Spracherkennung, Platzwahl, Flugphasen, Flugzeugdaten alle 10 s. Nur mit `DebugLog`. Bei 20 MB wird sie zu `atc-debug.old.txt`, belegt also höchstens 2 × 20 MB. |
| `crash-log.txt` | Fehlerdetails bei einem Absturz von DCS Theatre Control. DCS Theatre Control startet sich dann neu, außer es ist in seiner ersten Minute abgestürzt. |

Bei Installationsproblemen findest du unter **Erweitert → Diagnose → Installationsbericht erstellen …** einen kurzen Bericht. Er prüft, ob Whisper, das Whisper-Modell, Piper und das mitgelieferte FFmpeg vorhanden sind. Die Textdatei enthält außerdem die DCS-Theatre-Control-Version, die Windows-Version und den Zeitpunkt.

Wenn der Funk stumm bleibt, wähle **Erweitert → Diagnose → Funk-Selbsttest starten**. Sage während der viersekündigen Aufnahme „Radio check“ ins gewählte Mikrofon. Die Anzeige nennt den Spitzenpegel und die von lokalem Whisper erkannten Wörter. Piper und FFmpeg erzeugen die Testantwort als MP3-Datei ohne Wiedergabe. Der letzte Schritt prüft SRS ExternalAudio und die Erreichbarkeit des lokalen TCP-Ports. Eine laufende Mission oder ein anderer Spieler wird dafür nicht benötigt. Der Test sendet weder Sprache über Funk noch Audio an einen externen Spracherkennungsdienst.

Für eine wiederholbare Prüfung mit einer Datei ersetze das Mikrofon durch eine WAV-Aufnahme mit „Radio check“ (16 kHz, PCM 16 Bit, Mono, bis 30 Sekunden). Starte im DCS-Theatre-Control-Ordner `.\DcsTheatreControl.exe --radio-selftest "C:\Pfad\funkprobe.wav"`. Der Befehl gibt alle Ergebnisse im Terminal aus.

Wenn sich die Einstellungen nicht öffnen lassen, starte PowerShell im DCS-Theatre-Control-Programmordner. `.\DcsTheatreControl.exe --installation-report` zeigt denselben Bericht auch bei einer ungültigen `config.jsonc`.

Bei einem Problem während des Flugs helfen Uhrzeit, Platz, eine kurze Beschreibung und passende Auszüge aus `atc-log.txt` und `atc-debug.txt`. Bei einem Problem mit Vektoren oder dem Weg zur Bahn dazu `airfields.txt` aus dem DCS-Theatre-Control-Ordner, die Dateien `DcsTheatreControl-Terrain-*.txt` aus `%TEMP%` und deine `charts.jsonc`: damit lässt sich der Flug aus deinem Log durch die aktuelle Version noch einmal abspielen (`DcsTheatreControl.exe --replay atc-debug.txt`, die Dateien neben dem Log; listet die Lotsensprüche des Logs neben denen der aktuellen Version).

Einfacher: Unter Erweitert, Diagnose, packt **Diagnose-Zip erstellen …** alles in eine Zip-Datei auf dem Desktop und zeigt sie im Explorer: `atc-log.txt`, `atc-debug.txt`, `config.jsonc`, `frequencies.jsonc`, `flightplans.jsonc`, `modules.txt`, alle `charts*.jsonc` (auch aus `charts\`), die Kartenordner (`maps\`) und `info.txt` mit Version, Windows und Uhrzeit. Die API-Schlüssel (`AsrApiKey`, `ElevenLabsKey`) fehlen in der Kopie, die Datei auf der Platte bleibt unverändert. Die Logs enthalten Rufzeichen und das, was auf dem Funk gesagt wurde; prüfe die Zip, bevor du sie weitergibst. Ist ein Log größer als 20 MB, steht nur sein Ende darin. Auch das Debug-Log enthält den API-Schlüssel nicht mehr; ältere Logs werden beim nächsten Start bereinigt. Wer einen `atc-debug.txt` gepostet hat, während ein Schlüssel eingetragen war, sollte diesen Schlüssel ersetzen.

Am schnellsten: **Problem melden …** (an derselben Stelle) erstellt diese Zip, zeigt sie im Explorer und öffnet das Formular für den Fehlerbericht auf GitHub, in dem Version, Karte, Flugzeug und die Uhrzeit deiner letzten Log-Markierung schon eingetragen sind. Du ziehst nur noch die Zip ins Formular und beschreibst, was passiert ist. Ohne GitHub-Konto schick dieselbe Zip im Forum oder über Discord.

Den Moment markieren: Geht im Flug etwas schief, wähle im Funkrad oder in F10 **Allgemein → Debriefing / Log → Log markieren**. DCS Theatre Control schreibt eine `[MARK]`-Zeile mit Uhrzeit, Position, Höhe, Phase beim Lotsen und den letzten drei Funksprüchen in `atc-log.txt` und zeigt dir die Uhrzeit. Die Markierungen des Laufs stehen auch in `info.txt` in der Zip.

`atc-log.txt` beginnt außerdem jeden Lauf mit Datum und Version und nennt beim Missionsstart Karte, Mission, ob Easy Communication an ist, sowie AWACS, Tanker und JTACs mit ihren Frequenzen. Liegt einer davon auf einer Platzfrequenz, steht das in einer eigenen Zeile, etwa *„Frequency clash: Tanker Texaco 251.0 = Krasnodar-Center UHF“*.

### Fehlersuche

**Gar keine Antwort**
- **Ist das DCS-Theatre-Control-Fenster offen?** Es startet mit der Mission. Wenn nicht: Startmenü → DCS Theatre Control starten. Die Meldung „DCS Theatre Control läuft bereits in einem anderen Fenster“ heißt, dass schon eine Kopie läuft.
- **Ist dein SRS-Client** mit dem SRS-Server auf dem PC mit DCS Theatre Control verbunden, und steht dein Funkgerät in AM auf der Lotsenfrequenz? Das Funkrad zeigt eine Station rot mit ✗, wenn keines deiner Funkgeräte darauf gerastet ist.
- **Wurde dein Spruch verstanden?** In `atc-log.txt` steht, was erkannt wurde.
  - Station, dann Rufzeichen, dann Anliegen sagen.
  - Nach dem Drücken der Sprechtaste kurz warten, dann sprechen.
  - Bei „say again“ wiederholen oder das Funkrad nehmen.
- **Text im Spiel, aber keine Stimme?** Zeigt das DCS-Theatre-Control-Fenster „(SRS-Server nicht erreichbar)“, läuft der SRS-Server nicht lokal oder auf einem anderen Port. Dein SRS-Client muss mit dem SRS-Server auf dem DCS-Theatre-Control-PC verbunden sein (`127.0.0.1`), nicht mit einem anderen Server, sonst geht in keine Richtung Ton. Beides erscheint auch einmal als Text im Spiel.
- **Virenscanner oder Firewall:** Sie können Piper und andere Teile von DCS Theatre Control oder den SRS-Ton über UDP blockieren, während SRS weiter „verbunden“ zeigt. Bleibt die Stimme aus, trage Ausnahmen für den DCS-Theatre-Control-Ordner und `C:\Program Files\DCS-SimpleRadio-Standalone` ein, auch in der Firewall.
- **„Spectators audio disabled“ im SRS-Server:** Der Server verwirft dann alles, was ein Zuschauer sendet, und im Einzelspieler ist dein SRS-Client oft Zuschauer (Koalition 0), auch im Flugzeug. Dann hört dich niemand, auch DCS Theatre Control nicht. Schalte die Einstellung aus; das DCS-Theatre-Control-Fenster weist darauf hin, wenn es das sieht.
- **VoiceAttack, VAICOM, WhisperAttack:** DCS Theatre Control braucht sie nicht, nur SRS und deine SRS-Sprechtaste. Kommst du nicht durch, schalte sie aus und teste nur mit SRS.
- **Kein F10 → DCS Theatre Control und falsches Rufzeichen?** DCS Theatre Control hat keine Missionsdaten, `MissionScripting.lua` ist also nicht angepasst. Siehe „Nach einem DCS-Update“ unten.

**Falsche Frequenz**
- **Platzanfrage auf einer Stationsfrequenz.** Fragst du auf der AWACS-, Tanker-, Range- oder Trägerfrequenz nach Rollen oder Landen, kommt ein Texthinweis statt einer Antwort, etwa „Du funkst auf AWACS 251.5. Kutaisi Ground: 263.0 / 134.0“.
- **Frequenz eines anderen Platzes.** Ein Ruf auf der Frequenz eines anderen Platzes geht an diesen Platz.
- **Einen Platz rufen, bei dem du nicht bist.** Funkrad → Allgemein → Platz wählen.
- **Frequenzkonflikt in deiner Config.** Ist eine Stationsfrequenz in `config.jsonc` gleich einer Platzfrequenz, warnt das DCS-Theatre-Control-Fenster beim Start („⚠ config.jsonc: … – Frequenz ändern“). Frequenz ändern, sonst gehen Rufe an den Platz.
- **Eigene Platzfrequenzen wirken nicht.** In `atc-log.txt` nach Zeilen mit `frequencies.jsonc` suchen (ignorierte Einträge, ungültiges JSON, Frequenz an zwei Plätzen).

**Easy Communication**
- Der Funk von DCS Theatre Control hängt nicht von der DCS-Option Easy Communication ab.
- Die Option zählt für das DCS-Funkmenü, das DCS Theatre Control für dich drückt (Bahnbefeuerung, Korb bzw. Boom am Tanker). Mit Easy Communication aus sendet DCS einen Menüspruch nur, wenn du das Menü mit der Menütaste deines Funkgeräts öffnest. Die allgemeine Taste für das Kommunikationsmenü öffnet es auf dem Bordfunk (Intercom), dann geht nichts raus.
- Mit Easy Communication aus drückt DCS Theatre Control deshalb nichts (Grund steht im Log, am Tanker sagt es dir ein Text im Spiel). Licht sowie *Intent to refuel* und *Ready pre-contact* forderst du dann selbst mit der Menütaste deines Funkgeräts an (oder VAICOM). Die DCS-Theatre-Control-Lotsen führen dich wie gewohnt.
- Geht das Licht nie an, prüfen, ob `CommsKey` deiner DCS-Taste für das Kommunikationsmenü entspricht.

**SRS nicht gefunden**
- **SRS startet nicht, oder das Fenster meldet „SRS-Server/SRS-Client nicht gefunden in …“:** den SRS-Ordner im Einstellungsfenster setzen. Er muss `ExternalAudio\DCS-SR-ExternalAudio.exe` enthalten. Jedes Laufwerk und jeder Ordner geht.
- **SRS-Client bleibt getrennt:** im Client `127.0.0.1` und den Server-Port (normalerweise 5002) eintragen und Connect drücken.

**Windows SmartScreen blockiert das Setup**
- Auf **Weitere Informationen**, dann **Trotzdem ausführen** klicken. Das Setup ist nicht signiert.

**Nach einem DCS-Update**
- **Warum es nicht mehr geht.** DCS-Updates setzen `Scripts\MissionScripting.lua` zurück.
- **Automatische Reparatur.** DCS Theatre Control prüft die Datei im Betrieb und fragt einmal nach Adminrechten („DCS-Update hat die DCS-Theatre-Control-Zeile in MissionScripting.lua entfernt -> Admin-Abfrage (UAC). Mission danach neu starten.“).
- **DCS Retribution / DCS Liberation.** Solange ihr Programm offen ist, ersetzen sie `MissionScripting.lua` durch eine eigene Fassung (`resources\scripts\MissionScripting.lua` in ihrem Ordner) und spielen beim Schließen das Original zurück. DCS Theatre Control trägt seine Zeile auch in diese Fassung ein, auch wenn Retribution oder Liberation als Administrator läuft. Beim ersten Mal kommt trotzdem einmal die Admin-Abfrage (sie repariert auch deren Fassung, falls DCS Theatre Control dort nicht schreiben darf); danach die Mission neu starten. Retribution oder Liberation dabei offen lassen. Danach keine Abfrage mehr, bis du eine neue Retribution-Version installierst.
- **Von Hand.** Startmenü → DCS Theatre Control → **Nach DCS-Update reparieren**. Das Fenster zeigt, welche Dateien angepasst wurden.
- **Datei selbst ändern.** `<DCS-Ordner>\Scripts\MissionScripting.lua` als Administrator öffnen (Dedicated Server: Installationsordner des Servers). Direkt über `local function sanitizeModule` diese Zeile einfügen:
  ```lua
  pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)
  ```
  Das Missionsskript muss in `Saved Games\<DCS-Ordner>\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua` liegen (Dedicated Server: Saved-Games-Ordner des Servers, Setup-Option „Dedicated Server“).
- **Dann die Mission neu starten.**

**Funkrad öffnet nicht**
- Es öffnet nur, wenn DCS das aktive Fenster ist.
- In VR das Textrad im Spiel nutzen (`WheelInGame`).
- Taste mit **Tasten festlegen** prüfen oder ändern.

**Antworten kommen langsam**
- Die Spracherkennung läuft auf der CPU und braucht ein paar Sekunden pro Spruch. Das Funkrad ist sofort da.
- Das Sprachmodell wird beim Start von DCS Theatre Control geladen, nicht erst bei deinem ersten Funkspruch.
- Mehrere Sprüche gleichzeitig werden nacheinander erkannt, nicht alle auf einmal. `atc-debug.txt` zeigt die Wartezeit je Spruch (`WHISPER … ms (davon … ms gewartet)`).
- Auf einem Server ohne Grafikkarte schickt `AsrApiUrl` die Erkennung an einen Dienst oder an einen Whisper-Server auf einem anderen PC (siehe Einstellungstabelle).
