# Clipping audit: people and beasts

    python unity/Tools/ClipAudit/People/audit.py            # everything, sampled at 60 frames a second
    python unity/Tools/ClipAudit/People/audit.py --quick    # about a third of the runs
    python unity/Tools/ClipAudit/People/audit.py --only soldier+sword,marrow --work <folder> --pictures 24

It ends with exit code 1 when something passes `limits.json`. Needs .NET 8 or newer and `pip install bpy numpy numba pillow`. No Unity.

| File | Does |
|---|---|
| `Perform/` | Compiles the game's own motion system and the real rules of movement. Players are stepped by `PlayerStep` and shown 60 times a second. `Program.cs` holds the programmes: travel, fight, cuts (every act followed by every other), life, beast, slopes and steps |
| `extract.py` | Reads the skinned meshes from the FBX files and the gear from `.lnm` |
| `measure.py`, `geometry.py` | Skins the mesh and asks the triangles themselves, with winding numbers and distances to the surface. The capsules of the game are never used |
| `show.py`, `draw.py` | Pictures: as large as in the game, close by, and with one colour for each part of the body |

What the numbers mean:

- Depth is the distance from the deepest point to the nearest surface, for a body of 1.8 m. Larger beasts are scaled to that. `limits.json` holds the deepest allowed and the share of frames that may be deeper than 2 cm.
- Clothes count as filled. A sword inside a skirt is inside, although there is air.
- What already lies inside at rest is left out, and so are hands on a grip, the first 10 cm around it, and arms under a cape.
- Weapons, lanterns, feet and ground are tested in every frame. Limbs and cloth are tested in every 6th to 24th frame, on 140 points for each pair.
- `by design` in `limits.json` names beasts that grow out of the ground or sink into it.
- `feet above the ground` is only a hint: rolls, jumps and falls are in it.

Not covered: the smith's hammer, wind, and anything that only Unity does, such as its own skinning or culling.

After a change to `tools/unity/cloth.py`, make the characters again first (`tools/unity/characters.py`).
