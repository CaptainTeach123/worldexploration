# Performance

## Measured

| What | Result | Where |
|---|---|---|
| Server tick, 4 moving clients at night | 0.99 ms average, 1.52 ms p95 (budget 33 ms) | `npm run test:e2e` |
| Server memory | 260 MB resident | same |
| Bandwidth per client | 189 kbit/s down | same |
| Fast-forward simulation | One 35-minute expedition in about 8 s | `npm run soak` |
| Scene load, high preset | See below | `npm run test:visual` |
| Production build | about 24 MB in total. Spoken lines load only when heard | `npm run build` |

**City views** on high draw 360 to 515 calls and 2.9 to 3.3 M triangles, shadow passes included. Forest views draw about 190 to 260 calls and 1.4 to 2.6 M. The same forest on low draws 170 to 200 calls and 0.45 M.

## Not measured

**Frame rate on real hardware.** Development so far has used a software rasteriser, which says nothing about a GPU. The target of 60 FPS at 1080p on a mid-range desktop is untested. Press F3 in the game to see frame time, percentiles and draw calls, and record results here with the device, preset and backend.

**The volumetric mist, parallax and second shadow cascade** were added without any GPU timing. If High is slow, test them first, in that order: `volumeSteps`, `parallax`, `cascades`.

**Phones.** Low holds textures at 768 px, draws loose props within 70 m, and redraws shadows every third frame (`textureMax`, `propRadius`, `shadowEvery` in `quality.ts`). In solo play the movement replay is skipped whenever the server agrees with the prediction. Low draws about 0.8 M triangles in the main square, down from about 1.8 M in the city. 31 walking townsfolk cost 0.08 to 0.25 ms of CPU, down from 0.65 ms (measured in Node). No phone has been measured.

**Pop-in.** All textures load before play. Ground detail changes at 200 m and 400 m, and a chunk keeps its detail for another 70 m, so that walking to and fro swaps nothing. Resolution changes reallocate every target, so they are rare.

## Levers

`quality.ts` holds the four presets. Dynamic resolution lowers render scale to a floor of 0.55 when frames run long. The likely first costs on a real GPU are, in order: the shadow pass over near trees, leaf overdraw, and the per-pixel light loop.
