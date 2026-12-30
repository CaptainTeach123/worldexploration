import './style.css';
import type { GameEvent, ItemId, RecipeId, SelfState, WeaponId } from '@tln/shared/protocol';
import { clamp } from '@tln/shared/math';
import { CLASSES } from '@tln/game/classes/classes';
import { WEAPONS } from '@tln/game/combat/weapons';
import { LORE } from '@tln/game/quests/lore';
import { ITEMS, RECIPES } from '@tln/game/survival/items';
import { lot } from '@tln/game/survival/trade';
import type { Snapshot } from '../session';

type Child = Node | string;
export function el<K extends keyof HTMLElementTagNameMap>(tag: K, cls = '', ...kids: Child[]): HTMLElementTagNameMap[K] { const e = document.createElement(tag); if (cls) e.className = cls; e.append(...kids); return e; }
const bar = (cls: string): { root: HTMLElement; set(v: number): void } => { const i = el('i'), root = el('div', `bar ${cls}`, i); return { root, set: (v) => { i.style.transform = `scaleX(${clamp(v)})`; } }; };
/** The first ten have number keys. The rest are used from the pack, or by touch. */
export const BELT: ItemId[] = ['bandage', 'bread', 'oil', 'rowan', 'salt', 'silver', 'tripwire', 'bell', 'stew', 'broth', 'pottage', 'yarrow', 'berries', 'mushroom', 'turnip', 'pork'];
type Shop = Extract<GameEvent, { e: 'shop' }>;

export class Hud {
  readonly root = el('div', 'hidden');
  private readonly hp = bar('hp'); private readonly st = bar('st'); private readonly oil = bar('oil'); private readonly food = bar('food'); private readonly pot = bar('pot');
  private readonly arm = el('div', 'arm'); private readonly belt = el('div', 'belt'); private readonly dial = el('div', 'dial'); private readonly prompt = el('div', 'prompt hidden'); private readonly say = el('div', 'say'); private readonly toasts = el('div', 'toasts'); private readonly quest = el('div', 'quest'); private readonly party = el('div', 'party'); private readonly down = el('div', 'down hidden');
  readonly panel = el('div', 'panel hidden'); readonly dbg = el('div', 'dbg hidden');
  private readonly slots = new Map<ItemId, HTMLButtonElement>();
  private sayT = 0; private questT = 0; private stage = -1; private beltKey = ''; private partyKey = ''; private marker: SVGElement | null = null; private label: Text | null = null;
  onUse: (i: ItemId) => void = () => {}; onBuy: (i: ItemId | WeaponId) => void = () => {}; onEquip: (w: WeaponId) => void = () => {}; onClose: () => void = () => {};
  onSell: (i: ItemId) => void = () => {}; onHaggle: () => void = () => {}; onCook: (r: RecipeId) => void = () => {}; onGive: (to: number, i: ItemId) => void = () => {};
  /** The trader whose goods are on screen, or 0. */
  private trader = 0; private relist: () => void = () => {}; private packKey = '';

  constructor(ui: HTMLElement, readonly touch: boolean) {
    this.root.id = 'hud';
    BELT.forEach((id, i) => { const b = el('button'); b.onclick = () => this.onUse(id); b.title = ITEMS[id].blurb; this.slots.set(id, b); this.belt.append(b); b.dataset.key = i < 10 ? String((i + 1) % 10) : ''; });
    this.root.append(el('div', 'vitals', this.arm, this.hp.root, this.st.root, this.food.root, this.oil.root), this.belt, this.dial, this.prompt, this.say, this.toasts, this.quest, this.party, this.down, this.pot.root, this.dbg, this.panel);
    ui.append(this.root); this.say.style.opacity = '0'; this.quest.style.opacity = '0';
  }
  /** The dial is the most important instrument in the game: how much light is left. */
  private buildDial(dusk: number, night: number): void {
    const W = 172, H = 44, p = (t: number): [number, number] => { const a = Math.PI * (1 - t); return [W / 2 + Math.cos(a) * 78, 40 - Math.sin(a) * 33]; };
    const arc = (a: number, b: number): string => Array.from({ length: 17 }, (_, i) => { const [x, y] = p(a + ((b - a) * i) / 16); return `${i ? 'L' : 'M'}${x.toFixed(1)} ${y.toFixed(1)}`; }).join('');
    this.dial.innerHTML = `<svg viewBox="0 0 ${W} ${H}" fill="none" stroke-width="2" aria-hidden="true"><path d="${arc(0, dusk)}" stroke="#cbbf9f"/><path d="${arc(dusk, night)}" stroke="#d07b3c"/><path d="${arc(night, 1)}" stroke="#46566b"/><circle r="4.5" fill="#f2e3bd"/></svg>`;
    this.marker = this.dial.querySelector('circle'); this.label = document.createTextNode(''); this.dial.append(this.label); this.point = p;
  }
  private point: (t: number) => [number, number] = () => [0, 0];

