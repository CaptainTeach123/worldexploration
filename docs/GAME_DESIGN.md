# Game design

**Question:** where will you be when the sun sets?

## The loop

Prepare in Gravehaven, travel, investigate, choose ground before dusk, survive, arrive. The dial at the top of the screen shows how much light is left, and is the most important instrument in the game.

| Phase | Default | What changes |
|---|---|---|
| Day | 25 min | Creatures are dormant. Trade, gather, read, travel |
| Dusk | 5 min | Birdsong stops, bells toll, fog gathers, lamps are lit |
| Night | 15 min | The gate shuts. Creatures wake |

Creatures obey daylight inside their own behaviour (`hound.wild`, `warden.rule`, `voice.veil`), not through a spawn timer.

## Callings

Each character has one calling, chosen on the title screen and kept for good. Solo and each server remember one character per calling. The numbers are in `classes/classes.ts`, and those of the Unity version in `Rules/Callings/Callings.cs`. The Professor and the Veteran exist only there.

| Calling | Only it can | Arms |
|---|---|---|
| Soldier | Deal 25% more damage, take 15% less, guard and parry better, tire less in a fight | Sword and crossbow |
| Merchant | Sell for 60% of worth instead of 40%, haggle, see extra goods, carry half as much again | Knife |
| Farmer | See and gather herbs, roots, berries and mushrooms, gather one more of everything, hunger more slowly | Axe |
| Cook | Turn ingredients into meals at a lit fire | Knife |
| Professor | Mend everybody near her, close a wound with a spell, find healing herbs, turn into her own shadow. The weakest in a fight | Knife |
| Veteran | Pull small demons to him with a hook and himself to great beasts, push harder than anybody, bear the most, answer a parry with a riposte. One hand: no crossbow, no spear | Rapier |

- **Haggling** is push-your-luck, once a day with each trader: 85%, 65%, then 42%. Each win is worth 5% both ways. A failure raises prices by 15% until tomorrow.
- **Trade goods** (pepper, wine, pilgrim badges) sell for 1.9 times their worth in the town they do not come from.
- **Traders** spend at most 160 coin a day. A unit test checks that nothing can be bought and resold at a profit in one town.
- **Forage** is sent only to farmers, and healing herbs only to professors. Other clients never learn that they exist.
- **A company** still holds four, so two callings are always missing.

### The Professor

A stout botanist with a wide hat, who sent her best pupil with the caravan. She keeps others on their feet and is poor company for a beast: 80 health and 85 breath where others have 100, 35% less harm in every blow, a worse guard and a shorter parry. The numbers are in `Healing` in `Rules/Config/Tuning.cs`.

| What | How it works |
|---|---|
| Mending aura | Everybody on their feet within 5 m wins back 0.8 health a second, she too. 0.25 while a beast is awake within 45 m. Several professors do not add up. The fallen get nothing |
| Shadow aura | She turns into the shadow of herself in 1.5 s, standing still. A blow of a leader or of a great beast strikes her out of it. Small demons hurt her in it and do not stop it. Whatever hunts her and reaches into the 5 m loses health, the three nearest at once: a great beast 9 a second, a demon 6. She loses 1.5. It heals nobody and harms no traveller or townsman. When she is down to 12 health it lets go of her by itself, whatever heals her meanwhile, and harms nothing more. It never kills her. A beast that is changing its manner feels a fifth of it, as of every blow. Inside the wards of a settlement it harms nothing, and from within a kept fire or a ring of salt no demon outside. 6 s have to pass between changes |
| Healing spell | 35 health over 1.5 s for one traveller within 12 m whom she can see, or for herself. Costs 25 of 100 mana, 3 s from one to the next, not as the shadow. The spell leaves her hands half a second into the act of 0.9 s. A blow before that breaks it and costs nothing, and so does every refusal |
| Mana | Comes back only by walking in through the wall of Gravehaven, all at once, and only after having been 60 m outside it. The abbey gives none. It is saved, and leaving the game gives none |
| Herbs | About forty places off the road where only she sees yarrow. They stand there again at every dawn. She carries six, and one of them gives everybody hurt within 5 m 25 health over 8 s. For everybody else yarrow is still food, and she may give it away |

