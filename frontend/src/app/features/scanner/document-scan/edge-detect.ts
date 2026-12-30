import { Point, Quad, isConvex, quadArea } from './scan-geometry';

/** The part of ImageData that is needed here, so this file also runs outside a browser. */
export interface Pixels {
  data: Uint8ClampedArray;
  width: number;
  height: number;
}

/** A line as x·cos + y·sin = rho. */
interface Line { cos: number; sin: number; rho: number; votes: number; border?: boolean; }

const ANGLES = 180;
const LINES_PER_DIRECTION = 14;
/** What a side on the picture border counts, for a page that is partly out of view. */
const BORDER_SUPPORT = 0.35;

/**
 * Finds the outline of a sheet of paper in a small picture (about 400 px wide).
 *
 * Straight lines are found with a Hough transform. Each pair of upright lines is
 * combined with each pair of level lines, and the four-sided shape whose sides
 * lie best on real edges wins, larger shapes first.
 *
 * @returns corners as fractions (0..1) of the picture, or null when nothing is convincing.
 */
export function detectDocument(image: Pixels): Quad | null {
  const { width: w, height: h } = image;
  if (w < 40 || h < 40) return null;

  const gray = blur(blur(toGray(image), w, h), w, h);
  const { gx, gy, mag } = gradients(gray, w, h);
  // The upper limit keeps a pale sheet on a pale table visible next to strong black text.
  const threshold = Math.min(45, Math.max(14, percentile(mag, 0.88)));

  const lines = findLines(gx, gy, mag, threshold, w, h);
  const upright = lines.filter(l => Math.abs(l.cos) > Math.SQRT1_2).slice(0, LINES_PER_DIRECTION);
  const level = lines.filter(l => Math.abs(l.cos) <= Math.SQRT1_2).slice(0, LINES_PER_DIRECTION);
  upright.push({ cos: 1, sin: 0, rho: 1, votes: 0, border: true }, { cos: 1, sin: 0, rho: w - 2, votes: 0, border: true });
  level.push({ cos: 0, sin: 1, rho: 1, votes: 0, border: true }, { cos: 0, sin: 1, rho: h - 2, votes: 0, border: true });

  let best: Quad | null = null;
  let bestSides: Line[] = [];
  let bestScore = 0;

  for (let i = 0; i < upright.length; i++) {
    for (let j = i + 1; j < upright.length; j++) {
      for (let k = 0; k < level.length; k++) {
        for (let l = k + 1; l < level.length; l++) {
          const [left, right] = sortBy(upright[i], upright[j], line => (line.rho - line.sin * h / 2) / line.cos);
          const [top, bottom] = sortBy(level[k], level[l], line => (line.rho - line.cos * w / 2) / line.sin);
          if ([left, right, top, bottom].filter(s => s.border).length > 2) continue;

          const quad = cornersOf(left, right, top, bottom);
          if (!quad || !isPlausible(quad, w, h)) continue;

          const sides = [top, right, bottom, left].map((side, n) =>
            side.border ? BORDER_SUPPORT : support(quad[n], quad[(n + 1) % 4], gx, gy, mag, threshold, w, h));
          const mean = (sides[0] + sides[1] + sides[2] + sides[3]) / 4;
          const weakest = Math.min(...sides);
          if (mean < 0.5 || weakest < 0.3) continue;

          const share = quadArea(quad) / (w * h);
          const score = (0.6 * mean + 0.4 * weakest) * (0.3 + 0.7 * share);
          if (score > bestScore) {
            bestScore = score;
            best = quad;
            bestSides = [left, right, top, bottom];
          }
        }
      }
    }
  }

  if (!best) return null;
  const [q0, q1, q2, q3] = best;
  const [left, right, top, bottom] = bestSides;
  const exact = cornersOf(
    refine(left, q0, q3, mag, w, h), refine(right, q1, q2, mag, w, h),
    refine(top, q0, q1, mag, w, h), refine(bottom, q3, q2, mag, w, h));

  return (exact && isConvex(exact) ? exact : best).map(p => ({
    x: Math.min(1, Math.max(0, p.x / (w - 1))),
    y: Math.min(1, Math.max(0, p.y / (h - 1))),
  })) as Quad;
}

function toGray({ data, width, height }: Pixels): Float32Array {
  const out = new Float32Array(width * height);
  for (let i = 0, p = 0; i < out.length; i++, p += 4) {
    out[i] = 0.299 * data[p] + 0.587 * data[p + 1] + 0.114 * data[p + 2];
  }
  return out;
}

