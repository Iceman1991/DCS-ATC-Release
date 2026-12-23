--[[
  DCS Theatre Control – mission part (mod). Runs in every mission on the host or in single player.

  Loaded via one line in <DCS>\Scripts\MissionScripting.lua (the installer adds it) before DCS blocks os/io/lfs:
  only this script keeps file access, the mission itself stays blocked.

  Data exchange with DcsTheatreControl.exe via %TMP%:
    DcsTheatreControl-Airfields.txt   all airfields with runways (once)
    DcsTheatreControl-State.txt       players (P), AI (T), weather (G/W), bullseye (B), tanker TACAN (K), range zone (Z) – every 0.5 s
    DcsTheatreControl-Menu\*.txt      F10 requests "unit|text"                 -> App
    DcsTheatreControl-Menu\*.evt      events (C;unit;crew|back|fuel|stopped, X;shot|guns|hit|kill|eject|pitbull|maddog|trashed;… AI radio, R/H/K range)  -> app
    DcsTheatreControl-Menu\*.out      Controller texts "gid|sec|text" (0 = all)   <- App (old: "gid|text")
    DcsTheatreControl-Menu\*.cmd      Commands START/WAIT/RESUME, WHEEL;unit;text (VR radio wheel), DRAW;… (F10 map)   <- App

  Plus: AI traffic at the airfields near the players, ground crew with fuel/ammo trucks and fire brigade,
  tanker and AWACS (if the mission has none), cleanup of wrecks.
]]
if DCSTC then return end
local io, os, lfs = io, os, lfs
if not (io and os and lfs) then return end
if pcall(function() assert(io.open(lfs.writedir() .. "Scripts\\DcsTheatreControl\\DcsTheatreControlOff.txt", "r")):close() end) then env.info("DCS Theatre Control: aus (Einstellungen)") return end   -- forum 0.13: switched off in the settings window, no AI muting, no F10 menu, no files
local oldMod = rawget(_G, "DCSATC") ~= nil and not (type(DCSATC) == "table" and DCSATC.tc)   -- a DCSATC that is not ours: mission script of an old DCS-ATC (manual server install) loaded first; warned about in start()
DCSTC = { tc = true, ai = {}, say = function() end }   -- ai[groupName] = "dep|dep-go|arr|arr-hold:airfield"; say: no-op until start() (1 s) replaces it, so a mission trigger never fails on it
DCSATC = DCSTC   -- old name: missions made for DCS-ATC keep working (DCSATC.say, DCSATC_CONFIG, DCSATC_OPTIONS)

-- DCS radio of the AI muted (R308/R312/R313), already from loading: DCS Theatre Control speaks for AWACS, tanker and AI flights.
-- Options as numbers like in the mission editor (me_action_db: SILENCE = 7, PROHIBIT_WP_PASS_REPORT = 19), not via AI.Option.Air.id.
-- Groups with a player stay unmuted (wingman replies). Birth handler before mission start -> also the starting lineup immediately
-- (otherwise "Overlord, on station" / "passing waypoint 1" came before the first pass); plus every 0.5 s in the first 10 s, then every 60 s.
local SILENCE, NO_WP_REPORT = 7, 19
local loud = {}   -- group name -> mission time until which the group stays audible (DCS tanker during refuelling)
local function silenceGroup(g) pcall(function()
  local c = g:getController()
  c:setOption(SILENCE, true)
  c:setOption(NO_WP_REPORT, true)
end) end
local function silenceAi(g)
  for _, u in ipairs(g:getUnits() or {}) do if u:getPlayerName() then return false end end
  if (loud[g:getName()] or 0) > timer.getTime() then return false end
  silenceGroup(g)
  return true
end
local function silenceAll()
  local n = 0
  for side = 0, 2 do
    for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.HELICOPTER }) do
      for _, g in ipairs(coalition.getGroups(side, cat) or {}) do if silenceAi(g) then n = n + 1 end end
    end
  end
  return n
end
world.addEventHandler({ onEvent = function(_, e)
  if e.id ~= world.event.S_EVENT_BIRTH or not e.initiator or not e.initiator.getGroup then return end
  pcall(function()
    local g = e.initiator:getGroup()
    if g and (g:getCategory() == Group.Category.AIRPLANE or g:getCategory() == Group.Category.HELICOPTER) then silenceAi(g) end
  end)
end })
pcall(silenceAll)
local silencedLogged
timer.scheduleFunction(function(_, t)
  local ok, n = pcall(silenceAll)
  if ok and not silencedLogged and t > 5 then silencedLogged = true env.info("DCS Theatre Control: Funkstille für " .. n .. " KI-Fluggruppen") end
  return t + (t < 10 and 0.5 or 60)
end, nil, timer.getTime() + 0.1)

