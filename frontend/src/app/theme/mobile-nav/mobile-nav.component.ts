import { Component, OnDestroy, OnInit } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { Subject, filter, takeUntil } from 'rxjs';
import { MENU, MenuItem } from '../../core/models/menuitems';
import { AuthService } from '../../core/services/auth.service';
import { PermissionsService } from '../../core/services/permissions.service';
import { AccountActionsService } from '../account-actions.service';

/** Entries of the sidebar that already have their own place in the bottom bar. */
const IN_BAR = ['home', 'myfiles', 'app-categories'];

@Component({
  selector: 'app-mobile-nav',
  standalone: false,
  templateUrl: './mobile-nav.component.html',
})
export class MobileNavComponent implements OnInit, OnDestroy {
  menuOpen = false;
  path = '';
  userName = '';
  userEmail = '';

  readonly shortcuts: MenuItem[] = MENU.filter(m => !m.isTitle && !IN_BAR.includes(m.key!));

  private readonly destroy$ = new Subject<void>();

  constructor(
    public readonly actions: AccountActionsService,
    private readonly router: Router,
    private readonly auth: AuthService,
    private readonly perms: PermissionsService,
  ) {}

  ngOnInit(): void {
    this.path = this.router.url.split('?')[0];
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd), takeUntil(this.destroy$))
      .subscribe(() => {
        this.path = this.router.url.split('?')[0];
        this.menuOpen = false;
      });

    this.auth.getUserDetails().pipe(takeUntil(this.destroy$)).subscribe(user => {
      this.userName = user?.displayName || user?.email || 'My Account';
      this.userEmail = user?.displayName ? user.email : '';
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  can(policy?: string): boolean {
    return !policy || this.perms.policy(policy);
  }

  /** The category that is open right now, so a scan or upload goes there by default. */
  private get currentCategoryId(): string | null {
    return this.path.match(/^\/files\/category\/(\d+)/)?.[1] ?? null;
  }

  scan(): void {
    this.router.navigate(['/scan'], { queryParams: { categoryId: this.currentCategoryId } });
  }

  /** The files page opens the upload dialog when it sees ?action=upload. */
  upload(): void {
    const target = this.path.startsWith('/files') ? [this.path] : ['/files'];
    this.router.navigate(target, { queryParams: { action: 'upload' } });
  }

  open(item: MenuItem): void {
    this.menuOpen = false;
    if (item.key === 'app-category-new') {
      this.actions.openCategory();
    } else {
      this.router.navigate([item.link], { queryParams: item.queryParams });
    }
  }

  run(action: () => void): void {
    this.menuOpen = false;
    action();
  }
}