/** 5x5 smoothing (1 4 6 4 1 in both directions), which removes most of the printed text. */
function blur(src: Float32Array, w: number, h: number): Float32Array {
  const tmp = new Float32Array(src.length);
  const out = new Float32Array(src.length);
  const cx = (x: number) => (x < 0 ? 0 : x >= w ? w - 1 : x);
  const cy = (y: number) => (y < 0 ? 0 : y >= h ? h - 1 : y);

  for (let y = 0; y < h; y++) {
    const r = y * w;
    for (let x = 0; x < w; x++) {
      tmp[r + x] = (src[r + cx(x - 2)] + src[r + cx(x + 2)] + 4 * (src[r + cx(x - 1)] + src[r + cx(x + 1)]) + 6 * src[r + x]) / 16;
    }
  }
  for (let y = 0; y < h; y++) {
    const a = cy(y - 2) * w, b = cy(y - 1) * w, c = y * w, d = cy(y + 1) * w, e = cy(y + 2) * w;
    for (let x = 0; x < w; x++) {
      out[c + x] = (tmp[a + x] + tmp[e + x] + 4 * (tmp[b + x] + tmp[d + x]) + 6 * tmp[c + x]) / 16;
    }
  }
  return out;
}

function gradients(g: Float32Array, w: number, h: number) {
  const gx = new Float32Array(g.length), gy = new Float32Array(g.length), mag = new Float32Array(g.length);
  for (let y = 1; y < h - 1; y++) {
    for (let x = 1; x < w - 1; x++) {
      const i = y * w + x;
      gx[i] = g[i - w + 1] + 2 * g[i + 1] + g[i + w + 1] - g[i - w - 1] - 2 * g[i - 1] - g[i + w - 1];
      gy[i] = g[i + w - 1] + 2 * g[i + w] + g[i + w + 1] - g[i - w - 1] - 2 * g[i - w] - g[i - w + 1];
      mag[i] = Math.hypot(gx[i], gy[i]);
    }
  }
  return { gx, gy, mag };
}

function percentile(values: Float32Array, fraction: number): number {
  const bins = new Uint32Array(1024);
  for (let i = 0; i < values.length; i++) bins[Math.min(1023, values[i] | 0)]++;
  let left = values.length * fraction;
  for (let i = 0; i < bins.length; i++) {
    left -= bins[i];
    if (left <= 0) return i;
  }
  return 1023;
}

/** Hough transform. A pixel only votes for lines at a right angle to its own gradient. */
function findLines(
  gx: Float32Array, gy: Float32Array, mag: Float32Array, threshold: number, w: number, h: number
): Line[] {
  const cos = new Float32Array(ANGLES), sin = new Float32Array(ANGLES);
  for (let a = 0; a < ANGLES; a++) {
    cos[a] = Math.cos(a * Math.PI / ANGLES);
    sin[a] = Math.sin(a * Math.PI / ANGLES);
  }

  const maxRho = Math.ceil(Math.hypot(w, h));
  const rhos = 2 * maxRho + 1;
  const votes = new Float32Array(ANGLES * rhos);

  for (let y = 1; y < h - 1; y++) {
    for (let x = 1; x < w - 1; x++) {
      const i = y * w + x;
      if (mag[i] < threshold) continue;
      const own = Math.round(Math.atan2(gy[i], gx[i]) * ANGLES / Math.PI);
      const weight = Math.min(1.5, mag[i] / threshold);
      for (let d = -3; d <= 3; d++) {
        const a = (own + d + 2 * ANGLES) % ANGLES;
        votes[a * rhos + Math.round(x * cos[a] + y * sin[a]) + maxRho] += weight;
      }
    }
  }

  // Strongest first; the surroundings of a found line are cleared before the next one.
  const lines: Line[] = [];
  const minVotes = Math.min(w, h) * 0.2;
  let uprights = 0, levels = 0;
  for (let n = 0; n < 80 && (uprights < LINES_PER_DIRECTION || levels < LINES_PER_DIRECTION); n++) {
    let top = 0;
    for (let i = 1; i < votes.length; i++) if (votes[i] > votes[top]) top = i;
    if (votes[top] < minVotes) break;

    const a = Math.floor(top / rhos), rho = top % rhos - maxRho;
    lines.push({ cos: cos[a], sin: sin[a], rho, votes: votes[top] });
    if (Math.abs(cos[a]) > Math.SQRT1_2) uprights++; else levels++;

    for (let da = -7; da <= 7; da++) {
      const na = (a + da + ANGLES) % ANGLES;
      const sign = a + da < 0 || a + da >= ANGLES ? -1 : 1; // the angle wrapped around
      for (let dr = -7; dr <= 7; dr++) {
        const index = sign * rho + dr + maxRho;
        if (index >= 0 && index < rhos) votes[na * rhos + index] = 0;
      }
    }
  }
  return lines;
}

function sortBy(a: Line, b: Line, position: (line: Line) => number): [Line, Line] {
  return position(a) <= position(b) ? [a, b] : [b, a];
}

