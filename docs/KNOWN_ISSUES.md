# Known issues

- **Untested on a physical GPU.** Frame rate, driver quirks and phone memory use are unknown.
- **Shadows end at a hard edge** 34 to 64 m from the player, depending on preset. Cascades would fix it.
- **Only Gothic churches, the ruined chapel, the cottage and the smithy can be entered.** The tavern and other houses are exteriors.
- **Carrying the injured** and **mounts** are not implemented.
- **Townsfolk vanish indoors at nightfall** without walking to a door.
- **Creature paths ignore height,** so a creature may take a steep bank that a player could not.
- **Players do not collide** with each other, townsfolk or creatures.
- **The Warden stands visible by day** if you are close when dawn breaks. This is intended, but nothing explains it.
- **Occlusion** muffles sound by line of sight only. It does not know about doorways.
- **Pale paving at dusk** when seen at a shallow angle. Improved by `MatteStandardMaterial`, not eliminated.
- `node:sqlite` prints an experimental warning on start.
