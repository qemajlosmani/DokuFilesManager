import { ChangeDetectorRef, Component, TemplateRef, ViewChild } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { Subject, debounceTime, takeUntil } from 'rxjs';
import { UserListItem, UpdateUserRequest, LockUserRequest } from '../../models/usermanagement.model';
import { UserManagementService } from '../../services/usermanagement.service';
import { NgbModalRef, NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { AlertService } from '../../../../shared/alert/alert.service';
import { PermissionsService } from '../../../../core/services/permissions.service';
import { PermissionGroup } from '../../models/groupmanagement.model';
import { GroupsManagementService } from '../../services/groupmanagement.service';

@Component({
  selector: 'app-users-management',
  standalone: false,
  templateUrl: './users-management.component.html',
  styleUrl: './users-management.component.scss',
})
export class UsersManagementComponent {
// ── Modal template refs ───────────────────────────────────────────────────
  @ViewChild('inviteModal')  private inviteModalRef!:  TemplateRef<any>;
  @ViewChild('editModal')    private editModalRef!:    TemplateRef<any>;
  @ViewChild('lockModal')    private lockModalRef!:    TemplateRef<any>;
  @ViewChild('deleteModal')  private deleteModalRef!:  TemplateRef<any>;
  @ViewChild('disableMfaModal') private disableMfaModalRef!: TemplateRef<any>;

  private activeModal?: NgbModalRef;

  // ── Data ──────────────────────────────────────────────────────────────────
  users:  UserListItem[]    = [];
  groups: PermissionGroup[] = [];

  readonly statusOptions = [
    { label: 'All Statuses', value: '' },
    { label: 'Active',       value: 'Active' },
    { label: 'Suspended',    value: 'Suspended' },
    { label: 'Deleted',      value: 'Deleted' },
  ];

  // ── UI state ──────────────────────────────────────────────────────────────
  loading       = false;
  actionLoading = false;

  // ── Pagination ────────────────────────────────────────────────────────────
  readonly pageSize   = 20;
  nextCursor?:     string;
  previousCursor?: string;
  totalCount       = 0;
  currentPage      = 1;
  private currentCursor?:    string;
  private currentDirection = 'Next';

  // ── Filters ───────────────────────────────────────────────────────────────
  searchTerm   = '';
  statusFilter = '';
  private readonly searchSubject = new Subject<string>();
  private readonly destroy$      = new Subject<void>();

  // ── Selected user (for action modals) ────────────────────────────────────
  selectedUser?: UserListItem;

  // ── Forms ─────────────────────────────────────────────────────────────────
  inviteForm: FormGroup;
  editForm:   FormGroup;
  lockForm:   FormGroup;

  constructor(
    private fb:           FormBuilder,
    private cdr:          ChangeDetectorRef,
    private modalService: NgbModal,
    private userService:  UserManagementService,
    private groupService: GroupsManagementService,
    private alert:        AlertService,
    private perms:        PermissionsService,
  ) {
    this.inviteForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]]
    });

    this.editForm = this.fb.group({
      displayName: [''],
      status:      [''],
      groupId:     [null]
    });

    this.lockForm = this.fb.group({
      lockType:  ['temporary'],
      lockUntil: [''],
      reason:    ['']
    });
  }

  can(policy: string): boolean {
    return this.perms.policy(policy);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.loadGroups();
    this.loadUsers();

    this.searchSubject.pipe(
      debounceTime(400),
      takeUntil(this.destroy$)
    ).subscribe(() => {
      this.resetPagination();
      this.loadUsers();
    });
  }

  ngOnDestroy(): void {
    this.activeModal?.dismiss();
    this.destroy$.next();
    this.destroy$.complete();
  }

  // ── Data loading ──────────────────────────────────────────────────────────

  loadUsers(): void {
    this.loading = true;

    this.userService.getUsers({
      pageSize:  this.pageSize,
      cursor:    this.currentCursor,
      direction: this.currentDirection,
      search:    this.searchTerm   || undefined,
      status:    this.statusFilter || undefined
    }).subscribe({
      next: result => {
        this.users          = result.data;
        this.nextCursor     = result.nextCursor;
        this.previousCursor = result.previousCursor;
        this.totalCount     = result.totalCount;
        this.loading        = false;
        this.cdr.detectChanges();
      },
      error: err => {
        this.alert.error(err?.error?.message ?? 'Failed to load users.', { autoClose: true, keepAfterRouteChange: true });
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  loadGroups(): void {
    this.groupService.getGroups({ pageSize: 100 }).subscribe({
      next:  r  => { this.groups = r.data; this.cdr.markForCheck(); },
      error: () => { /* non-critical */ }
    });
  }

  // ── Filters & search ──────────────────────────────────────────────────────

  onSearchChange(value: string): void {
    this.searchTerm = value;
    this.searchSubject.next(value);
  }

  onStatusChange(value: string): void {
    this.statusFilter = value;
    this.resetPagination();
    this.loadUsers();
  }

  // ── Pagination ────────────────────────────────────────────────────────────

  nextPage(): void {
    if (!this.nextCursor) return;
    this.currentCursor    = this.nextCursor;
    this.currentDirection = 'Next';
    this.currentPage++;
    this.loadUsers();
  }

  prevPage(): void {
    if (!this.previousCursor) return;
    this.currentCursor    = this.previousCursor;
    this.currentDirection = 'Previous';
    this.currentPage--;
    this.loadUsers();
  }

  private resetPagination(): void {
    this.currentCursor    = undefined;
    this.currentDirection = 'Next';
    this.currentPage      = 1;
  }

  // ── Status helpers ────────────────────────────────────────────────────────

  isLocked(user: UserListItem): boolean {
    if (!user.lockedUntil) return false;
    return new Date(user.lockedUntil) > new Date();
  }

  isLockPermanent(user: UserListItem): boolean {
    if (!user.lockedUntil) return false;
    return new Date(user.lockedUntil).getFullYear() > 9000;
  }

getStatusLabel(user: UserListItem): string {
  if (user.status === 3)       return 'Deleted';
  if (user.status === 2)       return 'Suspended';
  if (this.isLocked(user))     return 'Locked';
  return 'Active';
}

getStatusClass(user: UserListItem): string {
  if (user.status === 3)       return 'bg-secondary';
  if (user.status === 2)       return 'bg-warning text-dark';
  if (this.isLocked(user))     return 'badge-locked';
  return 'bg-success';
}


  getGroupName(groupId: number): string {
    return this.groups.find(g => g.userGroupId === groupId)?.name ?? `Group #${groupId}`;
  }

  getInitial(user: UserListItem): string {
    return (user.displayName || user.email).charAt(0).toUpperCase();
  }

  // ── Modal helpers ─────────────────────────────────────────────────────────

  private openModal(ref: TemplateRef<any>): void {
    this.activeModal = this.modalService.open(ref, {
      centered:   true,
      scrollable: true,
    });
    this.activeModal.hidden.subscribe(() => {
      this.selectedUser  = undefined;
      this.actionLoading = false;
    });
  }

  closeModal(): void {
    this.activeModal?.close();
  }

  // ── Modal open helpers ────────────────────────────────────────────────────

  openInviteModal(): void {
    this.inviteForm.reset();
    this.openModal(this.inviteModalRef);
  }

openEditModal(user: UserListItem): void {
  this.selectedUser = user;
  this.editForm.patchValue({
    displayName: user.displayName ?? '',
    status:      user.status === 2 ? 'Suspended' : 'Active',
    groupId:     user.groupId
  });
  this.openModal(this.editModalRef);
}


  openDeleteModal(user: UserListItem): void {
    this.selectedUser = user;
    this.openModal(this.deleteModalRef);
  }

  openLockModal(user: UserListItem): void {
    this.selectedUser = user;
    this.lockForm.reset({ lockType: 'temporary', lockUntil: '', reason: '' });
    this.openModal(this.lockModalRef);
  }

  // ── Form submissions ──────────────────────────────────────────────────────

submitInvite(): void {
  if (this.inviteForm.invalid) { this.inviteForm.markAllAsTouched(); return; }
  this.actionLoading = true;

  this.userService.inviteUser(this.inviteForm.value).subscribe({
    next: (res) => {
      // The account exists even when the email could not be sent; the server says which.
      const options = { autoClose: true, keepAfterRouteChange: true };
      if (res?.emailSent === false) this.alert.warn(res.message, options);
      else this.alert.success(res?.message ?? 'Invitation sent successfully.', options);
      this.closeModal();
      this.loadUsers();
    },
    error: err => {
      this.actionLoading = false;
      this.cdr.detectChanges();
      this.alert.error(err?.error?.message ?? 'Failed to send invitation.', { autoClose: true, keepAfterRouteChange: true });
    }
  });
}

submitEdit(): void {
  if (!this.selectedUser) return;
  this.actionLoading = true;

  const val = this.editForm.value;
  const req: UpdateUserRequest = {};
  if (val.displayName !== null && val.displayName !== undefined) req.displayName = val.displayName;
  if (val.status)  req.status  = val.status;
  if (val.groupId) req.groupId = +val.groupId;

  this.userService.updateUser(this.selectedUser.userId, req).subscribe({
    next: () => {
      this.alert.success('User updated successfully.', { autoClose: true, keepAfterRouteChange: true });
      this.closeModal();
      this.loadUsers();
    },
    error: err => {
      this.actionLoading = false;
      this.cdr.detectChanges();
      this.alert.error(err?.error?.message ?? 'Failed to update user.', { autoClose: true, keepAfterRouteChange: true });
    }
  });
}

confirmDelete(): void {
  if (!this.selectedUser) return;
  this.actionLoading = true;

  this.userService.deleteUser(this.selectedUser.userId).subscribe({
    next: () => {
      this.alert.success('User deleted successfully.', { autoClose: true, keepAfterRouteChange: true });
      this.closeModal();
      this.loadUsers();
    },
    error: err => {
      this.actionLoading = false;
      this.cdr.detectChanges();
      this.alert.error(err?.error?.message ?? 'Failed to delete user.', { autoClose: true, keepAfterRouteChange: true });
    }
  });
}


submitLock(): void {
  if (!this.selectedUser) return;
  const val = this.lockForm.value;
  if (val.lockType === 'temporary' && !val.lockUntil) {
    this.alert.warn('Please select a lock-until date.', { autoClose: true, keepAfterRouteChange: true });
    return;
  }
  this.actionLoading = true;

  const req: LockUserRequest = {
    reason:    val.reason || undefined,
    lockUntil: val.lockType === 'permanent'
      ? null
      : new Date(val.lockUntil).toISOString()
  };

  this.userService.lockUser(this.selectedUser.userId, req).subscribe({
    next: () => {
      this.alert.success('Account locked successfully.', { autoClose: true, keepAfterRouteChange: true });
      this.closeModal();
      this.loadUsers();
    },
    error: err => {
      this.actionLoading = false;
      this.cdr.detectChanges();
      this.alert.error(err?.error?.message ?? 'Failed to lock user.', { autoClose: true, keepAfterRouteChange: true });
    }
  });
}


openDisableMfaModal(user: UserListItem): void {
    this.selectedUser = user;
    this.openModal(this.disableMfaModalRef);
  }

  confirmDisableMfa(): void {
    if (!this.selectedUser) return;
    this.actionLoading = true;

    this.userService.adminDisableMfa(this.selectedUser.userId).subscribe({
      next: () => {
        // Optimistically update the row so the shield icon changes immediately
        const target = this.users.find(u => u.userId === this.selectedUser!.userId);
        if (target) target.mfaEnabled = false;

        this.alert.success('MFA has been disabled for this user.', { autoClose: true, keepAfterRouteChange: true });
        this.closeModal();
        this.cdr.detectChanges();
      },
      error: err => {
        this.actionLoading = false;
        this.cdr.detectChanges();
        this.alert.error(err?.error?.message ?? 'Failed to disable MFA.', { autoClose: true, keepAfterRouteChange: true });
      }
    });
  }



  // ── Inline actions ────────────────────────────────────────────────────────

  unlock(user: UserListItem): void {
    this.userService.unlockUser(user.userId).subscribe({
      next: () => {
        this.alert.success('Account unlocked successfully.', { autoClose: true, keepAfterRouteChange: true });
        this.loadUsers();
      },
      error: err => this.alert.error(err?.error?.message ?? 'Failed to unlock user.', { autoClose: true, keepAfterRouteChange: true })
    });
  }

  resendActivation(user: UserListItem): void {
    this.userService.resendActivation(user.userId).subscribe({
      next: () => this.alert.success('Activation email resent.', { autoClose: true, keepAfterRouteChange: true }),
      error: err => this.alert.error(err?.error?.message ?? 'Failed to resend activation.', { autoClose: true, keepAfterRouteChange: true })
    });
  }
}
