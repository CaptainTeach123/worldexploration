# The new night: one plan over three designs

> **Sections 10, 11 and 12 at the end were added by the user later and win over everything before them:** being struck and dying, who the small demons are, and bodies that push and are pushed.

Read this first, then `design-swarm.md` (S), `design-loot.md` (L) and `design-growth.md` (G). **Where this page differs, this page wins.** Whatever it does not mention stands as designed. `R/`, `S/`, `G/`, `T/`, `B/` are the paths used there.

**How sure things are**
- *Checked in the source*: read in `w-game` (commit a70e451) or `w-map` on 30 December.
- *Probe*: played by `plan-check/`, a copy of the swarm's `sim` with other numbers, 100 to 300 fights a cell. Its players are crude bots with a plain sword. Stalking, lures, hooks as a team, light, fire, morale, skills and single qualities are not in it. A grown company is only "so much more harm, so much more health".
- *Sum*: worked out by script (`plan-check/drops.py`, `pace.py`).
- Nothing here has run in the game or in Unity. **Every balance number has to be confirmed by the bots of stage 4.**

---

## 1. What was wrong, most important first

| # | Found | Evidence | Now |
|---|---|---|---|
| 1 | **Growth and gear cancel the distance.** A level 12 company with ordinary gear won *every* fight in the furthest step | Probe: 100% for 1, 2 and 4, second and third wave | Steps III and IV much harder (section 4). A grown company wins about nine in ten there, level 6 about half, a beginner nearly never |
| 2 | **Far packs were less aggressive, not more.** Hunters fell from 60 to 35%, opportunists rose from 10 to 40% and never strike a healthy lone traveller (0.12 against a threshold of 0.32) | S 5.2, 5.3 | Mixture turned round, no pack may only watch (section 5) |
| 3 | **Near packs were too simple and too few.** Healer and tired were read from III, a push from II. Alone in I came 3, 4 or 5 bodies and never an elite | S 2.2, 3.3 | All signs from I, more bodies in I and II, a push from I |
| 4 | **The Professor's shadow takes 6 a second now, not 2.5.** All three designs count with 2.5, and the ready `Means.cs` would make *More Mouths* a loss (6 to 3.25) | Checked: `Healing.ShadowHarm = 6`, with the reason beside it | Two numbers, by rank (section 6.3) |
| 5 | **Keys clash.** The call wanted Y and LB+A, the craft page K and LB+View | Checked: Y is the Professor's spell, N her herb, LB+A the way out, LB+View the map | Call **L**, LB + left stick press. Craft page **K**, LB + Start |
| 6 | **Wire places clash.** `Reach` and `Tempo` both on 4194304. The three new numbers in two different orders | L 13.2, G 10 | One table (section 3.3) |
| 7 | **A leader could die of one stroke.** Riposte, skills, openness, frozen and strength multiplied to over 700 harm | Sum from L 2, 3, G 3 | One lid on the whole product (section 6.1) |
| 8 | **Small demons could be kept from ever striking.** Eight means take back a blow, each with a rest of its own | L 3, 4, G 4 | One rest for all of them (section 6.2) |
| 9 | **Splitting up paid.** Four who stand 45 m apart each got a whole wave of experience, and could then meet and share four lots of spoils | S 4.3 with G 2.1, L 7.2 | Shares by the size of the whole company (section 7.1) |
| 10 | **Shooting from safety.** From the abbey, across a border, over salt or a fire, a crossbow could clear packs that may not come | S 2.1, 4.5, 8.2 | Section 7.2 |
| 11 | **Coin from new characters.** Each brings 35 to 120 coin, can hand it over and die. *The Executor* pays for it, and the forge gives coin a use | Checked: `Give` passes coin, `Die` lets the player join again at once | Section 7.2 |
| 12 | **"Low in level" had no meaning,** because the company shares one level | G 2.5 | `Frail` in place of `Young`, from step I |
| 13 | **More turns do not punish whoever stands alone.** This was the first screw to turn in S 13.3 | Probe: + 2, + 3, + 4 turns gave the same falls (IV: 0.63, 0.66, 0.64 behind, 0.43 close; III: no difference) | Isolation comes from hooks, blows that shove, the cut path and from being struck from behind. They are built first and tested first (stage 3) |
| 14 | *Hold the Gate* calls four demons to a soldier who never has more than two turns | G 4 with S 6 | While he holds he has 4 turns, taken from those of the others |
| 15 | Step II had two leaders, though the second (Sexton) exists only from III | S 3.1, 3.3 | One leader in I and II |

Claims about the code that no longer hold: the numbers read from the environment are **gone**, so drop that task. The Professor's work is committed. `WorldMap` is **not safe for several threads** (it threw in my probe), so `Depth` may touch nothing of it but fixed numbers.
Claims that I checked and that hold: three tests count all items (`TableTests`, `MessageTests`, `StateHash`), `HoundActs` writes a shared dictionary without a lock, `Stage._slain` holds one id, `NumberCount` is 24, `Boons` has two bits, `Wound` wins back for each body.

---

## 2. Danger by distance

**What counts:** Gravehaven and Saint Veyr's Abbey, nothing else. They are the only sanctuaries in the rules (`WorldMap.IsSanctuary`). Camps, chapel, cottage and shrine do not count.

**Measure:** straight over the land to the nearer of the two, less its radius: `min(|(x, z)| - 120, |(x, z) - Abbey| - 48)`, never below 0. So walking into the wood counts like walking along the road. On foot it is 0 to 13% further on nearly all of the road (*worked out over the land every 250 m*), so no search is needed, and it can be drawn as two circles.

