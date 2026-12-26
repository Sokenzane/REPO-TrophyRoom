# Trophy Room: development notes

- [Files](#files)
- [How it works](#how-it-works)
- [What counts, and where it is noticed](#what-counts-and-where-it-is-noticed)
- [Save file](#save-file)
- [Network](#network)
- [Other mods](#other-mods)
- [Build and test](#build-and-test)
- [To test in the game](#to-test-in-the-game)

## Files

| File | Role |
|---|---|
| `Catalog.cs`, `Collection.cs`, `SaveFile.cs`, `Wire.cs` | Rules, save and network formats. No Unity types: the tests compile them |
| `Watch.cs` | Notices the feats in the game (Harmony) |
| `Links.cs` | Everything about the other Sokenzane mods |
| `Manager.cs`, `Net.cs` | Save timing, shop visit, poster, trips to the room, events |
| `Entrance.cs`, `Depth.cs` | Poster, hole and broken edge; the tunnel's fake depth (compiled by the tests) |
| `Beacon.cs`, `Aura.cs`, `Guide.cs`, `Trail.cs`, `Spotlight.cs` | A trophy is waiting: rays behind the poster and searchlights in the hole, lights in the floor and their way (compiled by the tests), projector over the sheet |
| `Room.cs`, `Model.cs`, `Cloth.cs`, `Placement.cs`, `Travel.cs` | Room, assets, choice of the wall, moving the player |
| `Hud.cs`, `Display.cs` | Screen. `Hud.cs` is the same file in every Sokenzane mod |
| `Sound.cs`, `Music.cs`, `DevMenu.cs`, `DevPanel.cs`, `Lang*.cs` | Sounds, room music, test menu, texts |

## How it works

The room is built on every machine with the mod, 42 m under the poster. The host picks the wall, waits up to 6 s for Casino Heist's hatch and keeps 3 m from it and from Black Market's vendor. Only colliders the game tags "Wall" count (fridges and shelves are refused), reachable on foot from the truck without the keycard. The truck's shutter is closed when the shop loads: moving parts are refused too, and a poster whose wall has gone is placed again.

While a trophy waits, `Room.dim` lowers the house lights (lamps, and the glow of the walls through `Model.House`). Each corner where something waits (`Room.turns`: great hall, shame room or a mod's alcove) stays lit and swells in turn, in the order one meets them from the door (`Trail.Turn`). The lights in the floor show the way to the first one only.

The poster hangs on one matter from its foot to its top. The shop's own walls (material `Shop Wall`) are wooden boards up to 1.55 m and plaster above: the poster is 70% of its size there and stays within the boards. On plain concrete, tiles, brick and attic planks (`Placement.Suits`) it has its full size. Every wall seen from inside the shop is walked every 20 cm. Windows are refused; then each spot gets a cost: things covered, a window close by, little room in front. The poster picks one of the cheapest at random. The floor in front must be solid, but one edge may lie on a closed trapdoor (module "Bunker 2" hides `Shop Hatch` between its soda machine and the corner, and its lid is on the layer `PhysGrabObjectHinge`). If no wall fits, a standing sign is used, and the log says how many places each rule refused.
A blocked poster moves after 6 s if nobody has touched it. The host sees who is in the room from the players' positions, so entering needs no message.

The game's walls can't be cut. `Depth.cs` takes the tunnel's real mesh (3.4 m deep, lighting baked in `entrance_tunnel.png`), keeps what the camera sees through the opening and moves each point along its line of sight into a slice 16 to 26 mm in front of the wall, on every frame. An invisible veil with a ragged hole in it, drawn between the wall and the tunnel (render queues 2501 and 2502), only writes depth: the tunnel shows in the hole and nowhere else. The broken edge (`RimWood` or `RimStone`) appears when the poster is peeled. Perspective, parallax and occlusion are those of a real tunnel. `Tests` compares both along 1050 lines of sight.

To rebuild the way in: `poster.py font.ttf en|fr`, `paper.py` (the paper's fall, numba), `tunnel.py` (light, bpy), `bake.py` (edge and veil), and `entrance_view.py` for pictures.

Sounds and music are computed, except two: the poster and the crawl through the hole are real recordings, cut and laid on the paper's movement by `tools/sound/wayin.py`. All are CC0: `cloth1` and `cloth3` from [Kenney's RPG Audio](https://kenney.nl/assets/rpg-audio), the pages and paper from OpenGameArt authors through the [game-sound-effects](https://www.npmjs.com/package/game-sound-effects) package.

`assets/places.csv` gives the position of every trophy, `assets/layout.csv` every wall, lamp and alcove. Both are written by `hall.py`, and the code has no list of its own: a trophy without a place or a model is only logged.

The building is cut in pieces (`Room`, `RoomShame`, `Corridor`, `Alcove0` to `Alcove9`, and the same for the wallpapers), so that few lamps touch each one. Wallpapers and signs are a second texture, `room_papers.jpg`, drawn by `gallery_paint.py`.

To add a mod: a line at the end of `MODS` in `gallery_paint.py` and a motif, its trophies in `INSIDE` and an emblem in `hall.py`, its GUID at the end of `Catalog.Mods`, its accent in `Room.cs`. The gallery grows by one bay for every two mods. Then `gallery_paint.py out.png font.ttf`, saved as `room_papers.jpg`, `bake.py` and `verify.py`.

`room_atlas.bin.gz` is the exact picture the tools read. The mod ships `room_atlas.jpg`, which `bake.py` makes from it.

The sheet is a cloth simulation computed once. After changing a trophy's shape, run `tools/blender/bake.py`, then `cloth.py` (numpy, scipy, numba), then `bake_cloth.py`, then `verify.py`, which checks that no frame of the cloth cuts into a trophy.

## What counts, and where it is noticed

Everything is decided on the host. The exception is the cause of a death: only the victim's machine knows it, so it is sent just before the game's own death message.

| Feat | Hook |
|---|---|
| Kills | `EnemyHealth.Death`, with the weapon or thrown object noted around the hit. An unknown killer is "the crew". A monster killed by a monster doesn't count |
| Deaths | `PlayerAvatar.PlayerDeathRPC` on the host, cause from `PlayerAvatar.PlayerDeath` on the victim's side |
| Own fall | `PlayerTumble.ImpactHurtSet` with half a second, a value only the game's fall damage uses (checked by the tests) |
| Extraction | `ExtractionPoint.DestroyAll...` and `DestroyTheFirstPhysObjectsInHaulList` |
| Broken valuables | `PhysGrabObjectImpactDetector.DestroyObject` |
| End of a level | `RunManager.ChangeLevel`, before the change |
| Crown | `Arena.CrownGrabRPC` |
| Cosmetics | `MetaManager.cosmeticUnlocks`, counted on each player's machine and sent to the host at the start of each level and after a new one. Cosmetics owned before the mod was installed count |

Choices: Frequent Dier starts at 5 deaths, Express Exit within 120 s, Deepest Yet at level 2, Full Wardrobe at 25 cosmetics.

## Save file

`Application.persistentDataPath\Sokenzane\TrophyRoom\trophies.json`. New feats stay in a list until they are written. If another copy of the game changed the file, it is read again and only that list is applied. Each feat has a number and the last 256 are stored, so the same one never counts twice.
Unknown trophies and fields are written back untouched. A higher `format` is read-only. `SaveFile.Clear` writes the whole collection to `backups\trophies-cleared-<date>.json`, then saves an empty one that only keeps the feat numbers. If one of the two writes fails, nothing is cleared. Never rename or reuse a trophy id.

## Network

Photon event 174, `object[] { "TrophyRoom/6", operation, payload }`. Payloads contain only arrays of basic types. Feats, room and unveiling are accepted from the host only. Anyone can ask the host to pull the sheet of a new trophy (the host checks that it is won and still covered) or to peel the poster; the room's snapshot then says it is open. The red button (`ClearButton.cs`) sends nothing of its own: it clears the local save, and the host publishes its room again. No request from a guest can clear the host's trophies.

## Other mods

`Links.cs` finds each mod by its GUID and uses its public API, or a guarded patch by name. If one changes, its trophies stop with one log line. The tests check every name against the built DLLs.

## Build and test

```
dotnet build -p:REPOManagedDir=<game>\REPO_Data\Managed -p:BepInExCoreDir=<profile>\BepInEx\core
dotnet run --project tests -- <game>\REPO_Data\Managed <folder with the other mods>
```

`scripts\build.ps1` also installs in the "Taxman Dev" profile (`-BuildOnly` doesn't). `scripts\package.ps1` makes the Thunderstore zip.

## To test in the game

Poster on a plain wall in the vanilla shop and with Casino Heist and Black Market, broken wood and broken plaster, fall of the paper, tunnel from every side, light level in the room, plaques readable, sheets, sounds, leaving, end of the shop with someone inside. Then each feat, and two players: feats in both saves, late joiner, player without the mod.
