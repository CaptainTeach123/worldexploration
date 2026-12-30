# Map of the goods and the growth

What loot, crafting, shared experience and skill trees must touch, and what they can reuse. Read only; nothing was run or changed.

**How to read the references.** Paths are below `unity/Assets/LongNight/` unless they begin with `Tests/`, `Tools/` or `docs/`. `R/` is `Rules/`, `S/` is `Rules/Server/`, `G/` is `Game/`. Line numbers are those of the Professor's tree (`scratchpad/w-game`, branch `professor-game`, uncommitted on 30 December, 13:25), because the new work has to be built on it. Files marked **[P]** differ from `` and are still being edited there, so look for the name if a line has moved. All others are identical in both trees.

What is marked *Suggestion* is mine. Everything else is what the code does.

---

## 1. The ten things that decide the design

1. **A weapon is a kind, not a thing.** `WeaponId` (R/Items/ItemId.cs:11) is an enum of five, a player owns each at most once (`WeaponId[]`, S/ServerPlayer.cs:37 [P]), and every number comes from a static table (R/Combat/Weapons.cs:30). Nothing in the game can hold "this axe, which burns". Gear needs a new type with a number of its own. Adding enum values instead would break the wire, the icons, the motion and the recorded tables.
2. **Only stroke speed and breath need prediction.** Reach, arc, a second stroke, fire, ice and all harm are decided on the server alone. Strokes that run faster, cost less breath or lunge further must be in `Body`, or every stroke causes a correction.
3. **`Boons` is the ready way to do that** (R/Movement/Body.cs:18 [P]): flags set by the server each tick (`Charms.Step`, R/Trophies/Charms.cs:231 [P]), carried in the body, read by the shared step. The wire gives it only 2 bits, both used (R/Network/SnapshotWire.cs:80, 87 [P]).
4. **`Charms` is the pattern for every quality.** One class with small questions, asked at the few places where they matter. Named pieces and tree nodes fit the same shape.
5. **Slowing, freezing and burning mostly exist.** `IsMired` slows by place, `Fight.Stun` holds a beast and takes back its announced blow, and `Waste` (S/GameServer.Professor.cs:174 [P]) harms without a blow.
6. **Two rules pay out for every enemy struck.** The wound won back (S/GameServer.Combat.cs:207) and the thorn count (R/Trophies/Charms.cs:153 [P]) run once for each body hit. One wide stroke into five demons wins back five times as much, up to all that is owed. This must be capped per stroke before packs or wide weapons come.
7. **A calling's numbers are read from a static table in many places,** also on the client (`SelfState.MaxHealth`, R/Protocol/Entities.cs:67 [P]). A tree that changes health, breath, strength or pack size needs one derived set of numbers for each player, sent to the client.
8. **The purse is the brake on wealth.** A trader has at most 160 coin and earns back 54 a day (R/Trade/Prices.cs:11, R/Time/Pace.cs:100). Coin that drops from demons goes round this brake. Today the dearest thing on sale costs 60.
9. **Things on the ground are not saved** (`WorldSave`, R/Saves/Saves.cs:48 [P]). A rare piece that lies there is lost when the game closes.
10. **Death takes everything, and the token with it.** Levels kept in the character die too, and the next one joins a grown company as a beginner. See section 9.

---

## 2. Where each number of a player comes from

| Number | Defined | Read on the server | Read on the client or in the shared step |
|---|---|---|---|
| Full health | R/Callings/Calling.cs:27 [P] | `FullHealth` S/ServerPlayer.cs:30 [P], used by all healing. Bypassed at S/GameServer.Connections.cs:124 (loading) and R/Trophies/Charms.cs:368 | `SelfState.MaxHealth` R/Protocol/Entities.cs:67 [P] → G/Interface/HudView.cs:171, G/Interface/Logic/Words.cs:63, G/Play/Flow/Visit.Show.cs:79 and 84, G/Play/Stage/Stage.cs:119, G/Session/ClientSession.cs:153 |
| Full breath | Calling.cs:28 [P] | S/GameServer.Food.cs:45, S/GameServer.Connections.cs:119 | **Shared step** R/Movement/PlayerStep.cs:84 [P]; `MaxStamina` Entities.cs:68 [P] |
| Return of breath | `Stamina.Regen` R/Config/Tuning.cs:48 | | **Shared step** PlayerStep.cs:84, with `Boons.Warm` and `Hungry` |
| Cost of a stroke | `Attack.Stamina` × `Effort` (Calling.cs:45) | | **Shared step** PlayerStep.cs:96 |
| Length of a stroke | `Attack` R/Combat/Attack.cs:12–25 | Combat.cs:173, S/GameServer.Players.cs:60 | **Shared step** PlayerStep.cs:26, 56–61, 100–127, 181. Pictures: see 3.3 |
| Lunge | `Attack.Lunge` | | **Shared step** PlayerStep.cs:181 |
| Reach and arc | `Attack.Reach`, `Arc` | Combat.cs:178–179 | Not read. Only the trail has a length, G/Play/Stage/Actor.cs:119 |
| Harm dealt | `Attack.Damage` × `Might` (Calling.cs:33) × more | `Wound` Combat.cs:205 | Only told, by `HitEvent` |
| Harm taken | `Hide` (Calling.cs:35) | Combat.cs:122 | |
| Guard | `BlockThrough` × `Guard` | Combat.cs:140 | |
| Time to parry | `ParryTime` (Calling.cs:39) | Combat.cs:106 | |
| Speed on foot | `Moving` R/Config/Tuning.cs:26. The same for everybody | | **Shared step** PlayerStep.cs:166. The length of the journey is tested against it |
| Dodge | `Moving.Dodge*` Tuning.cs:34–37 | Combat.cs:93 (safe moments) | **Shared step** PlayerStep.cs:173–178 |
| Room in the pack | `Items.Capacity` R/Items/Items.cs:41 × `Pack` (Calling.cs:41) | `Room` S/GameServer.Requests.cs:150 | Not shown |
| Share when selling | `SellShare` (Calling.cs:43) | R/Trade/Prices.cs:29 | |
| Mana | Calling.cs:30, `Healing.ManaMax` Tuning.cs:100 | S/GameServer.Professor.cs:202–207, Connections.cs:124 | `MaxMana` Entities.cs:71 |
| Hunger | `Hunger.Farmer` Tuning.cs:62 | S/GameServer.Food.cs:18 | |
| Forage | Farmer gets one more | Requests.cs:114 | |

