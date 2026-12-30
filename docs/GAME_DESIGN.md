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

## Survival

- **Fire** costs 3 wood and burns 112 s per piece. A full pack lasts from dusk to dawn in dry weather. Rain burns it 1.5 times faster and a storm 2.2 times.
- **Lantern** oil lasts 13 minutes, a little less than one night.
- Resting by a fire or inside walls heals slowly. Your last fire is where you wake if you fall. Otherwise you wake in Gravehaven with half your coin.
- **Salt, rowan, bells, silver and tripwires** each answer one thing. Nothing answers everything.

## Knowledge

The journal starts empty and gains lines from seven clue sites. Some lines are false, such as "a great fire will drive the Warden back". `LoreLine.reliable` records which, and the game never tells the player. No creature statistics are ever shown.

## Combat

Weighty and stamina-bound: wind-up, a short active window, recovery. Light attacks chain once. A guard raised within 0.22 s of a blow parries it. Dodges are invulnerable from 0.05 to 0.28 s. Four weapons differ in reach, arc, speed and what they are good against.

## Cooperation

Fallen companions last 60 s and take 3.5 s to raise. Clues are learned by everyone within 10 m. The Hound favours whoever lags behind, and the Borrowed Voice speaks companions' names.

## First expedition

Seven stages in `quests/expedition.ts`: commission, prepare, find the wagon, find the caravan, reach the abbey, speak with the Prior, epilogue.
