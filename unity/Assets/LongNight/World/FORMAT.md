# Exported files

Everything in `World/` and `Art/` is made by `tools/unity/` from the browser game and is never edited by hand. This page is enough to write an importer. `tools/unity/lnm.py` and `tools/unity/check.py` read every file back by these rules.

Nothing here has been opened in Unity. The files were checked with separate readers and by drawing them with Blender.

## Conventions

- Metres, +Y up, left-handed. All positions, turns, normals and triangles in these files are **already in Unity space**, so an importer changes nothing. The exception is FBX, which Unity converts by itself (see Characters).
- `yaw` is in degrees about +Y, as in `Quaternion.Euler(0, yaw, 0)`. The front of every object faces its own +Z. North, the way to the abbey, is -Z.
- Numbers in binary files are little-endian. "Deflate" means a raw deflate stream without a header, as `System.IO.Compression.DeflateStream` reads it.
- Colours are linear, 1 meaning full, unless they come from a picture.

## Terrain

`World/world.json`, key `terrain`: `tile` 512 m, `columns` 5, `rows` 13, `origin` [-1280, -5632]. Tile (column, row) covers x from `origin[0] + column * tile` and z from `origin[1] + row * tile`.

`Terrain/way_{column}_{row}.png`: 8 bits for each metre, for the tiles in `road.tiles` of `world.json`. (value / 255 - 0.5) x 16 is the distance in metres from the middle of the road, with a sign for the side.

| File | Content |
|---|---|
| `Terrain/height_{column}_{row:00}.bytes` | 513 x 513 unsigned 16-bit numbers. Sample (i, j) is number `j * 513 + i` and lies at x = tile start + i, z = tile start + j. Height in metres = `heightBase + value / 65535 * heightSpan`. So `terrainData.size = (512, heightSpan, 512)`, the terrain stands at y = `heightBase`, and `SetHeights(0, 0, h)` takes `h[j, i] = value / 65535`. Neighbouring tiles share their edge exactly |
| `Terrain/ground_{column}_{row:00}.png` | 512 x 512 RGBA, one texel for each metre, linear (sRGB off, no alpha dilation). Loaded as a `Texture2D`, `GetPixel(i, j)` belongs to x = tile start + i + 0.5, z = tile start + j + 0.5. In the file itself the first line is therefore the largest z |

Channels of the ground picture: **R** worn track or mud, **G** leaf litter, **B** paving, **A** share of open sky (occlusion by walls and trees, 1 in the open). They are weights to blend with, not shares that add up to 1. `Art/materials.json`, key `terrain`, lists the layers from bottom to top (grass, litter, mud, cobble, rock) with the metres that one repeat covers and the weights between which each layer fades in. Rock fades in as the y of the surface normal falls from 0.86 to 0.70. For a Unity splat map, blend from the bottom up: each layer takes its share of what is left.

The road is part of the terrain. The abbey, the city and the river bed are flat or carved in the heights already.

## Meshes: `.lnm`

One file holds one prototype with all its levels of detail. Origin: on the ground, in the middle of the object. FBX would have needed several hundred megabytes for the same buildings.

```
4 bytes   "LNM1"
uint32    size of the data after inflating
rest      deflate stream
```

Inflated data:

```
uint32    length of the header in bytes
header    UTF-8 JSON
arrays    for each level of detail in turn, without gaps:
          px py pz  nu nv  tu tv    7 arrays of uint16, `vertices` long
          r g b a                   4 arrays of uint8,  `vertices` long
          index                     1 array  of uint32, `indices` long
```

Each array is **delta coded and split into planes**. For an array of n numbers of w bytes, plane 0 (n bytes) holds the lowest byte of every number, plane 1 the next, and so on. Put the bytes together, then every number is the sum of itself and all before it, modulo 2^(8w):

```csharp
static uint[] ReadArray(byte[] d, ref int at, int n, int width) {
    var v = new uint[n]; uint sum = 0, mask = width == 4 ? 0xFFFFFFFF : (1u << (8 * width)) - 1;
    for (int i = 0; i < n; i++) {
        uint x = 0;
        for (int b = 0; b < width; b++) x |= (uint)d[at + n * b + i] << (8 * b);
        v[i] = sum = unchecked(sum + x) & mask;
    }
    at += n * width; return v;
}
```