**The whole sum of a blow** (`Wound`, S/GameServer.Combat.cs:200–216):

`damage × Might × Openness × Charms.Dealt × (hide, or 2.6 × max(1, hide) for a riposte) × (0.2 while it turns)`

`Openness` is 1, 1.35 after a parry or a lost footing, 1.61 when laid bare, times 1.3 in the sun (R/Creatures/Beast.cs:109). `Dealt` holds the merchant's pact of 2.2 or 3. A new multiplier multiplies all of that, so qualities that add another act are safer than qualities that multiply.

*Suggestion.* One class `Means`, made anew when tree, worn gear or weapon changes, holding every number of the table that may change. `ServerPlayer.Calling` stays for what a calling is, and `p.Means` replaces it for numbers. What the step needs (tempo, effort, full breath) goes into `Body`, and full health into `SelfState`. `Callings.Get(b.Calling)` in the step (PlayerStep.cs:84, 96) and in `SelfState` (Entities.cs:67–71) must then go.

---

## 3. Weapons and strokes

### 3.1 The table

R/Combat/Weapons.cs:30–53, in the order windup, active, recover, damage, reach, half arc, lunge, stagger, stamina. Prices: sword 0, spear 40, axe 45, crossbow 60, knife 12. The table is compared with the browser version, number for number and count for count (Tests/Rules/Recorded/TableTests.cs:52–63). **Never change it.** Better numbers are worked out from it.

The chain light and follow-up, with the next stroke at the first moment allowed. Worked out by script from the table in steps of 1/30 s, before `Might` and `Effort`, not measured in the game:

| Tempo | Sword, harm a second | Axe | Knife | Spear | Breath a second (sword) |
|---|---|---|---|---|---|
| 1 | 36 | 41 | 36 | 39 | 32 |
| 1.15 | 43 | 47 | 40 | 43 | 38 |
| 1.25 | 46 | 52 | 45 | 47 | 41 |
| 1.4 | 51 | 56 | 51 | 54 | 45 |
| 1.6 | 57 | 65 | 55 | 60 | 50 |

The gain comes in whole ticks, so tempo steps of less than about 0.1 may change nothing on the knife. Faster strokes also spend breath faster, which returns at 24 a second and only 0.7 s after the last effort.

### 3.2 The path of a stroke

1. The button: PlayerStep.cs:144–151 begins it, 117–128 chains it.
2. After each command `Attack(p)` runs (S/GameServer.Players.cs:62 [P] → Combat.cs:168).
3. While `Lands(ActionTime)` is true, each beast within `Reach` and `Arc` is struck once. `Struck` (S/ServerPlayer.cs:55) remembers whom, and is cleared when a new act begins (Players.cs:57–59).
4. `Wound` (Combat.cs:200) works out the harm, wins back owed health, reports the hit, makes noise, slays or shakes.
5. The crossbow lays a `Thing` of kind `Bolt` with damage and owner (Combat.cs:188). It flies in S/GameServer.Things.cs:97 and calls `Wound` with stagger 1. **It forgets which weapon shot it,** so qualities have to be copied onto the `Thing` (S/Things.cs:47).

### 3.3 Everybody who assumes that a stroke has the times of the table

If strokes run faster, each of these must follow:

- R/Movement/PlayerStep.cs:27, 49–65 (`Accepts`), 100–127, 181
- S/GameServer.Combat.cs:171–173 and S/GameServer.Players.cs:60
- G/Session/ClientSession.cs:287 (turning) and **293–301** (`RunAct` lets the shown time run at real speed)
- G/Session/ClientSession.cs:268 (`ActBegan` of others) with G/Play/Stage/Stage.cs:142 (`now - ActBegan`)
- R/Network/SnapshotWire.cs:64 (`RunsTo`) and 188: the time of an act is only sent when it is off by more than 60 ms
- G/Play/Stage/Actor.cs:116–118 (trail), G/Play/Flow/Visit.Show.cs:38 (shot of the crossbow), G/Session/Controls/Facing.cs:20
- G/Characters/Motion/Acts/Arsenal.cs:67–88: every blow is laid out **once**, in the times of the table
- Tools/Balance/Fighter.cs:205

*Suggestion.* Do not scale the `Attack`. Let the clock of the stroke run faster: in PlayerStep.cs:20 add `Dt × tempo` while the act is a stroke. Then every comparison with the table still holds, and the laid-out motion is right without change. What remains is:

- `PlayerStep.Accepts` looks one step ahead (line 55) and needs the same tempo.
- The drive of the lunge (181) must be multiplied by the tempo, or a fast sword covers less ground.
- `RunAct` and `ActBegan` must run at the tempo, so `EntityState` has to tell it for companions.
- **Keep the tempo at 1.5 or less.** The crossbow can only shoot within 0.05 s, one step is 0.033 s, and above 1.5 the moment can be stepped over.
- At tempo 1 the sum must be the same to the last bit, because movement is compared with recordings (Tests/Rules/Recorded/MovementTests.cs, RunTests.cs). Leave the multiplication out when the tempo is 1.

### 3.4 Where each quality goes

