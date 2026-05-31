import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { DcValidators } from '../../../shared/validators/custom.validators';

@Component({
  selector: 'dc-reset-password',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  styles: [`
    :host {
      display: flex;
      min-height: 100dvh;
    }

    /* ── Left brand panel ── */
    .brand-panel {
      flex: 1;
      background: linear-gradient(155deg, #0F766E 0%, #0D9488 40%, #14B8A6 100%);
      display: flex;
      flex-direction: column;
      justify-content: center;
      align-items: flex-start;
      padding: 3rem 3.5rem;
      position: relative;
      overflow: hidden;
    }
    .brand-panel::before {
      content: '';
      position: absolute;
      width: 340px;
      height: 340px;
      border-radius: 50%;
      background: rgba(255,255,255,0.06);
      top: -80px;
      right: -80px;
    }
    .brand-panel::after {
      content: '';
      position: absolute;
      width: 220px;
      height: 220px;
      border-radius: 50%;
      background: rgba(255,255,255,0.06);
      bottom: 60px;
      left: -60px;
    }
    .brand-circle {
      position: absolute;
      border-radius: 50%;
      background: rgba(255,255,255,0.07);
    }
    .brand-circle-1 { width: 140px; height: 140px; bottom: 180px; right: 40px; }

    .brand-logo {
      display: flex;
      align-items: center;
      gap: 0.625rem;
      margin-bottom: 3rem;
      z-index: 1;
    }
    .brand-logo-icon {
      width: 42px;
      height: 42px;
      background: rgba(255,255,255,0.18);
      border-radius: 10px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1.25rem;
      color: #fff;
    }
    .brand-logo-text {
      font-size: 1.375rem;
      font-weight: 800;
      color: #fff;
      letter-spacing: -0.02em;
    }

    .brand-headline {
      font-size: 2.5rem;
      font-weight: 800;
      color: #fff;
      line-height: 1.15;
      letter-spacing: -0.03em;
      margin-bottom: 1.25rem;
      z-index: 1;
    }
    .brand-headline span { color: rgba(255,255,255,0.7); }

    .brand-sub {
      font-size: 1.0625rem;
      color: rgba(255,255,255,0.8);
      line-height: 1.6;
      max-width: 380px;
      margin-bottom: 2.5rem;
      z-index: 1;
    }

    .brand-tips {
      list-style: none;
      padding: 0;
      margin: 0;
      z-index: 1;
      display: flex;
      flex-direction: column;
      gap: 0.875rem;
    }
    .brand-tip {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      color: rgba(255,255,255,0.85);
      font-size: 0.9375rem;
    }
    .brand-tip-dot {
      width: 8px;
      height: 8px;
      min-width: 8px;
      border-radius: 50%;
      background: rgba(255,255,255,0.6);
    }

    /* ── Right form panel ── */
    .form-panel {
      width: 540px;
      min-width: 540px;
      background: #fff;
      display: flex;
      flex-direction: column;
      justify-content: center;
      padding: 3rem 3.5rem;
      overflow-y: auto;
    }

    .form-header {
      margin-bottom: 1.75rem;
    }
    .form-icon {
      width: 52px;
      height: 52px;
      background: #F0FDFA;
      border-radius: 14px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1.5rem;
      color: #0F766E;
      margin-bottom: 1.25rem;
    }
    .form-title {
      font-size: 1.875rem;
      font-weight: 800;
      color: #0F172A;
      letter-spacing: -0.03em;
      margin: 0 0 0.5rem;
    }
    .form-subtitle {
      font-size: 0.9375rem;
      color: #64748B;
      line-height: 1.6;
      margin: 0;
    }

    /* ── Fields ── */
    .auth-field { margin-bottom: 1.125rem; }
    .auth-label {
      display: block;
      font-size: 0.9375rem;
      font-weight: 600;
      color: #334155;
      margin-bottom: 0.5rem;
    }
    .auth-input-wrap { position: relative; }
    .auth-input-icon {
      position: absolute;
      left: 0.9375rem;
      top: 50%;
      transform: translateY(-50%);
      color: #94A3B8;
      font-size: 1.05rem;
      pointer-events: none;
      z-index: 2;
    }
    .auth-input {
      width: 100%;
      padding: 0.8125rem 0.9375rem 0.8125rem 2.875rem;
      font-size: 1rem;
      color: #0F172A;
      background: #F8FAFC;
      border: 1.5px solid #E2E8F0;
      border-radius: 10px;
      outline: none;
      transition: border-color 0.18s, box-shadow 0.18s, background 0.18s;
      box-sizing: border-box;
    }
    .auth-input::placeholder { color: #CBD5E1; }
    .auth-input:focus {
      border-color: #14B8A6;
      background: #fff;
      box-shadow: 0 0 0 3px rgba(20,184,166,0.12);
    }
    .auth-input.is-invalid {
      border-color: #EF4444;
      background: #FFF5F5;
    }
    .auth-input.is-invalid:focus {
      box-shadow: 0 0 0 3px rgba(239,68,68,0.1);
    }
    .field-error {
      margin-top: 0.375rem;
      font-size: 0.8125rem;
      color: #EF4444;
      display: flex;
      align-items: center;
      gap: 0.25rem;
    }
    .field-hint {
      margin-top: 0.375rem;
      font-size: 0.8125rem;
      color: #94A3B8;
    }

    /* OTP input larger and centered */
    .otp-input {
      letter-spacing: 0.3em;
      font-size: 1.25rem;
      font-weight: 700;
      text-align: center;
      padding-left: 0.9375rem;
    }

    /* ── Alert ── */
    .auth-alert {
      border-radius: 10px;
      padding: 0.875rem 1rem;
      font-size: 0.9375rem;
      margin-bottom: 1.25rem;
      display: flex;
      align-items: flex-start;
      gap: 0.625rem;
    }
    .auth-alert-error {
      background: #FFF5F5;
      border: 1px solid #FCA5A5;
      color: #DC2626;
    }
    .auth-alert i { margin-top: 0.125rem; flex-shrink: 0; }

    /* ── Divider ── */
    .section-sep {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      margin: 1.25rem 0 1rem;
      font-size: 0.8125rem;
      font-weight: 600;
      color: #94A3B8;
      text-transform: uppercase;
      letter-spacing: 0.06em;
    }
    .section-sep::before,
    .section-sep::after {
      content: '';
      flex: 1;
      height: 1px;
      background: #E2E8F0;
    }

    /* ── Submit button ── */
    .auth-btn {
      width: 100%;
      padding: 0.875rem;
      font-size: 1rem;
      font-weight: 700;
      color: #fff;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      border: none;
      border-radius: 10px;
      cursor: pointer;
      transition: opacity 0.18s, transform 0.14s, box-shadow 0.18s;
      box-shadow: 0 4px 14px rgba(15,118,110,0.28);
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 0.5rem;
      margin-top: 0.5rem;
      margin-bottom: 1.5rem;
    }
    .auth-btn:hover:not(:disabled) {
      opacity: 0.92;
      transform: translateY(-1px);
      box-shadow: 0 6px 18px rgba(15,118,110,0.34);
    }
    .auth-btn:disabled { opacity: 0.7; cursor: not-allowed; }

    .spinner-sm {
      width: 18px;
      height: 18px;
      border: 2.5px solid rgba(255,255,255,0.4);
      border-top-color: #fff;
      border-radius: 50%;
      animation: spin 0.7s linear infinite;
    }
    @keyframes spin { to { transform: rotate(360deg); } }

    /* ── Back link ── */
    .back-link {
      text-align: center;
      font-size: 0.9375rem;
      color: #64748B;
    }
    .back-link a {
      color: #0F766E;
      font-weight: 600;
      text-decoration: none;
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
    }
    .back-link a:hover { text-decoration: underline; }

    /* ── Responsive ── */
    @media (max-width: 960px) {
      .brand-panel { display: none; }
      .form-panel {
        width: 100%;
        min-width: 0;
        padding: 2rem 1.5rem;
        justify-content: flex-start;
        padding-top: 3.5rem;
      }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      .form-panel { background: var(--dc-surface); }
      .form-icon { background: rgba(20,184,166,0.15); color: var(--dc-primary-light); }
      .form-title { color: var(--dc-text); }
      .form-subtitle { color: var(--dc-text-muted); }
      .auth-label { color: var(--dc-text-secondary); }
      .field-hint { color: var(--dc-text-disabled); }
      .auth-input-icon { color: var(--dc-text-disabled); }
      .auth-input { background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text); &:focus { background: var(--dc-surface-raised); } &::placeholder { color: var(--dc-text-disabled); } }
      .auth-alert-error { background: var(--dc-danger-light); border-color: rgba(239,68,68,0.3); color: var(--dc-danger-text); }
      .section-sep { color: var(--dc-text-disabled); &::before, &::after { background: var(--dc-border); } }
      .back-link { color: var(--dc-text-muted); }
    }
  `],
  template: `
    <!-- Left brand panel -->
    <div class="brand-panel">
      <div class="brand-circle brand-circle-1"></div>

      <div class="brand-logo">
        <div class="brand-logo-icon">
          <i class="bi bi-heart-pulse-fill"></i>
        </div>
        <span class="brand-logo-text">DoctorConnect</span>
      </div>

      <h1 class="brand-headline">
        Nouveau<br><span>mot de</span><br>passe.
      </h1>
      <p class="brand-sub">
        Choisissez un mot de passe fort pour protéger
        votre compte et vos données de santé.
      </p>

      <ul class="brand-tips">
        <li class="brand-tip">
          <div class="brand-tip-dot"></div>
          Minimum 8 caractères
        </li>
        <li class="brand-tip">
          <div class="brand-tip-dot"></div>
          Au moins une lettre majuscule
        </li>
        <li class="brand-tip">
          <div class="brand-tip-dot"></div>
          Au moins un chiffre
        </li>
        <li class="brand-tip">
          <div class="brand-tip-dot"></div>
          Au moins un caractère spécial
        </li>
      </ul>
    </div>

    <!-- Right form panel -->
    <div class="form-panel">
      <div class="form-header">
        <div class="form-icon">
          <i class="bi bi-key-fill"></i>
        </div>
        <h2 class="form-title">Réinitialiser le mot de passe</h2>
        <p class="form-subtitle">
          Entrez le code reçu par SMS et choisissez un nouveau mot de passe sécurisé.
        </p>
      </div>

      <form [formGroup]="form" (ngSubmit)="submit()">

        <!-- Phone -->
        <div class="auth-field">
          <label class="auth-label" for="phoneNumber">Numéro de téléphone</label>
          <div class="auth-input-wrap">
            <i class="bi bi-phone auth-input-icon"></i>
            <input
              id="phoneNumber"
              type="tel"
              class="auth-input"
              [class.is-invalid]="isInvalid('phoneNumber')"
              formControlName="phoneNumber"
              placeholder="+216 XX XXX XXX"
              autocomplete="tel"
            />
          </div>
          @if (isInvalid('phoneNumber')) {
            <p class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>
              {{ getMessage('phoneNumber') }}
            </p>
          }
        </div>

        <!-- OTP -->
        <div class="auth-field">
          <label class="auth-label" for="otp">Code OTP</label>
          <div class="auth-input-wrap">
            <i class="bi bi-shield-lock auth-input-icon"></i>
            <input
              id="otp"
              type="text"
              class="auth-input otp-input"
              [class.is-invalid]="isInvalid('otp')"
              formControlName="otp"
              placeholder="• • • • • •"
              maxlength="6"
              inputmode="numeric"
              autocomplete="one-time-code"
            />
          </div>
          @if (isInvalid('otp')) {
            <p class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>
              {{ getMessage('otp') }}
            </p>
          }
        </div>

        <div class="section-sep">Nouveau mot de passe</div>

        <!-- New password -->
        <div class="auth-field">
          <label class="auth-label" for="newPassword">Nouveau mot de passe</label>
          <div class="auth-input-wrap">
            <i class="bi bi-lock auth-input-icon"></i>
            <input
              id="newPassword"
              type="password"
              class="auth-input"
              [class.is-invalid]="isInvalid('newPassword')"
              formControlName="newPassword"
              autocomplete="new-password"
            />
          </div>
          @if (isInvalid('newPassword')) {
            <p class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>
              {{ getMessage('newPassword') }}
            </p>
          } @else {
            <p class="field-hint">Min. 8 caractères, majuscule, chiffre, symbole.</p>
          }
        </div>

        <!-- Confirm password -->
        <div class="auth-field">
          <label class="auth-label" for="confirmPassword">Confirmer le mot de passe</label>
          <div class="auth-input-wrap">
            <i class="bi bi-lock-fill auth-input-icon"></i>
            <input
              id="confirmPassword"
              type="password"
              class="auth-input"
              [class.is-invalid]="isInvalid('confirmPassword') || !!form.errors?.['mustMatch']"
              formControlName="confirmPassword"
              autocomplete="new-password"
            />
          </div>
          @if (form.errors?.['mustMatch'] && form.get('confirmPassword')?.touched) {
            <p class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>
              Les mots de passe ne correspondent pas.
            </p>
          }
        </div>

        @if (serverError()) {
          <div class="auth-alert auth-alert-error">
            <i class="bi bi-exclamation-triangle-fill"></i>
            <span>{{ serverError() }}</span>
          </div>
        }

        <button type="submit" class="auth-btn" [disabled]="submitting()">
          @if (submitting()) {
            <span class="spinner-sm"></span>
          } @else {
            <i class="bi bi-check-lg"></i>
          }
          Réinitialiser le mot de passe
        </button>
      </form>

      <div class="back-link">
        <a routerLink="/auth/login">
          <i class="bi bi-arrow-left"></i>
          Retour à la connexion
        </a>
      </div>
    </div>
  `,
})
export class ResetPasswordComponent implements OnInit {
  private readonly _auth          = inject(AuthService);
  private readonly _router        = inject(Router);
  private readonly _route         = inject(ActivatedRoute);
  private readonly _notifications = inject(NotificationService);
  private readonly _fb            = inject(FormBuilder);

