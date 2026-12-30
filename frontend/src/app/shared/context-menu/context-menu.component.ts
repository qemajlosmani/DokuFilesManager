import { Component, EventEmitter, HostListener, Input, Output } from '@angular/core';

export interface ContextMenuAction {
  label: string;
  icon: string;
  danger?: boolean;
  action: string;
}

@Component({
  selector: 'app-context-menu',
  standalone: false,
  templateUrl: './context-menu.component.html',
  styleUrl: './context-menu.component.scss',
})
export class ContextMenuComponent {

visible = false;
  x = 0;
  y = 0;

  /** Payload passed back with every action so the parent knows the target. */
  @Input() contextData: any = null;

  @Output() actionSelected = new EventEmitter<{ action: string; data: any }>();

  readonly actions: ContextMenuAction[] = [
    { label: 'Edit',   icon: 'pencil', action: 'edit' },
    { label: 'Delete', icon: 'trash-2', danger: true, action: 'delete' },
  ];

  /**
   * Called by the parent to show the menu at the cursor position.
   */
  show(event: MouseEvent, data: any): void {
    event.preventDefault();
    event.stopPropagation();

    this.contextData = data;
    this.x = event.clientX;
    this.y = event.clientY;
    this.visible = true;

    // Clamp to viewport so the menu never overflows the right/bottom edge
    setTimeout(() => this.clampToViewport());
  }

  hide(): void {
    this.visible = false;
  }

  select(action: ContextMenuAction): void {
    this.actionSelected.emit({ action: action.action, data: this.contextData });
    this.hide();
  }

  // Close on any left-click anywhere in the document
  @HostListener('document:click')
  onDocumentClick(): void {
    this.hide();
  }

  // Close on Escape key
  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.hide();
  }

  private clampToViewport(): void {
    const menu = document.querySelector('.ctx-menu') as HTMLElement;
    if (!menu) return;

    const menuWidth = menu.offsetWidth;
    const menuHeight = menu.offsetHeight;
    const vw = window.innerWidth;
    const vh = window.innerHeight;

    if (this.x + menuWidth > vw) this.x = vw - menuWidth - 8;
    if (this.y + menuHeight > vh) this.y = vh - menuHeight - 8;
  }
}
