import { detectDocument, Pixels } from './edge-detect';
import { FULL_PAGE, Quad } from './scan-geometry';
import { applyFilter, rotate, ScanFilter, warp } from './image-ops';

/** Longest side of the photo that is kept. A4 at about 220 dpi, enough for text recognition. */
const SOURCE_SIDE = 3000;
const OUTPUT_SIDE = 2600;
const DETECT_SIDE = 400;

export interface ScanPage {
  id: number;
  /** The photo as taken, kept as JPEG because several open canvases exhaust a phone's memory. */
  source: Blob;
  sourceUrl: string;
  sourceWidth: number;
  sourceHeight: number;
  /** Outline of the document in the photo, 0..1. */
  quad: Quad;
  /** False when no outline was found and the whole photo is used. */
  detected: boolean;
  filter: ScanFilter;
  /** Quarter turns clockwise. */
  turns: number;
  /** The straightened page. */
  result: Blob;
  resultUrl: string;
  width: number;
  height: number;
}

let nextId = 1;

export async function createPage(photo: Blob, filter: ScanFilter): Promise<ScanPage> {
  const canvas = await decode(photo, SOURCE_SIDE);
  const quad = detectIn(canvas);
  const source = await toJpeg(canvas, 0.92);

  const page: ScanPage = {
    id: nextId++,
    source,
    sourceUrl: URL.createObjectURL(source),
    sourceWidth: canvas.width,
    sourceHeight: canvas.height,
    quad: quad ?? FULL_PAGE,
    detected: !!quad,
    filter,
    turns: 0,
    result: source,
    resultUrl: '',
    width: 0,
    height: 0,
  };
  await render(page, canvas);
  return page;
}

/** Makes the straightened picture again after the outline, filter or rotation has changed. */
export async function renderPage(page: ScanPage): Promise<void> {
  await render(page, await decode(page.source, SOURCE_SIDE));
}

export function releasePage(page: ScanPage): void {
  URL.revokeObjectURL(page.sourceUrl);
  URL.revokeObjectURL(page.resultUrl);
}

/** Outline of the document in a picture or video frame, or null. */
export function detectIn(picture: HTMLCanvasElement | HTMLVideoElement, side = DETECT_SIDE): Quad | null {
  const width = picture instanceof HTMLVideoElement ? picture.videoWidth : picture.width;
  const height = picture instanceof HTMLVideoElement ? picture.videoHeight : picture.height;
  if (!width || !height) return null;

  const scale = Math.min(1, side / Math.max(width, height));
  const small = newCanvas(Math.round(width * scale), Math.round(height * scale));
  const context = small.getContext('2d', { willReadFrequently: true })!;
  context.imageSmoothingQuality = 'medium';
  context.drawImage(picture, 0, 0, small.width, small.height);
  const found = detectDocument(context.getImageData(0, 0, small.width, small.height));
  release(small);
  return found;
}

export function grabFrame(video: HTMLVideoElement): Promise<Blob> {
  const canvas = newCanvas(video.videoWidth, video.videoHeight);
  canvas.getContext('2d')!.drawImage(video, 0, 0);
  return toJpeg(canvas, 0.95).finally(() => release(canvas));
}

async function render(page: ScanPage, canvas: HTMLCanvasElement): Promise<void> {
  const { width: w, height: h } = canvas;
  const pixels = canvas.getContext('2d', { willReadFrequently: true })!.getImageData(0, 0, w, h);
  release(canvas);

  const corners = page.quad.map(p => ({ x: p.x * w, y: p.y * h })) as Quad;
  let image: Pixels = warp(pixels, corners, OUTPUT_SIDE);
  applyFilter(image, page.filter);
  image = rotate(image, page.turns);

  const out = newCanvas(image.width, image.height);
  out.getContext('2d')!.putImageData(new ImageData(image.data as Uint8ClampedArray<ArrayBuffer>, image.width, image.height), 0, 0);
  const result = await toJpeg(out, 0.85);
  release(out);

  URL.revokeObjectURL(page.resultUrl);
  page.result = result;
  page.resultUrl = URL.createObjectURL(result);
  page.width = image.width;
  page.height = image.height;
}

/** Draws a photo the right way up (the browser applies its EXIF rotation). */
async function decode(photo: Blob, maxSide: number): Promise<HTMLCanvasElement> {
  const url = URL.createObjectURL(photo);
  try {
    const image = new Image();
    image.src = url;
    await image.decode();
    const scale = Math.min(1, maxSide / Math.max(image.naturalWidth, image.naturalHeight));
    const canvas = newCanvas(Math.round(image.naturalWidth * scale), Math.round(image.naturalHeight * scale));
    const context = canvas.getContext('2d', { willReadFrequently: true })!;
    context.imageSmoothingQuality = 'high';
    // A transparent PNG would turn black as JPEG
    context.fillStyle = '#fff';
    context.fillRect(0, 0, canvas.width, canvas.height);
    context.drawImage(image, 0, 0, canvas.width, canvas.height);
    return canvas;
  } finally {
    URL.revokeObjectURL(url);
  }
}

function newCanvas(width: number, height: number): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, width);
  canvas.height = Math.max(1, height);
  return canvas;
}

/** Safari frees the memory of a canvas late unless it is shrunk. */
function release(canvas: HTMLCanvasElement): void {
  canvas.width = canvas.height = 0;
}

function toJpeg(canvas: HTMLCanvasElement, quality: number): Promise<Blob> {
  return new Promise((resolve, reject) => canvas.toBlob(
    blob => (blob ? resolve(blob) : reject(new Error('The picture could not be created.'))), 'image/jpeg', quality));
}
