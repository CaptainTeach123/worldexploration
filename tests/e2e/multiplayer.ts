/**
 * Real processes over real sockets: a dedicated server, headless protocol clients, and (with
 * --browser) two rendered game clients that must see one another.
 */
import { spawn, type ChildProcess } from 'node:child_process';
import { mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { resolve } from 'node:path';
import WebSocket from 'ws';
import { PROTOCOL_VERSION, type ServerMsg } from '@tln/shared/protocol';

const PORT = 8790 + Math.floor(Math.random() * 100), URL_ = `ws://127.0.0.1:${PORT}`, root = resolve(import.meta.dirname, '../..'), db = resolve(root, `data/e2e-${PORT}.sqlite`), browser = process.argv.includes('--browser');
const sleep = (ms: number): Promise<void> => new Promise((r) => setTimeout(r, ms));
let failed = 0;
const check = (name: string, ok: boolean, info = ''): void => { console.log(`${ok ? 'ok  ' : 'FAIL'} ${name}${info ? `  (${info})` : ''}`); if (!ok) failed++; };
const start = async (): Promise<ChildProcess> => {
  const p = spawn(process.execPath, ['--import', 'tsx', 'apps/server/src/main.ts'], { cwd: root, env: { ...process.env, PORT: String(PORT), TLN_DB: db, TLN_DEV: '1' }, stdio: ['ignore', 'pipe', 'inherit'] });
  await new Promise<void>((ok) => p.stdout!.on('data', (d: Buffer) => { if (d.toString().includes('server on')) ok(); }));
  return p;
};
// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Any = any; // Playwright is preinstalled globally, without types.
type Snap = Extract<ServerMsg, { t: 'snap' }>;
class Client {
  ws!: WebSocket; id = 0; token = ''; snap: Snap | null = null; bytes = 0; msgs = 0; seq = 0; refused = '';
  constructor(readonly name: string) {}
  async join(token = this.token): Promise<this> {
    this.ws = new WebSocket(URL_); this.seq = 0; this.snap = null;
    this.ws.on('message', (d) => { this.bytes += (d as Buffer).length; this.msgs++; const m = JSON.parse(d.toString()) as ServerMsg; if (m.t === 'welcome') { this.id = m.id; this.token = m.token; } else if (m.t === 'snap') this.snap = m; else if (m.t === 'refused') this.refused = m.why; });
    await new Promise((r) => this.ws.on('open', r)); this.send({ t: 'join', v: PROTOCOL_VERSION, name: this.name, token: token || undefined });
    for (let i = 0; i < 60 && !this.snap && !this.refused; i++) await sleep(50);
    return this;
  }
  send(m: unknown): void { this.ws.send(JSON.stringify(m)); }
  dev(cmd: string, a?: number, b?: number): void { this.send({ t: 'dev', cmd, a, b }); }
  walk(mx: number, mz: number, sec: number): Promise<void> { return new Promise((ok) => { let n = 0; const h = setInterval(() => { this.send({ t: 'input', cmds: [{ seq: ++this.seq, mx, mz, yaw: Math.atan2(mx, mz), btn: 0 }] }); if (++n >= sec * 30) { clearInterval(h); ok(); } }, 1000 / 30); }); }
  see(id: number): Snap['ents'][number] | undefined { return this.snap?.ents.find((e) => e.id === id); }
}

mkdirSync(resolve(root, 'data'), { recursive: true });
let server = await start();
try {
  const c = await Promise.all(['Ada', 'Bram', 'Cole', 'Dova'].map((n) => new Client(n).join()));
  check('four clients join', c.every((q) => q.snap !== null));
  check('a fifth is turned away', (await new Client('Edda').join()).refused.includes('four'));
  await sleep(200);
  check('everyone sees everyone', c.every((q) => c.every((o) => o === q || q.see(o.id))));
  const x0 = c[1].see(c[0].id)!.x; await c[0].walk(1, 0, 1.5); await sleep(200);
  check('movement replicates', Math.abs(c[1].see(c[0].id)!.x - x0) > 3, `${(c[1].see(c[0].id)!.x - x0).toFixed(1)} m`);
  c[2].send({ t: 'lantern' }); await sleep(300); check('state replicates', c[3].see(c[2].id)!.l === 1);

  // Load: the whole company at night in the forest, all moving.
  c[0].dev('time', 0.8); c.forEach((q, i) => q.dev('road', 1500 + i * 3)); await sleep(1200);
  const b0 = c.map((q) => q.bytes), t0 = Date.now(); await Promise.all(c.map((q, i) => q.walk(Math.sin(i), Math.cos(i), 4)));
  const kbps = c.map((q, i) => ((q.bytes - b0[i]) * 8) / (Date.now() - t0)), h = (await (await fetch(`http://127.0.0.1:${PORT}/health`)).json()) as { tick: { avg: number; p95: number; max: number }; rssMB: number };
  check('server tick stays inside its 33 ms budget', h.tick.p95 < 16, `avg ${h.tick.avg.toFixed(2)} ms, p95 ${h.tick.p95.toFixed(2)} ms, ${h.rssMB} MB`);
  check('bandwidth per client is modest', Math.max(...kbps) < 400, `${Math.max(...kbps).toFixed(0)} kbit/s down`);

  // Reconnection keeps the character. A restart restores it from SQLite.
  c[1].dev('give salt', 3); await sleep(300); const id = c[1].id, x = c[1].snap!.self.x; c[1].ws.close(); await sleep(800); await c[1].join();
  check('reconnecting resumes the same character', c[1].id === id && Math.abs(c[1].snap!.self.x - x) < 1);
  const day = c[0].snap!.world.t; server.kill('SIGTERM'); await new Promise((r) => server.on('exit', r)); server = await start(); await c[1].join();
  check('characters survive a server restart', c[1].snap!.self.inv.salt === 3 && Math.abs(c[1].snap!.self.x - x) < 1.5); check('the clock survives a server restart', Math.abs(c[1].snap!.world.t - day) < 0.01);
  c.forEach((q) => q.ws.close()); await sleep(200);

  if (browser) {
    const { chromium } = createRequire('/opt/node22/lib/node_modules/')('playwright') as { chromium: { launch(o: object): Promise<Any> } }, { createServer } = await import('vite');
    const vite = await createServer({ configFile: resolve(root, 'apps/client/vite.config.ts'), server: { port: 5290, hmr: false }, logLevel: 'error' }); await vite.listen();
    const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
    const pages = await Promise.all(['Rook', 'Sable'].map(async (n) => { const ctx = await b.newContext({ viewport: { width: 640, height: 360 } }), p = await ctx.newPage(); p.on('pageerror', (e: Error) => check(`no page errors in ${n}`, false, e.message)); await p.goto(`${vite.resolvedUrls!.local[0]}?webgl&q=low&fixedres&auto=${n}&server=${encodeURIComponent(URL_)}`); return p; }));
    await Promise.all(pages.map((p) => p.waitForFunction('window.__game && window.__game.s.snap && window.__game.frame > 8', null, { timeout: 120000 })));
    await pages[0].evaluate("__session.net.send({t:'dev',cmd:'time',a:0.3});__session.net.send({t:'dev',cmd:'tp',a:0,b:-20});__game.yaw=0"); await pages[1].evaluate("__session.net.send({t:'dev',cmd:'tp',a:0.8,b:-15});__game.yaw=Math.PI");
    await sleep(6000); const saw = await Promise.all(pages.map((p) => p.evaluate("[...__game.views.values()].filter(v=>v.kind==='player').length"))); check('two rendered clients show one another', saw.every((n) => n === 1), saw.join());
    mkdirSync(resolve(root, 'tests/visual/output'), { recursive: true }); for (const [i, p] of pages.entries()) writeFileSync(resolve(root, `tests/visual/output/net_${i}.png`), await p.screenshot({ timeout: 60000 }));
    await b.close(); await vite.close();
  }
} finally { server.kill('SIGTERM'); await sleep(300); for (const s of ['', '-wal', '-shm']) rmSync(db + s, { force: true }); }
console.log(failed ? `${failed} failed` : 'all passed'); process.exit(failed ? 1 : 0);
