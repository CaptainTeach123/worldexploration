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

Each character has one calling, chosen on the title screen and kept for good. Solo and each server remember one character per calling. The numbers are in `classes/classes.ts`.

| Calling | Only it can | Arms |
|---|---|---|
| Soldier | Deal 25% more damage, take 15% less, guard and parry better, tire less in a fight | Sword and crossbow |
| Merchant | Sell for 60% of worth instead of 40%, haggle, see extra goods, carry half as much again | Knife |
| Farmer | See and gather herbs, roots, berries and mushrooms, gather one more of everything, hunger more slowly | Axe |
| Cook | Turn ingredients into meals at a lit fire | Knife |

- **Haggling** is push-your-luck, once a day with each trader: 85%, 65%, then 42%. Each win is worth 5% both ways. A failure raises prices by 15% until tomorrow.
- **Trade goods** (pepper, wine, pilgrim badges) sell for 1.9 times their worth in the town they do not come from.
- **Traders** spend at most 160 coin a day. A unit test checks that nothing can be bought and resold at a profit in one town.
- **Forage** is sent only to farmers. Other clients never learn that it exists.

## Hunger

The belly empties in 52 minutes, faster when running. Below 20% breath returns slowly and rest does not heal. At zero, health drains to 25 and stops. Bread fills a quarter. A cooked meal heals 30 to 80, fills up to 90%, and stops hunger entirely for 4 to 16 minutes.

## A day of twelve minutes (Unity version)

One day and night last 12 minutes: dawn 0:45, day 5:15, dusk 1:15, night 4:45. The way to the abbey takes about 35 minutes on foot, so it spans about three nights, and where to be when each one falls is the question the player keeps answering.

- **Every phase must be worth looking at.** Because light changes quickly, it changes visibly: long shadows swing, windows light one by one, mist rises at dusk and burns off after dawn, frost forms in the high country, wet stone dries.
- **The town keeps hours.** People open shutters, sweep, carry water, trade, argue, eat, close up, hurry home before the bell, bar the door. A lamplighter walks the lamps in order at dusk and puts them out at dawn. The dead cart comes before dawn. Guards change at the gate. Each person has a home, a trade and a small routine, and remembers the player's calling.
- **The wild keeps hours too.** Birds, crows, deer, rats, moths and frogs each have their time, and all of them fall silent before a beast comes.
- **Beasts stay rare.** At most one in a night and about every second night. A fight that has begun does not end because the sun rises: the beast fights on, weaker, and leaves if it can.
- **Survival fits the shorter day.** A full lantern lasts one night and a little more, a camp of five pieces of wood lasts one night, a full belly lasts two days, a cooked meal holds hunger off for a whole day. Shops, haggling and traders' purses follow the new day.
- Durations stay configuration.

## Detail

Detail means things to notice, not only more objects: what people left behind, what weather and time do to surfaces, small motion everywhere, and close views that hold up at the nearest zoom.

## Mythical beasts (being built)

Encounters are few, and every one matters. The road holds five named beasts, each with a place, a history and a way to be beaten. There are no packs of small enemies.

- **One at a time.** At most one beast hunts a company in a night, and some nights pass in silence. Signs come first: tracks, silence, a sound that does not belong.
- **Terrible, but fair.** A beast can kill in two or three blows. Every blow is announced by a pose, a sound and a mark that reads from above, never less than 0.7 s ahead, and the greater the blow the longer the warning. Each beast has four to six moves and changes its manner twice as it weakens.
- **Lore is a weapon.** What the journal says is true opens real chances: a bell, salt, rowan, fire, silver.
- **Company.** Health grows with the number of hunters, damage does not. A slain beast stays dead in that world.

| Beast | Place |
|---|---|
| The Hollow Hound | The wood's edge |
| The Marrow Widow | The bridge |
| The Wychwood Warden | The ninth stone |
| The Borrowed Voice | The ruined chapel |
| The Antlered Saint | The pass below the abbey |

## Trophies

Whoever took part, standing or fallen, receives a trophy of their own, made for their calling. Nobody chooses for or competes with anybody. Five beasts and four callings give twenty trophies, each with one strong and unusual effect that changes how its owner plays. They are never a plain bonus to a number. Trophies are worn for good, three at a time, until their owner dies.

## Death is final

A fallen traveller can be raised by a companion for 60 seconds. After that, or at once when nobody is left to help, the character is dead: name, trophies, coin and pack are gone, and a grave stands where they fell. The world goes on. The player may come back at once as someone new, with any calling, and meets the living company on the road, away from any fight.

## Survival

- **Fire** costs 3 wood and burns 112 s per piece. A full pack lasts from dusk to dawn in dry weather. Rain burns it 1.5 times faster and a storm 2.2 times.
- **Lantern** oil lasts 13 minutes, a little less than one night.
- Resting by a fire or inside walls heals slowly.
- **Salt, rowan, bells, silver and tripwires** each answer one thing. Nothing answers everything.

## Knowledge

The journal starts empty and gains lines from seven clue sites. Some lines are false, such as "a great fire will drive the Warden back". `LoreLine.reliable` records which, and the game never tells the player. No creature statistics are ever shown.

## Combat

Weighty and stamina-bound: wind-up, a short active window, recovery. Light attacks chain once. A guard raised within 0.22 s of a blow parries it. Dodges are invulnerable from 0.05 to 0.28 s. Four weapons differ in reach, arc, speed and what they are good against.

## Cooperation

Fallen companions last 60 s and take 3.5 s to raise. Clues are learned by everyone within 10 m. The Hound favours whoever lags behind, and the Borrowed Voice speaks companions' names.

## First expedition

Seven stages in `quests/expedition.ts`: commission, prepare, find the wagon, find the caravan, reach the abbey, speak with the Prior, epilogue.
