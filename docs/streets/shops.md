# Shops

Seven traders in Gravehaven have a sign, a door and a room with a counter. What lies on the shelves is what they sell, read from the tables of the rules, and it is paid with the coin that is in the game already.

**Not seen in Unity.** Every picture so far comes from Blender (`tools/unity/shops/look.py`), which draws the exported files, cuts them by the same rule as the shader, and lights them with the numbers of the game (lux, nits and exposure from `World/day.json`, candela from `ShopWorld.cs`). It leaves out fog, puddles, the grade and the falloff of HDRP at the end of a light, so rooms may be a little darker in the game. The C# compiles against Unity's assemblies, the changed shader passes compile with FXC, and the rules are tested. The cut in motion, the light of the rooms, doors that swing, the interface and the cost in milliseconds have not been seen or measured.

| Shop | House (rules) | Sells to everybody | Shown to merchants | Purse a day | Open |
|---|---|---|---|---|---|
| Baker, Marthe | 16 | bread, turnip, berries, mushroom | pork, spice | 40 | first light to early dusk |
| Apothecary, Mother Tansy | 21 | as before | as before | 160 | as before |
| The Drowned Lantern, Bram | 20 | as before | as before | 160 | as before |
| Harrow Smithy | the forge | as before | as before | 160 | as before |
| Pawnbroker, Silas Quill | 35 | knife, quarrels, bell | silver, wine | 160 | morning to early night |
| General goods, Oswald Reeve | 13 | wood, bandage, tripwire, quarrels, oil, bread | rowan, wine | 80 | dawn to late dusk |
| Chandler, Hedwig Tallow | 51 | oil, wood, salt, bell | silver | 60 | dawn to early night |

Prices are the worth of each item, as everywhere. No round of buying and selling inside the city makes a profit (`TradeTests`).

## Where things are

| Part | File |
|---|---|
| **The one table**: rooms, doors, furniture, places for goods and people, lights | `tools/unity/shops/shops.ts` |
| Fronts, signs, awnings, posts, door leaves, window flaps | `tools/unity/shops/front.ts` |
| The seven rooms, walls and lids | `tools/unity/shops/rooms.ts` |
| Goods as they lie on a shelf | `tools/unity/shops/wares.ts` |
| What goes away before the fronts and what is hung there | `tools/unity/shops/plan.ts`, called once in `prototypes.ts` |
| Pictures from the camera of the game | `tools/unity/shops/look.py` |
| Rooms in the rules, ways through them | `Rules/Town/ShopRooms.cs`, and `ShopRooms.Table.cs`, which is made |
| Doors that keep people out at night | `Rules/Physics/ShopDoors.cs` |
| Who lives there, and their hours | `Rules/Town/Residents.Shops.cs` |
| What traders and customers do from minute to minute | `Rules/Town/TownFolk.Traders.cs` |
| Movements | `Game/Characters/Motion/Human/Burdens.Crafts.cs`, names in `Rules/Town/Shopwork.cs` |
| Goods, doors, flaps and light in Unity | `Game/Detail/ShopWorld.cs` |
| The cut round a room | `NightShopCut` in `NightSurface.hlsl`, `Game/World/Cutaway.cs` |

After an edit of the table: `meshes.ts shops`, `shops/rules.ts`, `ClipAudit/fit.py`, `dressing/rules.ts`, `world.ts`, `detail/litter.py`, `detail/life.ts`, `doors.py`, `town-parts.py`. When something before a front goes or comes, `meshes.ts dressing` and `meshes.ts detail` first, because loose things share their meshes.

## How it works

- **A house stays a house.** Kind, id, seed and size are as before, so numbers of doors, homes and shutters do not move. `Fitted.Add` and `solids.ts` ask the table of shops before they ask for the solids of a mesh.
- **The door at night** is a solid that only meets those who are outside. Whether it stops somebody follows from where he is and from `TownState.Shops`, and never from other people. So prediction and server cannot disagree, whoever is inside gets out at any hour, and nobody gets in. The direction asked for a door that opens for everybody while somebody is within 1.2 m of it. That would have let anybody in who walked up to it.
- **An open door has leaves.** They stand square to the front, 0.6 m into the room, and are solid there only while the shop is open (`ShopRoom.LeafOf`, `ShopDoors`). Everybody in the town walks round them. A leaf that swings to where somebody stands does not move him: he walks out of it.
- **The smith** has no room to himself and goes about his forge by his timetable. While somebody waits at the bench he comes there and stays (`ComeToTheBench`).
- **Nobody works or sits beside the place.** If a traveller stands at the oven, the trader does something else. If he has a stool, the regulars take another or drink standing.
- **Under a roof it is dry.** `Cutaway.KeepDry` tells the shader of the two nearest buildings that can be entered, and `NightSheltered` takes rain, rings, rime and snow from what stands in them, in the churches too. People stay wet for the first steps behind the door.
- **Nobody trades through a wall.** Trader and buyer have to be both inside or both outside. *The ledger* is exempt.
- **The grid of the town does not know the rooms**, so nobody else is led through one. Traders and customers walk round the corners of the furniture (`ShopRoom.TryFind`).
- **The room in the cut.** Inside, everything above the ceiling goes. Walls towards the camera end at 1.0 m together with what leans on them, the others stand. Furniture is never cut. Houses round about open where they would hide the floor. Lids of slate lie at 0.98 m, at 0.82 m for a cut from the street, and just below the ceiling.
- **Light.** By day the eye of the camera is closed by six stops more than at night. Rooms are made brighter by 85 hundredths of that, so they look much alike at every hour. No light hangs within 0.75 m of a head (`rules.ts` refuses it), and one stands in each doorway, so that an open door throws light on the mat. Lanterns and the scales of the pawnbroker sway on their hooks (`swings` in the table). `ShareOfDay` in `ShopWorld.cs` is the number to turn first if they are too dark or too bright at noon.
- **Looking at a shelf** shows name and price of the nearest goods. While the trader is in the room, at any distance, the same key opens the trade from there with that row marked, and at the counter it is marked too. He then comes to the counter and stays for 30 seconds after the last word or purchase. A merchant reads the price that he agreed today, or "about" before he has asked. A weapon that the player has is marked as such and not offered.
- **Four customers** go from shop to shop, look, argue about the price, pay and leave with a parcel. Three of them end the day on stools in the tavern.

