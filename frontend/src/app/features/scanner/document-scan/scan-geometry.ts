export interface Point { x: number; y: number; }

/** Corners in the order top-left, top-right, bottom-right, bottom-left. */
export type Quad = [Point, Point, Point, Point];

export const FULL_PAGE: Quad = [{ x: 0, y: 0 }, { x: 1, y: 0 }, { x: 1, y: 1 }, { x: 0, y: 1 }];

export function distance(a: Point, b: Point): number {
  return Math.hypot(a.x - b.x, a.y - b.y);
}

export function quadArea(q: Quad): number {
  let sum = 0;
  for (let i = 0; i < 4; i++) {
    const a = q[i], b = q[(i + 1) % 4];
    sum += a.x * b.y - b.x * a.y;
  }
  return sum / 2;
}

/** True when the corners go clockwise around a shape without dents or crossings. */
export function isConvex(q: Quad): boolean {
  for (let i = 0; i < 4; i++) {
    const a = q[i], b = q[(i + 1) % 4], c = q[(i + 2) % 4];
    if ((b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x) <= 0) return false;
  }
  return true;
}

/** Where the line a-b crosses the line c-d, or null when they are parallel. */
export function intersect(a: Point, b: Point, c: Point, d: Point): Point | null {
  const r = { x: b.x - a.x, y: b.y - a.y };
  const s = { x: d.x - c.x, y: d.y - c.y };
  const cross = r.x * s.y - r.y * s.x;
  if (Math.abs(cross) < 1e-9) return null;
  const t = ((c.x - a.x) * s.y - (c.y - a.y) * s.x) / cross;
  return { x: a.x + t * r.x, y: a.y + t * r.y };
}

export function clampPoint(p: Point): Point {
  return { x: Math.min(1, Math.max(0, p.x)), y: Math.min(1, Math.max(0, p.y)) };
}

function isUsable(q: Quad): boolean {
  return isConvex(q) && quadArea(q) > 0.01;
}

/** Moves one corner (values 0..1). Returns the old shape when the new one would fold over. */
export function moveCorner(quad: Quad, index: number, to: Point): Quad {
  const next = quad.map((p, i) => (i === index ? clampPoint(to) : p)) as Quad;
  return isUsable(next) ? next : quad;
}

/**
 * Moves the side between corner `index` and the next one so that it runs through
 * `to`. The side keeps its direction and its ends slide along the two neighbours,
 * so the rest of the outline stays where the user put it.
 */
export function moveEdge(quad: Quad, index: number, to: Point): Quad {
  const a = quad[index], b = quad[(index + 1) % 4];
  const before = quad[(index + 3) % 4], after = quad[(index + 2) % 4];
  const through = { x: to.x + b.x - a.x, y: to.y + b.y - a.y };

  const newA = intersect(to, through, before, a);
  const newB = intersect(to, through, after, b);
  if (!newA || !newB) return quad;

  const next = [...quad] as Quad;
  next[index] = clampPoint(newA);
  next[(index + 1) % 4] = clampPoint(newB);
  return isUsable(next) ? next : quad;
}

/** Size of the straightened page: the longer of each pair of opposite sides. */
export function outputSize(q: Quad, maxSide: number): { width: number; height: number } {
  const width = Math.max(distance(q[0], q[1]), distance(q[3], q[2]));
  const height = Math.max(distance(q[0], q[3]), distance(q[1], q[2]));
  const scale = Math.min(1, maxSide / Math.max(width, height));
  return {
    width: Math.max(1, Math.round(width * scale)),
    height: Math.max(1, Math.round(height * scale)),
  };
}

/**
 * The perspective mapping from a width x height rectangle to the quad, as
 * [a, b, c, d, e, f, g, h]:  x' = (a·x + b·y + c) / (g·x + h·y + 1), y' likewise.
 */
export function rectToQuad(width: number, height: number, q: Quad): number[] {
  const [p0, p1, p2, p3] = q;
  const dx1 = p1.x - p2.x, dx2 = p3.x - p2.x, sx = p0.x - p1.x + p2.x - p3.x;
  const dy1 = p1.y - p2.y, dy2 = p3.y - p2.y, sy = p0.y - p1.y + p2.y - p3.y;
  const det = dx1 * dy2 - dx2 * dy1;
  const g = (sx * dy2 - dx2 * sy) / det;
  const h = (dx1 * sy - sx * dy1) / det;

  return [
    (p1.x - p0.x + g * p1.x) / width, (p3.x - p0.x + h * p3.x) / height, p0.x,
    (p1.y - p0.y + g * p1.y) / width, (p3.y - p0.y + h * p3.y) / height, p0.y,
    g / width, h / height,
  ];
}
