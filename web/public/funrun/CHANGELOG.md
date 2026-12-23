# Changelog

## 0.7.0 (alpha 7)

**Boat Speed world modifier**
- A new Trophy Run setting on the World Modifiers screen: Normal, 1.25x, 1.5x or 2x. It's the boats' real top speed, sailing and paddling. The presets all use Normal.
- The pause menu and the run list show it when it isn't Normal.

**Other changes**
- Portal markers now work exactly like Dude, Where's My Portal: real portal pins, as if you'd placed them by hand, saved with your map. Pinned when built, renamed with the portal, removed when it's torn down. Pinning both ends when you step through is now off by default, as in DWMP; turn on `PortalPinOnTeleport` in the config to have it.
- The Fun Games tab no longer looks selected while you're on Start Game: it now sits behind the gold line like the other tabs.
- The run summary is just the board now. The Timeline screen is gone, since the map replay shows the run better, and J on the summary no longer switches screens.
- The summary no longer tells you which key opens the map.
- Fixed the pause menu's world modifiers line, which showed each setting twice ("Normal: Normal") instead of naming the modifier ("Combat: Hard").

## 0.6.0 (alpha 6)

- A new icon: a runner with a spear over "FUN RUN".

**Pause menu**
- Under the menu's buttons: the run's mode and preset, its settings (trophy drops, time limit, Cheat Death, map markers), the world modifiers, and FunRun's version. Runs started before 0.6.0 don't have their world modifiers recorded, so that line is left out for them.
- **Forfeit**, under Continue: give up the rest of your time and end the run now with the score you have, as time's up would. It isn't a loss; the summary says DONE. On an Unlimited run it calls the run done and stops the clock. It asks first, and turns on god and ghost mode so you're safe wherever the run ended (until you log out).

## 0.5.1 (alpha 5)

**Map Markers**
- Portals now behave like oathorse's Dude, Where's My Portal (in Audible and Fast): a portal is pinned as soon as you build it, wherever you are; its pin takes the portal's name the moment you set it; tearing the portal down removes its pin; and stepping through updates the pins at both ends. Portals no longer wait to be within range.

## 0.5.0 (alpha 5)

**Scoring**
- Deaths and logouts now cost what the world's Death Penalty sets: Hardcore −99 / −99, Hard −30 / −10, Normal −20 / −10, Easy −10 / −5, Very easy −5 / 0, Casual 0 / 0 (death / logout). The Death Penalty's help on the World Modifiers screen shows the points for the chosen setting.
- The points are settings under `[Death Penalty Scoring]` in `BepInEx/config/funrun.valheim.cfg`. A run keeps the points it started with, and runs from before 0.5.0 keep −10 / −5.
- With the presets: Hunt 4h, Hunt 5h and Casual Hunt (normal Death Penalty) cost −20 per death and −10 per logout; Rush 4h and Casual Rush now play on an easy Death Penalty (was very easy), so they cost −10 per death and −5 per logout.

**Map Markers**
- Shorter reach: Audible places now mark themselves within 80 m (was 100 m) and Fast places within 100 m (was 250 m).
- The radii are settings: `AudibleRadius` and `FastRadius` under `[Map Markers]` in `BepInEx/config/funrun.valheim.cfg` (10 to 1000 m, read when the game starts).
- **Audible** also marks Greydwarf nests, geysers, drake nests, tar pits, giant skulls and old troll remains.
- **Fast** also marks frost caves, stone towers, Dvergr towers and excavation sites.
- A "Map markers" switch sits beside "Visible to other players" on the large map (in runs that use Audible or Fast). Untick it to hide the markers; the choice is kept (`ShowOnMap` in the config).

## 0.4.1 (alpha 4)

- Special thanks to Goathorse (oathorse), the greatest of all time and the original author of TrophyHuntMod, which inspired FunRun. Now in the README, the mod's description and on valheim.help.

## 0.4.0 (alpha 4)

