# Known issues

- **Untested on a physical GPU.** Frame rate, driver quirks and phone memory use are unknown.
- **Distant trees cast no shadows** beyond the near detail range of 20 to 64 m.
- **On low and medium, shadows end at a hard edge** 34 to 44 m from the player.
- **Fountain water does not move.**
- **Players pass through one another and through creatures.** `stepBody` may read only static collision.
- **The sword at the hip has no scabbard,** and small overlaps remain when rolling.
- **Trees and buildings switch detail abruptly.**
- **Daylight puddles can look like black ink, and the river is grainy at dusk.**
- **A forest material can output a non-finite pixel on WebGPU.** It is hidden by the limit in `nocturneRenderer.ts`. Which material does it is not known.
- **Rain and snow fall through roofs** other than churches, because shelter is known only there.
- **Snow does not gather on people, sculpted props or cloth.**
- **Snow covers ground instantly at the snow line.** Footprints are not left.
- **Only Gothic churches, the ruined chapel, the cottage and the smithy can be entered.** The tavern and other houses are exteriors.
- **Carrying the injured** and **mounts** are not implemented.
- **Townsfolk vanish indoors at nightfall** without walking to a door. In the Unity version they use doors.
- **Creature paths ignore height,** so a creature may take a steep bank that a player could not.
- **Players do not collide** with each other, townsfolk or creatures.
- **The Warden stands visible by day** if you are close when dawn breaks. This is intended, but nothing explains it.
- **Occlusion** muffles sound by line of sight only. It does not know about doorways.
- `node:sqlite` prints an experimental warning on start.

## Unity version

- **The packs have not been seen in Unity.** Their motion, and whole hunts at the camera of the game, were looked at in still pictures of our own renderer, and their minds in plans from above. Darkness, eyes, smoke, ash, sounds, music and words on the screen are untried, and so is the cost on the graphics card.
- **The demons have borrowed voices, and their leader a borrowed body.** A Reeve is the Voice with a staff. Riblings and Murmurs have their own bodies, and still the voices of others. The taunts are recorded but for the four of the Veteran, and no person has listened to all of them.
- **The push of a pack is not foretold to the inch.** Over a slow line that loses packets, nine of ten answers of the server move the player by less than 22 cm, and a single one by up to 70 cm.

- **A corner of the hem of a shade goes into the ground** by up to 14 cm for a moment in some falls. Everything else of its skin stays above, or within 7 cm.
- **A dodge goes through small demons on purpose,** so for a moment one is seen inside the player.
- **Shades in the deep of the river are under water,** as the player is. Only the marks of their blows are seen well there.
- **The Veteran has not been seen in Unity.** His body, his fencing and his launcher were looked at in still pictures of our own renderer. The chain, its sparks, the hook in flight, his sounds and the words on the screen are untried.
- **The chain of the Veteran has not been seen in Unity.** It is one skinned mesh with a bone for each piece of two links. How the pieces lie was tested and drawn in still pictures of our own renderer. For a borrowed body `Chains` still draws a plain grapnel.
- **His claws brush the cross of the hilt** by two centimetres for a frame or two when he gets up from one knee. Otherwise neither launcher nor claws were found in the weapon at his hip, and no blade goes through the iron while he winds.
- **In a hard run the front edges of his coat crumple,** and there cloth and lining still pass through each other in small folds.
- **The lamp at the belt of the Veteran lies on his thigh in a lunge** and swings ahead when he stops, because the raised leg pushes it up.
- **The drum of the launcher does not turn.** The crank does, with his fist on it.
- **Whoever starts to sprint in the very moment in which a stagger ends** throws one leg ahead within a twentieth of a second. That is so for everybody, and only without a weapon has it been measured.
- **A blow that strikes the Veteran off his chain cannot be foretold.** At 200 ms he has seen himself fly up to three metres further, and is set back once.
- **What the Veteran says and is told has no recordings.** Six lines are missing, and four of the taunts.

