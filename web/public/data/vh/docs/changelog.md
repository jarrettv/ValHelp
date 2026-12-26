# Changelog

Tracks notable changes to ValHelp data, docs, and detail screens.

## 2026-12-26

* **Find seeds with a similar world center.** In the [seed finder](/seeds), turn on **Similar world center** and enter a seed whose start you like. The finder looks for other seeds with nearly the same land around spawn: the same coasts and mountains, and Black Forest in much the same places. This works because every Valheim seed is a window on one shared master map, so the finder can go through hundreds of millions of seeds a second and check the best ones closely, rivers included.
* **Pin any spot as the new center.** Drag the pin on the reference map to look for seeds that start there instead. You choose how much land around it to compare.
* **Compare before you pick.** Candidates are ranked by how similar they are, and the one you select is drawn next to the reference. Use it on its own, or with the boss and trader filters to find a familiar start with a better boss layout.
* **Find the best boss routes.** Turn on **Best boss routes** in the [seed finder](/seeds) to score seeds from 0 to 100 for playing the bosses in order on one trip south. Short legs between bosses score, more so over connected land. So does having what each boss needs close by: Haldor by the Elder, the Bog Witch, sunken crypts and surtlings by Bonemass, dragon eggs by Moder, Fuling villages by Yagluth, Infested Mines rich in black cores and Sealbreaker fragments by the Queen, fortresses by Fader, and Kall and Morkhallas within reach. The finder starts from the best land on the shared master map and drops a seed as soon as your minimum score is out of its reach.
* **Score a seed you know.** Type any seed to see its best route on the map and what each part of the score earned. In the boss route results, the same world can show up more than once under different seed names: if the score and route length are the same, so is the world.

## 2026-12-19

* **Maps match Valheim 1.0.32.** The patch changed how big a patch of land must be to become Dark Meadows, a ruin-filled Black Forest or a Goblin Plains, so a few biome variants, and some Fuling huts, tar pits and tower ruins, were off on the [world map](/worlds). Worlds generated from now on have them right.
* **Biome variants stay up to date on maps you already have.** The game works variants out again each time a world loads, so after a patch they can change even in an old world. The map now does the same, and takes a few seconds the first time you open a stored world. Locations don't move, because the game saves those when the world is created. If you started your world on 1.0.32, remove the map from your device and generate it again to get the new locations.
* **Three more variants on the map:** Thistle, Greyling Meadows and Statue Swamp, added in 1.0.30.

## 2026-12-08

* **See where Haldor, Hildir and the Bog Witch lock in.** Each has 10 possible spots in a world. The first spot that comes within range of a player is placed for good, and the other nine disappear. In the [world map](/worlds)'s **Markers** key, the new **Trader lock-in range** toggles outline that range around every trader and the Forge of Potential. There are two outlines because the range depends on the host's render distance: a 576 m square at **Classic** (the default) and a 563 m radius at **Extreme**. Both follow the game's 64 m zones, so the edges are stepped. On a dedicated server, the server's render distance is the one that counts.

## 2026-11-25

* **Updated for Valheim 1.0.30.** 19 items need a different idol at the Forge of Potential. The Nord weapons ([AtgeirGold]@"Nord Atgeir", [AxeGold]@"Nord Axe", [FistGold]@"Nord Knucklechains") now take the [Upgrader7Weapon]@"Bloodgold Battle Idol", and [SpearSplitner]@"Splitnir" moves up to Ashlands idols. The [HelmetBerserkerHood]@"Headdress of the Bear" drops to the [Upgrader1Armor]@"Bronze Protection Idol", and several early axes and the [SwordWood]@"Wooden Sword" move down a tier. The spoiler slider follows the new idols.
* **Maps follow the patch's new location rules.** Worlds generated from now on get fewer Swamp huts, Fuling huts and Deep North villages, tar pits only at low altitude and spread apart, extra tar pits in the Death Plains, and the Forge of Potential site at least 2.5 km from spawn. Chest odds on location cards use the new loot tables. Maps already generated keep their old locations, which is where they are in worlds created before the patch.

## 2026-11-16

