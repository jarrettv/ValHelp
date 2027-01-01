# Changelog

## 0.12.1 (beta 2)

- When a run is over, every boss altar shows on the map. The ones you found are crossed off, so you can see what you missed.
- Boss cinematics no longer play when you sleep during a run.

## 0.12.0 (beta 1)

- New world modifier, **More Fun**: a few surprises to find. It's on in Quick 3h and in the Quick and Relaxed Boss Runs, and up to you in Custom.
- Events are final as soon as everyone in them has ended their run, and the standings say so right away.
- The pause menu shows the FunRun icon.
- FunRun is now in beta.

## 0.11.1 (alpha 12)

- **End Run** (was Forfeit) in the pause menu now ends Boss Runs and Boss Run events too. The bosses you've killed so far are your result.
- God and ghost mode turn on however a run ends: time's up, the last boss or trophy, or an Immortal death once you respawn.

## 0.11.0 (alpha 11)

- **Boss Run events have no time limit.** They end when everyone is done, or after 2 days. In a tournament your result counts as soon as you're done.
- **Event Check:** every event needs the latest FunRun, and tournaments allow no other mods except Tuba Walk, Yakkity Fast, Wearable Trophies and Disable Build Menu Drag. The game shows what to fix.
- The weekly events are now called Rush Tournament and Quicky Practice.
- Rush 4h and Casual Rush have no raids.
- J cycles the Trophy Run row like in Boss Runs: Compact, Full or Hidden, at the bottom left or right.
- Finishing a biome shows a simple popup, like picking up a trophy. All popups stay 6 seconds.
- The Trophy Run timer is bold.
- Fixed: the event list was drawn over the leaderboard after switching tabs. Found by nikontheline, thank you!
- Fixed: Tab switched pages behind an open window.

## 0.10.0 (alpha 10)

