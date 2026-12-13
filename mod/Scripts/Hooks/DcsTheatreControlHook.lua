-- DCS Theatre Control (mod): starts DcsTheatreControl.exe with every mission and forwards radio wheel requests from fellow players to the host.
--  Mission start: %TMP%\DcsTheatreControl-Session.txt = role (host = single player/server, client = fellow player) + own player name,
--                 then DcsTheatreControl.exe --auto (path is written by the installer). Mission end: "stop" -> the app exits.
--  Fellow players: DcsTheatreControl.exe puts wheel requests into %TMP%\DcsTheatreControl-Chat\*.txt, this hook sends them as chat "ATC>..." to the host.
--  Host:       intercepts "ATC>..." (nobody sees it) and files the request for DcsTheatreControl.exe (%TMP%\DcsTheatreControl-Menu\*.txt, "@player|text").
local lfs = require('lfs')
-- Several DCS server instances on one PC at the same time: instance = "server2" in DcsTheatreControlOptions.lua of an instance gives it its own exchange folder
-- %TMP%\DcsTheatreControl-server2 and its own app ("--instance server2"); without it everything stays in %TMP% (one instance).
local inst = (function() local ok, o = pcall(function() return loadfile(lfs.writedir() .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlOptions.lua')() end) return ok and type(o) == 'table' and type(o.instance) == 'string' and (o.instance:gsub('[^A-Za-z0-9_%-]', '')) or '' end)()
local tmp = (os.getenv('TMP') or os.getenv('TEMP') or '') .. (inst ~= '' and '\\DcsTheatreControl-' .. inst or '')
if inst ~= '' then lfs.mkdir(tmp) end
local outDir, inDir = tmp .. '\\DcsTheatreControl-Chat', tmp .. '\\DcsTheatreControl-Menu'   -- '\\' required: Lua 5.1 turns '\D' into just 'D'
local n, nextPoll = 0, 0
local cb = {}
local Sim = Sim or DCS

do   -- DCS installation folder for the app (Radio.lua/Beacons.lua, MissionScripting.lua), also with Steam/another drive
  local h = io.open(tmp .. '\\DcsTheatreControl-DcsDir.txt', 'w')
  if h then h:write(lfs.currentdir()) h:close() end
  h = io.open(tmp .. '\\DcsTheatreControl-WriteDir.txt', 'w')   -- Saved Games of this instance (dedicated server: DCS.server or -w <name>)
  if h then h:write(lfs.writedir()) h:close() end
end

local function session(text)
  local h = io.open(tmp .. '\\DcsTheatreControl-Session.txt', 'w')
  if h then h:write(text) h:close() end
end

-- Version check in multiplayer: the server names its DCS Theatre Control version in chat to each joining player (once per mission); a client with DCS Theatre Control compares it,
-- shows a hint locally if it differs and reports its own version back as hidden "ATC>~version x" (the server app logs it). Old servers never send the line.
local told, checked = {}, false
local function readFile(name)   -- first line of Scripts\DcsTheatreControl\<name>, nil if missing
  local h = io.open(lfs.writedir() .. 'Scripts\\DcsTheatreControl\\' .. name, 'r')
  local s = h and h:read('*l')
  if h then h:close() end
  s = s and s:match('^%s*(.-)%s*$')
  return s ~= '' and s or nil
end
local function nums(v) local a, b, c = tostring(v):match('(%d+)%.(%d+)%.(%d+)') return { tonumber(a) or 0, tonumber(b) or 0, tonumber(c) or 0 } end
local function older(a, b)   -- version a < b by its three numbers ("-alpha" ignored)
  local x, y = nums(a), nums(b)
  for i = 1, 3 do if x[i] ~= y[i] then return x[i] < y[i] end end
  return false
end

function cb.onPlayerChangeSlot(id)
  pcall(function()
    if not (Sim.isServer() and Sim.isMultiplayer()) or told[id] or id == net.get_my_player_id() then return end
    local ver = readFile('DcsTheatreControlVersion.txt')
    if not ver then return end
    told[id] = true
    net.send_chat_to('This server runs DCS Theatre Control ' .. ver .. '. Talk to its controllers over SRS. If you have DCS Theatre Control installed, use the same version.', id)
  end)
end

function cb.onChatMessage(message, from)
  if checked or type(message) ~= 'string' then return end
  local ok, err = pcall(function()
    local sok, sid = pcall(net.get_server_id)
    if from ~= (sok and sid or 1) then return end
    local srv = message:match('This server runs DCS Theatre Control (%S+)%.') or message:match('This server runs DCS%-ATC (%S+)%.')   -- old servers
    if not srv or Sim.isServer() then return end
    local own = readFile('DcsTheatreControlVersion.txt')
    if not own then return end
    checked = true
    net.send_chat('ATC>~version ' .. own, false)
    if own == srv then return end
    local de = readFile('DcsTheatreControlLang.txt') == 'de'
    local txt
    if older(own, srv) or not older(srv, own) then   -- equal numbers, different text: "older" wording
      txt = de and ('DCS Theatre Control: Du hast ' .. own .. ', der Server hat ' .. srv .. '. Bitte updaten (Einstellungen, Update).')
                or ('DCS Theatre Control: you have ' .. own .. ', the server runs ' .. srv .. '. Please update (settings window, Update).')
    else
      txt = de and ('DCS Theatre Control: Du hast ' .. own .. ', der Server hat ' .. srv .. '. Manche Funkrad-Eintr\195\164ge kommen dort nicht an.')
                or ('DCS Theatre Control: you have ' .. own .. ', the server runs ' .. srv .. '. Some radio wheel entries may not reach the server.')
    end
    local shown, e = pcall(net.recv_chat, txt)
    if not shown then net.log('DcsTheatreControlHook: Versionshinweis nicht angezeigt: ' .. tostring(e)) end
  end)
  if not ok then net.log('DcsTheatreControlHook: Versionspruefung: ' .. tostring(err)) end
end

function cb.onSimulationStart()
  told, checked = {}, false
  local off = io.open(lfs.writedir() .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlOff.txt', 'r')   -- forum 0.13: switched off in the settings window, no app start
  if off then off:close() return end
  local host = not Sim.isMultiplayer() or Sim.isServer()
  local ok, me = pcall(function() return net.get_player_info(net.get_my_player_id(), 'name') end)
  session((host and 'host' or 'client') .. '\n' .. (ok and me or '') .. '\n')
  pcall(function()   -- stand names as in the ME/kneeboard ("F125") by airfield and Term_Index (ME: unit.parking = crossroad_index); the mission script only knows the index
    local T, m = require('terrain'), Sim.getCurrentMission()
    local l = { 'M;' .. tostring((m.mission or m).theatre) }
    for id, a in pairs(T.GetTerrainConfig('Airdromes') or {}) do
      for _, s in pairs(a.roadnet and T.getStandList(a.roadnet, {"SHELTER","FOR_HELICOPTERS","FOR_AIRPLANES","WIDTH","LENGTH","HEIGHT"}) or {}) do
        l[#l + 1] = 'S;' .. tostring(id) .. ';' .. tostring(s.crossroad_index) .. ';' .. tostring(s.name):gsub('[;\r\n]', ' ')
      end
      local hz = {}   -- frequencies as the briefing lists them (BriefingDialog.lua): airdromeInfo.frequency, otherwise every radio of airdromeInfo.radio
      for _, r in pairs(a.frequency and {} or a.radio or {}) do
        local ok, d = pcall(DCS.getATCradiosData, r)
        for _, e in pairs(ok and d or {}) do hz[#hz + 1] = string.format('%d', e[1]) end
      end
      for _, v in pairs(type(a.frequency) == 'table' and a.frequency or { a.frequency }) do hz[#hz + 1] = string.format('%d', v) end
      if #hz > 0 then l[#l + 1] = 'R;' .. tostring(id) .. ';' .. table.concat(hz, ';') end
    end
    local f = io.open(tmp .. '\\DcsTheatreControl-Stands.txt', 'w')
    if f then f:write(table.concat(l, '\n') .. '\n') f:close() end
  end)
  local h = io.open(lfs.writedir() .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlPath.txt', 'r')
  local exe = h and h:read('*l')
  if h then h:close() end
  if exe and exe ~= '' and lfs.attributes(exe) then   -- if it is already running, the second one exits immediately
    os.execute('start "DCS Theatre Control" /min "' .. exe .. '" --auto' .. (inst ~= '' and ' --instance ' .. inst or ''))
  end
end

function cb.onSimulationStop() told, checked = {}, false session('stop\n') end

function cb.onPlayerTrySendChat(id, msg, all)
  if type(msg) ~= 'string' or msg:sub(1, 4) ~= 'ATC>' then return end
  local name = (net.get_player_info(id, 'name') or ''):gsub('[|\r\n]', ' ')
  n = n + 1
  lfs.mkdir(inDir)
  local f = string.format('%s\\%010d-c%04d', inDir, os.time(), n)
  local h = io.open(f .. '.tmp', 'w')
  if h then
    h:write('@' .. name .. '|' .. msg:sub(5))
    h:close()
    os.rename(f .. '.tmp', f .. '.txt')
  end
  return ''   -- do not show in chat
end

-- Radio wheel as a picture in the game (#30, setting WheelInGame "window"): DcsTheatreControl.exe draws the open wheel into %TMP%\DcsTheatreControl-Wheel\<hash>.png and names
-- the file and its size in show.txt ("file|fraction of the screen height"); no show.txt = wheel closed. The window is DCS's own GUI (dxgui),
-- so DCS draws it in the headset too. Display only: no cursor, the wheel is operated with its keys / HOTAS as before.
local wheelDir = tmp .. '\\DcsTheatreControl-Wheel'
local wheel = { next = 0 }
local WHEEL_DLG = [[dialog = {
  ["type"] = "Window",
  ["params"] = { ["bounds"] = { [1] = { ["x"] = 0, ["y"] = 0, ["w"] = 600, ["h"] = 600 } }, ["draggable"] = false, ["enabled"] = true, ["hasCursor"] = false,
                 ["lockFlow"] = false, ["modal"] = false, ["offscreen"] = false, ["resizable"] = false, ["zOrder"] = 111, ["text"] = "" },
  ["skin"] = { ["params"] = { ["headerHeight"] = 0, ["name"] = "windowSkin" }, ["states"] = { ["released"] = { [1] = { ["bkg"] = { ["center_center"] = "0x00000000" } } } } },
  ["children"] = {
    ["pic"] = { ["type"] = "Static", ["params"] = { ["bounds"] = { ["x"] = 0, ["y"] = 0, ["w"] = 600, ["h"] = 600 }, ["text"] = "" },
                ["skin"] = { ["params"] = { ["name"] = "staticSkin" } } },
  },
}]]
local function wheelShow(line)
  if not line then if wheel.win then wheel.win:setVisible(false) end return end
  local file, frac = line:match('^([%w]+%.png)|([%d.]+)$')
  if not file then return end
  if not wheel.win then
    local dlg = wheelDir .. '\\wheel.dlg'
    local d = assert(io.open(dlg, 'w'))
    d:write(WHEEL_DLG) d:close()
    wheel.win = require('DialogLoader').spawnDialogFromFile(dlg)
    wheel.win:setHasCursor(false)
    net.log('DcsTheatreControlHook: Rad-Fenster angelegt')
  end
  local sw, sh = require('dxgui').GetScreenSize()
  local s = math.floor(sh * tonumber(frac))
  local skin = require('SkinUtils').setStaticPicture(wheelDir .. '\\' .. file, wheel.win.pic:getSkin())
  skin.skinData.states.released[1].picture.size = { horz = s, vert = s }   -- the PNG is 840 px, DCS scales it
  wheel.win.pic:setSkin(skin)
  wheel.win:setBounds(math.floor((sw - s) / 2), math.floor((sh - s) / 2), s, s)
  wheel.win.pic:setBounds(0, 0, s, s)
  wheel.win:setVisible(true)
end
local function wheelPoll()
  if wheel.dead then return end
  local h = io.open(wheelDir .. '\\show.txt', 'r')
  local line = h and h:read('*l') or nil
  if h then h:close() end
  if line == wheel.line then return end
  wheel.line = line
  local ok, err = pcall(wheelShow, line)
  if not ok then wheel.dead = true net.log('DcsTheatreControlHook: Rad-Fenster abgeschaltet: ' .. tostring(err)) end   -- no GUI (dedicated server) or another dxgui: once, not every frame
end

-- Tanker radio messages for players the app cannot press keys for: the app writes "unit|group|event" to DcsTheatreControl-Menu\*.nat, the SERVER environment sends it
-- (Skydogs: Communicator:sendMessage, event 4125 Intent to refuel / 4127 Ready pre-contact; receiver as the numeric communicator id)
local NATIVE = [[local s, g = Unit.getByName(%q), Group.getByName(%q)
local r = g and g:getUnits()[1]
local sc, rc = s:getCommunicator(), r and r:getCommunicator()
if not rc then error('tanker group ' .. %q .. ' has no radio: tick "communication" for that group in the mission editor (JSF_Aggie)') end
sc:sendMessage({ type = Message.type.TYPE_CONSTRUCTABLE, playMode = Message.playMode.PLAY_MODE_LIMITED_DURATION, event = %s, sender = sc, receiver = rc, parameters = {} }, rc:tonumber())]]
-- Leader-to-wingman orders: "unit|par|wMsgLeader..." (par as in the DCS radio menu: 1-3 = wingman 2-4, 5 = all wingmen); the sender's group supplies the receivers.
-- Message names from <DCS>\Scripts\Speech\common_events.lua (numbers are not in the DCS files, the server environment resolves Message.<name>); only these names are sent.
local NATIVEW = [[local s = Unit.getByName(%q)
local g, sc = s:getGroup(), s:getCommunicator()
for i = %d, %d do local r = g:getUnit(i) if r then local rc = r:getCommunicator()
sc:sendMessage({ type = Message.type.TYPE_CONSTRUCTABLE, playMode = Message.playMode.PLAY_MODE_LIMITED_DURATION, event = Message.%s, sender = sc, receiver = rc, parameters = {} }, rc:tonumber()) end end]]
-- #88 (rmac7664): runway lighting for players without keys on this PC (dedicated server): "unit|airbase id|wMsgLeaderInbound / wMsgLeaderInboundCarrier / wMsgLeaderRequestEnginesLaunch"
-- (Scripts\UI\RadioCommandDialogPanel\Config\Common\ATC.lua lines 10, 39, 26: the answer of the DCS controller switches the lighting on). Receiver = communicator of the airfield,
-- as the DCS radio menu (RadioCommandDialogsPanel.lua 1295). Not yet confirmed on a server: every send leaves a line in dcs.log.
local NATIVEA = [[local s, a = Unit.getByName(%q)
for _, b in ipairs(world.getAirbases()) do if tostring(b:getID()) == %q then a = b end end
local sc, rc = s:getCommunicator(), a:getCommunicator()
sc:sendMessage({ type = Message.type.TYPE_CONSTRUCTABLE, playMode = Message.playMode.PLAY_MODE_LIMITED_DURATION, event = Message.%s, sender = sc, receiver = rc, parameters = {} }, rc:tonumber())]]
local LIGHT = { wMsgLeaderInbound = true, wMsgLeaderInboundCarrier = true, wMsgLeaderRequestEnginesLaunch = true }
local WING, TANKER = {}, {}
for n in ([[FulfilTheTaskAndJoinUp FulfilTheTaskAndReturnToBase EngageMyTarget MyEnemyAttack EngageAirDefenses EngageGroundTargets EngageNavalTargets EngageBandits CoverMe JoinUp
LineAbreast GoTrail Wedge EchelonLeft EchelonRight FingerFour SpreadFour CloseFormation OpenFormation ReturnToBase FlyRoute AnchorHere GoRefueling RadarOn RadarOff
DisturberOn DisturberOff SmokeOn SmokeOff JettisonWeapons PincerLeft PincerRight PincerHigh PincerLow FlightCheckIn]]):gmatch('%a+') do WING['wMsgLeader' .. n] = true end
TANKER.wMsgLeaderAbortRefueling, TANKER.wMsgLeaderStopRefueling = true, true   -- Speech\common_events.lua lines 149 and 151
-- Skydogs 2026-12-07 (dedicated server): the first "Intent to refuel" can stay unanswered (dcs.log without "wcTanker::onEvent:0", the tanker stays dark),
-- a second one works. After 4125 the hook watches dcs.log for 6 s; without onEvent:0 it sends 4125 once more. Ready pre-contact (4127) waits until then.
-- dcs.log not readable: no watching, no repeat (as before).
local DCSLOG = lfs.writedir() .. 'Logs\\dcs.log'
local intent   -- { code, at, pos, again } while an intent is being watched
local function logSize() local h = io.open(DCSLOG, 'r') if not h then return nil end local n = h:seek('end') h:close() return n end
local function intentHeard(pos)   -- true / false / nil (log gone or shorter: unknown)
  local h = io.open(DCSLOG, 'r')
  if not h then return nil end
  if h:seek('end') < pos then h:close() return nil end
  h:seek('set', pos)
  local t = h:read('*a') or ''
  h:close()
  return t:find('wcTanker::onEvent:0', 1, true) ~= nil
end
local function watchIntent(now)
  if not intent then return end
  local heard = intentHeard(intent.pos)
  if heard ~= false then intent = nil return end
  if now - intent.at < 6 then return end
  if intent.again then net.log('DcsTheatreControlHook: Tanker: auch das zweite Intent to refuel ohne Antwort') intent = nil return end
  net.log('DcsTheatreControlHook: Tanker: Intent to refuel ohne Antwort (kein wcTanker::onEvent:0 in 6 s), neu gesendet')
  intent.pos, intent.at, intent.again = logSize() or intent.pos, now, true
  local ok, res, good = pcall(net.dostring_in, 'server', intent.code)
  if not ok or good == false then net.log('DcsTheatreControlHook: Funkbefehl: ' .. tostring(res)) intent = nil end
end
local function nativePoll(now)
  now = now or os.clock()
  watchIntent(now)
  if not lfs.attributes(inDir) then return end
  for f in lfs.dir(inDir) do
    if f:sub(-4) == '.nat' then
      local path = inDir .. '\\' .. f
      local h = io.open(path, 'r')
      local text = h and h:read('*a')
      local u, g, ev = (text or ''):match('^([^|]+)|([^|]+)|(%w+)$')
      local wait = intent and ev == '4127'   -- Ready pre-contact only after the intent was answered or repeated
      if h then h:close() if not wait then os.remove(path) end end
      if wait then u = nil end
      local code
      if u and (ev == '4125' or ev == '4127') then code = string.format(NATIVE, u, g, g, ev)
      elseif u and TANKER[ev] then code = string.format(NATIVE, u, g, g, 'Message.' .. ev)
      elseif u and WING[ev] and g:match('^[1235]$') then
        local par = tonumber(g)
        code = string.format(NATIVEW, u, par == 5 and 2 or par + 1, par == 5 and 4 or par + 1, ev)
      elseif u and LIGHT[ev] and g:match('^%d+$') then code = string.format(NATIVEA, u, g, ev)
      end
      if code then
        local pos = ev == '4125' and logSize()   -- before sending: the answer comes after this point
        local ok, res, good = pcall(net.dostring_in, 'server', code)
        if not ok or good == false then net.log('DcsTheatreControlHook: Funkbefehl ' .. ev .. ': ' .. tostring(res))
        elseif LIGHT[ev] then net.log('DcsTheatreControlHook: Befeuerung ' .. ev .. ' an Platz ' .. g .. ' fuer ' .. u .. ' gesendet')
        elseif pos then intent = { code = code, at = now, pos = pos } end
      end
    end
  end
end

function cb.onSimulationFrame()
  local now = os.clock()
  if now >= wheel.next then wheel.next = now + 0.05; wheelPoll() end
  if now < nextPoll then return end
  nextPoll = now + 0.3
  nativePoll(now)
  if Sim.isServer() or not lfs.attributes(outDir) then return end
  for f in lfs.dir(outDir) do
    if f:sub(-4) == '.txt' then
      local path = outDir .. '\\' .. f
      local h = io.open(path, 'r')
      if h then
        local text = h:read('*a')
        h:close()
        os.remove(path)
        if text and #text > 0 then net.send_chat('ATC>' .. text, false) end
      end
    end
  end
end

Sim.setUserCallbacks(cb)
net.log('DcsTheatreControlHook geladen')