* **New speedrun boss overlay for OBS.** On the [OBS tools](/auth/obs) page, the **Speedrun Bosses** browser source puts a compact strip of every boss along the bottom of your stream. Before a kill, each boss shows whether you've found it (a Vegvisir pin) and the summon items you still need: Sealbreaker fragments then the Sealbreaker, bell fragments then the three bells, and for Kall the three Jotun invasions then the Malicious Blood. After the kill it shows a green check. It follows your latest tracked run, so it updates each time the game saves. You can set its size and colours.

## 2026-11-08

* **The [seed finder](/seeds) keeps a session for each prefix.** Each one has its own settings, progress, totals and candidates. Pick a session to switch to it, and press **Resume** to carry on where it stopped. Everything stays in your browser.
* **Heart the seeds you like.** Hearted seeds are listed across all your sessions, you can filter the candidates down to them, and **Clear** keeps them.

## 2026-11-07

* **New [seed finder](/seeds).** Give it a prefix and it works through every seed that starts with it, in your browser, looking for worlds where every boss altar (Fimbulbringer included) sits inside a north–south corridor through spawn. You set how wide the corridor is at spawn, how wide it is 10 km out, and how wide it is in the Deep North and Ash Lands. A second filter keeps seeds where Haldor is near an Elder altar and the Bog Witch is near a Bonemass altar, both inside the corridor. Each candidate links straight to its [world map](/worlds). The seed picker on the map now has a **Find a seed** link.
* **The tracker has its own [download page](/tracker)** with a short safety report: what it reads, what it sends and where, and how to remove it. It also shows the file's fingerprint and links to a VirusTotal scan, so you can check the download yourself.
* **Only an event's organizer sees Edit event.** Signing up for an event used to show you the edit link too.

## 2026-11-05

* **Track your runs.** **Runs** in the main menu replaces Calc. Install the small ValHelp Tracker app on Windows (no .NET needed; it sits in the tray), link it to your account, and choose which characters to share. Each time the game saves, the tracker uploads that character's save.
* **Every run gets a card** with a fogged thumbnail of the map you've explored, your inventory, food, health and stamina, and your forsaken power shown as the boss's trophy.
* **Every run has its own map**, fogged to what that character has explored. A timeline lets you step back through the saves, with the in-game day for each. It shows the character's own map pins in the game's icons, where they last logged out, and the same point-of-interest cards as the world map. **Reveal map** lifts the fog for spoilers. A side panel shows food, power and equipped items, and expands to the full inventory.

## 2026-11-02

* **Forests on the [world map](/worlds) are drawn as trees**: firs, leafy trees and burnt trunks, which now include the Deep North and the Ash Lands.

## 2026-10-30

* **Vegvisirs point to their boss.** On the [world map](/worlds), each vegvisir has an arrow toward the boss altar it reveals, the same one the game would mark. The longer the arrow, the farther away the boss.
* **More accurate cards for points of interest**: more dungeons are worked out room by room, so their finds and chests match the game more closely. The map legend got a few more icons.

## 2026-10-28

* **Updated for Valheim 1.0.21.** [OvenPancake]@"Oven Pancake", [KaleChips]@"Kale Chips" and [BakedPoteitr]@"Baked Poteitr" are now mixed at the [piece_preptable]@"Prep Table" instead of a level 6–7 cauldron, so they're on the Prep Table tab of the [food guide](/guides/food) and no longer need the Smoker. Upgrading the [HelmetDNMage]@"Headdress of the Caller" no longer costs a Moose trophy per level.

## 2026-10-27

