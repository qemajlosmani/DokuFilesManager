import { Component, OnDestroy, OnInit } from '@angular/core';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { Subject, takeUntil } from 'rxjs';
import { LayoutService } from '../core/services/layout.service';
import { ThemeService } from './theme.service';
import { SIDEBAR_SIZE_TYPES } from './theme.model';

@Component({
  selector: 'app-theme',
  standalone: false,
  templateUrl: './theme.component.html',
  styleUrl: './theme.component.scss'
})
export class ThemeComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();

  constructor(
    public readonly layout: LayoutService,
    private readonly themeService: ThemeService,
    private readonly modalService: NgbModal,
  ) {}

  ngOnInit(): void {
    const html = document.documentElement;

    this.themeService.layoutTheme$.pipe(takeUntil(this.destroy$))
      .subscribe(theme => html.setAttribute('data-bs-theme', theme));
    this.themeService.topbarColor$.pipe(takeUntil(this.destroy$))
      .subscribe(color => html.setAttribute('data-topbar-color', color));
    this.themeService.sidebarSize$.pipe(takeUntil(this.destroy$))
      .subscribe(size => html.setAttribute('data-menu-size', size));
    html.setAttribute('data-menu-color', 'light');

    this.layout.isMobile$.pipe(takeUntil(this.destroy$)).subscribe(isMobile =>
      this.themeService.changeSidebarSize(isMobile ? SIDEBAR_SIZE_TYPES.HIDDEN : SIDEBAR_SIZE_TYPES.DEFAULT));
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    // The session ended while a dialog was open: do not leave it over the login page.
    this.modalService.dismissAll();
  }
}
