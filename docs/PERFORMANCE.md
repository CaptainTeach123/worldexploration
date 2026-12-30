# Performance

## Measured

| What | Result | Where |
|---|---|---|
| Server tick, 4 moving clients at night | 0.99 ms average, 1.52 ms p95 (budget 33 ms) | `npm run test:e2e` |
| Server memory | 260 MB resident | same |
| Bandwidth per client | 189 kbit/s down | same |
| Fast-forward simulation | One 35-minute expedition in about 8 s | `npm run soak` |
| Scene load, high preset | 155 to 325 draw calls, 0.5 to 1.7 M triangles | `npm run test:visual` |
| Production build | 17 MB in total, including 4.8 MB of models and 3.5 MB of textures | `npm run build` |

## Not measured

**Frame rate on real hardware.** Development so far has used a software rasteriser, which says nothing about a GPU. The target of 60 FPS at 1080p on a mid-range desktop is untested. Press F3 in the game to see frame time, percentiles and draw calls, and record results here with the device, preset and backend.

## Levers

`quality.ts` holds the four presets. Dynamic resolution lowers render scale to a floor of 0.55 when frames run long. The likely first costs on a real GPU are, in order: the shadow pass over near trees, leaf overdraw, and the per-pixel light loop.