* **Generate any seed on the [world map](/worlds), in your own browser.** Type a seed into the world picker and it's built on your device in about half a minute on a desktop (longer on a phone): terrain, biomes, forests, every location the game would place, and what each one holds, matched against the game's own world generation. Only the seed name is sent to us.
* **Your worlds stay on your device.** Up to four generated worlds are kept in the browser and reopen in a second or two. The picker splits the public worlds from the ones **on this device**, and a green badge marks a world that was made locally.
* **Log in to pin a world to your account**, up to four. A pinned world follows you to your other browsers and phones, which build it themselves the first time you open it.
* **Got an idea or a bug?** The map has a **Feedback** button for feedback and feature requests (you'll need to log in to send).
* **The map can go full screen.** The button in the top-right corner hides the site's menu bar so the map fills the window, and keeps your zoom when you do. Press Escape to bring the menu back.
* We now count how the map is used — seeds generated, how far people zoom, which markers they click, hover and filter, phone or desktop — to know what to improve. It's anonymous: a random id per browser tab and no IP addresses, and these numbers stay with us.

## 2026-10-24

* **Every point of interest on the [world map](/worlds) now says what's inside.** Hover a marker (or tap it on a phone) and its card lists the finds, chests and enemies, worked out from the game's own layout code for that exact spot: vegvisirs, Black Cores, Sealbreaker and bell fragments, how many of each, and the odds for each chest item. Where the game decides at random when you arrive, as in most burial chambers, the card says what *could* be there instead.
* **The things worth the trip glow on the map.** Zoom in close and vegvisirs, Black Cores, Sealbreaker fragments, bell fragments and onion seeds appear as small glowing icons around their marker, one per item, so a crypt with two Black Cores shows two. They spread out the further you zoom.
* **Smoother zooming**, and markers grow as you get close, so the icons stay readable at the deepest zoom.

## 2026-10-22

* **Maypoles and granaries are on the map.** A farm can raise a maypole in its yard, and Deep North villages have granaries; both now get their own markers, predicted from the game's own building layout and checked against the real thing.

## 2026-10-19

* **Biome variants are on the [world map](/worlds).** Valheim 1.0 lays variants over whole patches of a biome, such as Mushroom and Dandelion Meadows or Wolf Mountain, which change what grows, spawns and gets built there. Each patch is shaded with its own pattern, and hovering it (or tapping, on a phone) shows which variant it is and what it changes.
* **More map icons**: eleven more point-of-interest types got their own icon instead of a plain dot.
* **The map works better on phones.** A tap opens a marker's card or a biome variant's, since there's no hover on a touch screen.
* **The [Deep North guide](/guides/articles/deep-north) explains Jotun Invasions**, checked against the game files. It covers where an invasion can land after you break the Black Ice in Mörkhalla, why you can't predict the spot, the three-at-once limit, and what you'll find when you get there.

## 2026-10-15

* **The [bestiary guide](/guides/enemies) has 1.0.20's trophy rules**, checked against the game files. Each star now doubles the trophy chance, rare-drop countdowns are saved when you log out, and each star level keeps its own countdown, so neither logging off nor a starred kill throws your progress away any more.
* **The bad-luck chart is redrawn to match.** One chart now compares a 0★, 1★ and 2★★ Bear with a Stone Golem, each line labelled with its trophy. The countdowns run out by kill 10, 20 and 40. A 2★★ Bear's 40% is above the 30% cutoff, so it gets pure dice and no guarantee.

## 2026-09-28

* **Armor [set bonuses](/guides/gear) are complete and clickable.** The Lox and Vanguard sets were missing, the names now match the game, and each one opens a page with every piece, its cost per level, and roughly how many kills that is.

## 2026-09-27

* **The [comfort guide](/guides/comfort) has a calculator.** Pick a piece per category and it totals the comfort and the rested minutes as you go. It starts on the best you can actually build at your spoiler level and follows the slider, so what it shows always matches the max-per-biome table below it — change a category by hand and that choice sticks.
* **The guide itself is back to its old shape**, with the 1.0 numbers kept: eleven categories, the new per-biome maxima, and the Deep North row.

## 2026-09-26

* **The [bestiary guide](/guides/enemies) now opens with every trophy in the game** — 70 creatures as linked tiles, grouped into bosses, minibosses and biomes, each one blurred until your spoiler level reaches it. A heart marks what you can tame, a peace sign what runs rather than fights.
* **Rare trophy drops have bad-luck protection, and there is a chart for it.** Pick any of the ten rare trophies the most recipes ask for and compare the kill countdown against pure luck. The countdown lives in memory only, so logging out or switching star level throws the progress away — both are called out on the chart.
* **Kall Fimbulbringer is written up**, straight from the game files: three phases, the seven aspects he fights you with instead of his own moveset, and the Jotun Invasion chain you need to summon him at all.
* **Creature filing corrected.** Writhan is a Swamp creature, Dverger belong with the Mistlands, and Skeletons sit under Meadows where they also spawn. Krigen, Hexen, Elaking and Bonemaw are not minibosses; Lord Reto is. Frost Blob is gone, since only a player can spawn one. Lord Reto and Kall Fimbulbringer both got trophy art they never had.
* **Taming** gained the Moose and its Lingonberries, plus a nudge to ferment [MeadTamer]@"Brew of Animal Whispers" before you start, and the Deep North finally has a row in the biome threat table.

## 2026-09-09

* **Valheim 1.0 and the Deep North are on the site.** Everything re-extracted against the 1.0 game files: 917 items, 93 creatures, 20 workstations and 26 station upgrades.
* **The whole Nord tier**, cast from moulds at the [piece_FrostFoundry]@"Frost Foundry" — fifteen [Gold]@"Bloodgold" weapons, each in plain, Frostfire and Thunderblood variants, plus four new staves and the Voidcaller.
* **Three armour sets** — Protector (heavy), Vanguard (medium) and Caller (mage) — with the [CapeDeepNorthMage]@"Cape of the Caller" and [CapeDeepNorth]@"Moose Hide Cape", and two new trinkets.
* **New food**: [Kale]@, [Oat]@"Oats", [Poteitr]@, [Lingonberry]@"Lingonberries", [MooseMeat]@"Moose Meat", [SealBlubber]@"Seal Blubber" and the Northern Morning Fare feast, with the [cauldron_ext7_smoker]@"Smoker" to make them.
* **21 new creatures** in the bestiary under a **Deep North** tag, from the Barka and the Frysling up to **Kall Fimbulbringer**. The Aspects aren't listed separately — they're phases of his fight, not standalone creatures.
* **Deep North on the map**: 18 point-of-interest types in the seed finder, including Mörkhalla, the Northern Village, Winding Tunnels, the Ancestral Memorial and the frozen ships. Worth knowing that **Bear Caves are a Black Forest location** that 1.0 ships inside the Deep North list.
* **Three new station upgrades** on the workstation pages — [cauldron_ext7_smoker]@"Smoker", [blackforge_ext5_apron]@"Smith's Aprons" and [piece_magetable_ext4]@"Standing Loom" — and every upgrade in the game now has its icon, up from 7 of 26. The [artisan_ext1]@"Artisan Press" had the wrong code all along, which is why its card was blank.
* **A serious spoiler leak is fixed.** 483 of 933 items were showing regardless of where you'd set the slider — the Bronze Plate Tunic and the Wolf Fur Cape among them. The cause was 1.0 putting an upgrade idol into nearly every recipe, which made those items unplaceable, and unplaceable meant ungated. The spoiler system now fails the safe way: anything it can't place is hidden rather than shown.
* **Duplicate and misfiled entries cleaned out**: 53 copies of ordinary player gear the Fallen Warrior and the Shadow carry, two summoning staves that were sitting on the armour page, and Krigen listed twice. Kall Fimbulbringer is flagged as a boss like the rest.
* **Item icons are one file now** instead of a thousand. Nothing changes on the page — but a game patch re-compresses Unity's sprite atlas, so re-extracting used to rewrite 527 visually identical images and bury the real additions.
* A **Deep North guide** placeholder and its biome art, so the biome shows up in the spoiler slider, the biome cards and the guide list rather than a fallback snowflake.

## 2026-09-11

* A full **comfort** rebuild against the 1.0 game data — every number on the page and in the guide is re-derived, and most of them went up.
* **Eleven categories, not seven.** 1.0 split the old catch-all "Standalone" pile into **Item stand**, **Ornament**, **Garland**, **Lantern** and **Bathing**. Each one caps at its best piece rather than stacking, and each is now its own category on the comfort page. Only the [piece_maypole]@"Maypole" and [piece_xmastree]@"Yule Tree" are still ungrouped, so they are the only two pieces that stack.
* **Max comfort per biome, recalculated**: Meadows 5, Black Forest **13**, Swamp 15, Mountain 16, Plains **19**, Mistlands **20**, Ashlands **22** — up to **29 minutes rested**. The Mistlands is no longer a dead biome for comfort: [piece_dvergr_lantern]@"Dvergr Wall Lantern" opens the Lantern category there.
* **Black Forest is the big jump.** The item stand, [piece_CelebrationGarland]@"Flower Garland" and [piece_barber]@"Barber Station" all open on finewood and bronze nails, and the [rug_Bjorn]@"Bearskin Rug" is a **+2** carpet — the first category to pass +1 without leaving the second biome.
* **New +2 pieces found**: jute curtains are banners (not decoration), fur rugs are +2 where woven rugs are +1, and [piece_Lavalantern]@"Lava Lantern" is +2 rather than the +1 the page used to show.
* **Deep North** is on the per-biome table, and adds nothing: its Timberwood hall — [piece_moose_throne]@"Antler Throne", [piece_table_runed]@"Long Carved Table", [rug_moose]@"Moose Hide Carpet", [piece_snowlantern]@"Snow Lantern" — matches the ceiling instead of raising it.
* **Every comfort piece has its icon**, 77 of 77. The Deep North furniture, jute curtains, garlands, snow lantern, jack-o-turnip, asksvin skeleton and barber station were all drawing blank.
* **Seasonal pieces are marked from the game itself** rather than a hand-kept list, so each one says which event it belongs to — Midsummer, Halloween or Yule.
* The hearth is filed in the **Swamp** now, not the Meadows: it is only 15 stone, but it needs the stonecutter, and comfort pieces finally carry their crafting station.

## 2026-08-06

* A first draft of the **Black Forest guide**, and a pass over the **Meadows guide** with real in-game screenshots.
* **Black Forest (draft)**: the bronze age in order — [SurtlingCore]@"Surtling Cores" out of burial chambers, [CopperOre]@"copper" and [TinOre]@"tin" into [Bronze]@ — plus fire tactics, the food table, and the three Elder altars. Marked as a draft while screenshots are captured.
* **Places to find**: burial chambers, troll caves, abandoned stone houses and mansions, ore deposits, and the rare rocky circle.
* **Meadows**: in-game screenshots throughout, side-by-side shots of the two houses that hide the [AxeEarly]@"Early Axes" halves, and a tighter first-thirty-minutes checklist.
* **Food and Comfort sections** on both guides — best health and best stamina picks with recipes, and what comfort level to expect for your **Rested** timer.

## 2026-08-05

* A brand new **Meadows guide** — the first full biome walkthrough, from your first thirty minutes to hanging Eikthyr's trophy.
* **Survival first**: a first-thirty-minutes checklist, crafting and workbench mechanics (including why an exposed bench won't craft), how to block, parry, and dodge while the enemies still hit for nothing, and the three-food rule with real Health/Stamina totals.
* **Points of interest**: the Sacrificial Stones, and abandoned houses worth stopping at for beehives, chests, and free lumber.
* **The Early Axes**: the two house layouts that hide the [AxeHead1]@"Curious Axe Head" and [AxeHead2]@"Mysterious Axe Head", and why the [AxeEarly]@"Early Axes" matter — tool tier 2, so they fell birch and oak long before you have any bronze.
* **Eikthyr**: finding his altar, summoning with [TrophyDeer](2), his three attacks, what to bring, and the [PickaxeAntler]@"Antler Pickaxe" waiting on the other side.
* In-game screenshots throughout, with more landing as they're captured.

## 2026-08-01

* The spoiler-free system now covers every item and creature list, with the slider reachable from any page. New creature renders. Map fixes.
* **Spoiler-free guides**: the new Articles guide adds a spoiler slider — set how far you've progressed and everything ahead of you (biome guides, weapon/gear/food/comfort categories, bestiary biomes, and per-biome tables) stays hidden until you reach it. Progress is saved locally and synced to your account when logged in.
* **Every item is biome-tagged**: each weapon, gear piece, food, mead, comfort piece, and creature now knows which biome it belongs to. Anything past your progress stays in the list but is blurred behind a lock showing the biome it's waiting in — so you can see how much is still ahead without being spoiled. Locked entries can't be opened, and they're blurred in the All, Favorites, and Speedrun lists too.
* **Spoiler slider everywhere**: a new eye button in the top bar opens the slider from any page, and on the Articles overview a compact copy follows you down the page once the big slider scrolls out of view.
* **Boss stone renders**: in-game renders of all seven Forsaken boss stones, [TrophyEikthyr]@"Eikthyr" through [TrophyFader]@"Fader", with reworked (Call to Arms) Forsaken power effects.
* **Vegvisir render** added to the Articles overview, with a guide to finding bosses by their red glow.
* **Taming art**: baby-creature renders — piggy, wolf cub, lox calf, and asksvin hatchling — added to the bestiary taming table, with linked foods.
* Map fixes: Ashlands POIs, Dvergr markers, and general map updates.

## 2026-07-24

* Every creature gets an in-game render, and star ratings now match what actually spawns.
* **Bestiary art**: every non-boss creature now has an in-game render on its detail screen, with a **star selector** (0★/1★/2★) that swaps the render and rescales HP — auto-rotating every 2.5s
* Enemy **star ranges are now game-accurate** — each creature shows only the stars it can actually spawn with (Deathsquito, Fallen Valkyrie, Morgen, Stone Golem, Draugr Elite and others never star); [Bestiary_Bat]@"Bat" and [TrophyUlv]@"Ulv" can reach 1★ inside the Howling Cavern
* Added the missing Ashlands mini-boss [LordReto]@"Lord Reto" — always 2★, guards the third Dyrnwyn fragment

## 2026-05-02

* Notes for every remaining weapon class — crossbows, polearms, staves, axes, spears, and all the ammo and bombs.
* Huge update adding notes for crossbows, polearms, staves, arrows, bombs, and tools
* Bows: [BowAshlands]@"Ash Fang", [BowAshlandsBlood]@"Blood Fang", [BowAshlandsRoot]@"Root Fang", [BowAshlandsStorm]@"Storm Fang"
* Crossbows: [CrossbowArbalest]@"Arbalest", [CrossbowRipper]@"Ripper", [CrossbowRipperBlood]@"Wound Ripper", [CrossbowRipperLightning]@"Storm Ripper", [CrossbowRipperNature]@"Root Ripper", [DvergerArbalest]@"Dverger Arbalest"
* Polearms: [AtgeirWood]@"Wooden Atgeir", [AtgeirBronze]@"Bronze Atgeir", [AtgeirIron]@"Iron Atgeir", [AtgeirBlackmetal]@"Black Metal Atgeir", [AtgeirHimminAfl]@"Himminafl"
* Staves: [StaffFireball]@"Staff of Embers", [StaffIceShards]@"Staff of Frost", [StaffShield]@"Staff of Protection", [StaffGreenRoots]@"Staff of the Wild", [StaffLightning]@"Dundr", [StaffClusterbomb]@"Staff of Fracturing", [StaffRedTroll]@"Trollstav", [StaffSkeleton]@"Dead Raiser"
* Wooden trainers: [AxeWood]@"Wooden Axe", [BattleaxeWood]@"Wooden Battleaxe"
* Axes: [AxeBronze]@"Bronze Axe", [AxeBerzerkr]@"Berserkir Axes" (+ [AxeBerzerkrBlood]@"Bleeding", [AxeBerzerkrNature]@"Primal", [AxeBerzerkrLightning]@"Thundering" gem variants)
* Battleaxes: [Battleaxe]@"Battleaxe", [BattleaxeCrystal]@"Crystal", [BattleaxeBlackmetal]@"Black Metal", [BattleaxeSkullSplittur]@"Skull Splittur"
* Wooden trainers: [KnifeWood]@"Wooden Knife", [MaceWood]@"Wooden Mace", [SledgeWood]@"Wooden Sledge", [SpearWood]@"Wooden Spear", [THSwordWood]@"Wooden Greatsword"
* [KnifeButcher]@"Butcher Knife"
* Clubs: [MaceEldner]@"Flametal Mace" + gem variants [MaceEldnerBlood]@"Bloodgeon", [MaceEldnerNature]@"Klossen", [MaceEldnerLightning]@"Storm Star"
* Spears: [SpearChitin]@"Abyssal Harpoon" + Splitnir gem variants [SpearSplitner_Blood]@"Bleeding", [SpearSplitner_Nature]@"Primal", [SpearSplitner_Lightning]@"Storming"
* Swords: Nidhögg gem variants [SwordNiedhoggBlood]@"Bleeding", [SwordNiedhoggNature]@"Primal", [SwordNiedhoggLightning]@"Thundering"
* Added notes for tools: [Hammer]@"Hammer", [Hoe]@"Hoe", [Cultivator]@"Cultivator", [Scythe]@"Scythe", [FishingRod]@"Fishing Rod", [FishingBait]@"Fishing Bait", [Feaster]@"Serving Tray"
* Added notes for every pickaxe: [PickaxeAntler]@"Antler", [PickaxeBronze]@"Bronze", [PickaxeIron]@"Iron", [PickaxeBlackMetal]@"Black Metal"
* Added notes for every arrow: [ArrowWood]@"Wood", [ArrowFlint]@"Flinthead", [ArrowFire]@"Fire", [ArrowBronze]@"Bronzehead", [ArrowIron]@"Ironhead", [ArrowObsidian]@"Obsidian", [ArrowSilver]@"Silver", [ArrowPoison]@"Poison", [ArrowFrost]@"Frost", [ArrowNeedle]@"Needle", [ArrowCarapace]@"Carapace", [ArrowCharred]@"Charred"
* Added notes for every bolt: [BoltBone]@"Bone", [BoltIron]@"Iron", [BoltBlackmetal]@"Black Metal", [BoltCarapace]@"Carapace", [BoltCharred]@"Charred"
* Added notes for every bomb: [BombBile]@"Bile", [BombOoze]@"Ooze", [BombSmoke]@"Smoke", [BombLava]@"Basalt", [BombSiege]@"Explosive Payload", [BombBlob_Frost]@"Frost Blob", [BombBlob_Lava]@"Lava Blob", [BombBlob_Poison]@"Poison Blob", [BombBlob_PoisonElite]@"Elite Poison Blob", [BombBlob_Tar]@"Tar Blob"

## 2026-04-28

* Armor set bonuses documented, and OBS browser sources moved to new secret-code URLs.
* Gear docs: new **Armor Set Bonus Effects** table under Armor (Berserk/Bear, Vilebone Wrath, Endurance/Ask, Fenris Blessing, Ranger/Root, Sneaky/Troll)
* Weapon docs: tier rankings now use clickable item chips ([SpearFlint](1) format) for every weapon listed
* OBS browser sources moved to **`/obs2/<view>/<secret code>`** URLs — generated for you on the [OBS page](/auth/obs). The new URLs work for **both public and private events** you participate in. Old `/obs/<view>/<playerId>` URLs continue to serve public events for backwards compat.

## 2026-04-26

* Notes for every mead and cape in the game, plus food and mead detail screen polish.
* Food detail screen: large fork icon now sits to the left of the stat bars; bar tracks darkened for better contrast
* Mead base detail: shows fermentation result as a hyperlink to the finished mead, with the recipe shown above the effect section and other reordering improvements

* Added mead notes for every single mead in the game:
  * Combat: [MeadBzerker]@"Berserkir Mead", [MeadTasty]@"Tasty Mead"
  * Healing: [MeadHealthMinor]@"Minor Healing", [MeadHealthMedium]@"Medium Healing", [MeadHealthMajor]@"Major Healing", [MeadHealthLingering]@"Lingering Healing"
  * Stamina: [MeadStaminaMinor]@"Minor Stamina", [MeadStaminaMedium]@"Medium Stamina", [MeadStaminaLingering]@"Lingering Stamina"
  * Eitr: [MeadEitrMinor]@"Minor Eitr", [MeadEitrLingering]@"Lingering Eitr"
  * Resistance: [BarleyWine]@"Fire Resistance", [MeadFrostResist]@"Frost Resistance", [MeadPoisonResist]@"Poison Resistance"
  * Movement: [MeadHasty]@"Tonic of Ratatosk", [MeadSwimmer]@"Draught of Vananidir", [MeadLightfoot]@"Lightfoot"
  * Utility: [MeadBugRepellent]@"Anti-Sting", [MeadTamer]@"Animal Whispers", [MeadStrength]@"Troll Endurance", [MeadTrollPheromones]@"Love Potion"
* Added notes for every cape in the game: [CapeDeerHide]@"Deer Hide", [CapeTrollHide]@"Troll Hide", [CapeWolf]@"Wolf Fur", [CapeLinen]@"Linen", [CapeLox]@"Lox", [CapeFeather]@"Feather", [CapeAsksvin]@"Asksvin Cloak", [CapeAsh]@"Ashen", [CapeOdin]@"Cape of Odin"


## 2026-04-25

* Weapon notes across swords, axes, spears, knives, and clubs, with clickable item chips throughout.
* Added weapon notes for many new items across swords, unarmed, axes, spears, knives, and clubs/maces
* Swords: [SwordDyrnwyn]* [Dyrnwyn](/guides/weapons/swords/SwordDyrnwyn), [SwordIron]* [Iron Sword](/guides/weapons/swords/SwordIron), [SwordBlackmetal]* [Black Metal Sword](/guides/weapons/swords/SwordBlackmetal), [SwordNiedhogg]* [Nidhögg](/guides/weapons/swords/SwordNiedhogg), [THSwordKrom]* [Krom](/guides/weapons/swords/THSwordKrom), [THSwordSlayer]* [Slayer](/guides/weapons/swords/THSwordSlayer) and its [THSwordSlayerBlood]* [Brutal](/guides/weapons/swords/THSwordSlayerBlood), [THSwordSlayerNature]* [Primal](/guides/weapons/swords/THSwordSlayerNature), [THSwordSlayerLightning]* [Scourging](/guides/weapons/swords/THSwordSlayerLightning) variants
* Unarmed: [FistFenrirClaw]* [Flesh Rippers](/guides/weapons/unarmed/FistFenrirClaw), [FistBjornUndeadClaw]* [Vilebone Maulclaws](/guides/weapons/unarmed/FistBjornUndeadClaw)
* Axes: [AxeStone]* [Stone Axe](/guides/weapons/axes/AxeStone), [AxeFlint]* [Flint Axe](/guides/weapons/axes/AxeFlint), [AxeIron]* [Iron Axe](/guides/weapons/axes/AxeIron), [AxeBlackMetal]* [Black Metal Axe](/guides/weapons/axes/AxeBlackMetal), [AxeJotunBane]* [Jotun Bane](/guides/weapons/axes/AxeJotunBane)
* Spears: [SpearFlint]* [Flint Spear](/guides/weapons/spears/SpearFlint), [SpearBronze]* [Bronze Spear](/guides/weapons/spears/SpearBronze), [SpearElderbark]* [Ancient Bark Spear](/guides/weapons/spears/SpearElderbark), [SpearWolfFang]* [Fang Spear](/guides/weapons/spears/SpearWolfFang), [SpearCarapace]* [Carapace Spear](/guides/weapons/spears/SpearCarapace), [SpearSplitner]* [Splitnir](/guides/weapons/spears/SpearSplitner)
* Knives: [KnifeFlint]* [Flint Knife](/guides/weapons/knives/KnifeFlint), [KnifeCopper]* [Copper Knife](/guides/weapons/knives/KnifeCopper), [KnifeChitin]* [Abyssal Razor](/guides/weapons/knives/KnifeChitin), [KnifeSilver]* [Silver Knife](/guides/weapons/knives/KnifeSilver), [KnifeBlackMetal]* [Black Metal Knife](/guides/weapons/knives/KnifeBlackMetal), [KnifeSkollAndHati]* [Skoll and Hati](/guides/weapons/knives/KnifeSkollAndHati)
* Clubs and maces: [Club]* [Club](/guides/weapons/clubs/Club), [MaceBronze]* [Bronze Mace](/guides/weapons/clubs/MaceBronze), [MaceIron]* [Iron Mace](/guides/weapons/clubs/MaceIron), [MaceNeedle]* [Porcupine](/guides/weapons/clubs/MaceNeedle), [SledgeIron]* [Iron Sledge](/guides/weapons/clubs/SledgeIron), [SledgeDemolisher]* [Demolisher](/guides/weapons/clubs/SledgeDemolisher)
* Consumables: replaced the fork-color bullet list with a side-by-side icon comparison table
* Macros: documented the `{fork:type:size}` syntax for custom-sized fork icons (use `bal` for balanced)
* Updated default event details to specify `/printseeds` is now allowed for all events

## 2026-04-19

* First weapon notes land, and the event map stops showing unregistered players.
* Event map no longer renders players that aren't registered for the event
* Added weapon notes for [SwordMistwalker]* [Mistwalker](/guides/weapons/swords/SwordMistwalker), [MaceSilver]* [Frostner](/guides/weapons/clubs/MaceSilver), [AxeEarly]* [Early Axes](/guides/weapons/axes/AxeEarly), and more
