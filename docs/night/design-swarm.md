# The swarm: design for the builder

Small demons with a few elites own the night. This page is enough to build them from. Facts about the present code come from `map-night.md` (called M, with its sections) and are not repeated.
Paths: `R/` is `unity/Assets/LongNight/Rules/`, `G/` is `unity/Assets/LongNight/Game/`, `T/` is `unity/Tests/`, `B/` is `unity/Tools/Balance/`. Build on the Professor's branch, after it is merged.

**How sure the numbers are**
- *Land*: worked out from the real `WorldMap` by `swarm/geo`.
- *Probe*: played by `swarm/sim`, on the real land with the real `MoveShape`, turns, weakness score and gaze rule. The players there are crude bots, health and strokes are those of the plain sword, and stalking, lures, seizing, morale, light and fire are not in it. 200 fights a row, results in `sim/final.txt`.
- *Bench*: M section 12, on .NET 8.
- Everything else is a first choice. Nothing here has run in Unity.

---

## 1. In short

1. **Danger is a number from the land**: distance to the nearest hallowed place (Gravehaven, Saint Veyr's), in four named steps. It changes strength, haste, mind and spoils together.
2. **A night comes in three waves**, with a breath between. A wave is one to three packs of at most 8. The most alive at once is 24.
3. **Three small demons**: Ribling (four legs, fast), Snuffer (puts out light), Gleaner (hooks and drags). **Two elites**: Reeve (leads, parts a company), Sexton (heavy, from step III).
4. **One mind for each pack**, five thoughts a second, on a shared blackboard. It scores how weak each traveller is, chooses one, and shows whom it chose.
5. **Turns.** Few may strike at one person at once. Standing within 4 m of a friend takes a turn away from them. Being alone gives them two more. *(Built differently since: in steps I and II there is always one, see `README.md`.)*
6. **They stand still while you look at them**, but not for ever. That is the horror and also the defence.
7. **First light burns them**, wherever they are. What burns pays nothing.
8. The five great beasts stay, rarer. When one comes, the packs go quiet and leave.

---

## 2. Distance: the four depths

### 2.1 The measure

`Depth.At(x, z)` = the smaller of (distance to (0, 0) - 120) and (distance to (40, -4790) - 48), never below 0. These are the two circles of `WorldMap.IsSanctuary` (`R/World/WorldMap.cs:103`), so read centres and radii from there and `Terrain.Abbey`, not from this page.

- **Counts:** Gravehaven and Saint Veyr's Abbey. Both have working wards, and nothing else in the world does.
- **Does not count:** camps, chapel, cottage, and the Last-Light Shrine. The shrine is the mark where the first step ends (it lies 338 m out).
- **Over the land:** straight across the ground, so leaving the road into the wood counts the same as walking along it. On foot it is 1 to 13% further, measured with a search over the land every 250 m along the road, so a search in the game is not worth its cost. Two circles can also be drawn on a map.

| Step | Name on the map and in words | Metres out | Where on the road (metres along) | Places in it |
|---|---|---|---|---|
| 0 | Hallowed ground | 0 | to 118, from 7,100 | City, abbey |
| I | The Bells' Reach | to 340 | 118 to 440, 6,740 to 7,100 | Last-Light Shrine at its edge |
| II | The Thin Dark | 340 to 1,300 | 440 to 2,125, 5,280 to 6,740 | Cottage, broken wagon |
| III | The Deep Dark | 1,300 to 1,900 | 2,125 to 2,960, 4,110 to 5,280 | Camp at 2,360, chapel, caravan |
| IV | The Forsaken Miles | over 1,900 | 2,960 to 4,110 | Toll bridge, Nine Reproaches |

On the road the furthest point is about 2,300 m out, near 3,475 m along. Off the road it can be more.

**What a steady walker meets** (3.4 m/s, no stop): first night from 1,480 to 2,450, so mostly II and the first of III. Second dusk at 3,670 in IV, second night from IV out into III. Third night in II and I. The middle of the journey is the worst, and arriving feels like it.

A pack takes the step of the ground **where its first target stands when it rises**, and keeps it.
- It never follows into step I if it comes from II or deeper, and never more than one step down.
- Its last 15 m before such a border it slows, and then stands there in a row and looks. This is a real way to escape, and a sight.

### 2.2 What rises with it

| | I | II | III | IV |
|---|---|---|---|---|
| Health of small demons, x | 1 | 1.15 | 1.45 | 1.8 |
| Health of elites, x | 1 | 1.15 | 1.4 | 1.65 |
| Harm, x | 1 | 1.2 | 1.45 | 1.75 |
| Pause between blows and length of recoveries, x | 1 | 0.9 | 0.8 | 0.7 |
| Longest stand while looked at, seconds | 1.6 | 1.3 | 1.0 | 0.7 |
| Turns for each player (section 6) | 2 | 2 | 3 | 3 |
| Least time between two landings on one player | 0.75 | 0.65 | 0.55 | 0.5 |
| Pause between waves, seconds | 60 | 50 | 40 | 30 |
| Plans known (section 5.5) | 4 | 7 | 10 | 12 |
| Packs that work as one | no | no | 2 | 3 |
| Thoughts a second | 5 | 5 | 5 | 5 |

Warnings are **never** shortened by distance. Movement speed does not change either, so that what was learned stays true.

Put this in `Depth.Of(step)` as one table of a readonly struct `DepthNumbers`. Nothing else may multiply by the step.

### 2.3 The company's level does not undo it

- The numbers above depend on the ground alone. They are not scaled up or down to the level of the company.
- The land has a level of its own: I 2, II 4, III 7, IV 10. For every full 4 levels a company stands above it, each wave has **one body more**, at most two. So an old company meets more, never tougher, demons near the walls, and can enjoy its growth there.
- A company below the level of the land gets no help, only the warning of section 2.4. Newcomers have their own rule (section 9.4).
- `PackDirector.CompanyLevel` is a property with 1 as default. The growth part sets it.

### 2.4 How it is felt

On passing a border outwards, for everybody who passes it, once in each direction until they are 60 m past it the other way:

| Sign | Exact |
|---|---|
| Words | The omen line of the screen: I to II *"The bells are behind you now. Listen how small they are."* II to III *"No bell reaches here. Something else keeps count."* III to IV *"Nobody has mended this road since the last to try."* Inwards: *"You can hear the bells again."* |
| Mile cross | One prop on the road at 440, 2,125, 2,960, 4,110, 5,280 and 6,740: the existing `cross`, scale 1.3. II whole, III hung with rusted hand bells without clappers, IV broken off and turned to the ground. Reading it (`Interact`) tells the name of the step |
| Sound | `bell_toll` far away and dull, once. At the border of IV the stroke is cut off |
| Light, at night only | Fog a little thicker, saturation down 6% for each step, the lantern's radius of light 17, 16, 15 and 14 m. Eased over 8 s |
| Wild | From III on no owls and frogs: `WildLife` calls x 1, 0.7, 0.3, 0 |
| Map | Four tones of ink, darker outwards, with the names along the two circles. `DepthNumbers` is public for `w-map`. The label under the clock shows the name for 6 s |

`Depth` lies in the rules and both sides compute it. Nothing is sent.

---

## 3. The demons

Health and harm below are for step I. The rules of `Species.HurtBy` do not apply: every weapon counts fully, silver counts 1.5.

### 3.1 Bodies

| | Ribling | Snuffer | Gleaner | Reeve | Sexton |
|---|---|---|---|---|---|
| In the words of the game | *What is left when the ribs forget the rest* | *It has the shape of the thing that puts out candles* | *It gathers what falls behind* | *He counts heads. He is always one short* | *He digs before there is need* |
| From above | A low long wedge, pale open ribs, on four legs | A child with a black iron cone for a head | Bent double, two long arms spread like a rake, a sack on its back | Very tall and thin, a crook taller than he is, white face | As broad as he is high, a spade, a cracked bell on his back |
| Height, radius (m) | 0.55, 0.35 | 1.05, 0.35 | 1.0 bent, 1.9 upright, 0.4 | 2.5, 0.5 | 2.2, 0.7 |
| Health in I, II, III, IV | 22, 25, 32, 40 | 30, 34, 44, 54 | 40, 46, 58, 72 | 300, 345, 420, 495 | from III: 505, 595 |
| Health with 2, 3, 4 players | the same | the same | the same | x 1.35, 1.7, 2.0 | x 1.35, 1.7, 2.0 |
| Creep, run, dart (m/s) | 1.6, 6.4, 8 | 1.2, 5.2, 7 | 1.3, 4.9, 6.5 | 1.5, 4.6, 6 | 1.3, 3.6, 5 |
| Loses footing | at 40% of its full health in blows: reels 0.5 s | the same | the same | shaken by `stagger` x 20, at 100 reels 2 s | x 14, 2 s |
| Share of a wave | 50% (65% in I) | 25% (15%) | 25% (20%) | the first elite | the second elite, from III |

A player runs at 5.7 and walks at 3.4. **Only Riblings catch a runner,** and one alone is quickly dealt with. Whoever runs from Snuffers and Gleaners gets away.

**Strokes needed to fell one** (light and follow-up, from the table of weapons, steps I/II/III/IV):

| Hand | Ribling | Snuffer | Gleaner |
|---|---|---|---|
| Soldier, sword | 2/2/2/2 | 2/2/3/3 | 2/3/3/4 |
| Farmer, axe | 1/2/2/2 | 2/2/2/3 | 2/2/3/3 |
| Merchant or cook, knife | 2/3/3/4 | 3/3/4/5 | 4/4/5/6 |
| Professor, knife | 3/4/5/6 | 4/5/6/8 | 6/6/8/10 |
| Crossbow | 1/1/1/2 | 1/2/2/2 | 2/2/2/3 |

The Professor is weak here on purpose. Her shadow is her answer (section 8.4), and in the light she needs her friends.

### 3.2 Blows

Same `MoveShape`, same marks, same rule as for beasts: what is drawn is what strikes. Times are warning, active, recovery, commit in seconds. Harm in step I, then II, III, IV.

| Id | Shape | Times | Harm | Guard, parry | Chosen at (m), waits | What else |
|---|---|---|---|---|---|---|
| `ribling_nip` | Cone 1.8, 0.7 | 0.75, 0.10, 0.80, 0.45 | 7, 8, 10, 12 | yes, yes | 0 to 1.9, 1.2 s | |
| `ribling_spring` | Line 4.8, 0.55 | 0.95, 0.22, 1.05, 0.60 | 9, 11, 13, 16 | yes, yes | 2 to 4.8, 3 s | Leaps 4 m |
| `ribling_worry` (from II) | Cone 1.7, 0.8 | 0.85, 0.10, 0.90, 0.50 | 4, 5, 6, 7 | yes, yes | 0 to 1.8, 5 s | Takes 25 breath: hangs on to the coat |
| `snuffer_tap` | Cone 2.3, 0.5 | 0.80, 0.10, 0.85, 0.50 | 9, 11, 13, 16 | yes, yes | 0 to 2.4, 1.5 s | |
| `snuffer_snuff` | Circle 1.7, 1.5 ahead | 1.05, 0.12, 1.15, 0.65 | 6, 7, 9, 10 | yes, no | 0 to 2.9, 6 s | Puts the lantern out. A raised guard saves it |
| `snuffer_bank` (from III) | Circle 2.0, 1.8 ahead | 1.7, 0.2, 1.4, 1.0 | 0 | | a fire within 3.6 m, 12 s | Takes one piece of wood off the fire. Not more than twice in a siege |
| `gleaner_rake` | Cone 2.6, 0.8 | 0.90, 0.12, 0.95, 0.55 | 10, 12, 14, 18 | yes, yes | 0 to 2.6, 1.5 s | |
| `gleaner_hook` | Line 6.5, 0.5 | 1.10, 0.15, 1.20, 0.70 | 6, 7, 9, 10 | no, no | 3 to 6.3, 7 s | Drags towards it (`Drags`, exists), to 2.2 m |
| `reeve_crook` | Cone 3.2, 0.9 | 1.00, 0.14, 1.15, 0.62 | 20, 24, 29, 35 | yes, yes | 0 to 3.3, 2 s | |
| `reeve_part` | Line 9, 1.1 | 1.30, 0.35, 1.50, 0.85 | 14, 17, 20, 24 | yes, no | 3.5 to 9, 9 s | **The Parting.** Runs 7.5 m through them. Throws 4.5 m sideways, away from the line. Guarded: 1.5 m |
| `reeve_count` (from II) | Ring 2.5 to 7.5 | 1.80, 0.20, 1.60, 0.30 | 8, 10, 12, 14 | no, no | 0 to 6, 14 s | **The Count.** Throws 3.5 m outwards, puts lanterns out. Passes over whoever stands within 2.5 m of a friend. Close to him is safe too, also for somebody alone |
| `sexton_spade` | Circle 2.3, 2.2 ahead | 1.25, 0.16, 1.55, 0.80 | III 35, IV 42 | no, no | 0 to 4, 2.2 s | |
| `sexton_earth` | Falls 5, radius 1.5, spread 5.5, every 0.35 | 1.50, 0.50, 1.60, 0.30 | 22, 26 a clod | yes, no | 0 to 14, 11 s | At the target |
| `sexton_toll` | Wave 8 m/s, 0.55 thick, 11 m | 1.90, 0.20, 1.80, 0.30 | 17, 21 | no, no | 0 to 9, 15 s | Throws 3 m outwards. Brings back the courage of a broken pack (+0.3) |

Every warning is at least 0.75 s, above `Moves.LeastWarning`. Nothing here kills from full health: the worst single blow is 42. Great beasts strike for 48 to 88.

**New in `Move`:** `Throws` (metres), `ThrowsAside` (sideways from the line instead of outwards), `Winds` (breath), `SparesClose` (metres), `Banks` (pieces of wood). `Beast` becomes a string prefix `Of`, so that a demon's move needs no `CreatureKind`. The table is `FiendMoves`, a table of its own beside `Moves`, and `Moves.TryGet` asks both.

**A throw** is `Drag` turned round: `ActionId.Drag` with `DodgeX/Z` pointing away, speed = metres / 0.5 x 1.12, at most 18, then the stagger that `Drag` ends in. It needs no new state in prediction. It stops at walls because the step does. Never throw towards the river or over an edge: if the ground 1 to 5 m that way is blocked water or falls more than 1.2 m, throw the other way, or not at all.

**Fairness of `SparesClose`:** as with `SparesKneeling`, the mark is honest about ground but the exception must be seen. While The Count is coming, the client draws a pale ring of 2.5 m round each player that turns gold when a friend stands in it.

### 3.3 How many

Budget of a wave = base x step x hour, halves rounded up, at least 3. An elite costs 3 and a small one 1.

- Base for 1, 2, 3, 4 players: **6, 9, 12, 15**. Players count when they are within 40 m of one another (section 4.3).
- Step: 0.7, 0.85, 1.05, 1.25. Hour: first wave 0.8, second 1, third 1.15.
- Budget 6 and more has one elite, 14 and more has two. Packs = budget / 8, rounded up.

First / second / third wave ("E" is an elite):

| | 1 player | 2 players | 3 players | 4 players |
|---|---|---|---|---|
| I | 3 / 4 / 5 | 5 / E+3 / E+4 | E+4 / E+5 / E+7 | E+5 / E+8 / E+9 |
| II | 4 / 5 / E+3 | E+3 / E+5 / E+6 | E+5 / E+7 / E+9 | E+7 / E+10 / 2E+9 |
| III | 5 / E+3 / E+4 | E+5 / E+6 / E+8 | E+7 / E+10 / 2E+8 | E+10 / 2E+10 / 2E+12 |
| IV | E+3 / E+5 / E+6 | E+6 / E+8 / E+10 | E+9 / 2E+9 / 2E+11 | 2E+9 / 2E+13 / 2E+16 |

The largest wave has 18 bodies. With what is left of the wave before, never more than **24** alive in the world: a wave that would pass this waits.

**Played by the probe,** second wave, bots that keep together. "Careful" sees after 0.28 s and misreads 12%, "careless" 0.4 s and 40%:

| | Careful, 1 | 2 | 4 | Careless, 1 | 2 | 4 |
|---|---|---|---|---|---|---|
| I: won, seconds, health left | 100%, 14, 97 | 100%, 30, 87 | 100%, 24, 92 | 100%, 14, 93 | 100%, 27, 74 | 100%, 22, 82 |
| II | 100%, 21, 95 | 100%, 36, 85 | 100%, 27, 90 | 100%, 18, 86 | 100%, 31, 74 | 100%, 25, 80 |
| III | 100%, 67, 75 | 100%, 48, 79 | 100%, 68, 64 | 94%, 58, 63 | 100%, 43, 71 | 66%, 66, 50 |
| IV | 82%, 99, 66 | 96%, 71, 69 | 93%, 94, 51 | 16%, 82, 42 | 65%, 63, 51 | 10%, 94, 36 |

So the steps rise as they should, and the Forsaken Miles are no place for the careless. The third wave of IV was won by careful bots in 71, 88 and 87 of 100 for 1, 2 and 4.

**What the probe found wrong, and what must be proved before art is paid for.** A bot 15 m behind the others fell 3 times as often in III (0.24 against 0.07 falls a wave) and 1.5 times in IV, but was **not** punished in I and II. A company in which everybody fought for themselves lost *less* health than one that stood close, because wide blows find several at once. Turns alone do not make keeping together a skill. The means meant for that are hooks, seizing, worry, the cut path and the two extra turns. Section 13.3 says how it is measured and which numbers to turn.

---

## 4. The night

### 4.1 Course (`PackDirector`)

A night is 285 s. `N` is nightfall, `F` first light.

| When | What |
|---|---|
| Dusk, last 25 s, from step III | One pack of stalkers rises and is only seen: eyes, a crossing of the road at 14 m. It does not strike before N |
| N + 8 to 20 s | First wave rises |
| Pack ended or gone | Pause of section 2.2, x 0.8 to 1.2. Then the next wave |
| After the third wave | In IV one more pack of 4 opportunists, without an elite. Elsewhere quiet |
| F - 55 s | No wave rises after this |
| F - 27 s | Unrest (section 9.3) |
| F | Evaporation |

In III and IV a fight lasts about a minute or more, so often only two waves fit. That is intended.

`PackDirector` is stepped every 15 ticks, 7 ticks away from `Director`. Timers of the night use `Hurry` while a company rests, as in `Director`.

### 4.2 Rising

As in `Director.TryPlace` (`R/Creatures/Director.cs:215`):
- The leader rises 58 to 72 m from the target, never within 56 m of **any** player, on ground where it can stand, not in the open field of view of a lamp or fire (no `FireNear` within 12 m). It prefers the side ahead for hunters, behind for stalkers, off the road for opportunists.
- The others stand 3 to 8 m round it, each with the same checks. At most 40 attempts a pack and 2 packs a tick.
- With two packs, the second rises at least 90 degrees round from the first.
- They run at 0.8 of their run speed to 26 m, then the mind takes over. Nobody sees or hears this part except as twigs.
- Every step of a demon, including leaps, asks `IsSanctuary`. The closed gate is not solid for `IsBlocked`, so nothing else keeps them out.

### 4.3 A company that has split up

Players are grouped by chains of at most 40 m. **Each group has waves of its own** by its own size and its own depth. Groups that come within 40 m again share what is there already, and no further wave rises until all of it has ended. A pack that is told to hunt a group may look at other groups within 60 m, so somebody who runs from one group to the other brings their hunters along.

### 4.4 Great beasts

- They keep their territories, omens, fights, trophies and numbers. Only the odds change: `Hunting.Odds` from 0.6, 0.9, 1 to **0.12, 0.25, 0.4**. That is about 28 of 100 nights on the road (worked out), where it was about 42 (30 of 71 nights in the journeys measured before).
- **When the first omen is given, the packs leave.** In the same second every head turns away from the players towards the lair, they stand for 2 s, and go without a sound. No pack rises until the beast is dead, gone, or has broken off. This keeps the balance of all five fights as it was measured, and says more about what is coming than any line of text.
- The old odds stay as `Hunting.OldOdds` and are used when `Packs` is off.

### 4.5 Fire and rest

A fire is worth making, but it is no longer a switch that ends the night. Suggested answer to the open question of M:

- Small demons do not come within **7 m** of a burning fire. They circle at 8 to 11 m, on the edge of the light. Reeve and Sexton do not cross it either, but their blows can reach in.
- **Siege:** a pack that finds its whole group at a fire stays 30, 40, 50, 60 s (I to IV). Whoever steps out is hunted. Then it goes, and that wave is spent. In III and IV Snuffers bank the fire down, announced.
- **Between waves rest works as today,** six times as fast, because then nothing is about. `StepRest` asks `Director.IsCalm && PackDirector.IsCalmFor(group)`. A night by the fire then takes about 3 minutes instead of 48 s.
- `IsAtRest` (trophies, skills) needs no pack within 40 m, instead of the 80 m for beasts.

---

## 5. The mind of a pack

One `PackMind` for each pack. It thinks every 6 ticks, packs in turn (`(tick + pack.Id) % 6 == 0`). Demons only carry out orders and keep to the rules of their body. Built with `StateMachine<Pack>`.

### 5.1 Blackboard (class `Pack`)

| Field | Meaning |
|---|---|
| `Depth`, `Temper`, `Plan`, `Host` | Step, temper, plan in progress, and the other packs of the wave (null in I and II) |
| `Members`, `Leader`, `Began` | At most 9 `Fiend`, the elite or the oldest one, size at the start |
| `Known` | One `Memory` for the whole pack (`R/Creatures/Senses.cs`). Two demons look for all, in turns |
| `Chosen`, `ChosenAt`, `Weakness[4]` | Whom it hunts, since when, and the score of each player |
| `Nerve`, `Courage` | 0 to 1: how ready it is to strike, and how much it can bear |
| `Slots[4 x 8]` | Places round each player and who holds them |
| `Turns` | Blows that are announced and have not landed, with owner and target |
| `Heard` | Last call, bell, shout, and when |
| `Muster` | Who took part (exists) |

`Host` holds what packs of one wave share: who is anvil and who is hammer, the one chosen, and the time of a common rush.

### 5.2 Who is weak

`Weakness.Of(prey, pack)` gives 0 to 1. Pure function, no allocation, tested by itself.

| Sign | Worth | Read from |
|---|---|---|
| Apart from friends | 0.30 x clamp((distance - 4) / 9). Whoever travels alone: a fixed 0.12 | I |
| Hurt | 0.20 x (1 - health) | I |
| In the dark (no lantern, no lit one within 6 m) | 0.10 | I |
| Turned away | 0.08 x share of the pack behind their back | II |
| Busy | 0.16 while raising somebody, 0.10 while cooking, eating, gathering or casting | II |
| Winded (breath under 25) | 0.10 | III |
| Healer: a Professor with her light on, or whoever healed another within 20 s | 0.10 | III |
| Slow: starving, or in reeds | 0.05 | III |
| Young: two levels under the middle of the company | 0.08 | IV |
| Within 4 m of a friend on their feet | - 0.08 | all |
| Within 7 m of a fire | - 0.30 | all |
| Inside a ring of salt | - 0.40 | all |
| Chosen already | + 0.12 | all |

- In IV it also looks 1.5 s ahead: "apart" is computed for where everybody will be at their present speed.
- The one with the highest score is chosen. A new choice is made after 4 s at the earliest, except when the chosen falls or leaves.
- **For comparison:** healthy with a lamp beside friends 0. Lagging 13 m in the dark, back turned: 0.48. Raising alone, 10 m away, at 60% health, dark: 0.54. Alone in the world, healthy, with a lamp: 0.12. Alone, at 40%, winded, dark: 0.44.
- `Prey` needs: `Breath`, `IsBusy`, `IsRaising`, `HealedAt`, `Level`, `Velocity`. A decoy (`IsDecoy`) is always chosen, an overlooked player never.

**Everybody can see the choice.** `EntityState.Target` of all members is the chosen one, so heads and eyes turn to them. The company list shows an eye beside the name of whoever is chosen (one bit in `PartyMember`), and the chosen one hears a breath behind them. A warning to friends is worth as much as one to the victim.

### 5.3 Tempers

Drawn for each pack when it rises. With two packs, they never have the same.

| | Hunters | Stalkers | Opportunists |
|---|---|---|---|
| Share in I, II, III, IV | 60, 50, 40, 35% | 30, 25, 25, 25% | 10, 25, 35, 40% |
| Keep at | 9 to 12 m | 9 to 16 m, behind and to the side | 13 to 18 m, often behind another pack |
| Nerve a second | 0.07 + 0.06 x weakness | 0.012 + 0.03 x weakness | none |
| Strike when | nerve 1: about 11 s | nerve 1: 33 to 70 s, or at once when weakness > 0.5 | weakness over 0.50, 0.45, 0.38, 0.32 (I to IV) for 0.6 s, or somebody falls, or another pack has thrown somebody |
| Then | stay until broken or done | stay 12 to 20 s, step back to 12 m, begin again with nerve 0.4 | a raid of 6 to 10 s on that one person, and away |
| Give up | courage gone | after 150 s without a strike | after 100 s without a chance |

Nerve falls by 0.03 a second while the chosen stands by a fire, and by 0.05 for each member that is looked at by somebody with a lit lantern. Opportunists are the reason why a healthy company in good order sees eyes all night and is not touched.

### 5.4 Course of a pack

`Rise > Approach > Stalk > (Test) > Hush > Press > (Savour) > Break > Scatter > Stalk ... > Leave`, and `Burn` above all of them.

| State | What happens | Ends |
|---|---|---|
| Approach | Run to 26 m, then creep | Awareness of anybody > 0.3 |
| Stalk | Section 7. Places on the ring of the temper | Nerve or a chance |
| Test (from II, half the time) | One Ribling darts in to 3 m and out again, without a blow. Whoever strikes at it loses breath | 2 s |
| **Hush** | Everything stops: steps, breath, chatter, even the wind goes down. All stand. **1.2 s, always** | the rush |
| Press | Plan and turns | Courage, or the target gone |
| Savour | The chosen falls under 25% health: once a fight all heads tilt and nobody begins a blow for 1.2 s. Cruel to see, and the moment to be saved | 1.2 s |
| Break | Step back to 12 m, hold | 4 to 7 s |
| Scatter | Flight in all directions to 30 m, then together again behind them | 20 to 40 s, back as opportunists. With fewer than 3 left: Leave |
| Leave | Away from everybody, gone when 45 m off and unseen | |

**Courage** begins at 0.7, 0.8, 0.9, 1 (I to IV). Each small one slain: - 0.5 / size at the start. The leader slain: - 0.35. A bell: - 0.2 once in 20 s. Three members in fire or shadow: - 0.1. A fall of a player: + 0.2. The Sexton's bell: + 0.3. Under 0.25 it scatters. A pack led by a living Reeve breaks only under 0.1.

**Letting go:** they also leave when the chosen has run for 24 s without striking (as beasts do), when nobody is within 45 m for 5 s, or at a border of depth (2.1).

### 5.5 Plans

Chosen on entering Press, every 10 to 16 s again, by weight among those that are known and possible.

| Plan | From | What they do | How a company reads and answers it |
|---|---|---|---|
| **Ring** | I | Places all round the chosen, those behind strike first | Back to back |
| **Two sides** | I | Half stand in front and hold, the other half comes from behind after 2 s | Somebody looks behind |
| **Shadow** | I | Follow in step, stop when they stop | Light, or turn and go at them |
| **Take the slow one** | I | All but a third on the chosen | Wait for them, stand by them |
| **Lure** | II | A lone Ribling limps along the edge of the light at 9 m and whimpers. Whoever comes over 8 m from the others is chosen, with nerve 1 | It has no shadow and limps on the wrong foot. Do not follow |
| **Wedge** | II | Three or more run through the widest gap in the company, side by side, and stop in it | Close the gap. A call (8.1) |
| **Cut the way back** | II | Those behind lie on the line between the chosen and the nearest friend, at a third of the way | Friends come from outside: they stand with their backs to them |
| **Anvil and hammer** | III, 2 packs | One presses the strong with tests and hooks. The other goes for the chosen when the friends are busy | Two turn to the second pack |
| **Hook and gather** | III | Gleaner hooks the chosen, two Riblings worry them, the rest stand between | Strike the Gleaner: it lets go when it reels |
| **Bait** | III | A fallen player is left alone. Opportunists wait at 13 m for whoever kneels to raise them | One raises, one guards |
| **The Parting** | IV | The Reeve runs through the middle, and at the same moment each pack takes one side | Dodge to the *same* side |
| **Harvest** | IV | A Gleaner seizes a fallen player and drags them off at 0.9 m/s, at most 12 m, never into a wall or water | Any blow makes it let go. Raising is not possible meanwhile, but time to live stands still |

- "Possible" means enough bodies, somebody at the right distance, and the pack knows it.
- A **voice** as a lure belongs to the Borrowed Voice. Demons never use names or human voices.
- Players are never blocked by bodies (M, 5). "Between" always means threat: whoever runs past a demon that has a turn gets its blow. Do not add collision.

### 5.6 Places round a target

Each player has 8 slots on each of three rings: **strike** (Ribling 2.0, Snuffer 2.2, Gleaner 4.0, elite 3.2 m), **shoulder** 5.5 to 7.5 m, **edge** 9 to 12 m.
- Slots are 45 degrees apart, turn by 0.07 rad/s against the way the player circles, and are given by the least way, then by "behind first" (angle to the player's yaw > 1.6 rad).
- A slot that is blocked, too near another player's friend (1.2 m), in a fire or in salt is skipped.
- Who has no turn within the next 0.8 s stands on the shoulder and changes place with short darts.
- In I and II two of three demons are with the chosen, and one of three holds the others. When the chosen is more than 8 m from friends, five of six.
- Keep apart from one another by 1.2 m, from players by both radii.

---

## 6. Turns

Nobody begins a blow without a turn. This is what makes ten demons fair, and it keeps marks readable and cheap.

- For each player: the number of 2.2. **- 1 (never under 1) with a friend on their feet within 4 m. + 2 when they are in a company and more than 8 m from everybody.** Whoever travels alone always has 2.
- For the company: players + step - 1, + 2 for each who is alone, at most 9. Elites do not use up turns, but keep to the gaps.
- Two blows on the same player land at least 0.75, 0.65, 0.55, 0.5 s apart. The mind knows every landing time, so it announces later instead.
- **After a stagger no blow is announced that would land within 0.9 s, and nobody staggers twice within 1.1 s.** A blow that was announced before still harms, without a stagger. The stagger itself lasts 0.45 s. This closes the endless stagger of M, 6.
- A new turn goes first to somebody behind, then to somebody who is not looked at. Whoever is standing still because of a look (section 7.2) cannot begin.
- After its blow a demon rests 0.7 to 1.3 s x the pause of the step, half of that against somebody alone.
- When the chosen is overwhelmed (3 hits within 4 s, under step IV), the pack drops to 1 turn for 2 s.

The probe never showed more than 7 marks at once.

---

## 7. How they move: the creeping

The camera shows 8 m ahead, 5 m behind and 7 m to each side. **Everything that should be seen happens at 7 to 11 m.** Further away there is only sound and eyes.

### 7.1 Exactly

| What | Exact | Who decides |
|---|---|---|
| **Wrong bursts** | While stalking they stand 0.6 to 1.8 s, then dart 0.3 s (0.25 to 0.45) at dart speed, 1.6 to 3 m, and stop dead without slowing. Never two neighbours at once. One dart in six goes the wrong way first, for 0.1 s | Server |
| **Looked at, they stand** | Section 7.2 | Server |
| **Crawling** | Gleaners crawl on all fours, belly low, elbows higher than the back. Riblings go flat within 12 m of light | Act `crawl` |
| **Standing up** | A Gleaner that has been seen for more than 0.8 s stands up slowly, 1.4 s, until it is taller than a man, and stays. Next it drops and darts. At most one in a pack at a time, every 20 s | Act `rise` |
| **Heads together** | Every 9 to 16 s in Stalk all heads tilt 35 degrees to the same side in the same tick, hold 1.1 s, and snap back. Sound: one small dry click | The mind sets act `tilt` for all in one tick |
| **Eyes** | Two points each, pale and cold. They shine beyond the light at 9 to 16 m even when the body is black. They go out for 0.15 s, one after another, never together, except once: just before the hush all go out for 0.3 s | Client, from `Id` |
| **In step** | In Shadow they set their feet when the chosen does, and take one step more after the player has stopped | Server: moves while `Speed` > 0.3, plus 0.35 s |
| **Crossing** | Once in a stalk one demon crosses the road ahead at 9 to 10 m, and stops in the middle to look for 0.7 s | Mind |
| **Too close** | From III: a Snuffer comes to 3.5 m behind somebody unseen, stands there up to 3 s and goes back without a blow. Its breath is heard | Mind |
| **The hush** | 1.2 s of silence before every rush, without exception | Mind, client ducks |

Nothing of this is random without a floor: `_packRandom` draws the moment, the table gives the limits.

### 7.2 The rule of the look

A demon is *looked at* when it is within 14 m of a player on their feet and within 0.6 rad of where that player faces (`IsWatchedBy`), with a clear line or within 5 m.

- Small demons then stand still, up to 1.6, 1.3, 1.0, 0.7 s (I to IV). After that they move although they are looked at. The patience comes back at 0.4 s for each second unseen.
- A **lit lantern** in the hand of the one who looks makes it 1.5 times as long within 9 m.
- While standing they may not begin a blow. A blow that is announced goes on.
- Elites do not stand still. They turn their face to whoever looks.
- One player covers 69 degrees. Four who stand back to back cover most of the ring. That is the formation, and it follows from the rule without a bonus or a button.
- In the probe demons stood still for 11 to 33% of the time in I and II and 5 to 11% in III and IV. A first version in which they stood as long as somebody looked made fights end in a stare for ever, so the limit is needed.

---

## 8. What a company can do

### 8.1 The call

New key: *Call the company together* (Y, or left shoulder and A on a gamepad, both free). `RallyMessage`, wait 20 s.
- Everybody within 30 m sees for 6 s where the caller stands, also through trees. Whoever is within 4 m of the caller in that time wins back 30 breath, once.
- It breaks a lure and a wedge: demons between caller and friends step back to 6 m.
- It is heard for 24 m, so it also draws.
- Alone it is a shout: small demons within 8 m that have not begun a blow step back 3 m, nerve - 0.25. Wait 30 s.
- Voice: the existing `effort` at pitch 0.8 with `hand_bell` at 0.15 until a recording exists.

### 8.2 Things

| Thing | Small demons | Elites |
|---|---|---|
| **Lantern** | Longer stand (7.2), nerve grows 30% slower. Snuffers go for the bearer first | Nothing |
| **Fire** | Not within 7 m. One that is thrown or dragged in reels and burns | Not within 5 m |
| **Salt**, ring of 5.5 m | Do not cross. The ring is not used up by them | The same. Blows reach in |
| **Bell** (wait of the bell as today) | Within 18 m: heads up, no plan, no new blows for 2.5 s, courage - 0.2. Deaf to it for 20 s | Reeve loses his count: The Count and The Parting stop, 12 s without orders. Sexton: his own bell answers, no effect |
| **Rowan** laid | A Gleaner lets go at once and does not hook for 15 s within 8 m | Reeve does not pass within 4 m for 15 s |
| **Silver** on the blade | 1.5 times the harm | 1.5 |
| **Tripwire** | Rings, and the one that touches it reels for 1.5 s | Rings |
| **Kneeling in the dark** | Seen at half the distance. Good before a pack knows of you, useless after | |

These are the same things that answer the great beasts, so a pack never needs shopping of its own. `Offer` (`R/Server/GameServer.Creatures.cs:82`) has to ask the packs too. Oil flasks and other new uses belong to the goods.

### 8.3 Lines the player is told

`FiendCounsel`, once for each character and subject, plain and always true:
1. First pack: *"They move when you look away. Turn to the ones that matter."*
2. First companions in a fight: *"Stay within a few steps of one another. Fewer of them dare."*
3. First time chosen: *"They have picked you. The eye beside a name shows whom they want."*
4. First Count: *"Stand together when he counts, or stand close to him."*
5. First opportunists: *"Those will not come while you are well. Do not kneel alone."*
6. First time in III: *"Out here they wait for one another. Look for the second pack."*

### 8.4 The Professor

Her auras change nothing in the rules of demons except this:
- **Light aura:** within it small demons stand 1.25 times as long when looked at. In III and IV she counts as a healer in the score, so she is wanted. The company has to stand round her.
- **Shadow aura:** `StepShadow` (`R/Server/GameServer.Professor.cs:157`) now takes 2.5 a second from every enemy inside. In a ring of eight that is 20 a second. **It feeds on the nearest three only** (the growth part raises that number in the dark branch, together with radius and harm). What it kills counts as slain by her. Three in it cost the pack 0.1 courage once.
- `IsBeastWithin` for the mending rate: asks for a pack in Press within 45 m, not for one that stalks. Otherwise her aura would be weak all night.
- `Waste`, `Wound` and `MendByAura` go through `IFoe` (section 11).

### 8.5 Alone

Somebody alone must have a fair night:
- Base 6, always 2 turns, one pack only in I to III, and 0.12 instead of the 0.30 for being apart.
- Plans that need two people drop out: Wedge, Cut, Bait, Harvest, Anvil. Left are Ring, Two sides, Shadow, Lure, Hook.
- The fallen who travel alone die after 5 s as before. The Savour gives 1.2 s to run.
- The Count is safe within 2.5 m of the Reeve.
- Running works: only Riblings follow at speed, and packs let go after 24 s, at a border of depth, or at a fire.
- Probe, careful, second wave: 100% in I to III, 82% in IV.

---

## 9. Beginning and end

### 9.1 Death by a demon

`ServerPlayer.Foe` is a `CreatureKind?`. Add `FiendKind? Fiend` beside it and a line for each kind in `DeathReport` and `G/Interface/MomentView.cs:75`: *"The Riblings had them."* Unknown kinds from old saves stay valid.

### 9.2 Spoils and experience

The swarm only reports. `design-loot.md` and the growth part decide what follows.

```
internal readonly struct PackEnd { Pack Pack; int Step; int Slain; int Size; bool LeaderSlain; double Budget;
  PackEnding How; /* Beaten, Scattered, LetGo, Burnt */ double X, Z; Muster Muster; }
event-like call: GameServer.HasEnded(in PackEnd e)   // once for each pack, never for each demon
```

- Beaten: nobody left, or fewer than 3 that left. A scattered pack that comes back is still the same pack.
- Worth is counted **by slain bodies**, so a pack that burns at dawn pays for those that were slain before, and nothing for the rest.
- A pack takes no part of `Slay`, `Report`, `CountMeeting`, `SaveAll` or trophies (M, 6).
- With each step the worth rises: suggested coin and materials x 1, 1.3, 1.6, 2, chance of gear roughly x 1, 1.5, 2, 2.7, named pieces mostly in III and IV. The loot page has the last word.
- Things lie where the leader fell, or the last one if there was none.

### 9.3 Sunrise

`F` is `BeginPhase(DayPhase.Day)`. The sky grows light from 27 s before.

| Time | Small | Elites |
|---|---|---|
| F - 27 s | **Unrest.** No wave, no new plan, no Hush. Those in Stalk draw back under trees. Fights go on. They look up now and then | Fight on |
| F - 10 s | Smoke from backs and heads, eyes dim. Nerve frozen | The same |
| **F** | All announced blows are taken back (`Hush`). Nobody can be struck by a demon from here on. Seized players are let go. Act `burn`, begun 0 to 0.9 s apart, those in the open first | Act `burn`, begins 0.4 s later |
| + 0.3 s | Rear up, mouth open, light comes out between the ribs | One last step towards the nearest player, hand stretched out, harmless |
| + 1.6 s | Fall apart into ash and sparks that drift upwards | + 2.6 s, down on his knees first |
| + 3.5 s at the latest | No entity is left. Ash on the ground for 60 s (client only) | |

- **What happens to a fight then:** it is over. Whoever has fallen can be raised in peace. Owed health can still be won for its 3 s. Those burning cannot be slain any more and pay nothing.
- The last minute is no harvest: demons do not take the 1.3 of the sun that beasts take.
- Great beasts keep their own sunrise.
- Dev command `dawn` jumps to F - 30.

### 9.4 The first pack

When nobody in the group has met a pack (`CharacterSave.Packs` = 0, a counter apart from `Encounters`, so that the first great beast stays gentle too):
- 3 Riblings, hunters, no elite, whatever the step or number of players. Harm x 0.6. No blow leaves less than 8 health.
- They leave when two have fallen or somebody is under 30%.
- It counts when it has reached Press. The next wave of that night is an ordinary one, x 0.8.

---

## 10. Wire, server and picture

### 10.1 What is sent

- `EntityKind` gets, **at the end**, `Ribling, Snuffer, Gleaner, Reeve, Sexton`. `Animation` is an act or the id of a move. `Target` is the chosen one, `Speed`, `Health` as for beasts. **`Manner` stays null**, because `IsBeast` in `B/Fighter.cs` and on the client goes by it. `Look` is the variant, 0 to 2.
- States such as burning or frozen travel in one field of flags of the goods part (`Field` 524288 is free).
- Demons are sent within **60 m**, not 160. Nearness also hides where a pack waits from altered clients.
- Marks: only within 60 m, and in binary by difference (id, move as number, place, yaw, landing time: about 16 bytes, 5 when it turns). As JSON nine turning marks would be 13 KB a second.
- New events, all JSON: `PackEvent { Deed: Stalk, Chosen, Hush, Rush, Break, Gone, Burn; X; Z; Player }`, within 60 m. No sound event for steps, breath or clicks: the client makes them from what it sees.
- `PartyMember` gets one bit `Chosen`.

| | Estimate for each guest, from the measured 9.4 bytes a body |
|---|---|
| 18 moving bodies | 2.5 KiB/s |
| 9 marks | 0.7 KiB/s |
| Events | 0.3 KiB/s |
| Night today with four players | 2.0 KiB/s |

### 10.2 Server time

`Bench`: 40 to 60 bodies with minds, fields and separation took 0.25 ms of a 33 ms tick with four players. With at most 24 bodies expect 0.1 to 0.2 ms on .NET and up to 0.8 in Mono (3 to 4 times slower, estimate). **Budget: 0.5 ms mean, 2 ms at the 99th percentile on .NET.** The means:

| | Near (45 m of a player) | Far |
|---|---|---|
| Move and turn | every tick | every 3rd tick with 3 x Dt |
| Clear line | every 10th tick, in turns, two demons a pack | never |
| Mind | every 6th tick | every 15th |
| Mired, fire, salt | every 5th tick, from a short list renewed each second (M, 5: asking costs 2.3 to 4 us) | never |
| Ground height | every tick (1.1 us) | every 3rd |

- **Ways:** straight, then six detours. If stuck for 0.5 s, use the flow field of the chosen player: 54 x 54 cells of 1.5 m, renewed once a second while a pack is within 40 m, **at most one field built in a tick** (about 0.32 ms, from 0.70 for 80 x 80). `PathFinder` only for the leader further out, at most one search a tick, because a search without a way costs up to 2.9 ms.
- No allocation: arrays in `Pack` and a pool of 24 `Fiend`. The test of 64 bytes stays.
- `Tripwire` checks: only demons within 45 m, every 3rd tick.

### 10.3 Picture

- 24 bodies of at most 2,600 triangles in four passes: about 0.2 million triangles and 100 draws. Budget 3 million and 1,500.
- Shadows: from the moon within 25 m, from the lantern and fires only within 10 m (rendering layer). Measure the lantern first, it draws six pictures.
- Motion: a Ribling costs 3.7 us, the new `Imp` should stay under 6 us with 17 bones. 24 bodies have 430 bones on the main thread, about 0.25 to 0.4 ms (estimate).
- Beyond 20 m from the camera half rate.
- Bodies of the slain: 2 s, then smoke. Not the 12 s of a beast.
- Limits: one shake for each player's stroke whatever it hits, `Hold` only from the first body, blood 12 particles for each small demon.

---

## 11. Files and classes

New in `R/Fiends/` (each file with its `.meta`):

| File | Holds |
|---|---|
| `FiendKind.cs` | The enum, and `Fiends.Of(kind)`: numbers of 3.1 |
| `FiendMoves.cs` | Table 3.2 |
| `Fiend.cs` | Body: place, yaw, health, act, act start, move clock, `Watched`, `Shaken`, slot, order. Its small state machine: `Still, Creep, Dart, Act, Reel, Seize, Burn, Dead` |
| `Pack.cs` | Blackboard 5.1 |
| `PackMind.cs` | States 5.4 |
| `Plans.cs` | One small class for each plan: `CanUse(pack)`, `Weight`, `Order(pack)` which gives every member a slot, a target and a hint |
| `Weakness.cs` | Section 5.2 |
| `Turns.cs` | Section 6: `MayStrike(fiend, prey, move, out delay)` |
| `Slots.cs`, `FlowField.cs`, `FiendGrid.cs` | Places, ways, neighbours |
| `PackDirector.cs` | Section 4, `Hurry`, `Save`, `Load`, `Silence(beastComing)` |
| `FiendCounsel.cs` | Lines 8.3 |
| `R/World/Depth.cs` | Section 2 |
| `R/Server/GameServer.Packs.cs` | `StepPacks`, `Rise`, `Fell(fiend, by)`, `HasEnded`, burning at dawn, rally |

**One interface over beasts and demons** closes all loops that M lists in section 3:

```
internal interface IFoe {
  int Id { get; } double X, Y, Z { get; } double Radius, Height { get; }
  bool CanBeStruck { get; }               // awake, shown, not burning
  double HurtBy(WeaponId w, bool silvered); double Openness { get; }
  Muster Muster { get; }
  void Suffer(double harm, ServerPlayer by, double stagger, HarmKind how);   // health, footing, courage, its end
  bool Stun(double seconds); void Shove(double dx, double dz, double metres);
}
```

`Suffer` of a beast does what `Wound` does today after the sum (in the same order, so that nothing recorded or measured moves). `Suffer` of a demon calls `Fell` at its end. `GameServer.Foes(x, z, radius)` fills a list kept for reuse, beasts first in their old order.

Changed:

| File | Change |
|---|---|
| `R/Server/GameServer.cs` | `StepPacks` after `StepBeasts` (line 113), `PackDirector.Step` at tick % 15 = 7, `_packRandom = new Rng(unchecked(options.Seed * 1566083941u + 6151))`. **No ids and no numbers drawn in the constructor**: ids come from `NextId()` when a pack rises |
| `GameServerOptions.cs` | `Packs` = true. Counts only when `Hunts` is true as well |
| `GameServer.Combat.cs` | `Attack`, `Wound`, `StepTelegraphs` (owner through `FindFoe(id)`), `Receive`: throw, wind, spare, grace after a stagger. Health won back only once a stroke |
| `GameServer.Creatures.cs` | `LookAtPrey` new fields, `Offer`, `IsBeastWithin` + `IsPackPressing` |
| `.Things.cs`, `.Professor.cs`, `.Food.cs`, `.Death.cs`, `.Rest.cs`, `.Trade.cs`, `Charms.cs` | The questions of M, section 3. In a fight = a pack in Press within 45 m. Newcomers join when no pack within 60 m of the company is in Press, after 40 s in any case. Trade from afar: not during Press. Tracks: the nearest pack, one point |
| `Director.cs` | New odds, `PackDirector.Silence` at the first omen |
| `R/Creatures/Move.cs`, `Moves.cs` | New fields, prefix as text |
| `Entities.cs`, `SnapshotWire.cs`, `GameServer.Replication.cs`, `ServerMessageJson/Reader.cs`, `ClientMessage*.cs` | Section 10.1. Raise `Protocol.Version` once together with the other parts |
| `SaveJson.Fates.cs` | Inside `"hunt"`: `"packs": { wave, wait, calm }`. A pack that is awake is not saved: on loading its wave comes again after 20 s. `CharacterSave.Packs` |

Client:

| File | Change |
|---|---|
| `G/Session/Scene/Targets.cs` | `IsFoe`, beside an unchanged `IsBeast` |
| `G/Session/Scene/Danger.cs` | `Press`: 0 none, 1 stalked, 2 pressed. Its own input from `PackEvent` and nearness. **A mark of a demon must not begin a boss fight** (line 39) |
| `G/Play/Flow/Visit*.cs` | `KindOf` no longer turns the unknown into the Hound. Camera leans to the middle of the pack, by a third. Bar only for elites: name, without a manner |
| `G/Play/Stage/Stage.cs` | `_slain` becomes a set. Bodies of demons 2 s |
| `G/Sound/Logic/Score.cs` | Stalk: `music_dread` at 0.35. Press: `music_hunt`. Hush: all music and ambience to 0 in 0.15 s, back with the rush |
| `World.Hush` for animals | 0.6 within 30 m of a stalking pack, 1 in the hush. Not all night |
| `G/Characters/Motion/Beasts/Imp.cs`, `ImpActs.cs` | Section 12 |
| `HoundActs.cs:16` | **First of all: a lock, or fill the table beforehand.** It is written from several threads |
| `G/Interface` | Eye in the company list, name of the depth, ring of The Count, key for the call |

---

## 12. Art

### 12.1 Models

Made as the others were (Meshy, original prompts, remesh, then `autoSkin` or rig). Order the Ribling first and look at it in the game before the rest. All: one material, one set of 1024 textures, eyes in a mask with their own emission, no loose cloth that must swing, feet on the ground, A-pose for two legs, standing for four.

| Model | Triangles | Skeleton | Prompt |
|---|---|---|---|
| `ribling` | 2,400 | **The hound's**, scaled to 0.42, bound with `autoSkin` as the hound was. Bone names must match | *Small starved four-legged demon the size of a fox, long low wedge-shaped body, oversized ribcage standing open and empty with pale bare ribs splayed upward like a broken basket, visible from above, thin black leathery skin, narrow eyeless-looking skull with two tiny pale eyes, long jaw, no ears, stubby tail, neutral standing pose, four legs apart, medieval Gothic horror, original design, game asset, clean silhouette from above* |
| `snuffer` | 2,400 | New `imp`, two legs | *Child-sized thin demon with a tall black wrought-iron cone in place of a head, shaped like a candle snuffer, soot-stained, two small pale lights deep under the rim, narrow shoulders, long thin arms, one hand grown into a hooked iron rod, ragged soot-black skin like burnt linen close to the body, bare feet, A-pose, medieval Gothic horror, original design, game asset, readable from above as a black circle with a point* |
| `gleaner` | 2,600 | `imp` | *Gaunt long-armed demon, body of a starved old farmhand, arms so long that the knuckles touch the ground, fingers like the tines of a rake, a sagging sack of sewn grey skin grown onto its back with a pale seam, small bowed head, two pale eyes, mud-brown and bone-grey, sinewy, no clothing except a rotted straw collar, standing upright in A-pose, medieval harvest folklore horror, original design, game asset* |
| `reeve` | 6,000 | Human rig, as the Saint | *Very tall and thin demonic overseer, two and a half metres, long black coat close to the body, narrow white wooden mask without a mouth, a crown of upright wheat stalks blackened by fire, one hand with too many finger joints, strings of small bone tally sticks around neck and chest, medieval manor official turned into a spirit, dignified and wrong, A-pose, empty hands, original design, game asset, strong silhouette from above* |
| `reeve_crook` | 400 | in the hand | *Shepherd's crook of dark wood, 2.8 metres, rows of tally notches, iron hook at the end* |
| `sexton` | 7,000 | Human rig, wide | *Massive broad gravedigger demon, as wide as he is tall, stooped, wet clay-coloured skin with roots and coffin splinters grown into it, a cracked church bell strapped to his back as large as his torso, small sunken head low between the shoulders with two pale eyes, thick legs, bare earth-caked hands, medieval Gothic horror, original design, A-pose, empty hands, game asset, silhouette from above a square with a round bell* |
| `sexton_spade` | 350 | in the hand | *Heavy medieval grave spade, wooden shaft, iron edged blade, clay* |

Variants (`Look` 0 to 2): tint and scale 0.92 to 1.08, nothing more. No model is needed for ash: `Specks` has ember and smoke.

**Stand-ins until then:** Ribling = hound at 0.42. Snuffer = child body (0.62), black dye. Gleaner = farmer body, dark dye, crouched. Reeve = the Voice at 1.1. Sexton = the Warden at 0.6. All five exist, so rules, feel and balance can be finished before one credit is spent.

### 12.2 The `imp` skeleton and motions

17 bones: Pelvis, Spine, Chest, Neck, Head, Upper, Lower, Hand and Thigh, Shin, Foot for left and right. `Imp : IFigure`, built after `Hound`: paws and hands planted in the world, key poses on top, one number `Upright` from 0 (all fours) to 1. `Figures.Make` chooses by name.

| Motion | For | How |
|---|---|---|
| `creep`, `run` | all | Gait from speed, as in `Hound` |
| `dart` | small | Two bounds, and a stop without follow-through: velocity 0 in one frame, only the head goes on for 0.1 s |
| `still` | small | No breath, no sway. The first figures in the game that truly do not move |
| `tilt` | all | Head roll 0.6 rad within 0.12 s, hold, back within 0.05 s |
| `crawl`, `rise` | Gleaner | `Upright` 0, and 0 to 1 in 1.4 s, head last |
| `stare`, `reel`, `dead` | all | Ribling has them from `HoundActs`. New for `imp` |
| `limp` | Ribling | The lure: one foreleg up, the wrong one every third step |
| `seize`, `drag` | Gleaner | Walks backwards, bent, one arm out |
| `burn` | all | Section 9.3 |
| Blows | all | Key poses with the times from `FiendMoves`. Ribling: `hound_snap` for nip and worry, `hound_pounce` for spring, retimed. Reeve and Sexton: sets on `Humanoid`, after `SaintActs` and `WardenActs` |

### 12.3 Sounds

No new recording is needed to begin. `SoundCue` names are of their own, so better ones can come later. `tools/unity/cues.txt` may hold 70 cues, so check the room before adding.

| Moment | Existing recording, pitch, level |
|---|---|
| Ribling warns, lands, cries | `hound_warn` 1.6, 0.45. `hound_blow` 1.5, 0.5. `hound_cry` 1.8, 0.3 |
| Snuffer warns, lands | `voice_warn` 1.35, 0.5. `impact_shade` 1.2, 0.7. Lantern out: `fire_out` as now |
| Gleaner warns, lands, seizes | `marrow_warn` 1.25, 0.5. `whoosh_heavy` 1.2. `body_fall` 0.8 |
| Reeve warns, The Parting, The Count | `saint_warn` 0.85. `voice_doom` 1.2, 0.7. `heartbeat` 0.8 with four strokes of `impact_wood` at 0.7, one for each count |
| Sexton warns, lands, tolls | `warden_warn` 1.2, 0.7. `warden_blow` 1.1. `bell_toll` 0.7, 0.6 with a crack |
| Steps, all small | `step_leaves` 1.4, 0.35, by the client, only in Creep and Dart |
| Heads together | `impact_bone` 1.9, 0.12, once for the pack |
| Breath behind the chosen | `breath_tired` 0.7, 0.3, at the place of the nearest one behind |
| Far away | `branch`, `gear_rattle` 0.6 at 0.2 |
| Hush | Nothing. Then all `hound_cry` and `voice_cry` 1.5 at once, 0.6 |
| Burning | `fire_loop` 1.5 short, `voice_cry` 1.7, 0.2, fading |

Priority 140 to 170, 3 voices for each cue. Always at least 8 dB quieter than the warning of a great beast.

---

## 13. Tests, bots, balance

### 13.1 Tests (`T/Rules/Behaviour/`)

`DepthTests`: borders at the metres of 2.1; the same on both sides of the road; the shrine lies in I; two circles equal `IsSanctuary` at 0.
`PackTests`, each with several seeds:
1. Nothing rises within 55 m of anybody, over 200 nights.
2. No demon is ever in a sanctuary, also not by a leap, a drag or a throw, with a player leaning at the wall.
3. Never more announced blows on one player or in a company than `Turns` allows. Gaps between landings hold.
4. Nobody staggers twice within 1.1 s.
5. The same seed gives the same night, tick for tick.
6. Three and a half seconds after F no demon is in the world, and no blow lands after F.
7. The first pack kills nobody, and the next great beast is still gentle.
8. Never more than 24 alive.
9. Looked at, a small demon stands, and for no longer than the table says.
10. The first omen of a beast sends every pack away.
11. `Hush` is 1.2 s before every first blow of a rush.
12. Nothing is allocated in a tick of `StepPacks` (24 bodies).
13. Salt, fire, bell, rowan, silver and tripwire do what 8.2 says. `The Count` spares two who stand 2.4 m apart and strikes two at 2.6.
14. Save during a siege, load, and the wave comes again.
`WeaknessTests`: the examples of 5.2 to 0.01. Each sign is read only from its step on.
`PlanTests`: for each plan a set scene in which it is chosen, and the answer named in 5.5 makes it fail.
`ClientTests` (`T/Play`): a demon's mark leaves the boss music silent; two that fall in the same snapshot both fall.

**Recorded comparisons stay valid:** they run with `Hunts = false`. `BeastTests`, `FirstNightTests`, `DayTests`, `JourneyTests` and `B/Duel.cs` set `Packs = false` and so play the old night with the old odds. A second table of journeys is written for the new one.

### 13.2 Bots

- `B/Fighter.cs`: `IsFoe` beside `IsBeast` and no exception for an unknown kind. The nearest threat from all sides. A clear place among **all** marks (now only one is looked at). Strikes where two or more are in the arc. Turns to whoever it can hold with its look.
- New temper values: `Keeps` (metres to the friends it wants), `Follows` (chance to go after a lure), `Calls`.
- `B/Night.cs`: a whole night in a chosen step, walking or at a fire, 1 to 4 bots, with real saves of health. It prints: falls, deaths, health, bandages, seconds in Press, demons slain, `PackEnd` by step, share of hits on the chosen, seconds apart, marks, ms and bytes.
- Command: `dotnet run -c Release --project unity/Tools/Balance -- night 100 <step>`.

### 13.3 What has to come out

| Measured with 100 nights | I | II | III | IV |
|---|---|---|---|---|
| Careful, alone, lives through the night | 98% | 92% | 75% | 45% |
| Careful, four together, nobody dies | 98% | 95% | 85% | 60% |
| Careless, alone, lives (may run) | 90% | 75% | 45% | 15% |
| Bandages for each player | 0 to 1 | 1 | 2 | 3 |
| **One who keeps 15 m behind falls so many times as often as when close** | 1.5 | 2 | 3 | 3 |
| Company that stays within 6 m loses so much of what a spread one loses | 0.9 | 0.8 | 0.7 | 0.6 |

The last two rows are the user's wish in numbers, and **the probe does not reach them yet**. If the full mind does not either, turn in this order: turns for whoever is alone (+ 2, then + 3); share of the pack on them; their pause (x 0.5, then x 0.35); width of the elites' blows (narrower, so that standing close costs less); a second attacker always from behind. Do not raise harm for it.

Then a person has to play it. Bots cannot say whether it is frightening.

---

## 14. Order of work

1. Lock in `HoundActs`. `IFoe` through strokes, quarrels, marks, auras and trophies. All old tests green, no change in play.
2. `Depth` with tests, public for the map.
3. `Fiend`, `Turns`, Ribling only, one pack, Ring and Shadow, the look, sunrise. Stand-in models. **Play it here.**
4. `Weakness`, tempers, courage, `PackDirector` with waves, fire and rest, first pack.
5. Bots and `Night`, first balance of I and II.
6. Snuffer, Gleaner, Reeve. Lure, Wedge, Cut. Throws. The call.
7. Two packs, Sexton, plans of III and IV. Balance again.
8. Client: Danger, music, hush, eyes, company list, signs of depth.
9. Models, `Imp`, motions, sounds. Measure 24 bodies in Unity with the lantern lit.
10. Wire in binary for marks, limits of 60 m, a night with four over TCP.
11. Docs: `GAME_DESIGN.md` ("There are no packs of small enemies", "Beasts stay rare", odds, rest), `DECISIONS.md` (13, and new ones for depth, turns and the look), `CREATURE_DESIGN.md`, `KNOWN_ISSUES.md`, table of journeys in the README.

Steps 1, 3 and 6 touch the files that the goods and growth parts also touch (`GameServer.Combat.cs`, `SnapshotWire.cs`, `Entities.cs`, saves). One builder at a time there.

## 15. What fits the other parts

| Part | Takes from here | Gives |
|---|---|---|
| Goods | `PackEnd`, `Depth`, `IFoe.Suffer`, `Stun`, `Shove` | States such as burning, chilled, afraid. A frozen demon loses its turn and its mark. Slowing multiplies creep, run, dart and turning, not warnings |
| Growth | `PackEnd`, `CompanyLevel`, number of mouths of the shadow | Nodes that change turns, look, call or throws ask through one function each |
| Map | `Depth.At`, borders, names, the call | Tones and names. The mile crosses |
| Professor | Section 8.4 | Her final rules |

Whoever joins the parts: the goods and growth probes count three waves a night and four steps, as here. They were run with a base of 5 for somebody alone and 8 for two. Here it is 6 and 9, so their share for each wave is a little higher than they printed.