- **The circles of the dark on the map have not been seen in Unity.** They were drawn in a web browser from the same triangles. At the smallest zoom some of their names find no room and are left out.
- **Only walked through so far.** Fights, beasts, trade and company have not been played in Unity. `unity/README.md` says what was checked outside.
- **Scraps of what is cut away hang in the air:** the rags of a chain across a street, half a lantern, the edge of a crown.
- **Light, fog and exposure were tuned from a few pictures only.** `tools/unity/detail/picture.py` still has another tone curve and more light from the sky than the game (`Atmosphere.cs`).
- **The lantern and camp fires still draw their shadows in every frame,** six pictures each, because they move or stand among people who do. The street lamps no longer do.
- **The new lines of townsfolk have no recordings,** so they are read and not heard.
- **Townsfolk do not flee,** shelter from a storm, or react to a fallen traveller in the street.
- **Open doors cannot be entered.** Eighteen houses show a room behind an open door, and the whole house is still one solid. Nothing tells the player so.
- **Doors and shutters stand before the meshes and are not part of them.** The leaf swings outwards, the shutters that belong to the mesh never move, and only windows on the ground floor are closed, so that the town keeps its lights. To do better, `meshes.ts` would have to leave out of each house and write as meshes of their own: the planked door with its ironwork (`door()` in `apps/client/src/kit/house.ts`, with the dark board behind it), each leaf of the shutters (the loop at the end of `casement()`) with its hinge, and of each stall what lies on the counter.
- **An open door hits nobody.** It is a picture, and people walk through its edge if they come from the side.
- **Rooms behind panes are guessed.** The shader places floors by the usual storey height, so in grand houses a floor can lie up to 0.7 m too low.
- **Small clipping that remains,** measured by `unity/Tools/ClipAudit`: 2 pairs of things through one another with 1.2 m of seam, 7 things that hang in the air by at most 7 cm, 5 that sink too far, wing tips of 16 statues and a few awnings and antlers that a head can touch, arches under the bridge where only a swimmer could come, and 180 solids that reach 15 to 37 cm past what is seen, half of them barricades, posts and house fronts.
- **Twenty plants have their root in the edge of a thing.**
- **About 110 square metres of masonry share a plane within a fifth of a millimetre,** over all houses together, and may flicker there.
- **A puddle or wet paving can burn out to white** when the camera looks straight against the noon sun or the moon, for example north of the toll bridge at 3.5 minutes.
- **The passage under the city gate is dark,** and a tent that stands before the player is cut open with a hard edge.
- **Crowns of trees cost overdraw.** Among the Nine Reproaches leaves would cover the picture about 22 times over. HDRP tests them in the depth pass and shades them once, but nobody has measured it.
- **People still clip.** The audit in `unity/Tools/ClipAudit/People` fails: 253 findings above its limits, most of them where one act is cut off by another, and some in cuts that the rules never allow. Weapons and lanterns are inside a body far more rarely than before, but a weapon can still pass through a trunk or head for a few frames when one act breaks off another. Forearms sink into coats, and the spear carrier's left upper arm into the chest.
- **The new motion has only been seen in still pictures** from our own renderer, never moving and never in Unity. The cost on the main thread is an estimate.
- **The maps have not been seen in Unity.** Their pieces are the game's own, but the page around them was only drawn in a web browser. Mouse, keys and gamepad on the page are untried.
- **Names on the map page may be missing at a small size.** One that would lie across another is hidden until the map is enlarged. Its sign stays.
- **The mark on the ground is part of the interface.** It lies over walls and people, and keeps to level ground on a slope.
- **Deep in the woods the way is only a direction.** Further than 52 m from the road nobody searches round trees, so the dots may cross them. Within 48 m the guide searches again and finds a real way, or tries again every 8 m where the wood is too dense. The river is never crossed except by the bridge.
- **The way to Widow Aske's cottage ends at its door,** because the gap between the things in it is narrower than what the search allows.
- **The map shows people where they live and work,** not where they are. Captain Ysolde may be on her way home while the mark still points at her post.
- **The page of the pack has not been seen in Unity.** It was drawn in a web browser from the same style sheet. How the focus goes from slot to slot is left to UI Toolkit. Laying out the belt with mouse, Enter and gamepad A, and a mouse that lies still while the shelves scroll, were put right from the code alone and should be tried first.
- **The pack took the last free pair of buttons but one on a gamepad:** left shoulder and Start. `docs/night/plan.md` 3.4 wanted it for the craft page, which now needs another way, for example a leaf of the journal.
- **The figures in the pack are pictures.** They do not show the weapon in the hand, and have to be rendered again when a body changes. The script for it is not in the repository.
