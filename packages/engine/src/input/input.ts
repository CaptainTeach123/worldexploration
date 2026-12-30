/** Raw keyboard, mouse and touch state mapped to named actions. */
export class Input {
  private readonly down = new Set<string>();
  private readonly pressed = new Set<string>();
  lookX = 0; lookY = 0; wheel = 0;
  /** Analogue stick from touch controls. */
  stickX = 0; stickY = 0;
  enabled = true;
  /** Aim with a visible pointer instead of a captured one. */
  free = false;
  /** Pointer position, -1 to 1 across the window. */
  px = 0; py = 0;
  constructor(private readonly el: HTMLElement, private readonly binds: Record<string, string[]>) {
    addEventListener('keydown', (e) => { if (e.target instanceof HTMLInputElement) return; if (!e.repeat) this.press(e.code); if (['Tab', 'ArrowUp', 'ArrowDown'].includes(e.code) || (e.code === 'Space' && this.enabled)) e.preventDefault(); });
    addEventListener('keyup', (e) => this.release(e.code));
    addEventListener('blur', () => this.down.clear());
    el.addEventListener('mousedown', (e) => { if (this.locked || this.free) this.press(`Mouse${e.button}`); });
    addEventListener('mouseup', (e) => this.release(`Mouse${e.button}`));
    el.addEventListener('contextmenu', (e) => e.preventDefault());
    addEventListener('mousemove', (e) => { this.px = (e.clientX / innerWidth) * 2 - 1; this.py = 1 - (e.clientY / innerHeight) * 2; if (this.locked) { this.lookX += e.movementX; this.lookY += e.movementY; } });
    el.addEventListener('wheel', (e) => { this.wheel += Math.sign(e.deltaY); }, { passive: true });
  }
  get locked(): boolean { return document.pointerLockElement === this.el; }
  lock(): void { if (this.free) return; void this.el.requestPointerLock?.()?.catch?.(() => {}); }
  press(code: string): void { this.down.add(code); this.pressed.add(code); }
  release(code: string): void { this.down.delete(code); }
  held(action: string): boolean { return this.enabled && (this.binds[action]?.some((c) => this.down.has(c)) ?? false); }
  /** Held now, or tapped since the last frame. Catches taps shorter than a frame. */
  active(action: string): boolean { return this.enabled && (this.binds[action]?.some((c) => this.down.has(c) || this.pressed.has(c)) ?? false); }
  hit(action: string): boolean { return this.binds[action]?.some((c) => this.pressed.has(c)) ?? false; }
  endFrame(): void { this.pressed.clear(); this.lookX = this.lookY = this.wheel = 0; }
}
