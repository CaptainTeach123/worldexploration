import { WorldMap } from '@tln/game/world/worldMap';
const w = new WorldMap(), t = w.terrain;
console.log('road', t.road.length.toFixed(0), 'm; at travel speed', (t.road.length / 3.4 / 60).toFixed(1), 'min; bridge', t.bridge);
let max = 0; for (let s = 4; s < t.road.length; s += 4) max = Math.max(max, Math.abs(t.roadY(s) - t.roadY(s - 4)) / 4);
console.log('max road grade', max.toFixed(3), 'riverY', t.riverY.toFixed(1), 'fixed', w.settlements.length, 'lights', w.lights.length);
const c = performance.now(); let n = 0; for (let i = -5; i <= 5; i++) for (let j = -25; j <= -15; j++) n += w.scatter(i, j).length; console.log('scatter 121 chunks', n, (performance.now() - c).toFixed(0), 'ms');