| Quality | Hook | Exists already | Watch out |
|---|---|---|---|
| Faster strokes | `Body`, PlayerStep.cs:20 | `Boons` | Section 3.3 |
| Wider reach or arc | Combat.cs:178–179 | | Give both through one function, so that the picture of the swing can ask it too. The trail is as long as the kind of weapon (Actor.cs:119) |
| Falls twice | Beside Combat.cs:180: keep place, yaw, attack and time, and land it again after about 0.2 s | `StrokeX/Z` show how to keep a place (ServerPlayer.cs:67) | `Struck` must have a second list. The echo must not win back health, use up a riposte or count thorns twice. It needs a picture and a sound of its own |
| Burning | A state on the enemy, stepped once a tick | `Waste` GameServer.Professor.cs:174 [P]: harm without footing, credit to the muster, may slay | **Do not use `ReportHit` for each tick.** `HitEvent` holds both bodies still, shakes and rumbles (G/Play/Effects/Feedback.cs:28–68). `Waste` also provokes a beast that waits |
| Freezing | `Fight.Stun(b, Fight.Reel, seconds, open)` R/Creatures/Fight.cs:133 | The Widow's Net and the thorns do so (Charms.cs:154, 332) | It takes back the announced blow, which is right. It restarts when called again, so a great beast could be held for ever. Give a wait for each enemy, and great elites a chill instead |
| Slowing | `ICreatureWorld.IsMired` S/GameServer.Creatures.cs:38 | Steps × 0.4 (Beast.cs:259), turning × 0.35 (Beast.cs:224) | It asks about a **place**. A blow that chills one enemy needs a factor on the enemy in the same two lines. Lunges (`Surge`, Beast.cs:229) are not slowed |
| Chilling aura of a named piece | Add to `IsMired`, as `IsBriared` does (Charms.cs:179) | Almost free | Does nothing to great beasts within a move |
| Throws back | `Beast.Shove` Beast.cs:238 | | |
| Bites through hide | `Charms.Dealt` Charms.cs:161 | `LaidBare` | |
| Shakes more | `stagger` in `Wound` → Fight.cs:167 | | |
| Spreads to the next | After `Slay` in `Wound`, Combat.cs:213 | `ThreadFrom` Charms.cs:170 is the pattern for "the nearest other one" | Depth of 1, or a pack falls at once |
| Answers to a call | `RiteMessage`, `Charms.Call` Charms.cs:285 | Waits, HUD and button text exist, but by `TrophyId` | |

**Fairness stays intact.** None of these touches `StepTelegraphs` (Combat.cs:28) or the shapes. A frozen or slain enemy must have its telegraph removed: `Stun` does it through `Hush` (Combat.cs:25), `Slay` by itself (242). `Hush` leaves blows that have already landed and still run on.

**Randomness.** Never use `_random` for drops or chances: it drives weather and bells, and the recordings count its numbers. `_huntRandom` (S/GameServer.cs:47) belongs to the beasts. Make a third `Rng` from the seed. `System.Random`, `Math.Sin` and the like are refused by a test (Tests/Rules/Behaviour/ArchitectureTests.cs:29).

### 3.5 A shape for gear

*Suggestion,* chosen because it leaves nearly all readers of `WeaponId` alone:

```
sealed class Gear { int Id; WeaponId Kind; QualityId? Quality; PieceId? Named; }
```

- `Body.Weapon` stays the kind. Motion, icons, trail, table and hide of beasts go on as they are.
- A player has `Gear[]` beside or in place of `WeaponId[]`, replaced and never changed, because snapshots share it (ServerPlayer.cs:36). `Gear` itself never changes either; crafting makes a new one with the same number.
- The number is unique within the world and saved with it, or taken from the character. The client sends it back to equip, sell, give or work on a piece.
- `Goods` (R/Trade/Goods.cs:7) holds one int and a bool, and its text on the wire is a name. It cannot name a single piece. Selling gear needs a message of its own.
- If armour or rings are wanted later, add a slot to `Gear`. Today there is only the weapon in the hand. The user's words ask for weapons.
- How many: the pack has no limit by weight. *Suggestion:* six weapons, since `Swap` walks through all of them with one key (G/Play/Flow/Visit.Input.cs:88–93).

---

## 4. Items and materials

- **To add one:** `ItemId` at the end (ItemId.cs:5, the order is part of the protocol), a row in `Items.All` in the same order (R/Items/Items.cs:9: name, price, most, one line of text), an icon (section 11.4), and a mesh if it lies on the ground.
- **Names** come from the enum by themselves (`Names<T>`, R/Items/Names.cs:11): lower case, with an underscore between words. Values must run from zero without gaps.
- **`Inventory`** (R/Items/Inventory.cs) is one count for each kind. Good for coins and materials, of no use for pieces of gear.
- **Room:** `Items.Capacity` (Items.cs:41): `Max × Pack`, except for things of which one is enough and for coin, which is 999 for all. What does not fit is lost without a word: `Gain` (S/GameServer.Requests.cs:153) returns what fitted, and the caller has to say so.
- **Already there and useful as materials:** silver dust (hounds bleed from it, 14 coin), blessed salt, rowan, lamp oil, wood, yarrow. *Suggestion:* only three or four new ones, each from another kind of demon, for example ash that stays warm, a black claw, cold ichor, a sinew. Every new kind adds a row in the pack, which already lists up to 22.
- **The belt** (G/Interface/Logic/Words.cs:147) lists what can be used. `Belt.CanUse` decides whether the pack shows "Use", so materials stay out of it. Ten places are taken.
- **`Use`** (Requests.cs:162) ends in `Eat`, which ignores what is no food. Silver on an edge is the model for a treatment that lasts (240 s, line 176).

---

## 5. Crafting

There is one craft, cooking, and only the cook knows it.

