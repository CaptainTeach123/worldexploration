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
- **Townsfolk vanish indoors at nightfall** without walking to a door.
- **Creature paths ignore height,** so a creature may take a steep bank that a player could not.
- **Players do not collide** with each other, townsfolk or creatures.
- **The Warden stands visible by day** if you are close when dawn breaks. This is intended, but nothing explains it.
- **Occlusion** muffles sound by line of sight only. It does not know about doorways.
- `node:sqlite` prints an experimental warning on start.

## Unity version

- **Nobody has opened the project in Unity yet.** `unity/README.md` says what was checked outside.
- **A day still lasts 45 minutes in the C# rules** (`DayCycle.Default`). The twelve-minute day in `GAME_DESIGN.md`, and hunger, oil, wood and shops that fit it, are designed and not built.
- **Light, fog and exposure are guesses.** Begin with `Game/World/SkyLook.cs`.
- **Up to seven lamps with shadows are drawn again in every frame**, with six pictures each, and the lantern and camp fires besides. This is probably the most expensive part, and has not been measured. `NightQuality.LampsWithShadows` sets the number. Together they must not need more than the 64 squares of the shadow atlas.