## For later

- **Single pieces of gear and charms** (`docs/night/design-loot.md`): `Shops.OddPieces(shop, day)` returns them, and the places with `n: -1` in the pawnbroker's rack wait for them. `StockOf`, `Sells` and `ShopWorld.Furnish` have to ask it.
- **Selling materials:** `Prices.Sell` decides what a shop takes and for how much, and `PurseOf` what it can spend.
- **An inventory page** is not part of this. It could share the rows of `ShopPage`.

## For whoever merges

1. Raise `Protocol.Version`: `ShopId` has four new members, `TownState.Shops` eight places instead of four, and there are fourteen new names of acts.
2. Drop no commit. Exports lie in `Exports (shops)` and in the one before it called *Unfinished*, which also holds edits by hand (tools, notes, `ClipAudit/People/Perform/Program.cs`). Merge all of it, take either side where exported files conflict, and run the exports once, after streets and before life. `Rules/Town/ShopRooms.Table.cs` is one of them, and nothing compiles without it.
3. `NightShopCut` sets `cut` and `plan` back inside the house. If the cut of the streets has other names for them, those two lines change. A lid of the streets must not lie over a house whose room is lifted, which is while `_LN_RoomLow.y` is 1.
4. `Residents.cs` has two calls: `Traders();` in the place of the three keepers, and `Newcomers();` after `Children();`, so that new people come after the 45.
5. Rooms, signs, lanterns and goods need new prefabs, and build steps run again only when their number rises. This branch has prefabs 6, library 5 and scene 6. Take the highest number of all branches and add one, if another branch was built in between, or the scene step stops with *"… is missing"*.
6. The lid of the streets (0.88 m) covers the two near shops like all other houses, so their rooms are seen only from inside. The pictures of their fronts here are drawn without that lid.
7. The solids of shops reach 0.72 m on to the pavement, where a bench stands under each window by day and by night.

**The map** (`w-map`). In `Goals`, below the innkeeper, and with the door step instead of the place of the keeper:

```csharp
House("baker", "Marthe’s bakery", "pretzel", ShopId.Baker);
House("merchant", "Reeve, general goods", "sack", ShopId.Merchant);
House("pawnbroker", "Quill, pledges", "scales", ShopId.Pawnbroker);
House("chandler", "Tallow, chandler", "candle", ShopId.Chandler);
// In House(...): these four are not in People.In(map), and nobody stands before his door any more.
GroundPoint at = shop is ShopId s && ShopRoom.In(map).FirstOrDefault(r => r.Shop == s) is ShopRoom r ? r.Doorstep : new GroundPoint(p.X, p.Z);
```

And in `ChartSigns`, 48 by 48, a width for a line and `!` for a filled shape:

```csharp
["pretzel"] = "3.4 M14 41 C17 33 23 27 31 17 C36 10 44 14 43 23 C42 33 33 40 24 40 C15 40 6 33 5 23 C4 14 12 10 17 17 C25 27 31 33 34 41",
["sack"] = "!M10 42 C4 34 8 22 19 18 H29 C40 22 44 34 38 42 Z;!M18 16 L13 6 L20 9 L24 5 L28 9 L35 6 L30 16 Z",
["scales"] = "2.2 M24 6 V42 M14 43 H34 M8 13 L40 11;1.4 M8 13 L3 28 M8 13 L14 28 M40 11 L34 26 M40 11 L45 26;!M2 28 H15 C14 34 3 34 2 28 Z;!M33 26 H46 C45 32 34 32 33 26 Z",
["candle"] = "!M18 22 H30 V40 H18 Z;!M10 40 H38 V44 H10 Z;!M24 4 C27 9 29 12 28 15 C27 19 21 19 20 15 C19 12 22 9 24 4 Z",
```