- `Recipe` and `Recipes` (R/Items/Recipes.cs): makes one `ItemId`, needs an `Inventory`. `Inventory.Covers` (Inventory.cs:52) checks, `TryTake` pays.
- Server: `StartCooking`, `StepPot`, `WhyNotCook` (S/GameServer.Food.cs:80–110). It checks calling, fire within 3.6 m, needs and room; takes 4 s; is broken off by walking, an act, a blow (`Hurt`, Combat.cs:158) or the end of the fire. **The needs are taken at the end,** so nothing is lost by breaking off.
- Client: `PotPage` (G/Interface/Panels/TradePages.cs:90), `Words.WhyNot`, `Words.Meal` (Words.cs:93–113), key `Cook` (Visit.Input.cs:83), gauge `_pot` (HudView.cs:87, 198), body at work (G/Play/Stage/Stage.cs:51).
- Recipes are compared with the browser version, with their count (TableTests.cs:90, 103). Crafting must be a **table of its own**, not more `RecipeId`s.

*Suggestion.* `WorkId` with a table `Works`: needs coin and materials, makes an item, or puts a quality on a chosen piece. At the smith by day, because he exists as a trader (`ShopId.Smith`) and closes at 0.55 of the night, and small things at a camp fire. The same questions in the same order as `WhyNotCook`, in a public function like `Healer.WhyNotCast` (R/Callings/Healer.cs:28 [P]), so that page and server give the same reason.

The unused place is worth noting: the farmer finds herbs, the cook cooks, the merchant trades. The soldier has no craft.

---

## 6. Trade and coin

- **Buying:** `Buy` (S/GameServer.Trade.cs:71). A weapon is refused when its kind is owned already (line 75). `TakeUp` (82) adds it, takes it in hand, and gives 8 quarrels with a crossbow.
- **Selling:** `Sell` (92), `ItemId` only, one piece at a time. **A weapon cannot be sold at all.** `Prices.Sell` (R/Trade/Prices.cs:26) never pays for coin.
- **Prices:** 40% of the worth, 60% for a merchant, up to 15 points more by haggling. `Goods.Worth` (Goods.cs:20) reads the static tables.
- **Purse:** 160 at most, 54 back each morning, shared by all buyers from that trader (Trade.cs:29, Pace.cs:100). Four traders exist, three of them in Gravehaven.
- **Range:** 5 m, on their feet, not indoors (Trade.cs:18–26), or from afar through the merchant's ledger, but only while `Director.Awake == null`.
- **Stock:** fixed for each shop, more for merchants (R/Trade/Shops.cs:12–27).
- **Tests that hold the economy:** nobody profits by buying and selling in one town (Tests/Rules/Behaviour/TradeTests.cs:12), a merchant is always paid at least as much, each round won shows, rare stock is never a weapon (71).

**Coin today**

| In | Coin |
|---|---|
| Starting purse | 35 to 120 (Callings.cs) |
| Commission, at two stages, for each player | 40 and 120 (R/Quests/Expedition.cs:49–57) |
| A beast that has nothing left to teach | 90 (S/GameServer.Combat.cs:252) |
| All traders of the city, for the whole company | 160 each at first, then 54 each a day |

| Out | Coin |
|---|---|
| All three weapons of the smith | 145 |
| A night's kit (3 bandages, 2 oil, 6 wood, bread) | about 50 |
| Trophies | 30 or 15 for each indulgence. The Hollow Purse takes **all** the coin (Charms.cs:105–108) |

So there is no use for hundreds of coins. If demons drop coin, there must be something to buy: work by the smith, a rare piece on the stall for a day or two, materials, a second chance at a quality.

*Suggestion.*
- "Coins that can be traded in to merchant" is met by coin as it is. A second currency would need a second row everywhere.
- Aim for 30 to 60 coin for each player in a night that was fought through, given as few, whole amounts. One trip to town then buys the kit, and two or three buy work.
- Gear may be sold at 40% like everything, out of the same purse. A named piece is worth more than a purse holds, so say so in words and refuse, or let the smith take it in part exchange.
- Beware of the Hollow Purse: richer players lose more by it, and everybody has the least it needs. That is acceptable, but its text names 30 coin.

---

## 7. Trophies and rites

- Table: 25, one for each beast and calling (R/Trophies/Trophies.cs [P]). `PerBeast` follows the number of callings.
- Worn: three, changed only at rest (`IsAtRest`, S/GameServer.Death.cs:130; Requests.cs:31).
- Effects: all in `Charms` (R/Trophies/Charms.cs [P]). `Has(p, id)` gives the number behind a worn trophy, or 0. Called from:

| Question | Place |
|---|---|
| Guarding others, guard all round, rooted | Combat.cs:79–103 |
| Untouchable | Combat.cs:95 |
| Harm taken, and being spared | Combat.cs:122, 159 |
| Harm dealt | Combat.cs:205 |
| After a parry | Combat.cs:111 |
| Mired ground | Creatures.cs:38 |
| Fire, table, raising, rowan | Things.cs:19, Food.cs:46 and 52, Players.cs:97–99, Requests.cs:217 |
| Every tick | Players.cs:39 |
| The Professor's | Professor.cs:45, 71, 144 |

- `Charms.Dealt` is **not a pure question.** It counts thorns, ends being overlooked, and may stun (148–162). Do not call it a second time for an echo or for fire.
- State and saving: `CharmState`, `CharmSave` (R/Trophies/CharmState.cs), read back with care: unknown or foreign things are dropped (`Load`, Charms.cs:387). Copy this for gear and trees.
- **Keep the three apart for the player:** trophies say *what you have faced*, trees *what you have become*, gear *what you carry*. An effect should live in only one of them. Taken already: guard for others, tracks, net, reeds, grove, warm fire, decoy, overlooked, thorns that hold on the fifth blow, briars that slow in the shadow. A named piece that slows all round is close to the last one, which is the user's own example, so it should differ in what is seen and in who can have it.
- `TrophyTests.cs:28` refuses texts with a percentage. The same test suits gear and tree nodes.

---

## 8. What drops, and how it reaches the hand