- Fun Games is now **All Runs**: Trophy and Boss Runs in one list, newest first, each with its icon, date and how it went. The side panel has Continue Run and two tabs: Progress (a Boss Run now lists every boss and when it fell) and Rules (everything the run was set to). The Food, Comfort and Join Event placeholders are gone.
- The main menu has a card with the run you last played, if it isn't finished: Continue drops you straight into it. New Run and All Runs are there too.
- **Events:** play the same run as everyone else, on the same seed and the same clock. There's a practice every Wednesday and a tournament every Saturday, shown on the main menu in your own time. Press I'm In to join.
- Sign in with a code: the game opens valheim.help, you approve it there, and you pick the name other players see.
- Load In opens 10 minutes before the start. You can look around the start line until the countdown reaches GO.
- During an event your place sits on your picture, the players around you are listed on the right with their new trophies, and holding H shows everyone. J there switches to your own board.
- Logged out or crashed? Rejoin is on the main menu. The clock keeps running, and a logout costs what it always does.
- Events can be watched live on valheim.help: everyone's path on the world's map as they play, with trophies, deaths and scores, and the whole event again afterwards. Your position is sent only during events, never in your own runs.
- Host your own: New Run, Scheduled Event. Public events are listed for everyone, private ones have a six-character code for Join by Code. With a preset, two players signed up 48 hours ahead make it a tournament. Custom rules are always practice.
- Leaderboard, in All Runs: everyone's best tournament result for each preset.
- Fixed: a run could vanish from All Runs if the game was killed before the new world's first save.
- Change, on the card, opens the character screen to pick or make the viking your new runs are copied from.
- New Run is one wide screen: Trophy Run or Boss Run, the presets, every rule on the left and Start Run on the right.
- New Run makes your viking for you, with the name and looks of your last one. If the selected viking has never played, it uses that one.
- Fixed: Continue Run could load the run's world with whichever character was selected, instead of the run's own.
- FunRun speaks German and Brazilian Portuguese: it follows the language you picked in Valheim's settings, and shows English in every other language. These are first translations, so corrections from native speakers are very welcome.
- Translators can fix or add a language without building the mod: put a `German.json` (the game's name for the language) in `BepInEx/config/FunRun`. See the README.
- The pause menu names the world modifiers as the World Modifiers screen does: "Resource Rate" and "Raid Rate" instead of "Resources" and "Raids".
- The yellow tag on the main menu logo shows a different message each time the start screen loads. There are eleven, from "NOW WITH MORE FUN!" to "GO FAST, HAVE FUN, DON'T DIE!".

## 0.9.1 (alpha 9)

- The trophy popup slides out from under the score, stays 7 seconds (was 5), then drifts down and fades. Boss trophies stay 10 seconds: the biome bosses and Hildir's and the Bog Witch's.
- Finishing a biome gets its own, bigger popup after the trophy's: a ring and a check mark draw themselves beside "MEADOWS COMPLETE" and the biome's bonus. The trophy popup now shows only that trophy's points. Collecting every trophy shows "ALL TROPHIES COMPLETE" the same way.
- The pause menu's run info is a dark panel under the buttons, much bigger and easier to read: the run type and preset, then the run's settings and world modifiers in two even columns, each a label with its value in gold. FunRun's own settings always show, even at Normal. FUNRUN and the version sit under the panel.
- Boss Run presets: Quick now has portal items, boats x 2, processing x 0.1 and normal respawns (no Cheat Death). Immortal records a Hardcore death penalty. Casual is renamed Relaxed: normal combat, very easy death penalty, resources x 1.5, boats x 1.5, processing x 0.5, Cheat Death.
- Processing now speeds up beehives too.
- New Trophy Run preset, Quick 3h, in place of Hunt 5h: very easy death penalty, double resources, no raids, portal items, Cheat Death, 100% trophy drops, Fast map markers, boats x 2, processing x 0.1 and a 3 hour countdown.
- "Reset to normal" is gone from a run's World Modifiers screen, and the space it took with it: the presets reset it.
- A new Trophy Run opens on Custom, set like Quick 3h but with a 4 hour limit, ready to change.
- New Run goes straight to the World Modifiers screen, without the Yes/No question first; Cancel there backs out.
- The World Modifiers screen has a warning box at its bottom right: these modifiers are locked for the whole run, so start a new run to try different settings.
- Choosing a locked preset shows its name in place of "Customize", and every slider knob becomes a padlock and every checkbox shows one in place of its tick (gold where it's on, faint where it's off), so it's plain why they can't be changed. Custom brings back "Customize" and the controls, and its button has an open padlock.
- Multipliers follow the game's own style, like its Resources slider: Boat Speed and Processing read "x 2" and "x 0.5", the map replay's speed "x 60".
- Trophies picked up back to back each get their popup: the next waits until the current one has shown for 2 seconds, then pushes it down and out as it comes in.

## 0.9.0 (alpha 9)

- New Processing world modifier for Trophy and Boss Runs: stations and crops take Normal, 0.75x, 0.5x, 0.25x or 0.1x the usual time (at 0.1x an hour's wait takes 6 minutes). Covers the smelter, kiln, frigid kiln, blast furnace, eitr refinery, spinning wheel, windmill, fermenter, sap extractor, crops and saplings, including what's already in progress. The hot tub and cooking stations are unchanged.
- Boss Run presets: Quick uses 0.5x processing and Casual 0.25x. Classic, Immortal and the Trophy Run presets stay Normal.

## 0.8.1 (alpha 8)

- The Thunderstore description now covers Boss Runs, speed runs, faster boats and the map features.

## 0.8.0 (alpha 8)

**Boss Runs**
- Boss Runs can be started from Fun Games. Kill all eight bosses, including Kall, in any order. The clock is your score and stops on the last kill.
- The HUD: the clock at the top, and a row of bosses at the bottom. A boss joins the row the first time you enter its biome, shows a "?" until you find its altar (walk up to it, or a Vegvisir pins it), then the count of what summons it: Fader's fragments then bells, the Queen's fragments then the Sealbreaker, Kall's Jotun invasions then Malicious Blood. A lime ring when it's ready, gold with its time when it's dead.
- Each kill shows the boss and its time under the clock.
- J cycles the row: Full, Compact (Moder, Fader and Kall, then whatever's left once Kall is dead), Hidden, then the same at the bottom right.
- Hold H for the board: every boss, its summon steps and its state or kill time. When the run ends it opens as the summary, with the splits in kill order and as a bar along the bottom.
- The run list shows how many bosses are down.
- Boss Run presets on the World Modifiers screen: Classic (the game's normal world), Quick (double resources, easy death penalty, no raids, Fast markers, 1.5x boats, Cheat Death, Close Invasions), Immortal (Classic rules, but your first death ends the run and stops the clock), Casual (easy combat, double resources, casual death penalty, no raids, Audible markers, 2x boats, Cheat Death, Close Invasions) and Custom.
- Close Invasions, a Boss Run checkbox: Jotun invasions land within 700 m of somewhere you've explored, and can land as close as 300 m to the world's centre (the game picks 1 to 8 km out). If no spot fits, the game places it as usual.
- Boss Runs set Map Markers, Boat Speed and On Death (Respawn, Cheat Death or Immortal). There's no trophy drop rate or time limit: the clock counts up and stops on the last boss.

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