  update(s: Snapshot, self: SelfState, st: number, duskAt: number, nightAt: number, cycle: number, now: number): void {
    this.root.classList.remove('hidden');
    this.hp.set(self.hp / 100); this.st.set(st / 100); this.oil.set(self.oil / 100); this.food.set(self.food / 100); this.food.root.classList.toggle('sated', self.sated > 0); this.food.root.classList.toggle('weak', self.hungry); this.pot.root.classList.toggle('hidden', self.cooking === undefined); this.pot.set(self.cooking ?? 0);
    if (this.open) { const pk = JSON.stringify([self.inv, s.party.length]); if (pk !== this.packKey) { this.packKey = pk; this.relist(); } }
    this.oil.root.style.opacity = self.lantern ? '1' : '0.45';
    const bolts = self.weapon === 'crossbow' ? ` · ${self.inv.bolt ?? 0} quarrels` : '', arm = `${WEAPONS[self.weapon].name}${bolts} · ${self.inv.coin ?? 0} coin · ${self.inv.wood ?? 0} wood`; if (this.arm.textContent !== arm) this.arm.textContent = arm;
    const key = BELT.map((b) => self.inv[b] ?? 0).join(); if (key !== this.beltKey) { this.beltKey = key; for (const [id, b] of this.slots) { const n = self.inv[id] ?? 0; b.replaceChildren(...(this.touch || !b.dataset.key ? [] : [el('b', '', b.dataset.key)]), `${ITEMS[id].name}${n > 1 ? ` ×${n}` : ''}`); b.className = n ? '' : 'none'; b.classList.toggle('hidden', this.touch && !n); } }
    if (!this.marker) this.buildDial(duskAt, nightAt);
    const t = s.world.t, [x, y] = this.point(t); this.marker!.setAttribute('cx', String(x)); this.marker!.setAttribute('cy', String(y));
    const left = (to: number): string => { const m = ((to - t) * cycle) / 60; return m >= 1.5 ? `${Math.round(m)} minutes` : 'moments'; };
    this.label!.textContent = t < duskAt ? `${left(duskAt)} of daylight` : t < nightAt ? `Dark in ${left(nightAt)}` : `Dawn in ${left(1)}`;
    if (s.quest.stage !== this.stage) { this.stage = s.quest.stage; this.quest.replaceChildren(el('h2', '', s.quest.title), el('p', '', s.quest.text)); this.quest.style.opacity = '1'; this.questT = now + 8000; }
    if (now > this.questT) this.quest.style.opacity = '0'; if (now > this.sayT) this.say.style.opacity = '0';
    const mates = s.party.filter((p) => p.id !== self.id), pk = JSON.stringify(mates.map((m) => [m.name, m.hp, m.down, Math.round(Math.hypot(m.x - self.x, m.z - self.z) / 5)]));
    if (pk !== this.partyKey) { this.partyKey = pk; this.party.replaceChildren(...mates.map((m) => { const b = bar('hp'); b.set(m.hp); return el('div', '', `${m.name}, ${CLASSES[m.cls].name.toLowerCase()}${m.down ? ', fallen' : ''} · ${Math.round(Math.hypot(m.x - self.x, m.z - self.z))} paces`, b.root); })); }
    this.down.classList.toggle('hidden', self.hp > 0); if (self.hp <= 0) this.down.textContent = mates.some((m) => !m.down) ? 'Hold on. They are coming.' : 'The night has you.';
  }
  setPrompt(t: string | null): void { this.prompt.classList.toggle('hidden', !t); if (t && this.prompt.dataset.t !== t) { this.prompt.dataset.t = t; this.prompt.replaceChildren(...(this.touch ? [] : [el('kbd', '', 'E')]), t); } }
  speak(name: string, text: string, now: number): void { this.say.replaceChildren(el('em', '', name), text); this.say.style.opacity = '1'; this.sayT = now + 2600 + text.length * 52; }
  toast(t: string): void { const d = el('div', '', t); this.toasts.append(d); setTimeout(() => d.remove(), 6000); while (this.toasts.children.length > 5) this.toasts.firstChild!.remove(); }
  get speaking(): boolean { return this.say.style.opacity === '1'; }
  get open(): boolean { return !this.panel.classList.contains('hidden'); }
  close(): void { this.trader = 0; this.relist = () => {}; this.panel.classList.add('hidden'); this.onClose(); }
  private show(title: string, ...kids: Child[]): void { const x = el('button', 'go', 'Return'); x.onclick = () => this.close(); this.panel.replaceChildren(el('h2', '', title), ...kids, x); this.panel.classList.remove('hidden'); this.panel.scrollTop = 0; }
  journal(lore: Record<string, number[]>, now: () => SelfState, quest: { title: string; text: string }, near: () => { id: number; name: string }[]): void {
    const self = now(), calling = CLASSES[self.cls];
    const beasts = Object.values(LORE).map((e) => { const known = lore[e.id] ?? [], ul = el('ul'); for (const i of known) ul.append(el('li', '', e.lines[i].text, el('small', '', e.lines[i].source))); return el('section', '', el('h3', '', known.length ? e.title : 'Something unrecorded'), el('div', 'ep', known.length ? e.epithet : 'The page is ruled, and empty.'), ul); });
    const arms = el('ul', 'shop'); for (const w of self.weapons) { const b = el('button', '', el('span', '', WEAPONS[w].name, w === self.weapon ? ' (in hand)' : ''), el('small', '', WEAPONS[w].blurb)); b.onclick = () => { this.onEquip(w); this.close(); }; arms.append(b); }
    const pack = el('ul', 'pack'), fill = (): void => {
      const inv = now().inv, mates = near();
      pack.replaceChildren(...(Object.keys(inv) as ItemId[]).filter((k) => inv[k]).map((k) => {
        const row = el('div', 'acts'), act = (t: string, f: () => void): void => { const b = el('button', '', t); b.onclick = f; row.append(b); };
        if (ITEMS[k].eat) act('Eat', () => this.onUse(k)); else if (BELT.includes(k)) act('Use', () => this.onUse(k));
        for (const m of mates) act(`Give to ${m.name}`, () => this.onGive(m.id, k));
        return el('li', '', `${ITEMS[k].name} ×${inv[k]}`, el('small', '', ITEMS[k].blurb), row);
      }));
    };
    this.show('Journal', el('p', 'ep', 'Accounts are written down as they were told. Not all who told them were right.'), el('section', '', el('h3', '', quest.title), el('p', '', quest.text)), el('div', 'cols', el('section', '', el('h3', '', `The ${calling.name}`), el('div', 'ep', calling.epithet), ...calling.story.map((t) => el('p', '', t))), el('section', '', el('h3', '', 'Pack'), pack), el('section', '', el('h3', '', 'Arms'), arms), ...beasts));
    fill(); this.relist = fill;
  }
  /** What can be cooked with what is carried. */
  cookery(now: () => SelfState): void {
    const list = el('div', 'shop'), fill = (): void => {
      const inv = now().inv;
      list.replaceChildren(...(Object.keys(RECIPES) as RecipeId[]).map((id) => {
        const { needs, makes } = RECIPES[id], e = ITEMS[id].eat!, parts = Object.entries(needs) as [ItemId, number][], b = el('button', '', el('span', '', `${ITEMS[id].name} ×${makes}`, ' ', el('small', '', ITEMS[id].blurb), el('small', 'need', ...parts.map(([i, n]) => el('i', (inv[i] ?? 0) >= n ? '' : 'short', `${ITEMS[i].name} ${inv[i] ?? 0}/${n}`)))), el('small', '', `Holds off hunger ${Math.round((e.sated ?? 0) / 60)} min`));
        b.disabled = parts.some(([i, n]) => (inv[i] ?? 0) < n); b.onclick = () => { this.onCook(id); this.close(); }; return b;
      }));
    };
    this.show('The pot', el('p', 'ep', 'Stay by the fire until it is done.'), list); fill(); this.relist = fill;
  }
  /** Opens a trader's goods, or refreshes them in place after a purchase, a sale or an argument. */
  shop(name: string, s: Shop, coin: () => number): boolean {
    if (s.again && this.trader !== s.npc) return false;
    const y = this.panel.scrollTop, row = (item: ItemId | WeaponId, price: number, f: () => void, rare = false, have = 0): HTMLElement => {
      const d = item in ITEMS ? ITEMS[item as ItemId] : WEAPONS[item as WeaponId], n = lot(item), b = el('button', rare ? 'rare' : '', el('span', '', d.name, have ? ` ×${have}` : n > 1 && !have ? ` ×${n}` : '', ' ', el('small', '', d.blurb)), `${price} coin`); b.onclick = f; return b;
    };
    const buy = el('section', 'shop', el('h3', '', 'Buy'), ...s.stock.map((q) => row(q.item, q.price, () => this.onBuy(q.item), q.rare)));
    const sell = el('section', 'shop', el('h3', '', 'Sell'), el('div', 'ep', s.sells.length ? `They have ${s.purse} coin to spend today.` : 'You carry nothing they want.'), ...s.sells.map((q) => row(q.item, q.price, () => this.onSell(q.item), false, this.stock(q.item))));
    const kids: Child[] = [el('p', 'ep', `You have ${coin()} coin.`)];
    if (s.haggle) {
      const { won, done, sour } = s.haggle, b = el('button', 'go haggle', won ? 'Push further' : 'Haggle'); b.disabled = done; b.onclick = () => this.onHaggle();
      kids.push(el('div', 'terms', b, el('p', 'ep', sour ? 'They have taken offence. Prices are up until tomorrow.' : done ? `${won * 5} in the hundred better, both ways. They will not move again today.` : won ? `${won * 5} in the hundred better, both ways. Push again and you may lose it all.` : 'Better terms, if they like you. Worse, if they do not.')));
    }
    this.show(name, ...kids, el('div', 'cols', buy, sell)); this.trader = s.npc; this.relist = () => {}; if (s.again) this.panel.scrollTop = y;
    return true;
  }
  /** Set by the game, so that the sell list can show how many are carried. */
  stock: (i: ItemId) => number = () => 0;
}

