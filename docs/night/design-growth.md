# Levels and skill trees

Design for a builder, made on 30 December against the Professor's tree (`scratchpad/w-game`, uncommitted, still moving), the two maps `map-night.md` and `map-goods.md`, and `design-loot.md` and `design-swarm.md`, which were finished while this was written. **The loot design's names for a blow are used here:** `Land`, `Blow`, `Ails`, `Drain`, `Strokes.ShapeOf`, `IFoe`. `R/` is `unity/Assets/LongNight/Rules/`, `S/` is `R/Server/`, `G/` is `unity/Assets/LongNight/Game/`, `T/` is `unity/Tests/`, `B/` is `unity/Tools/Balance/`. Line numbers are those of `w-game`; look for the name when one has moved. A pace is a metre.

**Ready to copy, in `swarm/growth-check/`:** `Skills.cs` (all 52 nodes with texts, and every question about them), `Means.cs`, `Growth.cs`, `icons.txt` (21 drawings), `icons.png` (what they look like). The three C# files compile as C# 9 together with the rules of `w-game`, and a small program has checked them (section 15). Nothing has been tried in the game or in Unity.

**Words.** *Small one*: any small demon. *Leader*: an elite that leads a pack. *Great beast*: one of the five. *Wave*: what comes at one time, one pack or several. *Step*: I to IV, the danger by distance, from the packs design: the Bells' Reach, the Thin Dark, the Deep Dark, the Forsaken Miles. *Trophy*, *gear*, *skill* are three things: what you have faced, what you carry, what you have become.

---

## 1. The design in short

1. **One number for the whole company.** Experience belongs to the world, not to a character. So there is nobody who counts and nobody who does not, no share, no stolen kill, and no friend left behind.
2. **Level 1 to 12.** Each level after the first gives everybody one point, 2 health and a slightly heavier hand. The points change how one plays. The rest only makes growth felt.
3. **A wave is worth the same to one traveller as to four,** although four meet more demons. Counting heads would make large companies grow four times as fast.
4. **How strong and clever demons are follows distance only and never the level.** That is why level and distance cannot cancel out. In return each step stops teaching after a while: step I at level 5, step II at level 8.
5. **Five trees of two branches.** 10 nodes for each calling, 12 for the Professor. 11 points in the end, against 16 or 20 that could be spent. The last node of a branch needs 7 points, so nobody ever has both.
6. **The Professor closes her hands at five shadow points.** With four she still heals. The fifth is announced on the page, asked for twice, and told to the whole company.
7. **Death costs the character, not the company.** Whoever comes next has all points of the company's level and chooses afresh.
8. **What was learned can be unlearned inside walls only,** all of it at once, for coin. The Professor's lock opens with it. On the road it stays shut.
9. **No node touches the predicted step** except one flag of the Professor. Hence no corrections and no risk for recordings.

---

## 2. Experience

### 2.1 What teaches

| Deed | Worth | Rule |
|---|---|---|
| A wave, by step I, II, III, IV | 60, 80, 105, 130 | Paid pack by pack when each has ended, by the weight of its slain: small 1, leader 3 |
| First light outside the walls | 40 | Only if the company has fought a wave in this night, at least one member is alive outside a sanctuary, and at least one demon of that wave died |
| A great beast slain | 400 | Once for each in a world, since each dies once |
| A clue read | 30 | Each of the seven once in a world. Who reads it does not matter |
| A step of the errand, from finding the wagon on | 40 | When `Stage` becomes 3, 4, 5 or 6 (`Advance`, S/GameServer.cs) |

**Parts of a wave.** The packs design calls `HasEnded(PackEnd)` once for each pack. The wave keeps `Weight` (all its demons when it rose), `SlainWeight` and `Paid`. In `HasEnded`: add this pack's slain, `due = worth * SlainWeight / Weight` in whole numbers, `Earn(due - Paid)`, `Paid = due`. So the parts of a wave of several packs add up exactly to its worth. `PackEnd` must therefore also tell the wave and the number of elites slain. What evaporates, leaves, is bought or is never fought pays nothing.

**It does not matter who struck.** Shadow, fire, thorns, a fall into the river while thrown: every death of a demon that was in a fight with the company counts.

**Farther is worth more, and near is soon learned out.** From level 5 on step I pays a quarter, from level 8 on step II does. This holds for waves and for dawns (by the furthest step fought in that night). The page says so: "There is little left to learn in the Bells' Reach."

### 2.2 Who counts, and at what range

Everybody, at any range, fallen or far away, because the number is one. Three things could go wrong with this, and do not:

- **Idling.** Three who sit in the city grow while one fights. They gain nothing over playing that one alone: waves are measured by those who are out there together, and the worth of a wave does not depend on their number. Gear, coin and materials still go only to those who took part (`Muster`).
- **Resting through nights.** A night without a fight teaches nothing.
- **Farming by the gate.** See the limits above.

There is no bonus for the last blow and no table of who did most.

### 2.3 The levels

| Level | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Experience at its start | 0 | 100 | 240 | 420 | 650 | 930 | 1270 | 1670 | 2130 | 2660 | 3260 | 3940 |
| Points in all | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |

Worked out by a small simulation (`pace.py`, 4,000 runs each, three waves a night, errand in the first three nights). It is a sum of the rules above, not a measurement of play:

| Mean level after night | 1 | 2 | 3 | 5 | 8 | 12 | 16 |
|---|---|---|---|---|---|---|---|
| Careful, beats 1 wave in 3, stays at steps I and II | 2.4 | 3.7 | 5.0 | 5.6 | 6.3 | 7.1 | 7.8 |
| Usual, beats 2 in 3, steps II to IV | 3.0 | 4.7 | 6.3 | 7.8 | 9.3 | 10.9 | 11.8 |
| Hunters, beat 9 in 10, steps III and IV | 3.5 | 5.4 | 7.4 | 9.2 | 11.3 | 12 | 12 |
| Never leaves step I, no errand | 2.0 | 3.5 | 4.4 | 5.0 | 5.1 | 6.0 | 6.9 |

So the first point comes in the first night, the walk to the abbey (about three nights) ends at level 6, where the first strong nodes and the Professor's great choice lie, and the top is reached after some 16 nights, or 11 for hunters. One day and night take 12 minutes.

After level 12 nothing more is counted: `Experience` stops at 3940.

### 2.4 What a level gives

- **One point** for each member, to spend when they like.
- **Health + 2.** At level 12 the Professor has 102 and everybody else 122.
- **Harm × (1 + 0.02 for each level after the first).** At level 12: × 1.22.
- Nothing is healed or filled at the moment of a level. A fight must not be decided by a number that happens to turn over.

Breath, speed, dodge, parry time, reach and the times of strokes do not grow. They are what a player's hands have learned, and the length of the journey is tested against the speed.

### 2.5 Level against distance

The packs must hold to this, or the user's wish is lost:

- **No health, harm, time, turn or thought of a demon may read the level.** The one thing that may is `PackDirector.CompanyLevel` of the packs design: one body more for every full 4 levels above the land (I 2, II 4, III 7, IV 10), two at most. It makes old ground livelier and cannot catch up with growth: at level 12 it is two bodies in I and II, one in III and none in IV. `GameServer.Growth` sets it. It does not change what a wave is worth.
- **How much stronger a company gets.** Level alone, harm × health: 1.0 at level 1, 1.21 at level 6, 1.49 at level 12. The trees add, by my estimate, about a tenth at level 6 and a third at level 12, mostly for whoever plays to them. Together about **2.0 at level 12** without gear, before what the gear design adds.
- **What I want from the land:** a company of level 12 finds step I easy (growth is felt), II comfortable, III a fair fight and IV dangerous. A company of level 1 in IV should run.
- **As the packs design stands, IV is too mild for this.** Its probe lets careful bots of level 1 with a plain sword win 82 (alone), 96 (two) and 93 (four) of 100 second waves there. With twice the strength from here, and half as much again from gear, IV would be no danger to a grown company at all. The probe leaves out stalking, lures and light, so the truth lies lower, but not by so much. **Before the numbers are fixed, IV has to be measured against a grown company** (section 14). Turn harm and health of III and IV (now up to 1.75 and 1.8) and not the level.

**"Low in level" as a weakness.** All members share one level, so the sign "Young" of the packs design (two levels under the middle, 0.08, in IV) would never apply. I offer `Prey.Frail` from 0 to 1 in its place, with the same worth, and with the user's wish in it that the weak are chosen: `clamp((130 - FullHealth / Hide) / 70)`. At level 1 that is 0.86 for the Professor, 0.43 for merchant, farmer and cook, 0.18 for the soldier. It falls a little for everybody as they grow.

---

## 3. The rules of the trees

- Each calling has two branches. A branch is a small web: a root (1 point), two side by side (1 each), a strong one (2), the last (3). The Professor has two strong ones side by side in each branch.
- A node needs its branch only. Where two nodes are named under "needs", **either** is enough.
- Learned at any time when nothing is fighting you: not in a fight (no pack in Press within 45 m, no great beast that has met you), on your feet, not struck in the last 4 seconds. Not only at rest, as trophies are: a skill is chosen once and not put on and off, and a newcomer on the road at night must be able to spend their points before they meet anybody.
- Learning is for good, until it is unlearned inside walls (section 7).
- *Company* in the table marks what is of little or no use alone. The page writes "For a company" beside it. Each calling has one branch that serves somebody alone from root to end: Sally, Long Con, both of the Farmer's (but for one node), Kitchen Knife, Late Shadow.
- **What a node may do.** Nodes act on demons, companions and ground. Great beasts are affected only where the table says so, because their fights are finished and balanced.
- **Order of sums.** Level and Her Own Hands are part of `Means.Strength`, with the lid of 2.3 of the gear design. The factors of all other nodes belong to one stroke: they multiply with each other up to 3 at most, and together with the merchant's pact up to 4, and they count for the stroke itself, never for echo, leap, fire or barbs. Openness is the larger of its causes, and riposte and hide stay as they are.
- **Nothing twice.** No node gives a quality of gear away or repeats a named piece. Where two are near each other, the stronger number counts (Tireless and Grain Falls, Thirsting and Nothing Goes to Waste). All states go through `Ails`, so its lids and rests hold for skills as well.
- **Once a stroke.** Health won back (`Owed.WinBack`), coin, breath and healing are given once for each stroke, not for each body, unless the table names a limit. Today `Wound` wins back for every body: the gear design corrects that in its first step, and so does step 1 here, whichever comes first.

