<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-TrophyRoom/main/icon.png" alt="" width="160">
</p>

# Trophy Room

**Adds 29 trophies to R.E.P.O., in a secret room behind a shop poster. Your best moments get a pedestal. So do your dumbest deaths.**

Somewhere on a wall of the R.E.P.O. shop hangs an "Employee of the Month" poster. One corner is coming loose. Behind it somebody dug a hole, and at the end of the hole the trophies wait under dusty sheets. The feats stand in the great hall. The blunders go to the shame room next door, with the name of whoever did it. Past the hall, a gallery has one alcove for each of the other Sokenzane mods.

Trophies give nothing: no money, no bonus. They stay from run to run, so the room fills up over the weeks.

The host needs the mod. Friends who have it too can enter the room, and they keep the crew's feats in their own collection.

## How to use it

1. Play. When someone earns a trophy, a short message says so.
2. In the shop, find the poster on one of the walls and tap **E** to peel it off. Hold **E** to go through the hole.
3. When a trophy is waiting, golden rays shine from behind the poster and searchlights sweep the end of the hole. Inside, small lights in the floor lead to it. A spotlight shows it, still under its sheet. Stand in front of it and hold **E** to pull the sheet. Look at a trophy to see who did it, on which level and when. A covered one tells you how to earn it.
4. Hold **E** on the lit door to go back to the shop.
5. To start over, use the red button next to that door. Tap **E** to lift its guard, then hold **E** to erase your trophies.

The room shows the host's trophies. What you are carrying stays in the shop.

<details>
<summary>The 29 trophies (spoilers)</summary>

**Hall of fame**

| Trophy | How |
|---|---|
| First Blood | Kill a monster |
| Hunter | Kill 25 monsters, all runs together |
| Mint Condition | Extract a valuable that hasn't lost a dollar (record) |
| Big Haul | Most money extracted in one level (record) |
| Clean Shift | Complete a level without a death |
| Deepest Yet | Deepest level reached, from level 2 (record) |
| Last One Standing | Complete a level with one survivor, in a crew of two or more |
| The Crown | Take the crown in the arena after a lost run |
| Full Wardrobe | Most cosmetics unlocked by one player, from 25 (record) |
| One in a Million | Own an ultra rare cosmetic, the orange kind |

**Wall of shame**

| Trophy | How |
|---|---|
| Expensive Oops | Most expensive valuable broken (record) |
| Frequent Dier | Player with the most deaths, from 5 (all runs together) |
| Gravity | Longest fatal fall (record) |
| Friendly Fire | Kill a teammate |
| Express Exit | Fastest death, within two minutes of a level's start (record) |
| Fired on Day One | Lose the run on level 1 |
| Bad Beat | Biggest loss on one blackjack hand (record), with Casino Heist |
| Starved to Death | Lose the robot dog to hunger for good, with Company Pet |

**The gallery**, one alcove for each of these mods

| Trophy | Mod | How |
|---|---|---|
| The House Loses | Casino Heist | Beat the dealer five times in a row |
| Soft Touch | Safe Cracking | Open a safe without one wrong number |
| Back from the Dead | Death Lottery | Win the resurrection |
| Party Pooper | Bouncy Castle | Let a castle burst for good |
| Exact Change | Vending Machines | Buy 10 things, all runs together |
| Dinner Bell | Monster Bait | Kill a monster lured by a bait |
| Bad Idea | Cursed Valuables | Extract a cursed object |
| Overachiever | Taxman Contracts | Complete three contracts in one level |
| Regular Customer | Black Market | Buy something from the vendor |
| Good Boy | Company Pet | The dog brings back 25 objects, all runs together |
| Dog Ate the Quota | Company Pet | Let a starving dog bite an object |

None of these mods is required, and everyone sees the same room. The alcove of a mod you don't have stays dark behind a rope. A trophy already won stays lit if you remove its mod.

</details>

<details>
<summary>Your save file: where it is, backups, moving to another PC</summary>

The trophies are in one file, outside your mod manager:

`%USERPROFILE%\AppData\LocalLow\semiwork\REPO\Sokenzane\TrophyRoom\trophies.json`

- All your profiles and modpacks share it. Removing the mod doesn't touch it.
- To move it to another PC, close the game and copy the `TrophyRoom` folder to the same place there.
- `trophies.json.bak` is the version before the last change. `backups` holds one copy for each of the last five days you won something.
- If the file gets damaged, the mod puts it aside, restores the newest good copy and tells you in the room.
- To start over, use the red button in the room. It keeps a copy of the old collection in `backups`, named `trophies-cleared-` and the date. To get it back, close the game, copy that file over `trophies.json` and keep the name `trophies.json`.
- Full Wardrobe and One in a Million come back on the next level if you still own the cosmetics.
- If you want a room for each profile, turn on `SeparateRoomPerProfile`. The shared collection stays where it is.

</details>

<details>
<summary>In a group: who gets what</summary>

- The host's game decides what counts. If the host doesn't have the mod, there is no poster and nothing is recorded.
- Each player in the lobby who has the mod gets the feat in their own file, with the name of the player who did it. If they host later, it is in their room.
- Someone who joins late gets what happens after they join.
- The cause of a death is known only by the game of the player who died. Gravity and Friendly Fire need that player to have the mod.
- The red button erases only the collection of the player who presses it. When the host does it, the room empties for everyone. When a guest does it, the room doesn't change, because it shows the host's trophies.
- If nobody can tell who did it, the plaque says "The crew".

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx. By hand, copy `TrophyRoom.dll` into `BepInEx/plugins/`.

## Configuration

All settings are in the BepInEx config (REPOConfig shows them in game).

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Language (English), Enabled, Messages, Volume (60%), MusicVolume (35%) |
| Room | SeparateRoomPerProfile (off), WallOfShame, UnveilingAnimation |
| Developer | DevMenuEnabled (off), DevMenuKey (Pause) |

With `WallOfShame` off, the shame room is boarded up on your screen but still records everything.

</details>

<details>
<summary>Language: English and French</summary>

Set `Language` in the "1. General" section to `English` (default), `French` or `Auto`. `Auto` follows the game's own language setting. Each player picks their own, and the plaques follow.

</details>

<details>
<summary>Test menu (off by default)</summary>

Turn on `DevMenuEnabled` and press Pause, or use the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**). In the shop it can take you to the poster, peel it, put it back, move it, and show the room with every trophy won, with a new one waiting, or without the other mods. These previews are never saved.

</details>

<details>
<summary>For mod authors</summary>

`TrophyRoom.TrophyRoomApi.Report(string id, string steamId, float value)` records one of the trophies above. Call it on the host, through reflection. The ids are in [src/Catalog.cs](https://github.com/Sokenzane/REPO-TrophyRoom/blob/main/src/Catalog.cs).

</details>

## AI disclosure

This mod was made with generative AI. Anthropic's Claude wrote the code and texts, and made the design document, the icon, the rooms and some of the trophies. The other trophies and the furniture were made by OpenAI GPT-6.3 Astra. Sokenzane designed, directed and tested the mod.

## Source and license

Source code: [github.com/Sokenzane/REPO-TrophyRoom](https://github.com/Sokenzane/REPO-TrophyRoom). MIT license. Made by Sokenzane.
