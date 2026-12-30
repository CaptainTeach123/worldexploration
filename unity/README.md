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

## The game itself

Open `Assets/LongNight/Built/Scenes/World.unity` and press Play, or choose `Long Night > Play`. Any scene with a world in it gets the game by itself (`GameRoot.Appear`): camera, interface, sound and characters are made at the start and nothing has to be placed. Without the built world or characters, blocks and capsules stand in and the console says so.

**None of this has been opened in Unity yet.** It compiles against 6000.3.31f1. What was checked outside:

| Part | Checked |
|---|---|
| Prediction, interpolation, joining, death and return, saves | `dotnet test unity/Tests/Play`, against the real server, also over TCP |
| Marks on the ground | Every move of every beast: what is painted is what the server strikes, at thousands of points and moments |
| Keys, sounds, ambience, score | The same tests: no key twice, every sound of the server and every layer has a cue, music changes on the bar |
| Look of marks and effect pictures | Painted with the game's own code and looked at |
| Layout of the interface | Drawn in a web browser from `Night.uss`. UI Toolkit may break lines elsewhere |
| Feel, loudness, rumble, DLSS, particles, light of lanterns and fires, the mixing desk | Not seen or heard |

| Folder | Holds |
|---|---|
| `Game/Contracts` | Interfaces between the parts |
| `Game/Session` | No engine: prediction, playback, saves in the user's folder, keys, aiming, surroundings, danger |
| `Game/Play/Flow` | `GameRoot` (title, opening, playing, leaving), `Visit` (one visit to a world), settings, stand-ins |
| `Game/Play/Stage` | Everybody and everything that the server tells of |
| `Game/Play/Effects` | Marks of coming blows, blood, trails, particles, what pain does to the picture |
| `Game/Camera`, `Game/Interface` | The view from above. Pages and signs, made in code and styled in `Resources/LongNight/Interface/Night.uss` |
| `Game/Sound` | `Logic` decides without the engine, the rest plays |
| `Editor/Play` | Build steps 520 to 560: sounds and mixing desk, effect materials, list of small things |

**Characters.** `ICharacterFactory` may be a component in the scene, or a class with a static `Load()` or an empty constructor. `kind` is the name of the entity ("player", "npc", "hound"). `look` is the calling of a player or the number of a townsperson. `act` is the server's name: "light1", "heavy", "dodge", "down", a move such as "hound_pounce", and "dead" for a beast that has just been slain. The player's own body also has "gather", "kneel", "revive" and "cook". It is empty for standing and walking.

**Sounds.** Files lie in `Art/Sound` as `<cue>_<n>.ogg` or `.wav`, and recorded lines in `Voice`. After adding some, choose `Long Night > Gather Sounds`.

- `tools/unity/cues.txt` and `music.txt` say what each should sound like. `python3 tools/unity/cue-list.py <file>` makes an order from them.
- `Game/Sound/Resources/LongNight/cues.txt` holds level, reach, spread and priority of each cue. Change it here to mix the game.
- `LayerTable`, `Interpreter`, `BeastVoices` and `Footsteps` say which cues are played together for what happens.
- The mixing desk is made through classes that Unity does not publish. If a version refuses, the game mixes in code.

**Company.** "Open your world" listens on TCP port 7777, and the note at the start names the addresses. Over the internet the host has to forward that port or share a VPN.

**Numbers to turn first:** `Hold` in `Feedback.cs` (how long a blow stops both bodies), `OverheadCamera` (distance, lead, shake), `Brightness` in `Glow.cs`, `VeilPainter` (how strongly marks shine).

## The rules assembly

`Assets/LongNight/Rules` holds the whole headless game, ported from `packages/shared` and `packages/game`. Start with `Server/GameServer.cs`: make a `WorldMap` and a `GameServer`, call `Connect` with an `IClientLink`, pass messages to the connection it returns, and call `Tick` 30 times a second from one thread.

- **Space.** Everything inside keeps the browser version's coordinates. `Maths/UnitySpace.cs` is the only conversion. Files from the exporter are in Unity space already, so do not convert those again.
- **Physics** is behind `IPhysics`. `PlainPhysics` needs no engine. The server and every client must use the same one, or prediction will disagree.
- **Mathematics.** Use `StableMath` for sine, cosine, arctangent, exponential and length. `System.Math` gives other last digits on other systems, and each machine builds the world for itself. A test enforces this.
- **Language.** C# 9 and .NET Standard 2.1. The test project compiles the library with those settings.

Run the tests with .NET 8 or newer:

    dotnet test unity/Tests/Rules

`Tests/Rules/Fixtures` holds recordings of the browser version. After a change there, make them again and commit the result:

    npx tsx tools/unity/record-rules.ts

