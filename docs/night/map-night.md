# Map of the night, for demon packs

Read at commit 4c8281e of . Nothing there was changed. `R/` is `unity/Assets/LongNight/Rules/`, `G/` is `unity/Assets/LongNight/Game/`, `E/` is `unity/Assets/LongNight/Editor/`, `T/` is `unity/Tests/`, `B/` is `unity/Tools/Balance/`.
The Professor's branch (`scratchpad/w-game`, uncommitted on 4c8281e) edits many of the same files, so line numbers will move there. Section 13 lists the clashes.
Marked **measured** = run by the program in `scratchpad/swarm/bench` on this PC with .NET 8. Marked **estimate** = worked out, not run. Nothing was run in Unity or in its Mono.

## 0. What matters most

1. **The server can afford it.** 60 real hounds, all awake, cost 0.2 to 0.6 ms on average of a 33 ms tick (measured). Pack minds with a shared flow field and separation cost under 0.3 ms on average (measured). CPU of the rules is not the limit.
2. **The picture is the limit.** 60 hounds as they are would add about 3.4 million triangles and 480 draws a frame (estimate), against a budget of 3 million and 1,500 for everything. Small demons need a mesh of their own of 2,000 to 3,000 triangles with one material.
3. **Blows on the wire are the second limit.** Each announced blow is 98 bytes of JSON, and the whole list is sent again whenever any mark turns. 60 bodies that only move cost 9.4 bytes each per snapshot. 60 that all strike cost 2.6 KB of JSON per snapshot (measured).
4. **Only about 15 by 13 m of ground is visible at the usual zoom** (section 11). Demons that stalk at the Hound's 18 to 24 m are never seen. Creeping has to be staged at 7 to 11 m and at the edge of lamp light, with sound for the rest.
5. **`CreatureKind` must not grow.** It is an index into trophies, omens, counsel, lore, beasts, musters and tests (section 2). Demons need a kind of their own.
6. **"The one beast awake" is an assumption in ten places** (section 3): healing, joining, resting, trade, tracks, camera, music, boss bar. Each needs an answer for packs, or the night breaks quietly.
7. **Resting by a fire stops working** if a pack is about every night: `R/Server/GameServer.Rest.cs:25` lets the hours run only while the Director is calm. The journey was balanced on that rest.

## 1. The tick

`R/Server/GameServer.cs:98` `Tick()`, 30 a second, one thread. Order:

| Line | Step | For packs |
|---|---|---|
| 103, 104 | `StepRest`, `Clock.Advance(_dayDt)` | `_dayDt` is six times `Dt` while all rest. Pack timers belonging to the night must use it, like `Director.Hurry` |
| 105, 151 | `BeginPhase(phase)` | Hook for nightfall and first light |
| 110 | `StepPlayers` | Strokes land inside (`Attack`) |
| 111 | `Director.Step()` every 15 ticks, if `_hunts` | Put the pack director beside it, at another tick of the 15 |
| 112 | `LookAtPrey` | Fills `_prey`. Reuse as it is |
| 113 | `StepBeasts` | `StepPacks` goes right after |
| 114 | `StepTelegraphs` | Lands every blow. Looks its beast up by id, see section 6 |
| 119 | `Broadcast` every 2nd tick, otherwise `TellEvents` | 15 snapshots a second |

- Ids: `R/Server/GameServer.cs:53-68` gives ids in a fixed order, and recordings compare them. **Never create demons in the constructor.** Take ids with `NextId()` (line 123) when a pack rises.
- Randomness: `_random` is compared by recordings (`T/Rules/Recorded/RunTests.cs`), `_huntRandom` (line 47) by the seeds of beast tests. Give packs a third `Rng` made from the seed in the same way.
- Settings: `R/Server/GameServerOptions.cs:17` `Hunts`. Recorded runs already play with `Hunts = false`, so they stay valid as long as packs obey it too. Behaviour tests and `B/Duel.cs:33` use `Hunts = true` with real beasts: add a second switch (for example `Packs`), so the old night can be played alone.
- Allocation: `T/Rules/Behaviour/ArchitectureTests.cs:87` demands a median of at most 64 bytes on ticks without a snapshot, for four players at night. Pack code may not allocate. Static lambdas as in `Fight` are fine.

## 2. Beasts: what they are

