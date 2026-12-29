import type { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export function dateValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const today = Date.now();
    const date = new Date(control.value);

    // if there's no control or no value, that's ok
    if (!control.value) return null;

    // return null if there's no errors
    return date.getTime() < today ? { invalidDate: 'You cannot use past dates' } : null;
  };
}

/** The value must be one of `allowed` (same type too: '4' is not 4). Empty is left to Validators.required. */
export function enumValidator<T>(allowed: readonly T[]): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const { value } = control;
    if (value == null || value === '') return null;
    return allowed.includes(value) ? null : { invalidEnum: { value } };
  };
}