function cross(a: Line, b: Line): Point | null {
  const det = a.cos * b.sin - b.cos * a.sin;
  if (Math.abs(det) < 0.3) return null;
  return { x: (a.rho * b.sin - b.rho * a.sin) / det, y: (a.cos * b.rho - b.cos * a.rho) / det };
}

function cornersOf(left: Line, right: Line, top: Line, bottom: Line): Quad | null {
  const quad = [cross(left, top), cross(right, top), cross(right, bottom), cross(left, bottom)];
  return quad.every(p => p) ? quad as Quad : null;
}

function isPlausible(q: Quad, w: number, h: number): boolean {
  const mx = w * 0.04, my = h * 0.04;
  if (q.some(p => p.x < -mx || p.y < -my || p.x > w + mx || p.y > h + my)) return false;
  if (!isConvex(q) || quadArea(q) < w * h * 0.1) return false;

  const side = (n: number) => Math.hypot(q[(n + 1) % 4].x - q[n].x, q[(n + 1) % 4].y - q[n].y);
  const ratio = (a: number, b: number) => Math.min(a, b) / Math.max(a, b);
  return ratio(side(0), side(2)) > 0.45 && ratio(side(1), side(3)) > 0.45;
}

/** Share of a side that lies on an edge running in the same direction. */
function support(
  a: Point, b: Point, gx: Float32Array, gy: Float32Array, mag: Float32Array,
  threshold: number, w: number, h: number
): number {
  const length = Math.hypot(b.x - a.x, b.y - a.y);
  const nx = -(b.y - a.y) / length, ny = (b.x - a.x) / length;
  const steps = Math.max(12, Math.round(length / 3));
  let hits = 0;

  for (let s = 0; s < steps; s++) {
    const t = (s + 0.5) / steps;
    const px = a.x + (b.x - a.x) * t, py = a.y + (b.y - a.y) * t;
    for (let d = -2; d <= 2; d++) {
      const x = Math.round(px + nx * d), y = Math.round(py + ny * d);
      if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) continue;
      const i = y * w + x;
      if (mag[i] >= threshold * 0.6 && Math.abs(gx[i] * nx + gy[i] * ny) > 0.85 * mag[i]) {
        hits++;
        break;
      }
    }
  }
  return hits / steps;
}

/**
 * Moves a side onto the middle of its edge. The Hough transform only gives whole
 * pixels and degrees, which would leave a strip of table around the page.
 */
function refine(line: Line, a: Point, b: Point, mag: Float32Array, w: number, h: number): Line {
  if (line.border) return line;

  const reach = 5;
  const length = Math.hypot(b.x - a.x, b.y - a.y);
  const steps = Math.max(12, Math.round(length / 3));
  // Offset d of the strongest gradient at each position t along the side
  const found: { t: number; d: number }[] = [];
  for (let s = 0; s < steps; s++) {
    const t = (0.04 + 0.92 * (s + 0.5) / steps) * length;
    const px = a.x + (b.x - a.x) * t / length, py = a.y + (b.y - a.y) * t / length;
    let sum = 0, weighted = 0, peak = 0;
    for (let d = -reach; d <= reach; d++) {
      const x = Math.round(px + line.cos * d), y = Math.round(py + line.sin * d);
      if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) continue;
      const m = mag[y * w + x] ** 2;
      // Rounding moved the sample, so use its real distance to the line
      weighted += m * (x * line.cos + y * line.sin - line.rho);
      sum += m;
      peak = Math.max(peak, m);
    }
    if (peak > 14 * 14) found.push({ t, d: weighted / sum });
  }
  if (found.length < 8) return line;

  // Fit a straight line twice, the second time without the outliers (a finger, a fold)
  let points = found, slope = 0, start = 0;
  for (let round = 0; round < 2; round++) {
    const n = points.length;
    const mt = points.reduce((sum, p) => sum + p.t, 0) / n, md = points.reduce((sum, p) => sum + p.d, 0) / n;
    const spread = points.reduce((sum, p) => sum + (p.t - mt) ** 2, 0);
    slope = spread ? points.reduce((sum, p) => sum + (p.t - mt) * (p.d - md), 0) / spread : 0;
    start = md - slope * mt;
    const near = points.filter(p => Math.abs(p.d - start - slope * p.t) < 1.2);
    if (near.length < 8) break;
    points = near;
  }

  const at = (t: number) => ({
    x: a.x + (b.x - a.x) * t / length + line.cos * (start + slope * t),
    y: a.y + (b.y - a.y) * t / length + line.sin * (start + slope * t),
  });
  const p = at(0), q = at(length);
  let cos = q.y - p.y, sin = p.x - q.x;
  const norm = Math.hypot(cos, sin) * (cos * line.cos + sin * line.sin < 0 ? -1 : 1);
  cos /= norm;
  sin /= norm;
  return { cos, sin, rho: p.x * cos + p.y * sin, votes: line.votes };
}