| Compared | Tolerance |
|---|---|
| Random numbers, mathematics, tables, prices, terrain, trees, solids, message checks | None |
| Whole nights, town, trade, cooking and expedition: all state every tenth tick | None. Both sides use the same simple physics for these runs |
| Messages and saves of those runs | 1e-9 |
| Movement through the real physics (Rapier) | 0.35 m after 8 s in open country, 0.8 m among walls, 0.1 m in height. Two exceptions: the bridge rail, where Rapier loses a third of its speed, and one fall down a cliff |
| The whole road on foot | 2% in time |
| Rays | 5 mm |

## Making the art and world files

`tools/unity/export.sh <folder of raw exports>` makes everything in `World` and `Art` again, in about 20 minutes. It needs Node, and Python with `pip install bpy numpy pillow ufbx`. `World/FORMAT.md` describes the files.

| Script | Makes |
|---|---|
| `meshes.ts` | `Art/Meshes`: buildings, props, trees, plants, weapons and sculpted props |
| `world.ts` | `World`: terrain, placements, trees, undergrowth, colliders, lights, stains, places, people |
| `dressing/` | What the plague left: kit, plan, decals, flowers, and `Rules/World/Dressing.Table.cs` |
| `motion.ts`, then `characters.py` | `Art/Characters`: people, the hound and their motion as FBX |
| `textures.ts`, then `materials.ts` | `Art/Textures` and `Art/materials.json` |
| `check.py` | Nothing. Reads every file back and fails when something is wrong |
| `preview.py` | Pictures of the exported files, to be looked at after every change |

The raw exports are not in the repository: `<name>.rig.glb`, `anim.<clip>.glb`, `hound.low.glb` and `props/<name>.low.glb`, as for `npm run import-models`. `world.ts` and `materials.ts` work without them. The exporters read private tables out of the source of the browser game, so that it needs no change. They stop with a message when such a table has moved.

## The project and the world

**Open it.** Unity 6000.3 LTS (written against 6000.3.31f1) with Windows Build Support. On the first opening the project imports for some minutes and then builds itself. `Long Night > Build Everything` in the menu bar does the same again from the start, and `Long Night > Continue the Build` goes on after an error. The console names the step and what to do. Everything that is made lies in `Assets/LongNight/Built`, which is not in the repository.

**None of this has been opened in Unity yet.** What was checked, and how:

| Part | Checked |
|---|---|
| C# | Compiles against the managed assemblies and package sources of 6000.3.31f1 |
| Shaders | `Surface` and `Ground` compile with DXC, all raster passes and three of the ray tracing passes. Unity itself uses FXC for the raster passes, which can be stricter |
| Importers | `dotnet test unity/Tests/World` reads every mesh, tile, tree, plant and placement with the code that Unity runs |
| Dressing | `dotnet test unity/Tests/Rules`: same solids in picture and rules, streets, road, clues and gathering places stay free |
| Look | Drawn in Blender from the same files with `preview.py above`. Fog, puddles, decals on uneven ground, wind, rain and the grade exist only in Unity and have not been seen |

**Build steps.** Any static method with `[BuildStep(order, "title")]` from `LongNight.Editor.Build` takes part. Steps run in slices, so the editor stays alive, and finished ones are kept in `Library/LongNight.build.json`. Raise `Version` when a step makes something new.

| Folder | Holds |
|---|---|
| `Editor/Project` | The build itself, player settings, one HDRP asset for each quality level |
| `Editor/World` | Importer for `.lnm`, texture rules, materials, prefabs, library and scene of the world |
| `Game/World` | `NightWorld` (the `IWorldView`): land, trees, plants, lamps, sky, mist, rain, cutaway, marks |
| `Shaders` | `NightSurface.hlsl` holds weather, moss, glass and the cutaway. `Generated` is HDRP's Lit shader with calls to it |

**Shaders follow the package.** `Editor/World/HdrpTemplate.cs` copies Lit.shader, LitData.hlsl and LitProperties.hlsl of the installed HDRP and adds a few lines. The step "Shaders" does so again when the package differs, and says so when it no longer fits. To make the copies outside Unity: `LONG_NIGHT_HDRP=<package folder> LONG_NIGHT_WRITE=1 dotnet test unity/Tests/World`.

**Quality levels** (`NightQuality.Set`): Low, Medium, High and Ray traced. High is meant for an RTX 3080 at 1440p: DLSS Quality, shadows of 4096 texels, eight lamps with shadows. Where DLSS is missing, HDRP falls back to STP. Ray traced adds reflections and bounced light and needs Direct3D 12.

**Numbers to turn first** if the picture is too dark, too bright or too foggy: `Game/World/SkyLook.cs` (light, exposure, fog and grade for night, dusk and day), `Brightness` in `LampField.cs`, `Grades` in `MaterialStep.cs`.

**Dressing.** `tools/unity/dressing/plan.ts` lays about 800 solid things and 3,000 flat ones over the world of the browser game, which it does not change. After an edit: `npx tsx tools/unity/meshes.ts dressing`, `world.ts`, `dressing/rules.ts`, then both test projects. `new WorldMap()` is the dressed world. `WorldMap.Bare()` is the one that the recordings were made in.
