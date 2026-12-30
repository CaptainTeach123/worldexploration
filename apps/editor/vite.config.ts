import { writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { defineConfig, type Plugin } from 'vite';
import { repoAssets } from '../client/vite.config';

const root = import.meta.dirname, file = resolve(root, '../../assets/scenes/world.json');
/** Lets the studio write its scene file while it runs on the development server. */
const saveScene = (): Plugin => ({ name: 'save-scene', configureServer(s) { s.middlewares.use('/__scene', (q, r) => { if (q.method !== 'POST') { r.statusCode = 405; r.end(); return; } let b = ''; q.on('data', (d) => { b += d; }); q.on('end', () => { try { const j = JSON.parse(b); if (j.version !== 1 || !Array.isArray(j.placements)) throw new Error('unexpected format'); writeFileSync(file, `${JSON.stringify(j, null, 1)}\n`); r.end('saved'); } catch (e) { r.statusCode = 400; r.end(String(e)); } }); }); } });
export default defineConfig({ root, base: './', plugins: [repoAssets(), saveScene()], server: { port: 5174 }, build: { target: 'es2023', outDir: resolve(root, '../../dist/studio'), emptyOutDir: true, assetsDir: 'js', chunkSizeWarningLimit: 6000 }, worker: { format: 'es' } });
