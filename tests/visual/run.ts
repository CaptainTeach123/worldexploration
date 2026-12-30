/**
 * Fixed-camera screenshots with regression comparison.
 *   npm run test:visual                     compare every shot with its baseline
 *   npm run test:visual -- --update         accept the current output as the baseline
 *   npm run test:visual -- road_night ...   only these shots
 */
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { resolve } from 'node:path';
import pixelmatch from 'pixelmatch';
import { PNG } from 'pngjs';
import sharp from 'sharp';
import { createServer } from 'vite';

const { chromium } = createRequire('/opt/node22/lib/node_modules/')('playwright') as { chromium: { launch(o: object): Promise<Any> } };
// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Any = any; // Playwright is preinstalled globally, without types.
const here = import.meta.dirname, args = process.argv.slice(2), update = args.includes('--update'), names = args.filter((a) => !a.startsWith('--'));
const arg = (k: string, d: string): string => args.find((a) => a.startsWith(`--${k}=`))?.split('=')[1] ?? d;
const W = Number(arg('w', '960')), H = Number(arg('h', '540')), quality = arg('q', 'high'), LIMIT = 0.06;
for (const d of ['output', 'baseline']) mkdirSync(resolve(here, d), { recursive: true });

const vite = await createServer({ configFile: resolve(here, '../../apps/client/vite.config.ts'), server: { port: Number(arg('port', '5199')), strictPort: false, hmr: false }, logLevel: 'error' });
await vite.listen();
const url = `${vite.resolvedUrls!.local[0]}?shots&webgl&q=${quality}${args.includes('--iso') ? '&iso' : ''}`, errors: string[] = [];
const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const probe = await browser.newPage({ viewport: { width: 64, height: 64 } });
await probe.goto(url); await probe.waitForFunction('window.__ready', null, { timeout: 180000 });
const all = (await probe.evaluate('window.__shots')) as string[]; await probe.close();
const queue = names.length ? names : all; let failed = 0;
const work = async (): Promise<void> => {
  const page = await browser.newPage({ viewport: { width: W, height: H } });
  page.on('pageerror', (e: Error) => errors.push(e.message)); page.on('console', (m: Any) => { if (m.type() === 'error' || (m.type() === 'warning' && /THREE|TSL|shader/i.test(m.text()) && !/GPU stall/.test(m.text()))) errors.push(m.text().slice(0, 700)); });
  await page.goto(url); await page.waitForFunction('window.__ready', null, { timeout: 180000 });
  for (let n = queue.shift(); n; n = queue.shift()) {
    const t = Date.now(); await page.evaluate(`window.__compose(${JSON.stringify(n)})`);
    const png = await page.screenshot({ timeout: 120000 }), out = resolve(here, 'output', `${n}.png`), base = resolve(here, 'baseline', `${n}.webp`);
    writeFileSync(out, png);
    let note = 'no baseline';
    if (update) { await sharp(png).webp({ quality: 88 }).toFile(base); note = 'baseline saved'; } else if (existsSync(base) && W === 960 && H === 540) {
      const a = PNG.sync.read(png), b = PNG.sync.read(await sharp(readFileSync(base)).png().toBuffer()), diff = pixelmatch(a.data, b.data, undefined, a.width, a.height, { threshold: 0.2 }) / (a.width * a.height);
      note = `${(diff * 100).toFixed(2)}% changed`; if (diff > LIMIT) { failed++; note += '  FAIL'; }
    }
    const i = (await page.evaluate('window.__info()')) as { calls?: number; drawCalls?: number; triangles?: number; backend: string };
    console.log(`${n.padEnd(18)} ${note.padEnd(16)} ${i.backend} draws ${i.drawCalls} tris ${i.triangles} ${((Date.now() - t) / 1000).toFixed(1)}s`);
  }
  await page.close();
};
// Counted before any of them takes a shot from the queue.
const workers = Math.min(2, queue.length); await Promise.all(Array.from({ length: workers }, work));
if (errors.length) { console.error(`${errors.length} console errors:\n${[...new Set(errors)].slice(0, 6).join('\n---\n')}`); failed++; }
await browser.close(); await vite.close(); process.exit(failed ? 1 : 0);
