# Known issues

- **Untested on a physical GPU.** Frame rate, driver quirks and phone memory use are unknown.
- **Distant trees cast no shadows** beyond the near detail range of 20 to 64 m.
- **On low and medium, shadows end at a hard edge** 34 to 44 m from the player.
- **Fountain water does not move.**
- **Only Gothic churches, the ruined chapel, the cottage and the smithy can be entered.** The tavern and other houses are exteriors.
- **Carrying the injured** and **mounts** are not implemented.
- **Townsfolk vanish indoors at nightfall** without walking to a door.
- **Creature paths ignore height,** so a creature may take a steep bank that a player could not.
- **Players do not collide** with each other, townsfolk or creatures.
- **The Warden stands visible by day** if you are close when dawn breaks. This is intended, but nothing explains it.
- **Occlusion** muffles sound by line of sight only. It does not know about doorways.
- `node:sqlite` prints an experimental warning on start.
