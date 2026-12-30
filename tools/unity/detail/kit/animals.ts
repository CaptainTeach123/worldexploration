import type { MeshBuilder, V3 } from '@nocturne/engine/renderer/meshBuilder';

/**
 * The parts of a crow and of a rat. Game/Detail/Critters.cs moves them as rigid pieces, so each is of one material and has its origin where it turns:
 * a sitting crow between its feet, a wing at the shoulder with the tip towards +X, a tail at its root.
 */
const feather = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('cloth').tint(0.030 * k, 0.033 * k, 0.042 * k);
const beak = (b: MeshBuilder, x: number, y: number, z: number, down: number): void => { b.mat('cloth').tint(0.042, 0.042, 0.045).tube([[x, y, z], [x, y - down * 0.4, z + 0.035], [x, y - down, z + 0.072]], [0.015, 0.011, 0.002], 6); };
/** One feather lying in a plane, seen from both sides. */
const vane = (b: MeshBuilder, a: V3, c: V3, w: number, k: number): void => { const dx = c[0] - a[0], dz = c[2] - a[2], l = Math.hypot(dx, dz) || 1, nx = (-dz / l) * w, nz = (dx / l) * w; feather(b, k).quad([a[0] - nx, a[1], a[2] - nz], [a[0] + nx, a[1], a[2] + nz], [c[0] + nx * 0.6, c[1], c[2] + nz * 0.6], [c[0] - nx * 0.6, c[1], c[2] - nz * 0.6]); };

export const ANIMALS: Record<string, (b: MeshBuilder) => void> = {
  crow_sit: (b) => {
    const n = b.close ? 10 : 6; b.mat('cloth').tint(0.049, 0.049, 0.052); for (const s of [-1, 1]) { b.beam([s * 0.03, 0, 0.005], [s * 0.028, 0.09, -0.01], 0.008); for (const a of [-0.5, 0, 0.5]) b.beam([s * 0.03, 0.004, 0.005], [s * 0.03 + Math.sin(a) * 0.035, 0.003, 0.005 + Math.cos(a) * 0.035], 0.006); b.beam([s * 0.03, 0.004, 0.005], [s * 0.03, 0.003, -0.025], 0.006); }
    feather(b, 1.1).tube([[0, 0.085, -0.2], [0, 0.1, -0.12], [0, 0.135, -0.04], [0, 0.18, 0.035], [0, 0.225, 0.07], [0, 0.262, 0.088], [0, 0.29, 0.092]], [0.02, 0.05, 0.072, 0.068, 0.044, 0.042, 0.012], n); beak(b, 0, 0.262, 0.122, 0.012);
    for (const s of [-1, 1]) { feather(b, 0.8).tube([[s * 0.05, 0.19, 0.03], [s * 0.066, 0.15, -0.05], [s * 0.045, 0.1, -0.16], [s * 0.015, 0.075, -0.26]], [0.02, 0.036, 0.026, 0.004], n - 2, { flat: 0.5 }); b.mat('cloth').tint(0.2, 0.2, 0.22).lathe(s * 0.034, 0.108, [[0.0, 0.262], [0.006, 0.268], [0, 0.274]], 5); }
    for (const x of [-0.018, 0, 0.018]) vane(b, [x, 0.088, -0.17], [x * 1.8, 0.062, -0.31], 0.016, 0.9);
  },
  crow_fly: (b) => {
    const n = b.close ? 10 : 6; feather(b, 1.1).tube([[0, 0.02, -0.15], [0, 0.02, -0.08], [0, 0.015, 0], [0, 0.025, 0.08], [0, 0.04, 0.135], [0, 0.045, 0.165]], [0.014, 0.042, 0.06, 0.05, 0.036, 0.01], n); beak(b, 0, 0.04, 0.16, 0.008); for (let i = -3; i <= 3; i++) vane(b, [i * 0.008, 0.02, -0.12], [i * 0.028, 0.022, -0.27 + Math.abs(i) * 0.008], 0.013, 0.85 + (i % 2) * 0.1); b.mat('cloth').tint(0.049, 0.049, 0.052); for (const s of [-1, 1]) b.beam([s * 0.02, -0.03, -0.03], [s * 0.02, -0.035, -0.12], 0.008);
  },
  crow_wing: (b) => {
    feather(b, 1).tube([[0, 0, 0.02], [0.14, 0.012, 0.045], [0.28, 0.008, 0.03], [0.4, 0, -0.01]], [0.018, 0.015, 0.011, 0.004], 6);
    for (let i = 0; i < 9; i++) { const x = 0.02 + i * 0.03; vane(b, [x, 0.004, 0.02], [x + 0.01, 0, -0.13 + i * 0.002], 0.019, 0.8 + (i % 2) * 0.16); } for (let i = 0; i < 6; i++) { const a = 0.25 + i * 0.23, L = 0.2 + (i < 4 ? i * 0.016 : 0.05 - (i - 3) * 0.022); vane(b, [0.28 + i * 0.02, 0.004, 0.025 - i * 0.004], [0.28 + Math.sin(a) * L, -0.004, 0.02 - Math.cos(a) * L], 0.014, 0.86 + (i % 2) * 0.14); }
  },
  rat_body: (b) => {
    const n = b.close ? 9 : 5, fur = (k = 1): MeshBuilder => b.mat('cloth').tint(0.075 * k, 0.062 * k, 0.05 * k); fur().tube([[0, 0.03, -0.095], [0, 0.043, -0.055], [0, 0.043, 0.005], [0, 0.038, 0.055], [0, 0.032, 0.09], [0, 0.022, 0.125]], [0.012, 0.036, 0.034, 0.026, 0.02, 0.005], n); b.mat('cloth').tint(0.22, 0.14, 0.12); for (const s of [-1, 1]) { b.push().move(s * 0.016, 0.047, 0.07).rotZ(-s * 0.4).lathe(0, 0, [[0.004, 0], [0.013, 0.009], [0.009, 0.02], [0, 0.022]], 6).pop(); for (const z of [-0.055, 0.05]) b.beam([s * 0.024, 0.003, z + 0.012], [s * 0.02, 0.03, z], 0.008); }
  },
  rat_tail: (b) => { b.mat('cloth').tint(0.2, 0.13, 0.115).tube([[0, 0, 0], [0.008, -0.012, -0.05], [-0.004, -0.018, -0.1], [0.006, -0.02, -0.16]], [0.007, 0.006, 0.004, 0.0015], 5); },
};