---

## 4. The five trees

### Soldier

**The Wall.** *For whoever stands in front so that others can stand at all.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Hold the Gate**<br>`HoldTheGate`, icon `gate`<br>*company* | 1<br>none | While your guard is up, the small ones within 8 paces come for you, and not for anybody else. | Guard raised for 0.3 s or longer: a small demon within 8 m that is given a turn to strike, or a new prey, is given this soldier. At most 4 at a time. It holds until 1.5 s after the guard is down. A blow already announced goes where it was announced. Leaders and great beasts do not care. | Pack mind, where a prey or a turn is given: `Crafts.CallsOn(foe)` |
| **Shoulder to Shoulder**<br>`ShoulderToShoulder`, icon `shield`<br>*company* | 1<br>Hold the Gate | No demon can throw or drag you, nor any companion within 3 paces of you. | Throw and drag of a demon’s blow become nothing for a player within 3 m of a soldier on his feet who has this, himself included. Harm and stagger stay. The five great beasts throw and drag as before. | `Receive` Combat.cs:128 and the new throw: `Crafts.CannotBeMoved(p)` |
| **Eleven Winters’ Mail**<br>`OldMail`, icon `seal` | 1<br>Hold the Gate | What a small one strikes against your guard does you no harm, and costs you half the breath. | Blow of a small demon on a raised guard: harm 0, breath 12 in place of 24. | `TakeOnGuard` Combat.cs:134 gets the foe |
| **Nobody Left Outside**<br>`NobodyLeftOutside`, icon `heart`<br>*company* | 2<br>Shoulder to Shoulder or Eleven Winters’ Mail | You raise the fallen in half the time, and no small one can strike you off it. | Time to raise × 0.5, never under 1 s. While he raises somebody, blows of small demons on him do no harm, do not stagger and do not end it. Leaders and great beasts do. | `Charms.RaiseTime` Charms.cs:211; `Receive` before anything else |
| **Form on Me**<br>`FormOnMe`, icon `banner` | 3<br>Nobody Left Outside | Hold your guard for one breath with the enemy in sight, and everybody within 10 paces finds their feet: what holds them lets go, half their breath returns, and for 5 seconds the small ones can neither stagger nor throw them. Again after 30 seconds. | Guard held 1.0 s with an enemy within 20 m, wait over: every player on their feet within 10 m, himself included, is let go by whatever small one has seized or hooked them, gains 50 breath up to full, and is firm for 5 s (`FirmUntil`). Wait 30 s, apart from that of the call. Sound: `bell` at pitch 0.8, volume 0.5. | `Crafts.Step`, once a tick for each soldier who has it |

**The Sally.** *For whoever opens the gate and goes out to them.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Answer in Kind**<br>`AnswerInKind`, icon `sweep` | 1<br>none | After you turn a blow aside, your answer strikes everything that stands before you, and all of it as hard. | A stroke that begins while a riposte of his is due: half arc at least 1.57, reach + 0.5 m, and every demon it strikes takes the factor of a riposte (2.6). A great beast takes it only if it is the one that was parried, as now. | `Attack` Combat.cs:168; `telling` in `Wound` 202 |
| **Covering Shot**<br>`CoveringShot`, icon `bolt` | 1<br>Answer in Kind | Your quarrel calls off what it strikes: a small one forgets its blow, and for 5 seconds it wants you and nobody else. | A quarrel that lands on a small demon: `Break()`, and its prey is the soldier for 5 s. On a leader: only the prey, the announced blow stays. Not on great beasts. A call by Hold the Gate has no say in those 5 s. | `Crafts.HasStruck` with `BlowFlags.Bolt` |
| **Break Through**<br>`BreakThrough`, icon `gate` | 1<br>Answer in Kind | Run at the small ones and they go down: for a second they neither move nor strike, and whatever they were about to do is forgotten. | Soldier faster than 4.5 m/s on the ground: each small demon whose edge is within 0.5 m of him and in the half before him gets `Break()` and lies 1 s. Costs him 10 breath for each, given up on the server like breath lost on the guard, and nothing happens with less than 10. Each demon once in 8 s. It does no harm. | `Crafts.Step` |
| **First Through the Gate**<br>`FirstThroughTheGate`, icon `sword` | 2<br>Covering Shot or Break Through | Your first stroke against a demon that nobody has wounded yet does twice its harm. | × 2 on a small demon or leader at full health. Quarrels too. Not on great beasts. | `Crafts.Dealt` |
| **The Order Is Given**<br>`TheOrderIsGiven`, icon `skull` | 3<br>First Through the Gate | When you turn a blow aside, every companion within 6 paces may answer it as well, and your own answer gives you back all your breath. | After his parry each companion within 6 m may riposte that enemy once within 1.9 s, with the factor 1.6. His own keeps 2.6. When his riposte lands: breath full, delay 0. | `HasParried`; `RiposteBy` becomes a small list on the foe |

### Merchant

**The Ledger.** *For whoever knows what a night was worth.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Fair for All**<br>`FairForAll`, icon `scales` | 1<br>none | Companions who trade while you stand beside them get your terms, and traders will go 160 coin into debt to you. | A companion who buys or sells with a trader while a merchant with this stands within 5 m of that trader has the merchant’s share (0.6) and whatever terms the merchant has haggled, if better than their own. When such a merchant stands there or sells, the purse may fall to −160. It earns back 54 a morning as always. | `Buy`, `Sell`, `FillPurse` Trade.cs:29, 71, 92; tests of TradeTests.cs:12 go on holding |
| **Nothing Is Waste**<br>`NothingIsWaste`, icon `chest` | 1<br>Fair for All | Every wave that you help to break leaves each of the company one more of its materials. | When a wave is paid out: + 1 of its commonest material for everybody in the muster, if a merchant with this is in it. Several do not add up. | Payment of the packs: `Crafts.MoreMaterial(muster)` |
| **The Executor**<br>`TheExecutor`, icon `relic`<br>*company* | 1<br>Fair for All | When a companion dies, half of their coin and the best piece they carried come to you, to hand on. | In `Die`, if a merchant with this is in the world and on their feet, wherever they are: half the coin, rounded down, and one piece of gear, named before others, else the newest. What does not fit in the pack is lost as before. Not for their own death. | `Die` Death.cs:41, before the report is made; the report names what is left |
| **Two Offers**<br>`TwoOffers`, icon `hand` | 2<br>Nothing Is Waste or The Executor | Where a piece of gear falls to you, two lie. Take one, and the other is gone. | The drop of this player is made twice with the drop’s own random numbers. Both lie 1.2 m apart, shown to the owner only. Taking one removes the other. If nobody chooses before they would be packed by themselves, the first is taken. A named piece can be one of the two, never both. | Drops of gear: `Crafts.Offers(p)` is 1 or 2 |
| **Cash Down**<br>`CashDown`, icon `coin` | 3<br>Two Offers | Your heavy stroke costs 3 coin and does twice its harm. What it fells pays you back 6. | With 3 coin or more in the purse: the first body that a heavy stroke or heavy quarrel strikes takes 3 coin, and the whole stroke does × 2 (great beasts × 1.5). + 6 coin for each demon that it fells, at most 12 a stroke. With less than 3 coin it is an ordinary stroke. | `Crafts.Dealt`, `Crafts.HasFelled` |

**The Long Con.** *For whoever would rather that somebody else were eaten.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Throw Them Something**<br>`ThrowThemSomething`, icon `purse` | 1<br>none | Call on your craft: 10 coin fly 8 paces, and the small ones near run to squabble over them for 5 seconds. The coin is gone. | Craft key. Costs 10 coin, wait 12 s. Lands 8 m ahead, or at the first wall. Small demons within 10 m of it that are not in the middle of a blow go there and stay 5 s. Each falls for it once in 20 s. | `CraftMessage` → `Crafts.Call`; `Lure` of the packs |
| **I Know That Look**<br>`IKnowThatLook`, icon `eye` | 1<br>Throw Them Something | You stare them down: a pack that you look at gets no braver, for as long as 15 seconds. Then it has your measure, and is not impressed again for a while. | While the merchant faces (0.6 rad) any member of a pack that stalks, within 18 m and in sight, its `Nerve` does not grow, and an opportunist does not strike for weakness alone. At most 15 s for each pack, then not again for 40 s. A pack in Press does not care. | Where the pack mind adds nerve: `Crafts.StaresDown(pack)` |
| **Knife under the Table**<br>`KnifeUnderTheTable`, icon `knife` | 1<br>Throw Them Something | What squabbles over your coin feels your strokes twice as deep, and goes on squabbling. | × 2 on a demon that is lured by a coin of this merchant, small or leader. Being struck does not end the lure; without this it does. | `Crafts.Dealt`; the lure asks `Crafts.StaysLured(foe, by)` |
| **Not Me, Him**<br>`NotMeHim`, icon `mask` | 2<br>I Know That Look or Knife under the Table | When you throw coin, nothing sees you for 4 seconds, unless you strike. The leaders look at the coin as well. | Overlooked for 4 s (`IsOverlooked`, ends with a stroke). Leaders within 10 m are lured for 2 s, each once in 20 s. | `Crafts.Call`; `LookAtPrey` Creatures.cs:131 asks trophy or craft |
| **Everything Has a Price**<br>`EverythingHasAPrice`, icon `wine` | 3<br>Not Me, Him | Throw your coin before a leader that nobody has wounded, and it is bought: for 60 coin it takes its pack away until tomorrow. In the Deep Dark and beyond it wants 120. | Craft key with an unwounded leader within 12 m and 0.6 rad of where one looks, enough coin, and none bought yet this night: pays 60, or 120 in steps III and IV. The pack leaves, does not return this night, gives neither goods nor experience. | `Crafts.Call` → `Depart` of the packs; refusals in words |

