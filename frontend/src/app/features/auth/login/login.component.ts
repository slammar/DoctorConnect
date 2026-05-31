import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterModule, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { DcValidators } from '../../../shared/validators/custom.validators';
import { ApiResponse } from '../../../core/models/api-response.model';
import { AuthResponse } from '../../../core/models/auth.model';

@Component({
  selector: 'dc-login',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  styles: [`
    :host { display: flex; min-height: 100dvh; }

    /* ── Left branding panel ─────────────────────────────────────────────── */
    .brand-panel {
      flex: 1;
      background: linear-gradient(160deg, #134E4A 0%, #0F766E 55%, #14B8A6 100%);
      display: flex;
      flex-direction: column;
      justify-content: center;
      padding: 3.5rem 3rem;
      position: relative;
      overflow: hidden;
      @media (max-width: 900px) { display: none; }
    }
    .brand-circle {
      position: absolute;
      border-radius: 50%;
      background: rgba(255,255,255,0.06);
      pointer-events: none;
    }
    .brand-logo {
      display: flex; align-items: center; gap: 0.75rem;
      margin-bottom: 3rem;
      text-decoration: none;
    }
    .logo-icon {
      width: 46px; height: 46px; border-radius: 12px;
      background: rgba(255,255,255,0.18);
      backdrop-filter: blur(8px);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.375rem; color: #fff;
    }
    .logo-text {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.3125rem; font-weight: 700; color: #fff;
      letter-spacing: -0.02em;
    }
    .brand-headline {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 2.75rem; font-weight: 800;
      color: #fff; letter-spacing: -0.03em;
      line-height: 1.15; margin-bottom: 1.25rem;
    }
    .brand-sub {
      color: rgba(255,255,255,0.72);
      font-size: 1.0625rem; line-height: 1.65;
      max-width: 400px; margin-bottom: 2.5rem;
    }
    .brand-features {
      list-style: none; padding: 0; margin: 0;
      display: flex; flex-direction: column; gap: 1rem;
      li {
        display: flex; align-items: center; gap: 1rem;
        color: rgba(255,255,255,0.88);
        font-size: 1rem;
      }
    }
    .feat-icon {
      width: 38px; height: 38px; border-radius: 10px;
      background: rgba(255,255,255,0.15);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.0625rem; color: #fff; flex-shrink: 0;
    }

    /* ── Right form panel ────────────────────────────────────────────────── */
    .form-panel {
      width: 500px; min-width: 500px;
      display: flex; flex-direction: column;
      justify-content: center;
      padding: 3rem 2.75rem;
      background: #fff;
      overflow-y: auto;
      @media (max-width: 900px) { width: 100%; min-width: 100%; padding: 2rem 1.25rem; }
    }

    .form-header {
      margin-bottom: 2rem;
      .mobile-logo {
        display: none; align-items: center; gap: 0.625rem;
        margin-bottom: 1.75rem; text-decoration: none;
        @media (max-width: 900px) { display: flex; }
        i { color: #0F766E; font-size: 1.5rem; }
        span {
          font-family: 'Plus Jakarta Sans', sans-serif;
          font-weight: 700; font-size: 1.125rem; color: #0F172A;
        }
      }
      h1 {
        font-family: 'Plus Jakarta Sans', sans-serif;
        font-size: 2rem; font-weight: 800;
        margin: 0 0 0.5rem; letter-spacing: -0.03em; color: #0F172A;
      }
      p { color: #64748B; font-size: 1rem; margin: 0; }
    }

    /* ── Role tabs ───────────────────────────────────────────────────────── */
    .role-tabs {
      display: flex; gap: 0.375rem;
      background: #F1F5F9;
      border-radius: 10px; padding: 0.3rem;
      margin-bottom: 2rem;
    }
    .role-tab {
      flex: 1; display: flex;
      align-items: center; justify-content: center; gap: 0.4rem;
      padding: 0.5625rem 0.75rem;
      border: none; background: transparent;
      border-radius: 7px;
      font-size: 0.9375rem; font-weight: 500;
      color: #64748B; cursor: pointer;
      transition: all 0.18s ease;
      i { font-size: 1.0625rem; }
      &.active {
        background: linear-gradient(135deg, #14B8A6, #0F766E);
        color: #fff; font-weight: 600;
        box-shadow: 0 2px 10px rgba(15,118,110,0.28);
      }
      &:not(.active):hover { background: #E2E8F0; color: #334155; }
    }

    /* ── Field groups ────────────────────────────────────────────────────── */
    .field-group { margin-bottom: 1.375rem; }
    .field-label {
      display: block;
      font-size: 0.9375rem; font-weight: 600;
      color: #0F172A; margin-bottom: 0.4375rem;
    }
    .input-wrap { position: relative; }
    .input-icon {
      position: absolute; left: 0.9375rem; top: 50%;
      transform: translateY(-50%);
      color: #94A3B8; font-size: 1.0625rem; pointer-events: none;
    }
    .auth-input {
      width: 100%;
      padding: 0.8125rem 0.9375rem 0.8125rem 2.875rem;
      border: 1.5px solid #E2E8F0;
      border-radius: 10px;
      font-size: 1rem; color: #0F172A;
      background: #F8FAFC;
      outline: none;
      transition: all 0.15s ease;
      &:focus {
        border-color: #0F766E;
        background: #fff;
        box-shadow: 0 0 0 3px rgba(15,118,110,0.12);
      }
      &.is-invalid {
        border-color: #EF4444;
        &:focus { box-shadow: 0 0 0 3px rgba(239,68,68,0.12); }
      }
      &::placeholder { color: #CBD5E1; }
    }
    .toggle-pass {
      position: absolute; right: 0.9375rem; top: 50%;
      transform: translateY(-50%);
      background: none; border: none; cursor: pointer;
      color: #94A3B8; padding: 0; font-size: 1.0625rem;
      &:hover { color: #334155; }
    }
    .field-error {
      font-size: 0.875rem; color: #EF4444;
      margin-top: 0.375rem;
      display: flex; align-items: center; gap: 0.25rem;
    }
    .forgot-row {
      display: flex; justify-content: space-between; align-items: center;
      margin-bottom: 0.4375rem;
    }
    .forgot-link {
      font-size: 0.875rem; color: #0F766E;
      text-decoration: none; font-weight: 500;
      &:hover { text-decoration: underline; }
    }

    /* ── Submit ──────────────────────────────────────────────────────────── */
    .submit-btn {
      width: 100%; padding: 0.875rem;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      color: #fff; border: none; border-radius: 10px;
      font-size: 1.0625rem; font-weight: 600;
      cursor: pointer;
      display: flex; align-items: center; justify-content: center; gap: 0.625rem;
      margin-top: 1.5rem;
      box-shadow: 0 4px 14px rgba(15,118,110,0.3);
      transition: all 0.2s ease;
      &:hover:not(:disabled) { opacity: 0.92; box-shadow: 0 6px 20px rgba(15,118,110,0.38); transform: translateY(-1px); }
      &:disabled { opacity: 0.6; cursor: not-allowed; transform: none; }
    }

    /* ── Footer ──────────────────────────────────────────────────────────── */
    .form-footer {
      text-align: center; margin-top: 2rem;
      font-size: 0.9375rem; color: #64748B;
      a { color: #0F766E; font-weight: 600; text-decoration: none; &:hover { text-decoration: underline; } }
    }

    /* ── Alert ───────────────────────────────────────────────────────────── */
    .alert-card {
      padding: 0.875rem 1rem; border-radius: 10px;
      font-size: 0.9375rem;
      display: flex; align-items: center; gap: 0.625rem;
      margin-bottom: 1rem;
      &.warning { background: #FEF3C7; color: #92400E; border-left: 3px solid #F59E0B; }
      &.danger   { background: #FEE2E2; color: #991B1B; border-left: 3px solid #EF4444; }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      .form-panel { background: var(--dc-surface); }
      .form-header { h1 { color: var(--dc-text); } p { color: var(--dc-text-muted); } .mobile-logo span { color: var(--dc-text); } }
      .field-label { color: var(--dc-text); }
      .role-tabs { background: var(--dc-surface-alt); }
      .role-tab { color: var(--dc-text-muted); &:not(.active):hover { background: var(--dc-surface-raised); color: var(--dc-text); } }
      .auth-input { background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text); &:focus { background: var(--dc-surface-raised); } &::placeholder { color: var(--dc-text-disabled); } }
      .input-icon { color: var(--dc-text-disabled); }
      .toggle-pass { color: var(--dc-text-disabled); &:hover { color: var(--dc-text-secondary); } }
      .form-footer { color: var(--dc-text-muted); }
      .alert-card {
        &.warning { background: var(--dc-warning-light); color: var(--dc-warning-text); }
        &.danger   { background: var(--dc-danger-light);  color: var(--dc-danger-text); }
      }
    }
  `],
  template: `
    <!-- Left branding panel -->
    <div class="brand-panel">
      <div class="brand-circle" style="width:360px;height:360px;bottom:-80px;right:-80px"></div>
      <div class="brand-circle" style="width:220px;height:220px;top:-40px;right:60px"></div>
      <div class="brand-circle" style="width:120px;height:120px;top:40%;left:-40px"></div>

      <a class="brand-logo" routerLink="/">
        <div class="logo-icon"><i class="bi bi-heart-pulse-fill"></i></div>
        <span class="logo-text">DoctorConnect</span>
      </a>

      <h2 class="brand-headline">Votre santé,<br>notre priorité.</h2>
      <p class="brand-sub">
        Prenez rendez-vous avec les meilleurs médecins en Tunisie, rapidement et en toute simplicité.
      </p>

      <ul class="brand-features">
        <li>
          <div class="feat-icon"><i class="bi bi-shield-check"></i></div>
          Médecins vérifiés et certifiés
        </li>
        <li>
          <div class="feat-icon"><i class="bi bi-calendar2-check"></i></div>
          Prise de rendez-vous en 2 clics
        </li>
        <li>
          <div class="feat-icon"><i class="bi bi-clock"></i></div>
          Disponible 24h/24, 7j/7
        </li>
      </ul>
    </div>

    <!-- Right form panel -->
    <div class="form-panel">
      <div class="form-header">
        <a class="mobile-logo" routerLink="/">
          <i class="bi bi-heart-pulse-fill"></i>
          <span>DoctorConnect</span>
        </a>
        <h1>Connexion</h1>
        <p>Accédez à votre espace DoctorConnect.</p>
      </div>

      <!-- Role tabs -->
      <div class="role-tabs" role="tablist">
        <button class="role-tab" [class.active]="roleTab() === 'Patient'"
          (click)="roleTab.set('Patient')" role="tab">
          <i class="bi bi-person-heart"></i>Patient
        </button>
        <button class="role-tab" [class.active]="roleTab() === 'Doctor'"
          (click)="roleTab.set('Doctor')" role="tab">
          <i class="bi bi-person-badge"></i>Médecin
        </button>
        <button class="role-tab" [class.active]="roleTab() === 'Admin'"
          (click)="roleTab.set('Admin')" role="tab">
          <i class="bi bi-shield-lock"></i>Admin
        </button>
      </div>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>

        <!-- Identifier -->
        <div class="field-group">
          <label class="field-label" for="email">
            @if (roleTab() === 'Patient') { Téléphone ou email } @else { Email professionnel }
          </label>
          <div class="input-wrap">
            <i class="bi input-icon"
               [class]="roleTab() === 'Patient' ? 'bi-telephone' : 'bi-envelope'"></i>
            <input
              id="email" type="text" class="auth-input"
              formControlName="email"
              [class.is-invalid]="isInvalid('email')"
              [placeholder]="roleTab() === 'Patient' ? '+216 XX XXX XXX ou email' : 'medecin@example.tn'"
              autocomplete="username" />
          </div>
          @if (isInvalid('email')) {
            <div class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('email') }}
            </div>
          }
        </div>

        <!-- Password -->
        <div class="field-group">
          <div class="forgot-row">
            <label class="field-label" style="margin:0" for="password">Mot de passe</label>
            <a class="forgot-link" routerLink="/auth/forgot-password">Mot de passe oublié ?</a>
          </div>
          <div class="input-wrap">
            <i class="bi bi-lock input-icon"></i>
            <input
              id="password" class="auth-input"
              [type]="showPassword() ? 'text' : 'password'"
              formControlName="password"
              [class.is-invalid]="isInvalid('password')"
              placeholder="••••••••"
              autocomplete="current-password" />
            <button type="button" class="toggle-pass"
              (click)="togglePassword()"
              [title]="showPassword() ? 'Masquer' : 'Afficher'">
              <i class="bi" [class]="showPassword() ? 'bi-eye-slash' : 'bi-eye'"></i>
            </button>
          </div>
          @if (isInvalid('password')) {
            <div class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('password') }}
            </div>
          }
        </div>

        @if (sessionExpired()) {
          <div class="alert-card warning">
            <i class="bi bi-clock-history"></i>
            Votre session a expiré. Veuillez vous reconnecter.
          </div>
        }
        @if (serverError()) {
          <div class="alert-card danger">
            <i class="bi bi-exclamation-triangle-fill"></i>{{ serverError() }}
          </div>
        }

        <button type="submit" class="submit-btn" [disabled]="submitting()">
          @if (submitting()) {
            <span class="spinner-border spinner-border-sm"></span>
          } @else {
            <i class="bi bi-arrow-right-circle-fill"></i>
          }
          Se connecter
        </button>
      </form>

      <div class="form-footer">
        Pas encore de compte ? <a routerLink="/auth/register">Créer un compte</a>
      </div>
    </div>
  `,
})
export class LoginComponent implements OnInit {
  private readonly _auth   = inject(AuthService);
  private readonly _router = inject(Router);
  private readonly _route  = inject(ActivatedRoute);
  private readonly _fb     = inject(FormBuilder);

