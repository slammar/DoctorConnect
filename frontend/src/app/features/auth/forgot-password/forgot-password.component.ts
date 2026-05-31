import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';
import { DcValidators } from '../../../shared/validators/custom.validators';

@Component({
  selector: 'dc-forgot-password',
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
      font-size: 2.75rem;
      font-weight: 800;
      color: #fff;
      line-height: 1.15;
      letter-spacing: -0.03em;
      margin-bottom: 1.25rem;
      z-index: 1;
    }
    .brand-headline span {
      color: rgba(255,255,255,0.7);
    }

    .brand-sub {
      font-size: 1.0625rem;
      color: rgba(255,255,255,0.8);
      line-height: 1.6;
      max-width: 380px;
      margin-bottom: 2.5rem;
      z-index: 1;
    }

    .brand-steps {
      list-style: none;
      padding: 0;
      margin: 0;
      z-index: 1;
      display: flex;
      flex-direction: column;
      gap: 1.125rem;
    }
    .brand-step {
      display: flex;
      align-items: flex-start;
      gap: 0.875rem;
    }
    .brand-step-icon {
      width: 36px;
      height: 36px;
      min-width: 36px;
      background: rgba(255,255,255,0.15);
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1rem;
      color: #fff;
    }
    .brand-step-text {
      color: rgba(255,255,255,0.85);
      font-size: 0.9375rem;
      line-height: 1.5;
    }
    .brand-step-text strong {
      display: block;
      color: #fff;
      font-weight: 700;
      margin-bottom: 0.125rem;
    }

    /* ── Right form panel ── */
    .form-panel {
      width: 520px;
      min-width: 520px;
      background: #fff;
      display: flex;
      flex-direction: column;
      justify-content: center;
      padding: 3rem 3.5rem;
      overflow-y: auto;
    }

    .form-header {
      margin-bottom: 2rem;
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
      font-size: 2rem;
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

    /* ── Field ── */
    .auth-field { margin-bottom: 1.25rem; }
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
    .auth-alert-success {
      background: #F0FDF4;
      border: 1px solid #86EFAC;
      color: #15803D;
    }
    .auth-alert i { margin-top: 0.125rem; flex-shrink: 0; }
    .alert-link {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      margin-top: 0.625rem;
      font-weight: 700;
      color: #0F766E;
      text-decoration: none;
      font-size: 0.9375rem;
    }
    .alert-link:hover { text-decoration: underline; }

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
    @media (max-width: 900px) {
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
      .auth-input-icon { color: var(--dc-text-disabled); }
      .auth-input { background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text); &:focus { background: var(--dc-surface-raised); } &::placeholder { color: var(--dc-text-disabled); } }
      .auth-alert-error  { background: var(--dc-danger-light);  border-color: rgba(239,68,68,0.3);   color: var(--dc-danger-text); }
      .auth-alert-success { background: var(--dc-success-light); border-color: rgba(16,185,129,0.3); color: var(--dc-success-text); }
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
        Réinitialisez<br><span>votre mot</span><br>de passe.
      </h1>
      <p class="brand-sub">
        Pas d'inquiétude — ça arrive. Suivez les étapes
        pour récupérer l'accès à votre compte en quelques secondes.
      </p>

      <ul class="brand-steps">
        <li class="brand-step">
          <div class="brand-step-icon"><i class="bi bi-phone"></i></div>
          <div class="brand-step-text">
            <strong>Entrez votre numéro</strong>
            Renseignez le numéro associé à votre compte.
          </div>
        </li>
        <li class="brand-step">
          <div class="brand-step-icon"><i class="bi bi-chat-dots"></i></div>
          <div class="brand-step-text">
            <strong>Recevez un code SMS</strong>
            Un code à 6 chiffres vous sera envoyé instantanément.
          </div>
        </li>
        <li class="brand-step">
          <div class="brand-step-icon"><i class="bi bi-shield-check"></i></div>
          <div class="brand-step-text">
            <strong>Créez un nouveau mot de passe</strong>
            Sécurisez votre compte avec un mot de passe robuste.
          </div>
        </li>
      </ul>
    </div>

    <!-- Right form panel -->
    <div class="form-panel">
      <div class="form-header">
        <div class="form-icon">
          <i class="bi bi-lock-fill"></i>
        </div>
        <h2 class="form-title">Mot de passe oublié</h2>
        <p class="form-subtitle">
          Entrez votre numéro de téléphone et nous vous enverrons
          un code à 6 chiffres par SMS.
        </p>
      </div>

      @if (sent()) {
        <div class="auth-alert auth-alert-success">
          <i class="bi bi-check-circle-fill"></i>
          <div>
            Si ce numéro est enregistré, un code vous a été envoyé par SMS.
            <a class="alert-link" routerLink="/auth/reset-password"
              [queryParams]="{ phone: form.value.phoneNumber }">
              Entrer le code <i class="bi bi-arrow-right"></i>
            </a>
          </div>
        </div>

        <div class="back-link">
          <a routerLink="/auth/login">
            <i class="bi bi-arrow-left"></i>
            Retour à la connexion
          </a>
        </div>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()">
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
              <i class="bi bi-send-fill"></i>
            }
            Envoyer le code
          </button>
        </form>

        <div class="back-link">
          <a routerLink="/auth/login">
            <i class="bi bi-arrow-left"></i>
            Retour à la connexion
          </a>
        </div>
      }
    </div>
  `,
})
export class ForgotPasswordComponent {
  private readonly _auth = inject(AuthService);
  private readonly _fb   = inject(FormBuilder);

  readonly submitting  = signal(false);
  readonly sent        = signal(false);
  readonly serverError = signal<string | null>(null);

  readonly form = this._fb.group({
    phoneNumber: ['', [Validators.required, DcValidators.tunisianPhone]],
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set(null);

    this._auth.forgotPassword({ phoneNumber: this.form.value.phoneNumber! }).subscribe({
      next: () => {
        this.submitting.set(false);
        this.sent.set(true);
      },
      error: () => {
        this.submitting.set(false);
        // Generic message — backend never leaks whether phone is registered
        this.sent.set(true);
      },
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