| Part | Where |
|---|---|
| The body, its path and its fight timers | `R/Creatures/Beast.cs:8` |
| Nature of a kind: numbers, barriers, favourites, stalk | `R/Creatures/Species.cs:14` |
| All states | `R/Creatures/Fight.cs:11`: `Rule` 19, `Seek` 28, `Stalk` 48, `Close` 51, `Act` 63, `Thrown` 66, `Reel` 69, `Bow` 74, `Turn` 84, `Wide` 100, `Leave` 119 |
| State machine, any owner type | `R/Creatures/StateMachine.cs:23`. **Generic, reuse for a pack mind and for a demon** |
| The five species | `HollowHound.cs`, `MarrowWidow.cs`, `WychwoodWarden.cs`, `BorrowedVoice.cs`, `AntleredSaint.cs` in `R/Creatures` |
| Numbers | `R/Config/Tuning.cs:89` `Hunting`, `R/Creatures/Counsel.cs:11` `Gentle` |
| What a beast may ask of the world | `R/Creatures/ICreatureWorld.cs:69`. `Announce`, `Hush`, `Report` and `Say` take a `Beast` |
| How the server answers | `R/Server/GameServer.Creatures.cs:30-48` |

**Indexed by `CreatureKind`** (`R/World/WorldTypes.cs:38`), so a new value there breaks them:
`Species.Known` `R/Creatures/Species.cs:16`; `Moves.ByBeast` `R/Creatures/Moves.cs:86`; `Omens.Table` `R/Creatures/Omens.cs:23`; `Counsel.Table` `R/Creatures/Counsel.cs:42`; trophies `R/Trophies/Trophies.cs:87`; sounds `R/Protocol/Sounds.cs:28`; `_beasts` with `_musters` in the order of the territories `R/Server/GameServer.cs:54`; `KindOf` `R/Server/GameServer.Replication.cs:174`; saves `R/Saves/SaveJson.Fates.cs:83`; tests that ask 6 or 7 moves, three manners and a journal entry of every kind (`T/Rules/Behaviour/MoveTests.cs:16`, `BeastTests.cs:141,155`).

**Advice.** A `FiendKind` and a light class `Fiend` (place, yaw, health, pack, role, act, act start, move clock, blow, status effects). `Move.Beast` (`R/Creatures/Move.cs:69`) is a `CreatureKind` used for the id prefix and the voice: either make it a name, or give demons a move table of their own that shares `MoveShape`, `Telegraph` and `Veil`. A `Beast` per demon would work in cost, but it drags in `Muster`, `Report`, `Counsel`, `SaveWorld` and trophies.

## 3. Places that believe in one beast

| Where | What it does | What packs need |
|---|---|---|
| `R/Creatures/Director.cs:44` `Awake` | The one beast | Keep for great elites. Add `IsInAFight(player)` that also asks the packs |
| `R/Server/GameServer.Food.cs:76` | In a fight a bandage works slowly | Otherwise bandages heal at once in a swarm |
| `R/Server/GameServer.Death.cs:107,116` | Newcomers wait for the end of a fight | With packs every night this could be a very long wait. Wait only for a pack that is engaged |
| `R/Server/GameServer.Death.cs:132` | At rest, 80 m from any beast | Same radius for packs would forbid it all night |
| `R/Server/GameServer.Rest.cs:25,46` | Hours run only when calm | See 0.7 |
| `R/Server/GameServer.Trade.cs:21` | Trade from afar only when no beast is awake | Decide |
| `R/Server/GameServer.Combat.cs:257` `HasHelped` | Healers count as taking part | Shared experience needs the same |
| `R/Server/GameServer.Creatures.cs:97` `IsBeastWithin` | Used by the Professor's aura and one trophy | Include engaged demons only |
| `R/Trophies/Charms.cs:234` tracks | Shows the first beast that is awake | Show the nearest pack |
| `R/Trophies/Charms.cs:302` net, `:149` thorns, `:134` laid bare | Loop over beasts, stun one | Loop over demons too |
| `G/Session/Scene/Danger.cs:11` | One beast, phase 1 to 3 | See section 10 |

**Everything that loops over `_beasts`** and so would miss demons: `R/Server/GameServer.Combat.cs:176` (strokes), `R/Server/GameServer.Things.cs:117` (quarrels), `R/Server/GameServer.Creatures.cs:85` (bell and rowan), `:97`, `:160`; `R/Server/GameServer.Combat.cs:37` (blows find their owner); `R/Server/GameServer.Replication.cs:154` (what is sent); `R/Server/GameServer.Dev.cs:23,39`; and `StepShadow` in the Professor's `GameServer.Professor.cs:169`. A small interface `IFoe` (id, place, radius, height, can be struck, take harm) over both lists would close all of them at once.

## 4. The Director, territories, omens

`R/Creatures/Director.cs`: stages None, Omens, Hunt, Away (line 13).