### Farmer

**The Hedge.** *For whoever knows that ground takes sides.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Quickthorn**<br>`Quickthorn`, icon `hedge` | 1<br>none | A tripwire that you lay grows thorns: the first three to cross it are held fast and bleed. | Tripwire of a farmer with this: each demon that crosses is held fast (`Break` and `Nail`: small 2 s, leader 0.7 s) and loses 12 health without a blow. After three it is spent. It rings once, at the first. Great beasts only ring it. | `SpringTripwires` Creatures.cs:206 for every foe; `Thing.Amount` counts |
| **Share of the Field**<br>`ShareOfTheField`, icon `turnip`<br>*company* | 1<br>Quickthorn | What you gather, every companion within 12 paces gathers as well. | The same kind and number, as far as it fits, but without the farmer’s own extra one. The place is emptied once. | `GatherFrom` Requests.cs:112 |
| **The Ground Takes Sides**<br>`GroundTakesSides`, icon `root` | 1<br>Quickthorn | While you run, the small ones that come after you stumble. | Farmer faster than 4.5 m/s: small demons within 7 m behind him (more than 1.57 rad from where he runs) move at 0.55 of their speed. Lunges are not changed. | The place where a demon’s step is made: `Crafts.Drag(foe)` |
| **Second Crop**<br>`SecondCrop`, icon `tripwire` | 2<br>Share of the Field or The Ground Takes Sides | Your thorns do not wear out before dawn, and you carry twice as many tripwires. | No limit of three. Each demon is held by the same hedge once in 6 s. Room for 8 tripwires. | `SpringTripwires`; `Items.Capacity` |
| **What Was Promised**<br>`WhatWasPromised`, icon `rowan` | 3<br>Second Crop | When you or anybody within 20 paces of you has less than a quarter of their life left, roots come up round them and hold every small one within 6 paces for 3 seconds. Once in a minute. | After a blow that leaves a player within 20 m of him, or himself, under 25 of 100 parts of full health, fallen included: small demons within 6 m of that player are held fast (`Break` and `Nail`) 3 s, leaders 1 s. Wait 60 s for each farmer. | `Hurt` Combat.cs:155: `Crafts.IsFailing(p)` |

**The Scythe.** *For whoever lets it grow tall first.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Wide Swathe**<br>`WideSwathe`, icon `sweep` | 1<br>none | Your stroke does not tire in a crowd: the second and the third that it meets suffer more than the first, and the rest no less. | The fall-off in a crowd of the gear design (4.2: the first three whole, then 0.6, then 0.35) does not hold for this farmer. In its place, in the order in which the stroke meets them: × 1, 1.25, 1.5, and 1 for all others. Not for quarrels. | Where `Attack` sorts those whom it strikes |
| **Grain Falls**<br>`GrainFalls`, icon `bread` | 1<br>Wide Swathe | A stroke that cuts three or more gives back the breath that it cost. | When the third body is struck: + the breath that this stroke cost, once a stroke. Given by the server, like the breath of bread. | `Crafts.HasStruck` |
| **Plough On**<br>`PloughOn`, icon `axe` | 1<br>Wide Swathe | The small ones cannot stagger you out of a heavy stroke. | During the act `Heavy` a small demon’s blow does its harm, but does not begin a stagger, throw or drag. | `Receive`: `Crafts.StandsFirm(p, foe)` |
| **The Furrow**<br>`TheFurrow`, icon `furrow` | 2<br>Grain Falls or Plough On | Your heavy stroke opens the ground before you, and what stands within 5 paces of it is struck as well, half as hard. | When a heavy stroke first can land, not a quarrel: a strip 5 m long and 1.4 m wide from his feet along the yaw strikes every demon in it that the blade has not struck, × 0.5, with the stagger of the stroke. Not great beasts. | `Attack` once a stroke, with a `MoveShape.Line` for the test |
| **Harvest**<br>`Harvest`, icon `scythe` | 3<br>The Furrow | Fell three within 10 seconds, and for 8 seconds your strokes strike all round you. Each one more makes it last longer. | Third felled by his own strokes within 10 s: `ReapingUntil` = now + 8. While it lasts every stroke that is not a quarrel has a half arc of π. Each further one felled adds 2 s, never more than 12 s from now. | `Crafts.HasFelled`; `Attack` asks `Crafts.ArcOf` |

### Cook

**The Long Table.** *For whoever cannot bear an empty chair.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Before the Dark**<br>`BeforeTheDark`, icon `stew` | 1<br>none | Whoever eats a cooked meal near you has 20 more health until first light. | Pottage, broth or stew eaten by the cook or within 40 m of one who has this: full health + 20 until the next `Day` phase. It does not add up, and it is saved. Health is not filled by it. At first light health is cut to the ordinary full. | `Digest` Food.cs:39; `ServerPlayer.IsHearty`, part of `FullHealth` |
| **Three Bowls**<br>`ThreeBowls`, icon `pottage` | 1<br>Before the Dark | Your pot gives three bowls in place of two. | Bowls + 1. The table of recipes stays as it is. | `StepPot` Food.cs:93 and `WhyNotCook`; `PotPage` shows the number |
| **Keep the Fire In**<br>`KeepTheFireIn`, icon `heart` | 1<br>Before the Dark | By a fire that you lit, wounds close even while the dark stands round it. | Within 6 m of a burning fire of the cook: 1 health a second for everybody on their feet, in a fight too and whenever they were last struck. It does not add to rest, the larger counts. Nothing for the Professor while she is her shadow. | `Rest` Players.cs:81, `IsFireOf` |
| **Lantern Stew**<br>`LanternStew`, icon `lamp` | 2<br>Three Bowls or Keep the Fire In | You need no camp to cook. A lit lantern will do, and it takes half the time. | A lit lantern counts as a fire for cooking only. Cooking takes 2 s in place of 4. | `WhyNotCook`, `StepPot`; the page asks `AtFire` or the lamp |
| **He Is Going to Eat**<br>`HeIsGoingToEat`, icon `bell` | 3<br>Lantern Stew | The first of the company to fall in a night gets up again with half their life, if they have eaten a cooked meal since the last dawn. | Once a night for the whole company, if a cook with this is in the world, the cook included: whoever is hearty (see Before the Dark) and falls stands up by themselves after 3 s with half their full health. It counts as a fall. Also for somebody alone, who would die after 5 s. | `StepPlayers` Players.cs:12 before `TimeLeft`; `Company.SupperEaten`, cleared at dusk and saved |

**The Kitchen Knife.** *For whoever knows how a thing is put together.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **Where the Joints Are**<br>`WhereTheJointsAre`, icon `knife` | 1<br>none | Every third stroke that you land finds a joint: it bites twice as deep, and the thing limps. | Counts strokes that land, not bodies and not echoes. The third does × 2 and slows what it strikes for 4 s: small to 0.5, leader to 0.75, great beast not at all. A blow that hurts the cook begins the count again. | `Crafts.Dealt`, `HasStruck`; `SlowUntil` on the foe |
| **Boiling Fat**<br>`BoilingFat`, icon `oil` | 1<br>Where the Joints Are | Kneel and call on your craft: a flask of lamp oil bursts 6 paces before you, and everything within 3 paces of it burns. | Craft key while kneeling. One flask, wait 4 s. After 0.5 s everything within 3 m of the place 6 m ahead burns, by `Ails.Light` as if from a burning piece without an edge (3 a second for 4 s). It lights no camp and harms no traveller. | `CraftMessage` → `Crafts.Call`; `Burn` of the gear |
| **Quick Hands**<br>`QuickHands`, icon `hand` | 1<br>Where the Joints Are | Dodge through a blow, and your next stroke finds a joint at once. | When `Avoids` lets a blow pass because of the dodge: for 2 s the next stroke that lands is a third stroke. | `Avoids` Combat.cs:93: `Crafts.HasSlipped(p)` |
| **Nothing Goes to Waste**<br>`NothingGoesToWaste`, icon `pork` | 2<br>Boiling Fat or Quick Hands | Each demon that you fell mends you a little, or whoever is hurt worst within 8 paces if you are whole. | 8 health, at most 24 for one stroke. By `Cure`, so a dead aura or a fallen friend gets none. | `Crafts.HasFelled` |
| **Sixteen Years**<br>`SixteenYears`, icon `cleaver` | 3<br>Nothing Goes to Waste | What you fell shows you the next joint at once. What limps limps longer, and everybody strikes it harder. | After the cook has felled a demon, the next stroke that lands within 2 s is a third stroke. Limping lasts 8 s. A limping demon is open by 1.4 to everybody, great beasts are not. Openness does not multiply: the largest of parry, candlelight and this counts. | `Crafts.HasFelled`; `open` where a blow is worked out |

### Professor

