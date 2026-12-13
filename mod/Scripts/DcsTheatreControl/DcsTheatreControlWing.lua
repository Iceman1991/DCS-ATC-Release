-- DCS Theatre Control (mod): AI wingmen by voice. A line in <DCS>\Scripts\autoexec.lua (DcsTheatreControl-Patch.ps1) loads this file into the main Lua state of the
-- simulation, where the DCS radio menu (RadioCommandDialogsPanel) lives; hooks run in the GUI state and never reach it.
-- The app writes "par;wMsgLeader..." to %TMP%\DcsTheatreControl-Wing.txt (par as in the DCS radio menu: 1-3 wingman 2-4, 5 flight). Performs the menu item
-- that sends this message to that recipient, with the menu's own parameters: independent of the module's numbering and of the DCS language, no keys.
-- Reply as event file %TMP%\DcsTheatreControl-Menu\*.evt "WING;result;par;msg".
-- "MENU;state" (read only) replies "<open|closed> <main|dialog> <stage>": menu shown, DCS shows its own dialog instead of the main menu, stage of its tanker dialog ('-' none).
local tmp = (os.getenv('TMP') or os.getenv('TEMP') or '') .. (function()   -- instance = "server2" in DcsTheatreControlOptions.lua: own exchange folder (see the hook)
  local lfs = rawget(_G, 'lfs')
  if not lfs then return '' end
  local n = (function() local ok, o = pcall(function() return loadfile(lfs.writedir() .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlOptions.lua')() end) return ok and type(o) == 'table' and type(o.instance) == 'string' and (o.instance:gsub('[^A-Za-z0-9_%-]', '')) or '' end)()
  return n ~= '' and '\\DcsTheatreControl-' .. n or ''
end)()
local wingFile, inDir, n = tmp .. '\\DcsTheatreControl-Wing.txt', tmp .. '\\DcsTheatreControl-Menu', 0   -- '\\' required: Lua 5.1 turns '\D' into just 'D'

local function wing(par, name)
  local P, id = package.loaded['RadioCommandDialogsPanel'] or rawget(_G, 'RadioCommandDialogsPanel'), rawget(_G, 'Message') and Message[name]
  local root = P and P.getDataParameter and P.getDataParameter('rootItem')
  if not root then return 'no radio menu' end
  if not id then return 'unknown message ' .. name end
  local function only()   -- the addressed wingman is the only one: "Flight" reaches just him (F-16C/FA-18C list "Wingman n" only if unit n+1 exists, so never in a two-ship)
    local u = P.getDataParameter('pUnit')
    local g = u and u:getGroup()
    if not g or par > 3 then return false end
    for i = 2, 4 do if (g:getUnit(i) ~= nil) ~= (i == par + 1) then return false end end
    return true
  end
  local function sub(it) return it.submenu or it.getSubmenu and it:getSubmenu() end
  local path = {}
  local function find(m, d)
    for _, it in pairs(m and m.items or {}) do
      path[d] = it
      local c = it.command
      if c and (c.command == id or c.sendMessage and c.sendMessage.command == id) or d < 5 and sub(it) and find(sub(it), d + 1) then return true end
    end
    path[d] = nil
  end
  for _, it in pairs(sub(root).items or {}) do
    if it.parameter == par and (not it.condition or it.condition:check()) then
      path = { it }
      if find(sub(it), 2) then
        local p = {}
        for _, x in ipairs(path) do   -- as CommandMenu.performCommands: each command gets the parameters collected before it (recipient first tunes the radio)
          if x.command then x.command:perform(p) p = {} end
          if x.parameter then p[#p + 1] = x.parameter elseif x.parameters then for _, v in ipairs(x.parameters) do p[#p + 1] = v end end
        end
        return 'ok'
      end
    end
  end
  if only() then return wing(5, name) end
  return 'not in the radio menu (recipient ' .. par .. ')'
end

local function wingPoll()
  local h = io.open(wingFile, 'r')
  if not h then return end
  local text = h:read('*a') or ''
  h:close()
  os.remove(wingFile)
  local ok, r
  if text:match('^MENU') then   -- "MENU;state": "<open|closed> <main|dialog> <stage>", read only (the app closes a leftover open menu before its key presses)
    local P = package.loaded['RadioCommandDialogsPanel'] or rawget(_G, 'RadioCommandDialogsPanel')
    ok, r = pcall(function()
      if not (P and P.isVisible) then return 'no radio menu' end
      local s = P.isVisible() and 'open' or 'closed'
      -- Forum (jojojung): DCS opens its own "Tanker" dialog after "Intent to refuel", where the same keys mean other things; stage = its fsm state, '-' = no such dialog.
      -- Found by its stage 'Cleared contact' (stage names are not localised, the dialog name is). Internals missing (other DCS version): old one-word reply.
      local ok2, more = pcall(function()
        assert(P.commonCommandMenuIt)
        local stage = '-'
        for _, byName in pairs(P.commandDialogIts) do
          for _, it in pairs(byName) do
            local d = it.element_
            if d.dialogFsmData.transitions['Cleared contact'] then stage = tostring(d.dialogFsm.state) end
          end
        end
        return (P.curDialogIt ~= P.commonCommandMenuIt and 'dialog' or 'main') .. ' ' .. stage
      end)
      return ok2 and s .. ' ' .. more or s
    end)
  else
    local par, name = text:match('^(%d+);([%w_]+)')
    ok, r = pcall(wing, tonumber(par), name or '')
  end
  r = ok and r or 'error ' .. tostring(r)
  lfs.mkdir(inDir)
  n = n + 1
  local f = string.format('%s\\%010d-g%04d', inDir, os.time(), n)
  h = io.open(f .. '.tmp', 'w')
  if h then h:write('WING;' .. tostring(r):gsub('[;\r\n]', ' ') .. ';' .. text:gsub('[\r\n]', '')) h:close() os.rename(f .. '.tmp', f .. '.evt') end
end

-- every 0.3 s; armed at load and again at every mission start (afterStart from autoexec.lua), the previous timer removed
local ref
local function arm()
  pcall(timer.removeFunction, ref)
  -- Issue #55: MP client = io sandboxed in this state, every failed io.open is an ERROR line in dcs.log. Probe once with this very file; no polling then, nor with DCS Theatre Control switched off.
  local w = lfs.writedir()
  local probe = io.open(w .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlWing.lua', 'r')
  if not probe then return end
  probe:close()
  local off = io.open(w .. 'Scripts\\DcsTheatreControl\\DcsTheatreControlOff.txt', 'r')
  if off then off:close() return end
  ref = timer.scheduleFunction(function() pcall(wingPoll) return timer.getTime() + 0.3 end, nil, timer.getTime() + 1)
end
local after = afterStart
function afterStart(...)
  if after then after(...) end
  pcall(arm)
end
pcall(arm)
