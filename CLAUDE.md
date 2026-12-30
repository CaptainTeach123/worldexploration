# Project rules

The Long Night is a co-op Gothic survival horror game on a custom engine (Nocturne). Read the doc that covers your task before changing anything, then check `docs/KNOWN_ISSUES.md` and `docs/DECISIONS.md`.

## Layout

- `packages/engine`: Nocturne. Must never import from `game` or `client`.
- `packages/game`: rules, creatures, world data and `GameServer`. Must run headless: no Three.js, DOM, audio or input imports.
- `packages/shared`: config, protocol and deterministic maths.
- `apps/client`, `apps/server`, `apps/editor`: presentation, dedicated server, Nocturne Studio.
- `tests/unit/engine.test.ts` enforces these import boundaries.

## Rules

1. **The server decides.** Validate every client message with zod in `protocol.ts`, then check range, ownership and state in `GameServer.handle`.
2. **`stepBody` runs on both sides.** It may read only the body, the command and static collision. Anything else causes prediction errors.
3. **World data is deterministic.** Server, clients and geometry workers each build `WorldMap`. Never use `Math.random` in `packages/game/src/world`.
4. **One shape, two uses.** Buildings take their dimensions from shared functions such as `churchDims`, so that walls and colliders agree.
5. **Durations are configuration.** Read `DayClock` phases. Never hardcode cycle times.
6. **Write shaders in TSL.** Raw GLSL or WGSL breaks one of the two backends.
7. **Look at the picture.** Any visual change needs `npm run test:visual` and a human-style inspection of the output. Compiling is not evidence.
8. **Play the numbers.** Any change to creatures, fire, day length or territories needs `npm run soak`, both with and without `camp`.
9. **No creature spawns within 55 m of a player,** and none enters a sanctuary.
10. **Assets are original.** Record generated ones in `docs/ASSET_PIPELINE.md`. Never commit keys or signed URLs.

## Before finishing

`npm run check`, then `npm run test:e2e` if networking or the server changed, and `npm run test:visual` if anything visible changed. Update the docs you made untrue, and add anything that surprised you to `docs/LESSONS_LEARNED.md`.
