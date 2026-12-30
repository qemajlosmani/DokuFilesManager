import { Quad, outputSize, rectToQuad } from './scan-geometry';
import type { Pixels } from './edge-detect';

export type ScanFilter = 'enhanced' | 'original' | 'gray' | 'bw';

/** Straightens the area inside the quad (in pixels of `src`) into a rectangle. */
export function warp(src: Pixels, quad: Quad, maxSide: number): Pixels {
  const { width, height } = outputSize(quad, maxSide);
  const [a, b, c, d, e, f, g, h] = rectToQuad(width, height, quad);
  const out = new Uint8ClampedArray(width * height * 4);
  const s = src.data, sw = src.width;
  const maxX = src.width - 1.001, maxY = src.height - 1.001;

  let o = 0;
  for (let y = 0; y < height; y++) {
    const v = y + 0.5;
    for (let x = 0; x < width; x++, o += 4) {
      const u = x + 0.5;
      const w = g * u + h * v + 1;
      let sx = (a * u + b * v + c) / w - 0.5;
      let sy = (d * u + e * v + f) / w - 0.5;
      sx = sx < 0 ? 0 : sx > maxX ? maxX : sx;
      sy = sy < 0 ? 0 : sy > maxY ? maxY : sy;

      // Blend the four neighbouring pixels
      const x0 = sx | 0, y0 = sy | 0, fx = sx - x0, fy = sy - y0;
      const i = (y0 * sw + x0) * 4, j = i + sw * 4;
      const w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
      out[o]     = s[i] * w00 + s[i + 4] * w10 + s[j] * w01 + s[j + 4] * w11;
      out[o + 1] = s[i + 1] * w00 + s[i + 5] * w10 + s[j + 1] * w01 + s[j + 5] * w11;
      out[o + 2] = s[i + 2] * w00 + s[i + 6] * w10 + s[j + 2] * w01 + s[j + 6] * w11;
      out[o + 3] = 255;
    }
  }
  return { data: out, width, height };
}

/** Changes the pixels in place. */
export function applyFilter(image: Pixels, filter: ScanFilter): void {
  if (filter === 'original') return;

  const { data, width, height } = image;
  const paper = paperBrightness(image);

  for (let y = 0, p = 0; y < height; y++) {
    // Interpolate between the measured tiles, so no tile borders show
    const ty = Math.min(paper.rows - 1.001, Math.max(0, y / paper.tile - 0.5));
    const r0 = ty | 0, fy = ty - r0;
    const r1 = Math.min(paper.rows - 1, r0 + 1);

    for (let x = 0; x < width; x++, p += 4) {
      const tx = Math.min(paper.cols - 1.001, Math.max(0, x / paper.tile - 0.5));
      const c0 = tx | 0, fx = tx - c0;
      const c1 = Math.min(paper.cols - 1, c0 + 1);
      const v = paper.values;
      const white =
        (v[r0 * paper.cols + c0] * (1 - fx) + v[r0 * paper.cols + c1] * fx) * (1 - fy) +
        (v[r1 * paper.cols + c0] * (1 - fx) + v[r1 * paper.cols + c1] * fx) * fy;
      const gain = 255 / white;

      if (filter === 'enhanced') {
        data[p]     = contrast(data[p] * gain);
        data[p + 1] = contrast(data[p + 1] * gain);
        data[p + 2] = contrast(data[p + 2] * gain);
      } else {
        const gray = (0.299 * data[p] + 0.587 * data[p + 1] + 0.114 * data[p + 2]) * gain;
        // Black and white keeps a short ramp between the two, otherwise letters get jagged.
        const value = filter === 'gray' ? contrast(gray) : (gray - 165) * 255 / 35;
        data[p] = data[p + 1] = data[p + 2] = value;
      }
    }
  }
}

/** Pushes the paper to white and darkens the ink. */
function contrast(value: number): number {
  return (value - 30) * 255 / 205;
}

/**
 * How bright the empty paper is in each part of the page. Dividing by it removes
 * shadows and uneven light. Dark parts (a photo, a table header) are not lifted
 * further than half of the brightest part.
 */
function paperBrightness({ data, width, height }: Pixels) {
  const tile = Math.max(16, Math.round(Math.max(width, height) / 40));
  const cols = Math.max(2, Math.ceil(width / tile)), rows = Math.max(2, Math.ceil(height / tile));
  const values = new Float32Array(cols * rows);
  const bins = new Uint32Array(256);
  let brightest = 1;

  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      bins.fill(0);
      let count = 0;
      const yEnd = Math.min(height, (r + 1) * tile), xEnd = Math.min(width, (c + 1) * tile);
      for (let y = Math.min(r * tile, height - 1); y < yEnd; y += 2) {
        for (let x = Math.min(c * tile, width - 1); x < xEnd; x += 2) {
          const p = (y * width + x) * 4;
          bins[(data[p] * 77 + data[p + 1] * 150 + data[p + 2] * 29) >> 8]++;
          count++;
        }
      }
      let left = count * 0.15, level = 255;
      while (level > 0 && (left -= bins[level]) > 0) level--;
      values[r * cols + c] = level;
      if (level > brightest) brightest = level;
    }
  }

  // Take the brightest neighbour (bridges text and pictures), then smooth.
  const lifted = around(values, cols, rows, (a, b) => Math.max(a, b), v => v);
  const smooth = around(lifted, cols, rows, (a, b) => a + b, (v, n) => v / n);
  const floor = brightest * 0.5;
  return { tile, cols, rows, values: smooth.map(v => Math.max(v, floor)) };
}

/** Combines every value with its direct neighbours. */
function around(
  src: Float32Array, cols: number, rows: number,
  add: (a: number, b: number) => number, finish: (value: number, count: number) => number
): Float32Array {
  const out = new Float32Array(src.length);
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      let value = 0, count = 0;
      for (let y = Math.max(0, r - 1); y <= Math.min(rows - 1, r + 1); y++) {
        for (let x = Math.max(0, c - 1); x <= Math.min(cols - 1, c + 1); x++) {
          value = add(value, src[y * cols + x]);
          count++;
        }
      }
      out[r * cols + c] = finish(value, count);
    }
  }
  return out;
}

/** Turns the picture clockwise by `quarterTurns` x 90 degrees. */
export function rotate(image: Pixels, quarterTurns: number): Pixels {
  const turns = ((quarterTurns % 4) + 4) % 4;
  if (turns === 0) return image;

  const { width: w, height: h } = image;
  const src = new Uint32Array(image.data.buffer, image.data.byteOffset, w * h);
  const dst = new Uint32Array(w * h);
  const width = turns === 2 ? w : h, height = turns === 2 ? h : w;

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const nx = turns === 1 ? h - 1 - y : turns === 2 ? w - 1 - x : y;
      const ny = turns === 1 ? x : turns === 2 ? h - 1 - y : w - 1 - x;
      dst[ny * width + nx] = src[y * w + x];
    }
  }
  return { data: new Uint8ClampedArray(dst.buffer), width, height };
}
