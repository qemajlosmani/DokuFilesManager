import { AfterViewInit, ChangeDetectorRef, Component, ElementRef, EventEmitter, Input, NgZone, OnDestroy, OnInit, Output, ViewChild } from '@angular/core';
import { FileListItemResponse } from '../../models/file.models';
import { FilesService } from '../../services/files.service';
import { LayoutService } from '../../../../core/services/layout.service';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';

// The viewer would otherwise load this file from a public server on the internet
(window as any).pdfWorkerSrc = 'assets/pdfjs/pdf.worker.min.mjs';

@Component({
  selector: 'app-file-preview-modal',
  standalone: false,
  templateUrl: './file-preview-modal.component.html',
  styleUrl: './file-preview-modal.component.scss',
})
export class FilePreviewModalComponent implements OnInit, AfterViewInit, OnDestroy {

  @Input()  file!: FileListItemResponse;
  @Output() close    = new EventEmitter<void>();
  @Output() download = new EventEmitter<FileListItemResponse>();

  isLoading  = true;
  error: string | null = null;
  objectUrl: string | null = null;
  safeUrl: SafeResourceUrl | null = null;

  // Zoom
  zoom       = 100;
  readonly zoomStep  = 25;
  get zoomMin(): number { return this.layout.isMobile ? 50 : 25; }
  readonly zoomMax   = 300;

  currentPage  = 1;
  totalPages   = 1;

  // Rotation
  rotation   = 0;

  // Phone: menus and finger gestures
  sheet: 'more' | 'page' | null = null;
  pageInput: number | null = 1;
  panX = 0;
  panY = 0;
  @ViewChild('viewport') private viewport!: ElementRef<HTMLElement>;
  private touch: { x: number; y: number; panX: number; panY: number; distance: number; ratio: number } | null = null;

  // Fullscreen
  isFullscreen = false;
  pdfSrc: string | null = null;
  textContent: string | null = null;

  get isPdf():   boolean { return this.file?.extension?.toLowerCase() === '.pdf'; }
  get isImage(): boolean {
    return ['.jpg', '.jpeg', '.png', '.gif', '.webp']
      .includes(this.file?.extension?.toLowerCase() ?? '');
  }
  get isTxt(): boolean { return this.file?.extension?.toLowerCase() === '.txt'; }

  /** Only these can be zoomed and rotated. */
  get canTransform(): boolean { return this.isPdf || this.isImage; }

  get zoomLabel(): string { return `${this.zoom}%`; }

