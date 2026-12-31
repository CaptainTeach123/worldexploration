# Asset pipeline

| Asset | Source | Command |
|---|---|---|
| Surface and leaf textures | Baked from code, `tools/bake-textures.ts` | `npm run bake [-- name]` |
| Architecture, props, trees | Procedural kit, `apps/client/src/kit`, built in workers | none |
| Characters | Generated with Meshy from original prompts, remeshed, rigged | `npm run import-models -- <folder>` |
| Motion | Meshy animation library, on the same rig | included in the import |
| Sounds and voices | Generated with ElevenLabs from original prompts | files in `assets/audio` |
| Sound set of the Unity version | Generated with ElevenLabs from original prompts, then cut, levelled and measured by script; nobody has listened to it yet | `unity/Assets/LongNight/Art/Sound`, prompts in `CREDITS.md`, levels in `sounds.json` |

**Importer.** Reads `<name>.rig.glb` or `<name>.low.glb`, plus `anim.<clip>.glb`. It writes meshopt-compressed models with WebP textures and one `motion.json` of quantised clips, and refuses models over 25,000 triangles. Any Blender export that uses the same joint names works too.

**Texture sets.** `_c.webp` is colour with cavity shading. `_n.webp` packs the normal in RG and roughness in B.

**Motion.** `tools/import-models.ts` cuts each clip with its `CUTS` table and stores stride and gait phase, so an import must include every clip in that table. Sword, knife, axe and spear blows are not clips. They are rows of key poses in `characters/strikes.ts`, timed to the server's active window. Twenty more library clips were bought for 60 credits.

**Motion of the Unity version** uses ten more recordings from the same library, on the same rig: falls (`fallback`, `fallback2`, `knockdown`, `fallfwd`, `fallbelly`, `fallslow`), rising from the back (`getup1`), and gathering (`collect`, `pull`, `bend`). The recorded cleave (`attack`), hammer blow (`hammer`), thrust and `slam` are not played. Their hips, feet and sinking were measured, and the key poses were written after them. The other recordings of that order were looked at and left out: parries and blocks with empty raised hands, dodges that hardly move, spins that turn the back to the enemy, and reloads of a gun.

**Tools and leather of the town** are built by code in `tools/unity/gear.py`.

**Textures.** Surfaces are painted relief first in `tools/surfaces.ts`, dressed stone and hewn timber in `tools/bake-masonry.ts`, and leaves in `tools/bake-textures.ts`.

**The Hound** has no humanoid rig. `autoSkin` binds its mesh to a skeleton defined in `characters/hound.ts`, and its gaits are procedural.

**Sculpted props** (`m_*.glb`) are imported with `npm run import-models -- <folder> m_`, listed in `SCULPT` in `worldView.ts`, and drawn as one instanced mesh each.

**Sound variants.** `name2` and `name3` beside `name` are alternate takes. The engine picks between them and never repeats one twice running. Spoken lines are named `say_<npc id>_<d or n><index>` after the line they match in `npcs.ts`, and load on first use.

**Generated content.** Characters: hunter, townsman, townswoman, guard, voice, warden, hound. Props: fountain, gargoyle, knight, two market stalls, horse and cart, street clutter. Sounds: 29 effects made with `eleven_text_to_sound_v3`. Voice lines: 37 with `eleven_v4`, using Lily (Ysolde), Jeanette (Tansy), Julian (Harrow), George (Bram), Daniel and Adam Stone (gate wardens), Frederick (Oswin), William (Anselm), Allison (Hale), Alice, Callum and Edward. Check the terms of both services for your plan before a commercial release.

**Player characters.** `soldier`, `merchant`, `farmer` and `cook` were generated with Meshy from original prompts (preview, refine, remesh to 14,000 triangles, rig: 40 credits each) and imported with `tools/import-models.ts`. Their coats need the `GOWNS` entries.

**The small demons of the night** were generated with Meshy from reference pictures, at full detail, and `tools/unity/fiends.py` finishes them. It needs `ribling.reshaped.blend`, `murmur_shroud.glb`, `murmur_drowned.glb` and `crawler.glb` in `TLN_SOURCE`, which are not in the repository:

    blender --background --factory-startup --python tools/unity/fiends.py -- [name ...] [--fbx-only | --paint]

- A first Ribling was generated straight at 3,500 faces. It had lost its teeth, and its skull had become a beak. So the full model is welded (without that the skin cracks along the seams of the picture), then reduced to 14,000 triangles with more left to skull, hands and paws, and colour, relief and hollows are baked onto it. Faces and hands get more room on the picture than cloth.
- Eyes sink into dark hollows with a small cold light in them. Skin and cloth are matt: the generator's own roughness looked like wet plastic.
- Weights are warmth that spreads over the skin from the nearest bone that may hold a point (`warm` in `fiends_shape.py`). An arm is what is reached from its hand before its shoulder, so its rags belong to it and the robe beside it does not. Ribs are stiff.
- The Murmurs take the axes of their joints from the hunter, whose clips they play. `cloth.py` gives them chains for robe or skirt, cape, rags and hair.
- The same input gives the same files. `--fbx-only` keeps mesh and pictures of the run before and makes skeleton and skin again. `--paint` makes the pictures again from what was baked.

