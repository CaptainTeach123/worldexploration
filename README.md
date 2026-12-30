# The Long Night

A cooperative Gothic survival horror RPG for one to four players, built on **Nocturne Engine**, a custom browser engine that uses Three.js for rendering.

*Where will you be when the sun sets?* Gravehaven and Saint Veyr's Abbey are 7.1 km apart by road. Daylight lasts 25 minutes, and the walk takes 35.

## Run it

Needs Node 22.13 or newer.

```bash
npm install
npm run dev        # the game at http://localhost:5173 ("Walk alone" needs no server)
npm run server     # dedicated server on ws://localhost:8787, for "Join a company"
npm run studio     # Nocturne Studio, the world editor, at http://localhost:5174
```

| Input | Action |
|---|---|
| WASD, mouse | Move, look. Shift sprints, C crouches, V jumps, Space dodges |
| Left / right button, R | Strike / guard / heavy blow. Guard just before a hit to parry |
| E, F, B | Speak, read, gather or feed a fire / lantern / build a camp (3 wood) |
| 1 to 8, Q, Tab | Use an item / change weapon / journal |
| F3 | Performance overlay |

Phones and tablets get on-screen controls. Add `?q=low`, `medium`, `high` or `ultra` to set detail, `?webgl` to force WebGL2, and `?cycle=5,1,4` for a short day in minutes.

Server settings: `PORT`, `TLN_DB`, `TLN_CYCLE=25,5,15` and `TLN_DEV=1`, which enables cheats and must stay off on public servers.

## Check it

```bash
npm run check          # types, unit and simulation tests, production build
npm run test:e2e       # real server, four socket clients, restart. Add -- --browser for two rendered clients
npm run test:visual    # fixed-camera screenshots compared with baselines
npm run soak -- 5 camp # plays whole expeditions in fast-forward, for balance
```

Start with [CLAUDE.md](CLAUDE.md) for project rules and [docs/ROADMAP.md](docs/ROADMAP.md) for what is done and what is not.
