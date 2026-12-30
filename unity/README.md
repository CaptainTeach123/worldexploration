# The Long Night in Unity

A rebuild of the game for Windows PC in Unity 6 (6000.3 LTS or newer) with the High Definition Render Pipeline. It is built around an RTX 3080 at 1440p and 60 frames a second or better. The browser version in `apps/` and `packages/` stays playable and is the reference for how the game behaves.

## Layout

| Folder | Holds | Rule |
|---|---|---|
| `Assets/LongNight/Rules` | Items, trade, callings, combat, creatures, clock, server | Plain C#. No `UnityEngine`, so it can be tested without Unity |
| `Assets/LongNight/World` | Exported terrain, placements, colliders, lights, spawn data | Made by `tools/unity/`. Never edited by hand |
| `Assets/LongNight/Art` | Characters, motion, meshes, textures | Made by `tools/unity/` |
| `Assets/LongNight/Game` | Player, camera, lighting, interface, sound | Unity code that shows what the rules decide |
| `Assets/LongNight/Editor` | Import settings and the scene builder | Scenes are built by script, so that they can be rebuilt |
| `Tests/Rules` | Tests of the rules, run with `dotnet test` | Compared with recordings of the browser version |

## Rules

1. The server decides, as before. Solo play runs the same server in the process.
2. Metres, +Y up. The browser version is right-handed and Unity is left-handed: **Unity x = -x**, y = y, z = z, and yaw = -yaw. Exporters convert, so nothing inside Unity needs to.
3. Generated files are reproducible: the same command gives the same bytes.
4. No file over 50 MB, and as little binary data in the repository as possible.
5. A step that has not been run in a real Unity editor is reported as not run.

## The rules assembly

`Assets/LongNight/Rules` holds the whole headless game. It began as a port of `packages/shared` and `packages/game`, and is now the leading version. Start with `Server/GameServer.cs`: make a `WorldMap` and a `GameServer`, call `Connect` with an `IClientLink`, pass messages to the connection it returns, and call `Tick` 30 times a second from one thread. `Network/ServerLoop.cs` does all of that on a thread of its own.

- **Space.** Everything inside keeps the browser version's coordinates. `Maths/UnitySpace.cs` is the only conversion. Files from the exporter are in Unity space already, so do not convert those again.
- **Physics** is behind `IPhysics`. `PlainPhysics` needs no engine. The server and every client must use the same one, or prediction will disagree.
- **Mathematics.** Use `StableMath` for sine, cosine, arctangent, exponential and length. `System.Math` gives other last digits on other systems, and each machine builds the world for itself. A test enforces this.
- **Language.** C# 9 and .NET Standard 2.1. The test project compiles the library with those settings.

Run the tests with .NET 8 or newer:

    dotnet test unity/Tests/Rules

`Tests/Rules/Fixtures` holds recordings of the browser version. After a change there, make them again and commit the result:

    npx tsx tools/unity/record-rules.ts

The recordings were made without beasts, and leave out clues, folklore, death and strokes that are cut short, because all of those were designed anew here. The older recordings of the three first creatures (`answers`, `falling`, `rarities`) are retired for the same reason. The new behaviour has tests of its own in `Tests/Rules/Behaviour`.

| Compared | Tolerance |
|---|---|
| Random numbers, mathematics, tables, prices, terrain, trees, solids, message checks | None |
| Whole nights without beasts, town, trade, cooking and expedition: all state every tenth tick | None. Both sides use the same simple physics for these runs |
| Messages and saves of those runs | 1e-9 |
| Movement through the real physics (Rapier) | 0.35 m after 8 s in open country, 0.8 m among walls, 0.1 m in height. Two exceptions: the bridge rail, where Rapier loses a third of its speed, and one fall down a cliff |
| The whole road on foot | 2% in time |
| Rays | 5 mm |

## Beasts, trophies and death

**What a client is told.** Everything below arrives typed in `SnapshotMessage` and `EventsMessage`. Nothing has to be guessed from names.

