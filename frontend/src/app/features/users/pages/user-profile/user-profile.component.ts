import { ChangeDetectorRef, Component } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators, NonNullableFormBuilder } from '@angular/forms';
import { Subject, takeUntil, finalize } from 'rxjs';
import { MfaSetupResponse, UserProfile } from '../../models/profile.models';
import { ProfileService } from '../../services/profile.service';
import { AuthService } from '../../../../core/services/auth.service';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import * as QRCode from 'qrcode';

function passwordsDifferentValidator(control: AbstractControl): ValidationErrors | null {
  const parent = control.parent;
  if (!parent) return null;
  const current = parent.get('currentPassword')?.value ?? '';
  return control.value && control.value === current ? { sameAsCurrent: true } : null;
}

function confirmMatchValidator(control: AbstractControl): ValidationErrors | null {
  const parent = control.parent;
  if (!parent) return null;
  const newPw = parent.get('newPassword')?.value ?? '';
  return control.value && control.value !== newPw ? { mismatch: true } : null;
}

@Component({
  selector: 'app-user-profile',
  standalone: false,
  templateUrl: './user-profile.component.html',
  styleUrl: './user-profile.component.scss',
})
export class UserProfileComponent {
  private destroy$ = new Subject<void>();

  // ── State ─────────────────────────────────────────────────────────────────
  profile: UserProfile | null = null;
  loadingProfile = true;

  activeTab: 'profile' | 'password' | 'security' = 'profile';

  // Profile tab
  savingProfile = false;
  profileSuccess: string | null = null;
  profileError: string | null = null;

  // Password tab
  savingPassword = false;
  passwordSuccess: string | null = null;
  passwordError: string | null = null;
  showCurrentPw = false;
  showNewPw = false;
  showConfirmPw = false;

  // MFA / Security tab
  /** 'status' = idle overview, 'setup' = QR + code entry, 'disable' = password confirm */
  mfaView: 'status' | 'setup' | 'disable' = 'status';
  mfaSetup: MfaSetupResponse | null = null;
  mfaQrDataUrl: string | null = null;
  mfaCode = '';
  mfaDisablePassword = '';
  showMfaDisablePw = false;
  loadingMfa = false;
  mfaSuccess: string | null = null;
  mfaError: string | null = null;

