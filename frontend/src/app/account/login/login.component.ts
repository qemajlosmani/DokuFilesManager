import { ChangeDetectorRef, Component } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { Subject, takeUntil } from 'rxjs';
import { LoginResponse } from '../../core/models/auth.models';
import { AuthService } from '../../core/services/auth.service';
import { MfaloginconfirmComponent } from '../mfaloginconfirm/mfaloginconfirm.component';

@Component({
  selector: 'app-login',
  standalone: false,
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
   private destroy$ = new Subject<void>();

  loading = false;
  showPassword = false;
  error: string | null = null;

  loginForm!: FormGroup;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router,
    private route: ActivatedRoute,
    private modal: NgbModal,
    private cdr: ChangeDetectorRef
  ) {
    this.loginForm = this.fb.group({
      email:    ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required]]
    });
  }

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.router.navigateByUrl(this.returnUrl);
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /** The page the user wanted before the login. Only paths inside this app are followed. */
  private get returnUrl(): string {
    const url = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/';
    return url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/account') ? url : '/';
  }

  // ── Submit ────────────────────────────────────────────────────────────────

  submitLogin(): void {
    this.error = null;

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    const email    = this.loginForm.value.email!.trim().toLowerCase();
    const password = this.loginForm.value.password!;

    this.loading = true;
    this.auth.login(email, password)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next:  (res) => this.handleLoginResponse(res),
        error: (err) => this.handleLoginError(err)
      });
  }

  // ── Response handler ──────────────────────────────────────────────────────

  private async handleLoginResponse(res: LoginResponse): Promise<void> {
    this.loading = false;

    if (!res.requiresMfa) {
      this.router.navigateByUrl(this.returnUrl);
      return;
    }

    // ── MFA required ─────────────────────────────────────────────────────────
    // Open the dedicated MFA modal and wait for the user's 6-digit code.
    const email = this.loginForm.value.email!.trim().toLowerCase();
    const code  = await this.openMfaModal(email);

    if (!code) return; // user cancelled — stay on the login page

    // Second login call with the TOTP code
    const password = this.loginForm.value.password!;
    this.loading = true;

    this.auth.login(email, password, code)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next:  (finalRes) => this.handleLoginResponse(finalRes),
        error: (err) => {
          // Re-open the MFA modal so the user can try a fresh code
          // without having to re-enter email and password on the main form.
          this.loading = false;
          this.handleMfaError(err, email, password);
        }
      });
  }

  // ── MFA retry loop ────────────────────────────────────────────────────────

  /**
   * Called when a TOTP code is rejected by the backend.
   * Re-opens the MFA modal with the error pre-filled so the user
   * can try again without starting over.
   */
  private async handleMfaError(err: any, email: string, password: string): Promise<void> {
    // Only a rejected code is worth another try. Anything else (account locked,
    // too many attempts, server away) belongs on the login page.
    if (err?.status !== 401) {
      this.handleLoginError(err);
      return;
    }

    const code = await this.openMfaModal(email, err?.error?.message ?? 'Invalid code. Please try again.');
    if (!code) return; // user cancelled

    this.loading = true;
    this.auth.login(email, password, code)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next:  (finalRes) => this.handleLoginResponse(finalRes),
        error: (retryErr) => {
          this.loading = false;
          this.handleMfaError(retryErr, email, password);
        }
      });
  }

  // ── MFA modal ─────────────────────────────────────────────────────────────

  /**
   * Opens the MFA confirmation modal and returns a Promise that resolves
   * to the entered code (string) or null if the user dismissed.
   *
   * @param email     – passed to the modal for display
   * @param prefillError – optional error message shown inside the modal on re-open
   */
  private openMfaModal(email: string, prefillError?: string): Promise<string | null> {
    const modalRef = this.modal.open(MfaloginconfirmComponent, {
      backdrop:  'static',
      keyboard:  false,
      centered:  true,
      size:      'sm',
    });

    modalRef.componentInstance.email      = email;
    modalRef.componentInstance.prefillError = prefillError ?? null;

    return new Promise(resolve => {
      modalRef.result
        .then((result: { code: string }) => resolve(result?.code ?? null))
        .catch(() => resolve(null));   // dismiss → null
    });
  }

  // ── Error helpers ─────────────────────────────────────────────────────────

  private handleLoginError(err: any): void {
    this.loading = false;
    this.error   = err?.error?.message ?? 'An unexpected error occurred.';
    this.cdr.markForCheck();
  }
}