- **Whom the spell goes to.** The wounded companion nearest to the aim, who is marked with a ring and named beside the key. Whoever is whole comes last. With the mouse, somebody plainly pointed at who is whole or too far away is refused in words, so that a spell is not spent on the wrong person. Herself when she points at nobody, or with a key of its own.
- **Both auras are seen by everybody.** A wreath of leaves and motes for mending, which is faint until somebody in it is hurt, and torn violet smoke for the shadow. Marks of coming blows are drawn over them.
- **A blow does not undo her work.** Linen and food are undone by the next blow, a spell and a herb are not. That is what makes her worth a place.
- **The shadow is a wager, not a second weapon.** It is worth it to finish a beast that is nearly dead. It began at 2.5 health a second, and bots lost fights by every use of it, because a beast has 950 to 1850 health for each hunter. At 6 it cost a careful bot nothing to finish with it. The owner played it and found it too weak, so it is 9 from a beast and 6 from each of three demons. A Ribling lasts 4, 5, 7 and 11 s in it in the four steps of the depth, where it lasted 9, 11, 16 and 26. It was five demons for a while, and then she won against eight at once where the cook did not. With three she wins about as often as the cook, sooner, and falls more often. Over whole nights alone, careful bots who use it live rather less often in the two deep steps than those who leave it: 50 and 12 of 100 nights against 78 and 22, and no more often in the first two.
- **She should not meet the Wychwood Warden alone.** Careful bots never beat it with her and practised ones about one time in ten. Its blows are too heavy for 80 health, and her knife arm is too slow to end it before her strength and linen do. Alone, she gets away from it or comes back with company.
- **No mana on the road.** A hundred is four spells for the whole way to the abbey, unless the company turns back.

### The Veteran

An old sergeant of the Wardens who taught the captain, and lost his left hand at the toll bridge. He bears the most and pushes the hardest, and is no better soldier: the soldier has the guard, the longer parry, the bow, the harder blow and more breath. The numbers are in `Fencing` and `Hooking` in `Rules/Config/Tuning.cs`, and in `Callings.cs`.

He moves upright and heavily, with a slight limp: the left knee is stiff. He fences side on, right foot ahead, in steps in which one foot never passes the other. The launcher hangs with its weight, waits at the hip in a fight, and goes first when he runs into a crowd. His lamp hangs at his belt, because he has no hand for it.

| What | How it works |
|---|---|
| Body | 130 health and a tenth less harm in every blow. 95 breath. Weighs half as much again as others: 1.5 standing, 3 behind his guard, 2.4 at a run or in a dodge. His shoulder, his dodge and his heavy thrust throw small ones half as far again. A leader still moves him, and he goes round a great beast. His touch harms nobody |
| Rapier | Reaches 2.8 to 3 m, narrow, quick, and shakes nothing large. Light: a thrust with a lunge. Second: a remise, quicker, out of the lunge. Heavy: a fleche that carries him 3.5 m and goes through one small body into the next. Its guard lets six tenths through. It parries for 0.26 s, which is a little longer than most have. The smith sells one to anybody for 55 coin |
| Riposte | For 0.8 s after a parry the next thrust comes at once and hits 1.6 times as hard. Once for each parry. On a great beast it comes on top of what every parry earns |
| Hook, small body | 0.3 s to raise the arm, 28 m/s, 12 m. The first that it meets is dragged to 1.5 m before him within 0.45 s, shoves others aside on the way, loses the blow it had announced and lies for half a second |
| Hook, leader | Comes 2 m and is turned to face him. A blow whose mark is set stays where it is |
| Hook, great beast | Too heavy to come. It fetches him at 15 m/s, until he is there, dodges or is struck |
| Its price | 18 breath and 5 harm. 7 s until the next shot, 3.5 when it met nothing |

- **What it never does.** It pulls nothing through a wall or a gate, into hallowed ground or into water, and him neither. A shade that wades already is drawn out. It passes friends, townsfolk, decoys, and shades that have gone out. It lets go when he falls, is thrown off balance, leaves or falls silent.
- **Two of them may pull at one demon,** which then lies between them until one lets go.
- **No spear and no crossbow.** The smith's page says so in place of the price.

## Hunger

The belly empties in 52 minutes, faster when running. Below 20% breath returns slowly and rest does not heal. At zero, health drains to 25 and stops. Bread fills a quarter. A cooked meal heals 30 to 80, fills up to 90%, and stops hunger entirely for 4 to 16 minutes.

## A day of twelve minutes (Unity version)

One day and night last 12 minutes: dawn 0:45, day 5:15, dusk 1:15, night 4:45. The way to the abbey takes about 35 minutes on foot, so it spans about three nights, and where to be when each one falls is the question the player keeps answering.