- `BeginPhase` 63: at dusk it draws once whether this night has a hunt (79) and when (80). `EndNight` 83 at first light, unless a fight is under way (`_isOvertime`, 67).
- `Step` 114, twice a second: who is outside a sanctuary (119), then the stage.
- `ChooseBeast` 132, `LairOfOutside` 237: the stretch of road decides which beast. Territories: `R/World/Wychwood.cs:167-175`, along the road Hound 560 to 2560, Widow 2560 to 3360, Warden 3360 to 3960, Voice 3960 to 5450, Saint 5450 to 7090. **Between the wall (118 m) and 560 m there is none.** Packs could use the same stretches for their kinds of demon.
- `GiveOmens` 138, `GiveOmen` 148, `PlaceSign` `R/Server/GameServer.Creatures.cs:221`: words, a sound and a sign on the ground. The `Omen` class (`R/Creatures/Omens.cs:7`) is free text plus cues, reusable except for its `CreatureKind`.
- `Release` 188: waits at a fire (`FireHolds`), and all night for newcomers (196).
- **`TryPlace` 215 is the spawner to copy.** 40 attempts, ahead of the walker first (`WayOf` 248), between `Hunting.Clear` + 3 and `Hunting.Far` (55, 78: `R/Config/Tuning.cs:92`), not within 56 m of anybody, only where the body can stand. For a pack: place the leader like this, then the rest within 4 to 8 m of him, each checked with `IsAnyoneWithin` and `CanStand`.
- `Hush` 61 goes to every client as `World.Hush`, and stills small animals (`R/Wild/WildLife.cs:108,240`) and music (`G/Sound/Logic/Score.cs:120`). With packs every night it would be silent for all of every night. Tie it to nearness of a pack.
- Saving: `HuntSave` 288, `R/Saves/SaveJson.Fates.cs:85,109`. Unknown fields are ignored and missing ones have defaults, so a pack field can be added. The recorded saves take out `"hunt"` before comparing, so put it inside that object.
- Odds in use: 0.6, 0.9, 1 (`R/Config/Tuning.cs:94`). "Rare great elites" is a change of this one line and of `docs/GAME_DESIGN.md`, plus `T/Rules/Behaviour/BeastTests.cs:166` and the table of journeys.

**Lengths** (`R/Config/DayCycle.cs:26`, `R/Time/Pace.cs:81`): dusk 75 s, night 285 s. The gate shuts at nightfall (`R/Server/GameServer.cs:158`) and opens at first light (160). A pack with 40 s of stalking and 60 s of fight fits two or three waves in a night. Any new length of the night belongs in `Pace.Of`, with a neutral number in `Pace.Browser` (111).

## 5. Senses, memory, choosing, movement

**What is known of players**: `Prey` (`R/Creatures/ICreatureWorld.cs:7`), filled by `LookAtPrey` `R/Server/GameServer.Creatures.cs:116`. Already there for isolating somebody: `Apart` (distance to the nearest companion on their feet), `Party`, `Health`, `Light`, `HasLamp`, `Crouched`, `Down`, `Safe`, `Yaw`, `Speed`, `IsOverlooked`, `IsDecoy`. Missing and useful: is in recovery or out of breath, is raising somebody, centre of the company.

- Sight and hearing: `R/Creatures/Senses.cs:19,30,41`. Noises from `R/Server/GameServer.Players.cs:30` (4, 13 or 24 m) and strokes, lasting 0.5 s.
- Memory with fading awareness: `R/Creatures/Senses.cs:49`. **One memory for a pack** is cheaper and is the "shared mind".
- `Beast.Sense` 188 asks for a clear line to every player on every tick. For demons do so every 6 to 10 ticks, in turns.
- Looked at: `Beast.IsWatchedBy` 185 (0.6 rad). **This is the freeze when watched.** `HollowHound.Stalk` `R/Creatures/HollowHound.cs:44` stares and stands when watched, `Shadow` 65 goes behind and to one side, `Nerve` 74 grows with isolation, wounds and running and falls near fire. All three are ready patterns for cowardly and bold packs.
- Choice of target: `Fight.Quarry` `R/Creatures/Fight.cs:177` (distance, 5 m of loyalty, wounds, `Favours`). `HollowHound.Favours` 23 is worth up to 14 m for whoever is apart.
- Orbiting a target: `Fight.KeepDistance` 266, a break into the dark and back: `Wide` 100, round a barrier: `Prowl` 257.

**Movement**: `Beast.MoveTo` `R/Creatures/Beast.cs:250`: straight, six detours (11), and after half a second of being stuck a path. `CanStand` 291 is wall, trunk, river, sanctuary.