  readonly submitting  = signal(false);
  readonly serverError = signal<string | null>(null);

  readonly form = this._fb.group(
    {
      phoneNumber:     ['', [Validators.required, DcValidators.tunisianPhone]],
      otp:             ['', [Validators.required, Validators.minLength(6), Validators.maxLength(6), Validators.pattern(/^\d{6}$/)]],
      newPassword:     ['', [Validators.required, DcValidators.strongPassword]],
      confirmPassword: ['', Validators.required],
    },
    { validators: DcValidators.mustMatch('newPassword', 'confirmPassword') },
  );

  ngOnInit(): void {
    // Pre-fill phone from query param when navigating from forgot-password page
    const phone = this._route.snapshot.queryParamMap.get('phone');
    if (phone) {
      this.form.get('phoneNumber')!.setValue(phone);
    }
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set(null);

    const v = this.form.value;

    this._auth.resetPassword({
      phoneNumber:     v.phoneNumber!,
      otp:             v.otp!,
      newPassword:     v.newPassword!,
      confirmPassword: v.confirmPassword!,
    }).subscribe({
      next: () => {
        this._notifications.success('Mot de passe réinitialisé. Connectez-vous avec votre nouveau mot de passe.');
        this._router.navigate(['/auth/login']);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.serverError.set(
          err.error?.message ?? 'Code invalide ou expiré. Veuillez réessayer.'
        );
      },
      complete: () => this.submitting.set(false),
    });
  }

  isInvalid(field: string): boolean {
    const ctrl = this.form.get(field);
    return !!(ctrl?.invalid && ctrl.touched);
  }

  getMessage(field: string): string {
    return DcValidators.getMessage(this.form.get(field)?.errors ?? null);
  }
}