- **Every phase must be worth looking at.** Because light changes quickly, it changes visibly: long shadows swing, windows light one by one, mist rises at dusk and burns off after dawn, frost forms in the high country, wet stone dries.
- **The town keeps hours.** People open shutters, sweep, carry water, trade, argue, eat, close up, hurry home before the bell, bar the door. A lamplighter walks the lamps in order at dusk and puts them out at dawn. The dead cart comes before dawn. Guards change at the gate. Each person has a home, a trade and a small routine, and remembers the player's calling.
- **The wild keeps hours too.** Birds, crows, deer, rats, moths and frogs each have their time, and all of them fall silent before a beast comes.
- **Beasts stay rare.** At most one in a night and about every second night. A fight that has begun does not end because the sun rises: the beast fights on, weaker, and leaves if it can.
- **Survival fits the shorter day.** A full lantern lasts one night and a little more, a camp of five pieces of wood lasts one night, a full belly lasts two days, a cooked meal holds hunger off for a whole day. Shops, haggling and traders' purses follow the new day.
- Durations stay configuration. `Rules/Config/DayCycle.cs` holds the day, and `Rules/Time/Pace.cs` derives everything else from it.

| Belongs to the day | Browser, 45 min | Unity, 12 min | Relation |
|---|---|---|---|
| Full lantern | 13:00 | 5:42 | 1.2 nights |
| Piece of wood in dry weather | 1:52 | 0:57 | five last a night |
| Full belly | 52:00 | 24:00 | two days |
| Broth, pottage, stew hold off hunger | 4, 8, 16 min | 6, 12, 24 min | half a day, one, two |
| Ring of salt | 7:00 | 2:22 | half a night |
| Tripwire | 15:00 | 6:00 | dusk and night |
| Gathered things grow back | 20:00 | 12:00 | one day |
| Weather lasts | 2:30 to 7:00 | 1:26 to 3:00 | about five changes a day |
| Ground gets wet, dries | 33 s, 167 s | 20 s, 80 s | wet stone dries in a third of a day |
| Bell at dusk | every 14 s | every 10.7 s | seven strokes in a dusk |
| Trader's purse of 160 coin | full each day | a third each day | the same income for each hour of play |
| Insult to a trader | that day | that day and the next | |
| First sign of a beast | none | 7 to 79 s after dusk begins | the beast follows 48 to 80 s later, in the first half of the night |

What belongs to a fight does not follow the day: warnings, dodges, silver on an edge, bandages, the 60 seconds of the fallen, and the powers of trophies. The Candle Crown still burns once in a night.

**Sunrise on a fight.** A beast that has shown itself fights on for up to 45 s of sun. Its blows do three quarters of their harm, it bears a third more from yours, and it leaves as soon as nobody is within 16 m.

**The hours of the town** (`Rules/Town/Residents.cs`). Forty-five people have a home, a trade and a timetable, written as shares of dawn, day, dusk and night.

| When | What |
|---|---|
| Dawn | Lamplighters finish putting out the lamps, guards change, traders open shutters and shops, sweepers and water carriers come out, stalls are laid out |
| Day | Market, carters, an argument at the fountain, mourners, Brother Osric preaches, children play until four fifths of the day, graves are dug |
| Dusk | Stalls are packed, four lamplighters walk 26 lamps in order, windows light one by one, shutters close, guards change, everybody goes home, the night watch comes out |
| Night | Two watchmen call the hours. The guild closes at half the night, the smithy at 0.55, the apothecary at 0.62 and the tavern at 0.78. The dead cart goes round from 0.62 |

A lamp that nobody reaches stays dark until the next dusk. About one house in six never opens its shutters again. People tell each piece of news once: which beast has fallen, and who has died. After that they talk by turns of the hour, the weather, the player's calling and their usual lines.

**Measured with bots** (`JourneyTests`, 12 journeys with a fire from dusk to dawn, 3 with each of the first four callings):

- The road takes 35.4 minutes without a stop and sees three nightfalls. Whoever camps through every dusk and night arrives after 49 to 56 minutes and 5 or 6 nights. The clock of the world then says 67 to 73, which is how long it took before the hours of rest went by faster.
- 30 of 71 nights brought a beast, 2 or 3 on each journey.
- A journey burns 40 to 52 pieces of wood. A pack holds 12, and 15 to 30 finds beside the road make up the rest. No oil flask is needed by a camper, one by somebody who walks through.
- The kit and a shopping trip feed every calling all the way, and nobody is weak with hunger any more. A soldier was, for the last 5 to 7 minutes, before rest halved hunger. Whoever walks through every night without a rest is still hungry at the end. The cook needs two pots of stew for the whole way.
- Whoever dallies on the first day can always reach the gate, a camp's worth of firewood at the Last-Light Shrine, or the first trees before dark. The firewood at the shrine is new and was put there for this.

**Rest.** Whoever kneels by a fire after sunset for a moment rests until they move. When the whole company rests and nothing is about, the hours go by six times as fast: a night of almost five minutes in 48 seconds. Wood, oil, weather and hunger go with the hours, and hunger by half, so a night costs what it did. The first sign of a beast ends it.

## Detail

Detail means things to notice, not only more objects: what people left behind, what weather and time do to surfaces, small motion everywhere, and close views that hold up at the nearest zoom.

