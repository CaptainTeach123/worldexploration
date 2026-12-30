# Clipping audit: people and beasts

One command measures everybody. It ends with exit code 1 when something passes `limits.json`.

    python unity/Tools/ClipAudit/People/audit.py            # everything, sampled at 60 frames a second
    python unity/Tools/ClipAudit/People/audit.py --quick    # about a third of the fights, everybody else in full
    python unity/Tools/ClipAudit/People/audit.py --only soldier+sword,crate+work --work <folder> --pictures 24

Needs .NET 8 or newer and `pip install bpy numpy numba pillow`. No Unity. On four cores the quick set takes about half an hour. After a change to `tools/unity/cloth.py` make the characters again first (`tools/unity/characters.py`, then `gear.py`).

| File | Does |
|---|---|
| `Perform/` | Compiles the game's own motion system and the real rules of movement. Players are stepped by `PlayerStep` and shown 60 times a second. `Program.cs` holds the programmes |
| `extract.py` | Reads the skinned meshes from the FBX files and the gear from `.lnm` |
| `measure.py`, `geometry.py` | Skins the mesh and asks the triangles themselves, with winding numbers and distances to the surface. The capsules of the game are never used |
| `show.py`, `draw.py` | Pictures: as large as in the game, close by, and with one colour for each part of the body |

| Programme | Plays |
|---|---|
| `travel`, `fight` | Every speed, turn, start and stop, drawn and put away. Every blow, at rest and on the move, guard, staggers and dodges |
| `cuts` | Every act followed by every other, cut off early. Much harder than play: a player who lies on the ground is made to strike a frame later |
| `life` | What everybody does without a weapon, falls and all |
| `work` | A day in the town with one thing in the hands: every act that goes with it, and the ways between. The name of the prop stands where the weapon stands in the others |
| `beast`, `uphill`, `downhill`, `steps` | Every move of a beast, and uneven ground |

What the numbers mean:

- Depth is the distance from the deepest point to the nearest surface, for a body of 1.8 m. Larger beasts are scaled to that. `limits.json` holds the deepest allowed and the share of frames that may be deeper than 2 cm.
- Clothes count as filled. A sword inside a skirt is inside, although there is air.
- What already lies inside at rest is left out, and so are hands on a grip, the first 10 cm around it, and arms under a cape. For a `load` the surroundings of both hands are left out.
- Weapons, burdens, lanterns, feet and ground are tested in every frame. Limbs and cloth are tested in every 6th to 24th frame, on 140 points for each pair.
- What lies in the ground is hidden by the ground, and shows only as a missing edge. So hems, hats and capes may go deeper there than bodies.
- `by design` in `limits.json` names beasts that grow out of the ground or sink into it.
- `feet above the ground` is only a hint: rolls, jumps and falls are in it.

**Limits are the aim and not the present state.** RESULTS

Not covered: the smith's hammer, scabbards and straps, the second bucket and the wheels of the cart, wind, and anything that only Unity does, such as its own skinning or culling.