Header: `name`, `boundsMin`, `boundsSize`, `colorMax`, `marks` (named points, such as `chimney`, each with `position`), and `lods`. Each level has `vertices`, `indices` and `parts`. Each part becomes one submesh: `material`, `vertexStart`, `vertexCount`, `indexStart`, `indexCount`, `uvMin`, `uvSize`. Indices count from the first vertex of the level. Levels above 65,535 vertices need `IndexFormat.UInt32`.

| Value | Decoding |
|---|---|
| Position | `boundsMin + (px, py, pz) / 65535 * boundsSize` |
| Normal | Octahedral. `u = nu / 65535 * 2 - 1`, `v` alike, `z = 1 - abs(u) - abs(v)`, `t = max(-z, 0)`. Then `x = u + (u >= 0 ? -t : t)`, `y = v + (v >= 0 ? -t : t)`, and normalise |
| UV | `uvMin + (tu, tv) / 65535 * uvSize`, with the values of the part that the vertex belongs to |
| Colour | Linear. `(r / 255)^2 * colorMax`, up to 4. It multiplies the base colour, and holds tint, wear, moss and the grime near the ground |
| Alpha | `a / 255`: how far the wind moves this vertex, 0 at the root and 1 at the tip |

Triangles are wound clockwise seen from the front, as Unity expects. Tangents are not stored: call `RecalculateTangents()`. Do not recalculate normals, since foliage carries the normals of its crown.

UVs are in **metres** for materials with `uvInMetres`, so their tiling is `1 / tile`. All others go from 0 to 1 across the picture, with v = 0 at the bottom.

**Building materials must stay single-sided.** Roofs sag through their own underside, and beams have no back. Seen from behind these faces must vanish.

`Art/Meshes/catalog.json` lists all prototypes: `name`, `group`, `file`, `kind`, `size`, `centre`, `materials`, and for each level its counts and `until`, the distance in metres at which the next level (or nothing) takes over in the browser game on its highest setting.

| Group | Content |
|---|---|
| `Buildings` | Houses, three churches, forge, cottage, gatehouse, city wall, towers, archways, bridge and the portcullis. No two houses are alike, so all 87 that stand are here |
| `Props` | Street furniture, graves, ruins, wagons. Common kinds are cut down to 2 to 12 individuals that repeat (table `INDIVIDUALS` in `tools/unity/prototypes.ts`) |
| `Dressing` | Statues, coffins, carts, shrines, railings, terraces and paving, made by `tools/unity/dressing`. Drawn as `Props` are |
| `Detail` | What people left behind, trade signs, washing, and the parts of small animals. See `docs/DETAIL_CATALOGUE.md` |
| `Trees` | Four levels each. `tints` colour leaves only. Wood takes the brightness `0.4 + 0.2 * (r + g + b)` |
| `Undergrowth` | Plants, sticks, stones and leaves on the ground |
| `Things` | `fire`, `ward` (ring of salt at its true radius), `tripwire`, `bolt`, `clue_*`, and `gather_<item>_*` |
| `Gear` | Weapons with the grip at the origin and the point along +Y. The lantern hangs down from its ring |
| `Sculpts` | Fountain, gargoyle, knight, horse and cart, two market stalls. Each has its own texture set |

## Materials and textures

`Art/materials.json` names every material in the meshes. Paths are relative to `Art/`.

| `kind` | Meaning |
|---|---|
| `surface` | HDRP Lit with base, normal, mask and height. `tile` is the repeat in metres. `metallic` is the highest metallic value (remap the mask to 0..`metallic`), and `roughness` scales `1 - smoothness`. `moss`, `porous` (how much rain darkens it) and `puddles` are strengths for weather. `hideRepeat` asks for a second, shifted reading |
| `foliage` | Alpha in the base picture, `alphaCutoff`, double-sided with the normal mode **None**: both sides are lit by the normals of the file, which follow the crown and not the card. "Flip" or "Mirror" would leave half the leaves black. Light passes through. `sway` is the reach of the wind in metres, multiplied by vertex alpha |
| `glass` | Vertex red is how brightly the room behind is lit. `pane` has no picture: diamond panes, five across a metre |
| `plain`, `unlit` | One colour, times vertex colour where `vertexColour` is set |
| `beam` | Shaft of light behind a church window. May be left out in favour of HDRP volumetrics |
| `sculpt`, `character` | A picture set of its own, 0..1 |

`castShadows` false marks relief that lies on a wall. `block` and `board` equal `dressed` and `hewn` apart from that.