**The Professor** is the fifth calling and exists only in the Unity version. Meshy generated her from an original prompt, by way of a reference picture, on the same rig as the others, and `tools/unity/professor.py` finishes her. It needs `professor.rig.glb` and `professor.reference.png` in `TLN_SOURCE`, which like all raw exports are not in the repository, and either `pip install bpy` or Blender itself:

    blender --background --factory-startup --python tools/unity/professor.py

- `professor_shape.py` keeps the dress, apron, shawl, satchel, hat, hair, hands and boots of the generated model. It turns her over, so that the satchel hangs at the right hip and the sheath and the lantern have the left one. It makes anew what had gone wrong: the face, the spectacles, the flowers of the hat, which hung in the air, and arms that were a hand too short. It closes slits in the shawl, darns the holes that open in its back when the arms come down, takes away what lies hidden under it, gives her legs under the skirt, and lets the T-shaped arms hang as those of the others do. After `cloth.py` it ties a share of the skirt to thighs and shins (`drape`), so that it lies over a raised knee.
- `professor_paint.py` lays the surface out again and paints it. Colours come from the generated picture with the broad shades taken out, and the face from the reference picture, without its spectacles and its light. Relief is made from the fine structure of the colours, since the generator gave none. The green channel of her mask holds occlusion, from 0.52 to 1. The other characters have plain white there.
- `cloth.py` gives her eight chains for the skirt, six for the shawl, and one bone each for hat, satchel and the bundle of herbs. Kind `bag` is for things that hang on a belt.
- She has about 18,400 triangles, one mesh and one material. `rigs.json` and `avatars.json` keep her entries when `characters.py` runs without her. Run `gear.py` afterwards, which fits the strap for an axe or a crossbow.

**The Veteran** is the sixth calling and exists only in the Unity version. Meshy generated him from an original prompt, by way of a reference picture, at full detail (2.4 million faces). `tools/unity/veteran.py` finishes him. It needs `veteran.glb` in `TLN_SOURCE`, which is not in the repository, and either `pip install bpy` or Blender itself:

    blender --background --factory-startup --python tools/unity/veteran.py -- [--fbx-only | --paint]

- The full model is welded, since the skin cracks along the seams of its picture otherwise. Then launcher and grapnel are cut from it, and each part is reduced with more left to face, hand, drum and buckles: 21,000 triangles for him in the end and 1,230 for the grapnel. `veteran_shape.py` holds what was measured on the body, in the numbers of the source.
- `charts` in `veteran_shape.py` lays the surface out in about 440 pieces. Blender's own projection made thousands. Colour, metal and relief are baked from the full model onto one picture for body and grapnel. A strip along its upper edge holds plain iron and wood for what is made by the script: the bore of the barrel, an iron knuckle in the elbow, the crank, and the shank of the grapnel.
- Hollows come from an occlusion node that sees only the full model. The usual bake of occlusion also finds the small mesh, which lies in the same place, and paints black stains.
- The pose of the source is the one in which the others rest, so no arm had to be moved. The generator had fused the lining of the coat with the thighs. `cut` parts them under the coat. The coat stands open and the cut can be seen in a run, so `mend` closes the thigh and the lining with a sheet each, painted with the cloth beside it, and stops the script if an open edge is left below the belt.
- Cloth and lining lie a finger apart. When long triangles bend at different points the lining comes out through the pleats and looks like a slit. So `finer` halves them (6 cm at most, 3 cm round the elbow and under the arm), `lined` keeps the lining 12 mm behind, and `together` gives it the weights of the cloth over it.
- Iron, leather and buckles are stiff. Breastplate, belt with pouch and tabs, harness and launcher each have the same weights all over. The coat has ten chains of three bones, and `gap` in `cloth.py` leaves it open in front (`open` in `rigs.json`, `ChainInfo.Open`).
- **Bones.** The first 28 are those of all people. The bone `LeftForeArm` starts in the elbow of the harness and lies along the barrel. `LeftHand` is a point in the barrel, and the three left finger bones hold no skin. After the cloth come two more, both children of `LeftForeArm` with the axes of `Humanoid.HookArm` (+Y the way of the shot, +Z where the drum looks, +X outwards along its axle): `LeftForeArmCrank` lies on the axle a little before the drum and turns about its X axis, and `LeftForeArmMuzzle` is the socket of the grapnel. The code reads muzzle and crank from these two bones, and `Humanoid.BringsLauncher` is true for a body that has them.
- **`Gear/grapnel.lnm`** has its origin where the shaft leaves the muzzle, the claws along +Y up to 0.19 m, and its ring for the chain at y = -0.10 m. It is in metres at his size, and painted on his picture: its material is `veteran`. **`Gear/chain_piece.lnm`** is two links of plain iron along +Y. The next piece starts at y = 0.108 m.
- The same input gives the same files. Run `gear.py` afterwards for the strap of an axe, and `veteran_gear.py` for the rapier, its sheath and the launcher of a borrowed body.
