# Creature design

Each creature is a different problem, not a different health bar.

| | Hollow Hound | Wychwood Warden | Borrowed Voice |
|---|---|---|---|
| Archetype | Stalker | Territorial guardian | Mimic and lurker |
| Drawn by | Isolation, wounds, running | Fire and gathering on its ground | A traveller apart from companions |
| Warns with | One howl, twigs, eyes at the tree line | Groaning wood, then it turns to look | A voice where nobody should be |
| Attacks by | One committed charge, then retreat | Slow pursuit and a crushing blow | Waiting to be approached, then revealing itself |
| Held off by | Fire, a lantern (slows it), close company | Rowan laid before it, standing still, leaving | A ring of salt |
| Hurt by | Silver (1.7x). Iron does 0.28x | Axes (1.3x). Others do 0.35x | Anything, for 5 s after a hand bell. Otherwise 0.08x |
| Freezes when | You look at it | | |

**Director** (`GameServer.nightfall`): 22% of nights are quiet, and 20% are worse than usual. After a serious attack nothing else commits for 45 to 115 s, and after a kill for 200 s.

**Fair play:** nothing wakes within 55 m of a player, creatures work towards travellers in their territory but stop 38 to 78 m short until their senses take over, and no creature enters a sanctuary.

**The Voice borrows real voices.** Four of its lures are spoken by the actors of the innkeeper, the captain, the canon and Sister Hale, so players may recognise someone they left behind in the city.

## Adding one

1. Write a state table in `creatures/`. Give it a parent state that handles dawn.
2. Register senses, health and `hurt()` in `defs.ts`, and add the kind to `EntityKind`.
3. Add a territory in `world/wychwood.ts` and a visual in `client/src/characters`.
4. Add lore with at least one unreliable line, a counter-measure test, and a soak run.
