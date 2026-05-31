import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { DcValidators } from '../../../shared/validators/custom.validators';
import { UserRole } from '../../../core/models/auth.model';
import { SpecialtySelectComponent } from '../../../shared/components/specialty-select/specialty-select.component';

@Component({
  selector: 'dc-register',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, RouterModule, SpecialtySelectComponent],
  styles: [`
    :host { display: flex; min-height: 100dvh; }

    /* ── Left branding panel ─────────────────────────────────────────────── */
    .brand-panel {
      flex: 1;
      background: linear-gradient(160deg, #134E4A 0%, #0F766E 55%, #14B8A6 100%);
      display: flex; flex-direction: column; justify-content: center;
      padding: 3.5rem 3rem;
      position: sticky; top: 0; height: 100dvh; overflow: hidden;
      align-self: flex-start;
      @media (max-width: 900px) { display: none; }
    }
    .brand-circle {
      position: absolute; border-radius: 50%;
      background: rgba(255,255,255,0.06); pointer-events: none;
    }
    .brand-logo {
      display: flex; align-items: center; gap: 0.75rem;
      margin-bottom: 3rem; text-decoration: none;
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
      font-size: 1.3125rem; font-weight: 700; color: #fff; letter-spacing: -0.02em;
    }
    .brand-headline {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 2.75rem; font-weight: 800;
      color: #fff; letter-spacing: -0.03em; line-height: 1.15; margin-bottom: 1.25rem;
    }
    .brand-sub {
      color: rgba(255,255,255,0.72); font-size: 1.0625rem; line-height: 1.65;
      max-width: 400px; margin-bottom: 2.5rem;
    }
    .brand-features {
      list-style: none; padding: 0; margin: 0;
      display: flex; flex-direction: column; gap: 1rem;
      li { display: flex; align-items: center; gap: 1rem; color: rgba(255,255,255,0.88); font-size: 1rem; }
    }
    .feat-icon {
      width: 38px; height: 38px; border-radius: 10px;
      background: rgba(255,255,255,0.15);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.0625rem; color: #fff; flex-shrink: 0;
    }

    /* ── Right form panel ────────────────────────────────────────────────── */
    .form-panel {
      width: 560px; min-width: 560px;
      background: #fff;
      overflow-y: auto;
      padding: 3rem 2.75rem;
      display: flex; flex-direction: column; justify-content: flex-start;
      @media (max-width: 900px) { width: 100%; min-width: 100%; padding: 2rem 1.25rem; }
    }

    .form-header {
      margin-bottom: 2rem;
      .mobile-logo {
        display: none; align-items: center; gap: 0.625rem;
        margin-bottom: 1.75rem; text-decoration: none;
        @media (max-width: 900px) { display: flex; }
        i { color: #0F766E; font-size: 1.5rem; }
        span { font-family: 'Plus Jakarta Sans', sans-serif; font-weight: 700; font-size: 1.125rem; color: #0F172A; }
      }
      h1 {
        font-family: 'Plus Jakarta Sans', sans-serif;
        font-size: 2rem; font-weight: 800; margin: 0 0 0.5rem;
        letter-spacing: -0.03em; color: #0F172A;
      }
      p { color: #64748B; font-size: 1rem; margin: 0; }
    }

    /* ── Role selector ───────────────────────────────────────────────────── */
    .role-selector {
      margin-bottom: 1.75rem;
    }
    .role-selector-label {
      font-size: 0.9375rem; font-weight: 600; color: #0F172A; margin-bottom: 0.75rem;
    }
    .role-cards {
      display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem;
    }
    .role-card {
      display: flex; align-items: center; gap: 0.875rem;
      padding: 1rem 1.125rem;
      border: 2px solid #E2E8F0;
      border-radius: 12px;
      cursor: pointer;
      transition: all 0.15s ease;
      background: #F8FAFC;
      &:hover { border-color: #14B8A6; background: #F0FDFA; }
      &.selected {
        border-color: #0F766E;
        background: #F0FDFA;
        box-shadow: 0 0 0 3px rgba(15,118,110,0.1);
      }
    }
    .role-card-icon {
      width: 40px; height: 40px; border-radius: 10px;
      background: #CCFBF1;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.1875rem; color: #0F766E; flex-shrink: 0;
      .role-card.selected & { background: #0F766E; color: #fff; }
    }
    .role-card-body {
      .role-title { font-size: 0.9375rem; font-weight: 600; color: #0F172A; }
      .role-sub { font-size: 0.8rem; color: #64748B; margin-top: 2px; }
    }
    input[type=radio].d-none { display: none; }

    /* ── Form fields ─────────────────────────────────────────────────────── */
    .field-group { margin-bottom: 1.25rem; }
    .two-col { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .field-label {
      display: block; font-size: 0.9375rem; font-weight: 600;
      color: #0F172A; margin-bottom: 0.4375rem;
      .opt { font-size: 0.8125rem; font-weight: 400; color: #94A3B8; margin-left: 0.375rem; }
      .req { color: #EF4444; margin-left: 0.2rem; }
    }
    .auth-input, .auth-select, .auth-textarea {
      width: 100%;
      padding: 0.8125rem 0.9375rem;
      border: 1.5px solid #E2E8F0;
      border-radius: 10px;
      font-size: 1rem; color: #0F172A;
      background: #F8FAFC; outline: none;
      transition: all 0.15s ease;
      font-family: inherit;
      &:focus { border-color: #0F766E; background: #fff; box-shadow: 0 0 0 3px rgba(15,118,110,0.12); }
      &.is-invalid { border-color: #EF4444; &:focus { box-shadow: 0 0 0 3px rgba(239,68,68,0.12); } }
      &::placeholder { color: #CBD5E1; }
    }
    .auth-textarea { resize: vertical; min-height: 88px; }
    .field-hint { font-size: 0.8125rem; color: #94A3B8; margin-top: 0.3125rem; }
    .field-error {
      font-size: 0.875rem; color: #EF4444;
      margin-top: 0.375rem; display: flex; align-items: center; gap: 0.25rem;
    }

    /* ── Section divider ─────────────────────────────────────────────────── */
    .section-sep {
      display: flex; align-items: center; gap: 0.75rem;
      margin: 1.5rem 0 1.25rem;
      &::before, &::after { content: ''; flex: 1; height: 1px; background: #E2E8F0; }
      span { font-size: 0.75rem; font-weight: 700; letter-spacing: 0.08em; text-transform: uppercase; color: #94A3B8; white-space: nowrap; }
    }

    /* ── Info banner ─────────────────────────────────────────────────────── */
    .info-banner {
      display: flex; align-items: flex-start; gap: 0.75rem;
      padding: 0.875rem 1rem; border-radius: 10px;
      background: #EFF6FF; border-left: 3px solid #3B82F6;
      color: #1E40AF; font-size: 0.875rem; line-height: 1.5;
      margin-bottom: 1.25rem;
      i { flex-shrink: 0; font-size: 1rem; margin-top: 0.1rem; }
    }

    /* ── Error list ──────────────────────────────────────────────────────── */
    .error-list {
      padding: 0.875rem 1rem; border-radius: 10px;
      background: #FEE2E2; border-left: 3px solid #EF4444;
      color: #991B1B; font-size: 0.875rem; margin-bottom: 1rem;
      ul { margin: 0.25rem 0 0 1rem; padding: 0; }
    }

    /* ── Submit ──────────────────────────────────────────────────────────── */
    .submit-btn {
      width: 100%; padding: 0.875rem;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      color: #fff; border: none; border-radius: 10px;
      font-size: 1.0625rem; font-weight: 600; cursor: pointer;
      display: flex; align-items: center; justify-content: center; gap: 0.625rem;
      margin-top: 1.75rem;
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

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      .form-panel { background: var(--dc-surface); }
      .form-header { h1 { color: var(--dc-text); } p { color: var(--dc-text-muted); } }
      .field-label { color: var(--dc-text); }
      .role-tabs { background: var(--dc-surface-alt); }
      .role-tab { color: var(--dc-text-muted); &:not(.active):hover { background: var(--dc-surface-raised); color: var(--dc-text); } }
      .auth-input { background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text); &:focus { background: var(--dc-surface-raised); } &::placeholder { color: var(--dc-text-disabled); } }
      .input-icon { color: var(--dc-text-disabled); }
      .toggle-pass { color: var(--dc-text-disabled); &:hover { color: var(--dc-text-secondary); } }
      .form-footer { color: var(--dc-text-muted); }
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

      <h2 class="brand-headline">Rejoignez<br>DoctorConnect.</h2>
      <p class="brand-sub">
        Créez votre espace patient ou médecin en quelques minutes et accédez aux meilleurs soins.
      </p>

      <ul class="brand-features">
        <li>
          <div class="feat-icon"><i class="bi bi-person-check"></i></div>
          Inscription gratuite et rapide
        </li>
        <li>
          <div class="feat-icon"><i class="bi bi-lock"></i></div>
          Données sécurisées et confidentielles
        </li>
        <li>
          <div class="feat-icon"><i class="bi bi-search-heart"></i></div>
          Accès à des médecins qualifiés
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
        <h1>Créer un compte</h1>
        <p>Rejoignez notre réseau médical en Tunisie.</p>
      </div>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>

        <!-- Role selector -->
        <div class="role-selector">
          <div class="role-selector-label">Je suis</div>
          <div class="role-cards">
            <label class="role-card" [class.selected]="!isDoctor()" (click)="form.get('role')!.setValue('Patient')">
              <input type="radio" formControlName="role" value="Patient" class="d-none" />
              <div class="role-card-icon"><i class="bi bi-person-heart"></i></div>
              <div class="role-card-body">
                <div class="role-title">Patient</div>
                <div class="role-sub">Prenez des rendez-vous</div>
              </div>
            </label>
            <label class="role-card" [class.selected]="isDoctor()" (click)="form.get('role')!.setValue('Doctor')">
              <input type="radio" formControlName="role" value="Doctor" class="d-none" />
              <div class="role-card-icon"><i class="bi bi-hospital"></i></div>
              <div class="role-card-body">
                <div class="role-title">Médecin</div>
                <div class="role-sub">Gérez votre cabinet</div>
              </div>
            </label>
          </div>
        </div>

        <!-- Name row -->
        <div class="two-col">
          <div class="field-group">
            <label class="field-label" for="firstName">Prénom</label>
            <input id="firstName" type="text" class="auth-input"
              [class.is-invalid]="isInvalid('firstName')"
              formControlName="firstName" autocomplete="given-name" />
            @if (isInvalid('firstName')) {
              <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('firstName') }}</div>
            }
          </div>
          <div class="field-group">
            <label class="field-label" for="lastName">Nom</label>
            <input id="lastName" type="text" class="auth-input"
              [class.is-invalid]="isInvalid('lastName')"
              formControlName="lastName" autocomplete="family-name" />
            @if (isInvalid('lastName')) {
              <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('lastName') }}</div>
            }
          </div>
        </div>

        <!-- Gender selector -->
        <div class="field-group">
          <label class="field-label">Genre <span class="req">*</span></label>
          <div class="role-cards">
            <label class="role-card" [class.selected]="form.get('gender')?.value === 'Male'" (click)="form.get('gender')!.setValue('Male')">
              <input type="radio" formControlName="gender" value="Male" class="d-none" />
              <div class="role-card-icon"><i class="bi bi-gender-male"></i></div>
              <div class="role-card-body">
                <div class="role-title">Homme</div>
              </div>
            </label>
            <label class="role-card" [class.selected]="form.get('gender')?.value === 'Female'" (click)="form.get('gender')!.setValue('Female')">
              <input type="radio" formControlName="gender" value="Female" class="d-none" />
              <div class="role-card-icon"><i class="bi bi-gender-female"></i></div>
              <div class="role-card-body">
                <div class="role-title">Femme</div>
              </div>
            </label>
          </div>
          @if (isInvalid('gender')) {
            <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>Veuillez sélectionner votre genre.</div>
          }
        </div>

        <!-- Email -->
        <div class="field-group">
          <label class="field-label" for="email">
            Adresse e-mail
            @if (isDoctor()) { <span class="req">*</span> }
            @else { <span class="opt">(optionnel)</span> }
          </label>
          <input id="email" type="email" class="auth-input"
            [class.is-invalid]="isInvalid('email')"
            formControlName="email" autocomplete="email" />
          @if (isInvalid('email')) {
            <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('email') }}</div>
          }
        </div>

        <!-- Phone -->
        <div class="field-group">
          <label class="field-label" for="phoneNumber">
            Téléphone
            @if (!isDoctor()) { <span class="opt">(requis si pas d'email)</span> }
            @else { <span class="opt">(optionnel)</span> }
          </label>
          <input id="phoneNumber" type="tel" class="auth-input"
            [class.is-invalid]="isInvalid('phoneNumber')"
            formControlName="phoneNumber"
            placeholder="+216 XX XXX XXX" autocomplete="tel" />
          @if (isInvalid('phoneNumber')) {
            <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('phoneNumber') }}</div>
          }
        </div>

        <!-- Doctor-only fields -->
        @if (isDoctor()) {
          <div class="section-sep"><span>Informations professionnelles</span></div>

          <div class="field-group">
            <label class="field-label">Spécialité <span class="req">*</span></label>
            <dc-specialty-select formControlName="specialtyId" [class.is-invalid]="isInvalid('specialtyId')">
            </dc-specialty-select>
            @if (isInvalid('specialtyId')) {
              <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('specialtyId') }}</div>
            }
          </div>

          <div class="field-group">
            <label class="field-label" for="licenseNumber">
              Numéro de licence médicale <span class="req">*</span>
            </label>
            <input id="licenseNumber" type="text" class="auth-input"
              [class.is-invalid]="isInvalid('licenseNumber')"
              formControlName="licenseNumber" placeholder="Ex. OM-12345" />
            @if (isInvalid('licenseNumber')) {
              <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('licenseNumber') }}</div>
            }
          </div>

          <div class="two-col">
            <div class="field-group">
              <label class="field-label" for="clinicName">Cabinet / Clinique <span class="req">*</span></label>
              <input id="clinicName" type="text" class="auth-input"
                [class.is-invalid]="isInvalid('clinicName')"
                formControlName="clinicName" />
              @if (isInvalid('clinicName')) {
                <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('clinicName') }}</div>
              }
            </div>
            <div class="field-group">
              <label class="field-label" for="city">Ville <span class="req">*</span></label>
              <input id="city" type="text" class="auth-input"
                [class.is-invalid]="isInvalid('city')"
                formControlName="city" />
              @if (isInvalid('city')) {
                <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('city') }}</div>
              }
            </div>
          </div>

          <div class="field-group">
            <label class="field-label" for="biography">
              Biographie <span class="opt">(optionnel)</span>
            </label>
            <textarea id="biography" class="auth-textarea"
              formControlName="biography"
              placeholder="Décrivez votre expérience et vos domaines de compétence...">
            </textarea>
          </div>
        }

        <!-- Passwords -->
        <div class="section-sep"><span>Sécurité</span></div>

        <div class="field-group">
          <label class="field-label" for="password">Mot de passe</label>
          <input id="password" type="password" class="auth-input"
            [class.is-invalid]="isInvalid('password')"
            formControlName="password" autocomplete="new-password" />
          <div class="field-hint">Min. 8 caractères, majuscule, chiffre, symbole.</div>
          @if (isInvalid('password')) {
            <div class="field-error"><i class="bi bi-exclamation-circle-fill"></i>{{ getMessage('password') }}</div>
          }
        </div>

        <div class="field-group">
          <label class="field-label" for="confirmPassword">Confirmer le mot de passe</label>
          <input id="confirmPassword" type="password" class="auth-input"
            [class.is-invalid]="isInvalid('confirmPassword') || !!form.errors?.['mustMatch']"
            formControlName="confirmPassword" autocomplete="new-password" />
          @if (form.errors?.['mustMatch'] && form.get('confirmPassword')?.touched) {
            <div class="field-error">
              <i class="bi bi-exclamation-circle-fill"></i>Les mots de passe ne correspondent pas.
            </div>
          }
        </div>

        <!-- Doctor pending notice -->
        @if (isDoctor()) {
          <div class="info-banner">
            <i class="bi bi-info-circle-fill"></i>
            Votre compte médecin sera visible après vérification par notre équipe.
          </div>
        }

        <!-- Server errors -->
        @if (serverErrors().length) {
          <div class="error-list">
            <ul>
              @for (e of serverErrors(); track e) { <li>{{ e }}</li> }
            </ul>
          </div>
        }

        <button type="submit" class="submit-btn" [disabled]="submitting()">
          @if (submitting()) { <span class="spinner-border spinner-border-sm"></span> }
          @else { <i class="bi bi-person-plus-fill"></i> }
          Créer mon compte
        </button>

      </form>

      <div class="form-footer">
        Déjà inscrit ? <a routerLink="/auth/login">Se connecter</a>
      </div>
    </div>
  `,
})
export class RegisterComponent implements OnInit {
  private readonly _auth          = inject(AuthService);
  private readonly _router        = inject(Router);
  private readonly _notifications = inject(NotificationService);
  private readonly _fb            = inject(FormBuilder);