| Picture | Content |
|---|---|
| `*_base` | sRGB. Tones and grading are already in it. Foliage has coverage in alpha |
| `*_normal.jpg` | Tangent space, OpenGL convention with **+Y up**, which is what Unity expects. Leave "Flip Green Channel" off. Import as Normal Map |
| `*_mask.png` | HDRP mask map, linear: R metallic, G occlusion, B detail mask, A smoothness. For people B is 0 on skin and 1 on cloth |
| `*_height.jpg` | Linear grey, white is high |
| `noise.png` | Linear, 256 x 256, repeats. R and G are soft noise, B is fine. The browser shaders use it for moss, puddles and wind |

`dyes.factors` are six colours for townsfolk, `dyes.choice` says who wears which, and `people` says which model each `look` and calling uses.

## Placements

`placements.json`: for each object `mesh` (name in the catalogue), `kind`, `position`, `yaw`, uniform `scale`, `id` (as in the browser game), `seed`, and where they exist `lean` (x and z of the normal of the ground, where y is 1, for small things that lie on a slope: turn by `yaw` first, then tilt), `label` (a sign) and `shape` (the numbers it was built from).

`colliders.json`: `colliders`, each with `placement` (index into placements) and either `type` "box" with `centre`, full `size` and `yaw`, or `type` "cylinder", upright, with `centre`, `radius` and full `height`. These are the shapes that the server uses. Most props have several, made to fit the mesh by `unity/Tools/ClipAudit/fit.py`. The height of a placement can be up to half a metre below that of its solids, where a thing was seated on a slope. Upper floors lean out over them. `gate` is the closed portcullis, which is only solid while it is down. `trees` gives a cylinder for each kind of tree: `radius` times the scale of the tree, and `centreY` above its position. `heightScales` says whether height and centre scale as well. Saplings have none.

`instances.json` with `trees.bytes`: 28 bytes for each tree or rock, sorted by terrain tile. `tiles` gives `first` and `count`.

```
float32 x, y, z      float32 yaw (degrees)
float32 scale        for x and z
float32 scaleY
uint16  mesh         index into trees.meshes
uint16  tint         index into `tints` of that mesh in the catalogue
```

`marks.json`: stains, leaves and papers for decal projectors. `picture` counts through the atlas named in `materials.json` under `marks`, row by row from the top left, `across` in a row. `position` is on the ground, `yaw` turns the picture, whose top points along +Z, and `size` is its width and length in metres.

`Undergrowth/plants_{tile}.bytes`: a deflate stream for each tile, which inflates to 14 bytes for each of its `count` plants. The arrays follow one another, each `count` long, with plain numbers (no deltas):

```
uint16 x             tile start + x / 65535 * 512
uint16 y             heightBase + y / 65535 * heightSpan
uint16 z             tile start + z / 65535 * 512
uint16 yaw           yaw / 65535 * 360 degrees
uint16 scale         scale / 1000
int8   slopeX        the ground normal is (slopeX / 100, 1, slopeZ / 100), normalised
int8   slopeZ        turn by yaw first, then tilt from +Y to that normal
uint8  mesh          index into undergrowth.meshes
uint8  tint          index into `tints` of that mesh
```

Tall plants reach 40 m from the road or the edge of a place, and litter reaches 22 m. Further out nothing is listed, although the browser game grows plants wherever the player goes. Fill the rest with terrain details if it shows.

## Lights and places

`lights.json`: `kind` (lamp, torch, candle, forge), `position`, linear `color`, `intensity` in candela of the browser game, `radius` at which it ends, `flicker` (share of the brightness that wavers) and `always`. Lights without `always` burn only from dusk to dawn. `flames` are open fires in braziers.

`world.json` also holds:

- `spawn`, `city`, `abbey`, and `gate`: the portcullis moves from 0 to `raised` metres above `position`, at `raiseSpeed` and `dropSpeed`.
- `river`: water at height `y`, `width` metres across. `points` are [x, z] along its middle from low to high x. `bridge` is a flat floor at `position`, which lies above the terrain.
- `road`: points every `spacing` metres from the city to the abbey. `roadDistance` elsewhere is the distance along it.
- `places`, `territories` (creature and radius), `clues`, `gather` (`only` names the calling that sees it), and `people` with name, `look`, shop, `roam` radius, `indoors` at night, `voice` and lines.

## The day

