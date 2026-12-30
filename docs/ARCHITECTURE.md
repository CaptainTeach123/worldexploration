# Architecture

```
apps/client ──┐                      ┌── apps/server (ws, SQLite, /health)
apps/editor ──┼─> packages/game <────┘
              │      GameServer, WorldMap, creatures, rules   (headless, deterministic)
              └─> packages/engine <── packages/game uses only: ecs, physics, ai, networking, world
                     packages/shared: config, protocol, maths
```

**GameServer** (`game/src/sim/gameServer.ts`) is the whole game. It talks to a `Transport` and a `Persistence` interface, so the same class runs on the dedicated server and inside the page for solo play. Solo messages still pass through JSON and prediction, so there is no separate single-player path to maintain.

**Tick order**, at 30 Hz: clock, weather, collision streaming, player commands, prey view, creatures, townsfolk (10 Hz), things, broadcast (15 Hz).

**World.** `WorldMap` is evaluated lazily and needs no data files. Terrain is an analytic height function shaped by the road, river, city and crag. Settlements are hand-planned lists of placements, and `scatter()` fills forest chunks from a hash. `assets/scenes/world.json`, written by the studio, adds and removes placements on top.

**Streaming.** `ChunkStreamer` serves any number of focus points, with a load budget and hysteresis. The server streams colliders around players. The client streams terrain (three levels of detail), building geometry and flora. Geometry is built in Web Workers.

**Creatures** see the game only through the `BeastWorld` interface. Each has a hierarchical state machine, with utility scoring for softer choices, plus perception, memory and local A*. Beyond 190 m from every player they run a cheap positional simulation.

**ECS** (`engine/src/ecs`) is a small sparse-set store used for server entities. Client views are keyed by replicated entity id.

**Saves.** SQLite through Node's built-in driver on the server, and IndexedDB for solo play. Both store versioned documents every 30 s and on exit.
