import { Injectable } from '@angular/core';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { AuthService } from '../core/services/auth.service';
import { CategoryService } from '../core/services/categories.service';
import { AddeditCategoryComponent } from '../features/categories/addedit-category/addedit-category.component';
import { AppSettingsComponent } from '../features/settings/pages/app-settings/app-settings.component';
import { UserProfileComponent } from '../features/users/pages/user-profile/user-profile.component';

/** The dialogs reachable from both the sidebar and the mobile menu. */
@Injectable({ providedIn: 'root' })
export class AccountActionsService {

  constructor(
    private modalService: NgbModal,
    private categoryService: CategoryService,
    private authService: AuthService,
  ) {}

  openProfile(): void {
    this.modalService.open(UserProfileComponent, {
      size: 'md', centered: true, scrollable: true, backdrop: 'static', keyboard: false,
    });
  }

  openSettings(): void {
    this.modalService.open(AppSettingsComponent, {
      size: 'lg', centered: true, scrollable: true, backdrop: 'static',
    });
  }

  openCategory(categoryId?: number, parentId?: number): void {
    const ref = this.modalService.open(AddeditCategoryComponent, {
      size: 'md', centered: true, backdrop: 'static',
    });
    ref.componentInstance.categoryId = categoryId;
    ref.componentInstance.presetParentId = parentId;

    ref.result.then(
      saved => { if (saved) this.categoryService.notifyCategoriesChanged(); },
      () => { /* dismissed */ },
    );
  }

  logout(): void {
    this.authService.logout();
  }
}
