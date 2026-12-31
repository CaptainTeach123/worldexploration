# The new night

The plan for demon packs, gear, levels and skill trees. **Stages 1 and 2 of `plan.md`, the common ground and the first night, are built.** The Riblings and Murmurs have bodies of their own now. Nobody has seen stage 2 in Unity yet. Read `plan.md` first: where it differs from the three designs, it wins. The two maps describe the code as it was when the designs were made. `(work)` stands for a folder of probes that is not in the repository.

## Stage 2, the first night

Packs of Riblings and Murmurs, and now and then a Reeve, hunt at night. Bodies are solid and push both ways. Touch never harms: only an announced blow that meets the body does.

**To try it in a minute:** start alone in the editor. **F2 puts you on the road,** 600 m out, in the second step of the depth, by day or night, and F2 again brings you back into the city. It works without F3, and only alone. Then press F3 for the measurements and the other keys: F6 is nightfall, F7 calls a wave (with Shift the third, with its leader), F4 calls a swarm of 12 and at each press twice as many (with Shift it sends all of them away), F8 is half a minute before first light, F9 makes you whole again, and F10 calls the hound (with Shift the Warden). `docs/night/plan.md` says what each should look like.

| What | Where |
|---|---|
| Bodies that push | `Rules/Movement/Crowd.cs`, foretold by `Game/Session/Throng.cs` |
| What a kind can do | `Rules/Fiends/FiendNature.cs`, `FiendMoves.cs`, `Fiend.cs` |
| What a pack thinks, and who may strike | `PackMind.cs`, `Turns.cs`, `Weakness.cs`, `PackDirector.cs` |
| **Where a model comes in** | `Game/Characters/Motion/Fiends/FiendForms.cs`. `ribling` is drawn at 0.62 of the size at which it is modelled, `murmur_shroud` and `murmur_drowned` at true size, one or the other by the id. The Reeve still wears the Voice, blackened: a rigged model called `reeve` in `Art/Characters`, with the joints of the Voice in `rigs.json`, takes its place |
| How they move and die | `RiblingActs.cs`, `MurmurActs.cs` beside it, times in `BeastTimes.cs` |
| What the shades say | `tools/unity/taunts.txt`, then `python tools/unity/taunts.py`. Each has a recording in `Art/Sound/Voice` with the same name, listed in `sounds.json`; a new line is only shown until it has one, and `SoundTests` says which are missing: at present the four of the Veteran |
| Whole nights between bots | `unity/Tools/Balance`, `-- night 40 walk apart press` |

**Measured, 40 nights a row, bots, since demons are spent after a blow:** all of a careful company of four live in 100, 100, 90 and 70 of 100 nights in steps I to IV, and of a careless one in 100, 100, 70 and 42. A soldier alone, careful and careless, in 100, 100, 78, 88 and 98, 98, 40, 38. Alone and careful, a cook in 100, 100, 65, 30, a farmer in 98, 98, 70, 60, and a Professor in 98, 100, 50, 12. Give or take 7. Alone in the middle of the river in step IV a careful one loses 60 to 120 health in a night and is slain in about one of eight. This is with hunters who go in first when they are badly hurt. A kept fire holds every small one off in steps I to III, as planned: the Snuffers of stage 3 are to bank it.

**The Veteran beside the soldier,** bots, with his hook, in steps I to IV: 40 nights a row in I and II, 160 in III and IV, give or take 7 and 4. All live in so many of 100 nights:

| | Careful, I to IV | Careless, I to IV |
|---|---|---|
| Soldier alone | 100, 100, 78, 78 | 100, 100, 44, 32 |
| Veteran alone | 100, 100, 83, 81 | 95, 98, 47, 31 |
| A second soldier with a soldier, a cook and a Professor | 98, 100, 90, 88 | 100, 100, 79, 36 |
| A Veteran in his place | 100, 100, 91, 81 | 100, 100, 78, 31 |

So among packs he is worth a soldier and no more: he bears more and slays fewer (4.4 in a night of step III against 6.2). Against great beasts, alone and careful, he wins 47 of 100 fights where a soldier wins 71, and practised 82 against 92. Nothing was changed in his numbers. `-- night 160 step3 step4 soldier veteran` and `-- 60 alone practised soldier veteran` measure it again.

**His hook and the demons.** One that has just struck is fetched and keeps its turn, so nobody else strikes sooner for it. A shade that has gone out is missed, and one that is only just going is held. One that lies thrown is dragged as it lies. A shade that wades is drawn out of the river, and nobody is drawn into it. A Reeve comes two metres. With up to 200 about, it takes the one at which it was shot, on the server and on his own screen.

**How they part a company.** Four that lean on the one whom they want only pin them beside their friend. So while a friend is near, up to three hold that friend back and two lean on the chosen one. Two careless people were then further than 5 m apart for 7.0 of 20 seconds, against 3.4 when nobody pressed. It parts them, and does not make the night deadlier: those who press do not strike.

**Struck where they lie.** Whoever is thrown lies there for four fifths of the time. Until then blows only shove it: it neither staggers nor is thrown again. It dies, and burns, from the ground (`RiblingActs.FromTheGround`, `Humanoid.Shudder`). A Ribling falls away from the side of the blow and ends on its flank, its back or its belly. The plan has its ribs spring open: that needs bones for the ribs, which the model does not have, and is not made. A shade has seven falls, and the number behind `dead_` says which of them it is, so two that follow one another never fall alike (`FiendShow.DeathOf`).

**Silence.** A pack that is ready lets the last word of a shade end before it falls silent. In the middle of a fight with another pack the silence is not shown: the music goes on and the eyes stay lit, though the pack still stands for those 1.2 seconds. Clients are told when a rush ends in whatever way, and when a pack is gone, slain to the last or not.