- Path: `R/Creatures/PathFinder.cs:11`, 81 by 81 cells of 1.5 m, at most 2,600 nodes, one shared instance. Measured: 27 to 33 us when there is a way, **0.47 ms on average and up to 2.9 ms when there is none**. Forty demons stuck at a river bank could ask in the same tick, which could take about 20 ms or more. Limit searches to one or two a tick, or use the field below.
- Demons and height: paths ignore slopes (known issue). `Beast` has no fall and no jump.
- **Nothing keeps beasts apart from each other.** `KeepApart` `R/Server/GameServer.Creatures.cs:196` only pushes a beast away from players, by at most 4 m/s. Separation is new work. Players are never blocked by bodies, so a ring of demons does not hold anybody in: isolation has to come from threat, not collision.
- `IsMired` (`R/Server/GameServer.Creatures.cs:38`) and `FireNear` (`R/Server/GameServer.Things.cs:33`) go through all 214 things each time, 2.3 to 4 us, and `MoveTo` asks twice for each beast and tick. For demons ask once every few ticks, or keep a list of fires, wards and reeds.
- `SpringTripwires` 206 also goes through all things for every beast. It rings for every beast that crosses once, which suits packs.

**Tried in the bench** (`Swarm.cs`, a cost probe and no design): one mind for each pack at 5 Hz that picks whoever stands furthest from the others, a slot on a ring for each demon, one flow field for each player renewed twice a second, neighbours from a grid of 1.5 m, sight every tenth tick.

## 6. Moves, marks, landing

