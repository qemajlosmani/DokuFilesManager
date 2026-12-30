import { AfterViewInit, ChangeDetectorRef, Component, ElementRef, HostListener, NgZone, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { HttpEventType } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { CategoryListItem } from '../../../core/models/categories.model';
import { CategoryService } from '../../../core/services/categories.service';
import { AlertService } from '../../../shared/alert/alert.service';
import { FilesService } from '../../files/services/files.service';
import { FULL_PAGE, Quad } from './scan-geometry';
import { ScanFilter } from './image-ops';
import { buildPdf } from './pdf-writer';
import { ScanPage, createPage, detectIn, grabFrame, releasePage, renderPage } from './scan-page';

type Step = 'capture' | 'crop' | 'review' | 'save';

const LAST_CATEGORY_KEY = 'dokuScanCategory';
const LAST_FILTER_KEY = 'dokuScanFilter';
const LIVE_DETECT_MS = 250;

/**
 * Scan a paper document with the camera: take photos, correct the outline,
 * choose how the pages look, and save them as one PDF (or a picture).
 *
 * The live camera needs HTTPS or localhost, that is a rule of the browsers. The
 * "Take photo" button uses the phone's own camera app and works everywhere.
 */
@Component({
  selector: 'app-document-scan',
  standalone: false,
  templateUrl: './document-scan.component.html',
})
export class DocumentScanComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('video') private videoRef?: ElementRef<HTMLVideoElement>;

  step: Step = 'capture';
  pages: ScanPage[] = [];
  current = 0;
  busy = false;
  error: string | null = null;

  // ── Live camera ───────────────────────────────────────────────────────────
  readonly liveSupported = window.isSecureContext && !!navigator.mediaDevices?.getUserMedia;
  live = false;
  videoRatio = 3 / 4;
  liveQuad: Quad | null = null;
  private stream: MediaStream | null = null;
  private detectTimer?: ReturnType<typeof setTimeout>;

  // ── Outline ───────────────────────────────────────────────────────────────
  cropQuad: Quad = FULL_PAGE;
  /** The page being cropped is a new photo: "Back" throws it away. */
  private cropIsNew = false;

  // ── Look ──────────────────────────────────────────────────────────────────
  readonly filters: { value: ScanFilter; label: string }[] = [
    { value: 'enhanced', label: 'Clean' },
    { value: 'original', label: 'Photo' },
    { value: 'gray', label: 'Gray' },
    { value: 'bw', label: 'B/W' },
  ];
  private lastFilter: ScanFilter = this.filters.find(f => f.value === localStorage.getItem(LAST_FILTER_KEY))?.value ?? 'enhanced';

  // ── Save ──────────────────────────────────────────────────────────────────
  categories: CategoryListItem[] = [];
  fileName = '';
  categoryId: number | null = null;
  format: 'pdf' | 'jpg' = 'pdf';
  description = '';
  tags = '';
  submitted = false;
  uploading = false;
  progress = 0;
  private saved = false;

  private readonly destroy$ = new Subject<void>();
  private destroyed = false;

  constructor(
    private readonly files: FilesService,
    private readonly categoryService: CategoryService,
    private readonly alert: AlertService,
    private readonly route: ActivatedRoute,
    private readonly router: Router,
    private readonly zone: NgZone,
    private readonly cdr: ChangeDetectorRef,
  ) {}

  ngOnInit(): void {
    const wanted = +(this.route.snapshot.queryParamMap.get('categoryId') ?? localStorage.getItem(LAST_CATEGORY_KEY) ?? 0);

    this.categoryService.getFlatList().pipe(takeUntil(this.destroy$)).subscribe({
      next: (list) => {
        this.categories = list;
        this.categoryId = list.find(c => c.categoryId === wanted)?.categoryId ?? (list.length === 1 ? list[0].categoryId : null);
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.error = err?.error?.message ?? 'Could not load the categories.';
        this.cdr.markForCheck();
      },
    });
  }

  ngAfterViewInit(): void {
    // Do not ask for the camera on a desktop until the user presses the button.
    if (this.liveSupported && window.matchMedia('(pointer: coarse)').matches) {
      setTimeout(() => this.startCamera());
    }
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.destroy$.next();
    this.destroy$.complete();
    this.stopCamera();
    this.pages.forEach(releasePage);
  }

  /** Asked by the route before the page is left (menu, back button). */
  canLeave(): boolean {
    return this.saved || this.pages.length === 0 || window.confirm('Discard this scan?');
  }

  @HostListener('window:beforeunload', ['$event'])
  onUnload(event: BeforeUnloadEvent): void {
    if (this.pages.length && !this.saved) event.preventDefault();
  }

  /** The browser stops the camera in the background; start it again on return. */
  @HostListener('document:visibilitychange')
  onVisibility(): void {
    if (this.step !== 'capture' || !this.live) return;
    if (document.hidden) {
      this.stopStream();
    } else {
      this.startCamera();
    }
  }

  get page(): ScanPage | undefined {
    return this.pages[this.current];
  }

  // ── Capture ───────────────────────────────────────────────────────────────

  async startCamera(): Promise<void> {
    this.stopStream();
    this.error = null;
    this.live = true;
    this.cdr.markForCheck();

    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: false,
        video: { facingMode: { ideal: 'environment' }, width: { ideal: 4096 }, height: { ideal: 2160 } },
      });
      const video = this.videoRef?.nativeElement;
      if (this.destroyed || !this.live || !video) {
        stream.getTracks().forEach(t => t.stop());
        return;
      }
      this.stream = stream;
      video.srcObject = stream;
      await video.play();
      this.videoRatio = video.videoWidth / video.videoHeight;
      this.zone.runOutsideAngular(() => this.detectLive());
    } catch (err: any) {
      this.stopCamera();
      this.error = err?.name === 'NotAllowedError'
        ? 'The browser may not use the camera. Allow it in the site settings, or use "Take photo".'
        : 'The camera could not be started. Use "Take photo" instead.';
    }
    this.cdr.markForCheck();
  }

  private detectLive(): void {
    const video = this.videoRef?.nativeElement;
    if (!video || !this.stream) return;
    this.liveQuad = detectIn(video, 280);
    this.videoRatio = video.videoWidth / video.videoHeight || this.videoRatio; // changes when the phone is turned
    this.cdr.detectChanges();
    this.detectTimer = setTimeout(() => this.detectLive(), LIVE_DETECT_MS);
  }

  private stopStream(): void {
    clearTimeout(this.detectTimer);
    this.stream?.getTracks().forEach(t => t.stop());
    this.stream = null;
    this.liveQuad = null;
  }

  private stopCamera(): void {
    this.stopStream();
    this.live = false;
  }

  async shoot(): Promise<void> {
    const video = this.videoRef?.nativeElement;
    if (!video?.videoWidth || this.busy) return;
    await this.addPhotos([await grabFrame(video)]);
  }

  onPhotos(event: Event): void {
    const input = event.target as HTMLInputElement;
    const photos = Array.from(input.files ?? []);
    input.value = '';
    if (photos.length) this.addPhotos(photos);
  }

  /** One photo opens the outline editor. Several are cropped automatically. */
  private async addPhotos(photos: Blob[]): Promise<void> {
    this.busy = true;
    this.error = null;
    this.cdr.markForCheck();
    let failed = 0;

    for (const photo of photos) {
      try {
        await paint();
        const page = await createPage(photo, this.lastFilter);
        if (this.destroyed) { releasePage(page); return; }
        this.pages.push(page);
        this.current = this.pages.length - 1;
      } catch {
        failed++;
      }
    }

    this.busy = false;
    if (failed) this.error = failed === 1 ? 'A picture could not be read.' : `${failed} pictures could not be read.`;
    if (failed < photos.length) {
      this.stopCamera();
      if (photos.length === 1) this.openCrop(true); else this.step = 'review';
    }
    this.cdr.markForCheck();
  }

  // ── Outline ───────────────────────────────────────────────────────────────

  openCrop(isNew = false): void {
    this.cropQuad = this.page!.quad;
    this.cropIsNew = isNew;
    this.step = 'crop';
  }

  useFullPage(): void {
    this.cropQuad = FULL_PAGE;
  }

  async detectAgain(): Promise<void> {
    const image = new Image();
    image.src = this.page!.sourceUrl;
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = image.naturalWidth;
    canvas.height = image.naturalHeight;
    canvas.getContext('2d')!.drawImage(image, 0, 0);
    const found = detectIn(canvas);
    canvas.width = canvas.height = 0;
    if (found) this.cropQuad = found;
    else this.alert.info('No outline found. Drag the corners to the document.', { autoClose: true });
    this.cdr.markForCheck();
  }

  async applyCrop(): Promise<void> {
    this.page!.quad = this.cropQuad;
    if (await this.render()) this.step = 'review';
    this.cdr.markForCheck();
  }

  cancelCrop(): void {
    if (this.cropIsNew) {
      this.removePage();
      this.addPage();
    } else {
      this.step = 'review';
    }
  }

  // ── Review ────────────────────────────────────────────────────────────────

  setFilter(filter: ScanFilter): void {
    if (this.busy || this.page!.filter === filter) return;
    this.page!.filter = this.lastFilter = filter;
    localStorage.setItem(LAST_FILTER_KEY, filter);
    this.render();
  }

  rotatePage(): void {
    if (this.busy) return;
    this.page!.turns = (this.page!.turns + 1) % 4;
    this.render();
  }

  movePage(by: -1 | 1): void {
    const to = this.current + by;
    if (to < 0 || to >= this.pages.length) return;
    [this.pages[this.current], this.pages[to]] = [this.pages[to], this.pages[this.current]];
    this.current = to;
  }

  removePage(): void {
    releasePage(this.page!);
    this.pages.splice(this.current, 1);
    this.current = Math.max(0, Math.min(this.current, this.pages.length - 1));
    if (this.pages.length === 0) this.addPage();
  }

  addPage(): void {
    this.step = 'capture';
    if (this.liveSupported && window.matchMedia('(pointer: coarse)').matches) {
      setTimeout(() => this.startCamera());
    }
  }

  private async render(): Promise<boolean> {
    this.busy = true;
    this.error = null;
    this.cdr.markForCheck();
    try {
      await paint();
      await renderPage(this.page!);
      return true;
    } catch {
      this.error = 'The page could not be processed. Please take the photo again.';
      return false;
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  // ── Save ──────────────────────────────────────────────────────────────────

  openSave(): void {
    this.fileName ||= defaultName();
    if (this.pages.length > 1) this.format = 'pdf';
    this.step = 'save';
  }

  async save(): Promise<void> {
    this.submitted = true;
    const name = this.fileName.trim().replace(/[\\/:*?"<>|]/g, '-');
    if (!name || !this.categoryId || this.uploading) return;

    this.uploading = true;
    this.progress = 0;
    this.error = null;
    const categoryId = this.categoryId;

    let file: File;
    if (this.format === 'pdf') {
      const pages = await Promise.all(this.pages.map(async p => ({
        jpeg: new Uint8Array(await p.result.arrayBuffer()), width: p.width, height: p.height,
      })));
      file = new File([buildPdf(pages, name)], `${name}.pdf`, { type: 'application/pdf' });
    } else {
      file = new File([this.pages[0].result], `${name}.jpg`, { type: 'image/jpeg' });
    }

    this.files.upload(categoryId, file, {
      description: this.description.trim(),
      tags: this.tags.split(',').map(t => t.trim()).filter(Boolean),
      fromScanner: true,
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: (event) => {
        if (event.type === HttpEventType.UploadProgress && event.total) {
          this.progress = Math.round(100 * event.loaded / event.total);
        } else if (event.type === HttpEventType.Response) {
          this.saved = true;
          localStorage.setItem(LAST_CATEGORY_KEY, String(categoryId));
          this.alert.success(`"${event.body?.originalFileName ?? file.name}" saved.`, { autoClose: true, keepAfterRouteChange: true });
          this.router.navigate(['/files/category', categoryId], { replaceUrl: true });
        }
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.uploading = false;
        this.error = err?.error?.message ?? 'The scan could not be saved. Please try again.';
        this.cdr.markForCheck();
      },
    });
  }

  // ── Header ────────────────────────────────────────────────────────────────

  get title(): string {
    switch (this.step) {
      case 'capture': return this.pages.length ? `Add page ${this.pages.length + 1}` : 'Scan document';
      case 'crop':    return 'Adjust edges';
      case 'review':  return `Page ${this.current + 1} of ${this.pages.length}`;
      case 'save':    return 'Save scan';
    }
  }

  back(): void {
    if (this.busy || this.uploading) return;
    this.error = null;
    if (this.step === 'save') {
      this.step = 'review';
    } else if (this.step === 'crop') {
      this.cancelCrop();
    } else if (this.step === 'capture' && this.pages.length) {
      this.stopCamera();
      this.step = 'review';
    } else {
      const categoryId = this.route.snapshot.queryParamMap.get('categoryId');
      this.router.navigate(categoryId ? ['/files/category', categoryId] : ['/files']);
    }
  }
}

function defaultName(): string {
  const now = new Date();
  const two = (n: number) => String(n).padStart(2, '0');
  return `Scan ${now.getFullYear()}-${two(now.getMonth() + 1)}-${two(now.getDate())} ${two(now.getHours())}.${two(now.getMinutes())}`;
}

/** Lets the browser show the spinner before the picture work blocks the page. */
function paint(): Promise<void> {
  return new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve)));
}