| Step | Name | Out | Metres along the road | Known places |
|---|---|---|---|---|
| 0 | Hallowed ground | 0 | to 118, from 7,100 | City, abbey |
| I | The Bells' Reach | to 340 | 118 to 440, 6,740 to 7,100 | Last-Light Shrine |
| II | The Thin Dark | to 1,300 | 440 to 2,125, 5,280 to 6,740 | Cottage, broken wagon |
| III | The Deep Dark | to 1,900 | 2,125 to 2,960, 4,110 to 5,280 | Chapel, caravan |
| IV | The Forsaken Miles | beyond (2,300 on the road, 2,650 at most) | 2,960 to 4,110 | Toll bridge, Nine Reproaches |

**Why IV may be so hard on a first journey.** Its road is 1,150 m, under six minutes at a walk. Dawn, day and dusk last 7:15. Whoever camps at its edge and leaves at first light is through before dark. That is the question of the game: where will you be when the sun sets? The player has to be told, by the mile cross at 2,960 and 4,110 (*"Nobody has slept beyond this stone and written of it."*), by a line of counsel on first entering III, and on the map.

**Signs in the world:** S 2.4, with one change. The mile crosses are made by the client from `Depth`, without an id and without a solid. A thing of the server would shift the ids that recordings compare. Reading one is answered by the client.

**Level and distance.** No health, harm, time, turn or thought may read the level. The only thing that may is one or two more bodies in old ground (S 2.3), and they add nothing to experience or spoils.

---

## 3. Shared names and contracts

### 3.1 Names

| Use | Not |
|---|---|
| `Depth.StepAt(x, z)` 0 to 4, `Depth.Metres(x, z)`, `Depth.Of(step)` gives `DepthNumbers`, `Depth.NameOf(step)`, `Depth.Borders`. Static and pure, in `R/World/Depth.cs` | step, danger, stretch for the same thing. *Stretch* stays the part of the road of a named piece |
| `FoeRank { Small, Elite, Great }`. In words: small one, leader, great beast | |
| `IFoe.Suffer(harm, by, stagger, how)` the only way to lose health. `Land` (strokes) and `Drain` (without a blow) call it | `Waste`, `Wound` from outside |
| `IFoe.Break(by)` takes back an announced blow and the turn, and answers whether it did | `Hush`, `Stun` for demons |
| `IFoe.Shove(dx, dz, metres)` | `Push` |
| `Ails.Light, Cool, Nail(seconds), Frighten, Limp, Show, Barb`, `Ails.Pace` | states set by a node or piece itself |
| `Means.Of(calling, level, known, hand)`, `Means.MayHeal`, `Cure(by, to, health)` | `CanBeMendedByOwn` |
| `Prey.Frail` | `Prey.Level`, `Young` |
| `Pack.Depart(why)` for leaving, bought, borders, great beast | |

### 3.2 `IFoe` and `PackEnd`

```
internal interface IFoe {
  int Id { get; } FoeRank Rank { get; } double X, Y, Z, Radius, Height { get; }
  double Health, FullHealth { get; } bool CanBeStruck { get; }    // awake, shown, not burning in the sun
  int Quarry { get; } double Openness { get; } Muster Muster { get; } ref Ails Ails { get; }
  double HurtBy(WeaponId weapon, bool silvered);
  void Suffer(double harm, ServerPlayer by, double stagger, HarmKind how);
  bool Break(ServerPlayer? by); void Shove(double dx, double dz, double metres);
}
readonly struct PackEnd {
  Pack Pack; int Wave, Step; PackEnding How;       // Beaten, Scattered, LetGo, Bought, Burnt
  int Size, Slain; bool LeaderSlain;
  double Budget, SlainBudget;                      // small 1, leader 3. Without the bodies added for level, and without what section 7.2 leaves out
  double X, Z; Muster Muster;
}
enum HarmKind { Stroke, Echo, Leap, Bolt, Fire, Barb, Shadow, Spell, Thorn }
```

`GameServer.HasEnded(in PackEnd)` is called once for each pack. Growth and spoils hang on it and on nothing else. No demon ever goes through `Slay`, `Report`, `CountMeeting`, `SaveAll` or `BeastEvent`.

### 3.3 The wire. `Protocol.Version` 8, raised once in stage 1

| Place | Holds |
|---|---|
| `EntityState` fields | `Ails` 524288, `Gleam` 1048576, `Tempo` 2097152, `Reach` 4194304 |
| `Numbers` | 24 tempo, 25 full health, 26 experience. `NumberCount` 27 |
| Traits | 20 and 21 aura (three values), 22 to 29 boons, 11 and 12 empty |
| `PartyMember` byte | 16 down, 32 hands closed, 64 chosen |
| `EntityKind`, at the end | `Ribling, Snuffer, Gleaner, Reeve, Sexton, Find` |
| `ItemId`, at the end | 22 to 26: `Sinew, Claw, Cinder, CoffinIron, GraveCharm` |
| `HitResult`, at the end | `Echo` |
| Demons and their marks | Within 60 m only, marks in binary by difference |

### 3.4 Keys, after both branches are merged

`PlayAction` in this order: `… Journal, Map, WayOut, Craft, Rally, TurnLeft … BeltUse, Mend, MendSelf, Shade, Herb, Slot1 …`, and `Bindings.All` the same. Craft K, LB + Start. Rally L, LB + left stick press. G and LB + X stay the craft that is called on.

### 3.5 Switches and chance

