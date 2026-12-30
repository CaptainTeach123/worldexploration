/**
 * Records random sessions of the browser version, to look for differences that the fixtures do not show.
 *   npx tsx tools/unity/fuzz-rules.ts <folder> [how many] [first seed]
 *   LONGNIGHT_FUZZ=<folder> dotnet test unity/Tests/Rules --filter RepeatsTheBrowserVersion
 * The same seeds give the same bytes. Keep the folder outside the repository: a session is about 1 MB.
 */
import { mkdirSync } from 'node:fs';
import { WorldMap } from '@tln/game/world/worldMap';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { recordFuzz } from './record/fuzz';
import { output } from './record/write';

const [folder, count = '20', first = '1'] = process.argv.slice(2);
if (!folder) throw new Error('Name a folder for the recordings.');
output.folder = folder;
mkdirSync(`${folder}/Runs`, { recursive: true });
await initPhysics();
const map = new WorldMap();
for (let i = 0; i < Number(count); i++) await recordFuzz(map, Number(first) + i);
