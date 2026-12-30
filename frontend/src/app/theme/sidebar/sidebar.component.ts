import {
  AfterViewInit,
  Component,
  OnDestroy,
  OnInit,
  ViewChild,
} from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { Subject, filter, takeUntil } from 'rxjs';
import { NgbModal, NgbCollapse } from '@ng-bootstrap/ng-bootstrap';
import { MENU, MenuItem } from '../../core/models/menuitems';
import { findAllParentMenu } from '../menu-utils';
import { AuthService } from '../../core/services/auth.service';
import { CategoryService } from '../../core/services/categories.service';
import { CategoryListItem } from '../../core/models/categories.model';

import { AlertService } from '../../shared/alert/alert.service';
import { PermissionsService } from '../../core/services/permissions.service';
import { AccountActionsService } from '../account-actions.service';
import { ContextMenuComponent } from '../../shared/context-menu/context-menu.component';
import { ConfirmcategoryDeleteComponent } from '../../features/categories/confirmcategory-delete/confirmcategory-delete.component';


@Component({
  selector: 'app-sidebar',
  standalone: false,
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
})
export class SidebarComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('contextMenu') contextMenu!: ContextMenuComponent;

  menuItems: MenuItem[] = [];
  activeMenuItems: string[] = [];

  /** Display name shown in the footer (e.g. "Jane Doe") */
  userName: string = '';
  /** Two-letter initials derived from the display name (e.g. "JD") */
  userInitials: string = '';
  /** Email shown as a subtitle in the footer */
  userEmail: string = '';

  /** Current address, including the query string. */
  currentUrl = '/';

  private readonly destroy$ = new Subject<void>();

  constructor(
    public readonly actions: AccountActionsService,
    private router: Router,
    private authService: AuthService,
    private modalService: NgbModal,
    private categoryService: CategoryService,
    private perms: PermissionsService,
    private alert: AlertService,
  ) {}

  ngOnInit(): void {
    this.currentUrl = this.router.url;

    this.router.events
      .pipe(filter(event => event instanceof NavigationEnd), takeUntil(this.destroy$))
      .subscribe(() => {
        this.currentUrl = this.router.url;
        this._activateMenu();
        setTimeout(() => this.scrollToActive(), 200);
      });

    // The menu depends on the user's rights, so build it again when they arrive.
    this.perms.isReady().pipe(takeUntil(this.destroy$)).subscribe(() => {
      this.initMenu();
      this.loadCategories();
    });

    this.categoryService.categoriesChanged$
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => this.loadCategories());

    // ── Subscribe to user details reactively so the footer updates
    // immediately after login as well as on page reload from storage.
    this.authService.getUserDetails().pipe(takeUntil(this.destroy$)).subscribe(details => {
      this.userName     = details?.displayName || details?.email || '';
      this.userEmail    = details?.email ?? '';
      this.userInitials = this.buildInitials(this.userName);
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  can(policy: string): boolean {
    return this.perms.policy(policy);
  }

  // ── Helpers ────────────────────────────────────────────────────────────────

  /** Build up-to-2-letter initials from a display name or email address. */
  buildInitials(value: string): string {
    if (!value) return '';

    // If it looks like an email address, use first letter only
    if (value.includes('@')) {
      return value.charAt(0).toUpperCase();
    }

    // Otherwise split on whitespace and take first letter of each word (max 2)
    return value
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map(w => w.charAt(0).toUpperCase())
      .join('');
  }

  initMenu(): void {
    const allowed: MenuItem[] = JSON.parse(JSON.stringify(MENU))
      .filter((item: MenuItem) => !item.policy || this.perms.policy(item.policy));

    // A heading without any entry below it is left out.
    this.menuItems = allowed.filter((item, i) =>
      !item.isTitle || (i + 1 < allowed.length && !allowed[i + 1].isTitle));
  }

  loadCategories(): void {
    this.categoryService.getFlatList().subscribe({
      next: (categories: CategoryListItem[]) => {
        const rootCategories = categories.filter((c) => c.parentId === null);

        const categoryMenuItems: MenuItem[] = rootCategories.map((c) => ({
          key: `category-${c.categoryId}`,
          label: c.name,
          link: `/files/category/${c.categoryId}`,
          parentKey: 'app-categories',
          state: { categoryId: c.categoryId },
        }));

        const categoriesMenu = this.menuItems.find(
          (m) => m.key === 'app-categories',
        );
        if (categoriesMenu) {
          categoriesMenu.subMenu = categoryMenuItems;

          if (
            this.currentUrl.startsWith('/files/category') ||
            this.currentUrl.startsWith('/categories')
          ) {
            categoriesMenu.collapsed = false;
          }
        }

        setTimeout(() => {
          this._activateMenu();
          this.scrollToActive();
        }, 0);
      },
      error: (err) => {
        console.warn('Could not load categories for sidebar:', err);
      },
    });
  }

  handleAction(key?: string): void {
    if (key === 'app-category-new') {
      this.actions.openCategory();
    }
  }

  onCategoryRightClick(event: MouseEvent, menuItem: MenuItem): void {
    if (!this.can('categories.Update') && !this.can('categories.Delete')) return;

    const categoryId = menuItem.state?.categoryId;
    if (!categoryId) return;

    this.contextMenu.show(event, {
      categoryId,
      categoryName: menuItem.label,
    });
  }

  onContextAction(event: { action: string; data: any }): void {
    const { action, data } = event;

    if (action === 'edit') {
      this.actions.openCategory(data.categoryId);
    }

    if (action === 'delete') {
      this.confirmDeleteCategory(data.categoryId, data.categoryName);
    }
  }

  confirmDeleteCategory(categoryId: number, categoryName: string): void {
    const ref = this.modalService.open(ConfirmcategoryDeleteComponent, {
      size: 'md',
      centered: true,
    });

    ref.componentInstance.categoryName = categoryName;

    ref.result.then(
      (confirmed) => {
        if (confirmed) this.deleteCategory(categoryId);
      },
      () => {},
    );
  }

  private deleteCategory(categoryId: number): void {
    this.categoryService.delete(categoryId).subscribe({
      next: () => {
        if (this.currentUrl.split('?')[0] === `/files/category/${categoryId}`) {
          this.router.navigate(['/files']);
        }
        this.categoryService.notifyCategoriesChanged();
      },
      error: (err) => this.alert.error(
        err?.error?.message ?? 'Could not delete category. Make sure it is empty.',
        { autoClose: true }
      ),
    });
  }

  ngAfterViewInit(): void {
    setTimeout(() => this._activateMenu());
    setTimeout(() => this.scrollToActive(), 200);
  }

  scrollToActive(): void {
    const activatedItem = document.querySelector('.nav-item li a.active');
    if (activatedItem) {
      const simplebarContent = document.querySelector(
        '.main-nav .simplebar-content-wrapper',
      );
      if (simplebarContent) {
        const activatedItemRect = activatedItem.getBoundingClientRect();
        const simplebarContentRect = simplebarContent.getBoundingClientRect();
        const activatedItemOffsetTop =
          activatedItemRect.top + simplebarContent.scrollTop;
        const centerOffset =
          activatedItemOffsetTop -
          simplebarContentRect.top -
          simplebarContent.clientHeight / 2 +
          activatedItemRect.height / 2;
        this.scrollTo(simplebarContent, centerOffset, 600);
      }
    }
  }

  easeInOutQuad(t: number, b: number, c: number, d: number): number {
    t /= d / 2;
    if (t < 1) return (c / 2) * t * t + b;
    t--;
    return (-c / 2) * (t * (t - 2) - 1) + b;
  }

  scrollTo(element: Element, to: number, duration: number): void {
    const start = element.scrollTop;
    const change = to - start;
    const increment = 20;
    let currentTime = 0;
    const animateScroll = () => {
      currentTime += increment;
      element.scrollTop = this.easeInOutQuad(
        currentTime,
        start,
        change,
        duration,
      );
      if (currentTime < duration) setTimeout(animateScroll, increment);
    };
    animateScroll();
  }

  private findMenuItemByURL(items: MenuItem[], url: string): MenuItem | null {
    const qIdx = url.indexOf('?');
    const currentPath = qIdx >= 0 ? url.slice(0, qIdx) : url;
    const currentSearch = qIdx >= 0 ? url.slice(qIdx) : '';

    for (const item of items) {
      if (item.link) {
        const itemSearch =
          item.queryParams && Object.keys(item.queryParams).length > 0
            ? '?' + new URLSearchParams(item.queryParams).toString()
            : '';

        if (currentPath === item.link && currentSearch === itemSearch) {
          return item;
        }
      }

      if (item.subMenu?.length) {
        const found = this.findMenuItemByURL(item.subMenu, url);
        if (found) return found;
      }
    }

    return null;
  }

  _activateMenu(): void {
    // Model-based match: works before the DOM renders (e.g. async category items)
    let activeMt = this.findMenuItemByURL(this.menuItems, this.currentUrl);

    // Fallback: strip query string and match path only
    // e.g. /files?search=qema → My Files (/files with no queryParams)
    if (!activeMt && this.currentUrl.includes('?')) {
      const pathOnly = this.currentUrl.split('?')[0];
      activeMt = this.findMenuItemByURL(this.menuItems, pathOnly);
    }

    if (!activeMt) {
      this.activeMenuItems = [];
      return;
    }

    const matchingObjs = [
      activeMt.key!,
      ...findAllParentMenu(this.menuItems, activeMt),
    ].filter((k): k is string => k !== undefined);

    this.activeMenuItems = matchingObjs;
    this.menuItems.forEach((menu: MenuItem) => {
      menu.collapsed = !matchingObjs.includes(menu.key!);
    });
  }

  hasSubmenu(menu: MenuItem): boolean {
    return (
      menu.isDynamic === true || (!!menu.subMenu && menu.subMenu.length > 0)
    );
  }

  toggleMenuItem(menuItem: MenuItem, collapse: NgbCollapse): void {
    collapse.toggle();
    if (!menuItem.collapsed) {
      const openMenuItems = [
        menuItem['key'],
        ...findAllParentMenu(this.menuItems, menuItem),
      ].filter((k): k is string => k !== undefined);

      this.menuItems.forEach((menu: MenuItem) => {
        if (!openMenuItems.includes(menu.key!)) {
          menu.collapsed = true;
        }
      });
    }
  }

  goHome(): void {
    this.router.navigate(['/']);
  }
}
