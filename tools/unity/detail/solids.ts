/**
 * Solids of the detail that is too large to step over. Rules/World/DetailSolids.cs repeats these numbers, and DressingTests.cs compares the two.
 * Everything else in ./kit lies below the knee, or hangs above the head, and can be walked through.
 */
export const DETAIL_BOXES: Record<string, [x: number, y: number, z: number, hx: number, hy: number, hz: number][]> = {
  goods: [[0, 0.4, 0, 0.85, 0.4, 0.36]], coffinwork: [[0, 0.5, 0.1, 1, 0.5, 0.55]], barrow: [[0, 0.35, 0, 0.32, 0.35, 0.9]], chattel: [[0, 0.3, 0, 0.5, 0.3, 0.4]], mortar: [[0.1, 0.25, 0.15, 1, 0.25, 0.5]], hitch: [[0, 0.4, 0, 0.88, 0.4, 0.14]],
  scaffold: [[0, 1.2, 1.25, 1.85, 1.2, 0.12]], pier: [[0, 2.1, 0.5, 0.4, 2.1, 0.5]], gateway: [[-3.6, 1.5, 0, 0.4, 1.5, 0.4], [3.6, 1.5, 0, 0.4, 1.5, 0.4]],
};
export const DETAIL_ROUND: Record<string, [r: number, half: number]> = { coldcamp: [0.6, 0.2], meal: [0.45, 0.35], stair: [1.3, 4.2], corner: [0.42, 1.9] };

/**
 * Every kind of ./kit: how many individuals are exported for each variant, how far the full, the plain and the last level are drawn,
 * and the radius that a small thing keeps free of others.
 */
export const DETAIL_KINDS: Record<string, { n: number; ends: [number, number, number]; room: number }> = {
  bracket: { n: 2, ends: [26, 60, 110], room: 0 }, sign: { n: 1, ends: [30, 70, 130], room: 0 }, hanger: { n: 1, ends: [26, 55, 90], room: 0 }, washing: { n: 3, ends: [40, 90, 150], room: 0 }, board: { n: 1, ends: [24, 55, 90], room: 0 }, downpipe: { n: 2, ends: [30, 70, 120], room: 0.35 }, ladder: { n: 2, ends: [34, 80, 140], room: 0.45 },
  goods: { n: 2, ends: [28, 65, 110], room: 0.95 }, bushel: { n: 2, ends: [24, 50, 80], room: 0.6 }, scaffold: { n: 2, ends: [45, 100, 180], room: 1.9 }, mortar: { n: 2, ends: [30, 65, 110], room: 1.0 }, coffinwork: { n: 2, ends: [30, 65, 110], room: 1.05 }, tools: { n: 2, ends: [28, 60, 90], room: 0.5 }, barrow: { n: 2, ends: [30, 65, 110], room: 0.75 }, hitch: { n: 2, ends: [30, 65, 110], room: 0.9 },
  drain: { n: 2, ends: [26, 55, 80], room: 0.4 }, oilcan: { n: 1, ends: [22, 45, 70], room: 0.5 }, clutch: { n: 3, ends: [22, 45, 75], room: 0.25 },
  shoes: { n: 2, ends: [20, 40, 60], room: 0.35 }, toy: { n: 2, ends: [20, 38, 55], room: 0.3 }, meal: { n: 2, ends: [24, 50, 80], room: 0.75 }, chattel: { n: 2, ends: [28, 60, 100], room: 0.65 }, offering: { n: 2, ends: [22, 45, 70], room: 0.35 }, bones: { n: 2, ends: [24, 48, 75], room: 0.5 }, vermin: { n: 2, ends: [20, 40, 60], room: 0.4 },
  nest: { n: 2, ends: [22, 45, 70], room: 0.3 }, web: { n: 1, ends: [18, 32, 40], room: 0 }, exvoto: { n: 2, ends: [26, 55, 85], room: 0.55 }, physician: { n: 1, ends: [24, 50, 80], room: 0.6 }, dropped: { n: 1, ends: [22, 45, 70], room: 0.4 }, circle: { n: 1, ends: [26, 55, 90], room: 1 }, rubbish: { n: 3, ends: [26, 55, 85], room: 0.75 }, coldcamp: { n: 2, ends: [28, 60, 100], room: 1.0 },
};
export const isDetail = (kind: string): boolean => kind in DETAIL_KINDS;
/** Kinds whose parameters count as one family, so that a line of washing may have any length without a mesh of its own for each. */
export const DETAIL_INDIVIDUALS: Record<string, number> = Object.fromEntries(Object.entries(DETAIL_KINDS).map(([k, d]) => [k, d.n]));
