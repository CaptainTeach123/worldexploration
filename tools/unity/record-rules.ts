/**
 * Records what the browser version does, so that the C# rules can be compared with it.
 *   npx tsx tools/unity/record-rules.ts
 * Writes unity/Tests/Rules/Fixtures. The same sources give the same bytes.
 */
import { mkdirSync, rmSync } from 'node:fs';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { WorldMap } from '@tln/game/world/worldMap';
import { recordMaths, recordMessages, recordPrices, recordTables } from './record/tables';
import { recordMovement } from './record/movement';
import { recordRuns } from './record/runs';
import { recordWorld } from './record/world';
import { output } from './record/write';

rmSync(output.folder, { recursive: true, force: true });
mkdirSync(`${output.folder}/Runs`, { recursive: true });
await initPhysics();
const map = new WorldMap();
recordMaths(); recordTables(map); recordPrices(); recordMessages();
recordWorld(map);
recordMovement(map);
await recordRuns(map);
