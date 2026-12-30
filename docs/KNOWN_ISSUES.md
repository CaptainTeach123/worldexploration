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

- **Nobody has opened the project in Unity yet.** `unity/README.md` says what was checked outside.
- **Light, fog and exposure are guesses.** Begin with `tools/unity/detail/day.ts`.
- **Up to seven lamps with shadows are drawn again in every frame**, with six pictures each, and the lantern and camp fires besides. This is probably the most expensive part, and has not been measured. `NightQuality.LampsWithShadows` sets the number. Together they must not need more than the 64 squares of the shadow atlas.
- **What townsfolk do with their hands and what they carry is not drawn yet,** and neither are the hand cart and the smaller size of children. The rules send all of it.
- **The new lines of townsfolk have no recordings,** so they are read and not heard.
- **Townsfolk do not flee,** shelter from a storm, or react to a fallen traveller in the street.
- **Open doors cannot be entered.** Eighteen houses show a room behind an open door, and the whole house is still one solid. Nothing tells the player so.
- **Doors and shutters stand before the meshes and are not part of them.** The leaf swings outwards, the shutters that belong to the mesh never move, and only windows on the ground floor are closed, so that the town keeps its lights. To do better, `meshes.ts` would have to leave out of each house and write as meshes of their own: the planked door with its ironwork (`door()` in `apps/client/src/kit/house.ts`, with the dark board behind it), each leaf of the shutters (the loop at the end of `casement()`) with its hinge, and of each stall what lies on the counter.
- **An open door hits nobody.** It is a picture, and people walk through its edge if they come from the side.
- **Rooms behind panes are guessed.** The shader places floors by the usual storey height, so in grand houses a floor can lie up to 0.7 m too low.