  // ── Forms ─────────────────────────────────────────────────────────────────
  profileForm = this.fb.group({
    displayName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]]
  });

  passwordForm = this.fb.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [
      Validators.required,
      Validators.minLength(12),
      Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{12,}$/)
    ]],
    confirmNewPassword: ['', [Validators.required]]
  });

  constructor(
    private fb: NonNullableFormBuilder,
    private profileService: ProfileService,
    public activeModal: NgbActiveModal,
    private auth: AuthService,
    private cdr: ChangeDetectorRef
  ) {
    this.passwordForm.get('newPassword')!.addValidators(passwordsDifferentValidator);
    this.passwordForm.get('confirmNewPassword')!.addValidators(confirmMatchValidator);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.loadProfile();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  // ── Profile ───────────────────────────────────────────────────────────────
  private loadProfile(): void {
    this.loadingProfile = true;
    this.profileService.getMyProfile()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (p) => {
          setTimeout(() => {
            this.profile = p;
            this.profileForm.patchValue({ displayName: p.displayName ?? '' });
            this.loadingProfile = false;
            this.cdr.markForCheck();
          });
        },
        error: () => {
          setTimeout(() => {
            this.loadingProfile = false;
            this.profileError = 'Failed to load profile. Please try again.';
            this.cdr.markForCheck();
          });
        }
      });
  }

  submitProfile(): void {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.savingProfile = true;
    this.profileSuccess = null;
    this.profileError = null;

    this.profileService.updateProfile({ displayName: this.profileForm.value.displayName! })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (updated) => {
          this.profile = updated;
          this.auth.updateUserDetails({
            userId: updated.userId, email: updated.email, displayName: updated.displayName ?? '', status: 1,
          });
          this.profileSuccess = 'Profile updated successfully.';
          this.savingProfile = false;
          this.cdr.markForCheck();
          this.autoHide('profile');
        },
        error: (err) => {
          this.profileError = err?.error?.Message ?? err?.error?.message ?? 'Failed to update profile.';
          this.savingProfile = false;
          this.cdr.markForCheck();
          this.autoHide('profile');
        }
      });
  }

  // ── Password ──────────────────────────────────────────────────────────────
  submitPassword(): void {
    this.passwordForm.get('newPassword')!.updateValueAndValidity();
    this.passwordForm.get('confirmNewPassword')!.updateValueAndValidity();

    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    this.savingPassword = true;
    this.passwordSuccess = null;
    this.passwordError = null;

    const { currentPassword, newPassword, confirmNewPassword } = this.passwordForm.value;

    this.profileService.changePassword({
      currentPassword: currentPassword!,
      newPassword: newPassword!,
      confirmNewPassword: confirmNewPassword!
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.passwordSuccess = res.message ?? 'Password changed successfully.';
          this.passwordForm.reset();
          this.savingPassword = false;
          this.cdr.markForCheck();
          this.autoHide('password');
        },
        error: (err) => {
          this.passwordError = err?.error?.Message ?? err?.error?.message ?? 'Failed to change password.';
          this.savingPassword = false;
          this.cdr.markForCheck();
          this.autoHide('password');
        }
      });
  }

  // ── MFA / Security ────────────────────────────────────────────────────────

  /**
   * Step 1 of enable flow.
   * Calls the backend for the QR code URI, then renders it client-side.
   */
  startMfaSetup(): void {
    this.loadingMfa = true;
    this.mfaError   = null;

    this.profileService.setupMfa()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: async (setup) => {
          this.mfaSetup = setup;
          try {
            this.mfaQrDataUrl = await QRCode.toDataURL(setup.qrCodeUri, {
              width: 200,
              margin: 2,
              color: { dark: '#000000', light: '#ffffff' }
            });
          } catch {
            this.mfaQrDataUrl = null;
          }
          this.mfaCode  = '';
          this.mfaView  = 'setup';
          this.loadingMfa = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
        },
        error: (err) => {
          this.mfaError   = err?.error?.message ?? 'Failed to start MFA setup. Please try again.';
          this.loadingMfa = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
        }
      });
  }

  /**
   * Step 2 of enable flow.
   * Sends the TOTP code entered by the user for verification.
   */
  submitEnableMfa(): void {
    this.mfaError = null;

    if (!this.mfaCode.trim()) {
      this.mfaError = 'Please enter the 6-digit code from your authenticator app.';
      return;
    }

    this.loadingMfa = true;

    this.profileService.enableMfa({ totpCode: this.mfaCode.trim() })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          if (this.profile) this.profile = { ...this.profile, mfaEnabled: true };
          this.mfaSuccess  = 'Two-factor authentication is now active on your account.';
          this.mfaView     = 'status';
          this.mfaSetup    = null;
          this.mfaQrDataUrl = null;
          this.mfaCode     = '';
          this.loadingMfa  = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
          this.autoHide('mfa');
        },
        error: (err) => {
          this.mfaError   = err?.error?.message ?? 'Invalid code. Please try again.';
          this.loadingMfa = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
        }
      });
  }

  /** Opens the disable confirmation view. */
  openDisableMfa(): void {
    this.mfaDisablePassword = '';
    this.mfaError = null;
    this.mfaView  = 'disable';
  }

  /** Cancels setup or disable and returns to the status view. */
  cancelMfaAction(): void {
    this.mfaView            = 'status';
    this.mfaSetup           = null;
    this.mfaQrDataUrl       = null;
    this.mfaCode            = '';
    this.mfaDisablePassword = '';
    this.mfaError           = null;
    this.mfaSuccess         = null;
  }

  /** Verifies the password and disables MFA. */
  submitDisableMfa(): void {
    this.mfaError = null;

    if (!this.mfaDisablePassword.trim()) {
      this.mfaError = 'Please enter your current password to confirm.';
      return;
    }

    this.loadingMfa = true;

    this.profileService.disableMfa({ password: this.mfaDisablePassword })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          if (this.profile) this.profile = { ...this.profile, mfaEnabled: false };
          this.mfaSuccess         = 'Two-factor authentication has been disabled.';
          this.mfaView            = 'status';
          this.mfaDisablePassword = '';
          this.loadingMfa         = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
          this.autoHide('mfa');
        },
        error: (err) => {
          this.mfaError   = err?.error?.message ?? 'Incorrect password. Please try again.';
          this.loadingMfa = false;
          Promise.resolve().then(() => this.cdr.detectChanges());
        }
      });
  }

  /** Formats a raw Base32 secret into space-separated groups of 4 for readability. */
  formatSecretKey(secret: string): string {
    return (secret ?? '').match(/.{1,4}/g)?.join(' ') ?? secret;
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  private autoHide(target: 'profile' | 'password' | 'mfa'): void {
    setTimeout(() => {
      if      (target === 'profile')  { this.profileSuccess = null;  this.profileError = null;  }
      else if (target === 'password') { this.passwordSuccess = null; this.passwordError = null; }
      else                            { this.mfaSuccess = null;      this.mfaError = null;      }
    }, 5000);
  }

  getInitials(): string {
    const name = this.profile?.displayName ?? this.profile?.email ?? '?';
    return name.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase();
  }

  pf(name: string) { return this.profileForm.get(name)!; }
  pwf(name: string) { return this.passwordForm.get(name)!; }
}
