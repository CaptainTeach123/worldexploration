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

**Limits are the aim and not the present state.** The audit fails today, before and after the last round of work.

| 36 runs of the quick set that exist for both states, falls and rolls left out | Before | After |
|---|---|---|
| Findings above the limits, all | 184 | 200 |
| of these weapons and lanterns | 50 | 54 |
| Weapons and lanterns: shares of frames deeper than 2 cm, added up over all findings | 2.92 | 0.83 |
| The same for arms, legs and head | 6.86 | 6.18 |
| The same for cloth | 13.09 | 12.62 |
| The same for anything in the ground | 8.02 | 8.44 |
| Sword or crossbow put away, in the soldier's coat | 10.2 cm, 31.4% | 9.7 cm, 7.8% |
| Axe put away, in the farmer's trunk | 14.4 cm, 54.6% | 14.1 cm, 2.1% |
| Lantern in the soldier's coat | 12.8 cm, 55.0% | 7.1 cm, 2.9% |
| Weapon in the soldier's trunk | 8.2 cm, 0.1% | 3.8 cm, 0.4% |
| Spear in the merchant's trunk | 11.1 cm, 1.0% | 12.4 cm, 0.5% |

With falls and rolls it is 233 before and 242 after. So clipping has become much rarer for weapons and lanterns, and not less deep everywhere. A weapon still passes through a trunk or head for a few frames, mostly in `cuts`, when one act breaks off another. Forearms in coats, the spear carrier's left upper arm (12.8 cm), hems and feet in the ground when somebody gathers, and a crate or barrel against the arms are the largest open points. The runs with a prop have nothing to be compared with.

These runs were made while the work went on. The whole quick set, repeated on the merged state with all 51 runs, has 253 findings above the limits, and no new pair of things among them.

Not covered: the smith's hammer, scabbards and straps, the second bucket and the wheels of the cart, wind, and anything that only Unity does, such as its own skinning or culling.