- `GameServerOptions.Packs`, `Spoils`, `Grows`, all true in play. **`OldNight()`** sets all three false and brings the old odds (0.6, 0.9, 1) and the old rest. `RunTests`, `BeastTests`, `FirstNightTests`, `DayTests`, `JourneyTests` and `B/Duel.cs` use it. That is how recorded comparisons stay valid.
- `_packRandom` and `_spoilRandom`, each made from the seed. Never `_random` or `_huntRandom`. No id is taken in the constructor.
- `Items` are compared and hashed up to 22, and `MessageTests` refuses item 99. Weapon and recipe tables are not touched. New fields of saves and messages go into `New` in RunTests.

---

## 4. All numbers in one place

### 4.1 By step

| | I | II | III | IV |
|---|---|---|---|---|
| Health of small demons, x | 1 | 1.25 | 1.8 | 3.0 |
| Health of leaders, x (also x 1, 1.35, 1.7, 2.0 for 1 to 4 players) | 1 | 1.2 | 1.7 | 2.6 |
| Harm, x | 1 | 1.3 | 1.8 | 2.5 |
| Ribling, Snuffer, Gleaner, health | 22, 30, 40 | 28, 38, 50 | 40, 54, 72 | 66, 90, 120 |
| Reeve, Sexton, health for one player | 300 | 360 | 510, 612 | 780, 936 |
| Pause between blows, recoveries, x | 1 | 0.9 | 0.8 | 0.7 |
| Stand while looked at, seconds | 1.6 | 1.3 | 1.0 | 0.7 |
| Turns on one player | 2 | 2 | 3 | 3 |
| Least time between two landings on one player | 0.75 | 0.65 | 0.55 | 0.5 |
| Pause between waves, seconds | 60 | 50 | 40 | 30 |
| Bodies, x | 0.85 | 1.0 | 1.15 | 1.3 |
| Siege at a fire, seconds | 30 | 40 | 50 | 60 |
| Lets go of a runner after, seconds | 24 | 24 | 35 | 50 |
| Nerve grows, x | 1 | 1.25 | 1.6 | 2 |
| Seconds until it uses an opening | 1.0 | 0.7 | 0.4 | 0.2 |
| Experience for a wave | 60 | 80 | 115 | 170 |
| It teaches fully below level | 5 | 8 | 12 | 12 |
| Coin for each V | 10 | 14 | 19 | 26 |
| Materials, iron, charms for each V | 1.4, 0.2, 0.25 | 1.9, 0.3, 0.35 | 2.5, 0.45, 0.45 | 3.2, 0.6, 0.6 |
| Chance of a piece, first pack of a night (then x 0.5, x 0.25) | 0.10 | 0.18 | 0.28 | 0.42 |
| Edge 1, 2, 3 | 1, 0, 0 | 0.8, 0.2, 0 | 0.45, 0.45, 0.1 | 0.1, 0.45, 0.45 |
| Two qualities | 0 | 0.08 | 0.20 | 0.40 |
| The piece is a named one | 0 | 0.10 | 0.17 | 0.25 |

Warnings of blows (never under 0.75 s) and speeds are the same everywhere. The worst single blow is the Sexton's spade in IV, 60. That kills nobody from full health, not even the Professor (69 of 80).
The base harm of the Sexton's blows is 24, 15 and 12 before the step (S prints them multiplied by its old numbers).

### 4.2 Bodies in a wave

Base 6, 9, 12, 15 for 1 to 4 players, x step, x 0.8, 1, 1.15 for the three waves. A leader counts 3. One leader from 6 on, two from 14 on in III and IV only. In brackets the number of packs, never more than three. Never more than **24** alive.

| | 1 player | 2 | 3 | 4 |
|---|---|---|---|---|
| I | 4 (1), 5 (1), E+3 (1) | E+3 (1), E+5 (1), E+6 (2) | E+5 (1), E+7 (2), E+9 (2) | E+7 (2), E+10 (2), E+12 (2) |
| II | 5 (1), E+3 (1), E+4 (1) | E+4 (1), E+6 (2), E+7 (2) | E+7 (2), E+9 (2), E+11 (2) | E+9 (2), E+12 (2), E+14 (3) |
| III | E+3 (1), E+4 (1), E+5 (1) | E+5 (1), E+7 (2), E+9 (2) | E+8 (2), 2E+8 (2), 2E+10 (2) | 2E+8 (2), 2E+11 (3), 2E+14 (3) |
| IV | E+3 (1), E+5 (1), E+6 (2) | E+6 (2), E+9 (2), E+10 (2) | E+9 (2), 2E+10 (2), 2E+12 (3) | 2E+10 (2), 2E+14 (3), 2E+16 (3) |

### 4.3 What the probe says of these numbers

Second wave / third wave won, careful bots, 150 fights each (step I: 100). In I and II everybody wins, so health left says more there.

| | 1 player | 2 | 4 |
|---|---|---|---|
| I, level 1, health left | 97 / 78 | 87 / 84 | 92 / 91 |
| II, level 1, health left | 77 / 74 | 84 / 81 | 89 / 88 |
| III, level 1 | 96% / 87% | 99% / 95% | 89% / 87% |
| **IV, level 1, plain sword** | 14% / 5% | 27% / 21% | 3% / 3% |
| IV, level 6 (harm x 1.5, health x 1.1) | 67% / 41% | 79% / 65% | 54% / 41% |
| **IV, level 12 (x 2.2, x 1.22)** | 90% / 80% | 98% / 95% | 92% / 91% |
| IV, level 12, careless | 41% / 24% | 75% / 59% | 11% / 15% |
| IV, level 12, best gear there is (x 3.3) | 97% / 87% | 100% / 99% | 97% / 93% |