**The Physic Garden.** *Light. For whoever came to bring somebody home.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **The Wider Bed**<br>`TheWiderBed`, icon `ring` | 1<br>none | Your mending aura reaches 8 paces, and so do the herbs that you share out. | Mending aura and herb reach 8 m in place of 5. | `Means.MendReach`, `HerbReach`: Professor.cs:106, 144 |
| **Strong Infusion**<br>`StrongInfusion`, icon `heart` | 1<br>The Wider Bed | Your mending aura closes wounds nearly twice as fast, and loses less of its strength when something is near. | 1.4 health a second in place of 0.8, and 0.6 in place of 0.25 in danger. | `Means.MendRate`, `MendInDanger`: Professor.cs:145 |
| **The Deep Satchel**<br>`DeepSatchel`, icon `oil` | 1<br>The Wider Bed | The city gives you strength for six spells in place of four, and you carry nine herbs in place of six. | Strength up to 150, room for 9 yarrow. Learning it fills nothing: the city does. | `Means.Mana`; `Items.Capacity` |
| **Up You Get**<br>`UpYouGet`, icon `hand`<br>*company* | 2<br>Strong Infusion or The Deep Satchel | Your spell reaches the fallen as well: for the strength of two spells they get up with 40 health. | Target fallen, within 12 m and in sight: costs 50, they stand up when the spell arrives with 40 health. The Widow’s Thread runs on from it as usual. | `Healer.WhyNotReach`, `SendSpell` Professor.cs:63 → `StandUp` |
| **Bitter Leaf**<br>`BitterLeaf`, icon `yarrow` | 2<br>Strong Infusion or The Deep Satchel | A herb that you share heals more, makes whatever holds somebody let go, and for 8 seconds the small ones can neither stagger nor throw whoever had it. | 40 health over 8 s in place of 25, frees from a small one’s hold, `FirmUntil` = now + 8 for everybody whom it reaches. Can also be used on the unhurt while an enemy is within 30 m. | `ShareHerb` Professor.cs:88 |
| **The Walled Garden**<br>`TheWalledGarden`, icon `garden` | 3<br>Up You Get or Bitter Leaf | Stand still for 2 seconds, and your aura closes like a garden wall. No small one can step into it for 15 seconds, and it goes with you as long as you do not run. Again after 45 seconds. | Mending, slower than 0.25 m/s for 2 s, with an enemy within 20 m, wait over: a round barrier for small demons as wide as the mending reach, with her in the middle. Those inside are pushed out at 6 m/s. It ends after 15 s, when she is faster than 4.5 m/s, becomes her shadow or falls. She may cast and share herbs meanwhile. What was announced still lands, and blows reach in. Leaders and great beasts step over it. (Salt stands longer but does not walk.) | `Crafts.Step`; one circle in the list of barriers that small demons ask |

**The Late Shadow.** *Dark. For whoever has opened the letter and cannot close it.*

| Node | Cost, needs | What the player reads | Exact rule | Where |
|---|---|---|---|---|
| **The Long Shadow**<br>`TheLongShadow`, icon `shade` | 1<br>none | As your shadow you reach 7 paces. | Shadow aura 7 m in place of 5. | `Means.ShadowReach`: Professor.cs:170 |
| **More Mouths**<br>`MoreMouths`, icon `maw` | 1<br>The Long Shadow | Your shadow feeds on the four nearest in place of three, and bites deeper. | 3.25 health a second from each of the 4 nearest, in place of 2.5 from 3. | `Means.ShadowHarm`, `ShadowMouths` |
| **A Cheaper Bargain**<br>`CheaperBargain`, icon `scales` | 1<br>The Long Shadow | It takes less from you for each moment, and you may change twice as soon. | Costs 0.9 a second in place of 1.5. 3 s from one change to the next in place of 6. | `Means.ShadowCost`, `TurnWait`: Professor.cs:43, 160 |
| **What Small Things Fear**<br>`WhatSmallThingsFear`, icon `eye` | 2<br>More Mouths or A Cheaper Bargain | When you become your shadow, the small ones within it run from you for 3 seconds, and the leaders hesitate. | At the end of `TurnShadow`: small demons within the shadow’s reach flee 3 s, leaders hold back 1.2 s. By `Ails.Frighten`, so each at most once in 12 s, together with fear from gear. Announced blows of those who flee are taken back. | `FollowActs` Professor.cs:38 → `Frighten` |
| **Her Own Hands**<br>`HerOwnHands`, icon `claw` | 2<br>More Mouths or A Cheaper Bargain | As your shadow you strike with your own hands: further and harder, and while your strokes land it takes nothing from you. | As the shadow: Might × 1.6, reach + 0.5 m, and for 2 s after a stroke that lands the shadow costs nothing. | `Crafts.Dealt`, `ReachOf`; `StepShadow` |
| **No Longer Late**<br>`NoLongerLate`, icon `deep` | 3<br>What Small Things Fear or Her Own Hands | Your shadow goes before you now. It reaches 9 paces, feeds on six, bites deeper still, and no small one can stagger you in it. No lantern burns in your hand while it lasts. | 9 m, the 6 nearest, 4 health a second from each. Small demons’ blows do not stagger or throw her as the shadow. Her lantern goes out when she becomes it and cannot be lit until she turns back. | `Means`; `Crafts.StandsFirm`; `LanternMessage` Requests.cs:19 |

Text for the player stands in `Skills.cs` exactly as here. "Now" numbers of the Professor are those of `Healing` in R/Config/Tuning.cs.

---

## 5. The Professor's choice

### 5.1 The number

**Five points in the Late Shadow, and she heals no more.** `Skills.ShadowLimit = 5`, asked only through `Skills.LosesHealing(known)`.

- With 4 points she has the root, one or two small nodes, and possibly one strong one: a real shadow beside a healer's work.
- The fifth point can be a cheap node or a strong one. What counts is the sum, as the user asked. The last node (needs 7) always lies beyond it.
- The earliest moment is level 6, about the end of the first journey.
- Points in the light branch are not lost when she crosses. They sleep, and she can learn nothing more there.

### 5.2 What closes

She can heal nobody by her art, herself included:

| Way | What happens instead |
|---|---|
| Mending aura | Gone. When she is not her shadow she has no aura at all (`AuraKind.None`), and the ring is not drawn |
| Healing spell | Gone. See Unmending below |
| Shared herb | Gone. She still notices and gathers yarrow and can give it to others, but in her own hand it does nothing: "It wilts between your fingers." This also closes eating it |
| Widow's Thread, Long Leash, the Candle | Turn round, section 6.2 |
| Gear that heals others or her | Sleeps, section 6.1 |

**What stays open:** linen, food, rest by a fire and inside walls, and whatever others do for her. They heal her, she does not heal. She may hand linen to a companion and may raise the fallen with her hands, as anybody can. Health won back by striking (`Owed`) stays too: it belongs to the exchange of blows. If the user wants it stricter, linen is one line in `Use`.

**One door for all of it.** Every healing that somebody causes goes through

```
/// <summary>Heals somebody by the doing of somebody else. A Professor who has closed her hands does it no more, by whatever means.</summary>
internal double Cure(ServerPlayer by, ServerPlayer to, double health)
{
    if (!by.Means.MayHeal || !to.IsUp) return 0;
    double before = to.Health;
    Heal(to, health);
    return to.Health - before;
}
```

`Heal` stays for what has no doer: linen, food, rest. The gear design calls this question `Means.CanBeMendedByOwn`; it is the same one, keep one name. Change to `Cure`: Professor.cs `Soothe`, `ShareHerb`, `MendByAura`; Charms.cs `GiveBack`, `RingForSupper`, `PayIndulgence`; Things.cs grove (owner); gear that heals; the cook's nodes. What a spell or a herb has already begun in somebody (`Soothing`, `Herb`) runs out as begun.

### 5.3 What she gets for it

At once with the crossing, without a node of its own. The page lists it under "What the shadow gives for it":

1. **Her strength feeds it.** As long as she has any, the shadow takes its price from her strength (mana) and not from her health. 100 last 67 s at 1.5 a second, or 111 s with A Cheaper Bargain. The city alone fills it, as before.
2. **The spell turned round: Unmending.** Same key, same 25 strength, same 3 s and 12 m, only as her shadow: one enemy in sight loses 40 health when the spell leaves her hands, outside the lid on harm without a blow, because it is one act with a price. A small one is held fast 1.5 s, a leader or great beast loses only the health. It is no blow: no riposte, no health won back, no hit-stop.
3. **She changes as she likes:** 1 s from one change to the next in place of 6 or 3. The act itself still takes 1.5 s in which she can be struck.

### 5.4 The numbers of the shadow

The aura was balanced against one great beast. Against a pack it would take 2.5 a second from every demon at once, without a stroke. So from now on **it feeds only on the nearest few**. Against a single beast nothing changes.

| | Reach | From each, a second | How many | Costs her |
|---|---|---|---|---|
| As she begins | 5 m | 6 | 3 | 1.5 |
| The Long Shadow | 7 m | 6 | 3 | 1.5 |
| and More Mouths | 7 m | 7 | 4 | 1.5 |
| and A Cheaper Bargain | 7 m | 7 | 4 | 0.9 |
| and No Longer Late | 9 m | 8 | 6 | 0.9 |

These are not the numbers that this design began with (2.5 from each, up to 4). The owner played those and found them too weak. How many she feeds on is as it was: with five from the start she was stronger among many than the cook, measured with `-- ring` in `unity/Tools/Balance`. What stands below about her share of the harm was worked out with the old ones, and has to be worked out again when the skills are built, and so has the lid on great beasts in 5.5.

"Nearest" is by distance less radius, great beasts count as one, chosen anew in every tick without allocation (an array of 6 kept in `GameServer`, filled by insertion).

### 5.5 Is she the weakest?

From a sum of strokes, breath and calling, one who can strike 6 seconds in 10 (`power.py`; no dodges, no nodes of the other callings, demons do not fight back):

| Harm a second | One enemy, level 1 | Ring of five, level 1 | One, level 12 | Ring of five, level 12 | Health / hide, level 12 |
|---|---|---|---|---|---|
| Soldier, sword | 13 | 21 | 16 | 25 | 144 |
| Farmer, axe | 12 | 18 | 15 | 22 | 122 |
| Merchant or cook, knife | 9 | 11 | 11 | 14 | 122 |
| Professor without her shadow | 5 | 6 | 6 | 8 | 89 |
| Professor as her shadow | 8 | 14 | 14 (whole branch) | 32 (whole branch) | 89 |

The truth to tell the player:

- **At the start she is the weakest of all,** with the shadow too, against one enemy. This must stay so and stays tested.
- **A Professor of the garden stays the weakest arm to the end.** Her worth is that the others do not fall.
- **A Professor of the shadow becomes the best of the company against many at once,** and only average against one strong enemy. She bears the least of all, must stand in the middle to do it, and can close no wound. The nodes of soldier and farmer, not in this table, bring those two near her against a ring.

The lid of the gear design (12 a second from one demon and 8 from one great beast, for fire, barbs and all shadows together) was set when a shadow took 2.5 to 4. From a demon one shadow still never reaches it. From a great beast one takes 9 now, so that lid has to be 14 or more when it is built, or it would undo what the owner asked for.