  readonly submitting   = signal(false);
  readonly serverErrors = signal<string[]>([]);

  readonly form = this._fb.group(
    {
      role:            ['Patient' as UserRole, Validators.required],
      firstName:       ['', [Validators.required, Validators.maxLength(100)]],
      lastName:        ['', [Validators.required, Validators.maxLength(100)]],
      gender:          ['', Validators.required],
      email:           ['', [Validators.email, Validators.maxLength(256)]],
      phoneNumber:     ['', [DcValidators.tunisianPhone]],
      specialtyId:     [''],
      licenseNumber:   ['', Validators.maxLength(50)],
      clinicName:      ['', Validators.maxLength(200)],
      city:            ['', Validators.maxLength(100)],
      biography:       ['', Validators.maxLength(2000)],
      password:        ['', [Validators.required, DcValidators.strongPassword]],
      confirmPassword: ['', Validators.required],
    },
    { validators: DcValidators.mustMatch('password', 'confirmPassword') },
  );

  ngOnInit(): void {
    this.form.get('role')!.valueChanges.subscribe((role) => {
      this._applyRoleValidators(role as UserRole);
    });
  }

  isDoctor(): boolean { return this.form.get('role')?.value === 'Doctor'; }

  submit(): void {
    this._applyRoleValidators(this.form.get('role')?.value as UserRole);
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.submitting.set(true);
    this.serverErrors.set([]);

    const v = this.form.value;
    const obs$ = this.isDoctor()
      ? this._auth.registerDoctor({
          firstName: v.firstName!, lastName: v.lastName!, email: v.email!,
          password: v.password!, confirmPassword: v.confirmPassword!,
          phoneNumber: v.phoneNumber || null, licenseNumber: v.licenseNumber!,
          specialtyId: v.specialtyId!, clinicName: v.clinicName!,
          city: v.city!, biography: v.biography || null,
          gender: v.gender!,
        })
      : this._auth.registerPatient({
          firstName: v.firstName!, lastName: v.lastName!,
          email: v.email || null, phoneNumber: v.phoneNumber || null,
          password: v.password!, confirmPassword: v.confirmPassword!,
          gender: v.gender!,
        });

    obs$.subscribe({
      next: () => {
        this._notifications.success(
          this.isDoctor()
            ? 'Compte médecin créé. En attente de vérification.'
            : 'Compte créé avec succès. Bienvenue !',
        );
        this._router.navigate(['/dashboard']);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        const body = err.error;
        if (body?.errors) {
          const msgs = Object.values(body.errors as Record<string, string[]>).flat();
          this.serverErrors.set(msgs);
        } else {
          this.serverErrors.set([body?.message ?? 'Une erreur est survenue.']);
        }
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

  private _applyRoleValidators(role: UserRole): void {
    const req: ValidatorFn[] = [Validators.required];
    if (role === 'Doctor') {
      this.form.get('email')!.addValidators([Validators.required, Validators.email]);
      this.form.get('specialtyId')!.addValidators(req);
      this.form.get('licenseNumber')!.addValidators(req);
      this.form.get('clinicName')!.addValidators(req);
      this.form.get('city')!.addValidators(req);
    } else {
      this.form.get('email')!.setValidators([Validators.email, Validators.maxLength(256)]);
      this.form.get('specialtyId')!.clearValidators();
      this.form.get('licenseNumber')!.clearValidators();
      this.form.get('clinicName')!.clearValidators();
      this.form.get('city')!.clearValidators();
    }
    ['email', 'specialtyId', 'licenseNumber', 'clinicName', 'city'].forEach((f) =>
      this.form.get(f)!.updateValueAndValidity({ emitEvent: false }),
    );
  }
}
