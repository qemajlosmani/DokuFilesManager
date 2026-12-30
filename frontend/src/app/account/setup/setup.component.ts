import { ChangeDetectorRef, Component } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { SetupService } from './setup.service';
import { passwordMatchValidator, passwordStrengthValidator } from '../password-rules';

@Component({
  selector: 'app-setup',
  standalone: false,
  templateUrl: './setup.component.html',
  styleUrl: './setup.component.scss',
})
export class SetupComponent {

  private destroy$ = new Subject<void>();

  step = 0;
  loading = false;
  error: string | null = null;
  showPassword = false;
  showConfirmPassword = false;

  setupForm!: FormGroup;

  constructor(
    private fb: FormBuilder,
    private setup: SetupService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.setupForm = this.fb.group(
      {
        email:           ['', [Validators.required, Validators.email]],
        displayName:     ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
        password:        ['', [Validators.required, passwordStrengthValidator]],
        confirmPassword: ['', [Validators.required]]
      },
      { validators: passwordMatchValidator }
    );

    const cached = this.setup.getCachedStatus();
    if (cached === false) {
      this.router.navigateByUrl('/account/login');
      return;
    }

    if (cached === null) {
      this.setup.checkStatus()
        .pipe(takeUntil(this.destroy$))
        .subscribe({
          next: status => {
            if (!status.isSetupRequired) {
              this.router.navigateByUrl('/account/login');
            }
          },
          error: () => {}
        });
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  nextStep(): void {
    this.step = 1;
  }

  togglePassword(): void {
    this.showPassword = !this.showPassword;
  }

  toggleConfirmPassword(): void {
    this.showConfirmPassword = !this.showConfirmPassword;
  }

  submit(): void {
    if (this.setupForm.invalid) {
      this.setupForm.markAllAsTouched();
      return;
    }

    this.error = null;
    this.loading = true;

    const { email, displayName, password, confirmPassword } = this.setupForm.value;

    this.setup.initialize({ email, displayName, password, confirmPassword })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.loading = false;
          this.setup.setCachedStatus(false);
          this.step = 2;
          this.cdr.detectChanges();
        },
        error: err => {
          this.loading = false;
          this.error =
            err?.error?.message ??
            err?.error?.Message ??
            'An unexpected error occurred. Please try again.';
          this.cdr.detectChanges();
          setTimeout(() => {
            this.error = null;
            this.cdr.detectChanges();
          }, 6000);
        }
      });
  }

  goToLogin(): void {
    this.router.navigateByUrl('/account/login');
  }

  get emailCtrl()           { return this.setupForm.controls['email']; }
  get displayNameCtrl()     { return this.setupForm.controls['displayName']; }
  get passwordCtrl()        { return this.setupForm.controls['password']; }
  get confirmPasswordCtrl() { return this.setupForm.controls['confirmPassword']; }
}