- So the land stays ahead of a careless company at any level. The minds, which the probe lacks, should make it harder still. **If they do, take back harm first:** the milder set (health 2.6 and 2.3, harm 2.2 in IV) gave 95 to 99% at level 12.
- Three in one pack of I are still easy for four players. That is wanted: growth has to be felt somewhere.
- S 13.3 stands as the target for whole nights, but for a company of level 4 in III and IV. For level 12 the target in IV is 60 to 85% of second waves, with half the health gone.

### 4.4 What it comes to

| *Sum* | |
|---|---|
| Pieces for each player, two of three waves beaten near, half in IV | 1.4 on three nights walked through, 2.3 on five camped. A night in I, II, III, IV: 0.25, 0.36, 0.48, 0.54 |
| Named, alone | In 20 nights of I to IV: 0, 1.3, 2.2, 3.1 |
| Coin a night, usual success / all beaten | I 23 / 25, II 33 / 41, III 43 / 64, IV 50 / 100 |
| Level after nights 1, 2, 3, 5, 8, 16, usual play | 3.0, 4.6, 6.2, 7.6, 9.1, 11.6 |

---

## 5. How the packs think

"Way more aggressive and intelligent" holds from the first pack on. Distance makes them **quicker, surer and more together**, not suddenly able to think.

| | I | II | III | IV |
|---|---|---|---|---|
| Hunters, stalkers, opportunists | 60, 30, 10 | 55, 25, 20 | 50, 25, 25 | 50, 20, 30 |
| They read | Everything in the table below | the same | the same | the same, and where everybody will be in 1.5 s |
| Plans | Ring, Two sides, Shadow, Take the slow one, **Shoulder through**, Lure, feint (Test) | + Cut the way back, Bait, Anvil and hammer if there are two packs | + Hook and gather, a common rush of all packs | + The Parting with every pack at once, Harvest |
| Packs that share one plan | none | two | two or three | three |

**Opportunists** are never the only pack of a group: a single pack that would be one becomes stalkers. They also strike when another pack has hurt their chosen one within 3 s. In III and IV, after 45 s without a chance, they make one: a lure, or a shoulder through the widest gap. In I and II they still only wait and leave, and that is their horror.

**Whom they choose.** S 5.2, all signs from I, with these changes:

| Sign | Worth |
|---|---|
| Frail: `clamp((130 - full health / hide) / 70)`. At level 1 Professor 0.86, merchant, farmer, cook 0.43, soldier 0.18 | 0.08 x |
| Healer: a Professor who can heal and is not her shadow, or whoever healed another within 20 s | 0.12 |
| Raising somebody | 0.16 |
| Breath under 25 | 0.10 |
| Slow: limping from hunger, in reeds | 0.05 |

A healthy Professor beside friends then outweighs the loyalty to a choice already made. That is wanted, and it is why the choice is always shown: heads and eyes, the eye in the company list, the breath behind the chosen one.

**How they push a company apart.** With their bodies first of all: see section 12, which replaces the old sentence that bodies never block players. Pressing moves a player and never harms. Besides that there are these announced blows:

| Means | From | Numbers | The answer |
|---|---|---|---|
| `fiend_shoulder` (new, for all small ones, used by *Shoulder through*: three side by side) | I | Line 6, 0.9 wide. Warning 0.95 s, recovery 1.1. Harm 3. Throws 1.5, 2, 2.5, 3 m aside by step, a guard stops it wholly | Guard, or close the gap |
| `gleaner_hook` | I | As in S | Strike the Gleaner, stand beside a friend |
| `reeve_part` | I | As in S | Dodge to the same side |
| `reeve_count` | II | As in S. Its outer ring harms whoever stands apart, so it *rewards* closeness | Stand together |
| `sexton_earth` | III | The first clod falls on the **middle of those who stand within 6 m of each other**, not on one player. This drives a cluster apart, and then the others come | Go together, not each his own way |
| Fear | II | The lantern put out, and the common rush after the hush | Light another. The call |

**What a company can do** (S 8), short: the call (L), light, back to back, guard before the weak one, the soldier's *Hold the Gate*, fire, salt, bell. A friend within 4 m takes one turn away from the enemy.

**Alone** S 8.5 stands: 2 turns also in IV, 0.12 instead of 0.30 for being apart, no plan that needs a second person. Two packs only in the last wave of IV.

**Stage 3 is not done** before a test shows that keeping together matters. In I and II nobody falls in the probe, so measure **health lost** there: whoever keeps 15 m behind must lose at least 1.5 times as much as when close (I, II), and in III and IV fall at least 2 and 3 times as often. If it fails, turn in this order: share of the pack on the lone one (5 of 6, then all), two blows in a row from behind, a hook at once followed by two Riblings, narrower shapes of the leaders. Not the number of turns, which did nothing, and not harm.

---

## 6. Lids: gear, skills and auras together

### 6.1 One stroke

`harm x Strength x min(lid, dealt x open x riposte x frozen x sun x pact) x hide`

| Against | `Strength` at most | Lid on all the rest |
|---|---|---|
| Small demon | 2.3 | 4 |
| Leader | 2.3 | 3 |
| Great beast | the calling's own Might x 1.4 | The sum of today for riposte, openness, sun and pact, unchanged. Factors of nodes and gear at most 1.5 together |

- `open` is the largest cause, never the product. *Her Own Hands* (x 1.6) is part of `Strength`, not of `dealt`.
- An echo does 0.3, against great beasts 0.15. With a full level and the best piece a great beast should then last about six tenths of today's time (*estimate*). Less than half fails the test.
- At level 1, plain weapon, nothing learned: the same number to the last bit as today.