`day.json` holds the look of a day. `moments`: `name`, `phase` (dawn, day, dusk or night) and `at`, the share of that phase that has passed. Lux for `sunLux` and `moonLux`, nits for `skyNits`, EV at ISO 100 for `ev`, linear colours with a brightness near 1. `fogMetres` is the mean free path at the ground. `sun` and `moon` give the path over the sky: `rise`, `set`, `azimuth` from north over east, the greatest height `top`, and `fade`, the height below which the light dies away. `windows` and `lamps` say when the first and the last are lit and put out. `Game/Day/Curve/DayCurve.cs` shows how to read between the moments.

## The detail

`detail.json`:

- `walls`: marks on walls. `picture` counts through the atlas `wallMarks` of `materials.json` from the upper left. The wall faces the way of `yaw`, `position` is the middle and `size` is width and height.
- `living`: what moves by itself. `kind` is smoke, drip, moth, eddy (leaves), candle, runnel or fly. For drips `size` is the height of the fall.
- `rooms`: lights of rooms behind open doors, in the same units as `lights.json`.
- `homes`: every house, with `id` as in the rules, footprint, `label` of its sign, and `open`, the kind of room behind a door that stands open.

Things that stand or hang still are ordinary `placements`, in the mesh group `Detail`. A material whose `sway` is below 0 swings the whole mesh about its origin, which lies at the hinge, by that many radians in a full wind. `flow` marks water that runs.

## Characters

`Art/Characters/*.fbx`: one skinned mesh under a node named `Armature`, at true size in metres. FBX is right-handed and the characters face +Z in the file, so Unity turns them over on import, as with any FBX. Import with scale factor 1 and "Convert Units" on, and do not bake axis conversion. Every node has scale 1 and the root has no rotation. Normals are in the file. `Editor/Characters/CharacterRules.cs` sets all of this.

Players are `soldier`, `merchant`, `farmer`, `cook` and `professor`. Townsfolk are `townsman`, `townswoman` and `guard`. Beasts are `hound`, `marrow`, `warden`, `voice` and `saint`. Small demons are `ribling`, `murmur_shroud`, `murmur_drowned` and `crawler`. Their files hold three skinned meshes in place of one, `<name>`, `<name>_1` and `<name>_2`, each coarser than the one before, on the same bones and with the same pictures. `<name>_body_glow.png` says what glows. `hunter` is the body on which the clips were recorded.

Material names match `Art/materials.json`. The files carry no texture paths. All characters need double-sided materials.

| File | Read by | Content |
|---|---|---|
| `rigs.json` | The motion system | For each character its height, every joint at rest in Unity space (name, parent, position, rotation x y z w), the outline of the body, the length of its soles, and the chains of its clothes. For small demons also `hull`, the outermost points of the skin in the frame of each joint: joint, x, y, z |
| `motion.bytes` | The motion system | All clips: rotations as 16-bit numbers, and hips in heights of the hips at rest. `Motion/Data/Clip.cs` describes the bytes |
| `avatars.json` | The editor | Bone names of a humanoid avatar and a T-pose, for clips from elsewhere |
| `motion.json` | Nobody in the game | What was measured in the clips |
| `unity/Reference/Motion/*.fbx` | Nobody in the game | The same clips for an animation program. They lie outside `Assets`, so that Unity does not import them |

The first 22 joints of every person are the same, in the same order, and the clips drive those. Behind them come joints that `tools/unity/cloth.py` adds: `…HandFingers`, `…HandTips` and `…HandThumb` close a hand, and the chains of coats, capes, hair, sleeves and hats swing by themselves. Bones of cloth stand upright at rest. `loop` is the place of a chain in its ring. `stiff`, `drag` and `heavy` are the character of the cloth.

Bones are named by their source, where `Spine02` is the lowest: Spine02, Spine01, Spine are Spine, Chest, UpperChest.

`motion.json` holds for walks and runs a `gait`. `speed` is the ground speed at which a planted foot stands still, in **hip heights per second**: multiply by the y of `Hips`. `heading` is the direction of travel in radians from straight ahead, positive to the right. The left foot lands at 0 and lifts at `leftOff`, and the right foot lands at `rightOn` and lifts at `rightOff`, as shares of the cycle. A value above 1 has passed into the next cycle. Its tables of grips and strikes are those of the browser game, and Unity uses its own.

## Making the files again

See "Making the art and world files" in `unity/README.md`.