- A move: `R/Creatures/Move.cs:61`, times, damage, block, parry, dodge, `AtPrey`, `Lunge`, `Snuffs`. Table: `R/Creatures/Moves.cs:17`. Least warning 0.7 s (15).
- Shapes: `R/Creatures/MoveShape.cs:38`, `Covers` 108 decides a hit, `Threatens` 128 and `Reaches` 146 serve bots and clients. **Use unchanged.**
- Course of a blow: `Fight.Begin` 310, `PlayMove` 338, `TakeAim` 364 (turns until `Commit`), server `Announce` `R/Server/GameServer.Combat.cs:17`, `StepTelegraphs` 28, `Strike` 71, `Receive` 99.
- `StepTelegraphs` 37 searches `_beasts` by id and **drops a blow whose owner it does not find**. That must know demons.
- `Receive` 99: parry throws the beast (`Fight.Parried` `Fight.cs:142`), `p.Foe` is a `CreatureKind` used by the death report (`R/Server/GameServer.Death.cs:45,53`, `R/Server/DeathReport.cs:16`, `G/Interface/MomentView.cs:75`). Death by a demon needs a name there.
- A hit begins `ActionId.Stagger` every time (119). **Several demons in turn could hold somebody in a stagger until they fall.** Beasts never do that, being alone. Needs a rule, for example a moment of grace after a stagger, or only elites stagger.
- Damage of beasts is mostly 38 to 88 (the Widow's net 18). Small demons need roughly 6 to 14 and a limit on how many may strike at once.
- **Tokens.** Nothing limits simultaneous blows today. With 60 free hounds up to 44 marks lay at once (measured). Give each player two or three tokens, one more for each companion, held by the pack minds. This also keeps marks readable and the wire small.

**Player strokes** `Attack` `R/Server/GameServer.Combat.cs:168` already strike **everybody in the arc**, once per stroke (`p.Struck`). Sweeping a pack works from the start. Quarrels stop at the first body (`Fly` `R/Server/GameServer.Things.cs:97`). `Wound` 200 is the place for fire, ice and a second stroke of gear, `Species.Openness` and `IsMired` are the ready ways to weaken and slow. `Wound` also makes a noise of 30 m, which calls other packs.

`Slay` 229 saves everything, gives trophies and tells the Director. `Report` 50 with `Meet` writes the world to disk (54) and advises newcomers. **None of it may run for each demon.** Loot and experience belong into a new path, with `Muster.Includes` `Director.cs:318` as the rule for who took part (hands, or 40% of the time within 45 m).

## 7. Light, fire, wards

| Thing | Today | Where |
|---|---|---|
| Lantern | Raises `Prey.Light` to 0.7, so sight reaches further. Slows the Hound's nerve by 30%. The Saint wants it | `R/Server/GameServer.Creatures.cs:128`, `HollowHound.cs:74` |
| Camp fire | The Hound will not come within 8.5 m, leaves after 45 s, is stunned beside one | `HollowHound.cs:25,31`, `Fight.FaceDown` `Fight.cs:237-244` |
| Ring of salt, 5.5 m, 142 s | Only the Voice minds it, it can still cry over it | `BorrowedVoice.cs:37`, `R/Creatures/Beast.cs:296` |
| Rowan, bell | Answered by Warden, Voice, Saint through `Species.Answer` | `Offer` `R/Server/GameServer.Creatures.cs:82` |
| Tripwire | Rings for its owner, no harm | 206 |
| Silver | 240 s, 1.25 against 0.45 on the Hound | `HollowHound.cs:21` |
| Sanctuary | City (118 m + 2) and abbey (48 m) | `R/World/WorldMap.cs:103` |

`Species.Bars` returning a `Barrier` is the pattern for "will not cross". For packs: small demons stay outside a fire's 7 to 8 m and prowl at the edge of its light, elites douse or dare after a while (`FireHolds`). The Last-Light Shrine and other landmarks are not sanctuaries. The closed gate is not part of `IsBlocked` (`R/Physics/IPhysics.cs:30`), and only `IsSanctuary` keeps things out of the city, so keep that test in every step a demon takes, lunges and shoves too. A player just outside the wall can still be hunted against it.

## 8. Newcomers and sunrise

- First meeting: `IsGentle` (`R/Creatures/Counsel.cs:11`): 70% health, 60% harm, nobody dies. Decided by `IsUntried` `R/Server/GameServer.Teaching.cs:10`, counted by `CountMeeting` 53. Advice as `CounselEvent` from 17, 23, 35, 46. `HoldsAllNight` 70 with a fire.
- For packs: the first pack small and without an elite, counsel once, `Encounters` counted for the pack and not for each demon. Otherwise the first swarm uses up a newcomer's protection from the first great beast in one night. A second counter is safer.
- Sunrise for beasts: `Fight.Rule` `Fight.cs:21` (leaves at day if not met; 45 s of overtime if met), harm 0.75, wounds 1.3 (`Tuning.cs:104`), smoke in the view.
- Sunrise for demons: `BeginPhase(DayPhase.Day)` is **first light**, 45 s before the sun stands clear. Daylight already grows during the last 27 s of night (`R/Time/DayClock.cs:57`). So: from there they grow restless and seek shade, at `Day` they burn within 2 to 3 s, whatever they were doing. `Hush` their blows first (`R/Server/GameServer.Combat.cs:25`), or a mark lands from nobody. Evaporating should not pay like a kill.
- `T/Rules/Behaviour/DayTests.cs:111,130` and `BeastTests.cs:199` describe the old sunrise. They stay true for great beasts.

## 9. The wire

`R/Protocol/Entities.cs:17` `EntityState`, sent through `R/Network/SnapshotWire.cs`. Solo play passes objects and packs nothing (`R/Network/ServerLoop.cs:139`).

- Per thing: 1 to 3 bytes of id, 1 to 3 of flags, then differences. `Thing(...)` 220.
- Things are sent within 160 m (`R/Server/GameServer.Replication.cs:138`), townsfolk within 70. **Send demons within 60 m**, since the camera sees 13 m ahead. It also hides from altered clients where the packs wait. What must be heard from further away is an event.
- Marks are sent to everybody **wherever they are** (`DescribeTelegraphs` 104, no distance), as JSON (`R/Protocol/ServerMessageJson.cs:83`), all of them again when one changes (`SnapshotWire.cs:136`). Filter by distance, and pack them in binary by difference: about 16 bytes at the start and 5 when it turns (estimate).
- Events are JSON within 420 m (`R/Server/GameServer.Replication.cs:12`), about 100 bytes a sound. Chatter, steps and breath of demons should be made by the client from `EntityState`, as `G/Play/Stage/Actor.cs:125` does with steps.
- `Look`, `Manner`, `Target`, `Name` and `Bare` can carry pack, role, elite title and burning or frozen without a new field. Statuses may stack, so one field of flags is cleaner. The Professor's branch has taken `Field` 262144 for `Aura`, the next free one is 524288.

**Measured**, a snapshot for one of the players, 15 a second, players walking in circles, forest at 1,700 m:

| Case | 1 player: bytes, KiB/s | 4 players: bytes, KiB/s for each | Largest (all new at once) |
|---|---|---|---|
| Nobody | 87, 1.3 | 138, 2.0 | 604 |
| 40 stalk | 461, 6.8 | 516, 7.6 | 1,767 |
| 60 stalk | 646, 9.5 | 701, 10.3 | 2,343 |
| 40, of whom 5 fight | 537, 7.9 | 616, 9.0 | 1,767 |
| 60, of whom 5 fight | 728, 10.7 | 804, 11.8 | 2,343 |
| 40 all strike | 1,653, 24 + 3.4 of events | 1,933, 28 + 4.7 | 3,735 |
| 60 all strike | 2,451, 36 + 5.0 of events | 2,924, 43 + 7.0 | 4,982 |

One body in motion: 9.4 bytes a snapshot, 0.14 KiB/s. One first telling: about 29 bytes. A host with three guests and 60 demons with tokens sends about 35 KiB/s. That is no difficulty.

## 10. What the client assumes

| Where | Trouble with many |
|---|---|
| `G/Session/Scene/Targets.cs:12` `IsBeast`, `:45` `NearestBeast` | The one gate for actors, camera, music, danger. Demons need `IsFoe`, kept apart from `IsBeast` |
| `G/Play/Flow/Visit.cs:136-141,160` | `KindOf` turns anything unknown into the Hound. Camera, boss bar and danger follow the nearest |
| `G/Session/Scene/Danger.cs:39` | Any mark plus a beast in sight means a boss fight. Any mark of a demon would start boss music. Needs a second input for packs. The score has a `Hunt` piece ready (`G/Sound/Logic/Score.cs:121`) |
| `G/Play/Flow/Visit.Show.cs:62,105` | Camera leans to one beast, boss bar shows it. Use the middle of the engaged pack, and the bar only for elites and beasts |
| `G/Play/Stage/Stage.cs:20,87,160` | **`_slain` holds one id.** If two fall within the same snapshot, the first vanishes without falling. Needs a set |
| `G/Play/Stage/Stage.cs:89` | A body lies for 12 s and is fully animated. Twenty bodies would be. Shorten for demons, turn to smoke |
| `G/Play/Flow/Visit.News.cs:41` | `DeathEvent` plays "fall" for each |
| `G/Play/Flow/Visit.News.cs:59`, `Danger.cs:32` | `Slain` brings 34 s of victory music, solemn camera, a headline. Demons must not send `BeastEvent` |
| `G/Play/Effects/Feedback.cs:28,97` | Every hit holds both bodies for 45 to 135 ms, shakes and rumbles. One sweep through six demons does it six times in a frame. `Hold` takes the longest, `Shake` and `Punch` need a limit |
| `G/Play/Effects/Specks.cs:21` | Blood has 420 particles for everybody, a hit throws up to 54 |
| `G/Sound/SoundBoard.cs:12,185` | 48 voices, the oldest of a cue gives way. `Choose` sorts by priority. Demon cues need a low priority and 3 to 4 voices each |
| `G/Play/Flow/Visit.News.cs:76` | A sound without an owner is given to the nearest beast within 5 m |
| `G/Play/Effects/VeilView.cs:101,112,128` | Each mark has a decal, a material of its own and two pictures of up to 256 by 256, painted up to 30 times a second and waited for on the main thread. Written for seven at once. 10 small ones (radius 2: 128 by 128) cost about 0.6 as many texels a second as 4 large ones, and more uploads and draws. Tokens keep it there |
| `G/Session/Scene/Wilds.cs:28` | Every hit frightens animals. Good |
| `G/Session/ClientSession.cs:258`, `Remote.cs`, `DrawnPose.cs:19` | Playback for each thing, 16 kept poses. Cheap. A step over 5 m between two snapshots is drawn as a leap, so a demon may blink |

**Reusable for creeping without new art**: acts `stare` and a low `walk` in `G/Characters/Motion/Beasts/Hound.cs:54`; the hold of a look on its prey (`Gaze` 86, `lookAt` from `EntityState.Target`); `turn`, `reel`, `dead`, `bow`, `hound_snap`, `hound_pounce`, `hound_howl` in `HoundActs.cs:14`; emissive eyes with a material of their own (`E/Characters/CharacterMaterials.cs:55`); standing still while watched, from the server; sudden stops, since the server's act shows at once.

## 11. Drawing: bodies, bones, draws

**What is seen.** `G/Camera/OverheadCamera.cs:27-28`: lens 26 degrees, pitch 42, distance 12 to 28, usual 18. On level ground at 16:9, without lead or push (geometry):

| Distance | Ahead of the player | Behind | To each side at the player |
|---|---|---|---|
| 18, usual | 8.3 m | 4.9 m | 7.4 m |
| 28, furthest | 12.9 m | 7.7 m | 11.5 m |

A pack that circles at 9 to 11 m is half in the picture. More than 25 bodies in view happens only when they close in. Whoever is out of sight costs only a change of place (`G/Characters/View/CharacterView.cs:63`), except that their shadows can still fall into view, and Unity counts a renderer as visible for shadows as well (`IsSeen` 97 uses `isVisible`), so near ones are animated all the same.

**Motion, measured** (.NET 8, slope under the feet, looking at something):

| Figure | Bones | One, among 60 | 60 on one core |
|---|---|---|---|
| Hound, any gait or bite | 21 | 3.6 to 3.9 us | 0.22 to 0.24 ms |
| Warden | 22 | 12 us | 0.73 to 0.75 ms |
| Townsman | 36 | 20 to 22 us | 1.2 to 1.3 ms |
| Voice | 80 | 41 to 51 us | 2.5 to 3.1 ms |

- `unity/README.md` found Mono 3 to 4 times slower on these figures. So 60 hounds would take about 0.7 to 1 ms of core time in Unity, spread over the cores by `MotionCrew` (estimate).
- Writing bones is on the main thread: `G/Characters/View/BoneBinding.cs:48`, 60 x 21 = 1,260 bones. The README guesses 0.8 to 1.2 ms for 1,500, so about 0.7 to 1 ms (estimate). **This is the largest CPU item of the whole swarm.**
- The hound makes 104 bytes of garbage for each body and frame (measured), a closure over the ground in `Hound.cs:55` handed to `Paws` 92. At 60 bodies and 60 frames that is 0.36 MB/s. Easy to remove.
- `HoundActs.Of` `G/Characters/Motion/Beasts/HoundActs.cs:16-19` writes a shared dictionary without a lock, and `MotionCrew` calls it from several threads. With one hound it is safe. With many, two that begin a new act in the same frame can damage it. `BeastActs.Of` in `BeastTimes.cs:57` has the lock. **Fix before anything else uses the hound rig in numbers.**
- `G/Characters/Motion/Figures.cs:12` picks the rig by the name "hound". Another small quadruped with the same bone names can use `Hound` directly. Its measures (paw home, trunk boxes 147) are written in metres for the hound, so scale the whole body as children are (`CharacterView.cs:35`). `CharacterFactory.Create` 44 scales only townsfolk so far, and the only half rate and simple mode are for townsfolk too (`CharacterView.cs:60,65`).

**Triangles and draws** (counted from `avatars.json` and `E/Characters/PeopleStep.cs:54-56`, passes assumed). A hound has 14,018 triangles, no lower level of detail, two materials, casts shadows. HDRP here is deferred only (`E/Project/Settings/PipelineSetup.cs:60`): motion vectors and depth, G-buffer, two cascades of the moon make four passes. Skinned bodies are not batched by the GPU Resident Drawer.

| | Triangles a frame | Draws |
|---|---|---|
| Forest road today, without lamps (README) | 1.27 million | 135 |
| Budget | 3 million | 1,500 |
| 60 hounds as they are, all in view | + 3.4 million | + 480 |
| 60 of 2,500 triangles, one material | + 0.6 million | + 240 |
| 25 of 2,500 triangles, one material | + 0.25 million | + 100 |

On top, the player's lantern (17 m, `G/Play/Stage/Actor.cs:106`) and each fire draw every body near them again, into up to six pictures. That is the item to measure first in Unity. Small demons might throw shadows from the moon and the lantern only within 10 m.

**Two ways.** (a) Skinned, 15 to 20 bones, 2,500 triangles, eyes in the same material by a mask: fits the present system, about 1 ms of main thread for 60 (estimate). (b) Rigid parts drawn as instances like `G/Detail/Critters.cs:48`: 60 bodies of 10 parts in about 10 calls for each pass, no bones, but joints show and hit reactions, falls and the motion library are lost. The camera is 12 to 28 m away and light is poor, so (b) could serve for those beyond 15 m. Start with (a) and 40 bodies.

## 12. Server cost, measured

Whole `Tick()` with snapshots, 20 s each, real `Beast` with the Hound's own mind, in milliseconds. The PC was busy with other work, so single peaks of 1 to 7 ms also occur with nobody there.

| Case | Mean | p95 |
|---|---|---|
| No beasts, 1 or 4 players | 0.02 to 0.05 | 0.05 to 0.12 |
| 40 stalk | 0.16 to 0.32 | 0.32 to 0.71 |
| 60 stalk | 0.19 to 0.26 | 0.41 to 0.47 |
| 40 or 60, all strike | 0.19 to 0.32 | 0.43 to 0.96 |
| 40 or 60, five fight and the rest stalk (busier PC) | 0.37 to 0.74 | 0.60 to 1.56 |
| Pack probe, mind and movement only, 40 to 60, 1 player | 0.06 to 0.08 | 0.44 to 0.59 |
| Pack probe, 40 to 60, 4 players | 0.25 to 0.27 | 0.87 to 0.91 |

| One question | us |
|---|---|
| `IsBlocked`, known ground | 0.11 to 0.16 |
| `GroundHeight` | 1.1 |
| Clear line, 31 m on average | 2.5 to 2.8 |
| `IsMired`, `FireNear` | 2.3 to 4.0 |
| Path with a way, without | 27 to 33, 470 (worst 2,900) |
| Flow field round one player, 60 m each way | 690 to 720 |
| First question in a new cell of 8 m | 11, worst 1,700 |

- In Unity the server runs in Mono. For the motion code that was 3 to 4 times slower. By the same factor 60 demons would take 1 to 2 ms of 33, on a thread of their own (`R/Network/ServerLoop.cs:121`), so not from the frame. **Not measured.**
- Four fields renewed twice a second are the main cost of the probe. Coarser rings or a field only while somebody is hunted would halve it. Never build two in one tick.
- Garbage from snapshots grows from 4.4 KB a tick (4 players alone) to 25.6 (60 stalk) and 83 (60 all strike), mostly `EntityState` arrays (`R/Server/GameServer.Replication.cs:129`). Sending within 60 m helps most.

## 13. Clashes with the Professor's branch

- She changes `SnapshotWire.cs` (calling now 4 bits, `Aura` field), `Entities.cs`, `GameEvents.cs`, `GameServer.Replication.cs`, `.Creatures.cs`, `.Death.cs`, `.Players.cs`, `.Food.cs`, `Charms.cs`, `Trophies.cs`, `Sounds.cs`, saves. Build packs on top of her branch.
- `GameServer.Professor.cs:157` `StepShadow`: 2.5 health a second to **every** beast within 5 m, for a fixed 1.5 of her own. Against beasts of 950 to 1,850 health that is little. Against a dozen demons of 30 to 60 health it clears the ring in 12 to 24 s without a stroke. The dark branch of her tree makes it larger still. Balance it against packs, not against beasts.
- `Waste` 174 calls `Slay` and `Provoke`, which are only for beasts.
- `MendByAura` 138 heals at 0.8, and at 0.25 while a beast is within 45 m. With packs about, that will be nearly always at night.
- Her file reads environment variables for tuning (`GameServer.Professor.cs:10`, `Callings.cs:86`). They look temporary and must not be merged.

## 14. Bots

`B/Program.cs:16`, `B/Duel.cs:29`, `B/Fighter.cs:12`, `B/Temper.cs`. One fight of one beast with up to four bots.

- `Fighter.Step` 86 sees only the **first** beast in the list (93), and `KindOf` 319 fails with an exception on a kind that is no `CreatureKind`. `AnswerBlows` 108 already chooses the most urgent of many marks, `NearestClear` 179 only looks at one of them, so it may step into another.
- `IsBeast` 103 is `Manner != null`. Demons that send `Manner` will be taken for beasts, by the bots too.
- Wanted for packs: nearest foe and threat from all sides, retreat towards companions, a clear place among all marks, cleave when two or more are in the arc, a whole night (`Night.cs`) with several packs, and as measures: nights survived, falls, bandages used, demons slain, coins and pieces of gear for each night, time apart from the company.
- `T/Rules/Support/Wayfarer.cs:87-104` walks the whole road. It sets health to 100 on every tick and kills what `Director.Awake` shows after 45 s. With packs it would never notice them, and rest would stop working: play it with the old night, and write a second table for the new one.

## 15. Tests that decide

| Test | Keep valid by |
|---|---|
| `T/Rules/Recorded/RunTests.cs` | `Hunts = false` leaves packs out. No change of ids or of `_random` |
| `T/Rules/Behaviour/BeastTests.cs:166`, `FirstNightTests.cs`, `DayTests.cs`, `JourneyTests.cs:16` | Packs off by option. `World.Server` is in `T/Rules/Support/Bot.cs:85` |
| `ArchitectureTests.cs:16,29,87` | No engine, only `StableMath`, no `System.Random`, no garbage |
| `NetworkTests.cs:137` | Every new message and event kind must be spoken once |
| `MoveTests.cs:14,38`, `T/Play/VeilTests.cs:16`, `SoundTests.cs:76` | Run over `Moves.All`. Demon moves put there are checked for free, but need the sounds and a recovery of 0.55 s |
| `T/Motion` | Every act of the new bodies |
| New | Nothing rises within 55 m, nothing in a sanctuary, no more marks than tokens, all gone 3 s after first light, nobody dies of the first pack, same seed gives the same night |

## 16. Order of work that this map suggests

1. `IFoe` over beasts and demons in strokes, quarrels, marks, aura. No change of behaviour.
2. `Fiend`, `Pack`, `PackDirector` in the rules, with tokens and tests. Send within 60 m, marks by distance.
3. Bots for packs and the first balance, before any art.
4. Client: `IsFoe`, danger, camera, `_slain` as a set, lock in `HoundActs`. Hounds at 45% size as stand-ins, at most 12.
5. The small mesh, one material, shadows by distance. Measure 25 and 40 in Unity.
6. Loot, experience and trees on the new path of a kill, never on `Slay`.
