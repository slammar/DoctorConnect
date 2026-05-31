import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Collection of reusable reactive form validators for DoctorConnect.
 */
export class DcValidators {

  /**
   * Validates that the selected date-time is at least `minMinutes` in the future.
   * Intended for appointment scheduling forms.
   */
  static futureDate(minMinutes = 30): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      if (!control.value) return null;

      const selected = new Date(control.value).getTime();
      const minAllowed = Date.now() + minMinutes * 60 * 1000;

      return selected >= minAllowed
        ? null
        : { futureDate: { requiredMinutes: minMinutes } };
    };
  }

  /**
   * Ensures the field value is not empty or whitespace-only after trimming.
   */
  static noWhitespace(control: AbstractControl): ValidationErrors | null {
    const value: string = control.value ?? '';
    return value.trim().length > 0 ? null : { whitespace: true };
  }

  /**
   * Validates a Tunisian phone number.
   * Accepts formats: +216XXXXXXXX, 00216XXXXXXXX, or 8-digit local (2x/4x/5x/7x/9x).
   */
  static tunisianPhone(control: AbstractControl): ValidationErrors | null {
    if (!control.value) return null;
    const cleaned = control.value.replace(/\s+/g, '');
    const pattern = /^(?:\+216|00216)?[245679]\d{7}$/;
    return pattern.test(cleaned) ? null : { tunisianPhone: true };
  }

  /**
   * Validates a strong password:
   * - At least 8 characters
   * - At least one uppercase letter
   * - At least one lowercase letter
   * - At least one digit
   * - At least one special character
   */
  static strongPassword(control: AbstractControl): ValidationErrors | null {
    const value: string = control.value ?? '';
    const errors: Record<string, boolean> = {};

    if (value.length < 8)             errors['minLength']  = true;
    if (!/[A-Z]/.test(value))         errors['uppercase']  = true;
    if (!/[a-z]/.test(value))         errors['lowercase']  = true;
    if (!/\d/.test(value))            errors['digit']      = true;
    if (!/[^A-Za-z\d]/.test(value))   errors['special']    = true;

    return Object.keys(errors).length ? { strongPassword: errors } : null;
  }

  /**
   * Cross-field validator: ensures two sibling controls have matching values.
   * Attach to the FormGroup, not the individual control.
   *
   * @example
   * form = new FormGroup({
   *   password: new FormControl(''),
   *   confirmPassword: new FormControl(''),
   * }, { validators: DcValidators.mustMatch('password', 'confirmPassword') })
   */
  static mustMatch(sourceField: string, targetField: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const source = group.get(sourceField);
      const target = group.get(targetField);

      if (!source || !target) return null;

      if (target.errors && !target.errors['mustMatch']) return null;

      if (source.value !== target.value) {
        target.setErrors({ mustMatch: true });
        return { mustMatch: true };
      }

      target.setErrors(null);
      return null;
    };
  }

  /**
   * Accepts either a valid email address OR a Tunisian phone number.
   * Used for the login identifier field.
   */
  static emailOrPhone(control: AbstractControl): ValidationErrors | null {
    if (!control.value) return null;
    const value = control.value.trim();

    const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    const phonePattern = /^(?:\+216|00216)?[245679]\d{7}$/;

    const cleaned = value.replace(/\s+/g, '');
    if (emailPattern.test(value) || phonePattern.test(cleaned)) return null;

    return { emailOrPhone: true };
  }

  /**
   * Returns a human-readable error message for common Angular validation errors.
   * Useful in templates: `DcValidators.getMessage(control.errors)`.
   */
  static getMessage(errors: ValidationErrors | null): string {
    if (!errors) return '';

    if (errors['required'])       return 'Ce champ est obligatoire.';
    if (errors['email'])          return 'Adresse e-mail invalide.';
    if (errors['emailOrPhone'])   return 'Entrez un email valide ou un numéro tunisien (+216XXXXXXXX).';
    if (errors['minlength'])      return `Minimum ${errors['minlength'].requiredLength} caractères.`;
    if (errors['maxlength'])      return `Maximum ${errors['maxlength'].requiredLength} caractères.`;
    if (errors['min'])            return `La valeur minimale est ${errors['min'].min}.`;
    if (errors['max'])            return `La valeur maximale est ${errors['max'].max}.`;
    if (errors['whitespace'])     return 'Ce champ ne peut pas être vide.';
    if (errors['mustMatch'])      return 'Les mots de passe ne correspondent pas.';
    if (errors['tunisianPhone'])  return 'Numéro de téléphone tunisien invalide.';
    if (errors['futureDate'])     return `La date doit être dans au moins ${errors['futureDate'].requiredMinutes} minutes.`;
    if (errors['strongPassword']) return 'Le mot de passe ne respecte pas les critères de sécurité.';

    return 'Valeur invalide.';
  }
}
