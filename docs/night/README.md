# The new night

The plan for demon packs, gear, levels and skill trees. **Stages 1 and 2 of `plan.md`, the common ground and the first night, are built.** Nobody has seen stage 2 in Unity yet. Read `plan.md` first: where it differs from the three designs, it wins. The two maps describe the code as it was when the designs were made. `(work)` stands for a folder of probes that is not in the repository.

## Stage 2, the first night

Packs of Riblings and Murmurs, and now and then a Reeve, hunt at night. Bodies are solid and push both ways. Touch never harms: only an announced blow that meets the body does.

**To try it in a minute:** start alone in the editor and press F3 for the measurements. F6 is nightfall, F7 calls a wave (with Shift the third, with its leader), F8 is half a minute before first light, F9 makes you whole again, and F10 calls the hound (with Shift the Warden). `docs/night/plan.md` says what each should look like.

| What | Where |
|---|---|
| Bodies that push | `Rules/Movement/Crowd.cs`, foretold by `Game/Session/Throng.cs` |
| What a kind can do | `Rules/Fiends/FiendNature.cs`, `FiendMoves.cs`, `Fiend.cs` |
| What a pack thinks, and who may strike | `PackMind.cs`, `Turns.cs`, `Weakness.cs`, `PackDirector.cs` |
| **Where a model comes in** | `Game/Characters/Motion/Fiends/FiendForms.cs`. Put a rigged model called `ribling`, `murmur`, `murmur_her` or `reeve` into `Art/Characters` and its skeleton into `rigs.json`. A Ribling needs the joints of the hound, the others those of a townsman or the Voice. Until then a blackened body stands in |
| How they move and die | `RiblingActs.cs`, `MurmurActs.cs` beside it, times in `BeastTimes.cs` |
| What the shades say | `tools/unity/taunts.txt`, then `python tools/unity/taunts.py`. A recording called `taunt_<moment>_<n>` is found by its name. Until there are any, the words are only shown |
| Whole nights between bots | `unity/Tools/Balance`, `-- night 40 walk apart press` |

**Measured, 40 nights a row, bots:** all of a careful company of four live in 100, 100, 88 and 75 of 100 nights in steps I to IV, and of a careless one in 100, 100, 78 and 40. Alone it is 100, 100, 78, 75 and 90, 92, 38, 15. A kept fire holds every small one off in steps I to III, as planned: the Snuffers of stage 3 are to bank it.

**How they part a company.** Four that lean on the one whom they want only pin them beside their friend. So while a friend is near, up to three hold that friend back and two lean on the chosen one. Two careless people were then further than 5 m apart for 7.0 of 20 seconds, against 3.4 when nobody pressed. It parts them, and does not make the night deadlier: those who press do not strike.

**The budget of the bodies.** The stand-ins have 14,018 (hound), about 8,000 (townsfolk) and 14,000 triangles (Voice), where the plan allows 2,600 for a small one. 24 of them have 788 bones, and their motion takes 0.5 to 0.9 ms on one core. The time of the graphics card is not known.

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