| To show | Read |
|---|---|
| The mark of a coming blow | `SnapshotMessage.Telegraphs`. Draw `Move.Shape` at `Mark`, from `BeginsAtMs` to `LandsAtMs`. `Move.Veil` says in what: shadow, frost, candles, water, leaves or roots. Until `IsSet` the mark may still turn |
| A wave, a front or falling points | The same telegraph after `LandsAtMs`, for `Move.Lasts` seconds: `Speed` and `Thickness`, or `Mark.Points` one after another every `Shape.Every` seconds |
| The pose of a beast | `EntityState.Animation`. It is the id of a move, with `Move.Pose` and the times of the move, or a state: `walk`, `run`, `stare`, `reel`, `bow`, `turn`, `beckon`, `reveal`. `Manner` is 0 to 2, `Target` is whom it looks at, `Bare` means that its weakness was used |
| Sounds | `SoundEvent`. `Cue` is a name of its own (`hound_snap_tell`, `hound_snap_land`), and `Sound` with `Pitch` is a shared recording that stands in for it. `Sounds.Own` and `Sounds.Shared` list them all |
| What comes before a beast | `OmenEvent` with words and a place, an entity of kind `Sign`, and `World.Hush`, from 0 to 1, for how quiet the animals have fallen |
| The course of a fight | `BeastEvent`: `Meet`, `Turn`, `BreakOff`, `Slain` |
| A trophy | `TrophyEvent`, and name, history, effect and button text in `Trophies.Get`. `SelfState.Worn` and `Rites` are the slots and their waits |
| Health that can be won back, and a wound that is closing | `SelfState.Owed` and `Mending` |
| Lying fallen | `SelfState.TimeLeft` in seconds |
| The end | `DeadMessage` with a `DeathReport`. The same connection may then send a new `JoinMessage` without a token |

**Rules worth knowing.** Every blow is decided from the shape that is drawn, and nothing else. A bandage or a meal heals slowly while a beast is near, and the next blow undoes what is still to come. After a parry the one who parried has 1.9 seconds for a riposte. A dodge, or the next stroke, may cut short the recovery of a stroke that has landed. Whoever falls again in the same night has less time and is slower to raise.

**Saves.** `FilePersistence` keeps a world in a folder. A dead character is saved as a `CharacterSave` whose `Death` is set. Keep that file: it is what stops the token from opening the character again.

**Balance.** Bots with a reaction time of 280 ms, imperfect timing and mistakes fight each beast. Run this after any change to moves, beasts, weapons, callings or healing:

    dotnet run -c Release --project unity/Tools/Balance -- 60

The aim is about half of careful first attempts won alone, about 70% for four who help one another, and 2 to 5 minutes for a fight that is won. Last measured, with 40 fights for each team, so give or take 8 points where one team stands alone:

| Fights won | Hound | Widow | Warden | Voice | Saint | All | Seconds to win |
|---|---|---|---|---|---|---|---|
| Careful, first attempt, alone | 56% | 52% | 53% | 61% | 62% | 57% | 186 |
| The same, two together | 72% | 52% | 65% | 60% | 55% | 61% | 186 |
| The same, four together | 90% | 70% | 65% | 72% | 75% | 74% | 245 |
| Practised, alone | 83% | 78% | 88% | 64% | 88% | 80% | 203 |
| Careless and without the lore, alone | 0% | 0% | 0% | 0% | 1% | 0% | |

Of careful bots that ran when badly hurt, 95% got away with their lives. These are bots. No person has played these numbers.

## Playing together

`ServerLoop` with a `Port` opens the game of a host to others over TCP, by default at port 7777. A guest uses `NetClient.ConnectAsync("192.168.1.20")`, and both get an `IServerLink`. `NetHost.LocalAddresses()` lists what the host can tell their friends. Over the internet the host's router has to forward the port. Traffic is not encrypted, so a token could be read by somebody on the same network.

A server without a screen, for a world that stays open:

    dotnet run -c Release --project unity/Tools/Server -- --saves my-world

## Making the art and world files

`tools/unity/export.sh <folder of raw exports>` makes everything in `World` and `Art` again, in about 20 minutes. It needs Node, and Python with `pip install bpy numpy pillow ufbx`. `World/FORMAT.md` describes the files.

| Script | Makes |
|---|---|
| `meshes.ts` | `Art/Meshes`: buildings, props, trees, plants, weapons and sculpted props |
| `world.ts` | `World`: terrain, placements, trees, undergrowth, colliders, lights, places, people |
| `motion.ts`, then `characters.py` | `Art/Characters`: people, the hound and their motion as FBX |
| `textures.ts`, then `materials.ts` | `Art/Textures` and `Art/materials.json` |
| `check.py` | Nothing. Reads every file back and fails when something is wrong |
| `preview.py` | Pictures of the exported files, to be looked at after every change |

The raw exports are not in the repository: `<name>.rig.glb`, `anim.<clip>.glb`, `hound.low.glb` and `props/<name>.low.glb`, as for `npm run import-models`. `world.ts` and `materials.ts` work without them. The exporters read private tables out of the source of the browser game, so that it needs no change. They stop with a message when such a table has moved.
