# The Long Night in Unity

A rebuild of the game for Windows PC in Unity 6 (6000.3 LTS or newer) with the High Definition Render Pipeline. The browser version in `apps/` and `packages/` stays playable and is the reference for how the game behaves.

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
