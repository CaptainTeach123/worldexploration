# Networking

Protocol in `packages/shared/src/protocol.ts`. JSON over WebSocket, version 1.

- **Client to server:** one command per 30 Hz step with a sequence number, plus reliable requests (interact, use, buy, camp and so on). All are parsed with zod.
- **Server to client:** snapshots at 15 Hz with the full private state of the player, entities within 160 m (clues and gatherables within 45 m), world state and quest state. Events are sent alongside, filtered by distance.
- **Prediction:** `Predictor` replays unacknowledged commands on every snapshot. Corrections under 3 m are smoothed away.
- **Remote entities** are drawn 140 ms in the past from `PoseBuffer`, with at most 100 ms of extrapolation.
- **Speed hacks:** commands draw on a budget that refills at one per tick, so sending more does not move you further. A socket that sends over 150 messages a second is closed.
- **Hidden information:** dormant creatures and an unrevealed Borrowed Voice are never sent, so a modified client cannot see them.
- **Reconnection:** the token identifies the character. A place is held for 120 s, and the client retries by itself.

Measured in `tests/e2e`: 4 clients moving at night, 189 kbit/s down per client, tick 0.99 ms on average and 1.52 ms at p95.

Next: delta-compressed binary snapshots, and TLS termination for public hosting (browsers require `wss://` from an `https://` page).
