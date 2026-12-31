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
- **The room in the cut.** Inside, everything above the ceiling goes. Walls towards the camera end at 1.0 m together with all that stands within 1.05 m of them (`LN_LEAN`, as deep as the baker's oven), the others stand. Other furniture is never cut. The sign goes whole. Other houses between the camera and the room sink, and none is cut open: that left keyholes and loose wedges of wall when the view was turned by hand. Lids of slate lie at 0.98 m, at 0.82 m for a cut from the street, and just below the ceiling.
- **Light.** By day the eye of the camera is closed by six stops more than at night. Rooms are made brighter by 85 hundredths of that, so they look much alike at every hour. No light hangs within 0.75 m of a head (`rules.ts` refuses it), and one stands in each doorway, so that an open door throws light on the mat. Lanterns and the scales of the pawnbroker sway on their hooks (`swings` in the table). `ShareOfDay` in `ShopWorld.cs` is the number to turn first if they are too dark or too bright at noon.
- **Looking at a shelf** shows name and price of the nearest goods. While the trader is in the room, at any distance, the same key opens the trade from there with that row marked, and at the counter it is marked too. He then comes to the counter and stays for 30 seconds after the last word or purchase. A merchant reads the price that he agreed today, or "about" before he has asked. A weapon that the player has is marked as such and not offered.
- **Four customers** go from shop to shop, look, argue about the price, pay and leave with a parcel. Three of them end the day on stools in the tavern.

## For later

- **Single pieces of gear and charms** (`docs/night/design-loot.md`): `Shops.OddPieces(shop, day)` returns them, and the places with `n: -1` in the pawnbroker's rack wait for them. `StockOf`, `Sells` and `ShopWorld.Furnish` have to ask it.
- **Selling materials:** `Prices.Sell` decides what a shop takes and for how much, and `PurseOf` what it can spend.
- **An inventory page** is not part of this. It could share the rows of `ShopPage`.

## Joined with streets and life

- `ShopId` has four new members, `TownState.Shops` eight places, and there are fourteen new names of acts: `Protocol.Version` rose for it.
- The crowd never stops on the pavement before a shop, goes in at no door of one, and does not cut through the smithy (`TownGrid`, `isForStrangers`). `CrowdSpots.IsShopFront` holds the fronts, and a test compares them with the rooms.
- The four customers keep the days of everybody else: they stand still for the noon bell and the dead, and stay at home in a storm. The last of them is behind her door well before first light.
- The four new traders are on the map, and all marks of shops lead to the door step (`Goal.cs`, `ChartSigns.cs`).
- The lights of the rooms name `DrawLayers.All`, or people in them would be dark.
- The lid of the streets covers the near shops like all other houses, so their rooms are seen only from inside.
- The solids of shops reach 0.72 m on to the pavement, where a bench stands under each window by day and by night.