### 6.2 What takes a turn away

**One rest for everything.** Whoever has lost an announced blow, been nailed, frozen, frightened, tolled or thrown down cannot be made to lose another for **4 s (small) or 12 s (leader)**, whatever the means and whoever does it. It stands in `Ails`. Besides that:

| | Small | Leader | Great beast |
|---|---|---|---|
| Frozen or nailed, then proof | 2 to 3 s, then 8 | 1 s, then 15, always | never |
| Afraid, then not again | 3 s, then 12 | holds back 1.2 to 3 s, then 12 | never |
| Loses its footing | at 40% of full health in blows, 0.5 s | at 100: 2 s, then nothing builds up for 6 s. What builds up is **divided by the 1, 1.35, 1.7, 2.0 of the company**, as `Beast.Crowd` does | as today |
| Parry, bell | not bound by the rest | not bound by the rest | as today |

The separate rests in L (4 s Hurling, 6 s deaf, 10 s fear) and G (8 s Break Through) fall away. The waits of whoever does it stay.

### 6.3 Harm without a blow

| | Small, leader | Great beast |
|---|---|---|
| Shadow as she begins | 2.5 a second from each | **6, as now, so that her measured fights stay** |
| with More Mouths | 3.25 | 7 |
| with No Longer Late | 4 | 8 |
| Lid on fire, barbs and all shadows together | 12 | 10 |

She feeds on everybody within her reach, by the word of the owner, and not on the nearest few. `Healing` gets `ShadowHarmSmall = 2.5`, and `Means` two numbers in place of one. Her five trophies and the price of 1.5 stay. Costs, reaches and the limit are those of G 4 and 5.

### 6.4 The Professor's limit

- **Five points in the Late Shadow and she heals no more.** Not by aura, spell, herb, gear or trophy, herself included. All of it goes through `Cure`. The page asks before the fifth point, as in G 5.6.
- What a spell or herb had begun runs out. Changing by forgetting costs coin and works only inside walls, where everybody heals anyway, so it is no way round.
- Linen on herself, food, and raising the fallen with her hands stay (question 2).

---

## 7. Rewards that cannot be milked

### 7.1 Shares

- **Experience** of a pack: `worth(step) x SlainBudget / B`, where `B` is the wave's budget **for everybody alive outside hallowed ground at the moment it rose**, not for the group that it hunts. Together it is the whole worth. Four who fight alone get 6/15 each, so 1.6 times the worth together, for a much greater risk. Never more than that for all groups of one wave.
- **V** for spoils: `SlainBudget / base(n)`, with `n` the larger of those for whom the pack rose and those in its muster when it ended.
- Bodies added for level count for neither.
- Idling teaches nothing by itself: somebody has to fight a wave. Those who sit in the city share the level, never spoils.

### 7.2 Holes that are closed

| Hole | Rule |
|---|---|
| Striking from hallowed ground | A demon that is hurt by somebody on hallowed ground counts nothing, and its pack leaves. It is the same thought as "nobody hunts from behind them" in `StepShadow` |
| Striking across a border of depth | The row that stands and looks leaves at the first hurt |
| Shooting from a fire or a ring of salt | Hurt once, the pack goes back to 18 m, out of the light. Hurt again, it leaves and the wave is spent. What was slain is paid. A pack before salt leaves after 20 s |
| A fire that makes the night harmless | It holds small ones off at **7 m only with two pieces of wood or more on it, otherwise at 4 m.** So it has to be fed while they circle. Snuffers bank it from III |
| A gentle first pack in the far land, again and again | Gentle only in steps I and II, only while the company is level 1 or 2, and paid as step I |
| New characters for coin | Whoever has not yet lived through a dawn can hand over no coin, and *The Executor* gets nothing from them |
| New characters for luck | `dry` begins at 2 only in a company of level 1, otherwise at 0 |
| Waiting out the luck near the walls | Luck multiplies: `chance x (1 + 0.5 x dry)`, `dry` at most 6. The certain piece after 6 nights and the certain named one after 5 ordinary ones come only from step II on |
| A named piece lost by a crash | `WorldSave.named` keeps the token of its owner. If that character is loaded without it, it can be found again. Giving a piece saves both at once |
| Idling at a fire till dawn | The dawn pays only if a demon was slain. A burning demon pays nothing |

Selling, crafting, stall and purse: the sums of L 9 stand. Every sale stays below its cost.

---

## 8. Time and picture

| | Budget |
|---|---|
| Server, packs | 0.5 ms mean, 2 ms at the 99th percentile on .NET, on its own thread |
| One flow field, one path search and two risings of packs in a tick, at most | |
| Main thread for 24 bodies, bones and all | 0.6 ms |
| Picture for 24 bodies | 1 ms at 1440p on the RTX 3080, lantern lit |
| Real lights from gear | 2 for burning, 1 for a named piece, no shadows |

These come from the costs measured in M 12, not from Unity. The game now needs about 6 ms of each and has 16.6, so there is room. The lantern draws every body near it up to six times: **measure that first** (stage 2, stand-ins).

---

## 9. Order of building

Merge `professor-game` and `wayfinding` first, with section 3.4. Then:

| Stage | What | Played or tested at its end |
|---|---|---|
| **1. Common ground** (one builder, nothing beside it) | `IFoe`, `Suffer`, `Land`, `Drain`, `Cure`, `Means` with level 1, one win-back a stroke, all of 3.3 with empty values, switches and `OldNight`, items up to 22, lock in `HoundActs`, `_slain` as a set, `Depth` | All old tests green. Play is unchanged. A hash of a beast fight with the same seed is the same |
| **2. The first night** (A: rules. B: client) | Ribling and Gleaner, one mind, turns, look, hush, waves in I and II, borders, sunrise. Stand-in bodies. `IsFoe`, danger, music, eyes, chosen one | A night alone and with four bots. **The user plays it here:** is it frightening? Measure 24 bodies |
| **3. Kept apart** (A) | Choosing the weak, tempers, courage, shoulder, hook, throws, cut, lure, Snuffer, Reeve, the call, fire, salt, bell, first pack | The test of section 5. Two players try to stay together |
| **4. The far land** (A), bots and `Night.cs` (C) | Sexton, two and three packs, plans of III and IV, signs of depth, tones on the map | Table 4.3 from real bots with the real mind. **No art is paid for before this** |
| **5. Growth** (D) | Experience, levels, page, forgetting, saves. Then the Professor's tree with the limit, then soldier, farmer, cook, merchant | 5a (levels and page) by dev command from stage 2 on. The tree of each calling played alone and in company |
| **6. Goods** (E) | Pieces, saves, pack page. Qualities. Tempo alone in one step. Finds, coin, materials. Forge. Named pieces | 6a and 6b by dev command from stage 2 on. Finds after stage 3 |
| **7. One game** (C, with everybody) | Tables of G 14 and L 15 with skills *and* gear in I to IV. Lids of section 6 | Targets of 4.3, no pack of III or IV dead under 12 s, no great beast in half its time |
| **8. Bodies, sound, docs** (B) | Models, `Imp`, motions, looks of gear, icons, `GAME_DESIGN`, `DECISIONS`, `CREATURE_DESIGN`, `KNOWN_ISSUES` | Four over TCP, a whole journey in Unity |

**Side by side:** after stage 1, A, B, D and E can work at the same time, C joins at stage 3.

**Files with one owner at a time**, handed on in this order at the end of a stage: `Body.cs`, `PlayerStep.cs`, `SnapshotWire.cs`, `Entities.cs`, `ServerMessage*.cs`, `ClientMessage*.cs`, `SaveJson*.cs`, `ServerPlayer.cs`, `GameServer.Combat.cs`. Stage 1 adds every field with an empty value, so that later stages rarely need them.
**Own files for each builder:** A `R/Fiends/`, `GameServer.Packs.cs`. D `R/Craft/`, `GameServer.Growth.cs`. E `R/Gear/`, `Ails.cs`, `GameServer.Blows.cs`, `GameServer.Forge.cs`. B `Danger`, `Score`, `Stage`, `Imp`. `JournalPage` belongs to D first (new tab), then to E.
**The map's builder** gets from stage 1 `Depth.Borders`, `NameOf` and `StepAt`, and draws four tones of ink with the names along the circles. It is ground that everybody has heard of, so also where the land is still undiscovered.

**First to leave out if it grows too large:** the stall, *Set*, Harvest, Reaping, Tolling, the Carrier, the Eleventh Place, *Two Offers*. Not the shoulder, the hook, the choice that is shown, the signs of depth, or the Professor's limit.

### Tests that this page adds

1. No foe loses more to one stroke than section 6.1 allows, over all callings, skills, pieces and states.
2. Four players with every means of 6.2 for 60 s: a small demon can still strike every 4 s, a leader every 12 s. No great beast is held at all.
3. The same waves fought together and in four places: experience at most 1.6 times as much, spoils the same for each.
4. Hurt from hallowed ground, over a border, from fire and salt: the pack leaves.
5. A chain of new characters that die gives nobody coin, luck or gentle packs.
6. The worth, strength and thinking of a pack are the same at level 1 and 12. Only bodies may be added.
7. No two actions share a key, on a gamepad also with the shoulder.
8. `Depth` gives the same step on both sides, from any thread, and its borders lie at the metres of section 2.
9. A single pack is never one of opportunists.

---

## 10. Held against the user's words

| Asked | Where |
|---|---|
| Small demons with a few harder elites swarm at nightfall | 4.2. Leaders now also in step I and for somebody alone |
| Groups, intelligent, isolate the group | 5 |
| Creepy, stalk | S 7 |
| Some groups more opportunistic | 5 |
| Evaporate at sunrise | S 9.3, within 3.5 s |
| New weapons with increased stats, materials, coins for the merchant | L 2, 7, 9. Edge is the increase, coin is spent, charms are sold |
| Attack speed, area, twice, fire, freeze, rare but impactful, named with a chilling aura | L 4 and 10: Swift, Wide, Echoing, Burning, Rimed, *Winterkeep* |
| Groups share experience and level up, a tree for each class | G 2 and 4 |
| Professor: healing or dark aura, larger and more powerful, too much dark and no healing | G 4 and 5, 6.3 and 6.4 here |
| Stronger, better loot, more aggressive and clever with distance | 4.1 and 5 |
| Pick off the weak, push the group apart | 5 |
| The five great beasts stay | S 4.4, about 28 of 100 nights |

## 11. Questions for the user

1. **A character dies. Does the company keep its level?** Recommended: yes. The newcomer chooses all points afresh, and name, gear, trophies and coin are lost. Otherwise a friend who dies far out would be too weak to come back.
2. **A Professor who can no longer heal: may she still bind her own wound with linen, eat, and pull up the fallen by hand, as everybody can?** Recommended: yes. All her healing arts are gone, but the shadow lives on her blood, and without linen she could hardly play alone.
3. **May the furthest stretch, the Forsaken Miles, be nearly deadly at night for a young company?** Recommended: yes. It can be crossed in one day from its edge, and the game says so.
4. **Five new demons need models, which cost Meshy credits. When?** Recommended: after stage 4, once the night has been played with stand-ins. The Ribling first, then the others.