/** On-screen stick, look area and buttons for phones and tablets. */
export function touchControls(ui: HTMLElement, o: { stick(x: number, y: number): void; look(x: number, y: number): void; press(code: string): void; release(code: string): void }): HTMLElement {
  const pad = el('div', 'pad'), look = el('div', 'look'), nub = el('div', 'nub hidden', el('i')), tb = el('div', 'tb'), root = el('div', 'touch', look, pad, nub, tb); let pid = -1, x0 = 0, y0 = 0, lid = -1, lx = 0, ly = 0;
  pad.onpointerdown = (e) => { pid = e.pointerId; pad.setPointerCapture(pid); x0 = e.clientX; y0 = e.clientY; nub.classList.remove('hidden'); nub.style.left = `${x0}px`; nub.style.top = `${y0}px`; };
  pad.onpointermove = (e) => { if (e.pointerId !== pid) return; let x = (e.clientX - x0) / 46, y = (e.clientY - y0) / 46; const l = Math.hypot(x, y); if (l > 1) { x /= l; y /= l; } (nub.firstChild as HTMLElement).style.transform = `translate(${x * 34}px,${y * 34}px)`; o.stick(x, y); };
  pad.onpointerup = pad.onpointercancel = (e) => { if (e.pointerId === pid) { pid = -1; o.stick(0, 0); nub.classList.add('hidden'); } };
  look.onpointerdown = (e) => { lid = e.pointerId; look.setPointerCapture(lid); lx = e.clientX; ly = e.clientY; }; look.onpointermove = (e) => { if (e.pointerId !== lid) return; o.look((e.clientX - lx) * 2.1, (e.clientY - ly) * 2.1); lx = e.clientX; ly = e.clientY; }; look.onpointerup = look.onpointercancel = () => { lid = -1; };
  for (const [t, c] of [['Heavy', 'KeyR'], ['Strike', 'Mouse0'], ['Guard', 'Mouse2'], ['Run', 'ShiftLeft'], ['Dodge', 'Space'], ['Use', 'KeyE'], ['Lamp', 'KeyF'], ['Camp', 'KeyB'], ['Book', 'Tab'], ['Arms', 'KeyQ'], ['Cook', 'KeyG']] as const) { const b = el('button', t === 'Cook' ? 'cookOnly' : '', t); b.onpointerdown = (e) => { e.preventDefault(); if (c === 'ShiftLeft') { const on = b.classList.toggle('held'); b.style.background = on ? '#e0904a66' : ''; if (on) o.press(c); else o.release(c); } else o.press(c); }; b.onpointerup = b.onpointercancel = () => { if (c !== 'ShiftLeft') o.release(c); }; tb.append(b); }
  ui.append(root); return root;
}
