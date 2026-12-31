# The stones of the streets

What stands, leans and lies in Main, East and West street, and how houses make way for the player. Coordinates are those of the rules: Unity's x with the sign turned, north is -z. Nothing here has been seen in Unity yet. It was drawn with `tools/unity/detail/picture.py`, measured with `unity/Tools/ClipAudit`, and its shaders were compiled with FXC.

## The cut

`NightCutaway` in `Shaders/NightSurface.hlsl`, with the sums for whole things in `Shaders/NightCut.hlsl`. Which house gives way is decided in `Game/Detail/SunkHouses.cs`. `unity/Tools/ClipAudit/cut.py` does the same sums and reads the numbers out of those files. Change them together.

| What | Rule |
|---|---|
| House that shows the camera its back while he is before its front, or its front while he is behind that (`SunkHouses.cs`) | Sinks to 0.9 m above his feet, with all that hangs on it, along the whole row. It takes 0.7 s, and there is half a metre of play before it turns back, so it never stops half way. The line lies 1 m behind the front, not in the middle of the house |
| While the player is in the room of a shop: every house between the camera and that room (`HidesRoom`) | Sinks too, whichever way it faces. No hole is opened in a house that stands. Lamps, bridges, gates and other whole things between the camera and the room go as a whole (`NightBeforeRoom` in `NightCut.hlsl`) |
| Garland, chain or washing between two houses | Goes when both of them have sunk |
| Any other house | Whole to the roof. It opens only where it hides street within 4.5 m of him (2.1 m where he looks along the front), and within 6 m of a camera that hangs inside it |
| A thing of its own: lamp, statue, cage, market stall, chain, washing, tree in the city | Whole, or faded as a whole. A box for its kind (`NightBoxes`) is held against the lines of sight to his body |
| Bridge, gate of iron | In 11 pieces over Main and 9 over a side street, each closed with a sawn face (`closed` in `kit.ts`). Only the pieces in his way go (`NightGap`), with the shafts below an end when he stands behind those. A rest of less than 2.5 m on shafts alone goes too |
| Stair tower, pier, the old archway | Sinks to a stump with a cap of stone |
| Scaffold, sign, bracket, downpipe | Goes with the front that it is fixed to, by the number of that house |
| Churches, walls, trees of the woods | As before: a hole round the line of sight |

**Fading goes by time.** `Cutaway.cs` tells the shaders where player and camera were at five moments of the last quarter of a second. A thing is gone as far as those moments agree that it hides him. So nothing stays half dissolved while he stands still, and no script has to know the things.

**Which box** a thing has is written into its vertices: `tools/unity/streets/cut.ts` lists the kinds, `meshes.ts` puts the number into the upper half of the vertex alpha, and materials say `cut: -1` when they read it. The lower half is still the wind, or on a bridge its row in `NightSpans`. No material was split and no object needs a script. The place comes from the object matrix, also for things that the GPU Resident Drawer draws.

**The lid** is one mesh (`Streets/lid_00`, 54,000 triangles) over all houses. It is what is left of them: walls of single stones, some higher and some lower, and 0.4 m below their tops a floor of slate with beams, a wall with a doorway, the foot of a chimney and rubble. Its vertex colours say to which house each corner belongs. Each part comes down with the cut of its house, and lies folded away while that house stands (`NightMotion.hlsl`). The house over it still throws its shadow, so the lid gets light of its own from the sky and the sun or moon (`NightGlow`, `LN_LIT`). It throws none itself, and is missing over a room that the player stands in. By day it must be darker than the paving, or the eye goes there first: `lid`, `lidstone` and `lidwood` in `MaterialStep.Grades`. The lid of a shop whose room is open is black slate without that light, so it looks darker than its neighbours. One tone for both waits until somebody has seen them in Unity.

**The picture of the houses** (`TownWindows.cs`): green holds metres inside of a house from -1.5 to 1.5, blue the way of its front in 256ths of a turn, and alpha its number.

| Measured with ClipAudit | Before | Now |
|---|---|---|
| Of 200 places at eight turns, those where half of the player can be hidden, camera at 16 m | 0 | 0, the worst 20% |
| 230 places close by bridges, gates, stairs, piers and saints, camera at 16 m; every second one also at 12 and 28 m | not measured, one of them 73% | 0, the worst 27%, behind a stair tower |
| Pieces that the cut leaves in the air, 96 views, now also at the usual turn | | 0 |
| Rooms of the six closed shops at eight turns, camera at 18 and 26 m, 96 views: those where things outside hide more than 5% of the floor and the far walls | 33, the worst 34% | 0 |
| The same views: pieces that the cut leaves in the air | not measured, some in the rooms of baker, merchant and pawnbroker | 0 |
| Down the middle of a street at turns -45, 0 and 45: places where a bridge in the picture has vanished | 33 of about 90 | 0. On average 82 to 95% of it stands |

