-- Offline test DcsTheatreControlMission.lua with a rebuilt DCS API.
-- "C:\Program Files\Eagle Dynamics\DCS World\bin\luae.exe" tests\missiontest.lua mod\Scripts\DcsTheatreControl\DcsTheatreControlMission.lua
local T, queue, handlers, groups, events, files, nats = 0, {}, {}, {}, {}, {}, {}
local function vec(x, z) return { x = x, y = 0, z = z } end
local tmp = os.getenv("TEMP") .. "\\dcstc-missiontest"
os.execute('mkdir "' .. tmp .. '\\DcsTheatreControl-Menu" 2>nul')
for _, id in ipairs({ "23", "26", "map" }) do os.remove(tmp .. "\\DcsTheatreControl-Terrain-Caucasus-" .. id .. ".txt.tmp") end
local realGetenv = os.getenv
os.getenv = function(k) if k == "TMP" then return tmp end return realGetenv(k) end
lfs = { mkdir = function() end, attributes = function() return { modification = os.time() } end,
        dir = function() local l = {} for k in pairs(files) do l[#l + 1] = k end local i = 0 return function() i = i + 1 return l[i] end end }
-- Simulate the app's files: io.open on DcsTheatreControl-Menu\*.cmd reads from files
local realOpen = io.open
io.open = function(path, mode)
  local name = path:match("DcsTheatreControl%-Menu\\(.+)$")
  if mode == "r" and name and files[name] then local s = files[name] return { read = function() return s end, close = function() end } end
  if mode == "w" and name then
    return { write = function(_, s) files["w:" .. name] = s end, close = function() end }
  end
  return realOpen(path, mode)
end
local realRemove = os.remove
os.remove = function(p) local name = p:match("DcsTheatreControl%-Menu\\(.+)$") if name then files[name] = nil return true end return realRemove(p) end
os.rename = function(a, b)
  local an, bn = a:match("DcsTheatreControl%-Menu\\(.+)$"), b:match("DcsTheatreControl%-Menu\\(.+)$")
  if an and bn and bn:match("%.evt$") then events[#events + 1] = files["w:" .. an] end
  if an and bn and bn:match("%.nat$") then nats[#nats + 1] = files["w:" .. an] end
  if an then files["w:" .. an] = nil end
  return true
end

FOG = { 0, 0 }
env = { info = function(s) if os.getenv("DBG") then print(s) end end, error = function(s) print("ENV ERROR " .. s) end, mission = { theatre = "Caucasus", weather = {}, coalition = {
  blue = { bullseye = { x = 0, y = 0 }, country = { { id = 2, plane = { group = { { name = "Players", units = { { skill = "Client", parking = "1", name = "P1", onboard_num = "103" } },
           route = { points = { { airdromeId = 26 } } } } } } } } } } } }
country = { id = { USA = 2, RUSSIA = 0 } }
timer = { getTime = function() return T end, scheduleFunction = function(f, a, t) queue[#queue + 1] = { f = f, a = a, t = t } end }
world = { event = { S_EVENT_BIRTH = 15, S_EVENT_LAND = 4, S_EVENT_CRASH = 5, S_EVENT_DEAD = 8, S_EVENT_UNIT_LOST = 30, S_EVENT_ENGINE_SHUTDOWN = 19,
                    S_EVENT_SHOT = 1, S_EVENT_HIT = 2, S_EVENT_EJECTION = 6, S_EVENT_PILOT_DEAD = 9, S_EVENT_SHOOTING_START = 23, S_EVENT_SHOOTING_END = 24, S_EVENT_KILL = 28, S_EVENT_REFUELING = 7, S_EVENT_REFUELING_STOP = 14, S_EVENT_TAKEOFF = 3, S_EVENT_LANDING_QUALITY_MARK = 36 },
          addEventHandler = function(h) handlers[#handlers + 1] = h end, VolumeType = { SPHERE = 1 },
          weather = { getFogThickness = function() return FOG[1] end, getFogVisibilityDistance = function() return FOG[2] end }, removeJunk = function() end }
MENU = {}
GROUPS = {}   -- R390: submenus { name, n = entries } – at most 9 per level (DCS F10)
missionCommands = { addSubMenuForGroup = function(_, name, parent) local g = { name = name, n = 0 }; if parent then parent.n = parent.n + 1 end; GROUPS[#GROUPS + 1] = g; return g end,
                    addCommandForGroup = function(_, name, parent, fn, arg) if parent then parent.n = parent.n + 1 end; MENU[#MENU + 1] = { name = name, fn = fn, arg = arg } end }
function menu(name, v) for _, m in ipairs(MENU) do if m.name == name and (v == nil or m.arg.v == v) then m.fn(m.arg) return end end error("Menü fehlt: " .. name) end
OUT = {}   -- Texts in game: { gid, text, display duration }
trigger = { action = { outText = function(t, d) OUT[#OUT + 1] = { 0, t, d } end, outTextForGroup = function(g, t, d) OUT[#OUT + 1] = { g, t, d } end,
                       outTextForUnit = function(u, t, d, c) OUT[#OUT + 1] = { "u" .. u, t, d, c } end,
                       outTextForCoalition = function(s, t, d) OUT[#OUT + 1] = { "c" .. s, t, d } end } }
atmosphere = { getWind = function() return vec(1, 1) end, getTemperatureAndPressure = function() return 288, 101325 end }
landX = nil   -- Land from this x coordinate (CVTURN test), otherwise water (3)
land = { getHeight = function() return 0 end, getSurfaceType = function(v) return landX and v.x >= landX and 1 or 3 end }
AI = { Option = { Ground = { id = { ROE = "roe", ALARM_STATE = "alarm" }, val = { ROE = { WEAPON_HOLD = 4, OPEN_FIRE = 2 }, ALARM_STATE = { AUTO = 0, GREEN = 1, RED = 2 } } }, Air = { id = { SILENCE = "silence", PROHIBIT_WP_PASS_REPORT = "nowp" } } } }
gSilent = {}   -- R304: radio silence per group (setOption SILENCE)
gNoWp = {}   -- R312: waypoint report prohibited per group
Airbase = { Category = { AIRDROME = 0, SHIP = 2 } }
Weapon = { Category = { SHELL = 0, MISSILE = 1, ROCKET = 2, BOMB = 3 }, MissileCategory = { AAM = 1, SAM = 2 }, GuidanceType = { IR = 2, RADAR_ACTIVE = 3, RADAR_SEMI_ACTIVE = 4 } }
abSilent = {}
local function airbase(name, id, x, z)
  local spots = {}
  for i = 1, 6 do spots[i] = { vTerminalPos = vec(x, z + (i - 1) * 50), Term_Index = i, Term_Type = (i == 6) and 104 or 72 } end
  spots[7] = { vTerminalPos = vec(x + 1500, z), Term_Index = 7, Term_Type = 16 }   -- #26: spawn point on the runway
  return { getName = function() return name end, getID = function() return id end, getPoint = function() return vec(x, z) end,
           getDesc = function() return { category = 0 } end, getRunways = function() return {} end, getCoalition = function() return 2 end,
           getParking = function() return spots end, setRadioSilentMode = function(_, s) abSilent[name] = s end }
end
local cvSilent
local bases = { airbase("Kutaisi", 26, 0, 0), airbase("Senaki", 23, 0, 100000),
  { getName = function() return "CVN-73" end, getDesc = function() return { category = 2 } end, getID = function() return 99 end, getPoint = function() return vec(0, 300000) end, setRadioSilentMode = function(_, s) cvSilent = s end } }
world.getAirbases = function() return bases end

local planes = {}
local function unit(name, x, z, player, side)
  local u = { name = name, p = vec(x, z), v = vec(0, 0), air = false }
  function u:getName() return self.name end
  function u:getPoint() return self.p end
  function u:getPosition() return { p = self.p, x = vec(1, 0), z = vec(0, 1) } end
  function u:getVelocity() return self.v end
  function u:inAir() return self.air end
  function u:getPlayerName() return player end
  function u:getDesc() return { box = { max = { x = 8, z = 6 }, min = { x = -9 } }, category = 0, fuelMassMax = 4899 } end
  function u:getAmmo() return self.ammo or {} end
  function u:getDrawArgumentValue(a) return a == 0 and 0.5 or 0 end   -- Gear half: distinguishable from tank (1.00)
  function u:getCountry() return 2 end
  function u:getCoalition() return side or 2 end
  function u:getLife() return 1 end
  function u:getLife0() return 1 end
  function u:isExist() return true end
  function u:isActive() return true end
  function u:getCallsign() return name end
  function u:getTypeName() return WBTYPE or "FA-18C_hornet" end
  function u:getID() return 1 end
  function u:getGroup() return { getName = function() return u.group end, getID = function() return 1 end, getController = function() return groups[u.group]:getController() end } end
  function u:getCategory() return 1 end
  function u:hasAttribute(a) return a == "AWACS" and (self.group or ""):find("Overlord", 1, true) ~= nil end
  return u
end
local function plane(name, x, z, player)
  local u = unit(name, x, z, player)
  local g = { getUnits = function() return { u } end, getName = function() return name end, getID = function() return 1 end, getUnit = function() return u end,
    getController = function() return { setOption = function(_, id, v) if id == 7 then gSilent[name] = v elseif id == 19 then gNoWp[name] = v end end } end }
  planes[#planes + 1] = { g = g, u = u }
  return u
end
local tasks, RADAR = {}, {}   -- RADAR: what the AWACS has detected
coalition = {
  getGroups = function(side, cat)
    local l = {}
    if cat == 0 and side == 2 then for _, p in ipairs(planes) do l[#l + 1] = p.g end end
    if cat == 2 and side == 1 then for _, g in ipairs(REDGROUND or {}) do l[#l + 1] = g end end
    if cat == 3 and side == 1 then for _, g in ipairs(REDSHIPS or {}) do l[#l + 1] = g end end
    for _, g in pairs(groups) do if g.cat == cat and side == 2 then l[#l + 1] = g end end
    return l
  end,
  getStaticObjects = function(side) return side == 1 and REDSTATIC or {} end,
  addGroup = function(ctry, cat, d)
    local g = { d = d, cat = cat }
    local u = unit(d.units[1].name, d.units[1].x, d.units[1].y, nil)
    u.group = d.name
    u.air = d.units[1].alt and d.units[1].alt > 100 or false
    function g:getController() return { setOption = function(_, id, v) if id == 7 then gSilent[d.name] = v end end, setTask = function(_, t) g.task = t end,
      setCommand = function(_, c) tasks[#tasks + 1] = d.name .. ":" .. c.id end,
      setAltitude = function(_, m) tasks[#tasks + 1] = d.name .. ":alt " .. math.floor(m + 0.5) end,
      pushTask = function(_, t) tasks[#tasks + 1] = d.name .. ":push " .. t.id end, popTask = function() tasks[#tasks + 1] = d.name .. ":pop" end,
      getDetectedTargets = function() return d.name:find("Overlord", 1, true) and RADAR or {} end } end
    function g:getUnit() return u end
    function g:getUnits() return { u } end
    function g:getName() return d.name end
    function g:getID() return 1 end
    function g:destroy() groups[d.name] = nil end
    groups[d.name] = g
    return g
  end,
}
Group = { Category = { AIRPLANE = 0, HELICOPTER = 1, GROUND = 2, SHIP = 3 }, getByName = function(n) return groups[n] end }
-- Carrier (M5): editor data (radio, TACAN, ICLS) and ship in the world
env.mission.coalition.blue.country[1].ship = { group = { { name = "CVN", units = { { type = "CVN_73", frequency = 127500000, unitId = 501 } }, route = { points = { { x = 1000, y = 2000, speed = 10, task = { id = "ComboTask", params = { tasks = {
  { id = "WrappedAction", params = { action = { id = "ActivateBeacon", params = { channel = 73, modeChannel = "X" } } } },
  { id = "WrappedAction", params = { action = { id = "ActivateICLS", params = { channel = 11 } } } } } } } }, { x = 5000, y = 2000, speed = 12 }, { x = 9000, y = 2000, speed = 12 } } } } } }
env.mission.coalition.blue.country[1].plane.group[2] = { name = "Hornet CV", units = { {} }, route = { points = { { type = "Land", linkUnit = 501 } } } }
plane("Hornet CV", 3000, 2000).air = true
env.mission.coalition.blue.country[1].plane.group[3] = { name = "Viper", frequency = 141, task = "CAP", units = { {} } }   -- AI radio: flight frequency, editor task (R376)
env.mission.coalition.blue.country[1].plane.group[4] = { name = "Warbirds", units = {   -- Warbirds part 4: crystals of the player slots (X line)
  { skill = "Client", type = "P-51D", name = "WB1", x = 500, y = 0, Radio = { [1] = { channels = { [1] = 105, [2] = 124500000, [3] = 122, [4] = 131 } } } },   -- Hz are normalised
  { skill = "Client", type = "F-16C_50", name = "Jet1", x = 600, y = 0, Radio = { [1] = { channels = { [1] = 124 } } } },   -- a jet gets none
  { skill = "High", type = "P-51D", name = "AI51", x = 700, y = 0 } },
  route = { points = { { type = "TakeOffParking", airdromeId = 26 }, { type = "Land", airdromeId = 23 } } } }
env.mission.coalition.blue.country[1].plane.group[5] = { name = "Warbirds2", units = { { skill = "Client", type = "P-47D-30", name = "WB2", x = 0, y = 100300 } },   -- no Radio table: type defaults
  route = { points = { { type = "Turning Point" }, { type = "Land", x = 100, y = 100 } } } }   -- no airdromeId: nearest airfield to the Land point
env.mission.coalition.blue.country[1].helicopter = { group = {   -- mission AI (airfield radio): round trip Kutaisi, air start to Senaki
  { name = "Mission Huey", units = { {} }, route = { points = { { type = "TakeOffParking", airdromeId = 26 }, { type = "Turning Point" }, { type = "Land", airdromeId = 26 } } } },
  { name = "Mission Hip", units = { {} }, route = { points = { { type = "Turning Point" }, { type = "Land", airdromeId = 23 } } } } } }
local cv = unit("CVN-73", 1000, 2000); cv.v = vec(10, 0); cv.air = false
function cv:getTypeName() return "CVN_73" end
groups["CVN"] = { cat = 3, getUnits = function() return { cv } end, getUnit = function() return cv end, getName = function() return "CVN" end, getController = function() return { getDetectedTargets = function() return {} end, setTask = function(_, k) cvTask = k end } end }
table.insert(env.mission.coalition.blue.country[1].ship.group, { name = "CG", units = { { type = "TICONDEROG", frequency = 252500000, unitId = 502 } } })   -- Red Crown: cruiser with air search radar (R line); the carrier gets none
local cg = unit("CG-52", 3000, 4000); cg.v = vec(5, 0); cg.air = false
function cg:getTypeName() return "TICONDEROG" end
groups["CG"] = { cat = 3, getUnits = function() return { cg } end, getUnit = function() return cg end, getName = function() return "CG" end, getController = function() return { getDetectedTargets = function() return {} end } end }

local function run(to)   -- Advance time, run due functions (return value = next due time)
  while true do
    table.sort(queue, function(a, b) return a.t < b.t end)
    local q = queue[1]
    if not q or q.t > to then break end
    table.remove(queue, 1)
    T = q.t
    local r = q.f(q.a, T)
    if r then queue[#queue + 1] = { f = q.f, a = q.a, t = r } end
  end
  T = to
end
local function find(prefix) local l = {} for n, g in pairs(groups) do if n:find(prefix, 1, true) then l[#l + 1] = g end end return l end
local function has(e) for _, x in ipairs(events) do if x == e then return true end end end
local function hasTask(s) for _, x in ipairs(tasks) do if x:find(s, 1, true) then return true end end end

-- A17: range zone of the mission and a red tank in it
env.mission.triggers = { zones = { { name = "Range Alpha", x = 20000, y = 0, radius = 3000 }, { name = "Range 62 268.5", x = 26000, y = 0, radius = 1000 },
  { name = "Dogbone Range 268.5", x = 32000, y = 0, radius = 500 }, { name = "Orange zone", x = 38000, y = 0, radius = 500 },   -- the word Range anywhere counts, "Orange" not   -- #56: second range, own name and frequency
  { name = "WEAPONS HOLD blue Kobuleti", x = 1000, y = 2000, radius = 9000 }, { name = "Weapons-Free - North", x = 0, y = 0, verticies = { { x = 3000, y = 4000 } } },   -- A5b: V lines
  { name = "Weapons depot", x = 5, y = 5, radius = 100 },
  { name = "TASK CAS Alpha", x = -40000, y = 0, radius = 2000, properties = { { key = "Brief", value = "Support troops; near Gori" }, { key = "Objective 2", value = "Return safely" },   -- #66: O lines
    { key = "objective1", value = "Destroy the armour" }, { key = "done_flag", value = "77" } } },
  { name = "task_sead red", x = -50000, y = 0, verticies = { { x = -50000, y = 3000 } }, properties = { { key = "flag", value = "12" } } },
  { name = "TASK BOMBING Delta", x = 0, y = 0, radius = 100 }, { name = "Taskforce CAS", x = 0, y = 0, radius = 100 },
  { name = "Threat Range 270.5", x = 60000, y = 0, radius = 2000 } } }   -- #92: threat range (zone index 3)
tank = unit("Tank1", 20000, 0, nil, 1)
function tank:getTypeName() return "T-72B" end
tank2 = unit("Tank2", 26000, 0, nil, 1); function tank2:getTypeName() return "BMP-2" end   -- #56: target of the second range
sam = unit("Sam1", 60000, 0, nil, 1); function sam:getTypeName() return "Kub 2P25 ln" end; sam.ammo = { { desc = { category = 1, missileCategory = 2 } } }   -- #92: SAM in the threat range
THREATROE = {}   -- #92: ROE and alarm state per group name as set by the mission
REDGROUND = { { getUnits = function() return { tank } end, getUnit = function() return tank end }, { getUnits = function() return { tank2 } end, getUnit = function() return tank2 end },
  { getUnits = function() return { sam } end, getUnit = function() return sam end, getName = function() return "SAM" end,
    getController = function() return { setOption = function(_, id, v) if id == "roe" then THREATROE.SAM = v elseif id == "alarm" then THREATROE.alarm = v end end, getDetectedTargets = function() return {} end } end } }
static1 = unit("Depot1", 20000, 2000, nil, 1); function static1:getTypeName() return "Warehouse" end; REDSTATIC = { static1 }   -- R369: static object and ship of the red side in the range
ship1 = unit("Boat1", 20000, -2000, nil, 1); function ship1:getTypeName() return "Speedboat" end
REDSHIPS = { { getUnits = function() return { ship1 } end, getUnit = function() return ship1 end, getName = function() return "RedBoat" end,
  getController = function() return { getDetectedTargets = function() return {} end } end } }
DCSTC_SPAWNTEST = true   -- since 0.9.4 the mod spawns nothing; the spawn code is still tested here
DCSTC_OPTIONS = { arrivals = { Senaki = 2 }, crew = true }   -- Ground crew is off by default, test it here too   -- Arrivals at mission start
DCSTC_CONFIG = { Frequencies = { AWACS = 252.5, Tanker = "bad", Range = 5 }, Notams = { Kutaisi = { "runway 07 closed" } }, Bogus = 1 }   -- B3: set by the mission before DCS Theatre Control starts
dofile(arg[1])
-- R313: silent already on load (starting lineup) and immediately on birth, without a timer
assert(gSilent["Hornet CV"] == true and gNoWp["Hornet CV"] == true, "R313: Startaufstellung nicht beim Laden stumm")
local late = plane("Late 1", 9000, 0); late.air = true
local lg = planes[#planes].g
lg.getCategory = function() return Group.Category.AIRPLANE end
late.getGroup = function() return lg end
for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_BIRTH, initiator = late }) end
assert(gSilent["Late 1"] == true and gNoWp["Late 1"] == true, "R313: später erzeugter KI-Flug nicht bei der Geburt stumm")
assert(DCSTC, "DCSTC fehlt")

-- Player stands on Kutaisi parking spot 1 (player slot, taboo for AI)
local p1 = plane("P1", 0, 0, "Player1")
plane("RwyStart", 1500, 0)   -- #26: stands on the runway spawn point, gets no ground crew (the count below stays 1)
assert(cvSilent == nil); run(18); assert(cvSilent == true, "DCS Theatre Control des Trägers nicht stumm"); assert(#find("ATC GC") == 2 and has("C;P1;crew"), "Crew P1 fehlt: GC=" .. #find("ATC GC") .. " ev=" .. table.concat(events, ","))
-- B3: DCSTC_CONFIG set before DCS Theatre Control started -> exactly one CFG line (bad types and unknown key dropped), none again while unchanged
do
  local function cfgs() local l = {} for _, x in ipairs(events) do if x:find("^CFG;") then l[#l + 1] = x end end return l end
  local l = cfgs()
  assert(#l == 1 and l[1] == 'CFG;{"Frequencies":{"AWACS":252.500},"Notams":{"Kutaisi":["runway 07 closed"]}}', "B3: CFG vor dem Start: " .. table.concat(l, " | "))
  DCSTC_CONFIG = nil   -- mission drops it again: the next tick sends "{}" (clears the overlay), checked below
end
-- Forum (A-10C): each soldier is its own group; when the aircraft rolls (> 0.7 m/s) both walk sideways out of the wing span, never along the nose
do
  local half = p1:getDesc().box.max.z
  local st = {}
  for n, g in pairs(groups) do if n:find("ATC GC", 1, true) then st[#st + 1] = { n = n, g = g, p = g:getUnit():getPoint() } end end
  assert(#st == 2 and #st[1].g:getUnits() == 1 and #st[2].g:getUnits() == 1, "Soldaten nicht je eigene Gruppe")
  p1.v = vec(1, 0); run(T + 2); p1.v = vec(0, 0)
  for _, s in ipairs(st) do
    local pts = s.g.task and s.g.task.params.route.points
    assert(pts and #pts >= 2, "Soldat ohne Route beim Rollen: " .. s.n)
    local e = pts[#pts]
    assert(math.abs(e.y - 0) > half + 5, "Soldat bleibt in der Flaechenbreite: lat=" .. (e.y))
    assert(e.x <= s.p.x + 0.01, "Soldat geht nach vorn: " .. e.x .. " vs " .. s.p.x)
    for i = 2, #pts do assert(not (math.abs(pts[i].y) < half + 2 and pts[i].x > 0), "Route quert den Korridor vor dem Flugzeug") end
  end
end

assert(#find("ATC Senaki ARR") == 2, "Startanflüge Senaki: " .. #find("ATC Senaki ARR"))
-- R8: F10 Ground -> IFR clearance: without destination, then own/neutral airfields without the own one (Kutaisi under 5 km)
local ifr = {} for _, m in ipairs(MENU) do if type(m.arg) == "table" and tostring(m.arg.text):find("IFR clearance", 1, true) then ifr[#ifr + 1] = m.arg.text end end
assert(table.concat(ifr, "|") == "Ground: request IFR clearance|Ground: request IFR clearance to Senaki", "F10 IFR clearance: " .. table.concat(ifr, "|"))
-- F10 General -> Select airfield: nearest own/neutral airfields, text "switch <field>" like the radio wheel
local sel = {} for _, m in ipairs(MENU) do if type(m.arg) == "table" and tostring(m.arg.text):find("^switch ") then sel[#sel + 1] = m.arg.text end end
assert(table.concat(sel, "|") == "switch Senaki", "F10 Select airfield: " .. table.concat(sel, "|"))

-- Tanker + AWACS (mission has none)
assert(#find("ATC Texaco") == 1 and #find("ATC Arco") == 1 and #find("ATC Overlord") == 1, "Tanker/AWACS fehlen")
assert(hasTask("Texaco #") and hasTask(":ActivateBeacon"), "TACAN fehlt")

-- V9: low flyer appears only when the AWACS detects it (D lines)
Controller = { Detection = { RADAR = 1, DLINK = 32 } }
Object = { Category = { UNIT = 1 } }
local function stateFile() local f = realOpen(tmp .. "\\DcsTheatreControl-State.txt.tmp", "r") local s = f:read("*a") f:close() return s end
local low = unit("Bandit1", 50000, 0, nil, 1); low.air = true
run(T + 3); assert(not stateFile():find("D;2;Bandit1", 1, true), "Tiefflieger ohne Erfassung gemeldet")
RADAR[1] = { object = low }
run(T + 3); assert(stateFile():find("D;2;Bandit1;0", 1, true), "Erfassung fehlt: " .. stateFile())
RADAR[1].type = true
run(T + 3); assert(stateFile():find("D;2;Bandit1;1", 1, true), "Typ erkannt fehlt")
-- Warbirds part 4: X line per warbird player slot: channels from the Radio table (Hz normalised) or the type defaults, home = airfield at the spawn point, dest = last Land point (airdromeId or nearest airfield)
do
  local s = "\n" .. stateFile()
  assert(s:find("\nX;WB1;P-51D;Kutaisi;Senaki;105.000;124.500;122.000;131.000\n", 1, true), "X-Zeile WB1 (Radio-Tabelle, Hz): " .. s)
  assert(s:find("\nX;WB2;P-47D-30;Senaki;Kutaisi;105.000;124.000;125.000;126.000\n", 1, true), "X-Zeile WB2 (Typ-Standard, naechster Platz): " .. s)
  assert(not s:find("X;Jet1", 1, true) and not s:find("X;AI51", 1, true), "X-Zeile nur fuer Warbird-Spielerplaetze")
end
-- fog thickness without fog visibility (ATMOS-X): no "visibility 0 m"; real fog limits
FOG[1], FOG[2] = 300, 0; run(T + 12); assert(stateFile():find("G;%d+;%d+;80000;"), "Nebel ohne Sichtweite: " .. stateFile())
env.mission.weather.fog2 = { mode = 2 }   -- fog "auto" in the ME (fog off: see the end)
FOG[2] = 600; run(T + 12); assert(stateFile():find("G;%d+;%d+;600;"), "Nebelsicht fehlt: " .. stateFile()); FOG[1], FOG[2] = 0, 0
assert(("\n" .. stateFile()):find("\nP;P1;[^\n]*;1%.00;0%.50;a;103\n"), "Fahrwerk/Kategorie/Modex (#12) fehlt in der P-Zeile: " .. stateFile())
local huey = coalition.addGroup(2, Group.Category.HELICOPTER, { name = "Huey", units = { { name = "Huey", x = 900000, y = 0, alt = 300 } } })   -- N50: category h/a in P and T line
run(T + 3); assert(("\n" .. stateFile()):find("\nT;Huey;Huey;[^\n]*;h;%d+;[^;\n]*\n") and stateFile():find("T;Hornet CV;[^\n]*;a;%d+;[^;\n]*\n"), "Kategorie fehlt in der T-Zeile: " .. stateFile())
huey:destroy()
assert(stateFile():find("C;CVN-73;CVN;CVN_73;1000.0;2000.0;0.0000;10.0;2;127.500;73X;11;1.0;1.0;101325;0", 1, true), "Träger-Zeile fehlt: " .. stateFile())
do   -- Red Crown (plan E9): R line only for the cruiser (R;unit;group;type;x;z;side;freq), none for the carrier; the GCI line R;side stays a separate shape
  local s = "\n" .. stateFile()
  assert(s:find("\nR;CG-52;CG;TICONDEROG;3000.0;4000.0;2;252.500\n", 1, true), "R-Zeile für den Kreuzer fehlt: " .. s)
  assert(not s:find("\nR;CVN", 1, true) and not s:find("\nR;[^\n]*CVN_73"), "R-Zeile für den Träger: " .. s)
end
assert(stateFile():find("T;Hornet CV;Hornet CV;FA%-18C_hornet;[^\n]*;cv;"), "KI mit Landung auf dem Träger ohne Flag cv")
files["9-7.cmd"] = "CVTURN;CVN;0.5000;20"; run(T + 1)
local cp = cvTask and cvTask.params.route.points
assert(cp and math.abs(cp[2].x - (1000 + math.cos(0.5) * 50 * 1852)) < 1 and math.abs(cp[2].speed - 20 * 0.514444) < 0.01, "CVTURN wirkt nicht")
landX = 1000 + math.cos(0.5) * 20 * 1852   -- Landing 20 NM ahead: leg 13 NM (20 - 5 - 2)
cvTask = nil; files["9-7.cmd"] = "CVTURN;CVN;0.5000;20"; run(T + 1)
cp = cvTask and cvTask.params.route.points
assert(cp and math.abs(cp[2].x - (1000 + math.cos(0.5) * 13 * 1852)) < 1, "CVTURN: Schenkel nicht vor dem Land gekürzt")
landX = 1000 + math.cos(0.5) * 3 * 1852   -- Land already at 5 NM: do not turn
cvTask = nil; files["9-7.cmd"] = "CVTURN;CVN;0.5000;20"; run(T + 1)
assert(cvTask == nil, "CVTURN: dreht trotz Land in 5 NM")
run(T + 3); assert(stateFile():find("2;127.500;73X;11;1.0;1.0;101325;1", 1, true), "C-Zeile ohne abgelehntes CVTURN")
landX = nil
files["9-8.cmd"] = "CVRESUME;CVN"; run(T + 1)
cp = cvTask.params.route.points
assert(#cp == 3 and cp[2].x == 5000 and cp[1].x == 1000, "CVRESUME: Route ab dem nächsten Wegpunkt")
run(T + 3); assert(stateFile():find("2;127.500;73X;11;1.0;1.0;101325;0", 1, true), "abgelehntes CVTURN bleibt nach CVRESUME stehen")
local hcv for _, p in ipairs(planes) do if p.g:getName() == "Hornet CV" then hcv = p.u end end   -- Redirect AI after three waveoffs (M6): landing waypoint at the nearest airfield, flag cv gone
groups["Hornet CV"] = { cat = 99, getUnit = function() return hcv end, getController = function() return { setTask = function(_, k) divTask = k end } end }
files["9-9.cmd"] = "DIVERT;Hornet CV"; run(T + 1)
groups["Hornet CV"] = nil
local dp = divTask and divTask.params.route.points
assert(dp and dp[2].type == "Land" and dp[2].airdromeId, "DIVERT ohne Landewegpunkt")
run(T + 1); assert(not stateFile():find("T;Hornet CV;[^\n]*;cv;"), "DIVERT: Flag cv bleibt")

do   -- Mission AI on its own route: dep-go at the start field, cleared beyond 5 NM (no "inbound" right after, even heading home), arr when heading in; "m" in the T line, no WAIT
  local mh = coalition.addGroup(2, Group.Category.HELICOPTER, { name = "Mission Huey", units = { { name = "MH1", x = 300, y = 0 } } })
  local mi = coalition.addGroup(2, Group.Category.HELICOPTER, { name = "Mission Hip", units = { { name = "MI1", x = 0, y = 100000 - 8 * 1852, alt = 300 } } })
  local u, v = mh:getUnit(), mi:getUnit()
  local function fl(n) return tostring(DCSTC.ai[n]) end
  v.v = vec(0, -50)   -- flying away from Senaki
  run(T + 3); assert(fl("Mission Huey") == "dep-go:Kutaisi" and ("\n" .. stateFile()):find("\nT;MH1;Mission Huey;[^\n]*;dep%-go:Kutaisi;[^\n]*;m\n"), "Missions-KI Abflug: " .. fl("Mission Huey") .. " " .. stateFile())
  assert(fl("Mission Hip") == "nil", "Missions-KI fliegt weg und ist arr")
  u.air, u.p, u.v = true, vec(0, 6 * 1852), vec(0, -50); run(T + 3)
  assert(fl("Mission Huey") == "nil" and not stateFile():find("T;MH1;[^\n]*;m\n"), "Missions-KI nach 5 NM / gleich zurück: " .. fl("Mission Huey"))
  v.v = vec(5, 50); run(T + 3); assert(fl("Mission Hip") == "arr:Senaki" and stateFile():find("T;MI1;[^\n]*;arr:Senaki;[^\n]*;m\n"), "Missions-KI Anflug: " .. fl("Mission Hip"))
  files["9-10.cmd"] = "WAIT;Mission Hip;300;3000"; run(T + 1); assert(not hasTask("Mission Hip:push"), "Missions-KI nimmt WAIT an")
  mh:destroy(); mi:destroy()
end

-- AI traffic: after 30 s first flight at Kutaisi
run(80)
local ai = {}
for n, g in pairs(groups) do if g.cat == 0 and (n:find("DEP") or n:find("ARR")) then ai[#ai + 1] = n end end
assert(#ai >= 1, "kein KI-Verkehr")
for _, n in ipairs(ai) do
  local flag = DCSTC.ai[n]
  local st, fld = tostring(flag):match("^([%a-]+):(.+)$")
  assert(st == "dep" or st == "arr", "Flag " .. tostring(flag))
  local u = groups[n].d.units[1]
  if st == "dep" then
    assert(u.parking ~= 1, "KI auf Spieler-Slot")
    files["9-1.cmd"] = "START;" .. n
    run(T + 1)
    assert(DCSTC.ai[n] == "dep-go:" .. fld and hasTask(n .. ":Start"), "START wirkt nicht")
  else
    files["9-2.cmd"] = "WAIT;" .. n .. ";600;6000"
    run(T + 1)
    assert(DCSTC.ai[n] == "arr-hold:" .. fld and hasTask(n .. ":push Orbit"), "WAIT wirkt nicht")
    files["9-3.cmd"] = "RESUME;" .. n
    run(T + 1)
    assert(DCSTC.ai[n] == "arr:" .. fld and hasTask(n .. ":pop"), "RESUME wirkt nicht")
    -- LD1: AWACS assignment -> AttackGroup; second assignment replaces the first (pop, push); DISENGAGE takes it away; target gone -> no pop
    local other = ai[1] == n and ai[2] or ai[1]
    if other then
      local before = #tasks
      files["9-4.cmd"] = "ENGAGE;" .. n .. ";" .. other; run(T + 1)
      assert(tasks[before + 1] == n .. ":push AttackGroup" and #tasks == before + 1, "LD1 ENGAGE")
      files["9-4.cmd"] = "ENGAGE;" .. n .. ";" .. other; run(T + 1)
      assert(tasks[before + 2] == n .. ":pop" and tasks[before + 3] == n .. ":push AttackGroup", "LD1 ENGAGE ersetzt")
      files["9-4.cmd"] = "DISENGAGE;" .. n; run(T + 1)
      assert(tasks[before + 4] == n .. ":pop" and #tasks == before + 4, "LD1 DISENGAGE")
      files["9-4.cmd"] = "DISENGAGE;" .. n; run(T + 1)
      assert(#tasks == before + 4, "LD1 DISENGAGE ohne Zuweisung: kein pop")
    end
    -- LD7: fighter from the mission editor checks out -> flag arr, landing at the airfield; second RTB changes nothing
    coalition.addGroup(2, 0, { name = "Ford " .. n, units = { { name = "Ford11", x = 0, y = 0, alt = 7000 } }, route = { points = {} } })
    files["9-5.cmd"] = "RTB;Ford " .. n .. ";" .. fld; run(T + 1)
    local rt = groups["Ford " .. n].task
    assert(DCSTC.ai["Ford " .. n] == "arr:" .. fld and rt and rt.id == "Mission" and rt.params.route.points[1].type == "Land", "LD7 RTB -> Anflug")
    groups["Ford " .. n].task = nil; files["9-5.cmd"] = "RTB;Ford " .. n .. ";" .. fld; run(T + 1)
    assert(groups["Ford " .. n].task == nil, "LD7 RTB nur einmal")
    groups["Ford " .. n] = nil
    -- LD9: AWACS evades -> circle at the new point (time-limited, laid over the mission task)
    local nt = #tasks
    files["9-6.cmd"] = "ORBIT;" .. n .. ";-185200;0"; run(T + 1)
    assert(tasks[nt + 1] == n .. ":push ControlledTask", "LD9 ORBIT")
    local pts = groups[n].d.route.points   -- no own approach waypoints: DCS flies to the landing point itself
    assert(#pts == 2 and pts[2].type == "Land" and pts[2].speed > 100, "Anflug-Route")
    files["9-2.cmd"] = "WAIT;" .. n .. ";600;6000"; run(T + 1)   -- N40: airfield captured -> DIVERT, flag "arr:<new airfield>" (anew in the sequence, also from the holding)
    files["9-3.cmd"] = "DIVERT;" .. n; run(T + 1)
    local dt = groups[n].task and groups[n].task.params.route.points
    assert(tostring(DCSTC.ai[n]):match("^arr:%a") and dt and dt[2].type == "Land", "DIVERT setzt das Flag nicht: " .. tostring(DCSTC.ai[n]))
  end
end

-- P2 lands, parks and gets trucks
local p2 = plane("P2", 0, 100, "Wingman")
for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_LAND, initiator = p2 }) end
run(T + 14); assert(has("C;P2;back"), "Welcome back fehlt")
run(T + 25); assert(has("C;P2;fuel"), "Lkw fehlen")
p1.v = vec(5, 0)
run(T + 50)
do   -- Forum (A-10C): trucks stay when the aircraft rolls; at the end of their turn they leave sideways, never across the aircraft
  local half = p2:getDesc().box.max.z
  local function trucks() local l = {} for n, g in pairs(groups) do if n:find("ATC GC", 1, true) and g.d.units[1].type == "M978 HEMTT Tanker" then l[#l + 1] = g end end return l end
  local p1v = p1.v; p1.v = vec(0, 0)   -- a moving P1 nearby delays the trucks (taxiingNear)
  local p3 = plane("P3", 0, 150, "Wing3")
  for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_LAND, initiator = p3 }) end
  run(T + 40); local tr3 = trucks(); local before = #tr3
  assert(before >= 2, "Lkw fuer P3 fehlen: " .. before)
  p3.v = vec(2, 0); run(T + 4); p3.v = vec(0, 0); p1.v = p1v
  for _, g in ipairs(tr3) do if g.d.route and g.d.route.points[2].y > 120 then assert(g.task == nil, "Lkw fahren beim Rollen los") end end
  for _ = 1, 20 do   -- until P2's turn is over (doneAt = TURN after arrival)
    run(T + 20)
    local l = trucks()
    if #l == 1 and l[1].task then break end
  end
  local checked = 0  for _, g in ipairs(trucks()) do
    local pts = g.task and g.task.params.route.points
    if pts and g.d.route.points[2].y < 120 then   -- P2's trucks (z near 100)
      checked = checked + 1
      for _, q in ipairs(pts) do assert(math.abs(q.y - 100) >= half + 3, "Lkw quert das Flugzeug: lat=" .. (q.y - 100)) end
      local a, e = pts[1], pts[#pts]
      assert(math.abs(math.sqrt((e.x - a.x) ^ 2 + (e.y - a.y) ^ 2) - 40) < 0.5 and math.abs(e.x - a.x) < 0.01, "Lkw fahren nicht 40 m seitlich weg")
    end
  end
  assert(checked == 1, "P2-Lkw ohne Abfahrt-Route: " .. checked)
end
run(T + 300); assert(not has("C;P2;done"), "Lkw melden \"done\", getankt wird nichts (A37)")
-- DCS radio menu: tanker position in the DCS list (by distance), airfield only at night
coalition.service = { ATC = 0, AWACS = 1, TANKER = 2 }
coalition.side = { NEUTRAL = 0, RED = 1, BLUE = 2 }
coalition.getServiceProviders = function(_, s)
  local l = {}
  if s == 2 then for _, g in ipairs(find("ATC Texaco")) do l[#l + 1] = g:getUnit() end end
  if s == 0 then for _, b in ipairs(bases) do l[#l + 1] = b end end
  return l
end
Unit = { getByName = function(n) return n == "P1" and p1 or nil end }
coord = { LOtoLL = function() return 42.18, 42.48 end }   -- Kutaisi; Caucasus UTC+4, 21 June: sunset ~20:45
local function ev() return table.concat(events, " ") end
timer.getAbsTime = function() return 19 * 3600 end
files["9-5.cmd"] = "MENU;P1;tanker;" .. find("ATC Texaco")[1]:getName()   -- tanker audible from the first menu press (a muted DCS tanker ignores the menu)
files["9-6.cmd"] = "MENU;P1;atc;26"
files["9-7.cmd"] = "MENU;P1;atc;77"
run(T + 1)
assert(not has("M;P1;tanker;1;1"), "MENU tanker: M sofort trotz stummem Tanker (DCS ignoriert den ersten Intent)")
assert(gSilent[find("ATC Texaco")[1]:getName()] == false, "Tanker nach MENU nicht hoerbar")
run(T + 5)
assert(has("M;P1;tanker;1;1"), "MENU tanker fehlt")
do local tk, t0 = find("ATC Texaco")[1]:getName(), T - 6   -- tanker menu: audible, stays so through the 60 s ticks of the 900 s window, muted again afterwards
  assert(gSilent[tk] == false, "Tanker nach MENU nicht hoerbar")
  files["9-5b.cmd"] = "MENU;P1;tanker;" .. tk   -- already audible: M at once
  run(T + 1); assert(select(2, ev():gsub("M;P1;tanker;1;1", "")) == 2, "zweites MENU tanker bei hoerbarem Tanker nicht sofort: " .. ev())
  run(t0 + 300); assert(gSilent[tk] == false, "Tanker im 900-s-Fenster wieder stumm")
  run(t0 + 1000); assert(gSilent[tk] == true, "Tanker nach dem Fenster nicht wieder stumm")
  files["9-5c.cmd"] = "LOUD;" .. tk   -- issue #45: another player / dedicated server presses the DCS menu himself, the app only un-mutes the tanker
  run(T + 1); assert(gSilent[tk] == false and not ev():find("M;P1;tanker;1;1;", 1, true), "LOUD: Tanker nicht hoerbar")
  run(T + 300); assert(gSilent[tk] == false, "LOUD: Tanker im 900-s-Fenster wieder stumm")
  run(T + 1000); assert(gSilent[tk] == true, "LOUD: Tanker nach dem Fenster nicht wieder stumm") end
assert(gSilent["Hornet CV"] == true and gSilent.P1 == nil, "R308: KI-Flug der Mission nicht stumm bzw. Spielergruppe stumm")
assert(gNoWp["Hornet CV"] == true and gNoWp.P1 == nil, "R312: Wegpunktmeldung des KI-Flugs nicht verboten")
assert(ev():find("M;P1;atc;0;Tag (Sonne 1", 1, true) and has("M;P1;atc;0;Platz 77 nicht in der Mission"), "Befeuerung am Tag / Platz unbekannt: " .. ev())
timer.getAbsTime = function() return 20.5 * 3600 end   -- Twilight: sun ~2°, old calculation (fixed 43°, noon 12:30) gave -4°
files["9-8.cmd"] = "MENU;P1;atc;26"
run(T + 1)
assert(ev():find("M;P1;atc;1;", 1, true), "MENU atc in der Dämmerung fehlt: " .. ev())
assert(abSilent.Kutaisi == false, "ohne s: Platz nicht kurz hörbar")
assert(("\n" .. stateFile()):find("\nY;73800;%-?%d+%.%d;%d+;0\n"), "Y-Zeile ohne Sonnenhöhe/Jahr/Nacht: " .. stateFile())   -- Y;clock;sun elevation (case selection of the carrier);year of the mission date (A6, 0 = unknown);night (sun up 30 min ago: 0)
assert(("\n" .. stateFile()):find("\nS;%d+%.%d\n"), "S-Zeile (Missionslaufzeit, R120) fehlt: " .. stateFile())
files["9-9.cmd"] = "MENU;P1;atc;26"
run(T + 1)
assert(ev():find("M;P1;atc;0;DCS-Theatre-Control-Dialog offen", 1, true), "zweites Inbound trotz offenem DCS-Dialog: " .. ev())
p1.air = true; for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_ENGINE_SHUTDOWN, initiator = p1 }) end; p1.air = false   -- Engine off on approach
files["9-9b.cmd"] = "MENU;P1;atc;26"
run(T + 1)
assert(select(2, ev():gsub("M;P1;atc;0;DCS%-Theatre%-Control%-Dialog offen", "")) == 2, "Triebwerk aus in der Luft schließt den DCS-Dialog: " .. ev())
for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_TAKEOFF, initiator = p1 }) end
do local n0 = #events   -- #88 (rmac7664): player without keys on the app PC (dedicated server): the hook sends the call (.nat), no M (the app presses nothing)
  files["9-9c.cmd"] = "MENU;P1;atc;26;sn"
  run(T + 1)
  assert(nats[1] == "P1|26|wMsgLeaderInbound" and #nats == 1 and #events == n0, "MENU nativ: " .. table.concat(nats, ",") .. " / " .. ev())
  for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_TAKEOFF, initiator = p1 }) end end
timer.getAbsTime = function() return 12 * 3600 end
abSilent.Kutaisi = true
files["9-10.cmd"] = "MENU;P1;dep;26;ws"   -- Noon, but poor visibility (app: Tower.Ifr)
run(T + 1)
assert(ev():find("M;P1;dep;1;", 1, true), "Abflug bei schlechter Sicht fehlt: " .. ev())
assert(abSilent.Kutaisi == true, "s (RunwayLights silent): Platz wurde hörbar geschaltet")
world.BirthPlace = { wsBirthPlace_Park = 5, wsBirthPlace_Heliport_Cold = 10, wsBirthPlace_Park_Hot = 13 }
local hot = { getName = function() return "P1" end, getPlayerName = function() return "Player1" end, inAir = function() return false end, getPoint = function() return vec(1e6, 1e6) end }
for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_ENGINE_SHUTDOWN, initiator = p1 }) end
for _, h in ipairs(handlers) do h:onEvent({ id = world.event.S_EVENT_BIRTH, initiator = hot, subPlace = 13 }) end
files["9-11.cmd"] = "MENU;P1;dep;26;w"
run(T + 1)
assert(select(2, ev():gsub("M;P1;dep;0;DCS%-Theatre%-Control%-Dialog offen", "")) == 1, "Heißstart: DCS-Dialog offen fehlt: " .. ev())
files["9-12.cmd"] = "MENU;P1;tanker;" .. find("ATC Texaco")[1]:getName()
run(T + 1)
assert(ev():find("M;P1;tanker;0;DCS-Theatre-Control-Dialog offen", 1, true) and select(2, ev():gsub("M;P1;tanker;1;1", "")) == 2, "Heißstart: Tanker trotz offenem DCS-Dialog: " .. ev())
menu("Bodenpersonal an/aus"); run(T + 310); assert(#find("ATC GC") == 0, "Bodenpersonal aus wirkt nicht")
do local kinds = 0 for _, m in ipairs(MENU) do if type(m.arg) == "table" and m.arg.text and m.arg.text:find("^mayday mayday mayday, .+, request immediate landing$") then kinds = kinds + 1 end end
  assert(kinds > 0 and kinds % 5 == 0, "F10 MAYDAY mit Art (A30): " .. kinds) end
do local n = {} for _, m in ipairs(MENU) do if type(m.arg) == "table" and m.arg.text then n[m.arg.text] = (n[m.arg.text] or 0) + 1 end end   -- R297: like the radio wheel
  local pf = false for t in pairs(n) do if t:find("^pan pan.*fuel") then pf = true end end
  assert(n["mayday mayday mayday fuel, emergency fuel, request immediate landing"] and not pf and n["pan pan, pan pan, pan pan, bird strike, request priority landing"]
    and n["minimum fuel"] and n["Approach: hung ordnance"] and n["Ground: hot brakes"] and n["Tower: flameout, high key"], "F10 Notfall wie Funkrad (R297) fehlt") end
do local tr = false for _, m in ipairs(MENU) do if m.name == "Request zone transit" and m.arg.text == "Approach: request zone transit" then tr = true end end
  assert(tr, "F10 Allgemein: Request zone transit (N3) fehlt") end
do local g, tx = {}, {}   -- R390: F10 like the radio wheel – groups, wheel name for "Base, touch and go", answer entries, at most 9 per level
  for _, x in ipairs(GROUPS) do g[x.name] = true; assert(x.n <= 9, "F10 Ebene mit mehr als 9 Einträgen: " .. x.name .. " " .. x.n) end
  for _, m in ipairs(MENU) do if type(m.arg) == "table" and m.arg.text then tx[m.arg.text] = m.name end end
  assert(g["Closed / SFO"] and g["AWACS / Tanker / Center"] and g["AWACS"] and g["Center"] and g["Tanker"] and g["Verkehr"] and g["Gefecht"] and g["Mehr"] and g["Range"] and g["Carrier"],
    "F10 Untergruppen (R390)")
  assert(g["Tasking"] and tx["OCS: task complete"], "F10 Tasking (#66, Auftragszone fuer beide Seiten) fehlt")
  assert(tx["Tower: base, gear down, touch and go"] == "Base, touch and go" and not tx["Tower: final, gear down, touch and go"]
    and tx["Approach: traffic in sight"] and tx["Approach: report airspeed"] and tx["Tanker: visual"] and tx["Tanker: refuel complete"]
    and tx["Range: in hot"] == "In hot" and tx["Carrier: ball"] and tx["AWACS: checking in"] and tx["AWACS: bingo, RTB"] and tx["Tower: request S F O"] and tx["Approach: cancel approach"], "F10 Antwort-Einträge (R390)") end
assert(has("SESSION;Caucasus;;1"), "SESSION-Ereignis (Karte, Easy Communication an) fehlt")   -- bug reports: map, mission name, Easy Communication
do   -- Log mark: F10 "Debriefing / Log" with Debriefing and "mark log" (like the radio wheel)
  local log, tx = false, {}
  for _, x in ipairs(GROUPS) do if x.name == "Debriefing / Log" then log = x.n end end
  for _, m in ipairs(MENU) do if type(m.arg) == "table" and m.arg.text then tx[m.arg.text] = m.name end end
  assert(log == 2 and tx["debrief"] == "Debriefing" and tx["mark log"], "F10 Debriefing / Log: " .. tostring(log))
end
do   -- Easy Communication off in the mission's forced options -> 0, mission name from env.mission.sortie
  local fo, so = env.mission.forcedOptions, env.mission.sortie
  env.mission.forcedOptions, env.mission.sortie = { easyCommunication = false }, "Op Test"
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU, GROUPS = nil, nil, { crew = true }, {}, {}
  dofile(arg[1])
  run(T + 3)
  assert(has("SESSION;Caucasus;Op Test;0"), "SESSION-Ereignis ohne Easy Communication fehlt")
  env.mission.forcedOptions, env.mission.sortie = fo, so
end
do local fh = realOpen(tmp .. "\\DcsTheatreControl-Terrain-Caucasus-map.txt.tmp", "r"); assert(fh and fh:read("*l"):find("^Map;"), "Kartenraster (V15) fehlt"); fh:close() end
for _, id in ipairs({ "23", "26" }) do local fh = realOpen(tmp .. "\\DcsTheatreControl-Terrain-Caucasus-" .. id .. ".txt.tmp", "r"); assert(fh, "Platzraster " .. id .. " fehlt"); local s = fh:read("*a") fh:close()
  assert(select(2, s:gsub("\n", "")) == 62 and select(2, s:match("\n([^\n]*)"):gsub(",", "")) == 60, "Platzraster " .. id .. " nicht 61x61") end   -- one after another (queue)
-- AI radio: AI Viper (flight frequency 141) fires AIM-120 at Bandit1 -> X;shot, Pitbull under 10 NM, Trashed without a hit; kill, ejection
local vip = plane("Viper", 60000, 0); vip.air = true; vip.group = "Viper"
vip.ammo = { { count = 4, desc = { category = 1, missileCategory = 1, guidance = 3 } }, { count = 2, desc = { category = 1, missileCategory = 1, guidance = 2 } }, { count = 500, desc = { category = 0 } } }
run(T + 1); assert(stateFile():find("T;Viper;Viper;FA%-18C_hornet;[^\n]*;141%.000;4/0/2/500/0;a;4899;CAP\n"), "T-Zeile ohne Flight-Frequenz/Munition/Innentank (LK15)/Auftrag (R376): " .. stateFile())
local wpn = { id_ = 77, p = vec(90000, 0), alive = true }
function wpn:getDesc() return { category = 1, missileCategory = 1, guidance = 3 } end
function wpn:getTypeName() return "AIM_120C" end
function wpn:getTarget() return low end
function wpn:isExist() return self.alive end
function wpn:getPoint() return self.p end
local function fire(e) for _, h in ipairs(handlers) do h:onEvent(e) end end
fire({ id = world.event.S_EVENT_SHOT, initiator = vip, weapon = wpn })
assert(has("X;shot;Viper;Viper;2;AIM_120C;missile;aam;radar_active;Bandit1;;60000;0"), "X;shot fehlt: " .. table.concat(events, " "))
run(T + 4); assert(not table.concat(events, " "):find("pitbull"), "Pitbull zu früh")
wpn.p = vec(60000, 0); run(T + 1); assert(has("X;pitbull;Viper;Bandit1"), "Pitbull mit Ziel (R379) fehlt")
wpn.alive = false; run(T + 3); assert(has("X;trashed;Viper;Bandit1"), "Trashed fehlt")
-- R382: gun burst, 40 hits in 2 s without damage change -> at most 3 X;hit
for _ = 1, 40 do T = T + 0.05; fire({ id = world.event.S_EVENT_HIT, initiator = vip, target = low, weapon = wpn }) end
local nHit = 0; for _, x in ipairs(events) do if x:find("^X;hit;Viper;") then nHit = nHit + 1 end end
assert(nHit >= 1 and nHit <= 3, "Treffer-Drossel (R382): " .. nHit .. " X;hit in 2 s")
T = T + 2   -- #97: online the weapon object of a hit can be gone already: X;hit goes out all the same, with the name DCS gives
fire({ id = world.event.S_EVENT_HIT, initiator = vip, target = low, weapon = { getTypeName = function() error("Weapon doesn't exist") end }, weapon_name = "M61A1" })
assert(has("X;hit;Viper;Viper;Bandit1;;M61A1;1.00"), "X;hit ohne lesbares Waffenobjekt fehlt: " .. table.concat(events, " "))
fire({ id = world.event.S_EVENT_KILL, initiator = vip, target = low }); assert(has("X;kill;Viper;Viper;Bandit1;;FA-18C_hornet;1;1"), "X;kill fehlt")
-- F7 (review no. 10): app not running (no fresh alive heartbeat) -> no event file per event (SESSION/CFG still go out); the main timer survives a failing lfs.dir
do
  local attr, n0 = lfs.attributes, #events
  lfs.attributes = function() return nil end
  DCSTC._heart.t = -1e9   -- the alive check is cached for 1 s
  fire({ id = 31, initiator = { getPoint = function() return { x = 1, y = 0, z = 2 } end } })   -- chute down: one plain event line
  assert(#events == n0, "F7: Ereignis ohne laufende App geschrieben: " .. tostring(events[#events]))
  lfs.attributes = attr; DCSTC._heart.t = -1e9
end
landX = 30000   -- R361: Viper (x 60000) over land, P1 (x 0) over water
fire({ id = world.event.S_EVENT_EJECTION, initiator = vip }); assert(has("X;eject;Viper;Viper;60000;0;0"), "X;eject fehlt")
fire({ id = world.event.S_EVENT_PILOT_DEAD, initiator = low }); fire({ id = world.event.S_EVENT_PILOT_DEAD, initiator = vip })
assert(has("X;pilotdead;Viper") and not has("X;pilotdead;Bandit1"), "X;pilotdead nur nach Ausstieg (R361) fehlt")
p1.group = "P1grp"; p1.air = true
fire({ id = world.event.S_EVENT_EJECTION, initiator = p1 }); assert(has("X;eject;P1;P1grp;0;0;1"), "X;eject für Spieler (N45) über Wasser (R361) fehlt: " .. table.concat(events, " "))
-- FI6: chute down (S_EVENT_LANDING_AFTER_EJECTION, initiator = the pilot) -> X;chute; SIGNAL from the app -> orange smoke / red flare at the survivor
fire({ id = 31, initiator = { getPoint = function() return { x = 61200, y = 0, z = 450 } end } }); assert(has("X;chute;61200;450"), "X;chute fehlt: " .. table.concat(events, " "))
local SIG = {}
trigger.action.smoke = function(p, c) SIG[#SIG + 1] = string.format("smoke %.0f %.0f %d", p.x, p.z, c) end
trigger.action.signalFlare = function(p, c) SIG[#SIG + 1] = string.format("flare %.0f %.0f %d", p.x, p.z, c) end
files["9-90.cmd"] = "SIGNAL;61200;450;smoke"; run(T + 1)
files["9-91.cmd"] = "SIGNAL;-300;-20;flare"; run(T + 1)
assert(table.concat(SIG, ",") == "smoke 61200 450 3,flare -300 -20 1", "SIGNAL Rauch/Leuchtkugel: " .. table.concat(SIG, ","))
-- Warbirds part 3: FLARE from the app -> after the delay n Very flares 7 m apart along the runway (1.5 s stagger), orange smoke with the first one; green / red / yellow
for k in pairs(SIG) do SIG[k] = nil end
trigger.flareColor = { Green = 0, Red = 1, White = 2, Yellow = 3 }
files["9-92.cmd"] = "FLARE;red;1000;2000;4.0;3;0.000;1.000;orange"; run(T + 1)
assert(#SIG == 0, "FLARE: nothing before the delay: " .. table.concat(SIG, ","))
run(T + 5); run(T + 1.5); run(T + 1.5)
assert(table.concat(SIG, ",") == "flare 1000 2000 1,smoke 1000 2000 3,flare 1000 2007 1,flare 1000 2014 1", "FLARE rot + oranger Rauch: " .. table.concat(SIG, ","))
for k in pairs(SIG) do SIG[k] = nil end
files["9-93.cmd"] = "FLARE;green;1000;2000;4.0;2;0.000;1.000"; files["9-94.cmd"] = "FLARE;yellow;-50;60;4.0;1;1.000;0.000"; run(T + 1); run(T + 5); run(T + 1.5)
table.sort(SIG)   -- both flares are due at the same time: their order is the timer queue's (unstable sort), not part of the test
assert(table.concat(SIG, ",") == "flare -50 60 3,flare 1000 2000 0,flare 1000 2007 0", "FLARE gruen/gelb: " .. table.concat(SIG, ","))
-- F10 map: DRAW from the app -> circle, text and line marks (departure leg dashed); the next DRAW removes the previous drawing
local MARKS, GONE = {}, {}
trigger.action.circleToAll = function(_, id, p, r, _, _, lt) MARKS[#MARKS + 1] = string.format("C%d %.0f %.0f %.0f %d", id, p.x, p.z, r, lt) end
trigger.action.textToAll = function(_, id, p, _, _, _, _, text) MARKS[#MARKS + 1] = string.format("T%d %.0f %.0f %s", id, p.x, p.z, text) end
trigger.action.lineToAll = function(_, id, a, b, _, lt) MARKS[#MARKS + 1] = string.format("L%d %.0f %.0f %.0f %.0f %d", id, a.x, a.z, b.x, b.z, lt) end
trigger.action.removeMark = function(id) GONE[#GONE + 1] = id end
files["9-92.cmd"] = "DRAW;C;1;-284000;683000;9260|T;1;-274740;683000;Kutaisi CTR 2700 ft|L;3;100;200;300;400"; run(T + 1)
assert(table.concat(MARKS, ",") == "C7730001 -284000 683000 9260 1,T7730002 -274740 683000 Kutaisi CTR 2700 ft,L7730003 100 200 300 400 2", "DRAW: " .. table.concat(MARKS, ","))
files["9-93.cmd"] = "DRAW;C;1;0;0;300"; run(T + 1)
assert(table.concat(GONE, ",") == "7730001,7730002,7730003" and #MARKS == 4, "DRAW ersetzt die alte Zeichnung nicht: " .. table.concat(GONE, ","))
landX = nil
-- KF6/LK14: red SAM radar tracks the AI Viper -> X;spike (once, with type and location), ends -> X;naked; radar on the player -> nothing
local sr = unit("SR1", 70000, 1000, nil, 1)
function sr:getTypeName() return "Kub 1S91 str" end
sr.lock = vip
function sr:getRadar() return self.lock ~= nil, self.lock end
local sr2 = unit("SR2", 0, 1000, nil, 1)
function sr2:getRadar() return true, p1 end
REDGROUND[#REDGROUND + 1] = { getUnits = function() return { sr, sr2 } end, getUnit = function() return sr end }
run(T + 3)
assert(has("X;spike;Viper;Kub 1S91 str;sam;70000;1000") and not ev():find("X;spike;P1", 1, true), "X;spike (KF6) fehlt: " .. ev())
local spikes0 = select(2, ev():gsub("X;spike;", ""))
run(T + 3); assert(select(2, ev():gsub("X;spike;", "")) == spikes0 and not ev():find("X;naked", 1, true), "X;spike wiederholt oder naked zu früh: " .. ev())
sr.lock = nil; run(T + 3); assert(has("X;naked;Viper"), "X;naked fehlt: " .. ev())
wpn.getTarget = function() return nil end   -- Player bomb without AI target: no AI radio
fire({ id = world.event.S_EVENT_SHOT, initiator = p1, weapon = wpn }); assert(not table.concat(events, " "):find("X;shot;P1"), "Spieler ohne KI-Ziel gemeldet")
-- R6: player shuts down the engine -> C;P1;stopped (parked), AI not
fire({ id = world.event.S_EVENT_ENGINE_SHUTDOWN, initiator = p1 }); fire({ id = world.event.S_EVENT_ENGINE_SHUTDOWN, initiator = vip })
assert(has("C;P1;stopped") and not has("C;Viper;stopped"), "C;stopped: " .. table.concat(events, " "))
-- .out display (A134): "gid|sek|text" with display duration from the app, old "gid|text" still readable (at least 20 s), text with "|" and digits stays whole
OUT = {}
files["9-30.out"] = "7|6|Viper (141.0): Fox three"
files["9-31.out"] = "0|Tower (265.0): alter Text"
files["9-32.out"] = "0|9|ATC: 5|3 Flugzeuge"
files["9-34-0-c1.out"] = "0|8|Guard (243.0): Mayday, mayday, mayday"   -- R356: to all of the red coalition only
run(T + 1)
assert(#OUT == 4, "nicht alle .out gelesen: " .. #OUT)
assert(OUT[4][1] == "c1" and OUT[4][2] == "Guard (243.0): Mayday, mayday, mayday" and OUT[4][3] == 8, ".out Koalition: " .. tostring(OUT[4][1]))
assert(OUT[1][1] == 7 and OUT[1][2] == "Viper (141.0): Fox three" and OUT[1][3] == 6, ".out neu: " .. tostring(OUT[1][2]) .. " / " .. tostring(OUT[1][3]))
assert(OUT[2][1] == 0 and OUT[2][2] == "Tower (265.0): alter Text" and OUT[2][3] == 20, ".out alt: " .. tostring(OUT[2][2]) .. " / " .. tostring(OUT[2][3]))
assert(OUT[3][1] == 0 and OUT[3][2] == "ATC: 5|3 Flugzeuge" and OUT[3][3] == 9, ".out neu mit |: " .. tostring(OUT[3][2]))
-- VR radio wheel: wheel text to the player's unit (clearView), closing clears immediately, unknown unit nothing
OUT = {}
files["9-33.cmd"] = "WHEEL;P1;DCS Theatre Control – Tower\n> 1 Ready for departure; 2 Initial\n   0 Vorschlag: Tower: ready"
files["9-34.cmd"] = "WHEEL;P1;"
files["9-35.cmd"] = "WHEEL;P9;x"
run(T + 1)
assert(#OUT == 2 and OUT[1][1] == "u1" and OUT[1][2] == "DCS Theatre Control – Tower\n> 1 Ready for departure; 2 Initial\n   0 Vorschlag: Tower: ready" and OUT[1][3] >= 60 and OUT[1][4] == true,
       "Radtext: " .. #OUT .. " " .. tostring(OUT[1] and OUT[1][2]))
assert(OUT[2][1] == "u1" and OUT[2][2] == "" and OUT[2][3] == 1 and OUT[2][4] == true, "Rad zu leert nicht: " .. tostring(OUT[2][2]) .. " / " .. tostring(OUT[2][3]))
function p1:getFuel() return 0.4 end   -- only here, the P line above expects the default value 1.00
fire({ id = world.event.S_EVENT_REFUELING, initiator = p1 }); assert(has("F;P1;start;0.400;4899"), "F;start mit Innentank (A124) fehlt: " .. table.concat(events, " "))
fire({ id = world.event.S_EVENT_REFUELING_STOP, initiator = p1 }); assert(has("F;P1;stop;0.400;4899"), "F;stop mit Innentank fehlt")
-- A17: range zone "Range Alpha" -> Z line; player bomb 12 m before the red tank (approach to the north: 6 o'clock) -> R with flight time; gun hit/kill in the zone -> H/K
assert(stateFile():find("Z;20000;0;3000;Range Alpha", 1, true) and stateFile():find("Z;26000;0;1000;Range 62 268.5", 1, true), "Z-Zeilen (Range) fehlen: " .. stateFile())
assert(stateFile():find("Z;32000;0;500;Dogbone Range 268.5", 1, true) and not stateFile():find("Orange", 1, true), "Range als Wort im Zonennamen: " .. stateFile())
local bomb = { p = vec(19988, 0), alive = true }
function bomb:getDesc() return { category = 3 } end
function bomb:getTypeName() return "weapons.bombs.Mk_82" end
function bomb:isExist() return self.alive end
function bomb:getPoint() return self.p end
function bomb:getVelocity() return vec(0, 0) end
fire({ id = world.event.S_EVENT_SHOT, initiator = p1, weapon = bomb })
run(T + 1); bomb.alive = false; run(T + 1)
assert(table.concat(events, " "):find("R;P1;weapons.bombs.Mk_82;12;6;T%-72B;1%.%d;0"), "R-Ereignis (Einschlag) fehlt: " .. table.concat(events, " "))
-- #56: a bomb in the second range: zone index 1, scored against the target of that range (not the first range's tank)
local bomb2 = { p = vec(25988, 0), alive = true }
function bomb2:getDesc() return { category = 3 } end
function bomb2:getTypeName() return "weapons.bombs.Mk_82" end
function bomb2:isExist() return self.alive end
function bomb2:getPoint() return self.p end
function bomb2:getVelocity() return vec(0, 0) end
fire({ id = world.event.S_EVENT_SHOT, initiator = p1, weapon = bomb2 })
run(T + 1); bomb2.alive = false; run(T + 1)
assert(table.concat(events, " "):find("R;P1;weapons.bombs.Mk_82;12;6;BMP%-2;1%.%d;1"), "R-Ereignis in der zweiten Range fehlt: " .. table.concat(events, " "))
-- R369: static objects and ships count as range targets, not only ground groups
for _, c in ipairs({ { 20000, 1980, "Warehouse" }, { 20000, -2020, "Speedboat" } }) do
  local b2 = { p = vec(c[1], c[2]), alive = true }
  function b2:getDesc() return { category = 3 } end
  function b2:getTypeName() return "weapons.bombs.Mk_82" end
  function b2:isExist() return self.alive end
  function b2:getPoint() return self.p end
  function b2:getVelocity() return vec(0, 0) end
  fire({ id = world.event.S_EVENT_SHOT, initiator = p1, weapon = b2 })
  run(T + 1); b2.alive = false; run(T + 1)
  assert(table.concat(events, " "):find("R;P1;weapons.bombs.Mk_82;20;%d+;" .. c[3] .. ";1%.%d;0"), "R-Ereignis auf " .. c[3] .. " fehlt: " .. table.concat(events, " "))
end
local shell = { getDesc = function() return { category = 0 } end, getTypeName = function() return "shell" end }
fire({ id = world.event.S_EVENT_HIT, initiator = p1, target = tank, weapon = shell }); assert(has("H;P1;T-72B;0"), "H-Ereignis (Kanonentreffer) fehlt")
do   -- #97 (LtJaeger): online a gun hit can come without a usable weapon: still a gun hit, but not while a weapon of the player is in the air or has just hit
  local function hits(e)   -- H events of one hit (default: no weapon object at all)
    local n = 0
    for i = 1, 2 do
      for _, x in ipairs(events) do if x:find("^H;P1;T%-72B;0") then n = n + (i == 1 and -1 or 1) end end
      if i == 1 then e = e or { initiator = p1 } e.id, e.target = world.event.S_EVENT_HIT, tank fire(e) end
    end
    return n
  end
  local function drop(desc, v)
    local w = { p = vec(70000, 0), alive = true }
    function w:getDesc() return desc end
    function w:getTypeName() return "weapon" end
    function w:isExist() return self.alive end
    function w:getPoint() return self.p end
    function w:getVelocity() return vec(v, 0) end
    fire({ id = world.event.S_EVENT_SHOT, initiator = p1, weapon = w })
    return w
  end
  land.getIP = function(p) return p end   -- needed for moving weapons (track)
  local r = { hits() }   -- right after the bombs above
  run(T + 15); r[#r + 1] = hits({ initiator = p1, weapon_name = "M61A1" })
  local gone = setmetatable({ id_ = 1 }, { __index = function(_, k) if k ~= "getPlayerName" then return function() error("Weapon doesn't exist") end end end })
  r[#r + 1] = hits({ initiator = p1, weapon = gone })   -- weapon object gone already
  r[#r + 1] = hits({ weapon = p1 })                     -- the shooter's aircraft as the weapon, no initiator
  for _, d in ipairs({ { category = 3 }, { category = 1, missileCategory = 5 } }) do   -- bomb from high altitude, stand-off missile (no R event)
    local w = drop(d, 200)
    run(T + 45); r[#r + 1] = hits()   -- still in the air
    w.alive = false; run(T + 3); r[#r + 1] = hits()   -- just hit
    run(T + 12); r[#r + 1] = hits()
  end
  local flare = drop({ category = 3 }, 5); run(T + 45); r[#r + 1] = hits(); flare.alive = false   -- illumination flare on its parachute: the gun pass below it counts
  assert(table.concat(r) == "01110010011", "Kanonentreffer ohne brauchbare Waffe (nach Bombe, ohne Waffe, Waffe weg, Flugzeug als Waffe, je Bombe/Lenkwaffe: Flug, Einschlag, danach; unter Leuchtbombe): " .. table.concat(r))
  assert(has("H;P1;T-72B;0;?M61A1") and has("H;P1;T-72B;0;?"), "H ohne Waffenobjekt nennt weapon_name nicht (nur fürs Log)")
end
fire({ id = world.event.S_EVENT_KILL, initiator = p1, target = tank }); assert(has("K;P1;T-72B;1;0"), "K-Ereignis (Abschuss) fehlt")
fire({ id = world.event.S_EVENT_KILL, initiator = p1, target = tank2 }); assert(has("K;P1;BMP-2;1;1"), "K-Ereignis in der zweiten Range (#56) fehlt")
-- R369: K carries the coalition of the target (the app drops own-side kills)
fire({ id = world.event.S_EVENT_KILL, initiator = p1, target = static1 }); assert(has("K;P1;Warehouse;1;0"), "K-Ereignis auf Static fehlt")
local own = unit("Own1", 20000, 500, nil, 2); function own:getTypeName() return "Truck" end
fire({ id = world.event.S_EVENT_KILL, initiator = p1, target = own }); assert(has("K;P1;Truck;2;0"), "K-Ereignis auf eigene Seite ohne Koalition")
-- R27: DCS LSO grade on trap -> W;Unit;Wire;grade (player only, only with wire); player under 2 NM at the carrier in the air -> state every 0.25 s instead of 0.5 s
fire({ id = world.event.S_EVENT_LANDING_QUALITY_MARK, initiator = p1, comment = "LSO: GRADE:OK  : WIRE# 3" })
fire({ id = world.event.S_EVENT_LANDING_QUALITY_MARK, initiator = vip, comment = "LSO: GRADE:OK  : WIRE# 2" })
fire({ id = world.event.S_EVENT_LANDING_QUALITY_MARK, initiator = p1, comment = "LSO: GRADE:B" })
assert(has("W;P1;3;LSO: GRADE:OK  : WIRE# 3") and not ev():find("W;Viper", 1, true) and not ev():find("GRADE:B", 1, true), "W-Ereignis (R27): " .. ev())
local writes, ro = 0, io.open
io.open = function(path, mode) if mode == "w" and path:find("DcsTheatreControl%-State%.txt%.tmp$") then writes = writes + 1 end return ro(path, mode) end
local function rate(x, z) p1.p = vec(x, z); run(T + 1); writes = 0; run(T + 2); return writes end
p1.air = true
local near, far = rate(1000, 3000), rate(1000, 2000 + 5 * 1852)
p1.air = false; local deck = rate(1000, 2100)
io.open = ro
assert(near >= 7 and far <= 4 and deck <= 4, "Zustand am Träger (R27): nah " .. near .. ", weit " .. far .. ", Deck " .. deck)
do   -- Strike / Red Crown: F10 group in Carrier; Red Crown entries only with a cruiser / destroyer in the mission
  local blue, ship0 = env.mission.coalition.blue.country[1], env.mission.coalition.blue.country[1].ship
  local function menu(sh)
    blue.ship = sh
    for i = #queue, 1, -1 do queue[i] = nil end
    for i = #handlers, 1, -1 do handlers[i] = nil end
    DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU, GROUPS = nil, nil, { crew = true }, {}, {}
    dofile(arg[1])
    run(T + 3)
    local n = {} for _, m in ipairs(MENU) do n[#n + 1] = type(m.arg) == "table" and m.arg.text or "" end
    for _, x in ipairs(GROUPS) do assert(x.n <= 9, "F10 Ebene mit mehr als 9 Einträgen: " .. x.name .. " " .. x.n) end
    return "|" .. table.concat(n, "|") .. "|"
  end
  local both, cvOnly = menu(ship0), menu({ group = { ship0.group[1] } })
  assert(both:find("|Carrier: Strike, checking in|", 1, true) and both:find("|Carrier: Strike, checking out|", 1, true) and both:find("|Carrier: Red Crown, checking in|", 1, true)
         and both:find("|Carrier: Red Crown, checking out|", 1, true), "F10 Strike / Red Crown mit Kreuzer: " .. both)
  assert(cvOnly:find("|Carrier: Strike, checking in|", 1, true) and not cvOnly:find("Red Crown", 1, true), "F10 Red Crown ohne Kreuzer: " .. cvOnly)
  blue.ship = ship0
end
do   -- R390: trigger zone "Range…" in the mission -> F10 group Range (like the radio wheel), without carrier no group Carrier
  local blue, zones = env.mission.coalition.blue.country[1], env.mission.triggers
  env.mission.triggers, blue.ship = nil, nil
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU, GROUPS = nil, nil, { crew = true }, {}, {}
  dofile(arg[1])
  run(T + 3)
  local g = {}
  for _, x in ipairs(GROUPS) do g[x.name] = true end
  assert(g["Tower"] and not g["Range"] and not g["Carrier"], "F10 ohne Range-Zone und Träger (R390)")
  env.mission.triggers = zones
end
-- Modules (installer/settings): DcsTheatreControlModules.txt "atc" -> F10 without AWACS/Tanker entries and without the ground crew switch, crew off despite the option
do
  local io0 = io.open
  io.open = function(p, m) if p:find("DcsTheatreControlModules%.txt$") then return { read = function() return "core,atc" end, close = function() end } end return io0(p, m) end
  lfs.writedir = function() return tmp .. "\\" end
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true }, {}
  dofile(arg[1])
  run(T + 3)
  io.open, lfs.writedir = io0, nil
  local n = {} for _, m in ipairs(MENU) do n[#n + 1] = m.name end
  local s = "|" .. table.concat(n, "|") .. "|"
  assert(s:find("|Request taxi|", 1, true) and s:find("|Radio check|", 1, true) and s:find("|Spritmangel|", 1, true) and not s:find("AWACS", 1, true)
         and not s:find("Tanker", 1, true) and not s:find("|Picture|", 1, true) and not s:find("|Visual|", 1, true) and not s:find("Bodenpersonal", 1, true) and DCSTC.opt.crew == false, "Module F10: " .. s)
end
-- Center: F10 group "Center" (module center; not on Normandy / The Channel): there by default, gone without the module and on Normandy
do
  local function menu(mods, theatre)
    local io0, th = io.open, env.mission.theatre
    io.open = function(p, m) if p:find("DcsTheatreControlModules%.txt$") then return mods and { read = function() return mods end, close = function() end } or nil end return io0(p, m) end
    env.mission.theatre, lfs.writedir = theatre, function() return tmp .. "\\" end
    for i = #queue, 1, -1 do queue[i] = nil end
    for i = #handlers, 1, -1 do handlers[i] = nil end
    DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true }, {}
    dofile(arg[1])
    run(T + 3)
    io.open, lfs.writedir, env.mission.theatre = io0, nil, th
    local n = {} for _, m in ipairs(MENU) do n[#n + 1] = m.name end
    return "|" .. table.concat(n, "|") .. "|"
  end
  local on, off, nrm = menu(nil, "Caucasus"), menu("core,atc,m3", "Caucasus"), menu(nil, "Normandy")
  assert(on:find("|Request altitude|", 1, true) and on:find("|Leaving frequency|", 1, true) and not off:find("|Leaving frequency|", 1, true) and not nrm:find("|Leaving frequency|", 1, true),
         "Center F10: an=" .. on .. " aus=" .. off .. " Normandy=" .. nrm)
  assert(menu("core,atc,center,m3", "Caucasus"):find("|Leaving frequency|", 1, true), "Center F10: Modul center mit m3")
end
-- Modules csar / checkride: marker m4 lists them; a list without m4 (older version) leaves them on, with m4 and without them their F10 entries are gone
do
  local function menu(mods)
    local io0 = io.open
    io.open = function(p, m) if p:find("DcsTheatreControlModules%.txt$") then return { read = function() return mods end, close = function() end } end return io0(p, m) end
    lfs.writedir = function() return tmp .. "\\" end
    for i = #queue, 1, -1 do queue[i] = nil end
    for i = #handlers, 1, -1 do handlers[i] = nil end
    DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true }, {}
    dofile(arg[1])
    run(T + 3)
    io.open, lfs.writedir = io0, nil
    local n = {} for _, m in ipairs(MENU) do n[#n + 1] = m.name end
    return "|" .. table.concat(n, "|") .. "|"
  end
  local function has(s, x) return s:find(x, 1, true) ~= nil end
  local old, off, on = menu("core,atc,m3"), menu("core,atc,m3,m4"), menu("core,atc,csar,checkride,m3,m4")
  assert(has(old, "CSAR") and has(old, "fflug an/aus"), "Module csar/checkride: Liste ohne m4 = an: " .. old)
  assert(not has(off, "CSAR") and not has(off, "fflug an/aus") and has(off, "Radio check"), "Module csar/checkride aus: " .. off)
  assert(has(on, "CSAR") and has(on, "fflug an/aus"), "Module csar/checkride an: " .. on)
end
-- Warbirds (WWII) part 2: F10 of a warbird pilot (WWII map, warbird type, option "on") has the 1944 labels and no modern-only entries; F-16 on Caucasus and option "off" stay as before
do
  local function menu(theatre, opt, ty, wc)
    local th = env.mission.theatre
    env.mission.theatre, lfs.writedir, WBTYPE = theatre, function() return tmp .. "\\" end, ty
    for i = #queue, 1, -1 do queue[i] = nil end
    for i = #handlers, 1, -1 do handlers[i] = nil end
    DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true, warbirds = opt, warbirdCenter = wc }, {}
    dofile(arg[1])
    run(T + 3)
    env.mission.theatre, lfs.writedir, WBTYPE = th, nil, nil
    local n = {} for _, m in ipairs(MENU) do n[#n + 1] = m.name end
    return "|" .. table.concat(n, "|") .. "|"
  end
  local function has(s, ...) for _, x in ipairs({ ... }) do if not s:find("|" .. x .. "|", 1, true) then return false end end return true end
  local mod, wwii = menu("Caucasus", nil, nil), menu("Normandy", nil, nil)
  assert(has(mod, "Request startup", "Ready for departure", "Request ILS / straight in", "Picture", "Senaki") and not has(mod, "Inbound"), "F10 F-16 Kaukasus unveraendert: " .. mod)
  assert(has(wwii, "Request Engine Start", "Ready for Takeoff", "Inbound", "Request Permission to Land", "Clear of Traffic", "Request Tactical Picture", "Request Bandit Dope", "Altimeter & Weather", "Engine Failure"), "F10 Warbird Normandy 1944-Namen: " .. wwii)
  for _, gone in ipairs({ "Request startup", "Request ILS / straight in", "Senaki", "Progressive taxi", "Request higher", "Picture", "Request rejoin", "Pre-contact", "PAN PAN", "Request direct" }) do
    assert(not has(wwii, gone), "F10 Warbird Normandy ohne " .. gone .. ": " .. wwii)
  end
  assert(has(menu("Caucasus", nil, "P-51D"), "Request Engine Start", "Inbound"), "F10 Warbird-Typ auf dem Kaukasus")
  assert(has(menu("Caucasus", "on", nil), "Request Engine Start") and has(menu("Normandy", "off", nil), "Request startup") and not has(menu("Normandy", "off", nil), "Inbound"), "F10 Option warbirds on/off")
  -- Option warbirdCenter (DcsTheatreControlOptions.lua, like config WarbirdCenter): the Center entries appear on Normandy in 1944 menu and for a warbird type, otherwise they stay away
  assert(not has(wwii, "Leaving frequency") and has(menu("Normandy", nil, nil, true), "Request Engine Start", "Leaving frequency", "Request altitude"), "F10 Option warbirdCenter auf Normandy")
end
do   -- fog off in the ME (fog2.mode 1 / older missions without enable_fog): leftover fog values do not count; TP7: tanker radio as F line with "t"
  local pl, w = env.mission.coalition.blue.country[1].plane.group, env.mission.weather
  pl[#pl + 1] = { name = "Aerial-1", frequency = 225, task = "Refueling", units = { {} } }
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true }, {}
  w.fog2, w.enable_fog, FOG[1], FOG[2] = { mode = 1 }, true, 300, 25
  dofile(arg[1])
  run(T + 12); assert(stateFile():find("G;%d+;%d+;80000;") and stateFile():find("\nF;Aerial%-1;225%.000;t\n"), "Nebel aus (fog2) / Tanker-F-Zeile: " .. stateFile())
  w.fog2, w.enable_fog = nil, false; run(T + 12); assert(stateFile():find("G;%d+;%d+;80000;"), "Nebel aus (enable_fog): " .. stateFile())
  w.enable_fog = true; run(T + 12); assert(stateFile():find("G;%d+;%d+;25;"), "Nebel an (enable_fog, alte Mission): " .. stateFile())
  env.mission.version = 23; run(T + 12); assert(stateFile():find("G;%d+;%d+;80000;"), "Nebel aus (Version 23 ohne fog2, enable_fog Rest): " .. stateFile())
  local _, nLL = stateFile():gsub("\nL;%-?%d+;%-?%d+;42%.180000;42%.480000", "")   -- FI2: 7x7 lat/lon grid for the SRS transmitter positions
  assert(nLL == 49, "FI2 Lat/Lon-Raster: " .. nLL .. " L-Zeilen")
  pl[#pl], w.enable_fog, FOG[1], FOG[2], env.mission.version = nil, nil, 0, 0, nil
end
do   -- player changes aircraft within a group with 2 player slots: the F10 submenu of the unit he left goes away (forum Killg0re NL)
  local pl = env.mission.coalition.blue.country[1].plane.group
  pl[#pl + 1] = { name = "Springfield", units = { { skill = "Client" }, { skill = "Client" } } }
  local uA, uB, PU, getByName0 = unit("Spring-1", 5000, 5000), unit("Spring-2", 5050, 5000), {}, Unit.getByName
  PU["Spring-1"], PU["Spring-2"] = uA, uB
  Unit.getByName = function(n) return PU[n] or getByName0(n) end
  missionCommands.removeItemForGroup = function(_, path) path.removed = true end
  local list = { uA, uB }
  local sg = { getUnits = function() return list end, getName = function() return "Springfield" end, getID = function() return 77 end, getUnit = function() return list[1] end,
    getController = function() return { setOption = function() end } end }
  for _, u in ipairs({ uA, uB }) do u.group = "Springfield"; u.getGroup = function() return sg end end
  planes[#planes + 1] = { g = sg, u = uA }
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU, GROUPS = nil, nil, { crew = true }, {}, {}
  dofile(arg[1])
  local function subs(n) local c, r = 0, 0 for _, x in ipairs(GROUPS) do if x.name == n then c = c + 1; if x.removed then r = r + 1 end end end return c, r end
  function uA:getPlayerName() return self.pn end
  function uB:getPlayerName() return self.pn end
  uA.pn = "PA"
  run(T + 12)
  assert(select(1, subs("Spring-1")) == 1 and subs("Spring-2") == 0, "F10 Spieler in A: nur Untermenue A")
  PU["Spring-1"], list, uB.pn = nil, { uB }, "PB"   -- A gone, player now in B
  run(T + 12)
  local c1, r1 = subs("Spring-1")
  assert(c1 == 1 and r1 == 1 and subs("Spring-2") == 1 and select(2, subs("Spring-2")) == 0, "F10 Wechsel A -> B: Untermenue A bleibt oder B fehlt")
  PU["Spring-1"], list = uA, { uA, uB }   -- back in A, B keeps his player: both stay
  run(T + 12)
  c1, r1 = subs("Spring-1")
  assert(c1 == 2 and r1 == 1 and select(2, subs("Spring-2")) == 0, "F10 zurueck in A: Untermenue A nicht neu gebaut")
  Unit.getByName, missionCommands.removeItemForGroup, planes[#planes], pl[#pl] = getByName0, nil, nil, nil
end
do   -- JTAC/FAC(A) born during the mission (forum Killg0re NL): "JTAC" in the name, copy of a mission leader ("Reaper#001"), unrelated name = nothing
  local pl = env.mission.coalition.blue.country[1].plane.group
  pl[#pl + 1] = { name = "Reaper", task = "AFAC", units = { {} }, route = { points = { { type = "Turning Point", task = { id = "FAC", params = { frequency = 251000000, callname = 2 } } } } } }
  pl[#pl + 1] = { name = "FACA-UAV", units = { {} }, route = { points = { { type = "Turning Point", task = { id = "FAC", params = { frequency = 243000000, callname = 8 } } } } } }
  for i = #queue, 1, -1 do queue[i] = nil end
  for i = #handlers, 1, -1 do handlers[i] = nil end
  DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, MENU = nil, nil, { crew = true }, {}
  dofile(arg[1])
  run(T + 3)
  local born = {}
  for _, n in ipairs({ "Reaper", "Reaper#001", "Spawned JTAC UAV", "Random#001", "FACA-UAV#001" }) do
    local g = coalition.addGroup(2, 0, { name = n, units = { { name = n .. "-1", x = 100, y = 0, alt = 3000 } } })
    born[#born + 1] = g
    if n == "FACA-UAV#001" then g:getUnit().getCallsign = function() return "Colt11" end end   -- own callsign must not beat the template's
    if n ~= "Reaper" then fire({ id = world.event.S_EVENT_BIRTH, initiator = g:getUnit() }) end
  end
  run(T + 12)
  local s = stateFile()
  assert(s:find("\nJ;Reaper#001;faca;Darknight;2;[^\n]*;251%.000;AM;;1\n") and s:find("\nJ;Spawned JTAC UAV;faca;") and not s:find("J;Random#001", 1, true), "JTAC/FAC(A) zur Laufzeit: " .. s)
  assert(s:find("\nJ;FACA%-UAV#001;faca;Finger;2;[^\n]*;243%.000;"), "Kopie mit FACA im Namen erbt Rufzeichen/Frequenz der Vorlage nicht: " .. s)   -- forum Killg0re NL
  -- no template: the unit's own callsign ("Pontiac11" -> "Pontiac"); numeric callsign -> name from the JTAC list as before
  for n, cs in pairs({ ["FACA-Scout"] = "Pontiac11", ["Plain JTAC"] = "101" }) do
    local g = coalition.addGroup(2, 0, { name = n, units = { { name = n .. "-1", x = 100, y = 0, alt = 3000 } } })
    born[#born + 1] = g
    g:getUnit().getCallsign = function() return cs end
    fire({ id = world.event.S_EVENT_BIRTH, initiator = g:getUnit() })
  end
  do   -- ground unit: what DCS gives as its callsign is no name to call it by, name from the JTAC list as before
    local g = coalition.addGroup(2, 0, { name = "Truck JTAC", units = { { name = "Truck JTAC-1", x = 100, y = 0, alt = 0 } } })
    born[#born + 1] = g
    g:getUnit().getCallsign = function() return "Ground11" end
    g:getUnit().getDesc = function() return { box = { max = { x = 8, z = 6 }, min = { x = -9 } }, category = 2 } end
    fire({ id = world.event.S_EVENT_BIRTH, initiator = g:getUnit() })
  end
  run(T + 12)
  s = stateFile()
  assert(s:find("\nJ;Truck JTAC;jtac;%a%a%a%a+;") and not s:find("J;Truck JTAC;jtac;Ground", 1, true), "Boden-JTAC: Name aus der JTAC-Liste, nicht das Rufzeichen der Einheit: " .. s)
  assert(s:find("\nJ;FACA%-Scout;faca;Pontiac;"), "Lotse ohne Vorlage nimmt Rufzeichen des Flugzeugs nicht: " .. s)
  assert(s:find("\nJ;Plain JTAC;faca;%a%a%a%a+;") and not s:find("J;Plain JTAC;faca;101", 1, true), "Zahlen-Rufzeichen: Name aus der JTAC-Liste: " .. s)
  -- target list is sticky: a FAC(A) orbit must not swap the 5 nearest all the time (the app would lose the target of a running 9-line)
  local red0, ents, land0, mgrs0 = REDGROUND, {}, land.isVisible, coord.LLtoMGRS
  land.isVisible, coord.LLtoMGRS = function() return true end, function() return { UTMZone = "38T", MGRSDigraph = "KM", Easting = 1, Northing = 2 } end
  REDGROUND = {}
  for i = 1, 6 do
    local g = coalition.addGroup(1, 2, { name = "RT" .. i, units = { { name = "RT" .. i .. "-1", x = i * 1000, y = 0 } } })
    g.cat = 99; ents[i] = g; REDGROUND[i] = g
  end
  local function listed() local l = {} for n in stateFile():gmatch("\nQ;Reaper;RT(%d);") do l[#l + 1] = n end table.sort(l) return table.concat(l, ",") end
  run(T + 12); assert(listed() == "1,2,3,4,5", "Q-Liste: die 5 naechsten: " .. listed())
  groups["Reaper"]:getUnit().p = vec(6100, 0)   -- RT6 is now nearer than RT1
  run(T + 12); assert(listed() == "1,2,3,4,5", "Q-Liste bleibt bei den bisherigen: " .. listed())
  ents[2]:destroy(); table.remove(REDGROUND, 2)
  run(T + 12); assert(listed() == "1,3,4,5,6", "Q-Liste: freier Platz geht an den neuen: " .. listed())
  for i = 1, 6 do ents[i]:destroy() end
  REDGROUND, land.isVisible, coord.LLtoMGRS = red0, land0, mgrs0
  for _, g in ipairs(born) do g:destroy() end
  pl[#pl], pl[#pl - 1] = nil, nil
end
-- B1: DCSTC.say{} from a mission trigger: exactly one SAY line for good input (one line even with ";" / newline in the text), none for bad input
do
  groups["SayGrp"] = { getID = function() return 77 end }
  local n0 = #events
  DCSTC.say{ text = "Batumi Coast Guard,\ntraffic in the bay; stay clear.", freq = 251.0, from = "Batumi Coast Guard", voice = "bryce", side = 2, group = "SayGrp" }
  assert(#events == n0 + 1 and events[#events] == "SAY;251.000;2;77;radio;bryce;Batumi Coast Guard;Batumi Coast Guard, traffic in the bay  stay clear.", "B1: SAY-Zeile: " .. tostring(events[#events]))
  DCSTC.say{ text = "Ship to shore.", freq = 305.5, fx = "none" }
  assert(#events == n0 + 2 and events[#events] == "SAY;305.500;0;0;none;;Radio;Ship to shore.", "B1: Standardwerte: " .. tostring(events[#events]))
  DCSTC.say{ text = "Inside.", freq = 124, group = 5, fx = "intercom" }
  assert(#events == n0 + 3 and events[#events] == "SAY;124.000;0;5;intercom;;Radio;Inside.", "B1: Gruppe als Zahl: " .. tostring(events[#events]))
  local bad = { "text", {}, { freq = 251 }, { text = "x" }, { text = "  ", freq = 251 }, { text = "x", freq = "251" }, { text = "x", freq = 10 }, { text = "x", freq = 1e6 }, { text = "x", freq = 0 / 0 },
    { text = string.rep("a", 501), freq = 251 }, { text = "x", freq = 251, fx = "bogus" }, { text = "x", freq = 251, side = 3 }, { text = "x", freq = 251, group = "NoSuch" },
    { text = "x", freq = 251, group = -1 }, { text = "x", freq = 251, voice = "a;b" }, { text = "x", freq = 251, voice = "bryce@9" }, { text = "x", freq = 251, from = string.rep("f", 41) }, { text = 5, freq = 251 } }
  for i, b in ipairs(bad) do DCSTC.say(b) assert(#events == n0 + 3, "B1: schlechte Eingabe " .. i .. " ergibt eine Zeile: " .. tostring(events[#events])) end
  groups["SayGrp"] = nil
end
-- B3: DCSTC_CONFIG set while running: one CFG line per change, an equal table sends nothing, bad types / out of range / unknown keys dropped (never an error)
do
  local function cfgs() local l = {} for _, x in ipairs(events) do if x:find("^CFG;") then l[#l + 1] = x end end return l end
  assert(cfgs()[#cfgs()] == "CFG;{}", "B3: Entfernen vor dem Test sendet {}")
  local n0 = #cfgs()
  DCSTC_CONFIG = { CenterSectors = { { Name = "Magic; \"Control\"", Freq = 262.5, Lat = 42.1, Lon = 41.9, RadiusNm = 200, Side = "blue", Gci = true }, { Name = "NoFreq" }, "x", { Name = "Far", Freq = 5 } },
    Frequencies = { Tanker = 256.0 }, Notams = { Senaki = { "ILS 09 unserviceable", 5, "" }, Batumi = "x" } }
  run(T + 6)
  local l = cfgs()
  assert(#l == n0 + 1 and l[#l] == 'CFG;{"Frequencies":{"Tanker":256.000},"CenterSectors":[{"Name":"Magic  \\"Control\\"","Freq":262.500,"Lat":42.100000,"Lon":41.900000,"RadiusNm":200,"Side":"blue","Gci":true}],"Notams":{"Senaki":["ILS 09 unserviceable"]}}', "B3: CFG zur Laufzeit: " .. tostring(l[#l]))
  run(T + 20); assert(#cfgs() == n0 + 1, "B3: gleiche Tabelle sendet nichts")
  DCSTC_CONFIG.Frequencies.Tanker = 257.0; run(T + 6)
  assert(#cfgs() == n0 + 2 and cfgs()[n0 + 2]:find('"Tanker":257.000', 1, true), "B3: Aenderung sendet eine neue Zeile")
  DCSTC_CONFIG = "kaputt"; run(T + 6)
  assert(#cfgs() == n0 + 3 and cfgs()[n0 + 3] == "CFG;{}", "B3: Nicht-Tabelle wirkt wie nicht gesetzt")
  DCSTC_CONFIG = nil; run(T + 6); assert(#cfgs() == n0 + 3, "B3: nichts mehr")
end
-- A1/A2: ground radar stations (E lines): contact only after two sweeps, gone after two missed ones, floor above ground, 2D radar gives no height, own pilot seen
do
  local function ewr(gname, utype, x)
    local u = unit(gname .. " radar", x, 0, nil, 1); u.group = gname
    function u:getTypeName() return utype end
    function u:hasAttribute(a) return a == "EWR" end
    local ctl = { det = {}, own = {}, calls = 0 }
    function ctl:getDetectedTargets() self.calls = self.calls + 1 return self.det end
    function ctl:isTargetDetected(o) return self.own[o] or false end
    REDGROUND[#REDGROUND + 1] = { getUnits = function() return { u } end, getUnit = function() return u end, getName = function() return gname end, getController = function() return ctl end }
    return ctl
  end
  local function jet(name, alt) local u = unit(name, 20000, 0, nil, 2); u.air = true; u.p.y = alt return u end
  local k2d, m3d = ewr("Kingpin", "1L13 EWR", 0), ewr("Moscow 2", "FPS-117", 30000)
  local hi, lo, both = jet("StnHigh", 3000), jet("StnLow", 100), jet("StnBoth", 3000)
  local function sweeps(ctl, n) local i = 0 while ctl.calls < n do run(T + 2.2) i = i + 1 assert(i < 200, "keine Sweeps") end end
  local function line(s, pre) return s:match("\n(" .. pre .. "[^\n]*)") end
  k2d.det = { { object = hi, type = true }, { object = lo, type = true }, { object = both, type = true } }
  sweeps(k2d, 1)
  local s = "\n" .. stateFile()
  assert(s:find("\nE;1;Kingpin;1L13 EWR;0;0;2;0.000;", 1, true) and not s:find("StnHigh", 1, true), "A1: E-Zeile je Station, ein Sweep reicht nicht: " .. s)
  sweeps(k2d, 2)
  local e1 = line("\n" .. stateFile(), "E;1;Kingpin")
  assert(e1:find("StnHigh", 1, true) and e1:find("StnBoth", 1, true), "A1/A2: nach dem zweiten Sweep ist der Kontakt da: " .. e1)
  assert(not e1:find("StnLow", 1, true) and not stateFile():find("StnLow", 1, true), "A2: unter der Mindesthoehe (100 m < 200 m) kein Kontakt: " .. stateFile())
  m3d.det = { { object = both, type = false }, { object = lo, type = true } }
  sweeps(m3d, m3d.calls + 2)
  s = "\n" .. stateFile()
  assert(s:find("\nD;1;StnHigh;1;0\n", 1, true), "A2: nur ein 2D-Radar sieht ihn -> Hoehe unbekannt (Feld 0): " .. s)
  assert(s:find("\nD;1;StnBoth;1;1\n", 1, true), "A2: auch ein 3D-Radar sieht ihn -> Hoehe bekannt (Feld 1): " .. s)
  assert(not s:find("StnLow", 1, true), "A2: 100 m liegt auch unter der Mindesthoehe des 3D-Radars? (150 m)")
  local sw = k2d.calls
  k2d.det = { { object = both, type = true } }   -- StnHigh and StnLow are gone from its list
  sweeps(k2d, sw + 1)
  assert(line("\n" .. stateFile(), "E;1;Kingpin"):find("StnHigh", 1, true), "A2: ein verpasster Sweep: Kontakt bleibt")
  sweeps(k2d, sw + 2)
  e1 = line("\n" .. stateFile(), "E;1;Kingpin")
  assert(not e1:find("StnHigh", 1, true) and e1:find("StnBoth", 1, true), "A2: zwei verpasste Sweeps: Kontakt weg, der gesehene bleibt: " .. e1)
  local pl = jet("StnPilot", 3000)   -- own pilot of the side seen by the station (isTargetDetected), then the station sweeps at its full rate
  coalition.getPlayers = function(side) return side == 1 and { pl } or {} end
  k2d.own[pl] = true
  sw = k2d.calls
  sweeps(k2d, sw + 2)
  assert(line("\n" .. stateFile(), "E;1;Kingpin"):find("StnPilot", 1, true), "A1: eigener Pilot in der Liste der Station: " .. stateFile())
  -- own players: seen by geometry alone (isTargetDetected says no): range, line of sight, radar horizon
  local pA, pB, pC = jet("GeoNear", 3000), jet("GeoBlocked", 3000), jet("GeoFar", 3000)
  pC.p.x = 260000   -- beyond the horizon (about 241 km for a 20 m mast and 3000 m height) although inside the 300 km range
  local vis0 = land.isVisible
  land.isVisible = function(_, p) return p ~= pB.p end
  k2d.own = {}
  coalition.getPlayers = function(side) return side == 1 and { pA, pB, pC } or {} end
  sw = k2d.calls
  sweeps(k2d, sw + 2)
  e1 = line("\n" .. stateFile(), "E;1;Kingpin")
  assert(e1:find("GeoNear", 1, true), "A1: Pilot in Reichweite mit Sicht, isTargetDetected nein -> gesehen: " .. e1)
  assert(not e1:find("GeoBlocked", 1, true), "A1: hinter Gelaende (land.isVisible false) -> nicht gesehen: " .. e1)
  assert(not e1:find("GeoFar", 1, true), "A1: hinter dem Radarhorizont -> nicht gesehen: " .. e1)
  land.isVisible = vis0
  coalition.getPlayers = nil
  for i = #REDGROUND, #REDGROUND - 1, -1 do table.remove(REDGROUND, i) end
  run(T + 3); assert(not stateFile():find("E;1;", 1, true), "A1: ohne EWR keine E-Zeile")
end
-- A5a: missile sites (M lines): ground groups with surface-to-air missiles of 10 km reach or more, the longest one counts; MANPADS no zone; gone when destroyed
do
  local function site(gname, ...)
    local l = {}
    for i, reach in ipairs({ ... }) do
      local u = unit(gname .. " " .. i, 1000 * i, 2000, nil, 1)
      u.ammo = { { desc = { missileCategory = 2, rangeMaxAltMax = reach, rangeMaxAltMin = reach / 2 } }, { desc = { category = 0 } } }
      l[#l + 1] = u
    end
    REDGROUND[#REDGROUND + 1] = { getUnits = function() return l end, getUnit = function() return l[1] end, getName = function() return gname end }
    return l
  end
  local kub = site("Kub; 1", 4000, 25000)
  site("Igla", 5200)
  run(T + 3)
  local s = "\n" .. stateFile()
  assert(s:find("\nM;1;Kub  1;2000;2000;25000\n", 1, true) and not s:find("Igla", 1, true), "A5a: M-Zeile je Stellung ab 10 km: " .. s)
  assert(s:find("\nV;2;hold;1000;2000;9000;Kobuleti\n", 1, true) and s:find("\nV;0;free;0;0;5000;North\n", 1, true) and not s:find("depot", 1, true), "A5b: V-Zeile je Waffenstatus-Zone: " .. s)
  -- A5d: a track on the own side says nothing; the site's radar on a blue unit -> where and what is appended and stays after the lock
  local radar, locked = kub[1], unit("Own target", 0, 0, nil, 1)
  function radar:getTypeName() return "Kub 1S91 str" end
  function radar:getRadar() return locked ~= nil, locked end
  run(T + 3); assert(stateFile():find("M;1;Kub  1;2000;2000;25000\n", 1, true), "A5d: eigene Seite aufgeschaltet, nichts gehört: " .. stateFile())
  locked = unit("Blue target", 0, 0, nil, 2); run(T + 3); locked = nil; run(T + 3)
  assert(stateFile():find("M;1;Kub  1;2000;2000;25000;1000;2000;Kub 1S91 str\n", 1, true), "A5d: gehörte Stellung: " .. stateFile())
  for i = #REDGROUND, #REDGROUND - 1, -1 do table.remove(REDGROUND, i) end
  run(T + 3); assert(not stateFile():find("M;1;", 1, true), "A5a: Stellung weg, keine M-Zeile")
end
-- Rename compat: a mission with only the old names (DCSATC, DCSATC_OPTIONS, DCSATC_CONFIG) behaves like the new ones;
-- a DCSATC that is not ours (old mission script loaded first) is warned about exactly once
do
  local info, realInfo = {}, env.info
  env.info = function(s) info[#info + 1] = s end
  local function reload()
    for i = #queue, 1, -1 do queue[i] = nil end
    for i = #handlers, 1, -1 do handlers[i] = nil end
    DCSTC, DCSTC_SPAWNTEST, DCSTC_OPTIONS, DCSTC_CONFIG, MENU, GROUPS = nil, nil, nil, nil, {}, {}
    dofile(arg[1]); run(T + 8)
  end
  local function stale(l) local c = 0 for _, x in ipairs(l) do if tostring(x):find("DcsAtcHook.lua", 1, true) then c = c + 1 end end return c end
  local function cfgOut() local c for _, x in ipairs(events) do if x:find("^CFG;") then c = x end end return c end
  DCSATC, DCSATC_OPTIONS, DCSATC_CONFIG = { old = true }, { warbirds = "off" }, { Frequencies = { AWACS = 255.5 } }
  local nOut = #OUT
  reload()
  assert(DCSTC and rawequal(DCSATC, DCSTC), "Alias: DCSATC ist nicht DCSTC")
  assert(DCSTC.opt.warbirds == "off", "Alias: DCSATC_OPTIONS wird nicht gelesen")
  assert(cfgOut() == 'CFG;{"Frequencies":{"AWACS":255.500}}', "Alias: DCSATC_CONFIG wird nicht gelesen: " .. tostring(cfgOut()))
  local n0 = #events
  DCSATC.say{ text = "Old name.", freq = 305.5, fx = "none" }
  assert(#events == n0 + 1 and events[#events] == "SAY;305.500;0;0;none;;Radio;Old name.", "Alias: DCSATC.say erreicht den Mod nicht: " .. tostring(events[#events]))
  local shown = {} for i = nOut + 1, #OUT do shown[#shown + 1] = OUT[i][2] end
  assert(stale(info) == 1 and stale(shown) == 1, "Altes Skript: Warnung genau einmal (Log " .. stale(info) .. ", Bildschirm " .. stale(shown) .. ")")
  reload()   -- DCSATC is now our own alias: no second warning
  assert(stale(info) == 1, "Eigener Alias warnt nicht")
  DCSATC, DCSATC_OPTIONS, DCSATC_CONFIG, DCSTC_CONFIG = nil, nil, nil, nil
  env.info = realInfo
end
-- F7 (review no. 10): the main timer survives a failing lfs.dir (TEMP folder gone); at the end, its extra timer runs would shift the queue order above
do
  local dir0 = lfs.dir
  lfs.dir = function() error("TEMP-Ordner weg") end
  local ok, err = pcall(run, T + 0.5)
  lfs.dir = dir0
  assert(ok, "F7: Hauptzeitgeber wirft bei Fehler in lfs.dir: " .. tostring(err))
  files["0000000001-0.out"] = "0|5|F7"; run(T + 0.5)
  assert(not files["0000000001-0.out"], "F7: Hauptzeitgeber nach Fehler in lfs.dir tot")
end
-- #66: task zones -> O lines (type, side, name, properties, units of each side in the zone, activation flag), FLAG only for a doneflag of a task zone
do
  local FLAGS, cas1, cas2, dep = {}, unit("Cas1", -40000, 500, nil, 1), unit("Cas2", -40000, -500, nil, 1), unit("CasDepot", -41000, 0, nil, 1)
  REDGROUND[#REDGROUND + 1] = { getUnits = function() return { cas1, cas2 } end, getUnit = function() return cas1 end, getName = function() return "CasGroup" end }
  REDSTATIC[#REDSTATIC + 1] = dep
  run(T + 3)
  local s = "\n" .. stateFile()
  assert(s:find("\nO;0;CAS;-40000;0;2000;Alpha;1;3;0;77;Support troops  near Gori;Destroy the armour;Return safely\n", 1, true), "#66: O-Zeile CAS: " .. s)
  assert(s:find("\nO;1;SEAD;-50000;0;3000;;1;0;0;;\n", 1, true) and not s:find("BOMBING", 1, true) and not s:find("Taskforce", 1, true), "#66: O-Zeile SEAD (Flag ohne trigger.misc = aktiv), keine Fremdzonen: " .. s)
  trigger.misc = { getUserFlag = function(f) return FLAGS[f] or 0 end }
  trigger.action.setUserFlag = function(f, v) FLAGS[f] = v end
  function cas2:isExist() return false end
  run(T + 3)
  s = "\n" .. stateFile()
  assert(s:find("\nO;0;CAS;-40000;0;2000;Alpha;1;2;0;77;", 1, true) and s:find("\nO;1;SEAD;-50000;0;3000;;0;0;0;;\n", 1, true), "#66: Flag 12 aus -> SEAD inaktiv, toter Panzer zählt nicht: " .. s)
  FLAGS["12"] = 1
  files["9-66.cmd"] = "FLAG;12;1"; run(T + 1)
  files["9-67.cmd"] = "FLAG;77;1"; run(T + 3)
  s = "\n" .. stateFile()
  assert(s:find("\nO;1;SEAD;-50000;0;3000;;1;0;0;;\n", 1, true) and FLAGS["77"] == 1 and FLAGS["12"] == 1, "#66: Flag 12 an -> SEAD aktiv; FLAG setzt nur das doneflag einer Zone: " .. s)
  FLAGS["12"] = 0
  files["9-68.cmd"] = "FLAG;12;1"; run(T + 1)
  assert(FLAGS["12"] == 0, "#66: FLAG auf ein Flag, das kein doneflag ist, wird ignoriert")
  trigger.misc = nil
end
-- Carrier night (CV NATOPS): Y line night flag 1 only from 1/2 h after sunset to 1/2 h before sunrise (sun about 2° at 20:30 here)
do
  local abs0 = timer.getAbsTime
  local function y() return ("\n" .. stateFile()):match("\nY;[^\n]*") end
  timer.getAbsTime = function() return 20.75 * 3600 end run(T + 1)   -- 20:45: the sun was still up 30 min ago
  local dusk = y()
  timer.getAbsTime = function() return 22 * 3600 end run(T + 1)
  local night = y()
  timer.getAbsTime = abs0
  assert(dusk:find(";0$") and night:find(";1$"), "Träger Nacht: Y-Zeile " .. tostring(dusk) .. " / " .. tostring(night))
end
-- Carrier recovery windows from the mission (DCSTC_CONFIG CarrierOps / window minutes): passed on, bad values dropped
do
  local function last() local c for _, x in ipairs(events) do if x:find("^CFG;") then c = x end end return c end
  DCSTC_CONFIG = { CarrierOps = "Cyclic", CarrierCycle = 90, CarrierWindowStart = 15, CarrierWindowLength = "x" }
  run(T + 6)
  local ok = last()
  DCSTC_CONFIG = { CarrierOps = "case x", CarrierCycle = -5 }
  run(T + 6)
  local bad = last()
  DCSTC_CONFIG = nil; run(T + 6)
  assert(ok == 'CFG;{"CarrierOps":"cyclic","CarrierWindowStart":15,"CarrierCycle":90}' and bad == "CFG;{}", "Träger Fenster aus der Mission: " .. tostring(ok) .. " / " .. tostring(bad))
end
-- #79: DCSTC_CONFIG.FlightPlans goes to the app as JSON (strings, numbers, lists, nested tables; keys sorted), the app checks the content
do
  local function cfgs() local l = {} for _, x in ipairs(events) do if x:find("^CFG;") then l[#l + 1] = x end end return l end
  local n0 = #cfgs()
  DCSTC_CONFIG = { FlightPlans = { callsigns = { ["SPEAR-6"] = "NORTH RANGES" },
    flightplans = { ["NORTH RANGES"] = { rules = "IFR", from = "KLSV", route = "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX", level = 190, handover_freq = 385.4, tankers = { "AR641A" } } } } }
  run(T + 6)
  local l = cfgs()
  assert(#l == n0 + 1 and l[#l] == 'CFG;{"FlightPlans":{"callsigns":{"SPEAR-6":"NORTH RANGES"},"flightplans":{"NORTH RANGES":{"from":"KLSV","handover_freq":385.4,"level":190,"route":"FLEX.FYTTR..BTY..*RANGE*..BTY.APEX","rules":"IFR","tankers":["AR641A"]}}}}',
    "#79: FlightPlans im CFG: " .. tostring(l[#l]))
  DCSTC_CONFIG = { FlightPlans = "x" }; run(T + 6)
  assert(cfgs()[#cfgs()] == "CFG;{}", "#79: FlightPlans ohne Tabelle faellt weg: " .. tostring(cfgs()[#cfgs()]))
  DCSTC_CONFIG = nil; run(T + 6)
end
-- #92 (OwlRetnek): threat range: SAMs shut down until a player checks in (THREAT 1 from the app: up, on hold), fire while he is in hot (2); their missile is destroyed 200 m before him
-- (T event), an evaded one is reported (TD event); off = hold, check-out = shut down again
do
  assert(stateFile():find("Z;60000;0;2000;Threat Range 270.5", 1, true), "#92: Z-Zeile der Threat Range fehlt")
  local function site(roe, alarm, what) assert(THREATROE.SAM == roe and THREATROE.alarm == alarm, "#92: " .. what .. ": ROE " .. tostring(THREATROE.SAM) .. ", Alarm " .. tostring(THREATROE.alarm)) end
  site(4, 1, "SAM zu Beginn nicht aus")
  files["9-920.cmd"] = "THREAT;3;1;P1"; run(T + 1)
  site(4, 2, "nach dem Einchecken soll die SAM an sein und halten")
  files["9-922.cmd"] = "THREAT;3;2;P1"; run(T + 1)
  site(2, 2, "in hot: SAM feuert nicht")
  local ammo = sam.ammo; sam.ammo = {}; run(T + 11)
  site(2, 2, "SAM beim Nachladen nicht mehr als SAM erkannt"); sam.ammo = ammo
  local pp = p1:getPoint()
  local m = { p = vec(pp.x + 5000, pp.z), alive = true }
  function m:getDesc() return { category = 1 } end
  function m:getTypeName() return "weapons.missiles.SA3M9M" end
  function m:isExist() return self.alive end
  function m:getPoint() return self.p end
  function m:destroy() self.alive = false end
  fire({ id = world.event.S_EVENT_SHOT, initiator = sam, weapon = m })
  run(T + 1)
  assert(m.alive and not table.concat(events, " "):find("T;P1"), "#92: Rakete weit weg schon zerstört")
  m.p = vec(pp.x + 150, pp.z); run(T + 1)
  assert(not m.alive and has("T;P1;weapons.missiles.SA3M9M;3"), "#92: Rakete vor dem eingecheckten Spieler nicht zerstört: " .. table.concat(events, " "))
  -- #92 (OwlRetnek 2026-12-13): the player's own missile (Shrike, Maverick) launched in the zone is no SAM shot: not destroyed, no simulated kill
  local own = unit("Retnek", 60000, 0, "Retnek", 2); own.air = true
  local sh = { p = vec(pp.x + 150, pp.z), alive = true }
  function sh:getDesc() return { category = 1, missileCategory = 4 } end
  function sh:getTypeName() return "weapons.missiles.AGM_45A" end
  function sh:isExist() return self.alive end
  function sh:getPoint() return self.p end
  function sh:getVelocity() return vec(600, 0) end
  function sh:destroy() self.alive = false end
  fire({ id = world.event.S_EVENT_SHOT, initiator = own, weapon = sh })
  run(T + 1)
  assert(sh.alive and not table.concat(events, " "):find("AGM_45A", 1, true), "#92: eigene Rakete des Spielers in der Threat Range zerstört: " .. table.concat(events, " "))
  -- 2026-12-23: two missiles guided on him go down far away = one TD event with both; a missile fired before he checked out is still destroyed before him
  local function sa(x) return setmetatable({ p = vec(x, pp.z), alive = true, getTarget = function() return p1 end }, { __index = m }) end
  local function ev(x) return table.concat(events, " "):find(x, 1, true) ~= nil end
  local n1, n2 = sa(pp.x + 9000), sa(pp.x + 9500)
  events = {}
  fire({ id = world.event.S_EVENT_SHOT, initiator = sam, weapon = n1 }); fire({ id = world.event.S_EVENT_SHOT, initiator = sam, weapon = n2 }); run(T + 1)
  n1.alive = false; run(T + 1)
  assert(not ev("TD;"), "#92: Ausweichmeldung, solange noch eine Rakete fliegt: " .. table.concat(events, " "))
  n2.alive = false; run(T + 1)
  assert(has("TD;P1;weapons.missiles.SA3M9M;3;2") and not ev("T;P1"), "#92: ausgewichene Raketen nicht gemeldet: " .. table.concat(events, " "))
  files["9-923.cmd"] = "THREAT;3;1;P1"; run(T + 1)
  site(4, 2, "nach off soll die SAM an bleiben und halten")
  local late = sa(pp.x + 9000); fire({ id = world.event.S_EVENT_SHOT, initiator = sam, weapon = late }); run(T + 1)
  files["9-921.cmd"] = "THREAT;3;0;P1"; run(T + 1)
  site(4, 1, "nach dem Auschecken soll die SAM aus sein")
  events = {}; late.p = vec(pp.x + 150, pp.z); run(T + 1)
  assert(not late.alive and ev("T;P1;") and not ev("TD;"), "#92: Rakete von vor dem Auschecken nicht zerstört: " .. table.concat(events, " "))
end
-- #66 (Skydogs PM 20.12.): DCSTC.setTaskPosition moves a task area at runtime (O line), unknown task/side = false
do
  local ok1, ok2, ok3 = DCSTC.setTaskPosition("cas", "alpha", nil, -30000, 5000), DCSTC.setTaskPosition("CAS", "Bravo", nil, 0, 0), DCSTC.setTaskPosition("SEAD", "", 2, 0, 0)
  local ok4 = DCSTC.setTaskPosition("SEAD", "", 1, -51000, 1000, 4000)
  run(T + 3)
  local s = "\n" .. stateFile()
  assert(ok1 and not ok2 and not ok3 and ok4 and s:find("\nO;0;CAS;-30000;5000;2000;Alpha;", 1, true) and s:find("\nO;1;SEAD;-51000;1000;4000;", 1, true), "#66: setTaskPosition: " .. tostring(ok1) .. tostring(ok2) .. tostring(ok3) .. tostring(ok4) .. s)
  print("OK   #66 setTaskPosition")
end
-- Hook: file paths with a real backslash (Lua 5.1: '\D' becomes 'D' -> %TMP%DcsTheatreControl-..., autostart/session/DCS folder never arrived)
local opened = {}
io.open = function(p) opened[#opened + 1] = p end
lfs.writedir, lfs.currentdir, package.loaded.lfs = function() return "W\\" end, function() return "C:\\DCS" end, lfs
local hookCb
DCS = { setUserCallbacks = function(c) hookCb = c end, isMultiplayer = function() return false end, isServer = function() return true end }
net = { log = function() end, get_my_player_id = function() return 1 end, get_player_info = function() return "Me" end }
dofile((arg[1]:gsub("DcsTheatreControl[\\/]DcsTheatreControlMission%.lua$", "Hooks\\DcsTheatreControlHook.lua")))
hookCb.onSimulationStart()
assert(table.concat(opened, "|") == tmp .. "\\DcsTheatreControl-DcsDir.txt|" .. tmp .. "\\DcsTheatreControl-WriteDir.txt|W\\Scripts\\DcsTheatreControl\\DcsTheatreControlOff.txt|" .. tmp .. "\\DcsTheatreControl-Session.txt|W\\Scripts\\DcsTheatreControl\\DcsTheatreControlPath.txt", "Hook-Pfade: " .. table.concat(opened, " "))
opened = {}
io.open = function(p) opened[#opened + 1] = p if p:find("DcsTheatreControlOff") then return { close = function() end } end end
hookCb.onSimulationStart()
assert(table.concat(opened, "|") == "W\\Scripts\\DcsTheatreControl\\DcsTheatreControlOff.txt", "Hook aus (DcsTheatreControlOff.txt): " .. table.concat(opened, " "))
print("missiontest OK: " .. table.concat(events, " ") .. " | KI: " .. table.concat(ai, ", "))