**Today** nothing drops. `Slay` (Combat.cs:229) is only for the five: it tells of the death, gives each member of the muster a trophy, tells the director that this beast is dead **for ever in this world**, and saves everybody. A demon needs an end of its own that shares only the parts that fit.

**Who took part:** `Muster` (R/Creatures/Director.cs:306): whoever struck, was struck or helped, or stood within 45 m for 40% of the fight. One muster for each beast, found by `IndexOf` (Creatures.cs:67). *Suggestion:* one muster for a whole pack, not for each demon.

**Who counts as an enemy.** These ask the list of the five or `Director.Awake`, and must also know of demons, or goods and healing behave wrongly beside a pack:

- Struck by strokes and quarrels: Combat.cs:176, Things.cs:117
- Heals slowly in a fight: `IsInAFight` Food.cs:76
- Helping counts: `HasHelped` Combat.cs:257
- At rest, and the trade from afar: `IsBeastWithin` Creatures.cs:97, Trade.cs:21
- Mending aura in danger, and the shadow: Professor.cs:145, 169 [P]
- Resting through the night: `Director.IsCalm` S/GameServer.Rest.cs:25
- Newcomers wait: Death.cs:108, 117
- Tracks, net: Charms.cs:263, 332
- The client: `Targets.IsBeast` G/Session/Scene/Targets.cs:12

**A loophole at dawn.** A pack that evaporates gives nothing, or people will wait beside a fire for goods. In the sun the five take 1.3 times the harm (`SunWound`, Tuning.cs:128), so the last minute of the night would be the best time to hunt demons if the rule were taken over.

**On the ground or into the pack?**

| | For | Against |
|---|---|---|
| On the ground, for whoever takes it | Seen, exciting | Quarrels. Decision 13 says that a company never argues over loot. Lost when the game closes |
| On the ground, each sees their own | Seen, no quarrel | `OnlyFor` is by calling (Things.cs:28), and `_shownOnlyTo` too (S/GameServer.Replication.cs:18). Both need "by player" |
| Straight into the pack, with a word | Nothing is lost, simple | Nothing to see |

*Suggestion.* Coin and materials: straight into the pack of everybody in the muster, with one line for a whole pack of demons and not one for each. Gear: rolled for each player by themselves, lies where the leader fell as a thing that only its owner sees, and goes into the pack by itself when they leave, at dawn, or when they save. That keeps decision 13.

If something lies on the ground:

- `EntityKind` gets a value **at the end** (Entities.cs:6), `Interact` a case (Requests.cs:69), `Targets.CanUse` a case (Targets.cs:14), `Words.Prompt` a line (Words.cs:13), and the 45 m of `AddNear` (Replication.cs:152).
- `Prop.Improvise` draws **nothing** for an unknown kind (G/Play/Stage/Prop.cs:128), so a forgotten model is invisible and not strange. For weapons the meshes of the hand exist (`Art/Meshes/Gear`), but the list for `Prop` holds only `Things`, `grave_`, `stone_` and `vigil` (Editor/Play/EffectStep.cs:19). Add the folder there and raise the version of the step.
- A `Glow` (Prop.cs:87–93) is a real light. One for a rare piece is fine, one for each coin is not.

**How rare?** *Suggestion:* count by nights and not by kills, so that more demons do not mean more gear. For example: one ordinary piece for each player in two or three nights fought through, one named piece for a company in the length of a journey, never one that somebody has already, and a chance that grows after each night without one. The journey sees about three nights (docs/GAME_DESIGN.md), so a rarer drop than that is never seen by most.

---

## 9. Shared experience, levels, death

Nothing of this kind exists. The nearest are `Dawns` and `Encounters` (ServerPlayer.cs:73–75).

**Everything that lives as long as a character:** pack, weapons, journal, deals, trophies, dawns, place, health, mana (`CharacterSave`, R/Saves/Saves.cs:8 [P]). **As long as the world:** time, day, stage of the errand, weather, purses, gathered places, hunt, graves (48).

**Death** (`Die`, S/GameServer.Death.cs:41): a report, a grave, the save replaced by the report, the token closed for good. The same player may join at once as somebody new, on the road 60 to 120 m behind the company, with the kit of the calling. The page of the end names coin and trophies that are gone (G/Interface/MomentView.cs:71–73), and the report holds only these (R/Server/DeathReport.cs, written at SaveJson.Fates.cs:64).

**What that means for levels**

| Kept in | "Groups share experience" | After a death |
|---|---|---|
| The character | Everybody near gets the same amount | Begins at level 1 beside a company of level 8. With packs that grow with the company, the newcomer dies again at once |
| The world | One number for the company | Nothing of the growth is lost. Death costs gear, trophies and choices, no longer strength |
| **Both** *(suggestion)* | The company has the experience and the level (world). The points are spent by the character | The new one has the points of the company's level, or two thirds of them, and spends them afresh. Trophies, gear, coin and name are gone |

The third keeps "death is final" for all that is personal and never makes a friend useless. It also answers two questions at once: whoever joins late is as strong as the rest, and one character for each calling in the same world may be swapped without growing each from nothing. **This is a question for the user** (section 13).

**Who earns, and for what.** *Suggestion:* the company earns as one, by the muster of the pack, also while somebody lies fallen. Nothing for those who are elsewhere is needed when the number belongs to the company. Reasons to give it: packs beaten, elites, great elites, a dawn outside the walls, clues read, the stages of the errand. If only killing pays, the night is no longer something to survive but something to harvest, and the first question of the design ("where will you be when the sun sets?") goes away.

**How fast.** A journey sees three nightfalls, and most worlds are played for some hours. *Suggestion:* about 10 to 12 levels, 2 to 3 in each night fought through at first, and a table of whole numbers in the rules.