Tune by `ShadowMouths` first and `ShadowHarm` second. The target is in section 14.

### 5.6 The words of the warning

Where the next node would close her hands, its card carries a line in ember from the moment when she could afford it: **"This closes your hands."** On the first press nothing is learned. A box opens in the page:

> **This closes your hands**
>
> You have 4 points in the shadow. With this one you will never again heal anybody by your art, yourself included: not by your aura, not by your spell, not by a herb. What you know of the garden sleeps.
>
> The shadow gives something for it. Your strength feeds it before your blood does, your spell is turned round and wounds, and you may change as often as you like.
>
> It can only be undone inside walls, by forgetting everything, for 60 coin.
>
> [ Not yet ]   [ Close them ]

"Not yet" has the focus. Escape, B and any blow that lands on her close the box and nothing happens. The number in the first line, and the price, are worked out. If she has a named piece that heals or a trophy that would turn, a further line names it: "*The Widow's Thread* will turn round with you."

Afterwards the company is told: "Ada has closed her hands. She heals nobody any more." In the list of the company her line carries "heals no more" from then on, so that nobody waits for her in a fight.

From the third shadow point on, the head of the branch counts: "3 of 5 points. At five you heal nobody any more."

---

## 6. Named pieces and trophies at the limit

### 6.1 Gear

