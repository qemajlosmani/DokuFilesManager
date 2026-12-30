import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Same rule as the API: 12+ characters with upper case, lower case, digit and symbol. */
export function passwordStrengthValidator(control: AbstractControl): ValidationErrors | null {
  const value = (control.value ?? '') as string;
  if (!value) return null;

  const ok =
    value.length >= 12 &&
    /[A-Z]/.test(value) &&
    /[a-z]/.test(value) &&
    /\d/.test(value) &&
    /[^a-zA-Z0-9]/.test(value);

  return ok ? null : { passwordStrength: true };
}

/** Group validator for a "password" + "confirmPassword" pair. */
export function passwordMatchValidator(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return password && confirm && password !== confirm ? { passwordMismatch: true } : null;
}