**Hooks:** `WorldSave` and `SaveJson.Write(WorldSave)` (R/Saves/SaveJson.cs:61, 78 [P]), `Restore` and `SaveWorld` (S/GameServer.Connections.cs:200, 225 [P]). `SaveWorld` runs every 30 s, at each fall and at each slain beast, so a crash costs at most half a minute. World and characters are separate files: write both when a level is gained, and on loading give points = level − spent, never less than 0, so that the two cannot disagree.

---

## 10. Skill trees

### 10.1 Where a calling lives

`Calling` (R/Callings/Calling.cs [P]) with numbers, `Callings` (table), `Perks` (four lines shown on the title page and in the journal). Tied to a calling by code: cook (Food.cs:105, Visit.Input.cs:85), farmer (Food.cs:18, Requests.cs:114, S/GameServer.cs:66), merchant (Trade.cs:57 and 109, Prices.cs:32, Shops.cs:32), Professor (Healer.cs, Requests.cs:193, ServerPlayer.cs:104, SaveJson.cs:25, Replication.cs:181).

Four callings are compared with recordings, numbers and perk texts included (TableTests.cs:66). **A tree must add, and never rewrite, this table.**

### 10.2 A shape

*Suggestion:*

```
enum SkillId { ... }              // the name is the key in saves and messages
sealed class Skill { Id, Calling, Branch, Name, Effect, Needs (SkillId?), Tier, Points }
static class Skills { All, Of(calling), WhyNotLearn(calling, learned, points, id) }
```

- `WhyNotLearn` is public and pure, and used by the page and by the server, like `Healer.WhyNotCast`.
- Spent only at rest (`IsAtRest`), like trophies. A blow closes the open page (G/Play/Flow/Visit.News.cs:25), so nothing is spent by mistake in a fight. This does not cover harm without a `HitEvent`, such as burning.
- About 8 to 10 nodes in two branches for each calling, 40 to 50 in all. Each with a name, one sentence and a test that it does what it says. That is the largest single piece of this work, as the trophies were.
- Nodes that build on the calling: a soldier's riposte that strikes all round, a farmer's fire that spreads less far, a cook's meal that lasts through a night, a merchant's coin that turns a head. Not +5% of anything.
- Relearning: the user did not ask for it. The Professor's lock makes it matter. *Suggestion:* none in the first version, except that a new character chooses afresh.

### 10.3 The Professor's two branches

**All the ways in which she heals, each of which the lock must close** (all [P]):

