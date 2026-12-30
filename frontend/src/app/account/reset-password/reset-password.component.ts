import { ChangeDetectorRef, Component, OnDestroy, OnInit } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { passwordMatchValidator, passwordStrengthValidator } from '../password-rules';

/**
 * The page behind the two email links that end in choosing a password:
 *   /account/reset-password?token=…&email=…   forgotten password
 *   /account/activate?token=…                 invited user (route data `activation`)
 */
@Component({
  selector: 'app-reset-password',
  standalone: false,
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.scss',
})
export class ResetPasswordComponent implements OnInit, OnDestroy {
  form: FormGroup;
  activation = false;
  linkValid = false;
  loading = false;
  success = false;
  error: string | null = null;

  private token = '';
  private email = '';
  private redirectTimer?: ReturnType<typeof setTimeout>;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private route: ActivatedRoute,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      displayName:     ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
      password:        ['', [Validators.required, passwordStrengthValidator]],
      confirmPassword: ['', Validators.required]
    }, { validators: passwordMatchValidator });
  }

  ngOnInit(): void {
    const snapshot = this.route.snapshot;
    this.activation = snapshot.data['activation'] === true;
    this.token = snapshot.queryParamMap.get('token') ?? '';
    this.email = snapshot.queryParamMap.get('email') ?? '';
    this.linkValid = !!this.token && (this.activation || !!this.email);

    if (!this.activation) this.form.controls['displayName'].disable();

    if (!this.linkValid) {
      this.error = this.activation
        ? 'This link is not valid. Please ask your administrator for a new invitation.'
        : 'This link is not valid. Please request a new password reset.';
    }
  }

  ngOnDestroy(): void {
    clearTimeout(this.redirectTimer);
  }

  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.loading = true;
    this.error = null;

    const { displayName, password, confirmPassword } = this.form.value;
    const request$: Observable<unknown> = this.activation
      ? this.auth.activateAccount({ token: this.token, displayName: displayName.trim(), password, confirmPassword })
      : this.auth.resetPassword(this.email, this.token, password);

    request$.subscribe({
      next: () => {
        this.loading = false;
        this.success = true;
        this.cdr.markForCheck();
        this.redirectTimer = setTimeout(() => this.router.navigateByUrl('/account/login'), 3000);
      },
      error: (err) => {
        this.loading = false;
        this.error = err?.error?.message ?? 'An unexpected error occurred. Please try again.';
        this.cdr.markForCheck();
      }
    });
  }
}