## Mythical beasts

Beasts, trophies, final death and the exchange of blows exist in the Unity version only. The numbers are in `unity/Assets/LongNight/Rules`.

Encounters are few, and every one matters. The road holds five named beasts, each with a place, a history and a way to be beaten. There are no packs of small enemies.

- **One at a time.** At most one beast hunts a company in a night, and some nights pass in silence. Signs come first: tracks, silence, a sound that does not belong.
- **Terrible, but fair.** A beast can kill in two or three blows. Every blow is announced by a pose, a sound and a mark that reads from above, never less than 0.7 s ahead, and the greater the blow the longer the warning. Each beast has four to six moves and changes its manner twice as it weakens.
- **Lore is a weapon.** What the journal says is true opens real chances: a bell, salt, rowan, fire, silver.
- **Company.** Health grows with the number of hunters, damage does not. A slain beast stays dead in that world.
- **Taught before it kills.** The first beast that a new character meets is a warning. The signs come with plain words: something has found you, this is what it cannot bear, this is how you get away. A fire holds that first hunt off for a whole night. If it comes to a meeting, the beast strikes less hard, goes when it has hurt them badly or lost two fifths of its strength, and kills nobody. The next one is met as it is.
- **There is always a way out, at a price.** Every beast tires of somebody who only runs, after 24 seconds, the Voice after 13. Each also lets go of something at once: the hound of a fire, the Widow of whoever leaves her river, the Warden of whoever lays down rowan and walks away, the Voice of a ring of salt, the Saint of whoever outruns him with the lamp out. It comes back up to twice in the night with some of its wounds closed.

| Beast | Place | What is true of it |
|---|---|---|
| The Hollow Hound | The wood's edge | Follows whoever lags behind. Silver opens it, iron hardly does. Will not come to a fire |
| The Marrow Widow | The bridge | Wet, a blade only parts water. Salt or fire dries her, and then she has no flood |
| The Wychwood Warden | The ninth stone | Comes when its ground was burnt or cut. Bows to rowan once in each manner. Hates an axe |
| The Borrowed Voice | The ruined chapel | Calls with borrowed voices. A bell strips it, and it cannot step over salt |
| The Antlered Saint | The pass below the abbey | Aims by the light you carry. Judgement passes over whoever kneels in the dark. Kneels when the hour is rung |

## Trophies

Whoever took part, standing or fallen, receives a trophy of their own, made for their calling. Nobody chooses for or competes with anybody. Five beasts and six callings give thirty trophies, each with one strong and unusual effect that changes how its owner plays. They are never a plain bonus to a number. Trophies are worn for good, three at a time, until their owner dies.

## Death is final

A fallen traveller can be raised by a companion for 60 seconds. After that, or after 5 seconds when nobody is left to help, the character is dead: name, trophies, coin and pack are gone, and a grave stands where they fell. The world goes on. The player may come back at once as someone new, with any calling, and meets the living company on the road, away from any fight.

## Survival

These are the numbers of the browser version. Those of the Unity version are in the table above.

- **Fire** costs 3 wood and burns 112 s per piece. A full pack lasts from dusk to dawn in dry weather. Rain burns it 1.5 times faster and a storm 2.2 times.
- **Lantern** oil lasts 13 minutes, a little less than one night.
- Resting by a fire or inside walls heals slowly.
- **Salt, rowan, bells, silver and tripwires** each answer one thing. Nothing answers everything.

## Knowledge

The journal starts empty and gains lines from seven clue sites. Some lines are false, such as "a great fire will drive the Warden back". `LoreLine.reliable` records which, and the game never tells the player. No creature statistics are ever shown.

## Combat

Weighty and stamina-bound: wind-up, a short active window, recovery. Light attacks chain, for as long as there is breath, and a dodge or the next stroke can cut a landed one short. A guard raised within 0.22 s of a blow parries it and earns a riposte. Dodges are invulnerable from 0.05 to 0.28 s. Five weapons differ in reach, arc, speed and what they are good against.

The Professor brings healing that a blow does not undo, but only four spells and a few herbs of it.

Part of the health that a blow takes is only owed. Strike back within three seconds and some of it returns. Hesitate and it drains away. Linen and food close wounds slowly while a beast is near, and the next blow undoes the rest.

## Cooperation

Fallen companions last 60 s and take 3.5 s to raise. Each further fall in one night leaves less time and takes longer. Clues are learned by everyone within 10 m. The Hound favours whoever lags behind, and the Borrowed Voice speaks companions' names.

## First expedition

Seven stages in `quests/expedition.ts`: commission, prepare, find the wagon, find the caravan, reach the abbey, speak with the Prior, epilogue.
