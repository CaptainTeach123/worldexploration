# Life in the streets

What moves in the city, who decides it, and how to change it. Built outside Unity: nothing here has been seen in the game yet.

## Who decides what

| | Played by | Sent |
|---|---|---|
| The 45 with names | `Rules/Town/TownFolk*.cs` on the server | As before: place, act, prop |
| The crowd without names, the funeral, the penitents, the physician, three beggars | `Rules/Town/Crowd/` on each client | Nothing |
| Pigeons, dogs, cats, hens | `Rules/Wild/WildLife.Town.cs` on each client | Nothing |
| Bells of the day | `Rules/Town/TownDay.cs`, asked by `Game/Session/Scene/Streets.cs` | Nothing. Curfew is still rung by the server |

All clients see the same people on the same errands, because the plan of a day follows from the seed of the world and the number of the day, and where somebody should be follows from the clock. Small things differ: whoever is held up by one player is behind for the other, and catches up. In seven trials of two players 4 m apart for 100 seconds, 0 to 1% of the people in the picture were missing for the other one, 1 to 14% stood more than 1 m elsewhere, and at most 1% more than 3 m. The worst was 4.2 m. Both ends must run the same version, which `Protocol.Version` sees to.

## The day (seconds of the usual twelve minutes)

| | |
|---|---|
| 2 | Prime bell. People sweep, scrub, throw out slops and look up and down the street |
| 76 to 125 | Mass. About ten kneel in the cathedral, and singing is heard at its doors |
| 84 | The crier before the steps: what the day brings, the sky, and the dead of the company by name |
| 120 to 290 | Day 1, 4, 7 ...: **funeral** from East street to the burial ground. A boy with a bell, a priest, four under the coffin, five mourners. It is set down at the grave and lies there until night |
| 140 to 430 | Day 2, 5, 8 ...: **penitents**, eight in pointed hoods, in at the gate and down Main. They kneel at the arch and at the steps |
| all day | Day 3, 6, 9 ...: **market**. A quarter more people, most of them in the square |
| 200 | Noon bell. For 6.5 seconds everybody stands still, looks up or crosses themselves. Then bread |
| 335 to 435 | Fewer and fewer. At 435 the street is empty but for the watch, the dead cart, rats and cats |

## People with names

- `Residents.Days.cs` gives citizens and lamplighters three days that take turns, everybody who needs one a day for the rain and one for a storm, and 17 **meetings** (`Stop.With`). Whoever comes first waits up to 24 seconds. Then both begin their halves of the act in the same tick. 13 to 16 are kept each day.
- `TownFolk.Street.cs` holds meeting, standing still, letting a procession pass, and the news. The server works out the same funeral as the clients (`CrowdPlanner.Solemn`), so those with names stop, cross themselves and step out of its way.
- Several stops at one place are done one after another without a step between them. That is how a stall keeper counts coins, calls out and yawns.
- To add a meeting: one line `Meet(first, second, second of the day, x, z, act, until)`.

## The crowd

- `CrowdSpots` finds on the map where one can lean, sit, pray, buy, talk and work. A pier or a tower that is built there later is simply avoided. **Fronts of shops are in the table `Shops`**: nobody stops there.
- `CrowdPlanner` gives out errands along the clock, **by picture and not by quarter**: `CrowdViews` lists about 50 places in the streets with what the camera sees from there, and the next errand goes to the emptiest picture. `Wanted` is how many should be in one picture at which second, `InRain` is the part of them that also comes in the rain, and `Gather` is how many people there are. These are the numbers to turn first.
- `StreetCrowd` moves at most 64 of them, and 8 more for a procession, within 36 m. `CrowdStage` gives a body only to those within 25.5 m of the player, which is just outside the picture at the widest zoom. They come and go through doors or beyond 28 m. They step aside for players, for people with names and for a procession, go round what blocks them, and run for the nearest door when a hunt comes before the wall.
- Those who carry something together (`IsTogether`) go as one body.
- `StreetCrowd.Walking.cs`: `Skirt` goes round whoever stands, `Dodge` steps out of the line of whoever comes fast. `StreetCrowd.Care.cs`: whoever is far behind the plan is put right out of sight. Whoever gets no further for 14 seconds (3 in the evening) goes on through walls and the crowd, but round players. After 435 s nobody is kept who is out of the picture.
- When a hunt comes during a funeral, the four let the coffin down where they are and run. It lies there until the next day, and none appears at the grave.
- Looks 80 to 133 in `Cast.cs`. Some women wear a shawl, a kerchief or a straw hat over the cloth of their body. The planner keeps two of one look out of the same corner if it can. Each comes in five washings and heights, chosen by the number of the person.

## Movements

40 new acts in `Motion/Human/StreetWorks.cs`. What two do together is written as two halves of the same length, and those run at the same rate for everybody (`KeepsTime`). `Humanoid.Bearing.cs` lies over everything else: hunched in rain, bent with a limp, grieving, and small signs such as a nod to somebody who passes. The coffin is a thing of its own (`StreetCrowd.TryCoffin`, `CrowdStage`). New gear comes from `tools/unity/life/gear.py`, new animals from `tools/unity/life/animals.ts`.

## Sounds

Work makes a noise at the moment of the movement (`Play/Stage/StreetSounds.cs`), with recordings that exist. Eight cues named `street_*` stand in `tools/unity/cues.txt` with a description and without a file. The game asks for them only when there is one.

## Measured outside Unity (.NET 8, one core)

| | |
|---|---|
| Making the ground and the spots, once, on another thread | about 0.25 s |
| Plan of a day, on another thread, in the night before | 0.5 s, and 1 s for the first |
| Moving 48 of the crowd | 0.03 to 0.1 ms a frame |
| Bones of 26 of the crowd | 0.5 ms a frame, 20 microseconds each. The game shares this among cores. Mono takes about three times as long |
| A tick of the server in the square | 0.05 to 0.09 ms |
| Bodies in the picture, with those who have a name | At most 26 at zoom 18 and 32 at zoom 28 |
| Triangles in the picture | At most 170,000, reckoned with half of them beyond 15 m from the camera (21 m for those with names) and a quarter beyond 24 m (32 m). Unity makes these simpler meshes at the import: `CharacterRules` |
| Triangles in the shadow of the sun | At most 220,000 for each cascade that holds all of them. Townsfolk whose shadow cannot fall into the picture throw none: `CharacterView.Lighten` |
| People in the picture | In 288 cases (12 places, 4 hours, 3 days, 2 seeds) 17 had fewer than 5 on average, none fewer than 2, and none ever had nobody. What houses hide is not taken off |

`tools/unity/detail/budget.py` adds the two lines of triangles above to every place in the city, for both cascades, and 128 draws for 32 bodies. Nobody has counted those draws.

If that is too much: lower `Wanted` in `CrowdPlanner`, or the distances `InCrowd` in `CharacterView`.

## Known gaps

- Nobody can walk into a coffin and be stopped by it. It has no solid, like the crowd itself.
- Women do not sit: their skirts are not made for it. Hoods are not put up in the rain, because nearly all bodies wear a hat or a hood already.
- Crates and barrels stay in the arms of those who talk.
- What the plan has and this has not: work in stages with a result that stays (coffin, washing, wall), a chalked cross on the doors of the physician, beggars who are given something, steam and breath, a curtain that is drawn.
- `ClipAudit/People` knows the new acts and props, but has not been run.