local function start()
  local A = DCSTC
  A._heart = { t = -1e9, ok = true, dirLog = 0 }   -- F7: app heartbeat check (evt), lfs.dir error line
  local TMP = (os.getenv("TMP") or os.getenv("TEMP")) .. (function()   -- instance = "server2" in DcsTheatreControlOptions.lua: own exchange folder (several server instances, see the hook)
    local n = (function() local ok, o = pcall(function() return loadfile(lfs.writedir() .. "Scripts\\DcsTheatreControl\\DcsTheatreControlOptions.lua")() end) return ok and type(o) == "table" and type(o.instance) == "string" and (o.instance:gsub("[^A-Za-z0-9_%-]", "")) or "" end)()
    return n ~= "" and "\\DcsTheatreControl-" .. n or ""
  end)()
  lfs.mkdir(TMP)   -- instance folder (the hook makes it too); %TMP% itself exists
  local dir = TMP .. "\\DcsTheatreControl-Menu"
  lfs.mkdir(dir)
  local function log(s) env.info("DCS Theatre Control: " .. s) end
  local function clean(s) return (tostring(s or ""):gsub("[;|\r\n]", " ")) end
  local modex   -- #12: unit name -> board number (onboard_num) from the mission editor, built once; dynamic slots have none
  local function modexOf(name)
    if not modex then
      modex = {}
      for _, c in pairs((env.mission or {}).coalition or {}) do for _, cn in ipairs(c.country or {}) do for _, cat in ipairs({ "plane", "helicopter" }) do
        for _, g in ipairs((cn[cat] or {}).group or {}) do for _, un in ipairs(g.units or {}) do
          if un.name and un.onboard_num then modex[un.name] = tostring(un.onboard_num) end
        end end
      end end end
    end
    return modex[name] or ""
  end
  local function d2(a, b) return (a.x - b.x) ^ 2 + (a.z - b.z) ^ 2 end
  local NM = 1852

  -- Settings: default < DcsTheatreControlOptions.lua (Saved Games\DCS\Scripts\DcsTheatreControl) < DCSTC_OPTIONS from the mission < F10 menu
  local OPT = { traffic = 2, tanker = true, awacs = true, crew = false }   -- traffic: 0 off, 1 little, 2 normal, 3 lots
  pcall(function() local f = loadfile(lfs.writedir() .. "Scripts\\DcsTheatreControl\\DcsTheatreControlOptions.lua") if f then for k, v in pairs(f() or {}) do OPT[k] = v end end end)
  local mOpt = rawget(_G, "DCSTC_OPTIONS") or rawget(_G, "DCSATC_OPTIONS")
  for k, v in pairs(type(mOpt) == "table" and mOpt or {}) do OPT[k] = v end
  if not DCSTC_SPAWNTEST then OPT.traffic, OPT.tanker, OPT.awacs, OPT.arrivals = 0, false, false, nil end   -- 0.9.4: mod no longer spawns aircraft (not even via old option files); spawn code now only in missiontest
  A.opt = OPT
  -- Language of the menus (DcsTheatreControlLang.txt is written by the installer: "de" or "en")
  local LANG = "de"
  pcall(function() local h = io.open(lfs.writedir() .. "Scripts\\DcsTheatreControl\\DcsTheatreControlLang.txt", "r") if h then local s = h:read("*a") or "" h:close() if s:match("^%s*(.-)%s*$") == "en" then LANG = "en" end end end)
  local function L(de, en) return LANG == "en" and en or de end
  if oldMod then
    local w = L("DCS Theatre Control: Reste von DCS-ATC gefunden. Bitte Saved Games\\<DCS>\\Scripts\\DcsAtc und Scripts\\Hooks\\DcsAtcHook.lua löschen.",
                "DCS Theatre Control: leftovers of DCS-ATC found. Please delete Saved Games\\<DCS>\\Scripts\\DcsAtc and Scripts\\Hooks\\DcsAtcHook.lua.")
    env.info(w)
    trigger.action.outText(w, 30)
  end
  -- Modules picked in the installer or settings window (DcsTheatreControlModules.txt: "atc,awacs,…"); missing file = all on
  local MODS
  pcall(function() local h = io.open(lfs.writedir() .. "Scripts\\DcsTheatreControl\\DcsTheatreControlModules.txt", "r") if h then MODS = {} for w in (h:read("*a") or ""):lower():gmatch("%w+") do MODS[w] = true end h:close() end end)
  if MODS and not MODS.m4 then for _, m in ipairs({ "gci", "csar", "checkride", "wingman", "mission" }) do MODS[m] = true end end   -- list from before these modules (no marker m4): on, like Program.LoadModules
  if MODS and not MODS.m5 then MODS.ocs = true end   -- #66: a list from before the OCS keeps it on
  local function on(m) return not MODS or MODS[m] == true end
  if not on("crew") then OPT.crew = false end
  local function textOn(t)   -- like Program.TextOn (radio wheel): prefix = module, unprefixed = ATC; radio check, say again, debrief always
    local p = t:match("^(%a+):")
    if p == "Range" then return on("range") elseif p == "AWACS" then return on("awacs") and (not t:find("tanker") or on("tanker"))
    elseif p == "Tanker" then return on("tanker") elseif p == "Carrier" then return on("carrier") elseif p == "JTAC" then return on("jtac") elseif p == "Center" then return on("center")
    elseif t == "Ground: alert five" then return on("gci") and on("atc")
    elseif p == "CSAR" then return on("csar") elseif p == "Flight" then return on("wingman") elseif t == "checkride" then return on("checkride") elseif p == "OCS" then return on("ocs") end
    return t == "radio check" or t == "say again" or t == "debrief" or t == "mark log" or on("atc")
  end
  local onOpt = {}   -- [name] = function() – apply immediately

  local function writeFile(file, text)
    local h = io.open(file .. ".tmp", "w")
    if not h then return end
    h:write(text)
    h:close()
    os.remove(file)
    os.rename(file .. ".tmp", file)
  end
  local n = 0
  local function drop(text, ext)   -- File for the app: DcsTheatreControl-Menu\<time>-<n>.<ext>
    n = n + 1
    local f = string.format("%s\\%010d-%04d", dir, os.time(), n)
    local h = io.open(f .. ".tmp", "w")
    if not h then return end
    h:write(text)
    h:close()
    os.rename(f .. ".tmp", f .. ext)
  end
  -- F7 (review no. 10): without a running app (heartbeat "alive" older than 2 min) no file per event; SESSION/CFG still go out (the app reads them when it starts)
  local function evt(line)
    local h = A._heart   -- { t = last check, ok = app alive, dirLog = next lfs.dir error line }; a table, the chunk is at the 200-locals limit
    local t = timer.getTime()
    if t - h.t >= 1 then
      h.t = t
      local ok, a = pcall(lfs.attributes, dir .. "\\alive")
      h.ok = ok and a ~= nil and os.time() - a.modification <= 120
    end
    if h.ok or line:sub(1, 8) == "SESSION;" or line:sub(1, 4) == "CFG;" then drop(line, ".evt") end
  end
  -- For mission builders: DCSTC.say{ text, freq [, from, voice, side, group, fx] } -> one SAY line, the app speaks it over SRS on freq (B1).
  -- Input comes from mission authors: anything odd is dropped (log line), never half-sent. voice = installed model or its short name ("bryce"); side 1 red / 2 blue / nil all; group name or id; fx radio | intercom | none
  function A.say(t)
    local function no(why) log("say verworfen: " .. why) end
    if type(t) ~= "table" then return no("Tabelle erwartet") end
    local text, freq, from, voice, fx, side = type(t.text) == "string" and clean(t.text):match("^%s*(.-)%s*$") or "", t.freq, t.from == nil and "Radio" or t.from, t.voice == nil and "" or t.voice, t.fx or "radio", t.side or 0
    if text == "" or #text > 500 then return no("text leer oder ueber 500 Zeichen") end
    if type(freq) ~= "number" or not (freq >= 30 and freq <= 400) then return no("freq fehlt oder nicht 30-400 MHz") end
    if type(from) ~= "string" or #from > 40 or type(voice) ~= "string" or #voice > 40 or not voice:match("^[%w_%-%.]*$") then return no("from/voice ungueltig") end
    if fx ~= "radio" and fx ~= "intercom" and fx ~= "none" then return no("fx radio, intercom oder none") end
    if side ~= 0 and side ~= 1 and side ~= 2 then return no("side 1 oder 2") end
    local gid = 0
    if t.group ~= nil then
      local ok, g = pcall(function() return type(t.group) == "string" and Group.getByName(t.group):getID() or t.group end)
      if not (ok and type(g) == "number" and g > 0) then return no("group unbekannt") end
      gid = g
    end
    evt(string.format("SAY;%.3f;%d;%d;%s;%s;%s;%s", freq, side, gid, fx, voice, clean(from), text))
  end
  -- B3: a mission sets DCSTC_CONFIG = { Frequencies = {...}, CenterSectors = {...}, Notams = {...}, CarrierOps = "cyclic", CarrierWindowStart/Length, CarrierCycle, FlightPlans = {...} } (own global: the mission must NOT create DCSTC itself). Checked every 5 s; when it
  -- appears or changes, ONE "CFG;<json>" line goes to the app, which applies it on top of config.jsonc for this mission only. Mission authors write it: bad entries are dropped (one log line), never an error.
  do
    local last
    local function num(v, lo, hi) return type(v) == "number" and v >= lo and v <= hi end   -- false for NaN
    local function str(s) return '"' .. clean(s):gsub('[\\"]', "\\%0") .. '"' end
    local function build(c)
      local out, warn = {}, {}
      local function bad(what) warn[#warn + 1] = what end
      local known = { Frequencies = 1, CenterSectors = 1, Notams = 1, CarrierOps = 1, CarrierWindowStart = 1, CarrierWindowLength = 1, CarrierCycle = 1, FlightPlans = 1 }
      for k in pairs(c) do if not known[k] then bad("unknown key " .. tostring(k)) end end
      if type(c.Frequencies) == "table" then
        local l = {}
        for k, v in pairs(c.Frequencies) do
          if type(k) == "string" and #k <= 20 and num(v, 30, 400) then l[#l + 1] = str(k) .. string.format(":%.3f", v) else bad("Frequencies " .. tostring(k)) end
        end
        table.sort(l)
        if #l > 0 then out[#out + 1] = '"Frequencies":{' .. table.concat(l, ",") .. "}" end
      elseif c.Frequencies ~= nil then bad("Frequencies is not a table") end
      if type(c.CenterSectors) == "table" then
        local l = {}
        for i, s in ipairs(c.CenterSectors) do
          local p = {}
          if type(s) == "table" and type(s.Name) == "string" and s.Name ~= "" and #s.Name <= 40 and num(s.Freq, 30, 400) then
            p[#p + 1] = '"Name":' .. str(s.Name)
            p[#p + 1] = string.format('"Freq":%.3f', s.Freq)
            for _, f in ipairs({ "Lat", "Lon", "X", "Z" }) do if num(s[f], -1e7, 1e7) then p[#p + 1] = string.format('"%s":%.6f', f, s[f]) end end
            if num(s.RadiusNm, 1, 1000) then p[#p + 1] = string.format('"RadiusNm":%.0f', s.RadiusNm) end
            if s.Side == "blue" or s.Side == "red" then p[#p + 1] = '"Side":"' .. s.Side .. '"' end
            if s.Gci == true then p[#p + 1] = '"Gci":true' end
            l[#l + 1] = "{" .. table.concat(p, ",") .. "}"
          else bad("CenterSectors[" .. i .. "]") end
          if #l >= 20 then break end
        end
        if #l > 0 then out[#out + 1] = '"CenterSectors":[' .. table.concat(l, ",") .. "]" end
      elseif c.CenterSectors ~= nil then bad("CenterSectors is not a list") end
      if type(c.Notams) == "table" then
        local l = {}
        for k, v in pairs(c.Notams) do
          local t = {}
          for _, s in ipairs(type(v) == "table" and v or {}) do if type(s) == "string" and clean(s):match("%S") and #s <= 200 and #t < 10 then t[#t + 1] = str(s) end end
          if type(k) == "string" and #k <= 60 and #t > 0 then l[#l + 1] = str(k) .. ":[" .. table.concat(t, ",") .. "]" else bad("Notams " .. tostring(k)) end
        end
        table.sort(l)
        if #l > 0 then out[#out + 1] = '"Notams":{' .. table.concat(l, ",") .. "}" end
      elseif c.Notams ~= nil then bad("Notams is not a table") end
      local ops = type(c.CarrierOps) == "string" and c.CarrierOps:lower()   -- carrier recovery windows (cyclic ops) for this mission
      if ops == "flex" or ops == "cyclic" then out[#out + 1] = '"CarrierOps":"' .. ops .. '"' elseif c.CarrierOps ~= nil then bad("CarrierOps") end
      for _, k in ipairs({ "CarrierWindowStart", "CarrierWindowLength", "CarrierCycle" }) do
        if num(c[k], 0, 1440) then out[#out + 1] = string.format('"%s":%d', k, math.floor(c[k] + 0.5)) elseif c[k] ~= nil then bad(k) end
      end
      if type(c.FlightPlans) == "table" then   -- #79: { callsigns = { ["SPEAR-6"] = "NORTH RANGES" }, flightplans = { ["NORTH RANGES"] = { route = "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX", level = 190, ... } } }, checked by the app
        local n = 0
        local function enc(v, d)
          n = n + 1
          if n > 2000 or d > 4 then return "null" end
          if type(v) == "string" then return str(v) end
          if type(v) == "number" then return (v == v and v > -1e9 and v < 1e9) and string.format("%.6g", v) or "null" end
          if type(v) == "boolean" then return tostring(v) end
          if type(v) ~= "table" then return "null" end
          local l = {}
          if #v > 0 then
            for i = 1, math.min(#v, 50) do l[#l + 1] = enc(v[i], d + 1) end
            return "[" .. table.concat(l, ",") .. "]"
          end
          for k, x in pairs(v) do if type(k) == "string" and #k <= 60 then l[#l + 1] = str(k) .. ":" .. enc(x, d + 1) end end
          table.sort(l)
          return "{" .. table.concat(l, ",") .. "}"
        end
        out[#out + 1] = '"FlightPlans":' .. enc(c.FlightPlans, 0)
      elseif c.FlightPlans ~= nil then bad("FlightPlans is not a table") end
      return "{" .. table.concat(out, ",") .. "}", warn
    end
    timer.scheduleFunction(function(_, t)
      pcall(function()
        local c = rawget(_G, "DCSTC_CONFIG") or rawget(_G, "DCSATC_CONFIG")
        local json, warn = "{}", {}
        if type(c) == "table" then json, warn = build(c) end
        if json ~= (last or "{}") then
          last = json
          if #warn > 0 then log("DCSTC_CONFIG ignored: " .. table.concat(warn, ", ")) end
          evt("CFG;" .. json)
        elseif last == nil and #warn > 0 then
          last = "{}"
          log("DCSTC_CONFIG ignored: " .. table.concat(warn, ", "))
        end
      end)
      return t + 5
    end, nil, timer.getTime() + 2)
  end

  -- Airfields ---------------------------------------------------------------------------------------------
  local fields = {}
  for _, ab in ipairs(world.getAirbases() or {}) do
    if ab:getDesc().category == Airbase.Category.AIRDROME then
      local spots = {}
      for _, s in ipairs(ab:getParking() or {}) do
        local p = s.vTerminalPos
        spots[#spots + 1] = { x = p.x, y = p.y, z = p.z, n = s.Term_Index, t = s.Term_Type }   -- Number/type for Ground (assign parking position)
      end
      fields[#fields + 1] = { ab = ab, name = ab:getName(), id = ab:getID(), p = ab:getPoint(), spots = spots }
    end
  end
  -- DCS's own ATC muted (also carrier: Marshal/Air Boss/LSO of DCS): controllers come from DCS Theatre Control
  for _, ab in ipairs(world.getAirbases() or {}) do
    if ab:getDesc().category == Airbase.Category.AIRDROME or ab:getDesc().category == Airbase.Category.SHIP then pcall(ab.setRadioSilentMode, ab, true) end
  end
  local silence = silenceGroup
  local function nearestField(p, maxd)
    local best, bd
    for _, f in ipairs(fields) do
      local d = d2(f.p, p)
      if d < maxd ^ 2 and (not bd or d < bd) then best, bd = f, d end
    end
    return best
  end
  pcall(function()
    local l = { "M;" .. tostring(env.mission.theatre) }
    for _, f in ipairs(fields) do
      l[#l + 1] = string.format("A;%s;%.1f;%.1f;%.1f;%d;%d", f.name, f.p.x, f.p.z, f.p.y, f.id, f.ab:getCoalition())
      for _, r in ipairs(f.ab:getRunways() or {}) do
        l[#l + 1] = string.format("R;%s;%.5f;%.1f;%.1f;%.0f", tostring(r.Name), r.course, r.position.x, r.position.z, r.length)
      end
      for _, s in ipairs(f.spots) do l[#l + 1] = string.format("P;%.1f;%.1f;%d;%d", s.x, s.z, s.n or 0, s.t or 0) end
    end
    writeFile(TMP .. "\\DcsTheatreControl-Airfields.txt", table.concat(l, "\n") .. "\n")
  end)

  -- Player slots from the editor: parking spots (taboo for AI) and sides with players ------------------------
  local slots, blocked, playerSides = {}, {}, {}
  for sideName, coa in pairs(env.mission.coalition or {}) do
    for _, ctry in pairs(coa.country or {}) do
      for _, cat in ipairs({ "plane", "helicopter" }) do
        for _, g in pairs(ctry[cat] and ctry[cat].group or {}) do
          local wp = g.route and g.route.points and g.route.points[1]
          for _, u in pairs(g.units or {}) do
            if u.skill == "Client" or u.skill == "Player" then
              slots[g.name] = (slots[g.name] or 0) + 1
              playerSides[sideName == "red" and 1 or 2] = true
              if wp and wp.airdromeId and u.parking then
                blocked[wp.airdromeId] = blocked[wp.airdromeId] or {}
                blocked[wp.airdromeId][tonumber(u.parking) or -1] = true
              end
            end
          end
        end
      end
    end
  end
  if not next(playerSides) then playerSides[2] = true end

  local function countryOf(side)
    local name = side == 1 and "red" or "blue"
    local c = env.mission.coalition and env.mission.coalition[name] and env.mission.coalition[name].country
    if c and c[1] and c[1].id then return c[1].id end
    return side == 1 and country.id.RUSSIA or country.id.USA
  end

  -- F10 menu per player group (same entries and names as the app's radio wheel, Wheel.cs; parity test in the app's selftest) --------------
  -- Entry: { label, text } = command; { label, nil, { entries } } = group; { label, text, nil, "immediate"|"priority" } = emergency with type submenu;
  -- ifr = true: airfield list instead of a fixed command (R8). F10 allows 9 entries per level (R390): longer lists go into subgroups.
  -- Deliberately not here: "Settings" of the wheel (own window of the app; F10 has "Settings" below ATC). "Select airfield": sel = true, list of the nearest airfields.
  local HAS = {}   -- range zone / carrier in the mission (set below): the groups only appear then, like in the wheel
  HAS.center = (function() local th = tostring(env.mission and env.mission.theatre or "") return OPT.warbirdCenter == true or not (th == "Normandy" or th == "TheChannel" or th:find("WWII")) end)()   -- Center: not on Normandy / The Channel / WWII maps unless OPT.warbirdCenter (DcsTheatreControlOptions.lua, like config WarbirdCenter; Tower.CenterName)
  local MENU = {
    { "Ground", nil, {
      { "Request startup", "Ground: request startup" }, { "IFR clearance", "Ground: request IFR clearance", ifr = true },
      { "Request taxi", "Ground: request taxi" }, { "Vacated, taxi to parking", "Ground: runway vacated, request taxi to parking" },
      { "Progressive taxi", "Ground: request progressive taxi" }, { "Say again taxi", "Ground: say again taxi route" }, { "Request runway crossing", "Ground: request runway crossing" }, { "Hot brakes", "Ground: hot brakes" },
      { L("Alarmstart-Bereitschaft", "Alert status"), "Ground: alert five" } } },   -- R251/R297; A4 (module gci)
    { "Tower", nil, {
      { "Ready for departure", "Tower: ready for departure" }, { "Ready, closed pattern", "Tower: ready for departure, closed pattern" },
      { "Initial", "Tower: initial" }, { "Overhead", "Tower: overhead" }, { "Base, gear down", "Tower: base, gear down" },
      { "Final, gear down, full stop", "Tower: final, gear down, full stop" }, { "Base, touch and go", "Tower: base, gear down, touch and go" },
      { "Going around", "Tower: going around" },
      { "Closed / SFO", nil, {   -- R202/R204/R253
        { "Request closed", "Tower: request closed traffic" }, { "Request departure", "Tower: request departure" },   -- forum 0.13
        { "Request SFO", "Tower: request S F O" }, { "High key", "Tower: high key" },
        { "Low key, gear down", "Tower: low key, gear down" }, { "Ready, practice approach", "Tower: ready for departure, practice approach" },
        { "Ready, unrestricted climb", "Tower: ready for departure, request unrestricted climb" },
        { "Ready, tactical departure", "Tower: ready for departure, request tactical departure" },
        { L("Alarmstart anfordern", "Request scramble"), "Tower: request scramble departure" } } } } },   -- A4b
    { "Approach", nil, {
      { L("Airborne (nach Start)", "Airborne (after takeoff)"), "Approach: airborne, climbing" }, { "Inbound for landing", "Approach: inbound for landing" },
      { "Inbound, pattern work", "Approach: inbound for pattern work, touch and go" }, { "Request ILS / straight in", "Approach: request straight in" },
      { "Flight following", "Approach: request flight following" }, { L("Abmelden (cancel approach)", "Cancel approach"), "Approach: cancel approach" },
      { L("Verkehr", "Traffic"), nil, { { "Traffic in sight", "Approach: traffic in sight" }, { "Negative contact", "Approach: negative contact" } } },
      { "C R P", "Approach: C R P" },
      { L("Mehr", "More"), nil, {
        { L("Fahrt melden", "Report airspeed"), "Approach: report airspeed" }, { "Say again", "Approach: say again" }, { "Request higher", "Approach: request higher" },
        { "Leaving the zone", "Approach: leaving the control zone" } } } } },   -- R7 / N3
    { "Range", nil, {
      { "Check in", "Range: checking in" }, { "IP inbound", "Range: IP inbound" }, { "In hot", "Range: in hot" }, { "Off safe", "Range: off safe" },
      { "Check out", "Range: checking out" }, { "Check out, hung ordnance", "Range: checking out, hung ordnance" } }, need = "range" },
    { "JTAC", nil, {   -- J11: only if the own side has a JTAC / FAC(A) in the mission
      { "Check in", "JTAC: checking in" }, { "Ready to copy", "JTAC: ready to copy" }, { "Readback", "JTAC: readback" },
      { "Say again 9-line", "JTAC: say again 9-line" },
      { "Mark / laser", nil, {   -- mark type without mission edits (colours / illum from a ground JTAC, FAC(A) marks with WP)
        { "Request mark", "JTAC: request mark" }, { "Red smoke", "JTAC: request red smoke" }, { "Green smoke", "JTAC: request green smoke" },
        { "White smoke", "JTAC: request white smoke" }, { "Orange smoke", "JTAC: request orange smoke" }, { "Blue smoke", "JTAC: request blue smoke" },
        { "Illumination", "JTAC: request illum" }, { "Sparkle (IR)", "JTAC: request sparkle" }, { "Laser on", "JTAC: laser on" } } },
      { "Tally", "JTAC: tally target" }, { "In", "JTAC: in" }, { "Off", "JTAC: off" }, { "Check out", "JTAC: checking out" } }, need = "jtac" },
    { "AWACS / Tanker / Center", nil, {   -- F10 allows 9 entries per level: Center (wheel: own group) sits here
      { "AWACS", nil, {
        { "Check in", "AWACS: checking in" }, { "Picture", "AWACS: request picture" }, { "Bogey dope", "AWACS: bogey dope" }, { "Sort", "AWACS: request sort" },
        { L("Nächster Tanker", "Nearest tanker"), "AWACS: vector to tanker" }, { L("Vektor nächster Platz", "Vector nearest airfield"), "AWACS: vector to nearest airfield" },
        { "Check out", "AWACS: checking out" },
        { L("Gefecht", "Combat"), nil, {   -- LD17
          { "Committing", "AWACS: committing" }, { "Fox three", "AWACS: fox three" }, { "Splash", "AWACS: splash one" },
          { "Defending", "AWACS: missile, defending" }, { "Request support", "AWACS: request support" }, { "Unable", "AWACS: unable" },
          { "Winchester", "AWACS: winchester" }, { "Bingo, RTB", "AWACS: bingo, RTB" }, { "Say again", "AWACS: say again" } } },
        { L("Abfangführung", "Intercept"), nil, {
          { "Request vectors", "AWACS: request vectors" }, { "Stern conversion", "AWACS: request stern conversion" },
          { "Judy", "AWACS: judy" }, { "Tally", "AWACS: tally" }, { "Abort", "AWACS: abort intercept" },
          { "Identify bogey", "AWACS: request identify" }, { "Visual ID", "AWACS: visual ID" } } } } },
      { "Tanker", nil, {
        { "Request rejoin", "Tanker: request rejoin" }, { "Visual", "Tanker: visual" }, { "Observation", "Tanker: observation" },
        { "Pre-contact", "Tanker: pre contact" }, { "Refuel complete", "Tanker: refuel complete" }, { "Abort", "Tanker: abort" }, { "Say position", "Tanker: say position" } } },
      { "Center", nil, {   -- en-route controller (module center), like the radio wheel group Center
        { "Check in", "Center: checking in" }, { "Request altitude", "Center: request higher" }, { "Request direct", "Center: request direct", ifr = true },
        { "Leaving frequency", "Center: leaving frequency" } }, need = "center" },
      { "Tasking", nil, {   -- #66 Operation Command Service, like the radio wheel page Tasking; only with a task zone for the own side
        { L("Auftrag anfordern", "Request tasking"), "OCS: checking in, request tasking" }, { L("Aufträge nennen", "Say tasks"), "OCS: say available tasks" },
        { L("Kurs zum Auftrag", "Vector to task"), "OCS: request vector to task area" }, { "On station", "OCS: on station" }, { L("Auftrag erledigt", "Task complete"), "OCS: task complete" },
        { L("Auftrag abbrechen", "Abort task"), "OCS: unable, abort task" }, { L("Neuer Auftrag", "New task"), "OCS: request new tasking" },
        { "Winchester, RTB", "OCS: winchester, RTB" }, { "Check out", "OCS: checking out" } }, need = "ocs" } } },
    { "Carrier", nil, {
      { "Marshal check in", "Carrier: Marshal, checking in" }, { "See you at", "Carrier: see you at angels" },
      { "Initial", "Carrier: initial" }, { "Commencing", "Carrier: commencing" }, { "Platform", "Carrier: platform" },
      { "Ball", "Carrier: ball" }, { "Clara", "Carrier: Clara" }, { "Pigeons", "Carrier: pigeons" },
      { "Strike / Red Crown", nil, {   -- F10 allows 9 entries per level; Red Crown only with a cruiser / destroyer in the mission
        { "Strike check in", "Carrier: Strike, checking in" }, { "Strike check out", "Carrier: Strike, checking out" },
        { "Red Crown check in", "Carrier: Red Crown, checking in", need = "redcrown" }, { "Red Crown check out", "Carrier: Red Crown, checking out", need = "redcrown" } } } }, need = "carrier" },
    { L("Notfall", "Emergency"), nil, {
      { "MAYDAY", "mayday mayday mayday", nil, "immediate" }, { "PAN PAN", "pan pan, pan pan, pan pan", nil, "priority" },
      { L("Spritmangel", "Minimum fuel"), "minimum fuel" },   -- R297 like the radio wheel (Wheel.cs): R245 minimum fuel, R251 hung ordnance, R296 Flameout
      { "Hung ordnance", "Approach: hung ordnance" }, { "Flameout, high key", "Tower: flameout, high key" },
      { L("Notfall beenden", "Cancel emergency"), "cancel emergency" },
      { L("CSAR übernehmen", "CSAR pickup"), "CSAR: will pick up" }, { L("CSAR Rauch/Leuchtkugel", "CSAR smoke / flare"), "CSAR: pop smoke" } } },
    { L("Allgemein", "General"), nil, {
      { "Radio check", "radio check" }, { "Say again", "say again" }, { "QNH / weather", "request weather" },
      { L("ATIS hören", "Listen to ATIS"), "atis" }, { "Request zone transit", "Approach: request zone transit" },
      { L("Prüfflug an/aus", "Checkride on/off"), "checkride" },
      { "Select airfield", nil, sel = true },   -- airfield list instead of a fixed command (no text: not in the F10 parity list)
      { "Debriefing / Log", nil, { { "Debriefing", "debrief" }, { L("Log markieren", "Mark log"), "mark log" } } } } },   -- "mark log": time stamp in atc-log.txt for bug reports
  }
  local function prune(items)   -- modules: drop entries of deselected modules, then empty groups
    for j = #items, 1, -1 do
      local c = items[j]
      if c[3] then prune(c[3]) end
      if (c[3] and #c[3] == 0) or (not c[3] and not textOn(c.sel and "switch" or c[2])) then table.remove(items, j) end
    end
  end
  prune(MENU)
  -- Warbirds (WWII, 1944): labels and hidden entries like the radio wheel (Warbirds.cs: Labels, Hidden, HiddenPrefixes, TypePrefixes, Maps; a C# self-test compares both lists).
  -- Per player: WWII map or warbird type; OPT.warbirds "auto" (default), "on", "off" (DcsTheatreControlOptions.lua or DCSTC_OPTIONS; the app's "Warbirds" setting is not known here).
  local WB = {
    maps = { "normandy", "thechannel", "marianaswwii", "marianaislandswwii" },
    types = { "p-51", "tf-51", "p-47", "f4u", "bf-109", "fw-190", "spitfire", "i-16", "mosquito", "c-47", "a-20", "b-17", "ju-88" },
    prefixes = { "Tanker:", "Center:", "pan pan" },
    labels = {
      ["Approach"] = "Control", ["AWACS"] = "Fighter Control", ["Emergency"] = "Mayday / Emergency", ["Notfall"] = "Mayday / Emergency",
      ["Request startup"] = "Request Engine Start", ["Request taxi"] = "Request Taxi", ["Vacated, taxi to parking"] = "Clear of Runway, Taxi to Parking",
      ["Ready for departure"] = "Ready for Takeoff", ["Going around"] = "Going Around",
      ["Traffic"] = "Nearby Aircraft", ["Verkehr"] = "Nearby Aircraft", ["Traffic in sight"] = "Aircraft in Sight", ["Negative contact"] = "No Visual on Aircraft",
      ["Picture"] = "Request Tactical Picture", ["Bogey dope"] = "Request Bandit Dope", ["Vector nearest airfield"] = "Heading to Nearest Field", ["Vektor nächster Platz"] = "Heading to Nearest Field",
      ["Engine failure"] = "Engine Failure", ["Triebwerksausfall"] = "Engine Failure", ["Fuel"] = "Fuel Emergency", ["Treibstoff"] = "Fuel Emergency",
      ["Hydraulic failure"] = "Hydraulic Failure", ["Hydraulik"] = "Hydraulic Failure", ["Battle damage"] = "Battle Damage", ["Gefechtsschaden"] = "Battle Damage",
      ["Medical"] = "Medical Emergency", ["Medizinisch"] = "Medical Emergency", ["Bird strike"] = "Bird Strike", ["Vogelschlag"] = "Bird Strike",
      ["Flameout, high key"] = "Engine Out - High Key", ["Cancel emergency"] = "Cancel Emergency", ["Notfall beenden"] = "Cancel Emergency",
      ["Allgemein"] = "General", ["Select airfield"] = "Set Arrival (Ch B)", ["Platz wählen"] = "Set Arrival (Ch B)", ["QNH / weather"] = "Altimeter & Weather",
      ["Einstellungen"] = "Settings",
    },
    hide = {
      ["Ground: request IFR clearance"] = true, ["Ground: request progressive taxi"] = true, ["Ground: say again taxi route"] = true, ["Ground: hot brakes"] = true,
      ["Approach: airborne, climbing"] = true, ["Approach: inbound for landing"] = true, ["Approach: inbound for pattern work, touch and go"] = true, ["Approach: request straight in"] = true,
      ["Approach: request flight following"] = true, ["Approach: cancel approach"] = true, ["Approach: C R P"] = true, ["Approach: report airspeed"] = true, ["Approach: say again"] = true,
      ["Approach: request higher"] = true, ["Approach: leaving the control zone"] = true, ["Approach: request zone transit"] = true, ["Approach: hung ordnance"] = true,
      ["Tower: ready for departure, closed pattern"] = true, ["Tower: ready for departure, practice approach"] = true, ["Tower: ready for departure, request unrestricted climb"] = true,
      ["Tower: ready for departure, request tactical departure"] = true, ["Tower: initial"] = true, ["Tower: overhead"] = true, ["Tower: base, gear down"] = true,
      ["Tower: base, gear down, full stop"] = true, ["Tower: final, gear down, full stop"] = true, ["Tower: base, gear down, touch and go"] = true, ["Tower: request closed traffic"] = true,
      ["Tower: request departure"] = true, ["Tower: request S F O"] = true, ["Tower: high key"] = true, ["Tower: low key, gear down"] = true,
      ["AWACS: request sort"] = true, ["AWACS: vector to tanker"] = true, ["AWACS: committing"] = true, ["AWACS: fox three"] = true, ["AWACS: splash one"] = true,
      ["AWACS: missile, defending"] = true, ["AWACS: request support"] = true, ["AWACS: unable"] = true, ["AWACS: winchester"] = true, ["AWACS: bingo, RTB"] = true, ["AWACS: say again"] = true,
      ["minimum fuel"] = true, ["CSAR: will pick up"] = true, ["CSAR: pop smoke"] = true, ["atis"] = true, ["checkride"] = true,
    },
    first = { { "Inbound", "Approach: inbound for landing" }, { "Request Permission to Land", "Tower: request landing" }, { "Clear of Traffic", "Tower: leaving the pattern" } },   -- at the top of "Tower" (like the wheel)
  }
  local function isWarbird(u)
    local m = OPT.warbirds or "auto"
    if m == "off" then return false end
    if m == "on" then return true end
    local th, ty = tostring(env.mission.theatre or ""):lower(), (u and u:getTypeName() or ""):lower()
    for _, x in ipairs(WB.maps) do if th == x then return true end end
    for _, x in ipairs(WB.types) do if ty:sub(1, #x) == x then return true end end
    return false
  end
  local function wbItems(items)   -- copy of the menu: 1944 labels, modern-only entries gone (and groups that became empty)
    local o = {}
    for _, c in ipairs(items) do
      local t, hide = c[2], false
      for _, p in ipairs(WB.prefixes) do if t and t:sub(1, #p) == p and not (p == "Center:" and OPT.warbirdCenter) then hide = true end end
      if not (t and (WB.hide[t] or hide)) then
        local n = {}
        for k, v in pairs(c) do n[k] = v end
        n[1], n.wb = WB.labels[c[1]] or c[1], true
        if c[3] then n[3] = wbItems(c[3]) end
        if not (c[3] and #c[3] > 0 and #n[3] == 0) then o[#o + 1] = n end
      end
    end
    return o
  end
  local function wbMenu()
    local m = wbItems(MENU)
    for _, c in ipairs(m) do
      if c[1] == "Tower" and c[3] then for i = #WB.first, 1, -1 do table.insert(c[3], 1, { WB.first[i][1], WB.first[i][2] }) end end
    end
    return m
  end
  -- R297: like Wheel.Kinds; fuel only as MAYDAY ("mayday mayday mayday fuel, emergency fuel", R245), never as PAN
  local KINDS = { { L("Triebwerksausfall", "Engine failure"), "engine failure" }, { L("Treibstoff", "Fuel"), "emergency fuel" },
    { L("Hydraulik", "Hydraulic failure"), "hydraulic failure" }, { L("Gefechtsschaden", "Battle damage"), "battle damage" },
    { L("Medizinisch", "Medical"), "medical emergency" }, { L("Vogelschlag", "Bird strike"), "bird strike" } }
  local function send(arg)
    local a = lfs.attributes(dir .. "\\alive")
    if not a or os.time() - a.modification > 5 then
      trigger.action.outTextForGroup(arg.gid, L("DCS Theatre Control läuft nicht – Startmenü -> DCS Theatre Control starten, dann erneut senden.", "DCS Theatre Control is not running – Start menu -> Start DCS Theatre Control, then send again."), 10)
      return
    end
    local unit = arg.unit
    if not unit then   -- Group with only one player slot
      local g = Group.getByName(arg.gname)
      for _, u in ipairs(g and g:getUnits() or {}) do
        if u:getPlayerName() then unit = u:getName() break end
      end
    end
    if unit then drop(clean(unit) .. "|" .. arg.text, ".txt") end
  end
  local function onoff(b) return b and L("an", "on") or L("aus", "off") end
  local function showOpt(gid)
    trigger.action.outTextForGroup(gid, string.format(L("DCS Theatre Control: Bodenpersonal %s", "DCS Theatre Control: ground crew %s"),
      onoff(OPT.crew)), 10)
  end
  local function setOpt(a)
    if a.v == nil then OPT[a.k] = not OPT[a.k] else OPT[a.k] = a.v end
    if onOpt[a.k] then pcall(onOpt[a.k]) end
    log("Einstellung " .. a.k .. " = " .. tostring(OPT[a.k]))
    showOpt(a.gid)
  end
  local function optMenu(gid, parent)
    local m = missionCommands.addSubMenuForGroup(gid, L("Einstellungen", "Settings"), parent)
    for _, x in ipairs({ { "crew", L("Bodenpersonal an/aus", "Ground crew on/off") } }) do
      missionCommands.addCommandForGroup(gid, x[2], m, setOpt, { gid = gid, k = x[1] })
    end
    missionCommands.addCommandForGroup(gid, L("Anzeigen", "Show"), m, showOpt, gid)
  end
  local built, roots, subs = {}, {}, {}
  local function nearest(u, minM)   -- own/neutral airfields farther than minM from the unit, nearest first: { f = field, d = distance² }
    local p, side, l = u:getPoint(), u:getCoalition(), {}
    for _, f in ipairs(fields) do
      local fc = f.ab:getCoalition()
      if (fc == side or fc == 0) and d2(f.p, p) > minM ^ 2 then l[#l + 1] = { f = f, d = d2(f.p, p) } end
    end
    table.sort(l, function(x, y) return x.d < y.d end)
    return l
  end
  local function addItems(gid, parent, items, gname, unit, u)
    for _, c in ipairs(items) do
      local a = { gid = gid, gname = gname, unit = unit, text = c[2] }
      local h = c.need and HAS[c.need]   -- true, or function(side) (JTAC: own side has a living leader)
      if c.need and not (h == true or type(h) == "function" and h(u:getCoalition())) then   -- Range / Carrier / JTAC only if the mission has one
      elseif c[3] then addItems(gid, missionCommands.addSubMenuForGroup(gid, c[1], parent), c[3], gname, unit, u)
      elseif c[4] then   -- Emergency: submenu with the type (like the radio wheel), position/altitude/heading added by the app
        local k = missionCommands.addSubMenuForGroup(gid, c[1], parent)
        for _, x in ipairs(KINDS) do
          local fuel = x[2] == "emergency fuel"
          if not fuel or c[4] == "immediate" then
            missionCommands.addCommandForGroup(gid, c.wb and WB.labels[x[1]] or x[1], k, send, { gid = gid, gname = gname, unit = unit, text = c[2] .. (fuel and " fuel" or "") .. ", " .. x[2] .. ", request " .. c[4] .. " landing" })
          end
        end
      elseif c.sel then   -- Select airfield (not warbirds: Ch B there): the 8 nearest own/neutral airfields from spawn, text "switch <field>" like the wheel (carriers: wheel or by name)
        if not c.wb then
          local k, l = missionCommands.addSubMenuForGroup(gid, c[1], parent), nearest(u, 0)
          for i = 1, math.min(8, #l) do
            missionCommands.addCommandForGroup(gid, l[i].f.name, k, send, { gid = gid, gname = gname, unit = unit, text = "switch " .. l[i].f.name })
          end
        end
      elseif c.ifr then   -- R8: en-route clearance with destination: own/neutral airfields by distance from spawn, first without destination (app: nearest in departure direction)
        local k, l = missionCommands.addSubMenuForGroup(gid, c[1], parent), nearest(u, 5000)
        missionCommands.addCommandForGroup(gid, L("Nächster in Abflugrichtung", "Next in departure direction"), k, send, a)
        for i = 1, math.min(8, #l) do
          missionCommands.addCommandForGroup(gid, l[i].f.name, k, send, { gid = gid, gname = gname, unit = unit, text = c[2] .. " to " .. l[i].f.name })
        end
      else
        missionCommands.addCommandForGroup(gid, c[1], parent, send, a)
      end
    end
  end
  local function addMenu(gid, parent, gname, unit, u)
    addItems(gid, parent, isWarbird(u) and wbMenu() or MENU, gname, unit, u)
    if not unit and on("crew") then optMenu(gid, parent) end
  end
  local function buildMenu(g, u)
    local gid, gname = g:getID(), g:getName()
    if (slots[gname] or 1) <= 1 then
      if not built[gid] then
        built[gid] = true
        addMenu(gid, missionCommands.addSubMenuForGroup(gid, "DCS Theatre Control"), gname, nil, u)
      end
      return
    end
    local key = u:getName()   -- several players in a group: one submenu per player
    for k, s in pairs(subs) do   -- player changed aircraft: group menus are shared, so drop the submenu of a unit that has no player any more (forum Killg0re NL)
      if s.gid == gid and k ~= key then
        local o = Unit.getByName(k)
        if not (o and o:isExist() and o:getPlayerName()) then missionCommands.removeItemForGroup(gid, s.path); subs[k], built[k] = nil, nil end
      end
    end
    if built[key] then return end
    built[key] = true
    if not roots[gid] then roots[gid] = missionCommands.addSubMenuForGroup(gid, "DCS Theatre Control"); if on("crew") then optMenu(gid, roots[gid]) end end
    local cs = (tostring(u:getCallsign() or key):gsub("^(%a+)(%d)(%d)$", "%1 %2-%3"))
    local path = missionCommands.addSubMenuForGroup(gid, cs, roots[gid])
    subs[key] = { gid = gid, path = path }
    addMenu(gid, path, gname, key, u)
  end

  -- Weather, Bullseye, tanker TACAN -------------------------------------------------------------------
  local wx = env.mission.weather or {}
  local cl = wx.clouds or {}
  local cover = (cl.preset and 1) or (((cl.density or 0) > 0) and 1 or 0)
  -- R367: ceiling only with BKN/OVC in the lowest layer; presets 1-5 are FEW/SCT (METAR in Config/Effects/clouds.lua), SCT/BKN counts as ceiling; legacy clouds from density 5/10
  local fewSct = { Preset1 = true, Preset2 = true, Preset3 = true, Preset4 = true, Preset5 = true }
  local ceil = cl.preset and (fewSct[cl.preset] and 0 or 1) or (((cl.density or 0) >= 5) and 1 or 0)
  local beacons = {}
  local wbSlot = false   -- a warbird slot exists: the app gets the enemy ground groups (H lines) for the Fighter Control ground report
  local function scan(t, gname)
    for _, v in pairs(t) do
      if type(v) == "table" then
        if v.id == "ActivateBeacon" and v.params and v.params.channel then
          beacons[#beacons + 1] = string.format("K;%s;%d%s", clean(gname), v.params.channel, v.params.modeChannel or "X")
        else scan(v, gname) end
      end
    end
  end
  -- Warbirds (WWII) part 4: SCR-522 crystals of a warbird player slot -> "X;unit;type;home;dest;A;B;C;D" (MHz) for the app. Ch A-D = channels 1-4 of the unit's Radio table in the mission, otherwise per type;
  -- home = airfield nearest to the spawn point (12 km), dest = last Land waypoint of the route (airdromeId, else nearest airfield within 10 km). Addon DCS-ATC-WWII by boatmpls (GPL-3.0).
  local function normMhz(v)
    local n = tonumber(v)
    if not n or n <= 0 then return nil end
    if n > 1000000 then n = n / 1000000 elseif n > 1000 then n = n / 1000 end
    if n < 20 or n > 500 then return nil end
    return math.floor(n * 1000 + 0.5) / 1000
  end
  local function crystalLine(u, g)
    local ty = tostring(u.type or "")
    local def = ty:find("^P%-47") and { 105, 124, 125, 126 } or ty:find("^Spitfire") and { 105, 124, 121, 131 } or { 105, 124, 122, 125 }
    local ch = {}
    for _, r in pairs(u.Radio or {}) do
      for i = 1, 4 do if type(r) == "table" and type(r.channels) == "table" and not ch[i] then ch[i] = normMhz(r.channels[i] or r.channels[tostring(i)]) end end
    end
    local home = nearestField({ x = u.x or 0, z = u.y or 0 }, 12000)
    local dest
    local pts = g.route and g.route.points or {}
    for i = #pts, 1, -1 do
      local wp = pts[i]
      if wp.type == "Land" or wp.action == "Landing" then
        for _, f in ipairs(fields) do if wp.airdromeId and f.id == wp.airdromeId then dest = f end end
        dest = dest or (wp.x and nearestField({ x = wp.x, z = wp.y }, 10000))
        break
      end
    end
    return string.format("X;%s;%s;%s;%s;%.3f;%.3f;%.3f;%.3f", clean(u.name), clean(ty), clean(home and home.name), clean(dest and dest.name), ch[1] or def[1], ch[2] or def[2], ch[3] or def[3], ch[4] or def[4])
  end
  for _, coa in pairs(env.mission.coalition or {}) do
    for _, ctry in pairs(coa.country or {}) do
      for _, g in pairs(ctry.plane and ctry.plane.group or {}) do
        for _, u in ipairs(g.units or {}) do
          local ty = tostring(u.type or ""):lower()
          if (u.skill == "Client" or u.skill == "Player") and u.name then
            for _, x in ipairs(WB.types) do if ty:sub(1, #x) == x then beacons[#beacons + 1] = crystalLine(u, g) wbSlot = true break end end
          end
        end
        scan(g.route or {}, g.name)
        if (g.task == "AWACS" or g.task == "Refueling") and g.frequency then beacons[#beacons + 1] = string.format("F;%s;%.3f%s", clean(g.name), g.frequency, g.task == "Refueling" and ";t" or "") end   -- AWACS/tanker radio (MHz)
      end
    end
  end
  -- Carrier (M5): radio, TACAN, ICLS from the mission editor; position comes as a C line with the state
  local boats, boatRoute, cvUnits, cvBound, gfreq, cvNoTurn = {}, {}, {}, {}, {}, {}   -- cvNoTurn: CVTURN rejected because of land ahead (C line, Marshal then states the real BRC); cvBound: AI group with landing waypoint on a carrier (flag "cv"); gfreq: group -> radio MHz
  local function isCarrier(t) return t:find("CVN") or t:find("Stennis") or t:find("Forrestal") or t:find("KUZNECOW") or t:find("CV_1143") or t:find("LHA_Tarawa") end
  local function isRadar(t) return t:find("TICONDEROG") or t:find("Arleigh_Burke") or t:find("PERRY") end   -- Red Crown (plan E9): cruiser / destroyer with air search radar; R line only for these
  local radar = {}   -- group -> radio MHz from the editor (0 = none: app takes Frequencies.RedCrown)
  local function findTask(t, id)
    for _, v in pairs(t) do
      if type(v) == "table" then
        if v.id == id and v.params then return v.params end
        local r = findTask(v, id)
        if r then return r end
      end
    end
  end
  for _, coa in pairs(env.mission.coalition or {}) do
    for _, ctry in pairs(coa.country or {}) do
      for _, g in pairs(ctry.ship and ctry.ship.group or {}) do
        local u1 = g.units and g.units[1]
        if u1 and isCarrier(u1.type or "") then
          local tb, ic = findTask(g.route or {}, "ActivateBeacon"), findTask(g.route or {}, "ActivateICLS")
          boatRoute[g.name] = g.route and g.route.points   -- for CVRESUME after the recovery
          for _, u in ipairs(g.units) do if u.unitId then cvUnits[u.unitId] = true end end
          boats[g.name] = string.format("%.3f;%s;%s", (u1.frequency or 0) / 1e6,
            tb and tb.channel and (tb.channel .. (tb.modeChannel or "X")) or "", ic and ic.channel or "")
        elseif u1 and isRadar(u1.type or "") then radar[g.name] = (u1.frequency or 0) / 1e6
        end
      end
    end
  end
  local gtask = {}   -- group -> editor task (R376: only CAP/sweep/escort/intercept flights check in and commit)
  HAS.carrier = next(boats) ~= nil   -- R390: F10 shows Carrier only then
  HAS.redcrown = next(radar) ~= nil   -- F10 Red Crown entries only with such a ship in the mission
  for _, coa in pairs(env.mission.coalition or {}) do
    for _, ctry in pairs(coa.country or {}) do
      for _, cat in ipairs({ "plane", "helicopter", "vehicle" }) do
        for _, g in pairs(ctry[cat] and ctry[cat].group or {}) do
          for _, p in ipairs(g.route and g.route.points or {}) do
            if p.type == "Land" and (cvUnits[p.linkUnit] or cvUnits[p.helipadId]) then cvBound[g.name] = true end
          end
          gfreq[g.name] = tonumber(g.frequency) or 0
          gtask[g.name] = g.task or ""
        end
      end
    end
  end

  -- AI radio (KI-FUNK-PLAN): shots, hits, kills, ejections from/at AI aircraft -> "X;..." to the app ----------------
  local WC, MC, GT = Weapon and Weapon.Category or {}, Weapon and Weapon.MissileCategory or {}, Weapon and Weapon.GuidanceType or {}
  local function enum(t, v) for k, x in pairs(t) do if x == v then return k:lower() end end return "" end   -- RADAR_ACTIVE -> "radar_active"
  local function air(o)
    local ok, r = pcall(function() return o:getCategory() == Object.Category.UNIT and (o:getDesc().category or 9) <= 1 end)   -- Aircraft/helicopter
    return ok and r
  end
  local function isAi(o) return air(o) and not o:getPlayerName() end
  local jLeaders = {}   -- JTAC leaders (filled below); here so that player hits on ground targets reach the app for BDA (R416)
  local function uname(o) local ok, n = pcall(function() return o:getName() end) return ok and clean(n) or "" end
  local function gname(o) local ok, n = pcall(function() return o:getGroup():getName() end) return ok and clean(n) or "" end
  local ammo, tracked, fmax, lastHit, ejected = {}, {}, {}, {}, {}   -- lastHit: target -> last X;hit (R382); ejected: unit -> pilot out (R361); fmax: unit -> internal tank kg (LK15); ammo: unit -> "fox3/fox1/fox2/Kanone/Luft-Boden"; tracked: air-to-air missiles (Pitbull, Trashed)
  local function ammoOf(u)
    local n = { 0, 0, 0, 0, 0 }
    for _, a in ipairs(u:getAmmo() or {}) do
      local d, c = a.desc or {}, a.count or 0
      local k = d.category == WC.SHELL and 4 or (d.category == WC.MISSILE and d.missileCategory == MC.AAM)
                and (d.guidance == GT.RADAR_ACTIVE and 1 or d.guidance == GT.RADAR_SEMI_ACTIVE and 2 or 3) or 5
      n[k] = n[k] + c
    end
    return table.concat(n, "/")
  end
  world.addEventHandler({ onEvent = function(_, e) pcall(function()
    local E, u, t = world.event, e.initiator, e.target
    if e.id == E.S_EVENT_SHOT and e.weapon then
      local w = e.weapon
      local d = w:getDesc() or {}
      t = w.getTarget and w:getTarget()
      if not (isAi(u) or isAi(t)) then return end
      ammo[uname(u)] = nil
      local p = u:getPoint()
      local active = d.category == WC.MISSILE and d.missileCategory == MC.AAM and d.guidance == GT.RADAR_ACTIVE
      evt(string.format("X;shot;%s;%s;%d;%s;%s;%s;%s;%s;%s;%.0f;%.0f", uname(u), gname(u), u:getCoalition(), clean(w:getTypeName()),
        enum(WC, d.category), enum(MC, d.missileCategory), enum(GT, d.guidance), uname(t), gname(t), p.x, p.z))
      if active and not t then evt("X;maddog;" .. uname(u)) end
      if d.category == WC.MISSILE and d.missileCategory == MC.AAM and t and #tracked < 40 then
        tracked[#tracked + 1] = { w = w, id = w.id_, t = t, unit = uname(u), active = active, at = timer.getTime() }
      end
    elseif e.id == E.S_EVENT_SHOOTING_START then
      if isAi(u) then evt(string.format("X;guns;%s;%s;%d;%s;%s", uname(u), gname(u), u:getCoalition(), uname(t), air(t) and "air" or "ground")) end
    elseif e.id == E.S_EVENT_SHOOTING_END then
      ammo[uname(u)] = nil
    elseif e.id == E.S_EVENT_HIT then
      local wid = e.weapon and e.weapon.id_
      for _, m in ipairs(tracked) do if wid and m.id == wid then m.hit = true end end
      if not (isAi(u) or isAi(t) or #jLeaders > 0 and air(u) and not air(t)) then return end   -- R416: player on ground targets for the JTAC BDA
      local life = 1
      pcall(function() life = t:getLife() / math.max(1, t:getLife0()) end)
      local lh, now = lastHit[uname(t)], timer.getTime()   -- R382: gun bursts give dozens of hits per second -> one event per target and second unless the damage jumps
      if lh and now - lh.at < 1 and math.abs(lh.life - life) <= 0.05 then return end
      lastHit[uname(t)] = { at = now, life = life }
      local wn = e.weapon_name   -- #97: online the weapon object is missing or already gone (its methods raise an error), DCS then only gives the name
      pcall(function() wn = e.weapon:getTypeName() end)
      evt(string.format("X;hit;%s;%s;%s;%s;%s;%.2f", uname(u), gname(u), uname(t), gname(t), clean(wn), life))
    elseif e.id == E.S_EVENT_KILL then
      if not (isAi(u) or isAi(t) or #jLeaders > 0 and air(u) and not air(t)) then return end
      local ty = ""
      pcall(function() ty = clean(t:getTypeName()) end)
      local tc = 0
      pcall(function() tc = t:getCoalition() end)
      evt(string.format("X;kill;%s;%s;%s;%s;%s;%d;%d", uname(u), gname(u), uname(t), gname(t), ty, air(t) and 1 or 0, tc))   -- J9: victim side for check fire
    elseif e.id == E.S_EVENT_EJECTION then
      if not air(u) then return end   -- also players (N45): the app finds the player via the unit
      local p = u:getPoint()
      ejected[uname(u)] = true
      local ok, st = pcall(land.getSurfaceType, { x = p.x, y = p.z })
      evt(string.format("X;eject;%s;%s;%.0f;%.0f;%d", uname(u), gname(u), p.x, p.z, ok and (st == 2 or st == 3) and 1 or 0))   -- R361: 1 = over water (SurfaceType 2/3)
    elseif e.id == (E.S_EVENT_LANDING_AFTER_EJECTION or 31) and u then
      local p = u:getPoint()   -- FI6: where the chute came down (initiator = the pilot), the app takes the nearest survivor
      evt(string.format("X;chute;%.0f;%.0f", p.x, p.z))
    elseif e.id == E.S_EVENT_PILOT_DEAD and ejected[uname(u)] then
      ejected[uname(u)] = nil
      evt("X;pilotdead;" .. uname(u))   -- R361: no SAR call for a dead pilot
    end
  end) end })
  -- every 0.5 s: active missile closer than 10 NM to the target -> Pitbull; missile gone without a hit, target alive -> Trashed
  local function track(m, now)   -- true = done
    if m.w:isExist() then
      if m.active and not m.pit and m.t:isExist() then
        local a, b = m.w:getPoint(), m.t:getPoint()
        if (a.x - b.x) ^ 2 + (a.y - b.y) ^ 2 + (a.z - b.z) ^ 2 < (10 * NM) ^ 2 then
          m.pit = true
          if now - m.at > 3 then evt("X;pitbull;" .. m.unit .. ";" .. uname(m.t)) end   -- shot down within 10 NM: no own Pitbull call; target: its "defending" (R379)
        end
      end
      return now - m.at > 120
    end
    m.gone = m.gone or now
    if now - m.gone < 2 then return false end   -- hits/kills come shortly after disappearing
    if not m.hit and m.t:isExist() then evt("X;trashed;" .. m.unit .. ";" .. uname(m.t)) end
    return true
  end
  local function trackWeapons()
    for i = #tracked, 1, -1 do
      local ok, done = pcall(track, tracked[i], timer.getTime())
      if done or not ok then table.remove(tracked, i) end
    end
  end
  local cvPts, cvNear = {}, false   -- R27: carrier of this state; player under 2 NM in the air -> state every 0.25 s (LSO)
  local function carriers(l)
    cvPts = {}
    for side = 1, 2 do
      for _, g in ipairs(coalition.getGroups(side, Group.Category.SHIP) or {}) do
        for _, u in ipairs(g:getUnits() or {}) do
          if radar[g:getName()] and u:isExist() and isRadar(u:getTypeName()) then   -- Red Crown ship: R;unit;group;type;x;z;side;freq (the GCI line is R;side)
            local p = u:getPoint()
            l[#l + 1] = string.format("R;%s;%s;%s;%.1f;%.1f;%d;%.3f", clean(u:getName()), clean(g:getName()), clean(u:getTypeName()), p.x, p.z, side, radar[g:getName()])
          end
          if u:isExist() and isCarrier(u:getTypeName()) then
            local p, pos, v = u:getPoint(), u:getPosition(), u:getVelocity()
            cvPts[#cvPts + 1] = p
            local hdg = math.atan2(pos.x.z, pos.x.x)
            if hdg < 0 then hdg = hdg + 2 * math.pi end
            local w = atmosphere.getWind({ x = p.x, y = p.y + 20, z = p.z })   -- Wind at the deck (carrier into the wind)
            local _, pa = atmosphere.getTemperatureAndPressure({ x = p.x, y = 0, z = p.z })   -- Air pressure at sea level (altimeter)
            l[#l + 1] = string.format("C;%s;%s;%s;%.1f;%.1f;%.4f;%.1f;%d;%s;%.1f;%.1f;%.0f;%d", clean(u:getName()), clean(g:getName()), clean(u:getTypeName()),
              p.x, p.z, hdg, math.sqrt(v.x * v.x + v.z * v.z), side, boats[g:getName()] or "0;;", w.x, w.z, pa, cvNoTurn[g:getName()] and 1 or 0)
          end
        end
      end
    end
  end
  -- Carrier into the wind (M5): CVTURN;group;course rad;kt -> 50 NM straight; CVRESUME;group -> mission route from the next waypoint
  local function carrierCmd(line)
    local dv = line:match("^DIVERT;([^;]+)")   -- AI after three waveoffs (M6): to the nearest own/neutral airfield
    if dv then
      local g = Group.getByName(dv)
      local u = g and g:getUnit(1)
      if not u then return end
      local p, best, bd = u:getPoint(), nil, math.huge
      for _, f in ipairs(fields) do
        local c = f.ab:getCoalition()
        if (c == 0 or c == u:getCoalition()) and d2(f.p, p) < bd then best, bd = f, d2(f.p, p) end
      end
      if not best then return end
      cvBound[dv] = nil
      g:getController():setTask({ id = "Mission", params = { route = { points = {
        { x = p.x, y = p.z, alt = p.y, type = "Turning Point", action = "Turning Point", speed = 150 },
        { x = best.p.x, y = best.p.z, alt = best.p.y, type = "Land", action = "Landing", airdromeId = best.id, speed = 120 } } } } })
      return best
    end
    local name, h, kt = line:match("^CVTURN;([^;]+);([%d%.%-]+);([%d%.]+)")
    local g = Group.getByName(name or line:match("^CVRESUME;([^;]+)") or "")
    if not g or not g:getUnit(1) then return end
    cvNoTurn[g:getName()] = nil
    local p, pts = g:getUnit(1):getPoint(), nil
    if name then
      h, kt = tonumber(h), tonumber(kt) * 0.514444
      local len = 50   -- Leg in NM; land ahead (check every 5 NM): ends 2 NM before the last water point, land already at 5 NM -> do not turn
      for d = 5, 50, 5 do
        local ok, st = pcall(land.getSurfaceType, { x = p.x + math.cos(h) * d * NM, y = p.z + math.sin(h) * d * NM })
        if ok and st ~= 2 and st ~= 3 then   -- SurfaceType: 2 SHALLOW_WATER, 3 WATER, otherwise land/road/runway
          len = d - 7
          break
        end
      end
      if len < 1 then cvNoTurn[name] = true log("CVTURN " .. name .. ": Land voraus, nicht gedreht") return end
      pts = { { x = p.x, y = p.z, type = "Turning Point", action = "Turning Point", speed = kt },
              { x = p.x + math.cos(h) * len * NM, y = p.z + math.sin(h) * len * NM, type = "Turning Point", action = "Turning Point", speed = kt } }
    else
      local r, best, bd = boatRoute[g:getName()] or {}, nil, math.huge
      for i, w in ipairs(r) do local d = (w.x - p.x) ^ 2 + (w.y - p.z) ^ 2 if d < bd then best, bd = i, d end end
      if not best or best >= #r then return end   -- Route finished: stays in the wind
      pts = { { x = p.x, y = p.z, type = "Turning Point", action = "Turning Point", speed = r[best + 1].speed or 10 } }
      for i = best + 1, #r do pts[#pts + 1] = { x = r[i].x, y = r[i].y, type = "Turning Point", action = "Turning Point", speed = r[i].speed or 10 } end
    end
    g:getController():setTask({ id = "Mission", params = { route = { points = pts } } })
  end

  -- Range (A17, from KutaisiATC.lua): trigger zone with the word "Range" in its name (circle or quad: farthest corner point) -> Z line; without a zone no range controller.
  -- Impacts of players' bombs/missiles/air-to-ground guided weapons in it: distance and clock position (12 = approach direction) to the nearest ground, ship or static target of the opposing side in the zone,
  -- flight time (the app checks the clearance for the drop, R58); gun hits and kills in the zone -> R/H/K events. Only measure, spawn nothing.
  -- #56: every zone with the word Range is one range (RZS, 0-based index in the events); the zone name gives name and frequency in the app ("Range 62 268.5").
  local RZS = {}
  for _, z in ipairs(env.mission.triggers and env.mission.triggers.zones or {}) do
    if tostring(z.name or ""):lower():find("%f[%a]range%f[%A]") then   -- the word "range" anywhere ("Dogbone Range 268.5"), not "Orange"/"Ranger"
      local r = z.radius or 0
      for _, v in ipairs(z.verticies or {}) do r = math.max(r, math.sqrt((v.x - z.x) ^ 2 + (v.y - z.y) ^ 2)) end
      RZS[#RZS + 1] = { x = z.x, z = z.y, r = r, name = clean(z.name), threat = tostring(z.name):lower():find("%f[%a]threat%f[%A]") ~= nil }   -- #92: "Threat Range"
    end
  end
  HAS.range = #RZS > 0   -- R390: F10 shows Range only then
  if #RZS > 0 then
    local function zoneOf(p)   -- index (0-based) of the zone whose centre is nearest among those the point is in (r + 1500 m), else nil
      local best, bd
      for i, z in ipairs(RZS) do
        local d = (p.x - z.x) ^ 2 + (p.z - z.z) ^ 2
        if d < (z.r + 1500) ^ 2 and (not bd or d < bd) then best, bd = i - 1, d end
      end
      return best
    end
    local function inRange(p) return zoneOf(p) ~= nil end
    local function nearestTarget(p, side, zi)   -- R369: ground groups, ships and static objects of the opposing side; #56: only targets in the same zone
      local best, bd = nil, 1e9
      local function scan(units)
        for _, u in ipairs(units) do
          local q = u:getPoint()
          local d = math.sqrt((p.x - q.x) ^ 2 + (p.z - q.z) ^ 2)
          if d < bd and zoneOf(q) == zi then best, bd = u, d end
        end
      end
      for _, cat in ipairs({ Group.Category.GROUND, Group.Category.SHIP }) do
        for _, g in ipairs(coalition.getGroups(3 - side, cat) or {}) do scan(g:getUnits() or {}) end
      end
      scan(coalition.getStaticObjects and coalition.getStaticObjects(3 - side) or {})
      return best, bd
    end
    local function track(w, unit, hdg, side)
      local last, vel, wname, t0 = nil, nil, clean(w:getTypeName()), timer.getTime()
      timer.scheduleFunction(function(_, t)
        if w:isExist() then last, vel = w:getPoint(), w:getVelocity(); return t + 0.05 end
        if not last then return end
        local ip = last
        local sp = math.sqrt(vel.x ^ 2 + vel.y ^ 2 + vel.z ^ 2)
        if sp > 1 then ip = land.getIP(last, { x = vel.x / sp, y = vel.y / sp, z = vel.z / sp }, sp * 0.1 + 30) or last end
        local zi = zoneOf(ip)
        if not zi then return end
        local tgt, d = nearestTarget(ip, side, zi)
        if not tgt or d > 500 then evt(string.format("R;%s;%s;-1;0;;%.1f;%d", unit, wname, t - t0, zi)) return end
        local q = tgt:getPoint()
        local clock = math.floor(((math.deg(math.atan2(ip.z - q.z, ip.x - q.x)) - hdg) % 360) / 30 + 0.5) % 12
        evt(string.format("R;%s;%s;%.0f;%d;%s;%.1f;%d", unit, wname, d, clock == 0 and 12 or clock, clean(tgt:getTypeName()), t - t0, zi))
      end, nil, timer.getTime() + 0.05)
    end
    -- #92 (OwlRetnek): threat range, stage 1. Ground groups in a zone "Threat Range ..." hold fire. Groups with surface-to-air missiles (2026-12-23): nobody checked in = shut down
    -- (alarm state green), a player checked in (THREAT command 1 from the app) = up (red) but on hold, a player in hot (2) = weapons free. Their missiles are destroyed 200 m before
    -- a checked-in player (T event = simulated kill). Guns stay on hold: their hits cannot be undone. A player who did not check in is not protected.
    -- State in A._threat (the chunk is at the 200-locals limit): on[zone 1-based] = { [unit name] = 1 checked in | 2 in hot }, sam[group name] = has (had) missiles,
    -- up[group name] = alarm state set last, air[unit name] = missiles guided on him { n in flight, miss, kill }
    A._threat = { on = {}, sam = {}, up = {}, air = {} }
    A._threat.roe = function()
      local ROE = AI.Option.Ground.val.ROE
      for i, z in ipairs(RZS) do
        if z.threat then
          local on = A._threat.on[i] or {}
          for n in pairs(on) do local pu = Unit.getByName(n) if not (pu and pu:isExist()) then on[n] = nil end end   -- player gone: no longer protected
          local hot, up = false, next(on) ~= nil
          for _, st in pairs(on) do if st == 2 then hot = true end end
          for side = 1, 2 do
            for _, g in ipairs(coalition.getGroups(side, Group.Category.GROUND) or {}) do pcall(function()
              local inside, gn = false, g:getName()
              for _, gu in ipairs(g:getUnits() or {}) do
                local q = gu:getPoint()
                if (q.x - z.x) ^ 2 + (q.z - z.z) ^ 2 < z.r ^ 2 then inside = true end
                for _, a in ipairs(gu:getAmmo() or {}) do if (a.desc or {}).category == Weapon.Category.MISSILE then A._threat.sam[gn] = true end end   -- stays set while it reloads
              end
              if not inside then return end
              local c, sam = g:getController(), A._threat.sam[gn]
              c:setOption(AI.Option.Ground.id.ROE, hot and sam and ROE.OPEN_FIRE or ROE.WEAPON_HOLD)
              if sam and A._threat.up[gn] ~= up then
                A._threat.up[gn] = up
                c:setOption(AI.Option.Ground.id.ALARM_STATE, up and AI.Option.Ground.val.ALARM_STATE.RED or AI.Option.Ground.val.ALARM_STATE.GREEN)
              end
            end) end
          end
        end
      end
      return timer.getTime() + 10   -- late-activated groups, players gone
    end
    for _, z in ipairs(RZS) do if z.threat then timer.scheduleFunction(A._threat.roe, nil, timer.getTime() + 1) break end end
    world.addEventHandler({ onEvent = function(_, e) pcall(function()
      if e.id ~= world.event.S_EVENT_SHOT or not (e.weapon and e.initiator and e.initiator.getPoint) or (e.weapon:getDesc() or {}).category ~= Weapon.Category.MISSILE then return end
      if e.initiator.getPlayerName and e.initiator:getPlayerName() or e.initiator.inAir and e.initiator:inAir() then return end   -- #92 (OwlRetnek 2026-12-13): only the range's ground/ship launches, not the player's own Shrike/Maverick (destroyed right after the launch)
      local ip, zi = e.initiator:getPoint(), nil
      for i, z in ipairs(RZS) do if z.threat and (ip.x - z.x) ^ 2 + (ip.z - z.z) ^ 2 < z.r ^ 2 then zi = i end end
      if not zi then return end
      local w, wn = e.weapon, clean(e.weapon:getTypeName())
      local who, tn = {}, nil   -- protected players: everybody checked in since the launch, also when he checks out with the missile in the air; tn: the one it is guided on
      local function done(kill)   -- 2026-12-23: the last missile guided on him is gone without a simulated kill = evaded (TD event)
        local m = tn and A._threat.air[tn]
        if not m then return end
        m.n = m.n - 1
        if kill then m.kill = true else m.miss = m.miss + 1 end
        if m.n > 0 then return end
        A._threat.air[tn] = nil
        if not m.kill then evt(string.format("TD;%s;%s;%d;%d", tn, wn, zi - 1, m.miss)) end
      end
      timer.scheduleFunction(function(_, t)
        if not w:isExist() then done() return end
        local p = w:getPoint()
        for n in pairs(A._threat.on[zi] or {}) do who[n] = true end
        if not tn then pcall(function()
          local g = w:getTarget():getName()
          if who[g] then
            tn = g
            A._threat.air[g] = A._threat.air[g] or { n = 0, miss = 0 }
            A._threat.air[g].n = A._threat.air[g].n + 1
          end
        end) end
        for n in pairs(who) do
          local pu = Unit.getByName(n)
          if pu and pu:isExist() then
            local q = pu:getPoint()
            if (p.x - q.x) ^ 2 + (p.y - q.y) ^ 2 + (p.z - q.z) ^ 2 < 200 ^ 2 then w:destroy() evt(string.format("T;%s;%s;%d", n, wn, zi - 1)) done(true) return end
          end
        end
        return t + 0.05
      end, nil, timer.getTime() + 0.05)
    end) end })
    -- #97 (LtJaeger 2026-12-22): online his strafing passes scored nothing, the server's log had no H event. DCS can deliver a client's hit there without the weapon, with a weapon
    -- that is gone already (its methods raise an error) or with the shooter's aircraft as the weapon. Such a hit counts as a gun hit, unless a bomb, rocket or missile of the player
    -- is in the air or was up to 10 s ago (cluster bomblets, late event). Returns: gun hit, weapon known
    A._busy = {}   -- unit name -> until when
    A._gunHit = function(e, u)
      local cat
      pcall(function() if not e.weapon.getPlayerName then cat = e.weapon:getDesc().category end end)
      if cat then return cat == Weapon.Category.SHELL, true end
      return timer.getTime() >= (A._busy[u:getName()] or 0), false
    end
    world.addEventHandler({ onEvent = function(_, e) pcall(function()
      local u = e.initiator
      if not u and e.id == world.event.S_EVENT_HIT and e.weapon and e.weapon.getPlayerName then u = e.weapon end
      if not (u and u.getPlayerName and u:getPlayerName()) then return end
      local E = world.event
      if e.id == E.S_EVENT_SHOT and e.weapon then
        local d, w, un = e.weapon:getDesc() or {}, e.weapon, u:getName()
        if d.category ~= Weapon.Category.SHELL then
          A._busy[un] = timer.getTime() + 10
          timer.scheduleFunction(function(_, t)
            if not w:isExist() then return end
            local v = w:getVelocity()
            if v.x ^ 2 + v.y ^ 2 + v.z ^ 2 > 30 ^ 2 then A._busy[un] = t + 10 end   -- slower than 30 m/s: an illumination flare on its parachute, burns for minutes and hits nothing
            return t + 1
          end, nil, timer.getTime() + 1)
        end
        if d.category == Weapon.Category.BOMB or d.category == Weapon.Category.ROCKET or (d.category == Weapon.Category.MISSILE and d.missileCategory == Weapon.MissileCategory.OTHER) then
          local pos = u:getPosition()
          track(w, clean(un), math.deg(math.atan2(pos.x.z, pos.x.x)), u:getCoalition())
        end
      elseif e.id == E.S_EVENT_HIT and e.target and e.target.getPoint and inRange(e.target:getPoint()) then
        local gun, known = A._gunHit(e, u)
        if gun then evt(string.format("H;%s;%s;%d%s", clean(u:getName()), clean(e.target:getTypeName()), zoneOf(e.target:getPoint()), known and "" or ";?" .. clean(e.weapon_name))) end   -- fifth field only for the log: weapon unknown, the name DCS gives
      elseif e.id == E.S_EVENT_KILL and e.target and e.target.getPoint and inRange(e.target:getPoint()) then
        local tc = 0   -- R369: coalition of the destroyed object (the app scores only the opposing side)
        pcall(function() tc = e.target:getCoalition() end)
        evt(string.format("K;%s;%s;%d;%d", clean(u:getName()), clean(e.target:getTypeName()), tc, zoneOf(e.target:getPoint())))
      end
    end) end })
  end

  local G, W, wTime, LL = "G;0;0;80000", {}, -100, nil
  -- Warbirds part 5: ground and ship groups of both sides, every 30 s: H;side;kind;units;moving;x;z;heading (kind = main unit: tanks, armor, flak, artillery, convoy, infantry, ships, ground)
  local hLines, hTime = {}, -100
  local HKIND = { { "Tanks", "tanks" }, { "HeavyArmoredUnits", "tanks" }, { "IFV", "armor" }, { "APC", "armor" }, { "Armored vehicles", "armor" }, { "Air Defence", "flak" }, { "AAA", "flak" },
    { "Artillery", "artillery" }, { "MLRS", "artillery" }, { "Trucks", "convoy" }, { "Unarmed vehicles", "convoy" }, { "Infantry", "infantry" } }   -- order = priority
  local function hRank(u)
    local at = (u:getDesc() or {}).attributes or {}
    for i, k in ipairs(HKIND) do if at[k[1]] then return i, k[2] end end
    return #HKIND + 1, "ground"
  end
  local function groundIntel()
    hLines, hTime = {}, timer.getTime()
    for side = 1, 2 do
      for _, cat in ipairs({ Group.Category.GROUND, Group.Category.SHIP }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do
          local n, sx, sz, vx, vz, rank, kind = 0, 0, 0, 0, 0, 99, cat == Group.Category.SHIP and "ships" or "ground"
          for _, u in ipairs(g:getUnits() or {}) do
            if u:isExist() and u:getLife() >= 1 then
              local p, v = u:getPoint(), u:getVelocity()
              n, sx, sz, vx, vz = n + 1, sx + p.x, sz + p.z, vx + v.x, vz + v.z
              if cat == Group.Category.GROUND then local r, k = hRank(u) if r < rank then rank, kind = r, k end end
            end
          end
          if n > 0 then
            hLines[#hLines + 1] = string.format("H;%d;%s;%d;%d;%.0f;%.0f;%.0f", side, kind, n, (vx * vx + vz * vz) / (n * n) > 0.64 and 1 or 0, sx / n, sz / n, (math.deg(math.atan2(vz, vx)) + 360) % 360)
          end
        end
      end
    end
  end
  local function weather()
    local v = (wx.visibility and wx.visibility.distance) or 80000
    local f2 = wx.fog2 and wx.fog2.mode   -- fog off in the ME: leftover fog values in the miz do not count
    -- like the ME (me_weather fixFog): saving drops fog2 mode 1 (off); without fog2 enable_fog counts only for missions before version 23
    if (f2 and f2 ~= 1) or (not f2 and wx.enable_fog == true and (env.mission.version or 0) < 23) then pcall(function()
      local fv = world.weather.getFogVisibilityDistance()   -- 0 = no fog (thickness alone can be > 0, e.g. ATMOS-X)
      if world.weather.getFogThickness() > 0 and fv > 0 then v = math.min(v, fv) end
    end) end
    G = string.format("G;%d;%.0f;%.0f;%d", cover, cl.base or 0, v, ceil)
    W = {}
    for _, f in ipairs(fields) do
      local w = atmosphere.getWind({ x = f.p.x, y = f.p.y + 10, z = f.p.z })
      local t, pr = atmosphere.getTemperatureAndPressure({ x = f.p.x, y = f.p.y + 2, z = f.p.z })
      W[#W + 1] = string.format("W;%s;%.2f;%.2f;%.1f;%.0f;%d", f.name, w.x, w.z, t - 273.15, pr, f.ab:getCoalition())   -- Side: conquest (N1)
    end
    for n, side in pairs({ [1] = "red", [2] = "blue" }) do   -- Bullseye per side
      local b = env.mission.coalition and env.mission.coalition[side] and env.mission.coalition[side].bullseye
      if b then W[#W + 1] = string.format("B;%.0f;%.0f;%d", b.x, b.y, n) end
    end
    for _, k in ipairs(beacons) do W[#W + 1] = k end
    for _, z in ipairs(RZS or {}) do W[#W + 1] = string.format("Z;%.0f;%.0f;%.0f;%s", z.x, z.z, z.r, z.name) end   -- Range (A17); #56: one line per zone with its name
    if not LL or #LL == 0 then   -- FI2: lat/lon grid 7x7 over the airfields +-150 km for the SRS transmitter positions (coord.LOtoLL once, the app interpolates)
      LL = {}
      local x0, x1, z0, z1 = math.huge, -math.huge, math.huge, -math.huge
      for _, f in ipairs(fields) do x0, x1, z0, z1 = math.min(x0, f.p.x), math.max(x1, f.p.x), math.min(z0, f.p.z), math.max(z1, f.p.z) end
      if x0 <= x1 then
        x0, x1, z0, z1 = x0 - 150000, x1 + 150000, z0 - 150000, z1 + 150000
        for i = 0, 6 do for j = 0, 6 do
          local x, z = x0 + (x1 - x0) * i / 6, z0 + (z1 - z0) * j / 6
          local ok, lat, lon = pcall(function() return coord.LOtoLL({ x = x, y = 0, z = z }) end)
          if ok then LL[#LL + 1] = string.format("L;%.0f;%.0f;%.6f;%.6f", x, z, lat, lon) end
        end end
      end
    end
    for _, l in ipairs(LL) do W[#W + 1] = l end
    if wbSlot then
      if timer.getTime() - hTime > 30 then pcall(groundIntel) end
      for _, l in ipairs(hLines) do W[#W + 1] = l end
    end
  end

  -- Create groups ------------------------------------------------------------------------------------
  local seq = 0
  local function offset(p, brg, dist) return { x = p.x + math.cos(brg) * dist, z = p.z + math.sin(brg) * dist } end
  local function addPlane(side, data)
    seq = seq + 1
    data.name = data.name .. " #" .. seq
    for i, u in ipairs(data.units) do u.name = data.name .. "-" .. i end
    local ok, g = pcall(coalition.addGroup, countryOf(side), Group.Category.AIRPLANE, data)
    if not ok or not g then log("Spawn fehlgeschlagen: " .. data.name .. " " .. tostring(g)) return nil end
    silence(g)   -- AI radio is spoken by DCS Theatre Control; R304: also the tankers (basket/boom continue via the DCS radio menu, MENU)
    return g
  end
  local function cmd(g, id, params) pcall(function() g:getController():setCommand({ id = id, params = params or {} }) end) end

  -- AI traffic --------------------------------------------------------------------------------------------
  -- At the (max. 3) own/neutral airfields closest to players (≤ 60 NM): departures stand cold and
  -- "uncontrolled" on the apron until the app starts them (START, otherwise by themselves after 10 min). Fighter jets exercise 15–25 min
  -- and land again, transports fly to the nearest airfield. Arrivals come from 50 NM, the app can send them to the
  -- holding (WAIT/RESUME). After parking they disappear after 5 min.
  local TYPES = {
    [2] = { fighter = { { "F-16C_50", 3249 }, { "FA-18C_hornet", 4900 }, { "A-10C_2", 5029 }, { "F-15ESE", 10000 } },
            transport = { { "C-130", 20830 }, { "C-17A", 132405 } } },
    [1] = { fighter = { { "Su-27", 5590 }, { "MiG-29A", 3376 }, { "Su-25T", 3790 } },
            transport = { { "Il-76MD", 80000 }, { "An-26B", 5500 } } },
  }
  local CS = { "Enfield", "Springfield", "Uzi", "Colt", "Dodge", "Ford", "Chevy", "Pontiac" }
  local function callsign(side)
    if side == 1 then return math.random(100, 999) end
    local i, f = math.random(#CS), math.random(2, 9)
    return { [1] = i, [2] = f, [3] = 1, name = CS[i] .. f .. "1" }
  end
  local flights = {}   -- [groupName] = { field = f, kind = "dep"|"arr" }
  A.flights = flights
  local function setFlag(name, state) A.ai[name] = state .. ":" .. flights[name].field.name end
  local function stateOf(name) return (A.ai[name] or ""):match("^([%a-]+)") end

  local function planeAt(p, r)
    for side = 1, 2 do
      for _, g in ipairs(coalition.getGroups(side, Group.Category.AIRPLANE) or {}) do
        for _, u in ipairs(g:getUnits() or {}) do if d2(u:getPoint(), p) < r ^ 2 then return true end end
      end
    end
  end
  local function freeSpot(f, big)
    local list = {}
    for _, s in ipairs(f.ab:getParking(true) or {}) do
      local t = s.Term_Type
      local fits = big and (t == 104) or (t == 68 or t == 72 or t == 104)
      if fits and not (blocked[f.id] and blocked[f.id][s.Term_Index]) and not planeAt(s.vTerminalPos, 35) then list[#list + 1] = s end
    end
    return #list > 0 and list[math.random(#list)] or nil
  end

  local function spawnDep(f, side, kind)
    local t = TYPES[side][kind][math.random(#TYPES[side][kind])]
    local s = freeSpot(f, kind == "transport")
    if not s then return end
    local p = s.vTerminalPos
    local points = { { type = "TakeOffParking", action = "From Parking Area", airdromeId = f.id, x = p.x, y = p.z, alt = f.p.y, alt_type = "BARO", speed = 0 } }
    if kind == "fighter" then
      local o, alt = offset(f.p, math.random() * 2 * math.pi, 40 * NM), math.random(4500, 7500)
      points[2] = { type = "Turning Point", action = "Turning Point", x = o.x, y = o.z, alt = alt, alt_type = "BARO", speed = 220,
        task = { id = "ComboTask", params = { tasks = { { number = 1, id = "ControlledTask", enabled = true, auto = false, params = {
          task = { id = "Orbit", params = { pattern = "Circle", altitude = alt, speed = 200 } },
          stopCondition = { duration = math.random(900, 1500) } } } } } } }
      points[3] = { type = "Land", action = "Landing", airdromeId = f.id, x = f.p.x, y = f.p.z, alt = f.p.y, alt_type = "BARO", speed = 150 }
    else
      local dest, dd
      for _, o in ipairs(fields) do
        local d = d2(o.p, f.p)
        if o ~= f and d > (25 * NM) ^ 2 and (o.ab:getCoalition() == side or o.ab:getCoalition() == 0) and (not dd or d < dd) then dest, dd = o, d end
      end
      if not dest then return end
      points[2] = { type = "Land", action = "Landing", airdromeId = dest.id, x = dest.p.x, y = dest.p.z, alt = dest.p.y, alt_type = "BARO", speed = 120 }
    end
    local g = addPlane(side, { name = "ATC " .. f.name .. " DEP", task = kind == "fighter" and "CAP" or "Transport", uncontrolled = true,
      route = { points = points },
      units = { { type = t[1], skill = "High", x = p.x, y = p.z, alt = f.p.y, alt_type = "BARO", heading = 0, speed = 0,
                  parking = s.Term_Index, payload = { fuel = t[2], flare = 30, chaff = 30, gun = 100, pylons = {} }, callsign = callsign(side) } } })
    if not g then return end
    local name = g:getName()
    flights[name] = { field = f, kind = "dep" }
    setFlag(name, "dep")
    cmd(g, "SetInvisible", { value = true })   -- Opponents ignore the exercise traffic
    timer.scheduleFunction(function()          -- App not running: start by themselves after 10 min
      if stateOf(name) == "dep" and Group.getByName(name) then cmd(Group.getByName(name), "Start"); setFlag(name, "dep-go") end
    end, nil, timer.getTime() + 600)
    log("Abflug " .. name .. " (" .. t[1] .. ")")
  end

  local function spawnArr(f, side, kind, at, atAlt)
    local t = TYPES[side][kind][math.random(#TYPES[side][kind])]
    local brg = math.random() * 2 * math.pi
    local s, alt = at or offset(f.p, brg, 50 * NM), atAlt or math.random(4000, 6500)
    local g = addPlane(side, { name = "ATC " .. f.name .. " ARR", task = kind == "fighter" and "CAP" or "Transport",
      route = { points = {
        { type = "Turning Point", action = "Turning Point", x = s.x, y = s.z, alt = alt, alt_type = "BARO", speed = 220 },
        -- Speed applies to the leg there (TAS, ~290 kt; 80 m/s was crawling at altitude), approach slows the AI itself
        { type = "Land", action = "Landing", airdromeId = f.id, x = f.p.x, y = f.p.z, alt = f.p.y, alt_type = "BARO", speed = 150 } } },
      units = { { type = t[1], skill = "High", x = s.x, y = s.z, alt = alt, alt_type = "BARO", heading = math.atan2(f.p.z - s.z, f.p.x - s.x),
                  speed = 220, payload = { fuel = t[2] * 0.5, flare = 30, chaff = 30, gun = 100, pylons = {} }, callsign = callsign(side) } } })
    if not g then return end
    flights[g:getName()] = { field = f, kind = "arr" }
    setFlag(g:getName(), "arr")
    cmd(g, "SetInvisible", { value = true })
    log("Anflug " .. g:getName() .. " (" .. t[1] .. ")")
  end

  -- Arrivals at mission start (option arrivals = { ["Senaki-Kolkhi"] = 5 }): one after another from one direction,
  -- 10, 14, 18 ... NM, staggered in altitude -> land one after another ahead of the player
  for fname, n in pairs(type(OPT.arrivals) == "table" and OPT.arrivals or {}) do
    for _, f in ipairs(fields) do
      if f.name == fname then
        local side, brg = f.ab:getCoalition() == 1 and 1 or 2, math.random() * 2 * math.pi
        for i = 1, n do spawnArr(f, side, "fighter", offset(f.p, brg, (6 + 4 * i) * NM), 900 + 300 * i) end
      end
    end
  end

  -- Terrain around airfields (minimum altitudes of radar vectoring): grid 1 NM, ±30 NM, per cell highest of 3×3 points.
  -- Once per map (file missing), airfields near players first; one after another.
  -- File %TMP%\DcsTheatreControl-Terrain-<map>-<Id>.txt
  -- n×n cells from x0/z0, per cell highest of 3×3 points; at most 1 ms per 0.1 s (land.getHeight in bulk = stutter), done(rows) at the end
  local function grid(x0, z0, cell, n, done)
    local rows, r, i, j = {}, {}, 0, 0
    timer.scheduleFunction(function()
      local t0 = os.clock()
      while os.clock() - t0 < 0.001 do
        if i >= n then done(table.concat(rows, "\n")) return nil end
        local m = 0
        for a = 0, 2 do for b = 0, 2 do
          local h = land.getHeight({ x = x0 + (i + a / 2) * cell, y = z0 + (j + b / 2) * cell })
          if h > m then m = h end
        end end
        r[#r + 1] = string.format("%.0f", m)
        j = j + 1
        if j >= n then rows[#rows + 1] = table.concat(r, ","); r, i, j = {}, i + 1, 0 end
      end
      return timer.getTime() + 0.1
    end, nil, timer.getTime() + 0.1)
  end
  local terrainDone, terrainQ, terrainBusy = {}, {}, false
  local function terrainFile(f) return TMP .. "\\DcsTheatreControl-Terrain-" .. tostring(env.mission.theatre) .. "-" .. f.id .. ".txt" end
  local function terrainNext()
    local f = table.remove(terrainQ, 1)
    terrainBusy = f ~= nil
    if not f then return end
    local n, x0, z0 = 61, f.p.x - 30 * NM, f.p.z - 30 * NM
    grid(x0, z0, NM, n, function(rows)
      writeFile(terrainFile(f), string.format("%s;%.1f;%.1f;%.1f;%d\n", f.name, x0, z0, NM, n) .. rows .. "\n")
      terrainNext()
    end)
  end
  local function terrainFor(f, first)
    if terrainDone[f.id] then return end
    terrainDone[f.id] = true
    local fh = io.open(terrainFile(f), "r")   -- forum 0.16 (VR): terrain is the same in every mission, computed once per map (was: near airfields every mission anew)
    if fh then fh:close() return end
    table.insert(terrainQ, first and 1 or #terrainQ + 1, f)
    if not terrainBusy then terrainNext() end
  end
  local function allTerrain()
    for _, f in ipairs(fields) do terrainFor(f) end
  end

  -- Coarse grid over the whole map (V15: terrain warning en route): airfields ±60 NM, cell 2 NM, once per map
  local function mapTerrain()
    local file = TMP .. "\\DcsTheatreControl-Terrain-" .. tostring(env.mission.theatre) .. "-map.txt"
    local fh = io.open(file, "r")
    if fh then fh:close() return end
    if #fields == 0 then return end
    local x0, z0, x1, z1 = math.huge, math.huge, -math.huge, -math.huge
    for _, f in ipairs(fields) do
      x0, z0 = math.min(x0, f.p.x), math.min(z0, f.p.z)
      x1, z1 = math.max(x1, f.p.x), math.max(z1, f.p.z)
    end
    local cell = 2 * NM
    x0, z0 = x0 - 60 * NM, z0 - 60 * NM
    local n = math.ceil(math.max(x1 - x0, z1 - z0) / cell + 60 * NM / cell)
    grid(x0, z0, cell, n, function(rows) writeFile(file, string.format("Map;%.1f;%.1f;%.1f;%d\n", x0, z0, cell, n) .. rows .. "\n") end)
  end
  timer.scheduleFunction(function() pcall(mapTerrain) pcall(allTerrain) return nil end, nil, timer.getTime() + 15)

  local nextSpawn = {}
  local function players()
    local l = {}
    for side = 1, 2 do
      for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.HELICOPTER }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do
          for _, u in ipairs(g:getUnits() or {}) do
            if u:getPlayerName() then l[#l + 1] = { p = u:getPoint(), side = side } end
          end
        end
      end
    end
    return l
  end
  timer.scheduleFunction(function()
    local now = timer.getTime()
    local total, per = 0, {}
    for name, fl in pairs(flights) do
      if Group.getByName(name) then total = total + 1; per[fl.field] = (per[fl.field] or 0) + 1
      else flights[name] = nil; A.ai[name] = nil end
    end
    local near = {}
    for _, pl in ipairs(players()) do
      for _, f in ipairs(fields) do
        local c, d = f.ab:getCoalition(), d2(f.p, pl.p)
        if (c == pl.side or c == 0) and d < (60 * NM) ^ 2 and (not near[f] or d < near[f].d) then near[f] = { d = d, side = pl.side } end
      end
    end
    local list = {}
    for f in pairs(near) do terrainFor(f, true) end
    for f, x in pairs(near) do list[#list + 1] = { f = f, d = x.d, side = x.side } end
    table.sort(list, function(a, b) return a.d < b.d end)
    local lv = ({ [0] = { 0, 0, 1 }, { 3, 1, 2 }, { 6, 2, 1 }, { 10, 3, 0.6 } })[OPT.traffic] or { 6, 2, 1 }   -- total, per airfield, distance factor
    for i = 1, math.min(3, #list) do
      local f, side = list[i].f, list[i].side
      nextSpawn[f] = nextSpawn[f] or now + 30
      if total < lv[1] and (per[f] or 0) < lv[2] and now >= nextSpawn[f] then
        nextSpawn[f] = now + math.random(300, 600) * lv[3]
        local kind = math.random() < 0.3 and "transport" or "fighter"
        if math.random() < 0.5 then spawnDep(f, side, kind) else spawnArr(f, side, kind) end
        total = total + 1
      end
    end
    return now + 20
  end, nil, timer.getTime() + 10)

  onOpt.traffic = function()   -- off: existing AI flights gone immediately
    if OPT.traffic ~= 0 then return end
    for name in pairs(flights) do local g = Group.getByName(name) if g then g:destroy() end flights[name] = nil; A.ai[name] = nil end
  end

  -- Mission AI with an editor route from/to an airdrome talks to Ground/Tower: flag dep-go while departing (≤ 5 NM), arr when heading in (planes ≤ 25 NM and
  -- below 3000 m AGL, helicopters ≤ 10 NM; after a departure not within 5 min: no "inbound" when turning back over the field on course).
  -- Route stays with DCS: not in flights (no START/WAIT, not removed), "m" in the T line.
  -- ponytail: arr from distance + track toward the field (DCS gives no current waypoint); an orbit low near the home field can count as inbound until it leaves.
  local mroute, byId = {}, {}
  A.mai = {}
  for _, f in ipairs(fields) do byId[f.id] = f end
  for sideName, coa in pairs(env.mission.coalition or {}) do
    if playerSides[({ red = 1, blue = 2 })[sideName] or 0] then
      for _, ctry in pairs(coa.country or {}) do
        for _, cat in ipairs({ "plane", "helicopter" }) do
          for _, g in pairs(ctry[cat] and ctry[cat].group or {}) do
            local pts = g.route and g.route.points or {}
            local dep = pts[1] and tostring(pts[1].type):match("^TakeOff") and byId[pts[1].airdromeId]
            local arr = pts[#pts] and pts[#pts].type == "Land" and byId[pts[#pts].airdromeId]
            if (dep or arr) and not slots[g.name] and not cvBound[g.name] then mroute[g.name] = { dep = dep, arr = arr, heli = cat == "helicopter", out = not dep and -math.huge or nil } end   -- out: time it left the departure field
          end
        end
      end
    end
  end
  timer.scheduleFunction(function()
    for side in pairs(playerSides) do
      for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.HELICOPTER }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do pcall(function()
          local name = g:getName()
          local m, u = mroute[name] or mroute[(name:gsub("%s*#%d+$", ""))], (g:getUnits() or {})[1]
          if not m or not u or not u:isActive() or flights[name] or u:getPlayerName() then return end
          local p, st = u:getPoint(), (A.ai[name] or ""):match("^[%a-]+")
          local function set(s, f) A.ai[name] = s and s .. ":" .. f.name; A.mai[name] = s and true end
          if not m.out then
            if d2(p, m.dep.p) > (5 * NM) ^ 2 then m.out = timer.getTime(); set() elseif not st then set("dep-go", m.dep) end
          elseif m.arr and timer.getTime() - m.out > 300 then
            local d, v, r = d2(p, m.arr.p), u:getVelocity(), (m.heli and 10 or 25) * NM
            if st == "arr" then if u:inAir() and d > (r + 5 * NM) ^ 2 then set() end
            elseif u:inAir() and d < r ^ 2 and (m.heli or p.y - land.getHeight({ x = p.x, y = p.z }) < 3000)
              and (m.arr.p.x - p.x) * v.x + (m.arr.p.z - p.z) * v.z > 0.7 * math.sqrt(d * (v.x ^ 2 + v.z ^ 2)) then set("arr", m.arr) end   -- track within 45° of the field
          end
        end) end
      end
    end
    return timer.getTime() + 2
  end, nil, timer.getTime() + 3)

  -- Air refueling of the player: real contact/separation (instead of distance to the tanker) -> "F;Unit;start|stop;Tank 0–1;internal tank kg" (kg = fuelMassMax, from it the amount delivered in lb)
  world.addEventHandler({ onEvent = function(_, e)
    local u = e.initiator
    if e.id ~= world.event.S_EVENT_REFUELING and e.id ~= world.event.S_EVENT_REFUELING_STOP then return end
    if not u or not u.getPlayerName or not u:getPlayerName() then return end
    evt(string.format("F;%s;%s;%.3f;%.0f", clean(u:getName()), e.id == world.event.S_EVENT_REFUELING and "start" or "stop", u:getFuel() or 0, (u:getDesc() or {}).fuelMassMax or 0))
  end })

  -- R27: LSO grade from DCS on the player's trap -> "W;Unit;Wire;grade" (Wire from "WIRE# 3"), instead of the estimate from the touchdown point
  world.addEventHandler({ onEvent = function(_, e)
    local u = e.initiator
    if e.id ~= world.event.S_EVENT_LANDING_QUALITY_MARK or not u or not u.getPlayerName or not u:getPlayerName() then return end
    local w = tostring(e.comment or ""):match("WIRE#%s*(%d)")
    if w then evt(string.format("W;%s;%s;%s", clean(u:getName()), w, clean(e.comment))) end
  end })

  -- Player spawns (dynamic slots) beside/on parked AI: AI gone
  world.addEventHandler({ onEvent = function(_, e)
    if e.id ~= world.event.S_EVENT_BIRTH or not e.initiator or not e.initiator.getPlayerName or not e.initiator:getPlayerName() then return end
    local p = e.initiator:getPoint()
    for name in pairs(flights) do
      local g = Group.getByName(name)
      for _, u in ipairs(g and g:getUnits() or {}) do
        if not u:inAir() and d2(u:getPoint(), p) < 40 ^ 2 then g:destroy(); flights[name] = nil; A.ai[name] = nil break end
      end
    end
  end })

  -- Parked AI gone after 5 min; damaged or 10 min stuck AI on the ground immediately (blocks taxiways). Player: "C;Unit;stopped" (parked)
  world.addEventHandler({ onEvent = function(_, e)
    if e.id ~= world.event.S_EVENT_ENGINE_SHUTDOWN or not e.initiator or not e.initiator.getGroup then return end
    if e.initiator.getPlayerName and e.initiator:getPlayerName() then evt("C;" .. clean(e.initiator:getName()) .. ";stopped") return end
    local g = e.initiator:getGroup()
    local name = g and g:getName()
    if name and flights[name] then
      timer.scheduleFunction(function() local x = Group.getByName(name) if x then x:destroy() end end, nil, timer.getTime() + 300)
    end
  end })
  local stuck = {}
  timer.scheduleFunction(function()
    for name in pairs(flights) do
      local g = Group.getByName(name)
      local u = g and g:getUnit(1)
      if u and not u:inAir() then
        local damaged = u:getLife() < u:getLife0()
        local p, s = u:getPoint(), stuck[name]
        if s and d2(p, s) < 25 then s.n = s.n + 1 else stuck[name] = { x = p.x, z = p.z, n = 0 } end
        if damaged or (stateOf(name) ~= "dep" and stuck[name].n >= 10) then
          log(name .. (damaged and " beschädigt" or " sitzt fest") .. " – entfernt")
          g:destroy(); flights[name] = nil; A.ai[name] = nil; stuck[name] = nil
        end
      end
    end
    return timer.getTime() + 60
  end, nil, timer.getTime() + 60)

  -- Clear away wrecks/debris at airfields after 60 s
  local junk = { [world.event.S_EVENT_CRASH] = true, [world.event.S_EVENT_DEAD] = true, [world.event.S_EVENT_UNIT_LOST] = true }
  world.addEventHandler({ onEvent = function(_, e)
    if not junk[e.id] or not e.initiator or not e.initiator.getPoint then return end
    local ok, p = pcall(e.initiator.getPoint, e.initiator)
    if not ok or not p or not nearestField(p, 5000) then return end
    timer.scheduleFunction(function()
      pcall(world.removeJunk, { id = world.VolumeType.SPHERE, params = { point = p, radius = 150 } })
    end, nil, timer.getTime() + 60)
  end })

  -- Tanker and AWACS (only if the mission has none for the player side) ---------------------------------
  local function hasTask(side, task)
    local c = env.mission.coalition and env.mission.coalition[side == 1 and "red" or "blue"]
    for _, ctry in pairs(c and c.country or {}) do
      for _, g in pairs(ctry.plane and ctry.plane.group or {}) do if g.task == task then return true end end
    end
  end
  local TRACKS = {   -- Racetrack pattern (x/z), otherwise over the centroid of the own airfields
    Caucasus = { [2] = { tanker = { -250000, 560000, -300000, 590000 }, awacs = { -280000, 520000, -330000, 545000 } },
                 [1] = { tanker = { -60000, 330000, -30000, 380000 }, awacs = { -50000, 270000, -20000, 320000 } } },
  }
  local function track(side, what)
    local t = TRACKS[env.mission.theatre] and TRACKS[env.mission.theatre][side]
    if t then local v = t[what] return { x = v[1], z = v[2] }, { x = v[3], z = v[4] } end
    local sx, sz, k = 0, 0, 0
    for _, f in ipairs(fields) do
      if f.ab:getCoalition() == side or f.ab:getCoalition() == 0 then sx, sz, k = sx + f.p.x, sz + f.p.z, k + 1 end
    end
    if k == 0 then return nil end
    local c = { x = sx / k, z = sz / k + (what == "awacs" and -40000 or 0) }
    return { x = c.x - 25000, z = c.z }, { x = c.x + 25000, z = c.z }
  end
  local function tacan(ch) return (ch < 64 and 962 or 1151) + ch - (ch < 64 and 1 or 64) end   -- MHz, mode X
  local ORBIT = {
    { side = 2, task = "Refueling", what = "tanker", type = "KC135MPRS", cs = 1, csName = "Texaco", ch = 51, ident = "TEX", ft = 22000, kt = 270, track = "Alpha" },
    { side = 2, task = "Refueling", what = "tanker", type = "KC-135", cs = 2, csName = "Arco", ch = 52, ident = "ARC", ft = 24000, kt = 280, dz = 15000, track = "Bravo" },
    { side = 2, task = "AWACS", what = "awacs", type = "E-3A", cs = 1, csName = "Overlord", ft = 30000, kt = 300 },
    { side = 1, task = "Refueling", what = "tanker", type = "IL-78M", ch = 51, ident = "TKR", ft = 20000, kt = 270, track = "Alpha" },
    { side = 1, task = "AWACS", what = "awacs", type = "A-50", ft = 30000, kt = 300 },
  }
  local function spawnOrbit(o)
    local p1, p2 = track(o.side, o.what)
    if not p1 then return end
    local dz = o.dz or 0
    p1, p2 = { x = p1.x, z = p1.z + dz }, { x = p2.x, z = p2.z + dz }
    local alt, spd = o.ft * 0.3048, o.kt * (1 + 0.02 * o.ft / 1000) * 0.5144   -- kt = IAS; DCS wants TAS (≈ +2 %/1000 ft)
    local g = addPlane(o.side, { name = "ATC " .. (o.csName or o.type), task = o.task,
      frequency = o.what == "tanker" and 255.5 or 251.5, modulation = 0, communication = true,   -- as DCS Theatre Control (tanker 255.5, AWACS 251.5; not on an airfield frequency)
      route = { points = { { type = "Turning Point", action = "Turning Point", x = p1.x, y = p1.z, alt = alt, alt_type = "BARO", speed = spd,
        task = { id = "ComboTask", params = { tasks = {
          { number = 1, id = o.what == "tanker" and "Tanker" or "AWACS", enabled = true, auto = false, params = {} },
          { number = 2, id = "Orbit", enabled = true, auto = false, params = { pattern = "Race-Track", point = { x = p1.x, y = p1.z },
            point2 = { x = p2.x, y = p2.z }, altitude = alt, speed = spd } } } } } } } },
      units = { { type = o.type, skill = "Excellent", x = p1.x, y = p1.z, alt = alt, alt_type = "BARO", speed = spd,
                  heading = math.atan2(p2.z - p1.z, p2.x - p1.x), payload = { fuel = 90000, flare = 0, chaff = 0, gun = 100, pylons = {} },
                  callsign = o.side == 2 and { [1] = o.cs, [2] = 1, [3] = 1, name = o.csName .. "11" } or math.random(100, 999) } } })
    if not g then return end
    cmd(g, "SetUnlimitedFuel", { value = true })
    cmd(g, "SetInvisible", { value = true })
    cmd(g, "SetImmortal", { value = true })
    if o.ch then
      local u = g:getUnit(1)
      cmd(g, "ActivateBeacon", { type = 4, system = 4, name = o.ident, callsign = o.ident, frequency = tacan(o.ch) * 1000000,
                                 AA = true, channel = o.ch, modeChannel = "X", bearing = true, unitId = u and u:getID() })
      beacons[#beacons + 1] = string.format("K;%s;%dX;%s", clean(g:getName()), o.ch, o.track or "")   -- Track name for the radio
    end
    if o.what == "awacs" then beacons[#beacons + 1] = string.format("F;%s;251.500", clean(g:getName())) end
    log(o.task .. " " .. g:getName() .. " (" .. o.type .. ")")
    return g:getName()
  end
  local orbiting = {}
  local function orbitTick()   -- create, recreate after loss, remove when switched off
    for i, o in ipairs(ORBIT) do
      local g = orbiting[i] and Group.getByName(orbiting[i])
      if not OPT[o.what] then
        if g then g:destroy() end
        orbiting[i] = nil
      elseif playerSides[o.side] and not hasTask(o.side, o.task) and not g then
        orbiting[i] = spawnOrbit(o)
      end
    end
  end
  onOpt.tanker, onOpt.awacs = orbitTick, orbitTick
  timer.scheduleFunction(function() orbitTick() return timer.getTime() + 300 end, nil, timer.getTime() + 5)

  -- Ground crew ------------------------------------------------------------------------------------------
  -- When an aircraft stands at a parking spot for 10 s: crew chief front left, fire watch front right. After a landing
  -- fuel and ammunition trucks drive up from the next free parking spot (4 min, scenery only – refueling/arming continues via F8).
  -- When it starts rolling: each soldier (own group) walks 15 m sideways away from the centreline, trucks stay, then all disappear.
  -- Trucks leave after their turn by driving 40 m sideways outward (never across the aircraft). Crash/crash landing: fire brigade.
  local GC = {
    [2] = { soldier = "Soldier M4", fuel = "M978 HEMTT Tanker", ammo = "M 818", fire = "HEMTT TFFT" },
    [1] = { soldier = "Infantry AK", fuel = "ATZ-10", ammo = "KAMAZ Truck", fire = "Ural ATsP-6" },
  }
  local TURN = 240
  local crew, landed, still, gcN = {}, {}, {}, 0

  local function rel(pos, f, r) return { x = pos.p.x + pos.x.x * f + pos.z.x * r, z = pos.p.z + pos.x.z * f + pos.z.z * r } end
  local function spawnGround(ctry, units, route)
    gcN = gcN + 1
    local name = "ATC GC " .. gcN
    local us = {}
    for i, u in ipairs(units) do
      us[i] = { name = name .. "-" .. i, type = u.type, x = u.x, y = u.z, heading = u.hdg or 0, skill = "Average", playerCanDrive = false }
    end
    local ok, g = pcall(coalition.addGroup, ctry, Group.Category.GROUND, { name = name, task = "Ground Nothing", units = us,
      route = route and { points = route } or nil })
    if ok and g then pcall(function() g:getController():setOption(AI.Option.Ground.id.ROE, AI.Option.Ground.val.ROE.WEAPON_HOLD) end) end
    return name
  end
  local function wp(p, speed) return { x = p.x, y = p.z, type = "Turning Point", action = "Off Road", speed = speed or 6 } end
  local function drive(name, from, to, speed)
    local g = Group.getByName(name)
    if g then g:getController():setTask({ id = "Mission", params = { route = { points = { wp(from, speed), wp(to, speed) } } } }) end
  end
  -- walk/drive from p 'dist' m sideways (aircraft lateral axis pos.z) away from the centreline on p's own side
  local function sideStep(pos, p, dist)
    local s = ((p.x - pos.p.x) * pos.z.x + (p.z - pos.p.z) * pos.z.z) < 0 and -1 or 1
    return { x = p.x + pos.z.x * s * dist, z = p.z + pos.z.z * s * dist }
  end
  local function kill(names) for _, nm in ipairs(names) do local g = Group.getByName(nm) if g then g:destroy() end end end
  local function clear(c) kill(c.soldiers); for _, t in ipairs(c.trucks) do kill({ t.name }) end end

  -- next free parking spot 80–500 m away (start point of the trucks), otherwise 150 m behind the aircraft
  local function depot(f, pos)
    local best, bd
    for _, s in ipairs(f and f.spots or {}) do
      local d = d2(s, pos.p)
      if d > 80 ^ 2 and d < 500 ^ 2 and (not bd or d < bd) and not planeAt(s, 30) then best, bd = s, d end
    end
    return best and { x = best.x, z = best.z } or rel(pos, -150, 0)
  end
  local function taxiingNear(p, r)
    for side = 1, 2 do
      for _, g in ipairs(coalition.getGroups(side, Group.Category.AIRPLANE) or {}) do
        for _, u in ipairs(g:getUnits() or {}) do
          local v = u:getVelocity()
          if not u:inAir() and v.x ^ 2 + v.z ^ 2 > 4 and d2(u:getPoint(), p) < r ^ 2 then return true end
        end
      end
    end
  end
  local function fireTruck(p, ctry, side)
    if not OPT.crew then return end
    local pos = { p = p, x = { x = 1, z = 0 }, z = { x = 0, z = 1 } }
    local from = depot(nearestField(p, 3000), pos)
    local nm = spawnGround(ctry, { { type = (GC[side] or GC[2]).fire, x = from.x, z = from.z } }, { wp(from, 15), wp({ x = p.x + 25, z = p.z }, 15) })
    timer.scheduleFunction(function() kill({ nm }) end, nil, timer.getTime() + 300)
  end

  world.addEventHandler({ onEvent = function(_, e)
    local u = e.initiator
    if not u or not u.getPoint or not u.getCoalition then return end
    local ok, p = pcall(u.getPoint, u)
    if not ok or not nearestField(p, 3000) then return end
    if e.id == world.event.S_EVENT_LAND and u.getName then
      landed[u:getName()] = true
      if u:getLife() < u:getLife0() * 0.8 then fireTruck(p, u:getCountry(), u:getCoalition()) end
    elseif e.id == world.event.S_EVENT_CRASH and u.getCountry then
      fireTruck(p, u:getCountry(), u:getCoalition())
    end
  end })

  local function tickCrew()
    local now = timer.getTime()
    if not OPT.crew then
      for name, c in pairs(crew) do clear(c); crew[name] = nil end
      return now + 2
    end
    local seen = {}
    for side = 1, 2 do
      for _, g in ipairs(coalition.getGroups(side, Group.Category.AIRPLANE) or {}) do
        for _, u in ipairs(g:getUnits() or {}) do
          local name, pos = u:getName(), u:getPosition()
          local v = u:getVelocity()
          local spd = math.sqrt(v.x ^ 2 + v.z ^ 2)
          local c = crew[name]
          seen[name] = true
          local f = not u:inAir() and nearestField(pos.p, 3000)
          if f then
            local types = GC[side] or GC[2]
            if not c and spd < 0.5 then
              local atSpot = false
              -- #26: Term_Type 16 = spawn point on the runway (takeoff from runway), no crew there: the soldiers stood in front of the wing
              for _, s in ipairs(f.spots) do if s.t ~= 16 and d2(s, pos.p) < 30 ^ 2 then atSpot = true break end end
              still[name] = atSpot and (still[name] or now) or nil
              if atSpot and now - still[name] >= 10 then   -- 10 s standstill: parked, not just briefly stopped
                still[name] = nil
                local b = u:getDesc().box or { max = { x = 8, z = 5 }, min = { x = -8 } }
                local cc, fg = rel(pos, b.max.x + 5, -b.max.z * 0.7), rel(pos, b.max.x * 0.4, b.max.z + 5)
                local function face(q) return math.atan2(pos.p.z - q.z, pos.p.x - q.x) end
                c = { soldiers = { spawnGround(u:getCountry(), { { type = types.soldier, x = cc.x, z = cc.z, hdg = face(cc) } }),
                                   spawnGround(u:getCountry(), { { type = types.soldier, x = fg.x, z = fg.z, hdg = face(fg) } }) },
                      trucks = {}, box = b, ctry = u:getCountry(), types = types, field = f, player = u:getPlayerName() ~= nil }
                if landed[name] then c.trucksAt = now + 20 end
                if c.player then evt("C;" .. clean(name) .. (landed[name] and ";back" or ";crew")) end
                landed[name] = nil
                crew[name] = c
              end
            elseif c and not c.leaving and spd > 0.7 then
              c.leaving = now   -- starts rolling: soldiers step aside (sideways, not along the taxi path), trucks stay until clear() removes them
              for _, nm in ipairs(c.soldiers) do
                local s = Group.getByName(nm)
                local q = s and s:getUnit(1) and s:getUnit(1):getPoint()
                if q then drive(nm, q, sideStep(pos, q, 15), 3) end
              end
            elseif c and not c.leaving and c.trucksAt and now >= c.trucksAt and #c.trucks == 0 then
              if taxiingNear(pos.p, 200) then
                c.trucksAt = now + 10   -- drive only when nobody is taxiing here
              else
                local b, home = c.box, depot(c.field, pos)
                for _, t in ipairs({ { c.types.fuel, rel(pos, b.min.x * 0.3, b.max.z + 9) }, { c.types.ammo, rel(pos, b.min.x * 0.5, -b.max.z - 10) } }) do
                  local nm = spawnGround(c.ctry, { { type = t[1], x = home.x, z = home.z } }, { wp(home), wp(t[2]) })
                  c.trucks[#c.trucks + 1] = { name = nm, at = t[2], home = home }
                  home = { x = home.x + 12, z = home.z }
                end
                c.doneAt = now + TURN
                if c.player then evt("C;" .. clean(name) .. ";fuel") end
              end
            elseif c and not c.leaving and c.doneAt and now >= c.doneAt then
              c.doneAt = nil
              for _, t in ipairs(c.trucks) do drive(t.name, t.at, sideStep(pos, t.at, 40), 8) end
              c.trucksGone = now   -- Trucks drive away silently (A37: nothing refueled, so no "done" message)
            end
          end
          if c and c.leaving and now - c.leaving > 40 then clear(c); crew[name] = nil
          elseif c and c.trucksGone and now - c.trucksGone > 90 then
            for _, t in ipairs(c.trucks) do kill({ t.name }) end
            c.trucks, c.trucksGone, c.trucksAt = {}, nil, nil
          end
        end
      end
    end
    for name, c in pairs(crew) do if not seen[name] then clear(c); crew[name] = nil end end
    return now + 2
  end
  timer.scheduleFunction(function() local ok, e = pcall(tickCrew) if not ok then log("Bodenpersonal: " .. tostring(e)) end return timer.getTime() + 2 end,
    nil, timer.getTime() + 5)

  -- Status to the app, commands/texts from the app ------------------------------------------------------------
  -- Radar picture (V9): what own AWACS/EWR/ships have detected (DCS computes terrain and radar horizon).
  -- "D;side" = side queried, "D;side;unit;1|0[;0]" = detected, type known yes/no[, height unknown: only 2D radars see it]
  -- A1/A2: every EWR ground group is a station "E;side;group;type;x;z;dim;freq;unit|unit" with the units it sees. Per type: 2D/3D, floor above ground (ground echo),
  -- sweep time; a contact counts after two sweeps in a row and goes after two missed ones. Stations with no player of the side in the air sweep half as often.
  -- type, 2D/3D, floor (m AGL), sweep (s), range (km), antenna mast (m); other types: 3D, 150 m, 10 s, 200 km, 15 m. Rough public figures, not exact data.
  local D, dTime, detected = {}, -100
  do   -- station helpers in their own block: start() is at Lua 5.1's limit of 200 locals
  local RTYPES ={ { "1L13", 2, 200, 12, 300, 20 }, { "55G6", 2, 250, 12, 400, 25 }, { "p%-19", 2, 300, 10, 160, 15 }, { "Dog Ear", 2, 100, 6, 40, 10 }, { "FPS%-117", 3, 150, 12, 370, 20 } }
  local STN = {}   -- group name -> station { g, u, type, dim, floor, sweep, range, mast, at, trk, seen }
  local function geoSees(st, o)   -- own player: floor, range, radar horizon (4/3 earth, km = 4.12 * (sqrt(h1) + sqrt(h2)), heights above ground) and line of sight; no reliance on DCS detection of friendly aircraft
    local a, p = st.u:getPoint(), o:getPoint()
    local h, d = p.y - land.getHeight({ x = p.x, y = p.z }), math.sqrt((p.x - a.x) ^ 2 + (p.z - a.z) ^ 2)
    if h < st.floor or d > st.range * 1000 or d > 4120 * (math.sqrt(st.mast) + math.sqrt(h)) then return false end
    local ok, vis = pcall(land.isVisible, { x = a.x, y = land.getHeight({ x = a.x, y = a.z }) + st.mast, z = a.z }, p)
    return ok and vis == true
  end
  local function sweep(st, own)
    local hit, c = {}, st.g:getController()
    local function add(o, typed)
      if o and o:isExist() and o:getCategory() == Object.Category.UNIT and o:inAir() then
        local p = o:getPoint()
        if p.y - land.getHeight({ x = p.x, y = p.z }) >= st.floor then hit[clean(o:getName())] = typed and "1" or "0" end
      end
    end
    for _, t in ipairs(c:getDetectedTargets(Controller.Detection.RADAR, Controller.Detection.DLINK) or {}) do add(t.object, t.type) end
    for _, o in ipairs(own) do   -- own players: the app needs to know who is seen (check-in, handover); the target list may not name friendly aircraft
      local ok, d = pcall(c.isTargetDetected, c, o, Controller.Detection.RADAR, Controller.Detection.DLINK)
      if (ok and d) or geoSees(st, o) then add(o, true) end
    end
    for n, k in pairs(hit) do local r = st.trk[n] or { hits = 0 }; st.trk[n] = r; r.hits, r.miss, r.k = r.hits + 1, 0, k end
    for n, r in pairs(st.trk) do
      if not hit[n] then r.miss = r.miss + 1; if r.hits < 2 or r.miss >= 2 then st.trk[n] = nil end end   -- not yet confirmed: gone at once; confirmed: after two missed sweeps
    end
    st.seen = {}
    for n, r in pairs(st.trk) do if r.hits >= 2 then st.seen[n] = r.k end end
  end
  local WZ = {}   -- A5b: trigger zones "WEAPONS FREE/TIGHT/HOLD name" ("blue"/"red" in it: that side only) -> "V;side;status;x;z;r;name"
  for _, z in ipairs(env.mission.triggers and env.mission.triggers.zones or {}) do
    local n = tostring(z.name or "")
    local a, b, st = n:lower():find("weapons[ _%-]+(%a+)")
    if st == "free" or st == "tight" or st == "hold" then
      local side, r = 0, z.radius or 0
      local rest = (n:sub(1, a - 1) .. " " .. n:sub(b + 1)):gsub("%a+", function(w)
        local s = ({ blue = 2, red = 1 })[w:lower()]
        if s then side = s return "" end
      end)
      for _, v in ipairs(z.verticies or {}) do r = math.max(r, math.sqrt((v.x - z.x) ^ 2 + (v.y - z.y) ^ 2)) end   -- ponytail: a quad counts as the circle around it, like range zones
      rest = rest:gsub("%s+", " "):gsub("^[%s_%-]+", ""):gsub("[%s_%-]+$", "")
      WZ[#WZ + 1] = string.format("V;%d;%s;%.0f;%.0f;%.0f;%s", side, st, z.x, z.y, r, clean(rest))
    end
  end
  -- #66 Operation Command Service: trigger zones "TASK <type> <name>" (CAP, CAS, SEAD, STRIKE, RECON, CSAR; "blue"/"red" in it: that side only). Zone properties (mission editor):
  -- brief / text / description, objective... (sorted by key), flag = offered only while this user flag is not 0, doneflag = set to 1 when a pilot reports the task complete.
  -- detected() counts the living ground units and statics of each side in the zone -> "O;side;type;x;z;r;name;on;red;blue;doneflag;brief[;objective...]" every 2 s.
  -- Fields in one table per zone, the block is close to Lua 5.1's limit of 200 locals.
  A._tasks = {}
  for _, z in ipairs(env.mission.triggers and env.mission.triggers.zones or {}) do
    local t = { ty = tostring(z.name or ""):upper():match("^%s*TASK[%s_%-]+(%a+)"), side = 0, r = z.radius or 0, goals = {}, n = { 0, 0 }, x = z.x, z = z.y }
    if t.ty == "CAP" or t.ty == "CAS" or t.ty == "SEAD" or t.ty == "STRIKE" or t.ty == "RECON" or t.ty == "CSAR" then
      t.name = tostring(z.name):gsub("^%s*%a+[%s_%-]+%a+", ""):gsub("%a+", function(w)
        local s = ({ blue = 2, red = 1 })[w:lower()]
        if s then t.side = s return "" end
      end)
      t.name = clean(t.name:gsub("[%s_%-]+", " "):gsub("^ ", ""):gsub(" $", ""))
      for _, v in ipairs(z.verticies or {}) do t.r = math.max(t.r, math.sqrt((v.x - z.x) ^ 2 + (v.y - z.y) ^ 2)) end   -- a quad counts as the circle around it, like range zones
      for _, p in ipairs(z.properties or {}) do
        t.k = tostring(p.key or ""):lower():gsub("[%s_%-]", "")
        if t.k == "brief" or t.k == "briefing" or t.k == "text" or t.k == "description" then t.brief = clean(p.value)
        elseif t.k:find("^objective") then t.goals[#t.goals + 1] = { t.k, clean(p.value) }
        elseif t.k == "flag" or t.k == "activeflag" then t.flag = tostring(p.value or "")
        elseif t.k == "doneflag" or t.k == "completeflag" then t.done = clean(p.value) end
      end
      table.sort(t.goals, function(a, b) return a[1] < b[1] end)
      for i, g in ipairs(t.goals) do t.goals[i] = g[2] end
      A._tasks[#A._tasks + 1] = t
    end
  end
  -- #66 (Skydogs PM 20.12.): official way for a mission/Gamemaster script to move a task area at runtime instead of writing DCSTC._tasks:
  -- DCSTC.setTaskPosition("CAS", "Alpha", side, x, z[, radius]); side 1/2 = that side's zone only, nil/0 = any; true = moved, false = no such task.
  A.setTaskPosition = function(ty, name, side, x, z, r)
    for _, t in ipairs(A._tasks) do
      if t.ty == tostring(ty or ""):upper() and t.name:lower() == tostring(name or ""):lower() and (not side or side == 0 or t.side == side) and tonumber(x) and tonumber(z) then
        t.x, t.z, t.r = tonumber(x), tonumber(z), tonumber(r) or t.r
        return true
      end
    end
    return false
  end
  HAS.ocs = function(side) for _, t in ipairs(A._tasks) do if t.side == 0 or t.side == side then return true end end end   -- F10 Tasking group, like the wheel (Wheel.Ocs)
  A._tcount = function(o, side)   -- #66: a living ground unit or static of `side` counts for every task zone it is in
    local ok, life = pcall(function() return o:isExist() and o:getLife() end)
    if ok and (not life or life <= 0) then return end
    local p = o:getPoint()
    for _, t in ipairs(A._tasks) do if (p.x - t.x) ^ 2 + (p.z - t.z) ^ 2 <= t.r ^ 2 then t.n[side] = t.n[side] + 1 end end
  end
  local samU = {}   -- A5a: unit name -> reach of its surface-to-air missiles (m, 0 = none), asked once
  local heard = {}   -- A5d: group name -> ";x;z;radar type" of the last time one of its radars tracked somebody of the other side (their RWR); kept for the mission
  local function samZone(g, side)   -- longest reach in the ground group, where it stands and what was heard of it; nil below 10 km (MANPADS, short-range IR: no zone)
    local far, at = 9999, nil
    for _, e in ipairs(g:getUnits() or {}) do
      if e:isExist() then
        local k = e:getName()
        if not samU[k] then
          local r = 0
          local ok, ammo = pcall(e.getAmmo, e)
          for _, a in ipairs(ok and ammo or {}) do
            local d = a.desc
            if d and d.missileCategory == 2 then r = math.max(r, d.rangeMaxAltMax or 0, d.rangeMaxAltMin or 0) end   -- 2 = surface-to-air
          end
          samU[k] = r
        end
        if samU[k] > far then far, at = samU[k], e:getPoint() end
      end
    end
    if not at then return end
    local gn = g:getName()
    for _, e in ipairs(g:getUnits() or {}) do
      local ok, on, o = pcall(e.getRadar, e)
      local ok2, c = pcall(function() return o:getCoalition() end)
      if ok and on and o and ok2 and c == 3 - side then local p = e:getPoint() heard[gn] = string.format(";%.0f;%.0f;%s", p.x, p.z, clean(e:getTypeName())) end
    end
    return far, at, heard[gn] or ""
  end
  function detected()
    D = {}
    local now = timer.getTime()
    for _, t in ipairs(A._tasks) do t.n = { 0, 0 } end   -- #66: units per side in the task zones, counted below
    for side = 1, 2 do
      D[#D + 1] = "D;" .. side
      local seen, h3, gci, own = {}, {}, false, nil
      if A._tasks[1] then for _, s in ipairs(coalition.getStaticObjects(side) or {}) do pcall(A._tcount, s, side) end end
      for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.GROUND, Group.Category.SHIP }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do
          local u = g:getUnit(1)
          if cat == Group.Category.GROUND and A._tasks[1] then for _, e in ipairs(g:getUnits() or {}) do pcall(A._tcount, e, side) end end
          if cat == Group.Category.GROUND then
            for _, e in ipairs(g:getUnits() or {}) do if e:isExist() and e:hasAttribute("EWR") then u = e break end end
            if u and not u:hasAttribute("EWR") then u = nil end
            local reach, p, known = samZone(g, side)   -- A5a/A5d: "M;side;group;x;z;reach[;x;z;radar type]"
            if reach then D[#D + 1] = string.format("M;%d;%s;%.0f;%.0f;%.0f%s", side, clean(g:getName()), p.x, p.z, reach, known) end
          end
          if u and u:isExist() and (cat == Group.Category.SHIP or u:hasAttribute("AWACS") or u:hasAttribute("EWR")) then
            if cat == Group.Category.GROUND then   -- ground radar: GCI without AWACS (V19), own station
              gci = true
              local gn = g:getName()
              local st = STN[gn] or {}
              if not st.g then
                local ty, dim, floor, sw, rng, mast = u:getTypeName(), 3, 150, 10, 200, 15
                for _, r in ipairs(RTYPES) do if ty:find(r[1]) then dim, floor, sw, rng, mast = r[2], r[3], r[4], r[5], r[6] end end
                st = { type = ty, dim = dim, floor = floor, sweep = sw, range = rng, mast = mast, at = 0, trk = {}, seen = {} }
                STN[gn] = st
              end
              st.g, st.u = g, u
              if now >= st.at then
                if not own then
                  own = {}
                  local ok, ps = pcall(coalition.getPlayers, side)
                  for _, o in ipairs(ok and type(ps) == "table" and ps or {}) do if o:isExist() and o:inAir() then own[#own + 1] = o end end
                end
                st.at = now + st.sweep * (#own > 0 and 1 or 2)
                pcall(sweep, st, own)
              end
              local p, names = u:getPoint(), {}
              for n, k in pairs(st.seen) do
                names[#names + 1] = n
                if not seen[n] or k == "1" then seen[n] = k end
                if st.dim == 3 then h3[n] = true end
              end
              D[#D + 1] = string.format("E;%d;%s;%s;%.0f;%.0f;%d;%.3f;%s", side, clean(gn), clean(st.type), p.x, p.z, st.dim, gfreq[gn] or 0, table.concat(names, "|"))
            else
              for _, t in ipairs(g:getController():getDetectedTargets(Controller.Detection.RADAR, Controller.Detection.DLINK) or {}) do
                local o = t.object
                if o and o:isExist() and o:getCategory() == Object.Category.UNIT and o:inAir() then
                  local n = clean(o:getName())
                  if not seen[n] or t.type then seen[n] = t.type and "1" or "0" end
                  h3[n] = true
                end
              end
            end
          end
        end
      end
      for n, k in pairs(seen) do D[#D + 1] = "D;" .. side .. ";" .. n .. ";" .. k .. ";" .. (h3[n] and "1" or "0") end
      if gci then D[#D + 1] = "R;" .. side end
    end
    for _, l in ipairs(WZ) do D[#D + 1] = l end
    for _, t in ipairs(A._tasks) do   -- #66: O lines; without trigger.misc or on an error the task counts as active
      local on, ok, v = 1, false, nil
      if t.flag and trigger.misc and trigger.misc.getUserFlag then ok, v = pcall(trigger.misc.getUserFlag, t.flag) end
      if ok and (v == 0 or v == false) then on = 0 end
      D[#D + 1] = string.format("O;%d;%s;%.0f;%.0f;%.0f;%s;%d;%d;%d;%s;%s", t.side, t.ty, t.x, t.z, t.r, t.name, on, t.n[1], t.n[2], t.done or "", t.brief or "")
        .. (t.goals[1] and ";" .. table.concat(t.goals, ";") or "")
    end
  end
  end   -- station helpers

  -- KF6 (LK14): hostile radars (aircraft, SAMs on the ground and on ships) tracking an AI flyer (unit:getRadar() -> on, tracked object).
  -- Newly locked: "X;spike;target;emitter type;air|sam;x;z" (x/z = emitter), no radar on the target anymore: "X;naked;target". Only on change; AWACS/EWR (search radar) not.
  local spiked = {}   -- Target -> { Emitter = true }
  local radarOf = {}   -- unit id -> has a radar at all: getRadar on hundreds of ground units without one every 2 s costs frame time
  local function hasRadar(e)
    local k = e.id_ or e:getName()
    if radarOf[k] == nil then local ok, r = pcall(function() return e:hasSensors(Unit.SensorType.RADAR) end) radarOf[k] = not ok or r == true end
    return radarOf[k]
  end
  local function spikes()
    local now = {}
    for side = 1, 2 do
      for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.GROUND, Group.Category.SHIP }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do
          for _, e in ipairs(g:getUnits() or {}) do
            local ok, on, o = false
            if hasRadar(e) then ok, on, o = pcall(e.getRadar, e) end
            if ok and on and o and isAi(o) and o:getCoalition() ~= side and not (e:hasAttribute("AWACS") or e:hasAttribute("EWR")) then
              local t, en = uname(o), uname(e)
              now[t] = now[t] or {}
              now[t][en] = true
              if not (spiked[t] and spiked[t][en]) then
                local p = e:getPoint()
                evt(string.format("X;spike;%s;%s;%s;%.0f;%.0f", t, clean(e:getTypeName()), cat == Group.Category.AIRPLANE and "air" or "sam", p.x, p.z))
              end
            end
          end
        end
      end
    end
    for t in pairs(spiked) do if not now[t] then evt("X;naked;" .. t) end end
    spiked = now
  end

  -- JTAC / FAC(A) (JTAC-PLAN J1-J4): leaders from the mission editor (E1), visible enemy groups, MARK / LASE / LASEOFF ---------
  local jBy, jNav, jQ, jQTime = {}, {}, {}, -100   -- jLeaders above (R416); jBy: clean id -> leader; jQ: cached Q lines (every 2 s)
  local FACCS = { "Axeman", "Darknight", "Warrior", "Pointer", "Eyeball", "Moonbeam", "Whiplash", "Finger", "Pinpoint", "Ferret",
    "Shaba", "Playboy", "Hammer", "Jaguar", "Deathstar", "Anvil", "Firefly", "Mantis", "Badger" }   -- DCS FAC callname index
  local FACT = { FAC = true, FAC_AttackGroup = true, FAC_EngageGroup = true }
  local function facScan(t, acc)   -- route/task tree: first values of the FAC tasks (also inside ComboTask)
    for _, v in pairs(t) do
      if type(v) == "table" then
        if FACT[v.id] then
          acc.has = true
          for _, k in ipairs({ "frequency", "modulation", "callname", "laserCode", "code" }) do
            if acc[k] == nil and type(v.params) == "table" then acc[k] = v.params[k] end
          end
        end
        facScan(v, acc)
      end
    end
  end
  local function jAdd(name, kind, side, acc, src, cs)   -- new leader; src = leader it is a copy of (inherits callsign, frequency, code); cs = callsign of the spawned aircraft
    local f = tonumber(acc.frequency)
    if f and f > 1e6 then f = f / 1e6 end   -- editor stores Hz
    local L = { name = name, kind = kind, side = side, range = kind == "faca" and 15000 or 8000,
      cs = FACCS[tonumber(acc.callname) or 0] or FACCS[(#jLeaders % #FACCS) + 1],
      freq = f and f > 0 and string.format("%.3f", f) or "", mod = f and f > 0 and (tonumber(acc.modulation) == 1 and "FM" or "AM") or "",
      code = tostring(tonumber(acc.laserCode or acc.code) or "") }
    if cs then L.cs = cs end
    if src then L.cs, L.freq, L.mod, L.code = src.cs, src.freq, src.mod, src.code end
    jLeaders[#jLeaders + 1] = L
    jBy[clean(name)] = L
    log(string.format("JTAC/FAC(A): %s %s '%s' side %d freq %s code %s", kind, L.cs, name, side, L.freq, L.code))
  end
  if on("jtac") then pcall(function()
    for sideName, coa in pairs(env.mission.coalition or {}) do
      local side = sideName == "red" and 1 or sideName == "blue" and 2
      if side then
        for _, ctry in pairs(coa.country or {}) do
          for _, cat in ipairs({ "vehicle", "plane", "helicopter" }) do
            for _, g in pairs(ctry[cat] and ctry[cat].group or {}) do
              local name = tostring(g.name or "")
              local up, ground, acc, kind = name:upper(), cat == "vehicle", {}, nil
              pcall(facScan, g.route or {}, acc)
              if slots[name] then kind = nil   -- player flight is never a leader
              elseif up:find("FACA") then kind = "faca"
              elseif ground then kind = (acc.has or up:find("JTAC")) and "jtac" or nil
              else kind = (acc.has or g.task == "AFAC" or up:find("JTAC")) and "faca" or nil end
              if kind and not jBy[clean(name)] then jAdd(name, kind, side, acc) end
            end
          end
        end
      end
      for _, n in pairs(side and coa.nav_points or {}) do   -- N: navigation points (IP/BP for the 9-line)
        local nm = n.callsignStr or n.text or n.comment
        if nm and n.x and n.y then jNav[#jNav + 1] = string.format("N;%d;%s;%.1f;%.1f", side, clean(nm), n.x, n.y) end   -- editor y = DCS z
      end
    end
  end)
  -- Leaders that appear during the mission (forum Killg0re NL: UAV spawned by a script). DCS gives a script no way to read the task of a
  -- spawned group, so the name is all there is: "FACA"/"JTAC" in it, or a copy of a leader of the mission ("Reaper#001", "Reaper-1").
  -- ponytail: the F10 JTAC menu is built per player at spawn (HAS.jtac), so a later leader shows there only for players who spawn afterwards; voice and radio wheel work at once.
  world.addEventHandler({ onEvent = function(_, e)
    if e.id ~= world.event.S_EVENT_BIRTH or not e.initiator then return end
    pcall(function()
      local u = e.initiator
      if not (u.getGroup and u.getPlayerName) or u:getPlayerName() then return end   -- units only (statics have no group); not via getCategory, whose meaning for units changed between DCS versions
      local name = u:getGroup():getName()
      if slots[name] or jBy[clean(name)] then return end
      local up, kind, src = name:upper()
      for _, L in ipairs(jLeaders) do   -- longest leader name that is a prefix, followed by a non-letter/digit; also with FACA/JTAC in the name, else "FACA-UAV#001" loses callsign and frequency of its template (forum Killg0re NL)
        if name:sub(1, #L.name) == L.name and name:sub(#L.name + 1):find("^[^%w]") and (not src or #L.name > #src.name) then src = L end
      end
      if up:find("FACA") then kind = "faca"
      elseif up:find("JTAC") then kind = air(u) and "faca" or "jtac"
      else kind = src and src.kind end
      local own   -- ponytail: the name can equal a player's callsign word (default "Enfield11"); the app skips a controller named like the caller in its name match
      if kind and not src and air(u) then   -- aircraft only: what DCS gives as callsign of a ground unit is no name to call it by
        local ok, c = pcall(u.getCallsign, u)
        own = ok and type(c) == "string" and c:match("^%a%a%a+") or nil   -- "Pontiac11" -> "Pontiac"; "101" or empty keeps the JTAC-list name
      end
      if kind then jAdd(name, kind, u:getCoalition(), {}, src, own) end
    end)
  end })
  end
  HAS.jtac = function(side)   -- F10 JTAC group: own side has a leader that is not dead
    for _, L in ipairs(jLeaders) do if L.side == side and not L.dead then return true end end
    return false
  end
  local function jUnit(L)   -- first living, active unit of the leader group (a group with a later start time already exists, inactive, at its start point)
    local g = Group.getByName(L.name)
    for _, u in ipairs(g and g:getUnits() or {}) do
      if u:isExist() and u:isActive() and u:getLife() >= 1 then return u end
    end
  end
  local function jSee(L, lu, p)   -- sight model per role: JTAC from +2 m above ground, 8 km; FAC(A) from the aircraft, 15 km; target at +1.5 m (unit origin sits on the ground)
    local lp = lu:getPoint()
    if d2(lp, p) > L.range ^ 2 then return false end
    return land.isVisible(L.kind == "faca" and lp or { x = lp.x, y = land.getHeight({ x = lp.x, y = lp.z }) + 2, z = lp.z }, { x = p.x, y = land.getHeight({ x = p.x, y = p.z }) + 1.5, z = p.z })
  end
  local function jTarget(gname)   -- point of the first living unit of an enemy group
    local g = Group.getByName(gname)
    for _, u in ipairs(g and g:getUnits() or {}) do
      if u:isExist() and u:getLife() >= 1 then return u:getPoint(), u end
    end
  end
  local jMix = {}   -- group name -> distinct unit types of the whole group at first sight, "|"-joined (Issue #68: stays the same after kills; the app says "SA-6 site" / "mixed group")
  local function jMixOf(g)
    local k = g:getName()
    if not jMix[k] then
      local seen, t = {}, {}
      for _, u in ipairs(g:getUnits() or {}) do
        local ty = clean(u:getTypeName())
        if not seen[ty] then seen[ty] = true; t[#t + 1] = ty end
      end
      jMix[k] = table.concat(t, "|")
    end
    return jMix[k]
  end
  local function jTargets()   -- Q lines: per living leader at most 5 visible enemy groups, nearest first
    jQ = {}
    local gs = {}   -- side -> { { g, p } } (first unit of each ground group; ponytail: group granularity for friendlies, per-unit scan if too coarse)
    local function ground(side)
      if not gs[side] then
        local t = {}
        for _, g in ipairs(coalition.getGroups(side, Group.Category.GROUND) or {}) do
          local u1 = g:getUnit(1)
          if u1 then t[#t + 1] = { g = g, p = u1:getPoint() } end
        end
        gs[side] = t
      end
      return gs[side]
    end
    for _, L in ipairs(jLeaders) do
      local lu = L.p and not L.dead and jUnit(L)
      if lu then
        local cand = {}
        for _, e in ipairs(ground(3 - L.side)) do
          local d = d2(L.p, e.p)
          if d < L.range ^ 2 then cand[#cand + 1] = { e = e, d = d } end
        end
        -- sticky list (forum Killg0re NL): an orbiting FAC(A) would else swap the 5 nearest all the time and the app drops the target of a running 9-line;
        -- groups listed last run come first, then nearest. ponytail: a listed group that stays visible keeps its slot for good, a nearer newcomer waits for a free one.
        local prev, q = L.q or {}, {}
        for _, c in ipairs(cand) do c.k = prev[c.e.g:getName()] and true or false end
        table.sort(cand, function(a, b) if a.k ~= b.k then return a.k end return a.d < b.d end)
        local n = 0
        for _, c in ipairs(cand) do
          if n >= 5 then break end
          local g = c.e.g
          local p, u1 = jTarget(g:getName())
          if p and jSee(L, lu, p) then
            local cnt, flak = 0, 0
            for _, u in ipairs(g:getUnits() or {}) do
              if u:isExist() and u:getLife() >= 1 then
                cnt = cnt + 1
                local at = (u:getDesc() or {}).attributes or {}
                if at["Air Defence"] or at.AAA or at.SAM then flak = 1 end
              end
            end
            local v = u1:getVelocity()
            local lat, lon = coord.LOtoLL(p)
            local m = coord.LLtoMGRS(lat, lon)
            local fx, fz, fd = "", "", 5000 ^ 2
            for _, f in ipairs(ground(L.side)) do
              local d = d2(p, f.p)
              if d < fd then fd, fx, fz = d, string.format("%.1f", f.p.x), string.format("%.1f", f.p.z) end
            end
            n = n + 1
            q[g:getName()] = true
            jQ[#jQ + 1] = string.format("Q;%s;%s;%s;%d;%.1f;%.1f;%.1f;%d;%d;%s %s %05d %05d;%.6f;%.6f;%s;%s;%s",
              clean(L.name), clean(g:getName()), clean(u1:getTypeName()), cnt, p.x, p.z, land.getHeight({ x = p.x, y = p.z }),
              v.x * v.x + v.z * v.z > 1 and 1 or 0, flak, m.UTMZone, m.MGRSDigraph, math.floor(m.Easting), math.floor(m.Northing), lat, lon, fx, fz, jMixOf(g))
          end
        end
        L.q = q
      end
    end
  end
  local function jtacLines(l)   -- J lines every state write, N lines, Q lines from cache
    if #jLeaders == 0 then return end
    local now = timer.getTime()
    for _, L in ipairs(jLeaders) do
      local u = jUnit(L)
      if u then L.p, L.dead = u:getPoint(), nil
      elseif L.p then L.dead = L.dead or now end   -- never seen (late activation) = not written; dead stays 60 s with alive 0
      if L.p and (not L.dead or now - L.dead < 60) then
        l[#l + 1] = string.format("J;%s;%s;%s;%d;%.1f;%.1f;%.1f;%s;%s;%s;%d", clean(L.name), L.kind, L.cs, L.side, L.p.x, L.p.z, L.p.y,
          L.freq, L.mod, L.code, u and 1 or 0)
      end
    end
    if now - jQTime >= 2 then jQTime = now; if not pcall(jTargets) then jQ = {} end end
    for _, q in ipairs(jQ) do l[#l + 1] = q end
    for _, n in ipairs(jNav) do l[#l + 1] = n end
  end
  local spots, spotRun = {}, false   -- leader id -> { s = Spot, grp, t0, dur }; one spot per leader
  local function spotOff(id)
    local s = spots[id]
    if s then pcall(function() s.s:destroy() end) spots[id] = nil end
  end
  local function spotTick(_, t)   -- every second: spot follows the target; ends after dur, on sight loss or target dead
    for id, s in pairs(spots) do
      local L = jBy[id]
      local lu = L and jUnit(L)
      local p = jTarget(s.grp)
      if t - s.t0 > s.dur then spotOff(id)
      elseif not (lu and p and jSee(L, lu, p)) then spotOff(id) evt("X;spotlost;" .. id)
      else pcall(s.s.setPoint, s.s, p) end
    end
    spotRun = next(spots) ~= nil
    return spotRun and t + 1 or nil
  end
  local function spotOn(L, grp, ir, code)
    local id = clean(L.name)
    local lu, p = jUnit(L), jTarget(grp)
    spotOff(id)
    if not (lu and p and jSee(L, lu, p)) then return evt("X;spotlost;" .. id) end
    local ok, s = pcall(function()
      if ir then return Spot.createInfraRed(lu, { x = 0, y = 2, z = 0 }, p) end
      return Spot.createLaser(lu, { x = 0, y = 2, z = 0 }, p, code)
    end)
    if not ok or not s then return evt("X;spotlost;" .. id) end
    spots[id] = { s = s, grp = grp, t0 = timer.getTime(), dur = ir and 60 or 300 }
    if not spotRun then spotRun = true; timer.scheduleFunction(spotTick, nil, timer.getTime() + 1) end
  end
  local function jtacCmd(line)   -- MARK;id;group;kind;delay | LASE;id;group;code | LASEOFF;id
    local f = {}
    for s in (line:gsub("%s+$", "") .. ";"):gmatch("([^;]*);") do f[#f + 1] = s end
    local L = jBy[f[2] or ""]
    if not L then return end
    if f[1] == "LASEOFF" then spotOff(clean(L.name)) return end
    local grp = f[3]
    if not grp or not Group.getByName(grp) then return end
    if f[1] == "LASE" then spotOn(L, grp, false, tonumber(f[4]) or tonumber(L.code) or 1688) return end
    if f[1] ~= "MARK" then return end
    local kind, delay, ox, oz = f[4] or "", tonumber(f[5]) or 0, tonumber(f[6]) or 0, tonumber(f[7]) or 0   -- ox/oz: smoke beside the target, metres north/east
    local sm, SM = trigger.smokeColor or {}, { smoke_green = "Green", smoke_red = "Red", smoke_white = "White", smoke_orange = "Orange", smoke_blue = "Blue", wp = "White" }
    local col = SM[kind] and (sm[SM[kind]] or ({ Green = 0, Red = 1, White = 2, Orange = 3, Blue = 4 })[SM[kind]])
    if not col and kind ~= "ir" and kind ~= "illum" then return end
    local p0 = jTarget(grp)
    timer.scheduleFunction(function()
      pcall(function()
        local p = jTarget(grp) or p0   -- target may have moved or died during the delay
        if not p then return end
        local gp = { x = p.x + ox, y = land.getHeight({ x = p.x + ox, y = p.z + oz }), z = p.z + oz }
        if col then trigger.action.smoke(gp, col)
        elseif kind == "illum" then trigger.action.illuminationBomb({ x = gp.x, y = gp.y + 500, z = gp.z }, 1000000)
        else spotOn(L, grp, true) end
      end)
    end, nil, timer.getTime() + math.max(delay, 0.1))
  end

  local sunAt   -- defined below (state() needs it for the Y line)
  local function state()
    if timer.getTime() - wTime > 10 then wTime = timer.getTime(); weather() end
    if timer.getTime() - dTime >= 2 then dTime = timer.getTime(); pcall(detected); pcall(spikes) end
    pcall(trackWeapons)
    local l = { G }
    for _, w in ipairs(W) do l[#l + 1] = w end
    for _, d in ipairs(D) do l[#l + 1] = d end
    cvNear = false
    pcall(carriers, l)
    if timer.getAbsTime then   -- Mission clock (Expected Charlie) and sun elevation at the first carrier, otherwise at the first airfield (case selection at night); without sun only the clock
      local pt = fields[1] and fields[1].p
      for _, s in ipairs(l) do
        local x, z = s:match("^C;[^;]*;[^;]*;[^;]*;([%-%d%.]+);([%-%d%.]+)")
        if x then pt = { x = tonumber(x), y = 0, z = tonumber(z) } break end
      end
      local ok, sun = pcall(sunAt, pt)
      local okn, night = pcall(function() return sunAt(pt, -1800) < -0.833 and sunAt(pt, 1800) < -0.833 end)   -- CV NATOPS: Case III from 1/2 h after sunset to 1/2 h before sunrise
      l[#l + 1] = string.format("Y;%.0f;%s;%d;%s", timer.getAbsTime(), ok and string.format("%.1f", sun) or "", (env.mission.date or {}).Year or 0, okn and (night and "1" or "0") or "")   -- A6: mission year (era radio)
    end
    l[#l + 1] = string.format("S;%.1f", timer.getTime())   -- Mission run time: if it jumps back, it is a new mission (ATIS identifiers anew)
    pcall(jtacLines, l)   -- J1-J3
    for side = 0, 2 do
      for _, cat in ipairs({ Group.Category.AIRPLANE, Group.Category.HELICOPTER }) do
        for _, g in ipairs(coalition.getGroups(side, cat) or {}) do
          local kind = cat == Group.Category.HELICOPTER and "h" or "a"   -- N50: helicopter/aircraft
          for _, u in ipairs(g:getUnits() or {}) do
            if u:isExist() and u:isActive() then
              local p, v, pos = u:getPoint(), u:getVelocity(), u:getPosition()
              local hdg = math.atan2(pos.x.z, pos.x.x)
              if hdg < 0 then hdg = hdg + 2 * math.pi end
              local spd = math.sqrt(v.x * v.x + v.z * v.z)
              local air = u:inAir() and 1 or 0
              local player = u:getPlayerName()
              if player then
                buildMenu(g, u)
                for _, c in ipairs(cvPts) do if air == 1 and d2(p, c) < (2 * NM) ^ 2 then cvNear = true end end
                local w = atmosphere.getWind(p)
                local _, pr = atmosphere.getTemperatureAndPressure(p)
                local gok, gear = pcall(u.getDrawArgumentValue, u, 0)   -- Nose gear 0 = up, 1 = down (LSO: no "call the ball" before the break)
                l[#l + 1] = string.format("P;%s;%d;%s;%s;%s;%.1f;%.1f;%.1f;%.1f;%.1f;%.4f;%.2f;%.2f;%.0f;%.2f;%d;%s;%d;%.2f;%.2f;%s",
                  clean(u:getName()), g:getID(), clean(u:getCallsign()), clean(player), clean(u:getTypeName()),
                  p.x, p.z, p.y, p.y - land.getHeight({ x = p.x, y = p.z }), spd, hdg, w.x, w.z, pr, v.y, air,
                  tostring(u.id_ or u:getID()), u:getCoalition(), u.getFuel and u:getFuel() or 1, gok and tonumber(gear) or -1, kind)   -- id_ = runtime ID as in SRS; tank 0–1; gear (-1 unknown); h/a
                  .. ";" .. clean(modexOf(u:getName()))   -- #12: board number
              else
                local un = clean(u:getName())
                if not ammo[un] then local ok, a = pcall(ammoOf, u) ammo[un] = ok and a or "" end
                if not fmax[un] then local ok, d = pcall(u.getDesc, u) fmax[un] = ok and d and d.fuelMassMax or 0 end   -- LK15: internal tank kg (ops check in 1000 lb)
                l[#l + 1] = string.format("T;%s;%s;%s;%.1f;%.1f;%.1f;%.4f;%.1f;%d;%s;%d;%s;%.2f;%d;%.3f;%s;%s;%.0f;%s",
                  un, clean(g:getName()), clean(u:getTypeName()), p.x, p.z, p.y, hdg, spd, air,
                  clean(A.ai[g:getName()] or (cvBound[g:getName()] and "cv") or ""), u:getCoalition(), clean(u:getCallsign()), u.getFuel and u:getFuel() or 1, g:getID(),   -- Tank 0–1: fuel shortage -> priority; group ID: AI flight member of the player
                  gfreq[g:getName()] or gfreq[(g:getName():gsub("%s*#%d+$", ""))] or 0, ammo[un], kind, fmax[un],   -- Flight frequency (editor), ammunition fox3/fox1/fox2/gun/air-to-ground (AI radio), h/a, internal tank kg
                  clean(gtask[g:getName()] or gtask[(g:getName():gsub("%s*#%d+$", ""))] or ""))   -- editor task (CAP, SEAD, ...)
                  .. (A.mai[g:getName()] and not flights[g:getName()] and ";m" or "")   -- mission AI on its own route: radio only, no commands
              end
            end
          end
        end
      end
    end
    writeFile(TMP .. "\\DcsTheatreControl-State.txt", table.concat(l, "\n") .. "\n")
  end

  -- DCS radio menu for the player (the app then presses the keys): position of tanker or airfield in the DCS list,
  -- sorted like RadioCommandDialogsPanel (Config/Common/Tanker.lua, ATC.lua) by distance -> "M;Unit;tanker|atc|dep;number;count", otherwise "M;Unit;type;0;reason".
  -- Airfield (lighting, atc = "Inbound" in the air, dep = "Request startup" on the ground): only sun below 6° or poor visibility (flag w of the app),
  -- the ATC is audible for 15 s for this (it switches on the lighting with the answer), then silent again.
  -- Easy Communication off: DCS sends menu calls only via the radio's own menu key; the general key (\) opens the menu on the intercom -> no presses (issue #5).
  local CUM = { 0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334 }
  local TZ = { Caucasus = 4, PersianGulf = 4, Nevada = -8, Normandy = 0, TheChannel = 2, Syria = 3, MarianaIslands = 10,
               Falklands = -3, SinaiMap = 2, Kola = 3, Afghanistan = 4.5, Iraq = 3, GermanyCW = 1 }   -- Mission clock = local time of the map, UTC+h (as MOOSE)
  function sunAt(p, dt)   -- Sun elevation in degrees at point p at mission time (+ dt seconds)
    local lat, lon = coord.LOtoLL(p)
    local t, d = timer.getAbsTime() + (dt or 0), env.mission.date or {}
    local b = 2 * math.pi / 365 * (CUM[d.Month or 6] + (d.Day or 21) + math.floor(t / 86400) - 81)
    local eot = 9.87 * math.sin(2 * b) - 7.53 * math.cos(b) - 1.5 * math.sin(b)   -- Equation of time in min
    local h = math.rad(15 * ((t % 86400) / 3600 - (TZ[env.mission.theatre] or lon / 15) + lon / 15 + eot / 60 - 12))
    local decl, la = math.rad(23.44) * math.sin(b), math.rad(lat)
    return math.deg(math.asin(math.sin(la) * math.sin(decl) + math.cos(la) * math.cos(decl) * math.cos(h)))
  end
  local easy = true
  pcall(function()
    local fo = env.mission.forcedOptions
    if fo and fo.easyCommunication ~= nil then easy = fo.easyCommunication return end
    local h = io.open(lfs.writedir() .. "Config\\options.lua", "r")
    if h then easy = h:read("*a"):match('%["easyCommunication"%]%s*=%s*(%a+)') ~= "false" h:close() end
  end)
  -- Bug reports: the app logs map, mission and Easy Communication once per mission ("SESSION;map;mission;easy 1|0")
  pcall(function()
    local m, name = env.mission, ""
    pcall(function() name = tostring(m.sortie or "") if env.getValueDictByKey and name:find("^DictKey_") then name = env.getValueDictByKey(name) end end)
    evt(string.format("SESSION;%s;%s;%d", clean(tostring(m.theatre)), clean(name), easy and 1 or 0))
  end)
  -- Open DCS Theatre Control dialog (hot start/runway, answer to our request) shows its entries on opening instead of F5 ATC: the keys would hit "Abort ..."
  local dlg = {}
  world.addEventHandler({ onEvent = function(_, e)
    local u, bp, E = e.initiator, world.BirthPlace or {}, world.event
    if not (u and u.getPlayerName and u:getPlayerName()) then return end
    if e.id == E.S_EVENT_BIRTH then dlg[u:getName()] = not u:inAir() and e.subPlace ~= bp.wsBirthPlace_Park and e.subPlace ~= bp.wsBirthPlace_Heliport_Cold or nil
    elseif e.id == E.S_EVENT_TAKEOFF or e.id == E.S_EVENT_RUNWAY_TAKEOFF or e.id == E.S_EVENT_ENGINE_SHUTDOWN and not u:inAir() then dlg[u:getName()] = nil end   -- Engine off in the air: DCS approach dialog stays open
  end })
  local function menuIndex(line)
    local unit, kind, target, fl = line:match("^MENU;([^;]+);(%a+);([^;]+);?(.*)$")
    local u = unit and Unit.getByName(unit)
    if not u then return end
    local native = kind ~= "tanker" and fl:find("n")   -- #88 (rmac7664): no keys for this player on the app PC (dedicated server): the hook sends the lighting call
    local me, side, list, want = u:getPoint(), u:getCoalition(), {}, nil
    local function d(o) local p = o:getPoint() return (p.x - me.x) ^ 2 + (p.z - me.z) ^ 2 end
    local function no(why) evt(string.format("M;%s;%s;0;%s", clean(unit), kind, clean(why))) end
    local f
    if dlg[unit] then return no("DCS-Theatre-Control-Dialog offen (Heißstart oder schon gemeldet)") end   -- also tanker: F5 showed the dialog entries
    if kind ~= "tanker" then
      for _, x in ipairs(fields) do if tostring(x.id) == target then f = x end end
      if not f then return no("Platz " .. target .. " nicht in der Mission") end
      local sun = sunAt(f.p)
      if sun >= 6 and not fl:find("w") then return no(string.format("Tag (Sonne %.0f Grad, gute Sicht)", sun)) end
      if not easy and not native then return no("Easy Communication aus") end
      for _, s in ipairs({ coalition.side.NEUTRAL, side }) do
        for _, a in ipairs(coalition.getServiceProviders(s, coalition.service.ATC) or {}) do list[#list + 1] = a end
      end
      local function key(a) local at = a:getDesc().attributes or {} return (at.Airfields or at["Arresting Gear"]) and d(a) or d(a) + 1e10 end
      table.sort(list, function(l, r) return key(l) < key(r) end)
      want = function(a) return a:getID() == f.id end
    else
      if not easy then return no("Easy Communication aus") end   -- blind keys would get stuck in the menu or hit "Abort rejoin"
      list = coalition.getServiceProviders(side, coalition.service.TANKER) or {}
      table.sort(list, function(l, r) return d(l) < d(r) end)
      want = function(t) local g = t.getGroup and t:getGroup() return g and g:getName() == target end
    end
    for i, o in ipairs(list) do
      if want(o) then
        if i > 10 and not native then return no(string.format("Nr. %d von %d, DCS listet nur 10", i, #list)) end
        if f then
          if not fl:find("s") then   -- s: airfield stays silent (no audible DCS answer)
            pcall(f.ab.setRadioSilentMode, f.ab, false)
            timer.scheduleFunction(function() pcall(f.ab.setRadioSilentMode, f.ab, true) end, nil, timer.getTime() + 15)
          end
          dlg[unit] = true   -- the answer opens the DCS dialog (until takeoff or shutdown)
          if native then   -- #88: the hook sends the call from the server environment (DcsTheatreControlHook.lua NATIVEA), no keys
            local ship = (o:getDesc() or {}).category == Airbase.Category.SHIP
            local msg = kind == "dep" and "wMsgLeaderRequestEnginesLaunch" or ship and "wMsgLeaderInboundCarrier" or "wMsgLeaderInbound"
            log("Befeuerung " .. tostring(f.name) .. ": " .. msg .. " nativ fuer " .. unit)
            return drop(clean(unit) .. "|" .. tostring(f.id) .. "|" .. msg, ".nat")
          end
        elseif not fl:find("s") then   -- R304 tanker: a muted DCS tanker ignores "Intent to refuel" (forum jojojung, Hornet/KC-130 log), so it is audible while refuelling
          local g = o:getGroup()
          -- ponytail: fixed 15 min window after the last menu press; let the app report the end of the refuelling if that ever matters
          local was = (loud[g:getName()] or 0) <= timer.getTime()
          loud[g:getName()] = timer.getTime() + 900
          pcall(function() g:getController():setOption(SILENCE, false) end)   -- the periodic silenceAll mutes it again after the window
          if was then   -- DCS ignores "Intent to refuel" right after un-muting, a later press works (jojo, Discord, 0.23.19 log): the app presses 5 s later
            local msg = string.format("M;%s;%s;%d;%d", clean(unit), kind, i, #list)
            return timer.scheduleFunction(function() evt(msg) end, nil, timer.getTime() + 5)
          end
        end
        return evt(string.format("M;%s;%s;%d;%d", clean(unit), kind, i, #list))
      end
    end
    no((f and "Platz " or "Tanker ") .. target .. " nicht in der DCS-Liste (Koalition)")
  end

  -- F10 map: control zones, reporting points and named routes of the airfields. App: "DRAW;C;style;x;z;r|T;style;x;z;text|L;style;x1;z1;x2;z2|…",
  -- style 1 zone/reporting point (blue), 2 arrival route (green), 3 departure route (orange, dashed). Every DRAW replaces the previous drawing (app restart).
  local drawIds, DRAW0 = {}, 7730000   -- mark ids share one number range with the players' own marks and other scripts
  local STYLE = { { 0.2, 0.5, 1, 0.9 }, { 0.1, 0.7, 0.2, 0.9 }, { 0.95, 0.5, 0.1, 0.9 } }
  local function draw(line)
    for _, id in ipairs(drawIds) do trigger.action.removeMark(id) end
    drawIds = {}
    for part in line:sub(6):gmatch("[^|]+") do
      local f = {}
      for v in part:gmatch("[^;]+") do f[#f + 1] = v end
      local s, p, id = tonumber(f[2]), { x = tonumber(f[3]), y = 0, z = tonumber(f[4]) }, DRAW0 + #drawIds + 1
      local c = STYLE[s] or STYLE[1]
      if f[1] == "C" then trigger.action.circleToAll(-1, id, p, tonumber(f[5]), c, { 0, 0, 0, 0 }, 1, true)
      elseif f[1] == "L" then trigger.action.lineToAll(-1, id, p, { x = tonumber(f[5]), y = 0, z = tonumber(f[6]) }, c, s == 3 and 2 or 1, true)
      elseif f[1] == "T" then trigger.action.textToAll(-1, id, p, c, { 0, 0, 0, 0 }, 11, true, f[5]) end
      drawIds[#drawIds + 1] = id
    end
    log("F10-Karte: " .. #drawIds .. " Zeichnungen")
  end

  local function command(line)
    if line:match("^MENU;") then pcall(menuIndex, line) return end
    local lg = line:match("^LOUD;(.+)$")   -- issue #45: tanker of another player (dedicated server) un-muted, he presses "Intent to refuel" himself
    if lg then
      pcall(function()
        loud[lg] = timer.getTime() + 900
        Group.getByName(lg):getController():setOption(SILENCE, false)
      end)
      return
    end
    local tfg, tff = line:match("^TFREQ;(.+);([%d%.]+)$")   -- forum (JSF_Aggie): TankerMissionFreq=false -> DCS tanker on the app's tanker frequency, so it hears Intent to refuel
    if tfg then
      pcall(function() Group.getByName(tfg):getController():setCommand({ id = "SetFrequency", params = { frequency = tonumber(tff) * 1000000, modulation = 0 } }) end)
      log("Tanker " .. tfg .. " auf " .. tff .. " MHz")
      return
    end
    if line:match("^DRAW;") then draw(line) return end
    local ti, ton, tu = line:match("^THREAT;(%d+);([012]);(.+)$")   -- #92: player checked in (1) / in hot (2) / out (0) at threat range ti (0-based)
    if ti then
      if A._threat then
        local zi = tonumber(ti) + 1
        A._threat.on[zi] = A._threat.on[zi] or {}
        A._threat.on[zi][tu] = ton ~= "0" and tonumber(ton) or nil
        pcall(A._threat.roe)
      end
      log("Befehl " .. line)
      return
    end
    local fl = line:match("^FLAG;(.+);1$")   -- #66: a pilot reported a task complete -> the doneflag of its zone (only flags named in a task zone)
    if fl then
      for _, t in ipairs(A._tasks or {}) do if t.done == fl then pcall(trigger.action.setUserFlag, fl, 1) log("Befehl " .. line) return end end
      return
    end
    local wu, wt = line:match("^WHEEL;([^;]+);(.*)$")   -- VR: radio wheel as text to the player, empty = wheel closed
    if wu then
      local u = Unit.getByName(wu)
      if u then trigger.action.outTextForUnit(u:getID(), wt, wt == "" and 1 or 600, true) end   -- clearView: replaces the previous wheel text
      return
    end
    if line:match("^MARK;") or line:match("^LASE") then pcall(jtacCmd, line) log("Befehl " .. line) return end   -- J4
    local sx, sz, sk = line:match("^SIGNAL;([%-%d%.]+);([%-%d%.]+);(%a+)")   -- FI6: survivor signals, orange smoke by day, red flare at night
    if sx then
      pcall(function()
        local p = { x = tonumber(sx), z = tonumber(sz) }
        p.y = land.getHeight({ x = p.x, y = p.z })
        if sk == "flare" then trigger.action.signalFlare(p, (trigger.flareColor or {}).Red or 1, 0)
        else trigger.action.smoke(p, (trigger.smokeColor or {}).Orange or 3) end
      end)
      log("Befehl " .. line)
      return
    end
    local fc, fx, fz, fd, fn, fdx, fdz, fs = line:match("^FLARE;(%a+);([%-%d%.]+);([%-%d%.]+);([%d%.]+);(%d+);([%-%d%.]+);([%-%d%.]+);?(%a*)")   -- Warbirds (WWII): Very flares beside the runway after the spoken clearance (n flares 7 m apart, 1.5 s stagger), orange smoke with the first one on request
    if fc then
      pcall(function()
        local FC, SC = trigger.flareColor or {}, trigger.smokeColor or {}
        local col = ({ green = FC.Green or 0, red = FC.Red or 1, yellow = FC.Yellow or 3 })[fc]
        if not col then return end
        for i = 0, (tonumber(fn) or 1) - 1 do
          local p = { x = tonumber(fx) + 7 * i * tonumber(fdx), z = tonumber(fz) + 7 * i * tonumber(fdz) }
          p.y = land.getHeight({ x = p.x, y = p.z })
          timer.scheduleFunction(function()
            pcall(function()
              trigger.action.signalFlare(p, col, 25 + 40 * i)
              if i == 0 and fs == "orange" then trigger.action.smoke(p, SC.Orange or 3) end
            end)
          end, nil, timer.getTime() + tonumber(fd) + 1.5 * i)
        end
      end)
      log("Befehl " .. line)
      return
    end
    if line:match("^CV") then carrierCmd(line) return end
    local dv = line:match("^DIVERT;([^;]+)")
    if dv then   -- N40: approach to captured airfield -> new airfield, there anew in the sequence
      local best = carrierCmd(line)
      if best and flights[dv] then flights[dv].field = best; setFlag(dv, "arr") end
      return
    end
    local og, ox, oz = line:match("^ORBIT;([^;]+);([-%d.]+);([-%d.]+)$")
    if og then   -- LD9: AWACS evades a threat – 10 min circle at the new point at its altitude, then on as planned
      local g = Group.getByName(og)
      local u = g and g:getUnit(1)
      if u then
        g:getController():pushTask({ id = "ControlledTask", params = { stopCondition = { duration = 600 },
          task = { id = "Orbit", params = { pattern = "Circle", point = { x = tonumber(ox), y = tonumber(oz) }, altitude = u:getPoint().y, speed = 180 } } } })
      end
      return
    end
    local rg, rf = line:match("^RTB;([^;]+);(.+)$")
    if rg then   -- LD7: AI fighter checks out with the AWACS -> approach under DCS Theatre Control (flag arr, lands at the named airfield)
      local g = Group.getByName(rg)
      for _, f in ipairs(fields) do
        if g and f.name == rf and not flights[rg] then
          flights[rg] = { field = f, kind = "arr" }; setFlag(rg, "arr")
          g:getController():setTask({ id = "Mission", params = { route = { points = {
            { type = "Land", action = "Landing", airdromeId = f.id, x = f.p.x, y = f.p.z, alt = f.p.y, alt_type = "BARO", speed = 150 } } } } })
        end
      end
      return
    end
    -- LD1: assignment by AWACS (app, Abm) -> the AI fighter really attacks the group (AttackGroup laid over the mission task); DISENGAGE
    -- (skip it/reset) takes it away again, only while the target is alive (if it is shot down, DCS has already ended the task itself: no second pop)
    local eg, et = line:match("^ENGAGE;([^;]+);(.+)$")
    local dg = line:match("^DISENGAGE;(.+)$")
    if eg or dg then
      A.engaged = A.engaged or {}
      local function alive(n) local x = n and Group.getByName(n) return x and (not x.isExist or x:isExist()) and x end
      local g = Group.getByName(eg or dg)
      if g then pcall(function()
        if alive(A.engaged[eg or dg]) then g:getController():popTask() end
        A.engaged[eg or dg] = nil
        local t = alive(et)
        if t then g:getController():pushTask({ id = "AttackGroup", params = { groupId = t:getID() } }); A.engaged[eg] = et end
      end) end
      log("Befehl " .. line)
      return
    end
    local c, name, a, b = line:match("^(%u+);([^;]+);?([^;]*);?([^;]*)")
    local g = name and flights[name] and Group.getByName(name)
    if not g then return end
    local st = stateOf(name)
    if c == "START" and st == "dep" then
      cmd(g, "Start")
      setFlag(name, "dep-go")
    elseif c == "WAIT" and st == "arr" then
      local u = g:getUnit(1)
      local p = u and u:getPoint()
      if not p then return end
      A.holdPt = A.holdPt or {}
      A.holdPt[name] = { x = p.x, z = p.z }
      g:getController():pushTask({ id = "Orbit", params = { pattern = "Circle", point = { x = p.x, y = p.z },
                                                           altitude = (tonumber(b) or 6000) * 0.3048, speed = 118 } })   -- 230 kt (Tower.HoldKt)
      setFlag(name, "arr-hold")
      timer.scheduleFunction(function()   -- continue after the announced time at the latest
        if stateOf(name) == "arr-hold" and Group.getByName(name) then command("RESUME;" .. name) end
      end, nil, timer.getTime() + (tonumber(a) or 300))
    elseif c == "STACK" and st == "arr-hold" and A.holdPt and A.holdPt[name] then   -- Holding: new altitude at the same point
      local hp = A.holdPt[name]
      g:getController():popTask()
      g:getController():pushTask({ id = "Orbit", params = { pattern = "Circle", point = { x = hp.x, y = hp.z },
                                                           altitude = (tonumber(a) or 6000) * 0.3048, speed = 118 } })   -- 230 kt (Tower.HoldKt)
    elseif c == "RESUME" and st == "arr-hold" then   -- continue to the landing point: DCS does approach and runway itself (own waypoints before it -> DCS circles again)
      g:getController():popTask()
      setFlag(name, "arr")
    end
    log("Befehl " .. line)
  end

  local stateNext, stateMax, stateLog = 0, 0, 60
  timer.scheduleFunction(function(_, t)
    if t >= stateNext then
      stateNext = t + (cvNear and 0.25 or 0.5)
      local c0 = os.clock()
      local ok, err = pcall(state)
      if not ok then env.error("DCS Theatre Control state: " .. tostring(err)) end
      stateMax = math.max(stateMax, os.clock() - c0)   -- forum 0.16 (VR): time in the DCS frame, in dcs.log from 2 ms (big missions)
      if t >= stateLog then
        if stateMax >= 0.002 then log(string.format("Status-Takt bis %.0f ms im DCS-Frame", stateMax * 1000)) end
        stateLog, stateMax = t + 60, 0
      end
    end
    local files = {}
    local okDir, errDir = pcall(function()   -- F7 (review no. 10): TEMP folder gone -> error in lfs.dir; the timer keeps running (F10 menu, state file)
      for f in lfs.dir(dir) do
        local ext = f:sub(-4)
        if ext == ".out" or ext == ".cmd" then files[#files + 1] = f end
      end
    end)
    if not okDir then
      if t >= A._heart.dirLog then env.error("DCS Theatre Control menu dir: " .. tostring(errDir)) A._heart.dirLog = t + 60 end
      pcall(lfs.mkdir, dir)
    end
    table.sort(files)
    for _, f in ipairs(files) do
      local h = io.open(dir .. "\\" .. f, "r")
      if h then
        local s = h:read("*a")
        h:close()
        if f:sub(-4) == ".cmd" then
          pcall(command, s)
        else
          local gid, sec, text = s:match("^(%d+)|(%d+)|(.*)$")   -- "gid|sek|text"; old: "gid|text" (without display duration)
          if not gid then gid, text = s:match("^(%d+)|(.*)$") end
          gid = tonumber(gid) or 0
          text = text or s
          local dur = tonumber(sec) or math.max(20, #text / 8)   -- Display duration from the app (AI radio short), otherwise reading time: at least 20 s, long texts longer
          local side = tonumber(f:match("%-c(%d)%.out$"))   -- "{ticks}-0-c{side}.out": to all of that coalition only (R356)
          if gid ~= 0 then trigger.action.outTextForGroup(gid, text, dur)
          elseif side then trigger.action.outTextForCoalition(side, text, dur)
          else trigger.action.outText(text, dur) end
        end
      end
      os.remove(dir .. "\\" .. f)
    end
    return t + 0.25
  end, nil, timer.getTime() + 1)

  log("bereit (" .. #fields .. " Plätze)")
end

timer.scheduleFunction(function()
  local ok, err = pcall(start)
  if not ok then env.error("DCS Theatre Control: " .. tostring(err)) end
end, nil, timer.getTime() + 1)