  constructor(
    private readonly filesService: FilesService,
    private readonly sanitizer: DomSanitizer,
    private readonly cdr: ChangeDetectorRef,
    private readonly zone: NgZone,
    readonly layout: LayoutService
  ) {}

ngOnInit(): void {
  if (!this.isPdf && !this.isImage && !this.isTxt) {
    this.isLoading = false;
    return;
  }

  if (this.isTxt) {
    this.filesService.getPreviewText(this.file.fileId).subscribe({
      next: (text) => {
        this.textContent  = text;
        this.isLoading    = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.error     = 'Could not load preview. Try downloading the file instead.';
        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
    return;
  }

  this.filesService.getPreviewBlob(this.file.fileId).subscribe({
    next: (url) => {
      this.objectUrl = url;

      if (this.isPdf) {
        this.pdfSrc = url;
      } else {
        this.safeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(url);
      }

      this.isLoading = false;
      this.cdr.markForCheck();
    },
    error: () => {
      this.error     = 'Could not load preview. Try downloading the file instead.';
      this.isLoading = false;
      this.cdr.markForCheck();
    }
  });
}

  ngOnDestroy(): void {
    if (this.objectUrl) URL.revokeObjectURL(this.objectUrl);
    if (this.isFullscreen) this.exitFullscreen();
  }

  // ── Zoom ──────────────────────────────────────────────────────────────────

  zoomIn(): void {
    if (this.zoom < this.zoomMax) {
      this.zoomTo((Math.floor(this.zoom / this.zoomStep) + 1) * this.zoomStep);
    }
  }

  zoomOut(): void {
    if (this.zoom > this.zoomMin) {
      this.zoomTo((Math.ceil(this.zoom / this.zoomStep) - 1) * this.zoomStep);
    }
  }

fitToPage(): void {
  this.rotation = 0;
  this.resetZoom();
}

  resetZoom(): void { this.setZoom(100); }

  private setZoom(zoom: number): void {
    this.zoom = Math.round(Math.min(this.zoomMax, Math.max(this.zoomMin, zoom)));
    this.setPan(this.panX, this.panY);
    this.cdr.markForCheck();
  }

  /** Moves a zoomed picture, but never further than its edge. */
  private setPan(x: number, y: number): void {
    const box  = this.viewport.nativeElement;
    const room = Math.max(0, this.zoom / 100 - 1) / 2;
    const limit = (value: number, max: number) => Math.min(max, Math.max(-max, value));
    this.panX = limit(x, box.clientWidth * room);
    this.panY = limit(y, box.clientHeight * room);
  }


  onPdfLoaded(pdf: any): void {
  this.totalPages = pdf.numPages;
  this.cdr.markForCheck();
}

goToFirstPage(): void  { this.currentPage = 1; }
goToLastPage(): void   { this.currentPage = this.totalPages; }
goToPrevPage(): void   { if (this.currentPage > 1) this.currentPage--; }
goToNextPage(): void   { if (this.currentPage < this.totalPages) this.currentPage++; }

openPageSheet(): void {
  this.pageInput = this.currentPage;
  this.sheet = 'page';
}

goToPage(page: number | null = this.pageInput): void {
  if (page) this.currentPage = Math.min(this.totalPages, Math.max(1, Math.round(page)));
  this.sheet = null;
}

get canGoPrev(): boolean { return this.currentPage > 1; }
get canGoNext(): boolean { return this.currentPage < this.totalPages; }

  // ── Finger gestures: pinch to zoom, swipe to turn the page, drag a zoomed picture ──

  ngAfterViewInit(): void {
    const el = this.viewport.nativeElement;
    // Outside Angular, so scrolling does not run change detection on every move
    this.zone.runOutsideAngular(() => {
      el.addEventListener('touchstart', this.onTouchStart, { passive: true });
      el.addEventListener('touchmove', this.onTouchMove, { passive: false });
      el.addEventListener('touchend', this.onTouchEnd, { passive: true });
      el.addEventListener('touchcancel', this.onTouchCancel, { passive: true });
    });
  }

  /** The element that holds the page or the picture. */
  private get content(): HTMLElement | null {
    return this.viewport.nativeElement.querySelector(this.isPdf ? '.pdfViewer' : '.preview-modal__image');
  }

  private get scroller(): HTMLElement | null {
    return this.viewport.nativeElement.querySelector('.ng2-pdf-viewer-container');
  }

  /** The whole width of the page is visible, so there is nothing to scroll sideways. */
  private get fitsWidth(): boolean {
    const scroller = this.scroller;
    return !!scroller && scroller.scrollWidth <= scroller.clientWidth + 1;
  }

  private readonly onTouchStart = (e: TouchEvent): void => {
    if (!this.canTransform || !this.content) return;
    const [a, b] = [e.touches[0], e.touches[1]];
    if (e.touches.length > 2) return;
    const box = this.viewport.nativeElement.getBoundingClientRect();
    this.touch = {
      x: (b ? (a.clientX + b.clientX) / 2 : a.clientX) - box.left,
      y: (b ? (a.clientY + b.clientY) / 2 : a.clientY) - box.top,
      panX: this.panX,
      panY: this.panY,
      distance: b ? Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY) : 0,
      ratio: 1,
    };
  };

  private readonly onTouchMove = (e: TouchEvent): void => {
    const start = this.touch;
    const content = this.content;
    if (!start || !content) return;

    if (start.distance && e.touches.length === 2) {
      if (e.cancelable) e.preventDefault();
      const [a, b] = [e.touches[0], e.touches[1]];
      const ratio = Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY) / start.distance;
      start.ratio = Math.min(this.zoomMax / this.zoom, Math.max(this.zoomMin / this.zoom, ratio));
      if (this.isPdf) {
        // Only stretched for now. The page is drawn again, sharp, when the fingers are lifted.
        const box = content.getBoundingClientRect();
        const view = this.viewport.nativeElement.getBoundingClientRect();
        if (!content.style.transform)
          content.style.transformOrigin = `${view.left + start.x - box.left}px ${view.top + start.y - box.top}px`;
        content.style.transform = `scale(${start.ratio})`;
      } else {
        content.style.transform = this.transformOf(this.panX, this.panY, this.zoom * start.ratio);
      }
    } else if (this.isImage && !start.distance && this.zoom > 100) {
      if (e.cancelable) e.preventDefault();
      const box = this.viewport.nativeElement.getBoundingClientRect();
      this.setPan(start.panX + e.touches[0].clientX - box.left - start.x,
                  start.panY + e.touches[0].clientY - box.top - start.y);
      content.style.transform = this.mediaTransform;
    } else if (this.fitsWidth && !start.distance) {
      // A swipe turns the page. Without this the browser may go back in its history instead.
      const box = this.viewport.nativeElement.getBoundingClientRect();
      const dx = Math.abs(e.touches[0].clientX - box.left - start.x);
      const dy = Math.abs(e.touches[0].clientY - box.top - start.y);
      if (dx > dy && e.cancelable) e.preventDefault();
    }
  };

  private readonly onTouchEnd = (e: TouchEvent): void => {
    const start = this.touch;
    this.touch = null;
    if (!start) return;
    if (start.distance) {
      this.zone.run(() => this.zoomTo(this.zoom * start.ratio, start.x, start.y));
      return;
    }
    if (!this.fitsWidth) return;
    const box = this.viewport.nativeElement.getBoundingClientRect();
    const dx = e.changedTouches[0].clientX - box.left - start.x;
    const dy = e.changedTouches[0].clientY - box.top - start.y;
    if (Math.abs(dx) < 60 || Math.abs(dx) < 2 * Math.abs(dy)) return;
    this.zone.run(() => {
      dx < 0 ? this.goToNextPage() : this.goToPrevPage();
      this.cdr.markForCheck();
    });
  };

  private readonly onTouchCancel = (): void => {
    const pinched = this.touch?.distance;
    this.touch = null;
    if (pinched && this.isPdf && this.content) this.content.style.transform = '';
  };

  /** Zooms and keeps the given spot (by default the middle of the preview) where it was. */
  private zoomTo(zoom: number, x = this.viewport.nativeElement.clientWidth / 2, y = this.viewport.nativeElement.clientHeight / 2): void {
    const scroller = this.scroller;
    const left = scroller?.scrollLeft ?? 0;
    const top  = scroller?.scrollTop ?? 0;
    const before = this.zoom;
    this.setZoom(zoom);
    if (!this.isPdf || !scroller) return;

    const factor = this.zoom / before;
    requestAnimationFrame(() => requestAnimationFrame(() => {
      if (this.content) this.content.style.transform = '';
      scroller.scrollLeft = (left + x) * factor - x;
      scroller.scrollTop  = (top + y) * factor - y;
    }));
  }

  // ── Rotation ──────────────────────────────────────────────────────────────

  rotateLeft(): void  { this.rotation = (this.rotation - 90 + 360) % 360; this.cdr.markForCheck(); }
  rotateRight(): void { this.rotation = (this.rotation + 90) % 360;       this.cdr.markForCheck(); }

  // ── Fullscreen ────────────────────────────────────────────────────────────

  toggleFullscreen(): void {
    if (!document.fullscreenElement) {
      document.documentElement.requestFullscreen().then(() => {
        this.isFullscreen = true;
        this.cdr.markForCheck();
      }).catch(() => {});
    } else {
      this.exitFullscreen();
    }
  }

  private exitFullscreen(): void {
    if (document.fullscreenElement) {
      document.exitFullscreen().then(() => {
        this.isFullscreen = false;
        this.cdr.markForCheck();
      }).catch(() => {});
    }
  }

  // ── Print ─────────────────────────────────────────────────────────────────

  printFile(): void {
    if (!this.objectUrl) return;
    const win = window.open(this.objectUrl);
    win?.addEventListener('load', () => win.print(), { once: true });
  }

  // ── Misc ──────────────────────────────────────────────────────────────────

  onDownload(): void { this.download.emit(this.file); }

  get mediaTransform(): string {
    return this.transformOf(this.panX, this.panY, this.zoom);
  }

  private transformOf(x: number, y: number, zoom: number): string {
    return `translate(${x}px, ${y}px) rotate(${this.rotation}deg) scale(${zoom / 100})`;
  }
}