| Way | Place |
|---|---|
| Mending aura, for others and herself | `MendByAura` S/GameServer.Professor.cs:138, through `Casts(AuraKind.Mending)` S/ServerPlayer.cs:104 |
| Spell | `Healer.WhyNotCast` R/Callings/Healer.cs:28, `BeginCast` Professor.cs:51, and `SendSpell` 63 for one under way |
| Yarrow shared with all near | `ShareHerb` Professor.cs:88, from `Use` Requests.cs:193. When locked, fall through to `Eat`, so that yarrow is not dead weight in her pack |
| What runs on from the spell (Widow's Thread) | Charms.cs:170 |
| The aura on a leash (hound's trophy) | Charms.cs:167 |
| Giving back what the shadow took (saint's trophy) | `GiveBack` Charms.cs:186 |
| Rowan grove, supper bell, kettle | Belong to other callings. Not touched |

What is left open and needs an answer: linen, bread and other food on **herself**, which anybody can do; being healed by others; raising the fallen. *Suggestion:* the lock closes her arts and nothing else. The shadow costs her 1.5 health a second, and without linen she could not live with it. The words on the page must then be exact: "Your aura, your spell and your herbs will mend nobody, yourself included. Linen and food still do." "In no way" of the decision can also be read more strictly, so I list it in section 13.

**Consequences of the lock**

- `AuraKind` has two values, the wire gives it one bit (SnapshotWire.cs:81, 87), and the end of `TurnLight` sets `Mending` (PlayerStep.cs:110). A Professor who is locked and not in her shadow has **no** aura. Either a third value, with two bits, or `Mending` stays and `Casts` says no. The second is smaller, but the picture (`EntityState.Aura`, Replication.cs:181) would then show a light that mends nobody.
- The client foretells spell and turning by `Healer.WhyNot…` (G/Session/ClientSession.cs:123–149), which reads `Body`. The lock must be in `Body` or be an argument, or the client shows spells that the server refuses.
- Two of her five trophies do nothing without the spell (hound, widow), and the saint's would heal. *Suggestion:* a second sentence for each, for the shadow, for example the leash that lets her shadow reach whoever was struck last. At the least their text must say that they sleep.
- **Mana has no other use** once the spell is gone. The shadow branch could spend it, or the gauge must go.
- Four lines of perks (Callings.cs:75–81) promise healing, on the title page and in the journal. The journal must say what is true now.

**Larger and stronger aura.** `AuraRadius` 5 m (Tuning.cs:92) is one number for both auras and is read at Professor.cs:144, 170 and Charms.cs:190; `ShadowHarm` and `ShadowCost` (96) at Professor.cs:160, 170. They become numbers of the player. **The radius must be sent,** for her and for everybody who sees her, because `EntityState.Aura` tells only the kind and the picture must show what counts. The harm goes to **every** enemy inside, so with a pack of eight at 2.5 a second it is 20 a second for 1.5 health. The number was balanced against one beast. Measure it anew with packs before the branch makes it larger.

**The threshold.** *Suggestion:* at 12 points, the lock comes with the fifth point in the shadow. Written as one constant, asked by one function `Skills.LosesHealing(learned)`. The page says it when four are spent, and the fifth has to be pressed twice, the second time under a sentence of its own. She may still have points in the light branch. They sleep, so say so.

**Two leftovers in that tree** that must be gone before anything is built on it: numbers are read from the environment of the PC at Callings.cs:83 and 86 and at Professor.cs:10. They are surely for tuning, but client and server on two PCs would step differently.

---

## 11. The page, the words and the icons

### 11.1 Pages

- `PanelHost` shows one `Page` at a time (G/Interface/Panels/PanelHost.cs). `Relist` keeps place and focus **by the name of the element**, so each button needs a name of its own (`b.name = "gear-" + id`).
- `JournalPage` (G/Interface/Panels/JournalPage.cs): tabs in line 26, `switch` in 65, and **`KeyOf` in 76, which must contain everything that a tab shows,** or the page does not change. Arms are listed at 94–102. "Yourself" (157) shows calling, perks and company.
- `ShopPage` (TradePages.cs:10): `KeyOf` is pack and number of weapons (40–42). A swapped piece of gear changes neither.
- Parts: `Ui.Line` (a row with icon, name, text, price), `Ui.Word`, `Ui.Box`, `Ui.Text` (Parts/Ui.cs:30–41). Everything can be reached with keys and gamepad because rows are buttons. Styles in `Interface/Resources/LongNight/Interface/Night.uss`. `line-rare` is the only mark of rarity (line 54).

*Suggestion.*
- **Pack:** a piece is a row like the others: "Arming sword that burns", with what it does. A named piece has the ember colour, its history and its effect. No numbers.
- **Tree:** a tab "Craft" with two columns, one for each branch, as `Ui.Line` rows from top to bottom. Lines between nodes can be drawn with `Painter2D` as in Parts/Icon.cs:138. No new kind of page is needed.
- **Smith:** a third column or a second page beside "Buy" and "Sell".
- **Selling gear by mistake** cannot be undone. Two presses for gear, and the piece in the hand is not offered.

### 11.2 On the screen while playing

`StepArms` (HudView.cs:202) shows the icon and name of the weapon, made again only when `kind × 1000 + quarrels` changes, so two axes would show the same name. `Words.Arms` (Words.cs:54) makes the text. Short notes: `Note` (HudView.cs:120), at most five for 6.5 s each. A pack of eight that drops a line each would push everything else out. A new level fits `Counsel` or `Omen` (131, 147); a named piece fits the great moment of the trophies.

### 11.3 The great moment

`MomentView.ShowTrophy` (G/Interface/MomentView.cs:38) stops the player with name, history and effect, and `Visit.ShowTrophy` (Visit.Show.cs:139) waits until the fight is over. The queue holds `TrophyId`s (Visit.cs:51). Made general, it serves named pieces. It waits for `_danger.Phase == 0`, so packs must be known to `Danger` (G/Session/Scene/Danger.cs).

### 11.4 Icons

`Icons.Sources` (G/Interface/Logic/Icons.cs:10): strokes on a sheet of 48. Unknown names show a seal. `SceneTests.cs:123–125` demands a drawing for each `ItemId`, `WeaponId` and `CreatureKind`, and that all strokes lie on the sheet. Needed: one for each material. Qualities can be a small second icon beside the weapon (fire, frost, echo). Named pieces may have one each.

### 11.5 In the hand

- The mesh is found by the name of the weapon (`Actor.cs:70` → `HeldItem.Show`, G/Characters/View/HeldItem.cs:23). A named piece can have a mesh of its own under another name, if grip and motion still get the **kind** (`Arsenal`, keyed by kind).
- Burning and frost: `Specks` has flame, ember and frost ready (G/Play/Effects/Specks.cs:7), with fixed limits for each kind (28–37: 260 flames, 320 of frost). Six burning demons and a camp fire share the 260.
- `BladeTrail` takes one material for all (G/Play/Effects/Trails.cs, made at Actor.cs:37). A second for fire and one for frost is enough.
- Enemies that burn or freeze need to be told. `EntityState` has only `Bare` (Entities.cs:45). Add one field for the state.

### 11.6 Sound

`Sounds.Own` (R/Protocol/Sounds.cs:23 [P]) lists every name that the rules ask for, and `SoundTests` demands that each can be played. The order list `tools/unity/cues.txt` may hold no more than 70 (Tests/Play/SoundTests.cs:29). `coin`, `trophy_gain`, `ui_accept`, `impact_flesh`, `parry`, `fire_loop` exist. Do as `SoundCue` does: a name of its own with a recording to fall back on.

---

## 12. Messages, saves, tests

### 12.1 From the client

Each new message needs all five places: class (R/Protocol/ClientMessages.cs), check (ClientMessageCheck.cs:14), reading (ClientMessageJson.cs:20), writing (97), handling (S/GameServer.Requests.cs:13).

| Wish | Change |
|---|---|
| Take a piece in hand | `EquipMessage` has a kind. Add the number of the piece, optional |
| Sell, give, break up a piece | New, with its number |
| Work at the smith | New: `WorkId` and perhaps a piece |
| Learn | New: `SkillId` |

None has to be predicted. Equipping is not predicted today either (Requests.cs:20): the body changes with the next snapshot. A swap to a faster sword is then right by itself, because the tempo comes in the same body.

### 12.2 To the client

- **`SelfState`** in JSON (ServerMessageJson.cs:98, reader 59) **and** in the packed form (SnapshotWire.cs). Both must be done.
- **Belongings** (ServerMessageJson.cs:117, ServerMessageReader.cs:80) is the right place for gear, learned skills and points: it is sent only when it differs. But it is **written out as text for every packed snapshot, for each guest,** just to be compared (SnapshotWire.cs:133). Six pieces are fine. Do not put names or texts in it.
- **Traits** (SnapshotWire.cs:77–88), one number of bits:

| Bits | 0–3 | 4–6 | 7–10 | 11–12 | 13–19 | 20 |
|---|---|---|---|---|---|---|
| Holds | act (13 of 16 used) | weapon (5 of 8) | calling (5 of 16) | boons (full) | flags | aura |

  Bits 21 and up are free. **A third boon would silently become `Grounded`.** Move `Boons` to 21 and up.
- **Numbers** (67–81): 24 doubles sent by a mask of 64 bits. Full health and tempo fit there. Raise `NumberCount` and fill `Read`, `BodyOf` and `Self` (313).
- **`Body`** stays flat, since it is copied by `MemberwiseClone` (Body.cs:60).
- **`EntityState`:** tempo, state (burning, frozen), radius of the aura, look of the piece in hand. Each needs `Field`, `Thing`, `Reduce`, `Restore`, `Compare`, writing and reading in SnapshotWire.cs, and JSON on both sides. The next free flag is 524288.
- **Company:** if the level is told once for all, put it in `WorldState` (Entities.cs:110; the packed form compares its fields one by one at 132 and 144). `PartyMember` packs calling and `Down` in one byte (SnapshotWire.cs:171, 305).
- **Events:** an unknown one is refused by the writer with an exception (ServerMessageJson.cs:166) and left out by the reader. New: something was won, a level was gained.
- **`Protocol.Version`** is 7 in the Professor's tree (ServerMessages.cs:9). Raise it once.

### 12.3 Saves

- Written in SaveJson.cs:15 and Fates.cs:10, read in 40 and 32. Unknown names are left out and missing ones take the ordinary value, so **old saves open without a change**. Test it with a file from before.
- Going back: a save with gear opened by an older game loses the gear at the next save, without a word.
- Two classes write files: `FilePersistence` (rules, for the server without a screen) and `FileSaves` (G/Session/Saves). Both use `SaveJson`, so neither changes.
- Reading is a border, as for messages: clamp levels, drop skills of another calling or without what they need, drop qualities that are not known, at most so many pieces.
- `CharacterSave` is made new for each save and must not share lists with the player, since another thread writes it (Connections.cs:242–249).
- Things lost today at every start: whatever lies on the ground, silver on an edge, what a bandage still had to give.

### 12.4 Recorded comparisons

| Test | What breaks it | What to do |
|---|---|---|
| TableTests.cs:35 items | It demands the same **count** | Compare the first 22, as was done for the callings (69–71) |
| TableTests.cs:52 weapons | Any new `WeaponId`, any change of a number | Do not add kinds. Gear lies on top |
| TableTests.cs:87 recipes | Any new `RecipeId` | A table of its own for crafting |
| MessageTests.cs:44 | `(ItemId)22` must be refused, and is the next free number | Take 99 |
| Support/StateHash.cs:41 | Folds in the count of **every** `ItemId`, so each new one changes every hash, also at zero | Only the first 22 |
| RunTests.cs:128 | New fields in messages and saves | Add their names to `New` |
| RunTests.cs (counts of random numbers) | Any use of `_random` | An `Rng` of its own |
| PriceTests | New goods, other shares | Leave `Prices` as it is for the old |
| MovementTests, RunTests | Any other last digit in the step | Tempo 1 takes the old path |

The runs have `Hunts = false`, `Pace.Browser` and `BrowserTown`. The new night should have its own switch in `GameServerOptions` in the same way.

### 12.5 Other tests that will speak up

- `HardlyAllocatesBetweenSnapshots` (ArchitectureTests.cs:92): at most 64 bytes in an ordinary tick. No LINQ and no lists in what runs each tick.
- `TradeTests.cs:12` covers items only. When gear can be sold, extend it: work plus material must never be worth less than the sale of what comes out.
- `TrophyTests.cs:18` counts 25.
- `Tools/Balance/Fighter.cs:71` dresses the bots. They need gear and skills to say anything about balance, and `IsBeast` there knows a beast by having a `Manner`.

### 12.6 New tests worth having

- For each quality and each named piece: it does what its text says, and nothing when it is not in the hand.
- Prediction with a fast weapon over a delayed line: no correction in a chain of twenty strokes.
- One stroke through eight enemies wins back no more than through one.
- Two thousand nights with one seed: how many pieces, how much coin, in whole numbers.
- A locked Professor beside a wounded friend, by each way of the table in 10.3: nothing mends.
- Old save in, new save out, in again: the same.
- Four players earn at the same moment, one of them fallen, one away.

---

## 13. Questions that belong to the user

1. **What becomes of the company's level when somebody dies?** Kept by the company (my suggestion), or lost with the character?
2. **What does "unable to heal" close?** Only her arts, with linen and food left to her (my suggestion), or everything, so that she depends on others entirely?

## 14. What the docs say otherwise now

- docs/GAME_DESIGN.md: "There are no packs of small enemies", "Beasts stay rare", "At most one in a night", twenty trophies and four callings, the table of callings.
- docs/DECISIONS.md: 13 (few beasts, loot is personal and tied to a calling). The new gear is personal, but not tied to a calling. Decision 9 speaks of four callings.
- docs/NETWORKING.md still describes the browser version.
- Counsel, omens and the lines of the smith speak of single beasts.

## 15. An order of work

1. **Before anything else:** `Means` in place of `Calling` for numbers, wider bits on the wire, cap on health won back in one stroke, items and hash compared up to 22. No change in play, and all tests stay green.
2. `Gear` in rules, saves, messages and the pack page, with a dev command `gear <kind> <quality>` beside `give` (S/GameServer.Dev.cs:19).
3. Qualities: reach and burning first (server only), then freezing and the echo, then tempo with prediction and the client's clocks.
4. Coin and materials from packs, the smith's work, selling gear.
5. Level of the company, trees, the page. The Professor first, because she has the hardest rule.
6. Named pieces, the great moment, looks and sounds.
7. Balance with bots in packs. Then the docs.

**Files that nearly every part touches,** so give them to one builder at a time: `R/Movement/Body.cs`, `R/Movement/PlayerStep.cs`, `R/Network/SnapshotWire.cs`, `R/Protocol/*`, `R/Saves/SaveJson*.cs`, `S/ServerPlayer.cs`, `S/GameServer.Combat.cs`, `S/GameServer.Requests.cs`, `S/GameServer.Connections.cs`, `G/Interface/Panels/JournalPage.cs`. The Professor's builder has most of them open now. New files need their `.meta` beside them.
