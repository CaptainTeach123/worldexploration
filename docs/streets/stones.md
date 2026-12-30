# The stones of the streets

What stands, leans and lies in Main, East and West street, and how houses make way for the player. Coordinates are those of the rules: Unity's x with the sign turned, north is -z. Nothing here has been seen in Unity yet. It was drawn with `tools/unity/detail/picture.py`, measured with `unity/Tools/ClipAudit`, and its shaders were compiled with FXC.

## The cut

`NightCutaway` in `Shaders/NightSurface.hlsl`, with the sums for whole things in `Shaders/NightCut.hlsl`. `unity/Tools/ClipAudit/cut.py` does the same sums and reads the numbers out of those files. Change both together.

| What | Rule |
|---|---|
| House that shows the player or the camera its back, and stands between them (`NightSunk`) | Sinks to 0.9 m above his feet, along the whole row, under a **lid** |
| Any other house | Whole to the roof. It opens only where it hides street within 4.5 m of him (2.1 m where he looks along the front), and within 6 m of a camera that hangs inside it |
| A thing of its own: lamp, statue, cage, market stall, chain, washing, bridge | Whole, or faded as a whole. A box for its kind (`NightBoxes`) is held against the lines of sight to his body |
| Stair tower, pier, the old archway | Sinks to a stump with a cap of stone |
| Scaffold, sign, bracket, downpipe | Goes with the front that it is fixed to |
| Churches, walls, trees | As before: a hole round the line of sight |

**Which box** a thing has is written into its vertices: `tools/unity/streets/cut.ts` lists the kinds, `meshes.ts` puts the number into the upper half of the vertex alpha, and materials say `cut: -1` when they read it. The lower half is still the wind. This is the way of the shader, not the list in `Cutaway.cs`: no material was split and no object needs a script. The place comes from the object matrix, also for things that the GPU Resident Drawer draws.

**The lid** is one mesh (`Streets/lid_00`) over all houses: dark slate, with the thickness of the walls round it in worn stone. Its vertex colours say to which house each corner belongs, so each part shows only while that house has sunk. It has no shadow, and is missing over a room that the player stands in.

**The picture of the houses** (`TownWindows.cs`, second channel) now holds metres inside of a house from -1.5 to 1.5, not full and half.

| Measured | Before | Now |
|---|---|---|
| Of 200 places at eight turns, those where half of the player can be hidden, camera at 16 m | 0 | 0 |
| 88 places in the city, camera at 12 m and at 28 m | | 0 and 0. The worst: 7% of the body |
| Pieces that the cut leaves in the air, 72 views | not counted | 0 |

## The ground

- Gone: ten `wheelway`, every `mend` in the three streets, one group of `slabs`, and the red and the film in every `gutter`.
- `World/Terrain/streets.png`, made by `tools/unity/streets/ground.ts`: place across the street, wear, water, street or not. The shader of the ground gets from it larger, paler setts in the middle, moss by the kerb, two worn tracks that give out in places, pale setts before twelve doors, soot at lamps and forge, water under spouts and bridges, and none at the foot of a lamp. The crown is only in the normal: the land is as flat as it was, for feet and rules.
- Water is never darker than an albedo of 0.02, and its edges are softer.
- One long trench at (1.0, -72), filled with setts laid the wrong way. A sunk channel under each bridge.

## What was built

Kit: `tools/unity/streets/kit.ts`. Places: `tools/unity/streets/plan.ts`, which lies over the finished town with one call in `prototypes.ts`.

| Kind | Where |
|---|---|
| `span` 0 to 3 | Main at z -98.6 (flying buttress), -83.2 (covered bridge, one window lit all night), -50.8 (pointed arch with beasts), -35 (two halves that meet in a boss) |
| `span` 4 to 7 | East at x 56.2 (shrine room), 81.9 (timber that sags); West at -49.1 (battlements and saints), -80.4 (barred passage) |
| `teeth` | Portcullis, saints and chains on the archway at z -62 |
| `stair` | Five towers: (4.6, -98.5), (4.6, -50.8), (56.3, 0.3), (-63.6, 0.3), (-79.6, 0.3) |
| `pier` | Thirteen, on both rows |
| `oriel` | Seven, on houses 12, 15, 16, 31, 34, 50, 52 |
| `corner` | Saints at (5.95, -27.45), (26.45, 3.45), (39.35, 0.5), (-39.4, 0.5) |
| `ironarm`, `turret` | Iron over the pavement of the far rows, never on a shop. Two spires on the near row, seen only as shadows |

- Bridges leave 4.2 m or more over the middle of the street, and the lantern below each hangs at 3.35 m. Slender shafts carry their ends, so that they rest on something when the house of the near row has sunk. The shafts stand out of the wall by less than a hand and have no solid.
- Stairs, piers and corners have solids: `DetailSolids.cs` and `detail/solids.ts` hold the same numbers.
- An old save may hold somebody where a tower stands now. Between the tower and its house nobody could get out again, so `Rules/Physics/Wedged.cs` sets whoever wakes in a trap down beside it, at most four metres away. It works for any wall that is new, also those of the shops.
- Eight chains went, and their lights burn in lanterns under the bridges (`relit`). `WorldMap.Bare()` is as it was.
- `ORDER` in `plan.ts` keeps the mesh of everything that stays: `scene()` counts what the streets took away.

## The view along the street

Settings, "The view follows the street", **off**. `Game/Camera/StreetView.cs`: after two seconds in one street, with no beast and no turn by hand for twenty, one slow turn of at most 45 degrees, and back again in the open. Along the street both rows stand to their roofs.

## Cost

By `budget.py`, at 28 m and the worst of four turns: up to 84,000 triangles more in the picture, 70,000 more in the shadow of the sun, 12 more draws, 16 MB more of meshes. Milliseconds have not been measured. The cut reads the picture of the houses several times for each pixel of a house, in the depth pass and again in the GBuffer. That is the first thing to look at if the graphics card is slower than before.

## For whoever merges

- Rules changed (solids), so `Protocol.Version` must rise.
- `unity/README.md`, "The cutaway", and the scraps in `docs/KNOWN_ISSUES.md` tell of the old cut.
- A room of a shop: `Interior` lifts the lid over it. A shop front that is widened keeps its house in `homes` of `detail.json`, or it would never sink.
- After the merge run the exports once. `streets/ground.ts` runs after `world.ts`, which empties the folder.