**Map Markers**
- A new world modifier for Trophy Runs, Map Markers: which places mark themselves on your map once you're near, with the icons from valheim.help's world maps.
  - **Normal:** as the game does it, traders only.
  - **Audible:** places you'd hear, within 100 m: wild beehives, shipwrecks, and portals (labelled with the portal's name, which follows renames).
  - **Fast:** everything Audible shows, plus within 250 m: burial chambers, troll caves, bear caves, sunken crypts, Fuling villages, infested mines, the Charred Fortress, Mörkhalla and the Hole.
- Markers stay on the map for the rest of the run, across logouts. The run presets all play with Normal; a Custom run's name adds "Audible" or "Fast", and the Fun Games preview shows it.

## 0.3.0 (alpha 3)

Also includes the run summary from 0.2.0, which wasn't released on its own (see 0.2.0 below).

**Map replay**
- Once a run is over, the map (M) replays it: your path in gold up to the playback time, with each trophy, death and logout where it happened (a gold check marks the trophy that finished a biome set), and you with your score at that moment. Portals and teleports are dashed white lines, respawns dashed red.
- A playback bar at the bottom of the map: Play/Pause, the speed (15x to 480x), Follow (keeps the replay in view; dragging the map stops it), and a track you can click or drag, with a dot for every event (click near one to jump to it).
- The arrow keys, which the game leaves free: Left and Right step a minute (hold to keep stepping), Up and Down change the speed. The replay takes no other keys, so you can still move with the map open.
- Runs now record your path: a point every 2 seconds you're on the move, plus every trophy, death and jump. It's kept in a small file per run beside runs.json (about 60 KB for 4 hours) and deleted with the run. Runs started before 0.3.0 have no path for the time before it.
- The run summary's keys add "M map replay". Opening the map closes the summary.
- After the run, the trophy pins on the map give way to the replay's markers.

**Test commands**
- `funrun_info` also shows how many path points the run has recorded.

## 0.2.0 (alpha 2)

**Run summary**
- When a run ends, the summary opens by itself on the board, with the title, final score and the run's facts. The game doesn't pause; your score is already final.
- The board now shows times: when each biome set was finished and when each boss fell.
- A new Timeline screen (J on the summary): one lane per biome across the run, with every trophy where you picked it up. Each visit to a biome is a bar, so going back to finish a set shows. Gold lines mark finished sets; deaths and logouts have their own lane.
- H or Esc closes the summary, and the keys are always shown at the bottom. Once it's closed, "H Summary" under the FINAL pill opens it again.
- Replaces the 20-second time's up panel.
- Runs now record when each trophy was picked up, each biome you cross into, and when each death and logout happened. Trophies from runs started on 0.1.0 have no time and don't appear on the Timeline.

**Changes**
- A new logout icon: a centred ring with the arrow pointing up and left, toward Esc.
- The board stays clear of the viewer chat area on the left and the face cam on the right.

## 0.1.0 (alpha 1)

The first test build.

**Fun Games tab**
- A new tab beside Start Game and Join Game, with tabs for Boss, Trophy, Food and Comfort Runs. Only Trophy Runs are playable; the others say "Coming soon".
- New Run, Continue Run and Delete Run. New runs need a new character and get an automatic world name.
- A side panel previews the selected run: score, time, deaths, logouts and trophies by biome.
- Delete Run removes the run's world and character, after a warning.
- A "NOW WITH MORE FUN" splash on the main menu logo.

**Trophy Runs**
- Run presets on the World Modifiers screen: Hunt 4h, Hunt 5h, Rush 4h, Casual Hunt, Casual Rush and Custom.
- Trophy drop rates: Vanilla, Fair, Fixed and 100%.
- Time limits of 2, 3, 4 or 5 hours, or Unlimited. The timer starts when you leave spawn.
- Cheat Death: log out while dead to come back where you fell.
- Trophy pins: each trophy is pinned to the map where you picked it up.
- HUD: live score with trophy popups, a biome row (J switches Compact and Standard), the full board on H, a timer, and death and logout counts.
- End of run: the score turns final when time runs out, or on Unlimited runs when you have every trophy, with a summary of the run.
- Test commands (funrun_*) behind devcommands.

**Known limits**
- Join Event isn't available yet.
- Built for solo play; multiplayer is untested.
