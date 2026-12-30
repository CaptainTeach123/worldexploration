# Loot and craft

What demons leave behind, what gear does, and what the smith makes of it. Written so that a builder can work from it alone, together with `map-goods.md` (where things are in the code) and `map-night.md`.

**References.** Paths are below `unity/Assets/LongNight/`. `R/` is `Rules/`, `S/` is `Rules/Server/`, `G/` is `Game/`. Lines are those of `scratchpad/w-game` on 30 December and will move.

**How sure a number is.** *Tested*: run with the game's own `PlayerStep` in a copy (`loot-bench/tempo`, `loot-bench/same`). *Probe*: worked out by a small script that is not the game (`loot-bench/qualities.py`, `loot-bench/economy.py`). *Estimate*: worked out by hand. Nothing here was run in Unity. The repository was not touched.

**What this takes from others.** `design-swarm.md` and `design-growth.md` were finished in the same hour, and this page was held against both. From the swarm come the four depths (I The Bells' Reach, II The Thin Dark, III The Deep Dark, IV The Forsaken Miles, measured over the land from Gravehaven and the abbey), the demons Ribling, Snuffer and Gleaner, the elites Reeve and Sexton, three waves a night and their budgets. Section 14 says how the parts meet, and where one of them has to give way.

---

## 1. In short

1. **Gear is a weapon that remembers what it is.** A *piece* has a kind (the five of today), an *edge* from 0 to 3 (harder blows), and up to two *qualities* (a different way of fighting). It lies on top of `WeaponId`, which does not grow.
2. **Fourteen qualities in five families.** Two on one piece are never of the same family. That one rule keeps the dangerous pairs apart (faster with doubled, wider with all round, fire with ice).
3. **Twelve named pieces,** each once in a world, each with a history and one effect that nothing else in the game has.
4. **Rare is a number.** A player finds one piece in about four nights near the walls and one in about two in the middle of the wild. On a journey of five nights that is about two. Luck is remembered, so a dry spell ends by the seventh fought night at the latest.
5. **Each player has their own finds.** Nobody sees or takes what lies there for another. Coin and materials go straight into the pack.
6. **Coin is spent at once, and trinkets are sold.** Demons drop ordinary coin, and *grave charms* that traders buy out of their purse. There is no second currency.
7. **One small system of states,** `Ails`: burning, chilled, frozen, bleeding, afraid, candlelit, nailed. Swarm, trees, Professor and gear all use it.
8. **The great beasts can never be frozen, frightened, nailed or thrown.** Nothing in this design stops one of their blows.
9. **Only the piece in the hand acts.**
10. **An attack speed is a faster clock,** at most 1.45. *Tested*: no weapon steps over its moment of landing up to 1.6, lunges keep their length, and at speed 1 the step gives the same bits as today.

---

## 2. The piece

New file `R/Gear/Gear.cs`:

```csharp
/// One weapon. Never changed: work at the forge makes a new one with the same number.
public sealed class Gear
{
    public int Id;                 // unique while the server runs, given at loading, not saved
    public WeaponId Kind;
    public int Edge;               // 0 to 3
    public QualityId? First, Second;
    public PieceId? Named;         // then First and Second are null
    public bool IsPlain => Edge == 0 && First == null && Named == null;
}
public enum QualityId { Swift, Echoing, Wide, Reaping, Leaping, Burning, Rimed, Barbed, Hurling, Tolling, Dread, Tireless, Thirsting, Candlelit }
public enum Family { Pace, Shape, Mark, Force, Breath }
```

- `ServerPlayer.Arms` is a `Gear[]`, replaced and never changed, because snapshots share it. `ServerPlayer.Hand` is the `Gear` that is held. `Weapons` stays as a cached `WeaponId[]` with the kinds in the same order, so every reader of today goes on.
- `Body.Weapon` stays the **kind**. Motion, trail, hide of the beasts and the recorded tables do not notice anything.
- Everybody begins with plain pieces. The smith sells plain ones, as today. One of the same kind is refused only while a *plain* one is carried.
- **Eight pieces at most.** The first three of the list are *at hand*, and the swap key walks through those only. The order is the whole state: "Put at hand" moves a piece to the front.
- If gear for the body comes one day, `Gear` gets a slot. The user speaks of weapons, so there is none now.

**Edge.** Harm × 1, 1.12, 1.24, 1.36. The page never shows a number. It says *tempered once*, *twice*, *three times*, and shows as many notches. An edge never drops alone, except on a named piece. It can be felt: with one edge a soldier's sword fells a Ribling of the first depth in one stroke, and a farmer's axe one of the second.

**Harm is a sum with a lid.** In `Wound` (S/GameServer.Combat.cs:205) replace `by.Calling.Might` by `Strength(by, piece)`:

`Strength = min(2.3, Means.Might × edge)`, where `Means.Might` is calling times level as `design-growth.md` has it

2.3 leaves room for a soldier (1.25 × 1.22 × 1.36 = 2.07). At level 1 with a plain piece it is exactly the `Might` of today. Factors of single skills (twice, half as much again) are asked in `Crafts.Dealt` and have their own lid of 3, or 4 with the merchant's pact. Demons gain up to 1.8 in health with the distance, a full edge with a full level gives 1.66, so the far places stay ahead of the gear.

---

## 3. States: one small system

New file `R/Combat/Ails.cs`. A struct on every foe, demons and great beasts alike. It holds no list and makes no garbage.

```csharp
public enum FoeRank { Small, Elite, Great }
public enum Ail { Burning, Chilled, Frozen, Bleeding, Afraid, Candlelit, Nailed }   // the wire sends them as bits
internal struct Ails
{
    public double BurnLeft, BurnRate; public int BurnBy; public bool IsCaught;      // caught fire from another
    public double Chill, ChillQuiet, FrozenUntil, HeldAgain;                        // 0 to 100
    public double Barb1, Barb2, Barb3, BarbRate; public int BarbBy;                 // until when each barb sticks
    public double FlungAgain, DeafUntil;                                            // from when it can be thrown and tolled again
    public double AfraidUntil, AfraidAgain, FearX, FearZ, LitUntil, NailedUntil;
    public double Drained;                                                          // harm without a blow, this second
}
```

| State | Small demon | Elite | Great beast | Ends |
|---|---|---|---|---|
| **Burning** | 3 a second for 4 s | 4 a second | 2 a second | By itself, in 2.5 s when it rains, at once in water or by cold |
| **Chilled** (0 to 100) | Walks and turns at up to 0.4 of its pace | Up to 0.6 | Up to 0.85, chill never above 60 | Falls by 15 a second after 1.5 s without cold |
| **Frozen** at 100 | 2 s | 1 s | Never | By the next blow, which does half as much again, or by fire |
| **Proof** after being frozen or nailed | 8 s | 15 s | | In this time chill stops at 60 |
| **Bleeding**, three barbs at most | 1.4 a second for each barb, for 6 s. Half as much again while it runs | The same | 0.7 a barb | By itself |
| **Afraid** | Runs from the place for 3 s, then stands and stares | Does not run. Gives its pack no orders for 3 s | Never | By itself, or by a blow. Not again for 10 s, whether gear or a skill did it |
| **Candlelit** | Glows for 6 s. Cannot hide or creep unseen. Everybody's blows do a fifth more | The same | A tenth more | By itself |
| **Nailed** | Cannot walk for 2.5 s, but still turns and strikes | 1 s | Never | By itself |

Pace from chill: `1 - 0.6 c` for a small demon, `1 - 0.4 c` for an elite, `1 - 0.25 c` for a great beast, with `c` the chill from 0 to 1.

**Rules that hold for all of them**

1. **Never the time of an announced blow.** Chill slows walking, turning and the rest *between* blows. A mark on the ground lands when it says. `Beast.Surge` is not slowed.
2. **Slowing never adds up.** One question, `Ails.Pace(foe)`, gives the *slowest* of mired ground (0.4, reeds and briars) and chill. Use it in `Beast.Face`, `Beast.MoveTo` and in the step of a demon.
3. **Frozen and afraid take back a blow that is announced and has not landed,** through `Hush`. The mark goes out at once, so it never lies.
4. **Fire and cold put each other out.** Fire on a chilled foe takes away its chill, fire on a frozen one frees it and does not burn. Cold on a burning one puts it out.
5. **One fire for each foe.** A second fire renews the time and keeps the higher rate. Nothing stacks but barbs, and those to three, whoever planted them.
6. **A lid on harm without a blow.** Burning, barbs and the shadow of every Professor together take at most 12 a second from a small demon or an elite, and 8 from a great beast.
7. **Harm without a blow** goes through one function, `Drain(foe, by, harm, source)`, made from `Waste` (S/GameServer.Professor.cs:174). It counts for the muster, may slay, and sends **no** `HitEvent`: each of those stops both bodies and shakes the view. It is multiplied by the edge of the piece that lit it and by nothing else. So a weak arm profits as much as a strong one, which is good for the Professor, the cook and the merchant.
8. Players have no states of this kind. What demons do to them belongs to the design of the swarm.

**Who uses what**

| User | How |
|---|---|
| Gear | `Ails.Light`, `Cool`, `Barb`, `Frighten`, `Show`, `Nail` from `HasStruck` (section 5) |
| Professor's shadow | `Drain` in place of `Waste`, under the lid of rule 6 |
| Trophies | Net and thorns keep `Fight.Stun` for great beasts. For demons they use `Nail` or `Cool(100)`. Briars and reeds stay a question about the ground |
| Trees | The same calls, under these names: `Hold` is `Nail` (it shares the proof, 6 s for an elite after a hold of 1 s or less), `Slow` is a floor for `Pace`, `Frighten`, and `Burn` is `Light` with a rate of its own. Boiling Fat may keep its 6 a second, since it costs a flask. No node sets a field by itself, or the lids are lost |
| Swarm | `Pace`, `IsHeld` (frozen), `IsAfraid`, `IsLit`. A frozen or frightened demon gives back its right to strike |

`StepAils` runs once a tick after `StepBeasts` and `StepPacks`, and before `StepTelegraphs`.

**Cost.** Sixty foes: some 20 comparisons each, about 5 us a tick (*estimate*). Whoever dies in flames looks once through the list for neighbours. On the wire: one new field with the bits, 1 to 2 bytes when it changes. No strengths are sent.

---

## 4. The fourteen qualities

*First* is the first body that a stroke meets, *heavy* the strong stroke. A quarrel counts as a stroke. Texts are those of the page. None holds a number that the player cannot see in the world, and none a percentage.

| Quality | Family | On the page | Exact effect | Crossbow |
|---|---|---|---|---|
| **Swift** | Pace | Strikes again before others have finished. | Tempo 1.25. A stroke costs breath divided by the tempo | Spans faster by as much |
| **Echoing** | Pace | Every stroke falls a second time, a heartbeat later, where the first fell. | 8 ticks after landing, the same shape from the same place and direction, with 0.3 of the harm and half the cold. It strikes whoever stands there then | A second quarrel, 0.3 of the harm, costs none |
| **Wide** | Shape | Reaches further, to the front and to both sides. | Reach + 0.5 m, half arc + 0.35, at most 2.0 | Quarrel 0.35 m thicker, and goes on through the first small one |
| **Reaping** | Shape | Every third stroke goes all the way round you. | Strokes begun within 1.5 s of the last one count. The third strikes all round with reach + 0.3 | Every third shot is three quarrels in a fan of 0.2 rad, for the price of one |
| **Leaping** | Shape | What strikes one leaps on to two more. | From the first to the two nearest others within 4 m, 0.5 of the harm, with a clear line | The same |
| **Burning** | Mark | Sets them alight. One that dies burning lights its neighbours. | `Light` on everybody struck. A small one that dies burning lights the two nearest within 2.5 m, and what caught fire from another lights nobody | The same |
| **Rimed** | Mark | Slows them, and then they stand still. Strike them then. | Light stroke 45 chill, heavy 100. Half on elites, 0.4 on great beasts | 60, heavy 100 |
| **Barbed** | Mark | Leaves something in the wound. It bleeds more when they run. | One barb for each stroke | Two barbs |
| **Hurling** | Force | Throws small ones back, and spoils what they were about to do. | Small ones 2.5 m away from you, never through a wall, and their announced blow is taken back. Each at most every 4 s. Heavy: elites 1 m, their blow stays | Small ones 3.5 m along the shot |
| **Tolling** | Force | A heavy stroke that lands rings out, and small ones near you forget what they were doing. | Within 5 m the announced blows of small ones are taken back and they wait a second. Elites rest a second longer. Not again for 8 s, and a foe that was tolled is deaf to every other toll for 6 s | A heavy shot rings where it lands |
| **Dread** | Force | When one of them falls, those who saw it run. | A small one slain by it: small ones within 7 m are afraid for 3 s. Not again for 10 s | The same |
| **Tireless** | Breath | Every one that falls gives you back your breath. | 15 breath and an end to the wait for more. An elite 40. On great beasts: 10 for each heavy that lands | The same |
| **Thirsting** | Breath | It drinks, and you are the better for it. | A small one slain gives 3 health, an elite 12, a heavy that lands on a great beast 2. At most 12 in 10 s | The same |
| **Candlelit** | Breath | Whatever it strikes glows like a candle, and everybody strikes it harder. | `Show` on everybody struck | The same |

**On elites and great beasts.** All harm counts in full. States follow the table in section 3. Great beasts are never moved, frozen, frightened, or made to forget a blow. So against them Swift, Echoing, Burning, Barbed and Candlelit are the good ones, and against packs the others.

**Two on one piece.** Never from one family. Beyond that they add up freely, with these cases written out:

- *Echoing with a mark:* the echo carries cold at half strength, and never fire or barbs, which its first stroke has given already.
- *Echoing with Hurling:* the echo throws nobody. It strikes where they stood, so this pair works against itself, and that is fine.
- *Leaping with a mark:* what is leaped to is harmed and not marked.
- *Reaping with Swift:* the third stroke comes sooner. Good, and wanted.
- *Rimed with Burning* cannot happen (one family).

**With coats** (section 9): a coat is a mark for a while. On a piece that has a mark already the coat rests, and the page says so.

**With skills.** A tree may give the same thing. Then the stronger number counts and they do not multiply, except for tempo, which multiplies up to 1.45 in all, and reach, which adds up to 1.0 m in all. Trees should prefer to *change* a state (a longer fire, a friend's ice) and not hand out a second one.

**With trophies.** One stroke counts once for thorns and wins back owed health once, whatever it strikes and however often it falls (section 5). The merchant's pact multiplies only the stroke itself, never echo, leap, fire or barbs.

### 4.1 Measured by the probe

One player stands and strikes whenever there is breath. Seven small demons and one elite of 345 health, depth II. Time until all are dead, against a piece with the same edge and no quality. Swarm bots have to confirm it.

| | Sword | Axe | Knife | Harm to a great beast, against a plain weapon |
|---|---|---|---|---|
| Edge 1, 2, 3, against plain (sword) | 0.90, 0.80, 0.69 | | | 1.12, 1.24, 1.36 |
| Swift | 0.81 | 0.82 | 0.88 | 1.40 |
| Echoing | 0.72 | 0.75 | 0.73 | 1.45 |
| Wide | 0.94 | 0.91 | 0.88 | 1.12 |
| Reaping | 0.92 | 0.89 | 0.88 | 1.12 |
| Leaping | 0.87 | 0.85 | 0.84 | 1.12 |
| Burning | 0.72 | 0.78 | 0.69 | 1.27 |
| Rimed | 1.00, but threatened a sixth less | 1.00, a ninth less | 0.96, a sixth less | 1.12 |
| Barbed | 0.68 | 0.75 | 0.64 | 1.32 |
| Tireless | 0.71 | 0.76 | 0.66 | 1.12 |
| Candlelit | 0.80 | 0.85 | 0.80 | 1.23 |
| Best pair allowed, edge 3 (Echoing and Burning), against plain | 0.40 | 0.44 | 0.37 | 1.95 |
| Swift and Burning, edge 3, against plain | 0.42 | 0.47 | 0.42 | 1.88 |

- The best piece that can exist makes a fight about 2.5 times as short against the smith's own weapon. A pack does not die at once, and no single stroke clears it.
- Hurling, Dread, Tolling and Thirsting do not shorten a fight. Their worth is room, and the probe cannot see that: a player who only stands gains nothing by an enemy who is away. **If bots find no use for them, raise their reach and not their harm.**
- An earlier round with stronger numbers (echo 0.4, fire 4 a second, edge 1.15) gave 0.33 for the best pair and 2.3 against great beasts. That was too much, so do not go back there.

### 4.2 A stroke through a crowd

New, and needed before packs come: the first three demons that one stroke meets take it whole, the fourth to sixth 0.6, any more 0.35. The nearest come first. Great beasts are not concerned. For a farmer who knows *Wide Swathe* this fall-off does not hold, since that skill is its opposite. Without this, Wide, Reaping and an axe grow without end with the size of a pack.

---

### 4.3 Cost with a whole pack around

At the worst moment of one stroke, with 40 demons near. The times of single questions were measured in `map-night.md` 12, the sums are an *estimate* for .NET, three to four times as much in Mono.

| Quality | Work on the server | Told to clients |
|---|---|---|
| Swift, Tireless, Thirsting | None worth naming | Nothing, or one short event |
| Wide, Reaping | The same search as every stroke. The nearest first, in a fixed array of 16 | One hit for each body, as today |
| Echoing | One more search, 8 ticks later | One event, light hits |
| Leaping | One search and up to four clear lines, 10 us | Two light hits |
| Burning | One search for each that dies in flames. Ten in one tick: under 10 us | A bit for each foe, twice |
| Rimed, Barbed, Candlelit | Nothing beside the step of the states | A bit for each foe |
| Hurling | One question for each step of the way whether it can stand there, 1 to 2 us a body | The movement |
| Tolling, Dread | One search | One sound, the bits |

Nothing here plans a path. Frightened demons run straight away with the detours that every demon has, and stop when they are stuck.

## 5. How a blow is worked out

New file `S/GameServer.Blows.cs`. `Attack` and `Fly` find who is struck, everything else happens in one place.

```csharp
[Flags] enum BlowFlags { None = 0, First = 1, Heavy = 2, Echo = 4, Leap = 8, Bolt = 16, Thrown = 32 }
struct Blow { public ServerPlayer By; public Gear Piece; public double Harm; public WeaponId Kind; public bool Silvered; public double Stagger; public BlowFlags Flags; public double X, Z, Yaw; }

void Land(IFoe foe, in Blow b)      // takes the place of Wound for everybody
```

Order inside `Land`:

1. Frozen? Then half as much again, and it is free.
2. `harm = b.Harm × Strength × open × dealt × hide`, times `Crafts.Dealt` for the stroke itself and never for an echo, a leap or a mark. `open` is the larger of the foe's own openness and 1.2 for candlelight, times the sun. They never multiply (today `Beast.Openness` holds both openness and sun, so split it), or a parried and candlelit beast would take three times the harm. `dealt` (`Charms.Dealt`) is only asked when `First` is set and neither `Echo` nor `Leap`, because asking counts a thorn.
3. Owed health is won back only with `First`, and with the harm of the table, as today. So a stroke through eight enemies wins back what a stroke through one does.
4. `ReportHit`, once for each foe with the stroke itself. An echo and a leap tell a light `HitEvent` with the new result `Echo`, for which `Feedback` shows blood and a sound and neither stops nor shakes.
5. If it lives: `HasStruck(foe, b)` gives the marks and the push, then `Fight.Wounded` for beasts and its counterpart for demons.
6. If it dies: `HasSlain(foe, b)` for Burning, Dread, Tireless, Thirsting, and the death of the demon.

**The shape of a stroke has one source.** `Strokes.ShapeOf(Attack, Gear, int inChain, Means)` in `R/Combat` returns reach and half arc. The server strikes with it and the client draws with it, so that what is seen is what strikes. A new test compares both.

**Echoes** wait in a fixed array of 8 places (`Blow` and the tick when it falls). An echo keeps the piece it came from, so a swap in between changes nothing. It is dropped when its owner falls.

**A bolt** (`Thing`, S/Things.cs:47) gets `Piece`, `Heavy`, `Passed` and `StruckBy`. Today it forgets what shot it.

**Chance.** No quality rolls dice. Everything here is certain, so a player can plan on it, and prediction has nothing to guess.

---

## 6. Attack speed

The clock of a stroke runs faster. The table does not change. Changes to today's code. The first three are *tested* in a copy, on flat ground:

1. `Body.Tempo`, a double, 1 by default. Set by the server only.
2. `PlayerStep.Run` line 20: `b.ActionTime += Pass(b)`, where `Pass` is `Dt` when the tempo is 1 or the act is no stroke, and otherwise `Dt * b.Tempo`. `Accepts` (line 55) asks `Pass` too.
3. The drive of the lunge (181) is multiplied by the tempo, and the price in breath (96) is divided by it. Both leave the sum alone at tempo 1.
4. **Tempo at most 1.45.** Swift gives 1.25. No skill changes the tempo today. If one ever does, it may add up to 1.15.
5. The server changes `Tempo` only while `PlayerStep.CanAct` is true, so never in the middle of a chain.

| *Tested* on the real step, light stroke | Sword 1.0 | 1.25 | 1.45 | Axe 1.0 | 1.25 | 1.45 | Crossbow 1.0 | 1.25 | 1.45 |
|---|---|---|---|---|---|---|---|---|---|
| Lands after so many ticks | 8 | 6 | 6 | 11 | 9 | 8 | 12 | 10 | 9 |
| Whole stroke, ticks | 19 | 16 | 14 | 26 | 21 | 18 | 46 | 37 | 33 |
| Lunge of the heavy, metres | 1.85 | 1.92 | 2.01 | 1.89 | 1.89 | 1.83 | 0 | 0 | 0 |
| Harm a second in the first 3 s | 34 | 45 | 51 | 43 | 52 | 60 | 23 | 34 | 34 |
| Harm a second over a minute, with breath | 14.8 | 16.4 | 17.5 | 19.7 | 22.2 | 23.9 | 22.7 | 28.3 | 31.7 |

- Every tempo from 0.70 to 1.70 in hundredths was tried with every weapon. Only the heavy shot of the crossbow at 1.61 steps over its moment, and that is above the lid.
- At tempo 1 the new step and today's gave the same hash over 5.5 million numbers, for every calling with every weapon. So the recordings should stay valid. Their own tests were not run.
- Breath keeps a fast weapon honest: over a minute it gives a tenth more and not a quarter.

**Prediction.** The tempo travels in the body, so the client steps with it. Nothing else needs to be foretold. `BodyOf` and `Read` in `SnapshotWire` carry it as number 26, behind the two of the growth design.

**The client's clocks.** Each runs at the tempo while the act is a stroke:

- `ClientSession.RunAct` (293): `truth = ActionTime + _accumulated × tempo`, and `_actTime += dt × tempo`.
- Others: `Remote.ActBegan = _now - AnimationTime / tempo` (268), and `Stage` shows `(now - ActBegan) × tempo` (142). The line that notices a new act (`- 0.35`) compares in the same way.
- `SnapshotWire.RunsTo(time, passed, tempo)` in whole numbers: `time + passed × tempo100 / 100`, on both sides. Without it the time of every fast act is sent again and again.
- `Visit.Show.cs:38` (shot) and `Facing.cs:20` ask the shown time and need nothing.

**Animation.** Every blow is laid out in the times of the table and shown by the act's time, so bodies move faster by themselves. Trails follow. The stop of a hit (`Feedback.Hold`) is divided by the tempo, or a fast chain sticks.

**Sound.** `swing` at pitch `1 + 0.5 × (tempo - 1)`, so 1.12 for Swift. At tempo 1 the call is the same as today.

---

## 7. What falls, how often, and to whom

### 7.1 Whose it is

Each player of the pack's muster has their own share. The rule of the muster is that of today (`Muster.Includes`: who struck, was struck or helped, or stood within 45 m for two fifths of the fight), one for each pack. The fallen receive theirs, those who are elsewhere do not. Nobody sees the piece of another. This keeps decision 13: a company never argues over loot.

### 7.2 The measure: V

`V = budget of the slain / budget of one middle wave for this company at a danger of 1`

A small demon counts 1, an elite 3, as in the swarm's own budget, and the divisor is the swarm's base for so many players (6, 9, 12, 15). So V does not grow with the number of players, and a company of four finds as much for each as somebody alone. A night in which all three waves are beaten gives a V of about 2.0, 2.5, 3.0 and 3.8 in depths I to IV (*probe*).

Coin and materials are paid for every pack that ends, for the slain part of it only. **The sun pays nothing for what it burns.** The roll for a piece comes only when a pack is `Beaten` in the sense of the swarm: nobody left, or fewer than three that got away. A pack that scatters and comes back is still the same pack, and pays once, when it ends.

### 7.3 Table

The depth is `PackEnd.Step`, the one in which the pack rose. So nobody gains by dragging a pack from I into II, or loses by fleeing from IV.

| For each player | I | II | III | IV |
|---|---|---|---|---|
| Coin for each V | 12 | 15 | 18 | 21 |
| Materials for each V, as many of each kind as fits the dead | 1.6 | 1.9 | 2.2 | 2.6 |
| Coffin iron for each V | 0.2 | 0.3 | 0.4 | 0.5 |
| Grave charms for each V | 0.3 | 0.35 | 0.4 | 0.5 |
| **Chance of a piece from the first pack of a night** | 0.12 | 0.18 | 0.25 | 0.33 |
| Edge of a piece: 1, 2, 3 | 1, 0, 0 | 0.8, 0.2, 0 | 0.45, 0.45, 0.1 | 0.2, 0.5, 0.3 |
| Two qualities | 0 | 0.08 | 0.18 | 0.32 |
| It is a named one | 0.06 | 0.10 | 0.15 | 0.22 |

- **Coin, materials, iron and charms are not rolled.** Each player has a fraction left over for each (`Spoils` in the save). What is due is added and the whole part paid. So nobody is ever unlucky with them.
- **The roll for a piece,** once for each pack beaten: `(chance + 0.07 × dry) × order × led`. `order` is 1, 0.5 and 0.25 for the first, second and third pack of the night, and 0 after that. `led` is 1 for a pack with an elite and 0.75 for one without. After one piece the night gives no more.
- **Luck.** `dry` grows by one at dawn after each night with V of 0.5 or more and no piece. At 6 the next pack that is beaten gives one for certain. A new character begins with 2, so that the first piece comes soon.
- **Named.** After five ordinary pieces the next is a named one for certain.
- **A great beast** gives everybody of its muster a piece for certain, with an edge one better than the place, named in 35 of 100. It dies once in a world, so this cannot be farmed. Trophies stay as they are.
- **Which kind of weapon:** in six of ten the kind that was in the hand most in this night, otherwise any of the five. Which quality: all alike, but never one that this kind makes senseless (there is none at present).
- **Randomness:** a third `Rng` made from the seed, `_spoilRandom`. Every roll draws the same six numbers whatever comes out, players in the order of their ids, so the same night gives the same finds.

### 7.4 What that comes to (*probe*, 20,000 runs, two of three waves beaten)

| For each player | Pieces a night | Pieces in all | None at all | Named, somebody in the company | Coin |
|---|---|---|---|---|---|
| Three nights walked through, alone | 0.41 | 1.2 | 11 of 100 | 19 of 100 | 106 |
| The same, four players | 0.47 | 1.4 | 7 | 60 | 107 |
| Five nights camped, alone | 0.38 | 1.9 | 1 | 29 | 174 |
| The same, four players | 0.43 | 2.2 | 0 | 76 | 173 |
| Twenty nights in I | 0.26 to 0.31 | 5 to 6 | 0 | 52 to 100 | 325 |
| Twenty nights in IV | 0.50 to 0.52 | 10 | 0 | nearly always | 1,050 |

So the far places give nearly twice the pieces, three to four times the named ones and three times the coin. Great beasts, edges and second qualities are not in this probe.

### 7.5 Things carried

Five new `ItemId`s **at the end of the list** (22 to 26), each with a row in `Items.All`:

| Item | Price | Most | Text | From |
|---|---|---|---|---|
| `Sinew` "Long sinew" | 3 | 20 | Longer than anything it could have come out of. | Riblings |
| `Claw` "Black claw" | 4 | 20 | Hollow, and there is a little earth in it. | Gleaners |
| `Cinder` "Waking cinder" | 5 | 12 | An ember from somebody's lamp. It has been out for years and has not noticed. | Snuffers, who eat lights |
| `CoffinIron` "Coffin iron" | 9 | 12 | Nails. They come out straight, because nobody drove them in twice. | Whatever leads a pack |
| `GraveCharm` "Grave charm" | 12 | 9 | Buried with somebody to keep them quiet. Traders buy them and do not ask. | Any pack |

- A kind of demon without its own line gives sinew. Elites count as iron and not as material.
- Demons drop ordinary `Coin`. **"Coins that can be traded in to merchant"** is met twice: the coin is spent there, and charms are sold there. The merchant's calling gets half as much again for charms, and haggles over them.
- Materials can be sold and given like everything else. They are not on the belt.
- Capacity follows `Items.Capacity`, so a merchant carries half as much again. What does not fit is told once a night and lost.

---

## 8. How one gets to know, and how it is taken up

1. **A pack is beaten.** One line for the whole pack, half a second after the last has fallen: *"They leave 14 coin, two sinews and a claw."* Sound `coin`. Never a line for each demon.
2. **A piece lies there.** 0.6 s later it stands upright in the ground where the leader fell, or the last of them. Only its owner is told of it. A thin thread of pale light, 3 m high, stands over it, and a low struck note sounds once (`find`, falls back on `parry` at 0.5). Cold light, because fire is the only warm colour of the night (decision 12). It can be seen from above between trees, and an arrow at the edge of the picture points to it within 45 m (the way of the map's builder, if he has one).
3. **A named one** falls differently: every sound goes down for a second and a single bell rings, too far away to be there (`find_named`, falls back on `bell` at 0.55). The thread is the colour of candles, and it is a real light, the only one of its kind. **Everybody hears of it:** *"Something with a name has fallen here. It is Bram's."*
4. **Taking it up** is `Interact` within 3.4 m. No page opens in a fight. A note says *"Woodsman's axe. It burns."* and it goes to the end of the list, not into the hand.
5. **A great moment** for a named piece only: `MomentView` as with a trophy, with name, history and effect, once no pack is near.
6. **Nothing is lost.** What still lies there goes to its owner by itself when they are more than 45 m away, at first light, when they leave the game, and before the server stops. So it is never missing from a save. If they carry eight already, it goes to the smithy: *"You can carry no more. The dead cart will bring it to the smithy."* Harrow keeps up to twelve (`Kept`), and hands them over for nothing. So does Sister Hale in the abbey.
7. **When its owner dies,** what lay there is gone with the rest.

**Rules:** `EntityKind.Find` at the end of the enum, `Thing.Piece`, `Thing.ForPlayer`. `DescribeEverything` puts such things into one list with the player's id beside each, and `EntitiesNear` adds those of the player it speaks to. `Interact` refuses everybody else. The name is the kind, `Gleam` (section 11) tells the look.

**Comparing.** The page shows the chosen piece and the one in the hand side by side. No numbers, but four rows of pips and the sentences of the qualities:

```
                    In your hand          Found
                    Arming sword          Woodsman's axe, tempered once
  Weight of a blow  ●●○○○                 ●●●●○
  Speed             ●●●○○                 ●●○○○
  Reach             ●●●○○                 ●●○○○
  Guard             ●●●●○                 ●●○○○
                                          Burning. Sets them alight. One that dies burning lights its neighbours.
```

`Arsenal.Pips(Gear)` in the rules gives the four, so a test can hold them against the real numbers: weight from harm of the light stroke × edge (up to 13, 18, 24, 31, more), speed from the ticks of a light stroke (26 and more, 21, 17, 14, fewer), reach from the shape (up to 1.8, 2.2, 2.7, 3.5, more), guard from `BlockThrough` (0.8, 0.6, 0.48, 0.3, less).

---

## 9. The forge and the camp fire

New files `R/Gear/Works.cs` (table) and `S/GameServer.Forge.cs`. A table of its own, because recipes are compared with the browser version.

**Where.** *Harrow the Smith* does everything, within 5 m, as long as his shop is open (dawn to 0.55 of the night). *Sister Hale* in the abbey tempers, takes apart and hands over what was kept. *A camp fire* serves whoever stands within 3.6 m of it with nothing hunting near, takes no coin and twice the materials: the road is long, and a smith is far. It takes 4 s, or 8 s for work on iron, and breaks off like cooking. Needs are taken at the end.

| Work | Smith | Camp fire |
|---|---|---|
| Temper once | 40 coin, 1 iron, 2 sinew | 2 iron, 4 sinew |
| Temper twice | 80 coin, 2 iron, 4 claws | 4 iron, 8 claws |
| Temper a third time | 140 coin, 3 iron, 4 cinders, 2 claws | No |
| **Hand on:** take one piece apart and give its quality to another | 60 coin, 1 iron, 3 of the family's material | 2 iron, 6 of the material |
| **Set** one of today's three qualities | 120 coin, 2 iron, and what the quality needs | No |
| Take apart | Gives 1 iron for each edge and 2 of the family's material for each quality | The same |
| Pitch, on the edge for 180 s: burns | | 1 cinder, 1 oil |
| Rime salt, 180 s: chills | | 1 claw, 1 salt |
| Barbs, 180 s: bleeds | | 2 claws, 1 sinew |
| Eight quarrels | | 1 claw, 1 wood |
| Linen, one | | 3 sinews |

**Rules**

- *Hand on* gives **one** quality, chosen by the player when there are two. The other piece loses its first quality for it. When it has been tempered twice or more and has only one, the new one may become the second, if the families differ.
- *Set* offers three qualities each day, the same for the whole company, from `new Rng(seed, day)`. A reason to come back, and no way to buy the best pair at once.
- **Materials of the families:** Pace sinew, Shape claw, Mark cinder, Force iron, Breath sinew.
- **What a quality needs when it is set,** beside iron and coin: Swift 6 sinew. Echoing 4 sinew, a hand bell. Wide 6 claws. Reaping 4 claws, 3 sinew. Leaping 4 claws, 2 tripwires. Burning 5 cinders, 2 oil. Rimed 3 claws, 4 salt. Barbed 5 claws, 1 tripwire. Hurling 2 more iron, 2 claws. Tolling 1 more iron, a hand bell. Dread 3 claws, 3 cinders. Tireless 5 sinew, 2 rowan. Thirsting 3 sinew, 2 silver. Candlelit 3 cinders, 3 oil. So the old goods of the apothecary and the inn have a new use.
- Named pieces can be tempered and nothing else. Harrow will not take one apart: *"No. I know whose that was."*
- A coat lasts like silver does today, and one takes the place of the other: `p.Coat` and `p.CoatUntil` beside `SilverUntil`. Silver on the edge stays what it is for the Hound. A coat gives marks of the quality of that name with 0.6 of its strength (rate of fire, chill, rate of a barb), without an edge.
- Several fighters may each use a coat. Rule 5 of section 3 keeps that small.
- The soldier had no craft of his own. This one belongs to everybody. A node for him such as "at a camp fire iron costs you no more than at the forge" would suit his tree. That is for its designer.

**The stall.** Every third morning Harrow has one found piece: edge 1, one quality, the same for all, sold once. Price twice its worth. In the abbey edge 2. It is drawn from the same day's numbers.

**Worth of a piece:** price of the kind, and 20 for a sword that is not plain, + 30 for each edge + 45 for each quality. It is sold like anything else, at 40 or 60 of 100 and out of the trader's purse. Named pieces and the one in the hand cannot be sold. A plain sword is worth nothing.

**The economy that was there**

| | |
|---|---|
| Coin in, a journey | 105 to 175 for each player from packs, beside 160 from the errand |
| Coin out | About 50 for the kit of a night as before. 260 for a full edge, 120 for a quality, about 240 for the stall |
| Purses | Unchanged: 160, and 54 back each day. Only charms and gear draw on them. About one charm a night for each player, so 5 to 7 coin |
| No gain without work | A temper costs 40, 80, 140 coin and adds 30 to the worth, which pays 22 at the very best (a merchant after three rounds, 0.75). Setting costs 120 and pays 33. The stall sells at twice, and nobody ever gets more than 0.75. Linen is worth 7 and its three sinews 9. One quarrel is worth 1, and every share of 1 is rounded down to nothing, so made quarrels cannot be sold at all |
| Old prices, stock, lots, shares | Not touched. `PriceTests` and `TradeTests` stay as they are |

---

## 10. The twelve named pieces

Each once in a world (`WorldSave.Named`). When its bearer dies it can be found again. A piece falls on the stretch of the road that it belongs to. If all of that stretch are taken, one of another stretch comes in depths III and IV, and otherwise an ordinary piece with one more edge. Kinds that the player carries count three times.

`Stretch.Of(x, z)`: the territory whose part of the road is nearest. Further than 72 m from the road (`Road.Reach`) the nearest lair counts.

| Name, kind, place | History | Effect on the page | Exactly |
|---|---|---|---|
| **Winterkeep** sword, *the pass* | The last watch on the pass was relieved in spring. They found the sentry's hand still round the grip, and it took a kettle of water to get it out. Nobody has told the sword that it may stand down. | Everything that hunts slows and stiffens within 4 paces of you. | Foes within 4 m gain 25 chill a second up to 50 and keep it. So small ones walk at 0.7, elites at 0.8, great beasts at 0.88 of their pace. It never freezes anybody by itself |
| **The Shut Gate** sword, *near the walls* | Beaten out of a hinge of the north gate, by a man who had held it shut against a voice he knew. He said that it might as well be good for something. | While your guard is up, no small one can come past you on that side. | Guard held for 0.3 s: a half circle of 3 m in front of the bearer that small demons cannot enter, and those inside are pushed out at 3 m/s. Their blows still land. Elites and great beasts walk through |
| **The Lamplighter's Pole** spear, *near the walls* | He did the forty lamps outside the wall as well, although nobody had paid for them since his father's day. All forty were burning when they found the pole, and nobody was holding it. | It burns without oil and nothing puts it out. Small ones that are only waiting wait outside its light. | Light like a lantern, 9 m. Cannot be snuffed. Whoever stands in it does not count as being in the dark. Small demons without the right to strike keep 9 m away |
| **Saint Veyr's Crook** spear, *the pass* | He kept sheep before he kept souls, and never saw much of a difference. The brothers have the bones. They have always been a little vague about the crook. | A heavy thrust gathers small ones in at your feet. | The small demons struck, and those within 4 m of the first, are drawn up to 4 m to a point 1.5 m before you and lose their announced blow. Elites 1 m. Not again for 4 s |
| **The Goodman's Return** axe, *the ninth stone* | His wife said that he would lose his head if it were not fastened on. He went into the wood one morning to prove her wrong, and in the evening the axe came home. | A heavy stroke leaves your hand, and comes back to it. | In the time in which a heavy stroke lands and recovers it flies out 9 m and back to where you are by then. Whoever is within 0.8 m of its way is struck once going and once coming, with 0.6 of the heavy stroke. Nothing within arm's reach is struck otherwise. Stopped by walls, and then it turns |
| **The Eleventh Place** axe, *the caravan* | Eleven went up with the wagons, and somebody had cut eleven notches in the haft, one for each bowl at the fire. The last is lower than the others, at the height of a boy. | When a heavy stroke lands, everybody who stands near you strikes with you. | Each companion on their feet within 8 m: the foe nearest to them within 3 m takes 20 × edge, as from a stroke of nobody. For somebody alone, the second nearest foe within 3 m of them takes it |
| **The Carrier** crossbow, *the chapel* | It belonged to the abbey's messenger, who had never once lost a letter. In the end he was one. The strings have been renewed since then, but it still knows the way. | The quarrel finds whom it was meant for. | It turns towards the foe nearest to its line, within 0.45 rad and 25 m, by up to 2.5 rad a second. It does not go round trees |
| **The Long Toll** crossbow, *the bridge* | The toll-keeper wore it over the counter, for those who would not pay. The rule was one coin for each head, and he was not a man who counted twice. | One quarrel goes through all who stand in line, and nails the last of them to the ground. | Up to five bodies, each a tenth less harm. The last one is nailed. A great beast stops it |
| **Received with Thanks** knife, *the caravan* | Corvin kept it in the strongbox with the contracts. The words are on the blade in his own hand, and after them eleven dates, all of the same day. | Whatever your guard keeps from you is given back with your next heavy stroke. | Stores the harm that the guard held off, 60 at most, for 10 s. The next heavy adds it, on the first body struck, multiplied by nothing |
| **The Midwife** knife, *near the walls* | She delivered half of Low Aske with it, and she never let the priest, the father or the weather into the room. The wood waited outside for a whole night once. Then it went home. | While you raise the fallen, no small one comes near you. | From the first moment of raising until 1 s after it, small demons are pushed out of 4 m and stay out. Elites come through |
| **The Quiet Lancet** knife, *the pass* | The infirmarian said that a good cut is one that nobody notices until afterwards. She was speaking of boils. | Nobody hears you strike, and what you strike does not turn on you for it. | A stroke makes no noise, so it calls no other pack. It writes nothing into the memory of the pack or beast, gives no reason to change the quarry, and does not end being overlooked. A great beast that waits is still provoked |
| **The Widow's Scissors** knife, *the bridge* | She cut the thread for everybody on the river, and she was never early. One half of them was lost in the flood. This is the half that did the cutting. | When something falls to it, its pack forgets whom it had chosen. | A small one or an elite felled by a stroke of it: the pack drops its quarry, takes back all rights to strike that no blow has been announced for, waits 2 s, and may not choose the same traveller for 8 s if there is another. Not again for 12 s |

Every one of them is of use to somebody alone, and five are made for a company that is being pushed apart: the Gate, the Pole, the Eleventh Place, the Midwife and the Scissors.

**How they differ from trophies and skills.** They were held against all 25 trophies and 52 skills. The Midwife keeps small ones *away* while one raises, where the soldier's *Nobody Left Outside* lets them strike in vain. The Shut Gate is a wall that moves with the guard, the Professor's *Walled Garden* a ring for whoever stands still. Winterkeep slows always and all round, but only a little. The Professor's briars slow far more, only in her shadow. The two never add up (section 3, rule 2).

### What a named piece may never do together with others

1. Only the piece in the hand acts. An aura ends the moment another is taken in hand, and the 25 chill a second begin anew.
2. It has no quality, and none can be handed on or set. Its edge can be tempered. Coats work on it, silver too.
3. **Nothing that a named piece does sets off anything else.** The strokes of the Eleventh Place, the way back of the Goodman's axe and what Received with Thanks adds count for no trophy, light no coat's fire, win back no health, and set off no second one.
4. Winterkeep together with Rimed or rime salt of a *companion* may freeze, and then the 8 or 15 s of proof hold as always. A pack cannot be kept frozen by any number of people.
5. The barriers of the Gate and the Midwife hold small demons only, and whoever stands inside two of them, or one and the Walled Garden, is pushed out of the nearer one. Neither ever holds a pack away from a whole company: 3 and 4 m.
6. Neither the merchant's pact, nor a riposte, nor a skill multiplies what Received with Thanks gives back.
7. The Scissors work by a stroke only, never by fire, barbs or shadow. The second and third death in the same stroke change nothing more.
8. Tempo stays 1.45 at most and strength 2.3, whatever is held.
9. **Healing.** No named piece heals. Of the qualities only Thirsting does. It gives its health through `Cure(by, to, health)` of the growth design, with the bearer as both. So for a Professor whose hands are closed it sleeps by itself, and the page says *"Its healing sleeps in your hands."* Everything else that a piece does goes on. Linen and food are decided there and stay open.

---

## 11. How it looks and sounds

No new models at first. Everything is a tint, a glow, a size and a few particles on the meshes that exist.

**In the hand and on the ground.** `EntityState.Gleam`, one whole number: edge (2 bits), first and second quality (4 bits each, 0 for none), named (4 bits). For the player's own hand it follows from the belongings. `HeldItem` gets `Dress(gleam)`, which sets a `MaterialPropertyBlock` and the scale.

| | On the weapon | On who is struck |
|---|---|---|
| Edge 1, 2, 3 | Smoother and brighter steel, 1.02, 1.05 and 1.08 of the size | |
| Swift | The trail lasts twice as long and is thinner | |
| Echoing | A second, paler trail in the place of the first when the echo falls | A dull second thud |
| Wide, Reaping | The trail is as long as the reach really is. For Reaping a ring of air on the ground, drawn from `ShapeOf` | |
| Leaping | | A thin pale line from one to the next, 0.15 s |
| Burning | Ember colour along the edge, 6 flames a second | Flames, warm light, charring. The only warm one |
| Rimed | White edge, frost that falls from it | White, slower. Frozen: quite still, in ice |
| Barbed | Dark notches | Dark drops, more of them when it runs |
| Hurling, Tolling | A heavier tail | Dust, a ring of air |
| Dread | The blade takes light away, a dark rim | Eyes wide, it runs with its belly low |
| Tireless, Thirsting | A pale or dark thread to the hand for 0.3 s when it gives | |
| Candlelit | A small light at the guard, no lamp | A wax-coloured rim that can be seen through leaves |
| Named | Its own colour, one Glow without shadows on the ground only | |

**Limits.** `Specks` has 260 flames and 320 of frost for everybody, and the camp fire needs a part. So: 8 burning demons get flames (5 each second), the others only embers and the glow of their skin. Two real lights at most, for the two nearest, without shadows. Frozen and chilled ones change their material only. *Estimate* with 25 demons in view, 10 of them with a state: 0.1 ms on the main thread, two small lights. No state adds a draw, if the look is in the demon's own material: emission and tint through the property block. **The builder of the demon's shader has to leave room for `_AilTint`, `_AilGlow` and `_AilFrost`.**

**A burst of deaths** (fire that runs through five of them) sends five `DeathEvent`s and nothing else. Sounds of one name are limited to three at once (`cues.txt`).

**Sounds** in `Sounds.Own`, each with a recording to fall back on: `find` (parry), `find_named` (bell), `burn_catch` (fire), `ice_take` (branch, 1.6), `ice_break` (parry, 1.4), `echo_fall` (swing, 0.7), `toll_ring` (bell, 1.3), `leap_run` (branch, 2), `forge_work` (parry, 0.7), `axe_out` and `axe_back` (swing, 0.6 and 0.8), `gate_hold` (gate, 1.2). Twelve new names. The order list `tools/unity/cues.txt` is full (70 of 70, the limit of its test), so they play on their fallbacks until recordings are ordered in another list.

**Icons.** Drawn and looked at (`loot-bench/icons/icons.txt` and `.png`), in the strokes of `Icons.Sources`, sheet of 48: five materials and fourteen qualities. Copy the lines `name|strokes` as `["name"] = "strokes"`. Named pieces take the icon of their kind in the ember colour. `SceneTests.cs:123` has to ask for the qualities as well.

---

## 12. Pages and words

- **Journal, page "Pack", column "Arms"** (`JournalPage.Pack`, line 94): one row for each piece, name of the button `gear-` + id. Text: kind, *tempered twice*, then the sentences of its qualities. The first three stand under *At hand*, the rest under *In the pack*. Pressing opens the comparison with *Take in hand*, *Put at hand*, *Give to ...*, *Take apart* (at a fire or the smith). Taking apart, giving and selling need a second press, under a sentence that says what is lost.
- `KeyOf` (76) needs id, edge and qualities of every piece, or the page does not change.
- **Names in one line:** "Boar spear, tempered twice". No invented first and last words such as "of the Flame".
- **Forge** (`ForgePage`, new, beside `ShopPage`): from the smith's page by the word *Work*, at a camp fire from the page of the pack by the words *Work at this fire*. Left the pieces, right what can be done with the chosen one. Needs in the way of `PotPage`. Whatever cannot be done says why, by `Forge.WhyNot(...)`, public and pure, asked by page and server.
- **On the screen** (`HudView.StepArms`, 202): icon of the kind, up to two small icons for qualities or the coat, up to three notches for the edge. The key of the cache must be the id of the piece and not only the kind.
- **Counsel,** once each: at the first piece (*"It is yours alone. Nobody else can see it."*), at the first material (*"A smith knows what to do with these, and so does a fire."*), at the first named piece.
- No percent sign anywhere. `TrophyTests.cs:28` shows how to test that.

Smith's lines, more or less: *"Who made this? Nobody I would shake hands with."* and *"Iron from a coffin. It has done one job properly. That is more than most iron."*

---

## 13. Wire, saves, prediction

### 13.1 Messages from the client

| Message | Fields | Checked by the server |
|---|---|---|
| `EquipMessage` | kind as today, and `Piece` (0: the first of that kind) | Owned, `CanAct` |
| `ArrangeMessage` | piece, place 0 to 7 | Owned |
| `WorkMessage` | work, piece, other piece, quality | `Forge.WhyNot`, owned, place, needs |
| `SellGearMessage` | trader, piece | Purse, not in the hand, not named |
| `GiveGearMessage` | to, piece | 4.5 m, room for it |
| `BuyMessage` | as today. The stall is a new kind of line in `ShopEvent`, with the piece described | Coin, still there |

None is foretold. Each needs the five places of `map-goods.md` 12.1.

### 13.2 To the client

- **Belongings:** `"arms":[[id,kind,edge,q1,q2,named],...]` in whole numbers with -1 for none, about 16 bytes for a piece. `"weapons"` stays. Leave `arms` out when all are plain, so the recorded messages are the same to the letter. Likewise `coat`.
- **Numbers:** `Body.Tempo` is number 26 and `NumberCount` 27. Numbers 24 and 25 belong to the growth design (full health, experience).
- **`EntityState`:** `Ails` (Field 1048576), `Gleam` (2097152), `Tempo` in hundredths, only when it is not 100 (4194304). 524288 is `Reach` of the growth design, whose bit for the walled garden may go into `Ails`. The swarm may want fields too, so hand out the bits in one place. Each needs `Reduce`, `Restore`, `Compare`, writing, reading, and JSON on both sides.
- **Events:** `FindEvent(kind, named, to)`, `EchoEvent(by, x, z, yaw, reach, arc)` for the second trail, `AilEvent` only for the catching of fire and the breaking of ice. `HitResult.Echo` at the end of its enum. An unknown event throws in the writer, so add the case there first.
- `Protocol.Version` goes up by one, once, together with trees and swarm.

*Estimate:* 10 demons with changing states cost some 20 bytes a snapshot more, 0.3 KiB a second.

### 13.3 Saves

`CharacterSave` gets `Arms`, `Hand` (index), `Kept`, `Luck {dry, plain, tonight}`, `Spoils` (fractions). JSON:

```json
"arms":[{"k":"axe","e":2,"q":["burning","swift"]},{"k":"sword","e":1,"n":"winterkeep"}],"hand":0,"kept":[],"luck":{"dry":1,"plain":2},"spoils":{"coin":0.4,"claw":0.75}
```

- **Written only when something is not plain.** `weapon` and `weapons` are always written, with the kinds. So recorded saves stay the same, and an older game that opens a new save finds plain weapons.
- **Old saves:** no `arms` means plain pieces from `weapons`. The rule that nobody owns a kind twice (`StartingWeapons`, S/GameServer.Connections.cs) must hold for old saves only.
- **Reading is a border.** Edge between 0 and 3. Unknown qualities are dropped. A second one of the same family is dropped. A named piece loses its qualities. At most 8 and 12 pieces. A named one that somebody else in the world holds becomes an ordinary piece with the same edge.
- Lists are copied for each save, because another thread writes them.
- `WorldSave` gets `named` (those in the world) and `stall` (sold on which day). Inside `Die` the named ones of the dead are taken off the list.
- Whatever lies on the ground is handed over before every save of its owner's leaving and by `Dispose` of the server. The save that runs every 30 s writes finds on the ground into `Kept`, without taking them off the ground. Once they are taken up, the next save has them in `Arms` and no longer in `Kept`. A crash in between loses at most the taking up, and doubles nothing, since the ground itself is not saved.
- `DeathReport` names the named piece that is gone.

### 13.4 Recordings

- `GameServerOptions.Spoils`, true in play, false in `RunTests` and in every behaviour test that has the old night. With it off nothing falls, no `Rng` is asked, and the forge is closed.
- `TableTests.cs:35` compares the first 22 items. `StateHash.cs:41` folds in the first 22. `MessageTests.cs:44` refuses item 99 in place of 22.
- `WeaponId`, `RecipeId`, `Weapons`, `Items` 0 to 21 and `Prices` do not change.

---

## 14. What the other parts must offer

**Swarm** (`design-swarm.md`). Its interface `IFoe` is the one to build. This design needs a little more of it:

| Matter | How it is |
|---|---|
| `IFoe` | Beside what stands there: `Rank`, `Health`, `FullHealth`, `Quarry`, and `ref Ails Ails { get; }` |
| `Suffer(harm, by, stagger, how)` | Stays the only way in which a foe loses health. `Land` (section 5) works out the harm and calls it, `Drain` calls it with a stagger of 0. `HarmKind` gets `Stroke, Echo, Leap, Bolt, Fire, Barb, Shadow` |
| `Stun(seconds)` | Is used for frozen, tolled (1 s) and thrown (0.5 s). It takes back an announced blow and gives back the turn |
| `Shove(dx, dz, metres)` | For Hurling, the Crook, the Gate and the Midwife |
| `PackEnd` | Add `SlainBudget` (3 for each elite, 1 for each small one) and `Players` (how many the pack was measured for), or V cannot be worked out. The great beasts send none |
| Courage | Fire and fear work on it as fire and shadow do in 5.4 there. Dread adds nothing of its own to it, or packs would scatter at every second death |
| Slowing | Multiplies creep, run, dart and turning, not warnings. The same in both |
| The Pole | While a pack stalks, places on its ring that lie within 9 m of the bearer move outwards |
| The Scissors | The pack chooses anew, with the old one struck from the list for 8 s |
| The Lancet | No noise, no nerve or weakness changed by the stroke |
| **Fields on the wire** | The swarm notes that 524288 is free for the flags of the goods. The growth design has taken it for `Reach`. So the flags are 1048576, as in 13.2 |
| **The word Burn** | It is the act of dying at sunrise there. Here the state is `Ail.Burning`. A demon that the sun burns is `CanBeStruck == false`, takes no state and pays nothing |
| Sun | Demons do not take the 1.3 that beasts take. So the last minute of the night is no harvest |

**Trees** (`design-growth.md`). Agreed by reading it:

| Matter | How it is |
|---|---|
| Numbers | `Means` is theirs. Edge, tempo, reach and arc of the piece are asked beside it, in `Strength`, `Body.Tempo` and `ShapeOf` |
| Reach and arc | `ShapeOf` asks `Crafts.ReachOf` and `ArcOf` first and adds the piece. Reach + 1.0 m in all, half arc 2.0 in all, but all round for Reaping and *Harvest* |
| Once a stroke | The same rule in both. `First` in section 5 is the one flag for it |
| *Two Offers* (merchant) | The roll draws its six numbers twice for everybody, always. Whoever has the skill sees two finds 1.2 m apart, and taking one removes the other |
| *Nothing Is Waste* | One more of the commonest material, added after the table of 7.3 |
| *The Executor* | At a death one piece goes to the merchant before the named ones are taken off the world's list. With eight carried it goes to `Kept` |
| *The Shove* and Hurling | The longer throw counts, not both |
| *Through and Through* and Wide | The quarrel ends in the third small body |
| Dread and *What Small Things Fear* | One rest of 10 s on the demon |
| Craft key | The key of the pot becomes "your craft" there. So the forge at a camp fire is opened from the page of the pack by the word *Work at this fire*, and has no key |
| Forgetting | 60 to 300 coin. One more use for coin, and it fits the sums of section 9 |

**Professor.** `Drain` for the shadow, under the lid of section 3. The whole dark branch takes 4 a second from each, and with fire and three barbs of the best edge it can just reach that lid. Her knife is as good a carrier of qualities as any, since marks do not ask for strength. Her branch still reads its tuning from the environment (`Callings.cs:83`, `GameServer.Professor.cs:10`). That has to go first.

**Map.** Depth, names and borders come from the swarm. A sign for one's own find within 45 m, and one for the smith when somebody has something in `Kept`.

---

## 15. Balance against the trees

| Together | What happens | Kept in check by |
|---|---|---|
| Best piece, full level, four players, one pack in depth IV | Each kills about 2.5 times as fast as with a plain weapon, the demons bear 1.8 times as much | Fall-off in a crowd, lid on strength |
| Four players with Rimed | An elite stands still 1 s in 16. Small ones 2 s in 10 | Proof belongs to the foe, not to the player |
| Four players with Burning, Barbed and a dark Professor on one great beast | 8 a second and no more | Lid on harm without a blow |
| Best piece with the skills that count | Twice and more by a single skill, on top of 1.36 | The growth design allows factors up to 3. Bots have to play depth IV at level 12 *with* gear before its target of 45 to 75 of 100 waves is believed |
| Merchant's pact (3) with the best piece | Three times the stroke, not the echo and the fire | Section 5, step 2 |
| Thirsting with a broad stroke through six | 12 health in 10 s | Its own limit |
| Dread and Tolling in turn by four players | Each foe is afraid once in 10 s. Tolling 8 s for each bearer, and with four of them small ones would hardly ever strike | The rest is on the foe and not on the bearer: `AfraidAgain`, and deaf for 6 s after a toll |
| Winterkeep, briars, reeds, chill | The slowest counts | Section 3, rule 2 |

**Signs that something is wrong,** to be measured with bots over 500 nights for each depth: a pack of depth III or IV that dies in less than 12 s, any quality with more than 1.5 times or less than 0.8 times the nights survived of another, a great beast that falls in less than half the time of today, a player who sells more than a purse holds.

---

## 16. Tests

*Rules:*
1. Every quality does what its text says on a small one, an elite and a great beast, with every kind of weapon, and nothing when it is not in the hand. One table-driven test.
2. The same for each named piece, alone and with a companion.
3. No pair of one family can come out of a drop, a work or a save. A hundred thousand drops.
4. Tempo: each weapon at 1 to 1.45 lands every stroke. At 1 the recordings pass.
5. A chain of twenty Swift strokes over a line with 120 ms of delay: no correction. The change of a weapon: one at most.
6. One stroke through eight foes wins back what one through one does, plants one thorn, and asks `Dealt` once.
7. No great beast is ever frozen, frightened, nailed or moved, whatever four players do in 60 s. No elite is frozen for more than 1 s in 15.
8. Harm without a blow never passes its lid.
9. No mark stays on the ground whose owner is frozen, afraid or dead, and no announced blow ever lands later than announced because of a chill.
10. Two thousand nights with one seed: pieces, named ones and coin inside the bounds of 7.4. The same seed twice: the same finds. Never more than six fought nights without a piece, counted from the last.
11. A named piece is never twice in a world, also after death, loading and giving.
12. A pack that the sun takes gives no gear.
13. Only the owner is told of a find. Nobody else can take it, not even with an altered message.
14. Old save in, new save out, in again. Broken saves: 20 kinds of nonsense in `arms`.
15. Nobody profits: every work, every trade, every calling, with the best haggling. Extend `TradeTests.cs:12`.
16. Texts: no percent, no digits except paces.
17. At most 64 bytes of garbage in an ordinary tick with 40 demons of which 20 have a state.

*Client:* the drawn trail against `ShapeOf` for all kinds and qualities. Each new sound and icon exists. `KeyOf` changes with each change of a piece.

*Bots:* `Tools/Balance/Fighter.cs:71` dresses them. Add `--gear axe:2:burning` and a night of packs.

*By hand, in Unity:* a dev command `gear <kind> <edge> <quality> [quality]` and `gear named <name>` beside `give` (S/GameServer.Dev.cs:19), `spoils <kind> <count>` and `ail <state>` for the nearest foe.

---

## 17. Order of work

| Step | What | Sees the player something? |
|---|---|---|
| 1 | `Means`, cap on health won back, crowd fall-off, items compared up to 22, bits of the wire, environment numbers gone. All tests green | No |
| 2 | `Gear`, saves, wire, pack page, dev command. Everything still plain | Pieces in a list |
| 3 | `IFoe`, `Ails`, `Land`, `ShapeOf`. Burning, Wide, Barbed, Hurling (server only) | First qualities by command |
| 4 | Rimed, Leaping, Reaping, Dread, Tolling, Tireless, Thirsting, Candlelit, Echoing | All but Swift |
| 5 | Tempo: step, client clocks, wire, sound. By itself, because it touches prediction | Swift |
| 6 | Coin, materials, finds, luck, taking up. Needs the packs | The night pays |
| 7 | Forge, camp work, coats, stall, selling | Coin has a use |
| 8 | Named pieces, great moment | |
| 9 | Looks, sounds, icons. Then bots and balance, then `docs/GAME_DESIGN.md` (Trophies, Mythical beasts) and `docs/DECISIONS.md` 13 | |

Steps 1, 2, 5 and the wire part of 6 touch `Body.cs`, `PlayerStep.cs`, `SnapshotWire.cs`, `SaveJson*.cs` and `ServerPlayer.cs`, which the Professor, the trees and the swarm also need. One builder at a time.

**What can be left out first,** if it becomes too much: the stall, `Set`, Reaping, Tolling, the Carrier, and the Eleventh Place. The rest stands without them.