Near the line where a house gives way it may be up or down, and the audit asks for both.

## The ground

- Gone: ten `wheelway`, every `mend` in the three streets, one group of `slabs`, and the red and the film in every `gutter`.
- `World/Terrain/streets.png`, made by `tools/unity/streets/ground.ts`: place across the street, wear, water, street or not. The shader of the ground gets from it larger, paler setts in the middle, moss by the kerb, two worn tracks that give out in places, pale setts before twelve doors, soot at lamps and forge, water under spouts and bridges, and none at the foot of a lamp. The crown is only in the normal: the land is as flat as it was, for feet and rules.
- Water is never darker than an albedo of 0.02, and its edges are softer.
- A sunk channel under each bridge. The repaired trench at (1.0, -72) looked like a wrong tile and is gone.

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
| `gateway` | Gates of iron between two piers, at the mouths of both side streets (x 31 and -31). Each pier has a solid, and 6.4 m between them stay free |
| `corner` | Saints at (5.95, -27.45), (-5.95, -27.45), (26.45, 3.45), (39.35, 0.5), (-39.4, 0.5) |
| `ironarm`, `turret` | Iron over the pavement of the far rows, never on a shop. Two spires on the near row, seen only as shadows |

- Bridges leave 4.2 m or more over the middle of the street, and the lantern below each hangs at 3.35 m. Slender shafts carry their ends, so that they rest on something when the house of the near row has sunk. The shafts stand out of the wall by less than a hand and have no solid.
- Stairs, piers and corners have solids: `DetailSolids.cs` and `detail/solids.ts` hold the same numbers.
- An old save may hold somebody where a tower stands now. Between the tower and its house nobody could get out again, so `Rules/Physics/Wedged.cs` sets whoever wakes in a trap down beside it, at most four metres away. It works for any wall that is new, also those of the shops.
- Eight chains went, and their lights burn in lanterns under the bridges (`relit`). `WorldMap.Bare()` is as it was.
- `ORDER` in `plan.ts` keeps the mesh of everything that stays: `scene()` counts what the streets took away.

## The view along the street

Settings, "The view follows the street", **off**. `Game/Camera/StreetView.cs`: after two seconds in one street, with no beast and no turn by hand for twenty, one slow turn of at most 45 degrees, and back again in the open. Along the street both rows stand to their roofs.

## Cost

By `budget.py`, at 28 m and the worst of four turns: up to about 130,000 triangles more in the picture than before the streets were rebuilt (45,000 of them are the lid with its walls and beams), 12 to 20 more draws and about 23 MB more of meshes. With shops and life joined, `budget.py` also counts the goods and doors of the shops and a fixed allowance for people (170,000 triangles, 440,000 in the shadow of the sun, 128 draws, reckoned and not counted). Thousands of triangles in the worst places: tavern 996, square 883, East street 731, Main 704 and 692, West street 660, of 3,000. At most 542 draws of 1,500, 2,444 thousand triangles in the shadow of the sun, and 597 MB of meshes. Without people the main line had 657 in the square and 461, 399 and 352 in the streets. Milliseconds have not been measured: begin in Unity at (0, -85) and in the square by day. The cut still reads the picture of the houses several times for each pixel of a house, in the depth pass and again in the GBuffer, though the question whether a house sinks is now a number and not a sum. That is the first thing to look at if the graphics card is slower than before.

## Joined with shops and life

- `NightShopCut` stands after the line `float lift` of `NightCutaway` and gets `NightTowards().xy`. In the house whose room is lifted it takes back whatever sinks or fades there, and no lid lies over that house. `cut.py` does the same sums (`Room`), so the audit also looks into the shops.
- Signs and awnings of shops go with their house, their posts and lines of flags as a whole (`cut.ts`). Door leaves and flaps, which the game hangs, carry the kind of a sign. Goods are cut as the house in which they lie.
- The piers and bays that touch the front of a shop stay: piers stand where two houses meet, and bays begin at 3.15 m.
- `streets/ground.ts` runs after `world.ts`, which empties the folder.
- The pictures of the first builders were drawn from the opposite side: `picture.py` took its turn for the way to the camera. What they call -45 is seen in the game at 135. The audit measures both, and the tool now turns as the game does.