---

## 10. Added by the user after the plan was approved: being struck, and dying

In their words: **"also the demons need death animations and to respond to taking heavy damage"**. This belongs to stage 2 and is not done without it. It wins over anything above that says less.

**Being struck.** Every demon answers every blow, in the frame in which it lands, and from the side it came from.

| Blow | Small demon | Leader |
|---|---|---|
| Light | Flinches away from it: ribs, head and near leg give way, one short step. Its announced blow goes on | A shudder through the part that was struck. It never stops for it |
| Heavy, or a third of its full health at once | **Thrown:** knocked off its feet along the blow, rolls or skids, lies for a moment, scrambles up wrong way round. Loses its announced blow by the rules of 6.2 | **Reels:** a long step back, one knee or hand to the ground, mask or bell swings, a sound of its own. Loses its blow only by 6.2 |
| Under a third of its health | Limps, drags a leg, holds itself together, and is more careful or more desperate by the temper of its pack | Something is broken for good and seen: the mask cracked, the bell hanging |

Weight comes from more than the pose: a few hundredths of a second of standing still for both, dust, dark blood or straw by its kind, a mark on the ground, the sound of the weapon on what it is made of, the pack looking round.

**Dying.** At least three deaths for each small kind and two for each leader, chosen by what killed it and from where, never the same twice running: cut down in its run and tumbling on, thrown back by a heavy blow and folding up, crawling a little way towards its pack before it lies still, falling to pieces by its kind (the Ribling's basket of ribs springs open, the Gleaner's sack splits and empties, the Snuffer's cone rings on the stones and its two lights go out). Fire, frost and the Professor's shadow each have an end of their own when they come. A leader's death takes longer, and its pack sees it.

**After it.** The body lies for some seconds and then goes, by its kind, into ash, straw or soot. It never stands in anybody's way and costs nothing that matters with twelve at once. At sunrise they burn where they stand, which is another thing than being slain and must look like it.

**In the rules** nothing changes that is not in 6.2: the picture follows what the server says (`HitEvent` with strength and direction, health, the kind of harm). Several can die in one snapshot. Nobody loses the control of their own character for the sake of a picture.

**Tests:** each kind has its flinch, its throw and its deaths, from four sides; no foot or body below the ground or in a wall; nothing jumps between being struck, thrown and dead; no garbage while twelve die at once. Film strips of all of them, looked at.

---

## 11. Added by the user after the plan was approved: who the small demons are

Their words, in this order: **"I like the demon dog but not the tall one"** (the picture of the Ribling and that of the Gleaner), then **"I also want more humanoid shade demons that have voice lines that are ethereal and taunt the player while they swarm them"**. This wins over anything above.

| Kind | What becomes of it |
|---|---|
| **Ribling** | Stays as designed. Its picture is approved and a model is made |
| **Murmur** (new, `EntityKind.Murmur`, small) | A humanoid shade: the shadow of somebody who died on the road. As tall as a person, slender, black, half smoke, pale eyes. **It comes first, in stage 2, together with the Ribling, and in the place of the Gleaner.** Of the small bodies of a wave about two in five are Murmurs |
| **Gleaner** | Its look is refused: it was a giant. What it *does*, hooking somebody and dragging them out of the company, stays for stage 3, in a small body that the user still has to choose |

**The Murmur in a fight.** Health, speed and turns between the Ribling and the Gleaner of 4.1. It walks like somebody one used to know, a little too slowly, and is suddenly nearer: it goes out like a candle and stands again up to 3 m on, never closer than 3 m to a player, never into a wall, never behind the back of somebody without the sound of it. One announced blow with both hands (a short cone), and one that costs breath and light instead of health: it leans in and whispers, a small circle, and whoever stays in it loses 20 breath and their lantern burns low for some seconds. Stand-in until its model is there: the bodies of townsfolk, black, with the edge of the Professor's shadow form if that is in the tree, otherwise the darkest dye, eyes pale.

**They speak.** While a pack stalks, circles and swarms, its Murmurs taunt. That is not decoration: it tells what the pack has in mind, and to whom.
- **When:** stalking (seldom, from the edge of hearing, from the wrong side), the choice of a prey, somebody alone, somebody hurt, a lantern gone out, somebody down, a healer healing, the Professor as her shadow, before the rush (then silence), when one of theirs falls, first light.
- **To whom:** the one they have chosen hears it close and clear; the others hear a murmur that they cannot make out. It is spoken by calling (the soldier's brother at the gate, the merchant's contract, the farmer's field, the cook's last supper, the Professor's pupil), never by a name typed by a player.
- **How often:** one voice at a time for each player, never the same line within a night, at least 7 s between two lines while they stalk and 4 s while they swarm, nothing over a line of a person or over the announced sound of a blow.
- **How it sounds:** ethereal: a whisper and a voice laid over each other, a little apart, with a tail that begins before the word. Made in the game from dry recordings (`Game/Sound`): a second quieter copy some milliseconds late and slightly lower, a low-pass that opens as it nears, reverb by the place. The words are also shown, small, pale and crooked, at the side they come from, and can be switched off.
- **In the rules** the server says which kind of moment it is and to whom (an event with the pack, the moment and the player, no text). The client picks the line. Files are `taunt_<moment>_<n>` and `taunt_<moment>_<calling>_<n>` under `Art/Sound/Voice`. Until they are recorded the words are only shown. The list of lines is written by the builder of stage 2 into `tools/unity/taunts.txt` (about 60, short, plain, quiet, cruel without filth, in the voice of the game), and recorded afterwards.

**Tests:** never two voices for one player at once, the pauses, no line twice, silence before the rush, every moment has at least four lines, every calling at least three of its own, a guest hears what concerns them.

---

## 12. Added by the user after the plan was approved: bodies

In their words: **"one thing that is important to me is that hostile unit collision plays a major role in combat. I want them to use their bodies to swarm and push players while at the same time players can push them out of the way. I do not want the player to automatically take damage but instead I want them to only take damage when they take an actual attack."** It belongs to stage 2, which is not done without it, and wins over everything above (above all over "bodies never block players" in section 5). The numbers are a first proposal, to be turned by playing.

**1. Touch never harms.** No foe, small, leader or great beast, takes health by being near, touching, pressing, surrounding or running into somebody. Harm comes only from an attack that was begun, announced by its pose and its mark, and that meets the player's body in its striking moment; once for each blow. Pressing neither staggers nor breaks a stroke, spell or herb. No harmful aura on a foe. Go through the five beasts for the same: whatever harms without a blow of its own is put right or named.

**2. Bodies are solid, both ways.** Foe against player and foe against foe, with circles of their radius and a weight. Both give way by weight, over some steps, never in a jump. A foe in its lunge does not pass through anybody any more: today `KeepApart` leaves out lunges, and that exception goes. It stops against the body, and its blow is judged as before. Not solid: the fallen (dead foes, players who are down), decoys, a Murmur while it is gone out, townsfolk, and players among themselves, as today.

| Body | Weight |
|---|---|
| Ribling | 0.5 |
| Murmur | 0.7 |
| Player: standing, walking / guarding / sprinting or in a dodge | 1 / 2 / 1.6 |
| Leader | 3 |
| Great beast | 8, a player goes round it |

**3. They use it.** A turn to strike is still needed for a blow, so few strike at once. Those **without** a turn do not only circle: they press. Shoulder to shoulder they close a ring, lean on the chosen one, walk them away from their friends step by step, stand in the gap through which a friend would come, form a wedge between two players, and hold somebody in the place where the next blow falls. One small body that presses moves a standing player at about 0.4 m/s, two at 0.8, three or more at 1.3 and never more; against a guard half of that. It is seen and heard: they lean, claws scrape, cloth is brushed.

**4. The player pushes back.** Everybody can, with every calling:
- **Walking into them** shoves small ones aside: one costs about a quarter of the pace, two a half, three or more leave a third. Never nothing.
- **Sprinting** shoulders the small ones away 0.8 m, and they stumble for 0.3 s. It costs a little breath for each body.
- **A dodge** breaks through small bodies and throws them 1.5 m aside. It does not go through leaders and great beasts.
- **Guarding** makes somebody a rock behind whom the Professor can stand. The soldier is the best at it.
- **Heavy blows** throw small ones back along the blow, into those behind them, who stumble too.

**5. Never a prison.** Whoever is ringed in always has a way out that works: somebody who has moved less than 0.5 m in 1.5 s although they wanted to gets a dodge that breaks through without costing breath. Nobody is pushed into a wall, through a gate, into deep water, off an edge or out of the world; between a wall and a pack it is the pack that gives way. Bodies never overlap for longer than a moment, and nobody is thrown about by two that share a place.

**5a. The river.** A push, a throw and a slide all end before the water: what counts is where the body really comes to, not where the push points. Whoever goes in by themselves is not safe there. Riblings and leaders stay on the bank, and the Murmurs, who partly come from there, walk in and strike as on land. So the water halves a pack and saves nobody. When no Murmur is left, the others stand on the bank for 9 seconds, go, and the next wave comes in its time. That is said to the player once. Water takes no health by itself (rule 1). Between the bridge and the water below nobody pushes or strikes anybody.

**5b. Walls.** No demon begins a blow through a trunk or a wall, however thin and near, and none lands through one: it has to come round. Whoever steps behind a tree while it winds up is safe. The strokes of players still ask for no line, as against the beasts.

**6. How it is built.** `PlayerStep` runs on the server and in the prediction and may read only the body, the command and what stands still. It gets one more input, the **crowd**: near foes with place, velocity, radius and weight, fixed for the step. The step works out the push and the slowing from it, in a fixed order by id, without garbage. The server gives it the true places. The client gives it the places of the last snapshot, carried on by their velocity to the time of the command, and keeps the crowd of each command for the replay in `Reconcile`. What remains of a difference is smoothed by the correction that exists. Foes within about 4 m of the own player are drawn at the predicted time and not in the past, otherwise one is pushed by something that seems to stand half a metre away. How the foes give way is decided by the server alone; the client may only show it early. An empty crowd gives exactly the old step, to the last bit, so recordings hold.

**7. Tests.** Twelve bodies press on a player for a minute without a blow: no health lost. Every loss of health in a hundred nights has a blow with its mark behind it. Walk, sprint and dodge out of a full ring, from every side, with every calling, also with no breath. A ring against a wall, in the gate, on the bridge, in the reeds. Two players back to back, one guarding before the other. Same seed, same result. Over 0, 80 and 200 ms with loss: corrections stay small and nothing trembles; measure and tell. 24 foes and 4 players within the budget of section 9. The bots play with it: a pack that presses must part a careless company measurably more often than one that does not, and a careful one must be able to hold together.
