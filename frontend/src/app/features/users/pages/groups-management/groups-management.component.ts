import { PermissionsService } from '../../../../core/services/permissions.service';
import { ChangeDetectorRef, Component, NgZone, TemplateRef, ViewChild } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { NgbModalRef, NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { forkJoin, Subject, takeUntil } from 'rxjs';
import { CategoryAccessItem, PermissionAction, PermissionGroup, PermissionTask, SetPermissionItem } from '../../models/groupmanagement.model';
import { GroupsManagementService } from '../../services/groupmanagement.service';
import { AlertService } from '../../../../shared/alert/alert.service';

interface WorkingTask extends PermissionTask {
  canCreate: boolean;
  canRead: boolean;
  canUpdate: boolean;
  canDelete: boolean;
}

interface CategoryGroup {
  category: string;
  tasks: WorkingTask[];
  collapsed: boolean;
}

@Component({
  selector: 'app-groups-management',
  standalone: false,
  templateUrl: './groups-management.component.html',
  styleUrl: './groups-management.component.scss',
})
export class GroupsManagementComponent {
      // ── Modal template refs ───────────────────────────────────────────────────
  @ViewChild('createModal')      private createModalRef!:      TemplateRef<any>;
  @ViewChild('editModal')        private editModalRef!:        TemplateRef<any>;
  @ViewChild('deleteModal')      private deleteModalRef!:      TemplateRef<any>;
  @ViewChild('permissionsModal') private permissionsModalRef!: TemplateRef<any>;

  private activeModal?: NgbModalRef;

  // ── Data ──────────────────────────────────────────────────────────────────
  groups: PermissionGroup[] = [];

  // ── UI state ──────────────────────────────────────────────────────────────
  loading       = false;
  actionLoading = false;
  permsLoading  = false;

  // ── Pagination ────────────────────────────────────────────────────────────
  readonly pageSize   = 20;
  nextCursor?:     string;
  previousCursor?: string;
  totalCount       = 0;
  currentPage      = 1;
  private currentCursor?:    string;
  private currentDirection = 'Next';
  private readonly destroy$ = new Subject<void>();

  // ── Selected group ────────────────────────────────────────────────────────
  selectedGroup?: PermissionGroup;

  // ── Permissions modal state ───────────────────────────────────────────────
  /** Which tab is active in the permissions modal */
  activePermTab: 'resources' | 'categories' = 'resources';

  /** Resource permission matrix grouped by category */
  categoryGroups: CategoryGroup[] = [];

  /** Category-level access toggles */
  categoryAccess: CategoryAccessItem[] = [];
  categoryAccessLoading = false;

  // ── Forms ─────────────────────────────────────────────────────────────────
  createForm: FormGroup;
  editForm:   FormGroup;

  constructor(
    private fb:           FormBuilder,
    private cdr:          ChangeDetectorRef,
    private ngZone:       NgZone,
    private modalService: NgbModal,
    private groupService: GroupsManagementService,
    private alert:        AlertService,
    private perms:        PermissionsService
  ) {
    this.createForm = this.fb.group({
      name:        ['', [Validators.required, Validators.maxLength(50)]],
      description: ['', Validators.maxLength(200)]
    });

    this.editForm = this.fb.group({
      name:        ['', [Validators.required, Validators.maxLength(50)]],
      description: ['', Validators.maxLength(200)],
      isActive:    [true]
    });
  }

  can(policy: string): boolean {
    return this.perms.policy(policy);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.loadGroups();
  }

  ngOnDestroy(): void {
    this.activeModal?.dismiss();
    this.destroy$.next();
    this.destroy$.complete();
  }

  // ── Data loading ──────────────────────────────────────────────────────────

  loadGroups(): void {
    this.loading = true;
    this.groupService.getGroups({
      pageSize:  this.pageSize,
      cursor:    this.currentCursor,
      direction: this.currentDirection
    }).subscribe({
      next: result => {
        this.groups         = result.data;
        this.nextCursor     = result.nextCursor;
        this.previousCursor = result.previousCursor;
        this.totalCount     = result.totalCount;
        this.loading        = false;
        this.cdr.detectChanges();
      },
      error: err => {
        this.alert.error(err?.error?.message ?? 'Failed to load groups.', { autoClose: true, keepAfterRouteChange: true });
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  // ── Pagination ────────────────────────────────────────────────────────────

  nextPage(): void {
    if (!this.nextCursor) return;
    this.currentCursor    = this.nextCursor;
    this.currentDirection = 'Next';
    this.currentPage++;
    this.loadGroups();
  }

  prevPage(): void {
    if (!this.previousCursor) return;
    this.currentCursor    = this.previousCursor;
    this.currentDirection = 'Previous';
    this.currentPage--;
    this.loadGroups();
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────

  private openModal(ref: TemplateRef<any>, size: 'sm' | 'md' | 'lg' | 'xl' = 'md'): void {
    this.activeModal = this.modalService.open(ref, { centered: true, scrollable: true, size });
    this.activeModal.hidden.pipe(takeUntil(this.destroy$)).subscribe(() => {
      this.selectedGroup        = undefined;
      this.actionLoading        = false;
      this.permsLoading         = false;
      this.categoryAccessLoading = false;
      this.categoryGroups       = [];
      this.categoryAccess       = [];
      this.activePermTab        = 'resources';
    });
  }

  closeModal(): void {
    this.activeModal?.close();
  }

  // ── Create ────────────────────────────────────────────────────────────────

  openCreateModal(): void {
    this.createForm.reset();
    this.openModal(this.createModalRef);
  }

submitCreate(): void {
  if (this.createForm.invalid) { this.createForm.markAllAsTouched(); return; }
  this.actionLoading = true;

  this.groupService.createGroup(this.createForm.value).subscribe({
    next: () => {
      this.alert.success('Group created successfully.', { autoClose: true, keepAfterRouteChange: true });
      this.closeModal();
      this.loadGroups();
    },
error: err => {
  this.actionLoading = false;
  const msg = err?.userMessage ?? err?.error?.message ?? err?.error?.title ?? 'Failed to create group.';
  this.alert.error(msg, { autoClose: true, keepAfterRouteChange: true });
  Promise.resolve().then(() => this.cdr.detectChanges());
}
  });
}

  // ── Edit ──────────────────────────────────────────────────────────────────

  openEditModal(group: PermissionGroup): void {
    this.selectedGroup = group;
    this.editForm.patchValue({ name: group.name, description: group.description ?? '', isActive: group.isActive });
    this.openModal(this.editModalRef);
  }

submitEdit(): void {
  if (!this.selectedGroup || this.editForm.invalid) { this.editForm.markAllAsTouched(); return; }
  this.actionLoading = true;

  this.groupService.updateGroup(this.selectedGroup.userGroupId, this.editForm.value).subscribe({
    next: () => {
      this.alert.success('Group updated successfully.', { autoClose: true, keepAfterRouteChange: true });
      this.closeModal();
      this.loadGroups();
    },
error: err => {
  this.actionLoading = false;
  const msg = err?.userMessage ?? err?.error?.message ?? err?.error?.title ?? 'Failed to update group.';
  this.alert.error(msg, { autoClose: true, keepAfterRouteChange: true });
  Promise.resolve().then(() => this.cdr.detectChanges());
}
  });
}

  // ── Delete ────────────────────────────────────────────────────────────────

  openDeleteModal(group: PermissionGroup): void {
    this.selectedGroup = group;
    this.openModal(this.deleteModalRef, 'sm');
  }

  confirmDelete(): void {
    if (!this.selectedGroup) return;
    this.actionLoading = true;

    this.groupService.deleteGroup(this.selectedGroup.userGroupId).subscribe({
      next: () => {
        this.alert.success('Group deleted successfully.', { autoClose: true, keepAfterRouteChange: true });
        this.closeModal();
        this.loadGroups();
      },
error: err => {
  this.actionLoading = false;
  const msg = err?.userMessage ?? err?.error?.message ?? err?.error?.title ?? 'Failed to delete group.';
  this.alert.error(msg, { autoClose: true, keepAfterRouteChange: true });
  Promise.resolve().then(() => this.cdr.detectChanges());
}
    });
  }

  // ── Permissions modal ─────────────────────────────────────────────────────

  openPermissionsModal(group: PermissionGroup): void {
    this.selectedGroup        = group;
    this.categoryGroups       = [];
    this.categoryAccess       = [];
    this.activePermTab        = 'resources';
    this.openModal(this.permissionsModalRef, 'xl');

    // Load both resource permissions and category access in parallel
    this.permsLoading         = true;
    this.categoryAccessLoading = true;

this.groupService.getGroupPermissions(group.userGroupId).subscribe({
  next: response => {
    try {
      const raw = response as any;
      const tasks: PermissionTask[] = raw.tasks ?? raw.permissions ?? raw.permissionTasks ?? [];
      this.categoryGroups = this.buildCategoryGroups(tasks);
    } catch {
      this.alert.error('Could not parse permissions response.', { autoClose: true, keepAfterRouteChange: true });
    }
    this.permsLoading = false;
    Promise.resolve().then(() => this.cdr.detectChanges());
  },
  error: err => {
    this.alert.error(err?.error?.message ?? 'Failed to load permissions.', { autoClose: true, keepAfterRouteChange: true });
    this.permsLoading = false;
    Promise.resolve().then(() => this.cdr.detectChanges());
  }
});

this.groupService.getCategoryPermissions(group.userGroupId).subscribe({
  next: items => {
    this.categoryAccess        = items;
    this.categoryAccessLoading = false;
    Promise.resolve().then(() => this.cdr.detectChanges());
  },
  error: () => {
    this.categoryAccessLoading = false;
    Promise.resolve().then(() => this.cdr.detectChanges());
  }
});
  }

  // ── Permission matrix helpers ─────────────────────────────────────────────

private buildCategoryGroups(tasks: PermissionTask[]): CategoryGroup[] {
  if (!tasks?.length) return [];
  const map = new Map<string, WorkingTask[]>();
  for (const t of tasks) {
    const copy: WorkingTask = { ...t };
    if (!map.has(t.category)) map.set(t.category, []);
    map.get(t.category)!.push(copy);
  }
  return Array.from(map.entries()).map(([category, tasks]) => ({
    category,
    tasks,
    collapsed: false
  }));
}

toggleCategoryCollapse(group: CategoryGroup): void {
  group.collapsed = !group.collapsed;
}

isCategoryPartiallyGranted(group: CategoryGroup): boolean {
  if (this.isCategoryFullyGranted(group)) return false;
  return group.tasks.some(t => t.canCreate || t.canRead || t.canUpdate || t.canDelete);
}

getGrantedCount(group: CategoryGroup): number {
  return group.tasks.reduce((sum, t) =>
    sum + [t.canCreate, t.canRead, t.canUpdate, t.canDelete].filter(Boolean).length, 0);
}

  isCategoryFullyGranted(group: CategoryGroup): boolean {
    return group.tasks.every(t => t.canCreate && t.canRead && t.canUpdate && t.canDelete);
  }

  toggleCategory(group: CategoryGroup, checked: boolean): void {
    for (const t of group.tasks) {
      t.canCreate = t.canRead = t.canUpdate = t.canDelete = checked;
    }
  }

  toggleTaskAll(task: WorkingTask, checked: boolean): void {
    task.canCreate = task.canRead = task.canUpdate = task.canDelete = checked;
  }

  isTaskFullyGranted(task: WorkingTask): boolean {
    return task.canCreate && task.canRead && task.canUpdate && task.canDelete;
  }

  isTaskPartiallyGranted(task: WorkingTask): boolean {
    const count = [task.canCreate, task.canRead, task.canUpdate, task.canDelete].filter(Boolean).length;
    return count > 0 && count < 4;
  }

  // ── Category access helpers ───────────────────────────────────────────────

  get accessibleCategoryCount(): number {
    return this.categoryAccess.filter(c => c.hasAccess).length;
  }

  toggleAllCategories(checked: boolean): void {
    this.categoryAccess.forEach(c => c.hasAccess = checked);
  }

  get allCategoriesGranted(): boolean {
    return this.categoryAccess.length > 0 && this.categoryAccess.every(c => c.hasAccess);
  }

  // ── Save (both tabs at once) ──────────────────────────────────────────────

  savePermissions(): void {
    if (!this.selectedGroup) return;
    this.actionLoading = true;

    const resourceItems = this.buildPermissionItems();
    const categoryIds   = this.categoryAccess.filter(c => c.hasAccess).map(c => c.categoryId);

    forkJoin({
      resources:  this.groupService.setGroupPermissions(this.selectedGroup.userGroupId, { permissions: resourceItems }),
      categories: this.groupService.setCategoryPermissions(this.selectedGroup.userGroupId, { accessibleCategoryIds: categoryIds })
    }).subscribe({
      next: () => {
        this.actionLoading = false;
        this.alert.success('Permissions saved successfully.', { autoClose: true, keepAfterRouteChange: true });
        this.closeModal();
      },
      error: err => {
        this.actionLoading = false;
        this.cdr.detectChanges();
        this.alert.error(err?.error?.message ?? 'Failed to save permissions.', { autoClose: true, keepAfterRouteChange: true });
      }
    });
  }

  private buildPermissionItems(): SetPermissionItem[] {
    const items: SetPermissionItem[] = [];
    for (const cat of this.categoryGroups) {
      for (const task of cat.tasks) {
        if (task.canCreate) items.push({ resourceCode: task.taskName, action: PermissionAction.Create });
        if (task.canRead)   items.push({ resourceCode: task.taskName, action: PermissionAction.Read });
        if (task.canUpdate) items.push({ resourceCode: task.taskName, action: PermissionAction.Update });
        if (task.canDelete) items.push({ resourceCode: task.taskName, action: PermissionAction.Delete });
      }
    }
    return items;
  }
}
