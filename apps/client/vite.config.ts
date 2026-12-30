import { cpSync, existsSync, readFileSync } from 'node:fs';
import { extname, resolve } from 'node:path';
import { defineConfig, type Plugin } from 'vite';

const root = import.meta.dirname, assets = resolve(root, '../../assets');
const MIME: Record<string, string> = { '.webp': 'image/webp', '.glb': 'model/gltf-binary', '.mp3': 'audio/mpeg', '.json': 'application/json' };
/** Serves /assets from the repository root in development and copies it on build. */
export function repoAssets(): Plugin {
  let out = 'dist';
  return {
    name: 'repo-assets', configResolved(c) { out = resolve(c.root, c.build.outDir); },
    configureServer(s) { s.middlewares.use('/assets', (q, r, next) => { const f = resolve(assets, `.${decodeURIComponent((q.url ?? '').split('?')[0])}`); if (!f.startsWith(assets) || !existsSync(f) || !MIME[extname(f)]) { next(); return; } r.setHeader('content-type', MIME[extname(f)]); r.end(readFileSync(f)); }); },
    closeBundle() { for (const d of ['textures', 'models', 'audio', 'scenes']) if (existsSync(resolve(assets, d))) cpSync(resolve(assets, d), resolve(out, 'assets', d), { recursive: true }); },
  };
}
export default defineConfig({
  root, base: './', plugins: [repoAssets()], server: { port: 5173, host: true },
  build: { target: 'es2023', outDir: resolve(root, '../../dist/client'), emptyOutDir: true, assetsDir: 'js', chunkSizeWarningLimit: 4000, rollupOptions: { output: { manualChunks: (id) => (id.includes('node_modules/three') ? 'three' : id.includes('rapier') ? 'rapier' : undefined) } } },
  worker: { format: 'es' },
});
