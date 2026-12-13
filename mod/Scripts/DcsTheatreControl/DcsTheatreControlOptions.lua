-- DCS Theatre Control default settings for all missions. Changeable in game: F10 -> DCS Theatre Control -> Settings.
-- To set a single mission differently: trigger "Mission Start" -> DO SCRIPT, e.g.  DCSTC_OPTIONS = { crew = true }
-- DCS Theatre Control does not spawn aircraft (no AI traffic, tanker, AWACS): it only does the radio for what the mission has.
return {
  crew    = false, -- Ground crew, fuel/ammo trucks, fire truck
  -- instance = "server2", -- only with several DCS server instances running at once: a different name per instance, each gets its own DCS Theatre Control
}
