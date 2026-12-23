-- DcsTheatreControlHook.lua, radio wheel window (#30): show.txt -> window created once, picture and size set, hidden when show.txt is gone; a GUI error switches it off.
-- luae.exe tests\hooktest.lua mod\Scripts\Hooks\DcsTheatreControlHook.lua
local hook = arg[1]
local tmp = os.getenv('TEMP') .. '\\DcsTheatreControlHookTest2'
local dir = tmp .. '\\DcsTheatreControl-Wheel'
os.execute('mkdir "' .. dir .. '" 2>nul')
local getenv, clock = os.getenv, 0
os.getenv = function(k) if k == 'TMP' or k == 'TEMP' then return tmp end return getenv(k) end
os.clock = function() clock = clock + 1 return clock end
lfs = { mkdir = function() end, attributes = function() return nil end, writedir = function() return tmp .. '\\' end, currentdir = function() return tmp end, dir = function() return function() end end }
package.loaded.lfs = lfs
local logs = {}
net = { log = function(s) logs[#logs + 1] = s end }
local cb
DCS = { setUserCallbacks = function(c) cb = c end, isServer = function() return true end }
local spawned, fail = 0, false
local win = { visible = false, pic = { skin = { skinData = { states = { released = { {} } } } } } }
function win:setHasCursor(v) self.cursor = v end
function win:setVisible(v) self.visible = v end
function win:setBounds(x, y, w, h) self.bounds = { x, y, w, h } end
function win.pic:getSkin() return self.skin end
function win.pic:setSkin(s) self.set = s.skinData.states.released[1].picture end
function win.pic:setBounds(x, y, w, h) self.bounds = { x, y, w, h } end
package.loaded.DialogLoader = { spawnDialogFromFile = function(f) if fail then error('no gui') end spawned = spawned + 1 assert(loadfile(f)) return win end }
package.loaded.dxgui = { GetScreenSize = function() return 1920, 1080 end }
package.loaded.SkinUtils = { setStaticPicture = function(file, skin) skin.skinData.states.released[1].picture = { file = file } return skin end }
dofile(hook)
local function show(s) local h = assert(io.open(dir .. '\\show.txt', 'w')) h:write(s) h:close() end
local function check(ok, what) if not ok then print('FAIL ' .. what) os.exit(1) end end

os.remove(dir .. '\\show.txt')
cb.onSimulationFrame()
check(spawned == 0 and not win.visible, 'ohne show.txt kein Fenster')
show('0123456789abcdef.png|0.50')
cb.onSimulationFrame()
local p = win.pic.set
check(spawned == 1 and win.visible and win.cursor == false and p and p.file == dir .. '\\0123456789abcdef.png' and p.size.horz == 540 and p.size.vert == 540, 'Bild und Groesse gesetzt')
check(win.bounds[1] == 690 and win.bounds[2] == 270 and win.bounds[3] == 540 and win.pic.bounds[3] == 540, 'Fenster mittig 540 px')
show('fedcba9876543210.png|0.50')
cb.onSimulationFrame()
check(spawned == 1 and win.pic.set.file == dir .. '\\fedcba9876543210.png', 'neues Bild, selbes Fenster')
show('..\\evil.png|0.50')
cb.onSimulationFrame()
check(win.pic.set.file == dir .. '\\fedcba9876543210.png', 'fremder Pfad in show.txt ignoriert')
os.remove(dir .. '\\show.txt')
cb.onSimulationFrame()
check(not win.visible, 'show.txt weg -> versteckt')

-- no GUI (dedicated server): one log line, then quiet
dofile(hook)
fail = true
show('0123456789abcdef.png|0.50')
local n = #logs
cb.onSimulationFrame() cb.onSimulationFrame()
show('fedcba9876543210.png|0.50')
cb.onSimulationFrame()
os.remove(dir .. '\\show.txt')
local off = 0
for i = n + 1, #logs do if logs[i]:find('abgeschaltet') then off = off + 1 end end
check(off == 1, 'GUI-Fehler schaltet das Rad-Fenster einmal ab (' .. off .. ')')
print('OK   #30 Hook Rad-Fenster: anlegen, Bild/Groesse, wechseln, verstecken, fremder Pfad, GUI-Fehler')

-- Native tanker message: DcsTheatreControl-Menu\*.nat -> net.dostring_in("server", code), file removed, bad lines ignored, errors logged
local mdir = tmp .. '\\DcsTheatreControl-Menu'
os.execute('mkdir "' .. mdir .. '" 2>nul')
local files, codes = { 'a.nat', 'b.nat', 'c.nat' }, {}
lfs.attributes = function() return {} end
lfs.dir = function(d) local i = 0 if d ~= mdir then return function() end end return function() i = i + 1 return files[i] end end
net.dostring_in = function(env, code) codes[#codes + 1] = { env, code } return '', true end
local function nat(f, s) local h = assert(io.open(mdir .. '\\' .. f, 'w')) h:write(s) h:close() end
nat('a.nat', 'F18 "x"|Aerial-1|4125') nat('b.nat', 'U7|Aerial-1|4127') nat('c.nat', 'U7|Aerial-1|9999')
clock = clock + 10
cb.onSimulationFrame()
local c1, c2 = codes[1] and codes[1][2] or '', codes[2] and codes[2][2] or ''
check(#codes == 2 and codes[1][1] == 'server' and c1:find('sendMessage', 1, true) and c1:find('rc:tonumber())', 1, true) and c1:find('event = 4125', 1, true) and c1:find('Unit.getByName("F18 \\"x\\"")', 1, true) and c1:find('Group.getByName("Aerial-1")', 1, true) and c2:find('event = 4127', 1, true), 'Tankerbefehl: dostring_in server mit sendMessage, Event, Namen')
check(not io.open(mdir .. '\\a.nat') and not io.open(mdir .. '\\c.nat'), 'Befehlsdateien entfernt')
-- JSF_Aggie (forum, 13.12.): KC-130 group with "communication" = false in the mission has no communicator; the error must name the cause, not "index local 'rc'"
do
  local sent
  local comm = { tonumber = function() return 7 end, sendMessage = function() sent = true end }
  local env = { error = error, Message = { type = {}, playMode = {} },
    Unit = { getByName = function() return { getCommunicator = function() return comm end } end },
    Group = { getByName = function() return { getUnits = function() return { { getCommunicator = function() return nil end } } end } end } }
  local f = assert(loadstring(c1)) setfenv(f, env)
  local ok, err = pcall(f)
  check(not ok and not sent and tostring(err):find('Aerial-1', 1, true) and tostring(err):find('communication', 1, true), 'Tanker ohne Funk (communication = false): klare Meldung statt nil-Fehler: ' .. tostring(err))
  env.Group.getByName = function() return { getUnits = function() return { { getCommunicator = function() return comm end } } end } end
  ok, err = pcall(f)
  check(ok and sent, 'Tanker mit Funk: sendMessage ' .. tostring(err))
end
local nl = #logs
net.dostring_in = function() return 'boom', false end
nat('a.nat', 'U7|Aerial-1|4125') files = { 'a.nat' } clock = clock + 10
cb.onSimulationFrame()
check(#logs == nl + 1 and logs[#logs]:find('boom'), 'Fehler im Server-Code: eine Logzeile')
-- Teil D: wingman orders "unit|par|wMsgLeader..." and tanker release by name; names outside the whitelist and bad recipients are dropped
lfs.attributes = function() return {} end
codes = {} files = { 'w1.nat', 'w2.nat', 'w3.nat', 'w4.nat', 'w5.nat', 'w6.nat' }
net.dostring_in = function(env, code) codes[#codes + 1] = { env, code } return '', true end
nat('w1.nat', 'U7|1|wMsgLeaderGoTrail') nat('w2.nat', 'U7|5|wMsgLeaderEngageBandits') nat('w3.nat', 'U7|1|wMsgLeaderGroundRepair')
nat('w4.nat', 'U7|9|wMsgLeaderGoTrail') nat('w5.nat', 'U7|Aerial-1|wMsgLeaderStopRefueling') nat('w6.nat', 'U7|Aerial-1|wMsgLeaderGoTrail')
clock = clock + 10
cb.onSimulationFrame()
local w1, w2, w5 = codes[1] and codes[1][2] or '', codes[2] and codes[2][2] or '', codes[3] and codes[3][2] or ''
check(#codes == 3 and w1:find('for i = 2, 2 do', 1, true) and w1:find('event = Message.wMsgLeaderGoTrail', 1, true) and w1:find('Unit.getByName("U7")', 1, true)
  and w2:find('for i = 2, 4 do', 1, true) and w2:find('Message.wMsgLeaderEngageBandits', 1, true) and w5:find('event = Message.wMsgLeaderStopRefueling', 1, true) and w5:find('Group.getByName("Aerial-1")', 1, true),
  'Wingman nativ: Empfaenger, Namen; unbekannter Name/Empfaenger verworfen (' .. #codes .. ')')
-- Skydogs 2026-12-07: first "Intent to refuel" unanswered (no wcTanker::onEvent:0 in dcs.log) -> sent once more after 6 s; Ready pre-contact waits until then
os.execute('mkdir "' .. tmp .. '\\Logs" 2>nul')
local dlog = tmp .. '\\Logs\\dcs.log'
local function dl(s, mode) local h = assert(io.open(dlog, mode or 'a')) h:write(s .. '\n') h:close() end
dl('2026-12-07 13:15:00.000 INFO    APP (Main): wcTanker::onEvent:0', 'w')   -- older answer before the intent: does not count
codes, logs = {}, {}
nat('i1.nat', 'U7|Aerial-1|4125') nat('i2.nat', 'U7|Aerial-1|4127') files = { 'i1.nat', 'i2.nat' } clock = clock + 10
cb.onSimulationFrame()
local h2 = io.open(mdir .. '\\i2.nat') local held = #codes == 1 and h2 ~= nil if h2 then h2:close() end   -- Windows: an open handle keeps the hook from deleting the file
dl('2026-12-07 13:20:50.226 INFO    APP (Main): wcTanker::onEvent:0')
files = { 'i2.nat' } clock = clock + 1
cb.onSimulationFrame()
local answered = #codes == 2 and (codes[2][2]):find('event = 4127', 1, true) and not io.open(mdir .. '\\i2.nat') and #logs == 0
codes = {}
nat('i3.nat', 'U7|Aerial-1|4125') files = { 'i3.nat' } clock = clock + 10
cb.onSimulationFrame()
files = {} clock = clock + 2 cb.onSimulationFrame()
local early = #codes == 1
clock = clock + 6 cb.onSimulationFrame()
local again = #codes == 2 and (codes[2][2]):find('event = 4125', 1, true) and logs[#logs]:find('neu gesendet', 1, true)
clock = clock + 7 cb.onSimulationFrame()
clock = clock + 7 cb.onSimulationFrame()
local gaveUp = #codes == 2 and logs[#logs]:find('zweite', 1, true)
os.remove(dlog)
check(held and answered and early and again and gaveUp, 'Tanker Intent ohne Antwort: 4127 wartet ' .. tostring(held) .. ', Antwort ' .. tostring(answered) .. ', nicht vor 6 s ' .. tostring(early) .. ', neu gesendet ' .. tostring(again) .. ', einmal ' .. tostring(gaveUp) .. ' (' .. #codes .. ')')
print('OK   Hook Tanker: Intent to refuel ohne wcTanker::onEvent:0 nach 6 s einmal neu gesendet, Ready pre-contact wartet bis dahin')
-- #88 (rmac7664): runway lighting "unit|airbase id|wMsgLeaderInbound..." -> communicator of the airfield, one dcs.log line per send (sent or error), no numeric id = dropped
codes, logs = {}, {}
net.dostring_in = function(env, code) codes[#codes + 1] = { env, code } return '', true end
nat('l1.nat', 'U7|26|wMsgLeaderInbound') nat('l2.nat', 'U7|Kutaisi|wMsgLeaderInbound') files = { 'l1.nat', 'l2.nat' } clock = clock + 10
cb.onSimulationFrame()
local l1 = codes[1] and codes[1][2] or ''
local lok = #codes == 1 and codes[1][1] == 'server' and l1:find('== "26"', 1, true) and l1:find('event = Message.wMsgLeaderInbound,', 1, true) and l1:find('a:getCommunicator()', 1, true)
  and #logs == 1 and logs[1]:find('gesendet', 1, true)
net.dostring_in = function() return 'attempt to index nil', false end
nat('l3.nat', 'U7|26|wMsgLeaderRequestEnginesLaunch') files = { 'l3.nat' } clock = clock + 10
cb.onSimulationFrame()
check(lok and #logs == 2 and logs[2]:find('wMsgLeaderRequestEnginesLaunch: attempt', 1, true), 'Befeuerung nativ: Platz-Communicator, Logzeile je Senden (' .. #codes .. ': ' .. table.concat(logs, ' / ') .. ')')
print('OK   Hook Befeuerung #88: .nat mit Platz-ID -> Inbound/Request startup an den Communicator des Platzes, je Senden eine Zeile in dcs.log')
lfs.attributes = function() return nil end lfs.dir = function() return function() end end
print('OK   Hook Wingman-Befehle: .nat -> Server-Umgebung mit Empfaengern aus der Gruppe, nur Namen der Liste, Tanker abort/stop')
print('OK   Hook Tankerbefehl: .nat -> net.dostring_in("server") mit sendMessage/tonumber/Event/Namen, Datei weg, Fehler im Log')

-- Version check in multiplayer: server names its version once per player and mission; client compares, hints, reports "ATC>~version"
local sdir = tmp .. '\\Scripts\\DcsTheatreControl'
os.execute('mkdir "' .. sdir .. '" 2>nul')
local function put(name, text) local f = assert(io.open(sdir .. '\\' .. name, 'w')) if text then f:write(text) end f:close() if not text then os.remove(sdir .. '\\' .. name) end end
local isServer, sent, chatTo, shown, showFail, serverId = true, {}, {}, {}, false, 1
DCS.isServer = function() return isServer end
DCS.isMultiplayer = function() return true end
net.get_my_player_id = function() return isServer and 1 or 7 end
net.get_server_id = function() return serverId end
net.send_chat_to = function(t, id) chatTo[#chatTo + 1] = { t, id } end
net.send_chat = function(t, all) sent[#sent + 1] = t end
net.recv_chat = function(t) if showFail then error('no chat') end shown[#shown + 1] = t end
local LINE = 'This server runs DCS Theatre Control 0.23.20-alpha. Talk to its controllers over SRS. If you have DCS Theatre Control installed, use the same version.'
local function reset() chatTo, sent, shown = {}, {}, {} end

dofile(hook)
put('DcsTheatreControlVersion.txt', '0.23.20-alpha')
cb.onPlayerChangeSlot(2) cb.onPlayerChangeSlot(2) cb.onPlayerChangeSlot(3) cb.onPlayerChangeSlot(1)
check(#chatTo == 2 and chatTo[1][1] == LINE and chatTo[1][2] == 2 and chatTo[2][2] == 3, 'Server nennt Version je Spieler einmal, nicht sich selbst (' .. #chatTo .. ')')
cb.onSimulationStop() cb.onPlayerChangeSlot(2)
check(#chatTo == 3, 'neue Mission, neuer Hinweis')
reset() put('DcsTheatreControlVersion.txt', nil) cb.onSimulationStop() cb.onPlayerChangeSlot(5)
check(#chatTo == 0, 'ohne Versionsdatei nichts gesendet')

isServer = false
put('DcsTheatreControlVersion.txt', '0.23.18-alpha') put('DcsTheatreControlLang.txt', 'en')
cb.onChatMessage(LINE, 4) cb.onChatMessage('hello', 1)
check(#sent == 0 and #shown == 0, 'fremde Absender/anderer Text ignoriert')
cb.onChatMessage(LINE, 1)
check(sent[1] == 'ATC>~version 0.23.18-alpha' and #shown == 1 and shown[1]:find('Please update') and shown[1]:find('0.23.18%-alpha') and shown[1]:find('0.23.20%-alpha'), 'aelter: Hinweis und Meldung')
cb.onChatMessage(LINE, 1)
check(#sent == 1 and #shown == 1, 'nur einmal pro Mission')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '0.23.20-alpha') cb.onChatMessage(LINE, 1)
check(#sent == 1 and #shown == 0, 'gleiche Version: Meldung, kein Hinweis')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '0.24.0-alpha') put('DcsTheatreControlLang.txt', 'de') cb.onChatMessage(LINE, 1)
check(#shown == 1 and shown[1]:find('Funkrad') and shown[1]:find('Du hast 0.24.0'), 'neuer: deutscher Hinweis')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '0.23.18-alpha') showFail = true
cb.onChatMessage(LINE, 1)
check(#sent == 1, 'recv_chat-Fehler: Meldung trotzdem')
showFail = false reset() cb.onSimulationStop() serverId = 9 cb.onChatMessage(LINE, 1)
check(#sent == 0, 'Server-ID aus net.get_server_id')
cb.onChatMessage(LINE, 9)
check(#sent == 1, 'Server-ID 9 akzeptiert')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', nil) cb.onChatMessage(LINE, 9)
check(#sent == 0 and #shown == 0, 'ohne Versionsdatei nichts')
-- Server still on DCS-ATC sends the old sentence: understood the same way
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '0.23.18-alpha') put('DcsTheatreControlLang.txt', 'en') serverId = 1
cb.onChatMessage('This server runs DCS-ATC 0.23.10-alpha. Talk to its controllers over SRS. If you have DCS-ATC installed, use the same version.', 1)
check(sent[1] == 'ATC>~version 0.23.18-alpha' and #shown == 1 and shown[1]:find('0.23.10%-alpha'), 'alter Servertext (DCS-ATC): Meldung, gleicher Abgleich (' .. #sent .. ' gesendet)')
-- Beta and full release: "1.0.0." at the end of the server's sentence is read without the full stop, the beta counts as older
local FULL = LINE:gsub('0%.23%.20%-alpha', '1.0.0')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '0.99.8-beta') cb.onChatMessage(FULL, 1)
check(#shown == 1 and shown[1]:find('Please update') and shown[1]:find('runs 1.0.0. Please', 1, true), 'Beta beim Spieler, 1.0.0 auf dem Server: updaten (' .. tostring(shown[1]) .. ')')
reset() cb.onSimulationStop() put('DcsTheatreControlVersion.txt', '1.0.0') cb.onChatMessage(FULL, 1)
check(#sent == 1 and #shown == 0, '1.0.0 auf beiden Seiten: kein Hinweis')
print('OK   Mehrspieler-Versionsabgleich: Server nennt Version, Client Hinweis aelter/neuer + Meldung')

-- Airfield frequencies (#69): R;<airdrome id>;<Hz>;... from DCS.getATCradiosData (as BriefingDialog.lua), S lines unchanged, without the function no R line
local standFile = tmp .. '\\DcsTheatreControl-Stands.txt'
local function stands(withRadio)
  package.loaded.terrain = { GetTerrainConfig = function() return { [4] = { radio = { 'airfield4_0' }, roadnet = 'x' } } end,
    getStandList = function() return { { crossroad_index = 3, name = 'F 3' } } end }
  DCS.getATCradiosData = withRadio and function(id) return id == 'airfield4_0' and { { 126500000, 0 }, { 251100000, 0 }, { 38900000, 1 }, { 4300000, 0 } } or nil end or nil
  os.remove(standFile)
  cb.onSimulationStart()
  local f = io.open(standFile)
  local t = f and f:read('*a') or ''
  if f then f:close() end
  return (t:gsub('\n', '|'))
end
DCS.getCurrentMission = function() return { mission = { theatre = 'PersianGulf' } } end
DCS.isMultiplayer = function() return false end
local withR, withoutR = stands(true), stands(false)
check(withR == 'M;PersianGulf|S;4;3;F 3|R;4;126500000;251100000;38900000;4300000|', 'R-Zeile mit allen Frequenzen, S-Zeilen wie bisher: ' .. withR)
check(withoutR == 'M;PersianGulf|S;4;3;F 3|', 'ohne getATCradiosData keine R-Zeile, S-Zeilen da: ' .. withoutR)
print('OK   Hook Platzfrequenzen: R-Zeile je Platz aus DCS.getATCradiosData, ohne die Funktion nur S-Zeilen')
-- Killg0re NL (Discord): several server instances at once. instance = "server 2!" in DcsTheatreControlOptions.lua of this instance -> exchange folder %TMP%\DcsTheatreControl-server2
-- (session file there) and the app started with "--instance server2"; without it as before
do
  local opt = tmp .. '\\Scripts\\DcsTheatreControl\\DcsTheatreControlOptions.lua'
  local pathTxt = tmp .. '\\Scripts\\DcsTheatreControl\\DcsTheatreControlPath.txt'
  local function put(f, s) local h = assert(io.open(f, 'w')) h:write(s) h:close() end
  put(opt, 'return { crew = false, instance = "server 2!" }')
  put(pathTxt, 'C:\\DCSTC\\DcsTheatreControl.exe\n')
  local ex, made, mk, at, exe0 = {}, {}, lfs.mkdir, lfs.attributes, os.execute
  lfs.mkdir = function(d) made[#made + 1] = d end
  lfs.attributes = function(p) return p == 'C:\\DCSTC\\DcsTheatreControl.exe' and {} or nil end
  os.execute = function(c) ex[#ex + 1] = c end
  local idir = tmp .. '\\DcsTheatreControl-server2'
  os.execute = exe0; os.execute('mkdir "' .. idir .. '" 2>nul'); os.execute = function(c) ex[#ex + 1] = c end
  dofile(hook)
  pcall(cb.onSimulationStart)
  local h = io.open(idir .. '\\DcsTheatreControl-Session.txt')
  local s = h and h:read('*a') or ''
  if h then h:close() end
  local start = ex[#ex] or ''
  check(made[1] == idir and s ~= '' and start:find('" --auto --instance server2', 1, true) ~= nil, 'Instanz: Ordner ' .. tostring(made[1]) .. ', Session "' .. s .. '", Start ' .. start)
  put(opt, 'return { crew = false }')
  ex = {}
  dofile(hook)
  pcall(cb.onSimulationStart)
  check((ex[#ex] or ''):find('--auto"?$') ~= nil or (ex[#ex] or ''):sub(-6) == '--auto', 'ohne Instanz: Start ohne --instance: ' .. tostring(ex[#ex]))
  os.remove(opt); os.remove(pathTxt)
  lfs.mkdir, lfs.attributes, os.execute = mk, at, exe0
  print('OK   Hook Instanz: eigener Austauschordner und --instance beim Start')
end