**The look of the bodies.** Murmurs are half smoke: the dark of the Professor's shadow (`_Shadow` in `NightSurface.hlsl`), at its full strength and without a place. So all of a kind share one material, and nothing is told to it in any frame. Their eyes, and those of the Riblings, glow in the picture and in two small balls that sit in it. In death, in a blink and in the silence before a rush both go out.

**The budget of the bodies.** Each has three levels, of about 13,500, 5,000 and 1,700 triangles. By default a Ribling is drawn with 5,000 and a Murmur with 14,000. From 31 demons on everybody counts as smaller and the nearer half moves at full rate, and from 71 on all of them move in every second frame.

## How many can there be?

**`swarm`** is a command for developers: `new DevMessage("swarm", 48)`, `swarm|48` for a script, F4 in the editor. It works only where the game runs in the editor, alone. It takes the place of whatever is about, begins the night when it is day, leads out to the road whoever stands on hallowed ground, and calls 1 to 200 demons in packs of twelve, all at one player. They do not tire and do not flee. Only the first two packs strike and lean, the others wait behind them in rings. `god` keeps the player alive, `peace` sends them away. A night of its own still never has more than 24.

Measured outside Unity, with .NET 8 on an i9-12900KF, in milliseconds. The server works 30 times a second, everything else in every frame:

| Demons | Server, one tick | Of it bodies | Motion, one core | Motion, 8 threads | Session | Bones |
|---|---|---|---|---|---|---|
| 6 | 0.07 | 0.01 | 0.1 | 0.06 | 0.01 | 250 |
| 12 | 0.10 | 0.01 | 0.2 | 0.12 | 0.03 | 581 |
| 24 | 0.21 | 0.05 | 0.6 | 0.16 | 0.03 | 1,220 |
| 48 | 0.20 | 0.04 | 1.1 | 0.23 | 0.04 | 2,440 |
| 96 | 0.21 | 0.04 | 2.1 | 0.43 | 0.10 | 4,880 |
| 120 | 0.23 | 0.06 | 2.5 | 0.53 | 0.08 | 6,100 |

99 of 100 ticks of the server take less than 1 ms, and the slowest of 1,200 took 10. In the motion nothing is thrown away for the garbage collector, and in the session about 200 bytes a frame.

- **On the server nothing dominates.** Even 120 take a hundredth of its time. Only the first two packs do much, so more of them hardly cost more.
- **For the player the Murmurs dominate,** with 80% of the motion: they have cloth, rags and hair on about 95 bones, a Ribling has 22. The motion runs on all cores. What cannot is writing the bones into Unity, on the main thread. At about 0.65 microseconds for a bone that `unity/README.md` estimates, 24 demons take 0.8 ms, 48 take 1.6, and 96 take 3.2, halved by the rule above to 1.6. Mono is about twice as slow as .NET 8.
- **A demon that has struck can be struck.** It stands for 1.1 to 1.45 s after its blow, and is then spent for another 1.5 s, a Reeve for 1.1 (`Fiend.Drag`): for 60% of that it stands, and then it drags itself along at 0.6 of its creeping pace. Its head hangs from the end of the blow until it is itself again. It leans on nobody and strikes nobody, and the pack gives its place among those who lean to a rested one. A parry, a cut or a throw after its blow never wakes it sooner (`Fiend.Tire`). It keeps its turn for 1.6 s after landing (`Turns.Keeps`). All of it is multiplied by the pause of the depth, down to 0.7.
- **In steps I and II one strikes at a time.** `Depth` gives one turn there, to whoever stands alone too. With two they struck in pairs, 0.7 s apart, and nobody could answer the first. A leader waits only for the gap between two landings and for nobody's turn, and while he strikes and is spent the small ones hold back. Somebody alone now has at least 2.2 s from one landing to the next, and gets about 24 blows a minute instead of 40. Bots who guard, parry or dodge and then strike back get in two light strokes before the next blow in 93 to 100 of 100 cases alone, and in 75 to 98 with four, where a leader may strike in between; a heavy one in 99 to 100 and in 90 to 100. That is with sword, knife and axe. From step III on they strike in pairs again, and it is 18 to 62 and 30 to 69. `SpentTests` holds all this.
- **Seen in Unity** (editor, RTX 3080, 1920x1080, quality High, forest road at night, alone, while other programs used a quarter to a half of the processor). The packs called one after another, no cap on the frames:

  | Demons | Pictures a second | Main thread, ms | Graphics card, ms | Slowest of 100, ms |
  |---|---|---|---|---|
  | 0 | 144 to 149 | 5.3 to 5.6 | 4.9 to 5.2 | 8.6 |
  | 12 | 116 to 124 | 6.3 to 6.9 | 5.3 | 11.9 |
  | 24 | 99 to 105 | 7.8 to 8.4 | 5.3 | 15.1 |
  | 48 | 95 | 8.7 | 5.3 to 5.9 | 15.2 |
  | 96 | 87 to 92 | 9.0 to 9.6 | 5.4 | 15.5 |
  | 200 | 74 to 82 | 10.3 to 11.2 | 5.6 | 19.6 |

  There is no cliff. The main thread is the limit and not the graphics card, which was guessed wrongly here before. Four players and weaker computers have not been measured.

`dotnet run -c Release --project unity/Tools/Balance -- swarm` and `dotnet run -c Release --project unity/Tests/Motion/Strips -- --swarm` measure it again, and `ASwarmCostsTheSessionLittle` in `ThrongTests` the session.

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