| Piece | Before the limit | After it |
|---|---|---|
| Heals others, or its owner (today only the quality *Thirsting*; no named piece heals) | Works | Its healing sleeps, by `Cure`. All else that it does goes on. The page adds the words of the gear design: "It has nothing to say to you any more." The same rule holds for any piece made later |
| Acts all round (Winterkeep's cold) | Its own reach and numbers. Never made larger by her nodes. She can carry it as her shadow, and both work side by side | The same |
| Strengthens her shadow, if the gear design makes one | Adds to the numbers of `Means`, within reach 10 m, 5 a second, 6 enemies | The same, and it is the natural find for her |

**Gear never gives or takes shadow points.** Nothing that one can pick up may close her hands, and nothing that one can lay down may open them.

### 6.2 Her five trophies

`Trophy` gets an optional second pair of texts `EffectClosed`. The page and the great moment show it when `!Means.MayHeal`. Two of the five need no change.

| Trophy | With closed hands |
|---|---|
| The Long Leash | "Whatever you struck last with your own hand stays within your shadow, as far as 30 paces away." (60 when deepened). It counts as one of the mouths |
| The Widow's Thread | "When your spell wounds something, the thread runs on: the nearest other enemy within 8 paces loses half as much." (as much when deepened) |
| Briar of the Boundary | Unchanged. Its own 5 or 8 m |
| The Name It Never Used | Unchanged |
| The Candle That Would Not Light | "When you turn back from your shadow, half of the life that it took from you is taken from every enemy within its reach." (all of it when deepened). Only life counts, not strength |

---

## 7. Death, forgetting, old saves

### 7.1 Death

The level is the world's. A new character of any calling begins with all points unspent, wherever they appear, and is told so by counsel: "Your company is level 6. There are 5 points for you to spend: {Craft}." Lost with the dead are name, choices, trophies, gear, coin and pack, and the grave stays.

This keeps death final for all that is personal, and it never makes a friend useless. Against a company of level 6, a beginner of level 1 in step IV would die again at once. **This choice belongs to the user** (section 18). To make a death cost growth, give a new character fewer points in the one place where `PointsAt(level)` is asked for them.

Considered and left out: taking experience from the company at a death. It would punish three for the mistake of one.

For somebody alone the same holds: the world goes on, and so does its level.

### 7.2 Forgetting

Inside the walls of the city or the abbey (`Map.IsSanctuary`), on the page of the craft: "Forget everything you have learned, 60 coin". All of it at once, points come back, two presses.

- Price: 60 for the first time, 60 more each time after, 300 at most. It counts for the character (`Forgotten`).
- For the Professor it opens the hands again. Her aura returns to mending unless she is her shadow at the moment.
- What a node had given beyond the ordinary is cut: strength to 100, yarrow and tripwires above the ordinary room stay but cannot be added to.
- It is a way to spend coin that does not add power, which the economy needs.

### 7.3 Old saves

- **Character without `learned`:** nothing learned, nothing spent. Everything else is as it was.
- **World without `company`:** `Growth.OfOldWorld(stage, slain, day)`. A world at stage 4 on the fifth day with one beast slain begins at level 4, one that has seen everything at level 9. Clues are not counted, because the world does not know them; they can be read again for experience.
- **The two files disagree** (the world is saved apart from its characters, and a crash may lie between): on loading, `Skills.Put` keeps what fits, in the order in which it was learned. Save the world **before** the character when somebody learns, so that this never costs anybody a node in practice.
- A character whose list held five shadow points and is cut to four can heal again. That is right.

---

## 8. New classes in the rules

New folder `R/Craft/` (with `.meta` files):

| File | Holds |
|---|---|
| `Skills.cs` | Ready. `SkillId`, `Skill`, `SkillBranch`, `Skills` with `Of`, `Get`, `WhyNotLearn`, `ClosesHands`, `LosesHealing`, `Put` |
| `Means.cs` | Ready. All numbers of one traveller. Server and client work them out from calling, level and list, so they are not sent |
| `Growth.cs` | Ready. Levels, worth of deeds, `Company` |
| `Crafts.cs` | To write. Every effect of every node, called from the few places where one can matter. The pattern is `Charms` |
| `CraftState.cs` | To write. What nodes remember about one player |
| `S/GameServer.Growth.cs` | To write. `Earn`, `Learn`, `Forget`, dawn, clues |

`Names.Skills` in R/Items/Names.cs, with a `Name(this SkillId)`.

**`ServerPlayer`** gets `SkillId[] Known` (replaced, never changed), `Means Means`, `CraftState Craft`, `bool IsHearty`, `int Forgotten`, and `FullHealth => Means.Health + (IsHearty ? Means.HeartyMeal : 0)`. `Renew(int level)` makes `Means` again. Call it after loading, learning, forgetting and a new level. When full health sinks (first light after a meal), clamp `Health`.

**Replace the calling by the means** where a number is asked: Combat.cs:205 (`Might`), Connections.cs:124 (health, mana), Dev.cs:18, Professor.cs:202 to 207 (mana), Charms.cs:368 (health, use `FullHealth`). `Hide`, `Guard`, `ParryTime`, `Effort`, `Breath`, `Pack` and `SellShare` stay with the calling, because no node changes them. So `PlayerStep` keeps asking `Callings.Get(b.Calling)`, and nothing has to be predicted anew. `Items.Capacity(item, calling)` gets a third argument, the list of what is known, for yarrow (9) and tripwires (8).

**Gone before anything is built on it:** the numbers read from the environment in Callings.cs:83 and 86 and Professor.cs:10.

```
internal sealed class CraftState
{
    public double FirmUntil, FormReadyAt, ReapingUntil, SlippedUntil, RootsReadyAt, CallReadyAt, FreeUntil, UnseenUntil;
    public double GardenUntil, GardenReadyAt, StillSince;
    public int Strokes;                 // that have landed, for the joint
    public bool HasBought;              // a leader, this night
    public readonly double[] Felled = new double[3];
    // Of the present stroke. Cleared where p.Struck is cleared, S/GameServer.Players.cs:59.
    public bool IsPaid, IsAnswer, IsJoint, HasWonBack, HasBreath; public int CoinBack; public double Mended, Cost;
}
```

`ShapeOf` runs on the client too, so whether he is reaping or answering must be known there: both are in the small list of section 10.

`Crafts` asks `Has(p, SkillId)` by a bit mask (`ulong` made in `Renew`, 52 bits), so that a tick costs nothing and allocates nothing.

### 8.1 The questions of `Crafts`, and who asks

| Method | Asked by | Nodes |
|---|---|---|
| `Dealt(p, foe, blow)` factor, at most 3 | `Land`, only for the stroke itself | First Through, Answer in Kind, Cash Down, Knife under the Table, Joints |
| `HasStruck(p, foe, blow)` | `Land`, foe alive | Covering Shot, Grain Falls, Joints, Own Hands |
| `Crowd(p, nth)` factor in place of the fall-off | `Attack` | Wide Swathe |
| `HasFelled(p, foe)` | `Land`, death by this player's stroke or quarrel | Cash Down, Harvest, Nothing Goes to Waste, Sixteen Years |
| Reach and half arc | `Strokes.ShapeOf`, one function for gear and trees, so that server and picture agree. Reach + 1.0 m at most in all | Answer in Kind, Harvest (half arc π, beyond the lid of 2.0), Own Hands |
| `StandsFirm(p, foe)` | `Receive`, before `Begin(Stagger)`, together with the grace after a stagger of the packs design | Form on Me, Bitter Leaf, Plough On, No Longer Late |
| `CannotBeMoved(p)` | throw and drag | Shoulder to Shoulder, and all of `StandsFirm` |
| `CallsOn(foe)` a player or null | where a turn is given | Hold the Gate, Covering Shot |
| `StaresDown(pack)` | where nerve grows | I Know That Look |
| `Drag(foe)` factor of speed | step of a demon | Ground Takes Sides, limping |
| `IsWalled(x, z)` | the list of barriers for small demons | Walled Garden |
| `IsUnseen(p)` | `LookAtPrey` | Not Me, Him |
| `HasSlipped(p)` | `Avoids` | Quick Hands |
| `IsFailing(p)` | end of `Hurt` | What Was Promised |
| `Offers(p)`, `MoreMaterial(muster)` | drops | Two Offers, Nothing Is Waste |
| `Call(p)` | `CraftMessage` | Throw Them, Has a Price, Boiling Fat |
| `Step(p)` | `StepPlayer`, beside `_charms.Step` | Form on Me, Break Through, Walled Garden, Keep the Fire In |

`StandsFirm` skips the stagger on the server alone. The client learns it with the next snapshot, as it learns of a stagger today, so nothing is predicted wrongly.

### 8.2 The shadow, written out

```
private void StepShadow(ServerPlayer p)
{
    Means m = p.Means;
    double cost = p.Craft.FreeUntil > Now ? 0 : m.ShadowCost * Dt, blood = cost;
    if (!m.MayHeal) { double s = Math.Min(blood, p.Mana); p.Mana -= s; blood -= s; }
    double paid = Math.Min(blood, Math.Max(0, p.Health - Healing.ShadowLeaves));
    if (blood > 0 && paid <= 1e-9) { /* lets go of her, as now */ return; }
    p.Health -= paid; p.ShadowTook += paid;
    if (Map.IsSanctuary(p.Body.X, p.Body.Z)) return;
    double share = blood <= 0 ? 1 : 1 - (blood - paid) / cost;
    int n = NearestFoes(p.Body.X, p.Body.Z, m.ShadowReach, m.ShadowMouths, _mouths);   // the leash may add one that is further away
    for (int i = 0; i < n; i++) Drain(_mouths[i], p, m.ShadowHarm * Dt * share, DrainSource.Shadow);
}
```

`Drain` is the gear design's new form of `Waste` for demons and beasts alike. Until it exists, `Waste` serves. A death in the shadow counts for experience and goods. It does not count as felled by a stroke.

### 8.3 The spell

`Healer.WhyNotCast` gets the `Means` (cost 25, or 50 for the fallen with Up You Get) and answers for closed hands. New beside it, `Healer.WhyNotUnmend(Body b, double mana, double wait, in Quarry? q, IPhysics physics)`, asked by both sides:

| Case | Words |
|---|---|
| Hands closed, not the shadow | "Your hands are closed. Only your shadow still knows the spell." |
| Waiting | "Not so soon after the last." |
| Too little strength | "Your strength is spent. It returns when you walk into Gravehaven." |
| Nothing there, too far, out of sight | "There is nothing there." "It is too far away." "You cannot see it from here." |
| Fallen, with Up You Get, under 50 | "It takes the strength of two spells to lift somebody." |

`CastMessage.Target` may now be the id of a foe. `BeginCast` chooses the question by `Means.MayHeal`. Predicted as before, since the act is the same `Cast`.

### 8.4 The aura without an aura

- `enum AuraKind { Mending, Shadow, None }`, the new one at the end. `ServerPlayer.Casts` then needs no change.
- `Boons.Closed = 4`, set in `Charms.Step` from `Means.MayHeal`. `PlayerStep.FinishAction` at the end of `TurnLight`: `b.Aura = (b.Boons & Boons.Closed) != 0 ? AuraKind.None : AuraKind.Mending`. This is the only change in the predicted step.
- `Healer.WhyNotTurn` with `to == Mending`: refused as "You are yourself already." when the aura is `Mending` or `None`. The client goes on sending `Mending` for "back to myself". `None` in a message is refused by the check.
- `Fall`, `MakePlayer` and `Forget` set the aura at rest: `Means.MayHeal ? Mending : None`.

---

## 9. What this needs from the other designs

**From the packs.** The names are proposals, the meaning is not:

| Need | Meaning |
|---|---|
| `IFoe`: id, place, radius, height, health, full health, rank small, leader or great | One list for strokes, shadow, thorns, fire |
| `Break()`, `Push(dx, dz, metres)` | As in the gear design: takes back an announced blow and the right to strike, and moves a body as far as it can stand |
| `Ails.Nail`, `Ails.Frighten`, `Ails.Light` | As there, with its rests (afraid again after 12 s, proof 8 or 15 s after having been held). *Held fast* in this document is always `Break` and `Nail` together. `Nail` needs a length as an argument |
| A new state, `Limping`, with `LimpUntil` | Pace 0.5 for a small one, 0.75 for a leader. One more cause in `Ails.Pace`, where the slowest counts. The farmer's ground (0.55) is another |
| A circle in the list of *barriers* | The Walled Garden, beside the Shut Gate and the Midwife |
| `Lure(x, z, seconds)` | With a rest of 20 s for each |
| `Drain(foe, by, harm, source)`, `Fall(by)` | Harm without a blow, and the end of a demon |
| `Pack.Chosen`, its state, and `Depart()` | Whom it has chosen, whether it stalks or presses, and leaving for the night. The wave of a pack that was bought is spent |
| `PackEnd` with the wave, its `Weight`, and elites slain | For experience, goods and the merchant |
| Blows that throw, drag or seize know the rank of their owner | For all "small ones cannot" nodes |

"In a fight" and "in danger" mean a pack in Press within 45 m, as the packs design has it. Loot and packs name some of these things differently (`Push` and `Shove`, `Break` and `Hush` with the turn given back, `Suffer` and `Land`). Whoever builds step 1 chooses one name for each.

**The call** (key Y, LB + A) belongs to everybody and stays as it is. Form on Me is something else: it needs no key, gives firmness, and the two waits run side by side. **Salt** keeps small ones out for 142 s where it lies. The Walled Garden lasts 15 s and walks.

**From the gear.** `Land`, `Ails` and `ShapeOf` as above. Three points where the two designs meet:

- `Means` is one class. Here it is made from calling, level and skills. The gear in the hand joins it as a second argument, `Means.Of(calling, level, known, hand)`, and then holds `Strength` (with this `Might` inside), `Tempo`, `Reach` and `Arc` too. No node here changes the tempo.
- *The Executor* saves a piece from the grave. A named piece saved in this way does not go back among those that can be found.
- *Two Offers* makes the find twice. A named piece may be only one of the two. If the other is taken, it goes back among those that can be found.
- It proposes a node for the soldier with cheaper iron. I left it out: his ten have a use in every fight.

**From the map.** The step where one stands, to write "There is little left to learn in the Bells' Reach", with the name of the step.

---

## 10. Messages and the wire

**`Protocol.Version`** goes up once, together with packs and gear.

**From the client.** Class, check, reading, writing and handling for each:

| Message | JSON | Check | Handling |
|---|---|---|---|
| `LearnMessage(SkillId Skill, bool Sure)` | `{"t":"learn","skill":"hold_the_gate","sure":false}` | Known id | On their feet, `!IsInAFight`, not struck for 4 s, else "Not while something is trying to kill you." Then `WhyNotLearn`. If `ClosesHands` and not `Sure`: refused, "This closes your hands. The page asks you first." |
| `ForgetMessage` | `{"t":"forget"}` | none | On their feet, inside a sanctuary, something learned, enough coin |
| `CraftMessage` | `{"t":"craft"}` | none | `CanAct`, then `Crafts.Call`. "You have learned nothing that answers to a call." |

`AuraMessage` is valid for `Mending` and `Shadow` only.

An altered client gains nothing: the server holds the list, counts the points, asks the same question, and refuses the deciding point without `Sure`. More than 20 malformed messages close the line, as today; a refusal is not malformed.

`Learn`: add to `Known`, `Renew`, `SaveWorld()`, then `Save(p)`, toast "You have learned Quickthorn.", and for the lock the words to all.

**To the client:**

| What | Where |
|---|---|
| Full health | `SelfState.MaxHealth` becomes a number that is set. Packed: `Numbers[25]`, JSON `"full"` |
| Experience | `SelfState.Experience`. Packed: `Numbers[26]`, JSON `"xp"`. The level follows from `Growth.LevelAt` |
| What is known, times forgotten | In the belongings: `"learned":["the_long_shadow"]`, `"forgot":0`. Names only |
| Strength at most, all reaches | Not sent. `SelfState.Means`, made when the belongings or the level change |
| Hearty meal, reaping, firm, garden, wait of the craft key | One small list in the belongings: `"craft":{"wait":7,"garden":true,"reaping":true,"answer":true}`, whole seconds rounded up, like `Rites` |
| Radius of an aura, for everybody who sees it | `EntityState.Reach` (double?, metres), `Field.Reach = 4194304`, JSON `"reach"`, only for Professors. `Bare`, which only beasts use today, tells for a player that the garden is walled |
| Heals no more | `PartyMember.Closed`: bit 32 of the byte that holds calling and `Down` (SnapshotWire.cs:171 and 305), JSON `"closed"`. The packs' `Chosen` takes 64 |
| A new level | `LevelEvent(int Level)` to all, `{"e":"level","level":4}` |

**The bits of `TraitsOf`:** `Aura` needs two bits, 20 and 21. `Boons` moves from 11 and 12 to 22 to 29, which also ends the danger of a third boon turning into `Grounded`. 11 and 12 stay empty.

The order that fits the gear design: `Tempo` is number 24, then these two, so `NumberCount` is 27. Of the fields of `EntityState` it has taken 524288, 1048576 and 2097152. If the trees are built before the gear, leave its places free.

**Cost.** Experience is one number of 8 bytes at the end of each pack. The belongings are sent again only when somebody learns.

---

## 11. Saves

| File | Field | Read back |
|---|---|---|
| Character | `"learned": ["the_long_shadow", ...]` in the order of learning | Unknown names dropped, then `Skills.Put(calling, list, PointsAt(level))` in `MakePlayer`, where the level is known |
| Character | `"forgot": 1` | 0 to 99 |
| Character | `"hearty": true` | Cleared if the world is in `Day` when they join |
| World | `"company": {"xp": 640, "clues": ["wagon_ledger"], "supper": false}` | xp from 0 to 3940. Missing: `OfOldWorld` |

`CharacterSave.Learned` is a new `List<SkillId>` for each save, since another thread writes it. `DeathReport` gets `Level` (0 when unknown), for the page of the end.

---

## 12. The page

### 12.1 Where

A fifth tab **"Craft"** in `JournalPage`, second in the row: Pack, Craft, Trophies, Accounts, Yourself. Also opened by a key of its own, `PlayAction.Craft`: **K**, and on the gamepad LB + View (`<Gamepad>/select`, `withShoulder: true`). K is free in the table of today, and the packs design takes Y and LB + A. Whoever merges must look whether the Professor's client or the map has taken it; N is the second choice. The craft that is *called on* is the present key of the cook, G and LB + X, whose label becomes "Your craft": **beside a lit fire** (3.6 m) it opens the page of pot and forge, as the gear design wants, for everybody. **Elsewhere** it sends `CraftMessage`, except for the cook, who gets the pot as today unless they kneel and know Boiling Fat.

`PlayAction` and `Bindings.All` are read by the same index, so add both entries at the same place, before `Debug`.

### 12.2 What it looks like

Laid out for 2560 × 1440, 2,150 wide and about 1,100 high inside. It needs no scrolling at the usual size, and scrolls when the interface is enlarged.

```
Journal
Pack   Craft   Trophies   Accounts   Yourself
------------------------------------------------------------------
Level 6      [=======---------]      2 points to spend
             There is little left to learn in the Bells' Reach.

THE PHYSIC GARDEN                      THE LATE SHADOW
Light. For whoever came to bring ...   Dark. For whoever has opened the letter ...
                                       3 of 5 points. At five you heal nobody any more.
        [ The Wider Bed  1 ]                   [ The Long Shadow  1 ]
          |            |                         |              |
[Strong Infusion 1][Deep Satchel 1]     [More Mouths 1][A Cheaper Bargain 1]
          |     X      |                         |      X       |
[ Up You Get  2 ][ Bitter Leaf  2 ]     [What Small ... 2][Her Own Hands 2]
          |            |                         |              |
      [ The Walled Garden  3 ]                 [ No Longer Late  3 ]
------------------------------------------------------------------
Return       First More Mouths or A Cheaper Bargain.
```

- **A card** is a `Button` with the class `skill`: icon 50, name in `line-name`, cost as small lozenges, the full effect in `line-blurb`, and beneath it, small, "For a company" where that holds. Two cards share a row at 500 wide each, a single one is centred at 620. The longest text has 248 letters: six lines at 500.
- **Four looks,** never by colour alone: *known* (ember name, filled lozenges, ember line at the left edge), *can be learned* (bone, hollow lozenges, bright border), *not yet* (dim name, readable text), *asleep* (known, but her hands are closed: dim, struck by a thin line, "Sleeps").
- **Lines between cards** are drawn by one element behind them with `Painter2D`, from the foot of what is needed to the head of what needs it: ember when both are known, dim otherwise. Ask for places in `GeometryChangedEvent` and `MarkDirtyRepaint`.
- **Every card can be reached and pressed,** also one that cannot be learned: `SetEnabled(false)` would hide it from keys and gamepad. A press on it plays `refuse` and writes the answer of `WhyNotLearn` in the foot. The answer also stands there as soon as the card has the focus or the pointer.
- **Learning takes two presses.** The first arms the card: "Press again to learn it." It is disarmed after 4 s, or when the focus moves. For the Professor's deciding node the first press opens the box of 5.6 in place of that.
- **Foot, inside walls only:** "Forget everything, 60 coin", as a small word, two presses.
- For somebody with nothing to spend the head says "The next point comes at level 7." At level 12: "The company has learned what the road can teach."

### 12.3 Keys

| | Mouse | Keyboard | Gamepad |
|---|---|---|---|
| Move | Pointer | Arrows | Stick or cross |
| Learn | Click twice | Enter twice | A twice |
| Next tab | Click | Z, X | LB, RB |
| Close | Return | Escape, Tab, K | B, View |

UI Toolkit moves the focus by place, which suits a grid. Name each card `skill-` + id, so that `Relist` finds it again. `K` closes the page when this tab is open, and changes to it from another tab. The first focus is the first card that can be learned.

`KeyOf` for this tab: level, tenth part of the progress, `learned`, armed card, open box, coin when inside walls, `Boons.Closed`, and the last refusal. Leave health and hunger out of it, or the page is made anew all the time.

A blow closes the page (Visit.News.cs:25). Learning needs no pause in a world of one's own.

### 12.4 While playing

- **Beneath the breath gauge** a line of 3 pixels in ember, the way to the next level. It shows for 5 s after something was earned and then fades.
- **An unspent point:** "1 to learn  K" in small ember beside the purse, all the time outside fights.
- **A new level** waits until no fight is on (`_danger.Phase == 0`, as trophies wait) and then comes as counsel: title "Level 4", text "The company has grown. There is a point for you to spend: {Craft}." It does not stop anybody.
- **Things that last** go where "Spared, once" stands today (`_state`): "Reaping", "The garden holds", with what the packs design shows for the chosen first.
- **The craft key** appears beside the rites with its wait, for whoever knows something that answers.
- **"Yourself"** shows level and what is known. For a Professor with closed hands the first two lines of "What only you can do" are replaced by "Heals nobody any more" and "A spell that wounds. The strength for it returns only on entering Gravehaven". The perks in `Callings` are not changed.
- **The end** (`MomentView.ShowDeath`): "What the company has learned is not lost. It is level 6, and whoever comes next may choose afresh."

---

## 13. Icons, sounds, looks

**21 new drawings** in the form of `Icons.Sources`, tried in a picture (`icons.png`) by a drawing program of my own, not by Unity's `Painter2D`. The rest use drawings that exist.

```
["gate"] = "M10 43 V20 C10 6 38 6 38 20 V43;1.2 M17 43 V13;1.2 M24 43 V10;1.2 M31 43 V13;1.2 M10 22 H38;1.2 M10 32 H38;2 M6 43 H42",
["shield"] = "M24 5 C30 9 36 10 41 10 C42 26 36 37 24 44 C12 37 6 26 7 10 C12 10 18 9 24 5 Z;1.2 M24 11 V37;1.2 M12 21 H36",
["banner"] = "2 M12 45 V4;M12 7 H40 L33 16 L40 25 H12;!M21 11 L23 15 L27 16 L23 17 L21 21 L19 17 L15 16 L19 15 Z",
["sweep"] = "2.2 M7 36 C4 14 28 2 42 18;1.2 M13 38 C11 22 26 11 37 22;!M44 27 L35 22 L43 13 Z;1 M20 39 C19 30 26 23 32 27",
["eye"] = "M4 24 C12 11 36 11 44 24 C36 37 12 37 4 24 Z;!M24 17 C28 17 31 20 31 24 C31 28 28 31 24 31 C20 31 17 28 17 24 C17 20 20 17 24 17 Z;1 M8 13 L12 17 M24 7 V12 M40 13 L36 17",
["mask"] = "M9 12 C18 8 30 8 39 12 C41 28 33 40 24 43 C15 40 7 28 9 12 Z;!M14 20 C18 17 21 19 22 23 C18 25 15 24 14 20 Z;!M34 20 C30 17 27 19 26 23 C30 25 33 24 34 20 Z;1.2 M18 33 C22 30 26 36 30 32",
["scales"] = "M24 6 V41;M9 13 H39;1.2 M9 13 L4 28 M9 13 L14 28;1.2 M39 13 L34 28 M39 13 L44 28;!M3 28 H15 C14 34 4 34 3 28 Z;!M33 28 H45 C44 34 34 34 33 28 Z;2 M15 42 H33",
["purse"] = "M18 16 C6 26 7 42 24 42 C41 42 42 26 30 16 Z;M16 16 H32;1.2 M18 16 L14 7 L21 11 L24 6 L27 11 L34 7 L30 16;!M24 24 C28 24 30 27 30 30 C30 33 28 36 24 36 C20 36 18 33 18 30 C18 27 20 24 24 24 Z",
["chest"] = "M6 24 V41 H42 V24 Z;M6 24 C6 12 10 9 16 9 H32 C38 9 42 12 42 24;1.2 M14 10 V41 M34 10 V41;!M20 21 H28 V30 H20 Z",
["hedge"] = "1.8 M3 34 C10 18 18 18 24 30 C30 42 38 40 45 20;1.4 M3 22 C12 34 20 36 27 22 C32 12 38 12 45 32;!M11 24 L7 16 L15 22 Z;!M21 26 L25 17 L26 28 Z;!M33 38 L35 46 L38 37 Z;!M36 14 L40 6 L40 17 Z;!M12 32 L10 41 L17 34 Z",
["root"] = "2 M24 4 V20;1.8 M24 18 C22 28 12 28 7 42;1.8 M24 18 C26 28 36 28 41 42;1.5 M24 20 C24 30 21 36 22 45;1.2 M15 30 C12 31 9 30 5 32;1.2 M33 30 C36 31 39 30 43 32;1 M10 10 H38",
["furrow"] = "M4 16 H44;1.4 M20 16 L7 44;1.4 M28 16 L41 44;!M24 18 L29 32 L24 45 L19 32 Z;1 M8 11 V16 M14 9 V16 M34 9 V16 M40 11 V16",
["scythe"] = "2.4 M14 45 L32 6;!M32 6 C18 3 8 10 4 22 C13 14 23 13 30 13 Z;1.6 M24 24 L32 28",
["cleaver"] = "!M8 10 H36 V27 H14 C10 24 8 17 8 10 Z;2.8 M34 24 L43 42;1.2 M12 32 L20 40 M20 32 L12 40",
["hand"] = "M14 44 V31 C9 27 7 21 9 19 C12 17 15 23 17 25 V9 C17 5 22 5 22 9 V20 V6 C22 2 27 2 27 6 V20 V8 C27 5 32 5 32 8 V22 V13 C32 10 37 10 37 13 V30 C37 36 34 39 34 44 Z",
["garden"] = "M6 42 V28 H42 V42 Z;1 M6 35 H42 M15 28 V35 M24 35 V42 M33 28 V35;1.4 M24 28 V12;!M24 16 C15 16 13 9 13 6 C21 6 24 10 24 16 Z;!M24 20 C33 20 35 13 35 10 C27 10 24 14 24 20 Z",
["ring"] = "M24 5 C35 5 43 13 43 24 C43 35 35 43 24 43 C13 43 5 35 5 24 C5 13 13 5 24 5 Z;!M24 12 C27 16 27 20 24 23 C21 20 21 16 24 12 Z;!M24 25 C28 28 28 33 24 36 C20 33 20 28 24 25 Z;!M12 24 C16 21 20 21 23 24 C20 27 16 27 12 24 Z;!M36 24 C32 21 28 21 25 24 C28 27 32 27 36 24 Z",
["shade"] = "1.4 M15 44 V24 C15 13 27 13 27 24 V44;1.4 M21 6 C25 6 25 13 21 13 C17 13 17 6 21 6 Z;!M27 44 L30 24 C32 16 41 18 41 27 L45 44 Z;!M35 8 C40 8 40 16 35 16 C30 16 30 8 35 8 Z",
["maw"] = "M5 15 C16 8 32 8 43 15 C45 32 34 42 24 42 C14 42 3 32 5 15 Z;!M9 17 L14 18 L12 26 Z;!M18 18 L24 18 L21 29 Z;!M27 18 L33 18 L30 28 Z;!M35 18 L40 17 L37 25 Z;!M15 37 L18 29 L21 39 Z;!M27 39 L30 30 L33 37 Z",
["claw"] = "!M9 5 C15 16 14 30 6 43 C10 28 10 16 9 5 Z;!M20 3 C27 16 26 32 17 45 C22 30 22 17 20 3 Z;!M31 4 C38 17 37 31 29 44 C33 30 33 17 31 4 Z;!M41 8 C46 19 45 30 39 40 C42 29 42 19 41 8 Z",
["deep"] = "M24 5 C13 7 11 16 11 25 C11 34 8 40 4 45 H44 C40 40 37 34 37 25 C37 16 35 7 24 5 Z;!M17 21 L23 24 L17 26 Z;!M31 21 L25 24 L31 26 Z;M14 11 C9 10 7 6 8 2 M34 11 C39 10 41 6 40 2;1.2 M18 45 L20 34 M24 45 V32 M30 45 L28 34",
```

**Sounds,** all with recordings that exist: a level `quest`, learning `ui_accept` then `trophy_gain` at half volume, closing the hands `turn_shadow` (the Professor's), form on me `bell`, coin thrown `coin`, fat `fire`, roots `branch`, garden `gather`. Nothing new for the list of 70.

**Looks.** The rings of the Professor take `Reach` in place of 5 m, for her and for everybody who sees her. The walled garden is the mending ring with a second, brighter edge. Closed hands: no ring at all. Reaping: the ordinary trail of the blade in ember. Coin: `Specks` as sparks, and the small ones play "worry" on the ground. Roots and thorns: the mesh of `Reeds`, dark. A level: 24 motes of ember round each traveller, once. All of it can be left out at first without harm to the rules.

---

## 14. Bots and balance

**Bots.** `Fighter` gets `Build` (a level and a list). `B/Builds.cs` holds for each calling a build for each branch at levels 6 and 12, and for the Professor garden, shadow at 4 points, shadow whole. Dev commands for it, only with `AllowDevCommands`: `level <n>`, `xp <n>`, `learn <name>` (without asking for points), `forget`.

What bots must be able to do so that nodes count at all: hold the guard for a second when companions are apart (soldier), run in a curve with the pack behind (farmer), throw coin when three or more are within 8 m (merchant), stand still in the middle of hurt friends (garden), become the shadow when three or more are within reach and leave it at 30 health (shadow), aim Unmending at the leader.

**Tables to play,** each with waves of the packs design at steps I to IV, at least 200 fights:

| Table | Target |
|---|---|
| Alone, level 1, step I | As the packs design demands. No level, no node: this document changes nothing here |
| Professor alone against others alone, level 1 | She wins least, with and without the shadow |
| Levels 1, 6 and 12 in II | Careless bots: waves won or health left rise clearly from one to the next. Careful ones win all anyway, so look at time and health |
| **Level 12, a good build, edge 2 with one quality, second and third wave of IV,** alone and four, careful bots | Between 60 and 85 of 100 waves won, with half the health gone. Above 90 the land is too mild: raise III and IV |
| Level 1, plain weapon, second wave of IV, careful | Under 50 of 100. The probe of the packs design says 82 to 96 today |
| Both branches of each calling at level 12, alone in III and as one of four | Within 15 points of each other in at least one of the two columns. No branch is last in both |
| Shadow whole, one of four, against a second soldier in her place | Clears waves faster, more falls of her own. Not both better |
| Garden, one of four, against a second soldier | Fewer falls in the company. Waves take longer |
| Last nodes, each taken out | Win rate falls by 3 to 12 points. More means too strong, less means that nobody will feel it |
| Great beasts, level 1, no nodes | Same as today, to the last fight with the same seed |

**What I expect to be too strong first,** and where to turn: More Mouths with No Longer Late (`ShadowMouths` 6 to 5), He Is Going to Eat for somebody alone (half life to a quarter), Hold the Gate with Eleven Winters' Mail (breath 12 to 16), Everything Has a Price if coin is plentiful (price).

---

## 15. Tests

**Already checked** by the program in `growth-check/proj` on .NET 8: ids in order, 52 names and texts all different, no percentages, all icons exist, no icon twice in a branch, needs only within a branch, level 1 changes no number of any calling, every set of nodes that 11 points can reach (102 for each calling, 295 for the Professor), last nodes only from 7 points on, nobody has two of them, four shadow points still heal and the fifth is announced.

**To write:**

- `T/Rules/Behaviour/GrowthTests.cs`: the packs of a wave add up to its worth in any order; a pack that burns at dawn pays for its slain only; one traveller and four earn the same for a wave; no wave, no dawn; fades at level 5 and 8; a clue and a beast once; experience stops at the top; four earn at the same moment while one is fallen and one is away.
- **Strength of the packs does not read the level:** the same seed at level 1 and level 12 gives the same health, harm, times and turns, and at most two bodies more.
- `T/Rules/Behaviour/SkillTests.cs`: each node does what its text says and nothing when it is not known, 52 cases. Learning refused in a fight, without points, for another calling, without its need.
- **A closed Professor beside a wounded friend:** by each way of 5.2 and 6.1 nothing mends, and for each `Heal` in the rules a test names whether it has a doer. Search the source for `.Heal(` outside `Cure`, `Mend`, `StepMending`, `GiveSome`, `Rest`, so that a new way cannot slip in.
- The deciding point without `Sure` is refused, with it is taken, told to all, and stays after saving and loading. Forgetting inside walls opens the hands, outside it is refused.
- The shadow takes from the three nearest of eight. Against one beast the sum of 60 s is the same as before.
- Shadow with closed hands: strength first, then blood, lets go at 12.
- One stroke through eight wins back, pays, mends and gives breath once.
- Old character and old world in, new save out, in again: the same. A list with too many points is cut from its end.
- `T/Play`: prediction with `Boons.Closed` through `TurnShadow` and `TurnLight` over a slow line without a correction; `SnapshotWire` round trip with `Aura.None`, boon 4 and all new fields; `EveryMessageReadsAsItWasWritten` speaks the three messages and `LevelEvent`; `EveryDrawingCanBeRead` finds `Skill.Icon`; each action has a key and no two share one.
- A node with a quality of the same kind, for the pairs named in section 3: the stronger counts, and no lid is passed.
- `HardlyAllocatesBetweenSnapshots` with four travellers at level 12.

**Recordings.** `GameServerOptions.Grows = true`, and `false` in `RunTests` and in every table made with the old night. When it is false nothing is earned or learned and `Means` is that of level 1. Add to the set `New` in RunTests.cs: `full`, `xp`, `learned`, `forgot`, `craft`, `reach`, `closed`, `company`, `hearty`. Check first that no recorded message uses one of these names for something else (`Forget` removes them at every depth). No new `ItemId` and no change of recipes comes from this design, and `_random` is not used.

---

## 16. Order of work

1. **Clean ground, no change in play.** The same first step as in the gear design, so it is made once. Environment variables out. `Means` in place of the calling for health, might and mana. Bits of `Boons` and `Aura`. `WinBack` once a stroke. `Cure`. All tests green.
2. **Growth.** `Company`, `Earn`, `LevelEvent`, saves, dev commands, `Grows`. With clues, dawn, errand and beasts at once, with waves as soon as there are any.
3. **Skills without effects:** messages, saves, forgetting, the page with all texts. It can be tried from here on.
4. **The Professor:** both branches, the limit, Unmending, trophies turned round, `Reach` for the rings.
5. **The other four,** in this order, because each brings a tool that the next uses: Soldier (firm, throw), Farmer (hold, slow), Cook (burn, felled), Merchant (lure, depart, gear, trade).
6. Bots, tables of section 14, numbers.
7. Looks, sounds, counsel, docs.

Steps 2 and 3 do not wait for the packs. From step 4 on `IFoe` and the contract of section 9 are needed. `Body`, `PlayerStep`, `SnapshotWire`, `Protocol`, `SaveJson` and `ServerPlayer` are open at three other builders: one at a time.

**If time runs short,** leave out in this order: Two Offers, The Executor, I Know That Look, The Furrow. The webs stay whole if the node next to them carries on alone. Do not leave out a last node.

---

## 17. Docs to change

- docs/GAME_DESIGN.md: a chapter "What the company learns" with sections 2, 3 and 5.1 to 5.3; the table of callings; "Death is final" (the level stays); "The numbers are in".
- docs/DECISIONS.md, new: experience belongs to the world; danger never reads the level; five shadow points; forgetting only inside walls.
- docs/DECISIONS.md 13: trophies and skills are tied to a calling, gear is not.
- unity/README.md: new folder, key K, dev commands, tables of the bots.
- docs/KNOWN_ISSUES.md: whatever of section 14 is not reached.

## 18. What is not settled

**For the user**

1. **When a character dies, the company keeps its level, and the newcomer spends all its points afresh.** Built so unless they want death to cost growth as well.
2. **Closed hands still leave the Professor linen, food and rest for herself.** Built so. Stricter is a small change, but then her shadow, which lives on her own blood, hardly works alone.

**For whoever builds**

- All numbers of harm and of the pace come from sums, not from play. The pace counts three waves a night, as the packs design does. A careful company that sits by fires meets fewer.
- How well 248 letters read on a card at 1080 lines has to be looked at in Unity. If it is too small, show the text of the card in focus in the foot and only names on the cards.
- `Painter2D` may fill or join lines a little differently from my picture.
