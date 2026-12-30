import { AfterViewInit, Component, ElementRef, EventEmitter, HostListener, Input, OnDestroy, Output, ViewChild } from '@angular/core';

/** A panel that slides up from the bottom edge, for menus and pickers on phones. */
@Component({
  selector: 'app-bottom-sheet',
  standalone: false,
  template: `
    <div class="app-sheet-backdrop" (click)="closed.emit()"></div>
    <div class="app-sheet" #panel role="dialog" aria-modal="true" [attr.aria-label]="title" tabindex="-1">
      <div class="app-sheet-header">
        <div class="app-sheet-title text-truncate">{{ title }}</div>
        <button type="button" class="app-sheet-close" (click)="closed.emit()" aria-label="Close">
          <lucide-icon name="x" size="20" strokeWidth="2"></lucide-icon>
        </button>
      </div>
      <div class="app-sheet-body"><ng-content></ng-content></div>
    </div>
  `,
})
export class BottomSheetComponent implements AfterViewInit, OnDestroy {
  @Input() title = '';
  @Output() closed = new EventEmitter<void>();

  @ViewChild('panel') private panel!: ElementRef<HTMLElement>;
  private readonly previousFocus = document.activeElement as HTMLElement | null;

  ngAfterViewInit(): void {
    this.panel.nativeElement.focus({ preventScroll: true });
  }

  ngOnDestroy(): void {
    this.previousFocus?.focus?.({ preventScroll: true });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.closed.emit();
  }
}
