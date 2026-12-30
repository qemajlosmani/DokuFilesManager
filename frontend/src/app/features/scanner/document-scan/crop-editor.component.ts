import { Component, ElementRef, EventEmitter, Input, Output, ViewChild } from '@angular/core';
import { Point, Quad, moveCorner, moveEdge } from './scan-geometry';

const LOUPE_SIZE = 120;
const LOUPE_ZOOM = 2.5;
const NAMES = ['Top left', 'Top right', 'Bottom right', 'Bottom left'];
const SIDES = ['Top', 'Right', 'Bottom', 'Left'];

/** A photo with an outline on top. Corners and sides can be dragged or moved with the arrow keys. */
@Component({
  selector: 'app-crop-editor',
  standalone: false,
  template: `
    <div class="crop-stage" #stage [style.aspect-ratio]="width + ' / ' + height" [style.--ratio]="width / height">
      <img #photo [src]="src" alt="Photo of the document" draggable="false">

      <svg class="crop-outline" viewBox="0 0 1 1" preserveAspectRatio="none" aria-hidden="true">
        <path class="crop-shade" fill-rule="evenodd" [attr.d]="'M0 0H1V1H0Z M' + points + 'Z'"></path>
        <polygon class="crop-line" [attr.points]="points"></polygon>
      </svg>

      <button *ngFor="let side of sides; let i = index" type="button" class="crop-handle crop-handle--side"
        [style.left.%]="middle(i).x * 100" [style.top.%]="middle(i).y * 100" [style.--turn]="angle(i) + 'rad'"
        [attr.aria-label]="side + ' edge'"
        (pointerdown)="start($event, 'side', i)" (pointermove)="move($event)" (pointerup)="end()" (pointercancel)="end()"
        (keydown)="onKey($event, 'side', i)"></button>

      <button *ngFor="let name of names; let i = index" type="button" class="crop-handle"
        [style.left.%]="quad[i].x * 100" [style.top.%]="quad[i].y * 100"
        [attr.aria-label]="name + ' corner'"
        (pointerdown)="start($event, 'corner', i)" (pointermove)="move($event)" (pointerup)="end()" (pointercancel)="end()"
        (keydown)="onKey($event, 'corner', i)"></button>

      <canvas #loupe class="crop-loupe" width="${LOUPE_SIZE * 2}" height="${LOUPE_SIZE * 2}"
        [class.is-visible]="!!drag" [class.is-right]="loupeRight" aria-hidden="true"></canvas>
    </div>
  `,
})
export class CropEditorComponent {
  @Input() src = '';
  @Input() width = 1;
  @Input() height = 1;
  @Input() quad!: Quad;
  @Output() quadChange = new EventEmitter<Quad>();

  @ViewChild('stage') private stage!: ElementRef<HTMLElement>;
  @ViewChild('photo') private photo!: ElementRef<HTMLImageElement>;
  @ViewChild('loupe') private loupe!: ElementRef<HTMLCanvasElement>;

  readonly names = NAMES;
  readonly sides = SIDES;
  drag: { kind: 'corner' | 'side'; index: number; offset: Point } | null = null;
  loupeRight = false;

  get points(): string {
    return this.quad.map(p => `${p.x},${p.y}`).join(' ');
  }

  middle(i: number): Point {
    const a = this.quad[i], b = this.quad[(i + 1) % 4];
    return { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
  }

  /** Direction of a side on the screen, so its handle lies along it. */
  angle(i: number): number {
    const a = this.quad[i], b = this.quad[(i + 1) % 4];
    return Math.atan2((b.y - a.y) * this.height, (b.x - a.x) * this.width);
  }

  start(event: PointerEvent, kind: 'corner' | 'side', index: number): void {
    event.preventDefault();
    (event.currentTarget as HTMLElement).setPointerCapture(event.pointerId);
    // Keep the distance between finger and handle, so the handle does not jump.
    const at = this.toPhoto(event), handle = this.handle(kind, index);
    this.drag = { kind, index, offset: { x: handle.x - at.x, y: handle.y - at.y } };
    this.updateLoupe();
  }

  move(event: PointerEvent): void {
    if (!this.drag) return;
    const at = this.toPhoto(event);
    this.moveTo(this.drag.kind, this.drag.index, { x: at.x + this.drag.offset.x, y: at.y + this.drag.offset.y });
    this.updateLoupe();
  }

  end(): void {
    this.drag = null;
  }

  onKey(event: KeyboardEvent, kind: 'corner' | 'side', index: number): void {
    const step = event.shiftKey ? 0.02 : 0.003;
    const delta: Record<string, Point> = {
      ArrowLeft: { x: -step, y: 0 }, ArrowRight: { x: step, y: 0 },
      ArrowUp: { x: 0, y: -step }, ArrowDown: { x: 0, y: step },
    };
    const d = delta[event.key];
    if (!d) return;
    event.preventDefault();
    const at = this.handle(kind, index);
    this.moveTo(kind, index, { x: at.x + d.x, y: at.y + d.y });
  }

  private moveTo(kind: 'corner' | 'side', index: number, to: Point): void {
    this.quad = kind === 'corner' ? moveCorner(this.quad, index, to) : moveEdge(this.quad, index, to);
    this.quadChange.emit(this.quad);
  }

  private handle(kind: 'corner' | 'side', index: number): Point {
    return kind === 'corner' ? this.quad[index] : this.middle(index);
  }

  private toPhoto(event: PointerEvent): Point {
    const box = this.stage.nativeElement.getBoundingClientRect();
    return { x: (event.clientX - box.left) / box.width, y: (event.clientY - box.top) / box.height };
  }

  /** Enlarges the spot under the finger, which the finger itself hides. */
  private updateLoupe(): void {
    if (!this.drag) return;
    const canvas = this.loupe.nativeElement, context = canvas.getContext('2d')!;
    const image = this.photo.nativeElement;
    const at = this.handle(this.drag.kind, this.drag.index);
    this.loupeRight = at.x < 0.5 && at.y < 0.5;

    const size = canvas.width;
    const stageWidth = this.stage.nativeElement.clientWidth;
    const zoom = (stageWidth / image.naturalWidth) * LOUPE_ZOOM * (size / LOUPE_SIZE);
    const toLoupe = (p: Point): [number, number] =>
      [size / 2 + (p.x - at.x) * image.naturalWidth * zoom, size / 2 + (p.y - at.y) * image.naturalHeight * zoom];

    context.fillStyle = '#111827';
    context.fillRect(0, 0, size, size);
    const [left, top] = toLoupe({ x: 0, y: 0 });
    context.drawImage(image, left, top, image.naturalWidth * zoom, image.naturalHeight * zoom);

    context.strokeStyle = '#38bdf8';
    context.lineWidth = 3;
    context.beginPath();
    this.quad.forEach((p, i) => (i ? context.lineTo(...toLoupe(p)) : context.moveTo(...toLoupe(p))));
    context.closePath();
    context.stroke();
  }
}
