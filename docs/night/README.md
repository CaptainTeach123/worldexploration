# The new night

The plan for demon packs, gear, levels and skill trees. **Stage 1 of `plan.md`, the common ground, is built. Nothing of it changes the game yet, except that the map shows how far the dark reaches.** Read `plan.md` first: where it differs from the three designs, it wins. The two maps describe the code as it was when the designs were made. `(work)` stands for a folder of probes that is not in the repository.

## What stage 1 has left for the next

| For | Where it is |
|---|---|
| Something that can be struck | Implement `IFoe`, add it to `GameServer.AllFoes`, take it out when it is gone. Strokes, quarrels, marks and the shadow then find it. `ICreatureWorld.Announce` and `Hush` take any foe, and marks of whatever is not a great beast are told only within 60 m |
| Harm | `GameServer.Land` for blows, `Drain` for everything else. Both end in `IFoe.Suffer`. `BlowFlags.First` marks what is given once for a stroke |
| Healing somebody | `GameServer.Cure`. A test counts every other call of `Heal` |
| Numbers of a traveller | `ServerPlayer.Means`. What was learned and what is held become further arguments of `Means.Of` |
| Distance | `Depth`, with every row of section 4.1 that belongs to a step |
| The old night | `new GameServerOptions { ... }.OldNight()`. New odds and a new rest go into `Hunting.Odds` and `RestHaste`; `OldOdds` and `OldRestHaste` stay |
| Chance | `_packRandom` and `_spoilRandom`, not used yet |
| The line | Every place of section 3.3 is taken, written and read, version 8. The new fields of `EntityState` (`Ails`, `Gleam`, `Tempo`, `Reach`), of `SelfState` (`Experience`) and of `PartyMember` (`Closed`, `Chosen`) only have to be filled |

**Not made, because nothing could use or test it yet:** `PackEnd` and `HasEnded` (stage 2, with `Pack`), the methods of `Ails`, the lids of section 6 (two Professors in their shadow take 12 a second from a great beast today, and the lid of 10 would change that), the arguments `known` and `hand` of `Means.Of`. The step does not ask for `Body.Tempo`.

**Where the plan was not quite right:** along the road hallowed ground ends at 61 m and begins again at 7,130, not at 118 and 7,100. The six other borders lie within 3 m of the plan.

`FoeTests.AFightIsTheSameToTheLastBit` holds five fights recorded before stage 1. It has to stay green through all stages, unless a number of a beast, a weapon or a calling is changed on purpose.

## Approved

The plan was approved on 30 December 2026, with the recommended answers: the company keeps its level when somebody dies, and the newcomer chooses all points afresh; a Professor who can no longer heal may still use linen and food on herself and raise the fallen by hand; a fire no longer makes the night pass in under a minute; models for the demons are made only after the fights work with stand-ins.
