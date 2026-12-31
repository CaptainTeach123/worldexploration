# Clip audit

Measures clipping in the exported world: things through things, things that float or sink, faces that flicker, solids that disagree with the picture, plants in the wrong place, people and beasts without room, and what still hides the player after the cutaway. It reads only what the game reads (`Art/Meshes`, `World`), at full detail, and trusts none of the code that places things.

    pip install numpy scipy embreex pillow
    python unity/Tools/ClipAudit/audit.py                    everything, about 15 minutes on two cores
    python unity/Tools/ClipAudit/audit.py --only solids      one part: overlaps standing twins solids growth living cutaway
    python unity/Tools/ClipAudit/audit.py --pictures 30      also draws the 30 most visible cases, from 16 m and from 11 m
    python unity/Tools/ClipAudit/fit.py                      makes new solids for props, see below

The exit code is 1 when a number is above its limit in `limits.json`. Lower a limit when a number has gone down: copy `out/numbers.json` over it. Results go to `out/`: one JSON file for each part, sorted from bad to harmless, and `numbers.json`. Nothing here has to do with the Unity editor, and nothing of it says how the game looks there.

| Part | How it is measured |
|---|---|
| overlaps | Points every 5 cm on the surface of one thing, asked whether they lie inside another. Inside means that most rays out of the point leave the material more often than they enter it, so rooms and the ground under a roof do not count. The number given is the **seam**: metres of the line where the two surfaces meet that the camera sees from its best side, 16 m away at 42 degrees |
| standing | The lowest surface in each 10 cm of the base, against the terrain or the floor under it. Signs, brackets, washing and nests must touch something that they can hang from. Sinking is measured from the origin of the mesh |
| twins | Faces that look the same way, less than 3 mm apart, over more than 0.05 m², within one mesh, between two things and against the ground. The faces of one block may cover one another |
| solids | Where the middle of a body (0.34 m, 1.8 m high) can be by the rules of `CapsuleMover`, and how deep it then reaches into something visible. And how far each solid reaches past what is seen. Below 42 cm counts as feet, not as a body |
| growth | Trees and plants: roots inside things, on the track, off the ground |
| living | Room for people, clues and things to gather where they stand; what townsfolk walk through on their rounds; room for beasts |
| cutaway | 200 places, all those close by bridges, stairs, piers and saints, and those in the rooms of the shops, 8 turns of the camera, 15 points of a body, with the cut of `Shaders/NightCut.hlsl` `Shaders/NightSurface.hlsl` and `Game/Detail/SunkHouses.cs`, near the line where a house gives way both up and down. And in 96 views of the city and 96 of the rooms of the shops, pieces above a metre that the cut has left without anything to stand on. In the same views of the rooms, how much of the floor and the far walls is hidden by what stands outside. `cut.py` holds the sums and reads its numbers out of the game: change both together |

Leaves, flames, light and dust have no body here. Things that are built into one another on purpose (towers and walls, gargoyles, garlands, trees in their planters) are listed as `joined` and not counted.

`fit.py` writes `tools/unity/dressing/fitted.json`: solids round what is visible between a step and the crown of a hat. After it run `npx tsx tools/unity/dressing/rules.ts` and `npx tsx tools/unity/world.ts`, then the audit and `dotnet test`.