  readonly submitting     = signal(false);
  readonly serverError    = signal<string | null>(null);
  readonly sessionExpired = signal(false);
  readonly showPassword   = signal(false);
  readonly roleTab        = signal<'Patient' | 'Doctor' | 'Admin'>('Patient');

  ngOnInit(): void {
    if (this._route.snapshot.queryParamMap.get('reason') === 'session_expired') {
      this.sessionExpired.set(true);
    }
  }

  readonly form = this._fb.group({
    email:    ['', [Validators.required, DcValidators.emailOrPhone]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.submitting.set(true);
    this.serverError.set(null);
    this._auth.login({ email: this.form.value.email!, password: this.form.value.password! }).subscribe({
      next: () => {
        const returnUrl = this._route.snapshot.queryParamMap.get('returnUrl');
        if (returnUrl) {
          this._router.navigateByUrl(returnUrl);
        } else {
          const role = this._auth.currentUser()?.role;
          this._router.navigateByUrl(role === 'Admin' || role === 'Staff' ? '/admin' : '/dashboard');
        }
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        const body = err.error as ApiResponse<AuthResponse> | null;
        this.serverError.set(body?.message ?? 'Identifiants incorrects. Vérifiez vos informations.');
      },
      complete: () => this.submitting.set(false),
    });
  }

  isInvalid(field: string): boolean {
    const ctrl = this.form.get(field);
    return !!(ctrl?.invalid && ctrl.touched);
  }

  togglePassword(): void { this.showPassword.update(v => !v); }

  getMessage(field: string): string {
    return DcValidators.getMessage(this.form.get(field)?.errors ?? null);
  }
}
