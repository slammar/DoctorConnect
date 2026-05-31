import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { PatientService, PatientProfile, UpdatePatientProfileRequest } from '../../../core/services/patient.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ApiUrlPipe } from '../../../shared/pipes/api-url.pipe';

const LANGUAGES  = ['Français', 'Arabe'];
const BLOOD_TYPES = ['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'];
const GENDERS     = ['Homme', 'Femme'];

const BLOOD_BADGE: Record<string, string> = {
  'A+': '#ef4444', 'A-': '#f97316',
  'B+': '#3b82f6', 'B-': '#6366f1',
  'AB+': '#8b5cf6', 'AB-': '#a855f7',
  'O+': '#0f766e', 'O-': '#0d9488',
};

@Component({
  selector: 'dc-patient-profile',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule, DatePipe, ApiUrlPipe],
  styles: [`
    .profile-layout {
      display: grid;
      grid-template-columns: 300px 1fr;
      gap: 1.5rem;
      align-items: start;
    }
    @media (max-width: 768px) {
      .profile-layout { grid-template-columns: 1fr; }
    }

    /* ── Avatar ── */
    .avatar-wrap {
      position: relative;
      width: 96px;
      height: 96px;
      margin: 0 auto 1rem;
      cursor: pointer;
    }
    .avatar-img, .avatar-initials {
      width: 96px;
      height: 96px;
      border-radius: 50%;
      object-fit: cover;
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .avatar-initials {
      background: linear-gradient(135deg, var(--dc-primary-light, #0d9488), var(--dc-primary, #0f766e));
      font-size: 2rem;
      font-weight: 700;
      color: #fff;
      letter-spacing: -0.02em;
    }
    .avatar-overlay {
      position: absolute;
      inset: 0;
      border-radius: 50%;
      background: rgba(0,0,0,.45);
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      opacity: 0;
      transition: opacity .2s;
      color: #fff;
      font-size: .7rem;
      gap: 2px;
    }
    .avatar-wrap:hover .avatar-overlay { opacity: 1; }
    .avatar-overlay i { font-size: 1.3rem; }
    .avatar-uploading {
      position: absolute;
      inset: 0;
      border-radius: 50%;
      background: rgba(255,255,255,.7);
      display: flex;
      align-items: center;
      justify-content: center;
    }

    /* ── Profile card ── */
    .profile-card {
      background: var(--dc-surface, #fff);
      border: 1px solid var(--dc-border, #e5e7eb);
      border-radius: var(--dc-radius-lg, 12px);
      padding: 1.75rem 1.25rem;
      text-align: center;
    }
    .profile-name { font-size: 1.1rem; font-weight: 700; margin: 0 0 .2rem; color: var(--dc-text, #111827); }
    .profile-email { font-size: .8rem; color: var(--dc-text-muted, #6b7280); margin: 0 0 .1rem; word-break: break-all; }
    .profile-phone { font-size: .8rem; color: var(--dc-text-muted, #6b7280); margin: 0 0 .75rem; }

    .info-list { list-style: none; padding: 0; margin: 0; text-align: left; }
    .info-item {
      display: flex;
      align-items: flex-start;
      gap: .5rem;
      padding: .45rem 0;
      border-bottom: 1px solid var(--dc-border, #e5e7eb);
      font-size: .825rem;
      color: var(--dc-text, #111827);
      &:last-child { border-bottom: none; }
    }
    .info-icon { color: var(--dc-primary, #0f766e); font-size: .95rem; margin-top: .05rem; flex-shrink: 0; }
    .info-label { font-weight: 600; font-size: .7rem; text-transform: uppercase; letter-spacing: .04em; color: var(--dc-text-muted); display: block; }
    .blood-badge {
      display: inline-block;
      padding: .15rem .55rem;
      border-radius: 20px;
      font-size: .75rem;
      font-weight: 700;
      color: #fff;
    }
    .delete-avatar-btn {
      background: none;
      border: none;
      color: var(--dc-danger, #ef4444);
      font-size: .75rem;
      cursor: pointer;
      padding: 0;
      margin-top: .5rem;
      &:hover { text-decoration: underline; }
    }

    /* ── Edit form card ── */
    .form-card {
      background: var(--dc-surface, #fff);
      border: 1px solid var(--dc-border, #e5e7eb);
      border-radius: var(--dc-radius-lg, 12px);
      overflow: hidden;
    }
    .form-card-header {
      padding: .875rem 1.25rem;
      background: var(--dc-gray-50, #f9fafb);
      border-bottom: 1px solid var(--dc-border, #e5e7eb);
      font-weight: 600;
      font-size: .9rem;
      color: var(--dc-text, #111827);
    }
    .form-card-body { padding: 1.25rem; }
    .section-label {
      font-size: .7rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: .08em;
      color: var(--dc-text-muted, #6b7280);
      margin: 1.25rem 0 .75rem;
      padding-bottom: .4rem;
      border-bottom: 1px solid var(--dc-border, #e5e7eb);
      &:first-child { margin-top: 0; }
    }
  `],
  template: `
    <div class="fade-in-up">
      <h1 class="h4 fw-bold mb-4">
        <i class="bi bi-person-circle me-2" style="color:var(--dc-primary)"></i>Mon profil
      </h1>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border" style="color:var(--dc-primary)"></div>
        </div>
      } @else if (profile()) {

        <div class="profile-layout">

          <!-- ── Left: profile card ── -->
          <div class="profile-card">

            <!-- Avatar -->
            <div class="avatar-wrap" (click)="triggerUpload()" title="Changer la photo">
              @if (profile()!.profilePictureUrl) {
                <img class="avatar-img" [src]="profile()!.profilePictureUrl | apiUrl" alt="Photo de profil" />
              } @else {
                <div class="avatar-initials">{{ initials() }}</div>
              }
              <div class="avatar-overlay">
                <i class="bi bi-camera"></i>
                <span>Modifier</span>
              </div>
              @if (uploading()) {
                <div class="avatar-uploading">
                  <div class="spinner-border spinner-border-sm" style="color:var(--dc-primary)"></div>
                </div>
              }
            </div>

            <input #fileInput type="file" accept="image/jpeg,image/png,image/webp"
              class="d-none" (change)="onFileSelected($event)" />

            @if (profile()!.profilePictureUrl) {
              <div>
                <button class="delete-avatar-btn" (click)="$event.stopPropagation()">
                  <i class="bi bi-trash me-1"></i>Supprimer la photo
                </button>
              </div>
            }

            <!-- Name & contact -->
            <h2 class="profile-name mt-3">{{ profile()!.fullName }}</h2>
            @if (profile()!.email) {
              <p class="profile-email"><i class="bi bi-envelope me-1"></i>{{ profile()!.email }}</p>
            }
            @if (profile()!.phoneNumber) {
              <p class="profile-phone"><i class="bi bi-telephone me-1"></i>{{ profile()!.phoneNumber }}</p>
            }

            <!-- Info list -->
            <ul class="info-list mt-2">
              @if (profile()!.gender !== null && profile()!.gender !== undefined) {
                <li class="info-item">
                  <i class="bi bi-person info-icon"></i>
                  <div>
                    <span class="info-label">Genre</span>
                    {{ profile()!.gender === 0 ? 'Homme' : 'Femme' }}
                  </div>
                </li>
              }
              @if (profile()!.dateOfBirth) {
                <li class="info-item">
                  <i class="bi bi-calendar3 info-icon"></i>
                  <div>
                    <span class="info-label">Date de naissance</span>
                    {{ profile()!.dateOfBirth | date:'dd/MM/yyyy' }}
                  </div>
                </li>
              }
              @if (profile()!.bloodType) {
                <li class="info-item">
                  <i class="bi bi-droplet-fill info-icon" style="color:#ef4444"></i>
                  <div>
                    <span class="info-label">Groupe sanguin</span>
                    <span class="blood-badge" [style.background]="bloodColor(profile()!.bloodType!)">
                      {{ profile()!.bloodType }}
                    </span>
                  </div>
                </li>
              }
              @if (profile()!.city) {
                <li class="info-item">
                  <i class="bi bi-geo-alt info-icon"></i>
                  <div>
                    <span class="info-label">Ville</span>
                    {{ profile()!.city }}
                  </div>
                </li>
              }
              <li class="info-item">
                <i class="bi bi-translate info-icon"></i>
                <div>
                  <span class="info-label">Langue</span>
                  {{ profile()!.preferredLanguage === 0 ? 'Français' : 'Arabe' }}
                </div>
              </li>
              @if (profile()!.emergencyContactName) {
                <li class="info-item">
                  <i class="bi bi-person-exclamation info-icon"></i>
                  <div>
                    <span class="info-label">Contact d'urgence</span>
                    {{ profile()!.emergencyContactName }}
                    @if (profile()!.emergencyContactPhone) {
                      · {{ profile()!.emergencyContactPhone }}
                    }
                  </div>
                </li>
              }
              @if (profile()!.insuranceProvider) {
                <li class="info-item">
                  <i class="bi bi-shield-check info-icon"></i>
                  <div>
                    <span class="info-label">Assurance</span>
                    {{ profile()!.insuranceProvider }}
                    @if (profile()!.insuranceNumber) {
                      · {{ profile()!.insuranceNumber }}
                    }
                  </div>
                </li>
              }
            </ul>
          </div>

          <!-- ── Right: edit form ── -->
          <div class="form-card">
            <div class="form-card-header">
              <i class="bi bi-pencil me-2"></i>Modifier mon profil
            </div>
            <div class="form-card-body">
              <form [formGroup]="form" (ngSubmit)="save()">

                <p class="section-label">Coordonnées</p>
                <div class="row g-3">
                  <div class="col-12">
                    <label class="form-label small fw-medium" for="address">Adresse</label>
                    <input id="address" type="text" class="form-control"
                      formControlName="address" placeholder="Rue, quartier…" maxlength="300" />
                  </div>
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="city">Ville</label>
                    <input id="city" type="text" class="form-control"
                      formControlName="city" placeholder="Tunis" maxlength="100" />
                  </div>
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="preferredLanguage">Langue préférée</label>
                    <select id="preferredLanguage" class="form-select" formControlName="preferredLanguage">
                      @for (lang of languages; track $index) {
                        <option [value]="$index">{{ lang }}</option>
                      }
                    </select>
                  </div>
                </div>

                <p class="section-label">Informations médicales</p>
                <div class="row g-3">
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="bloodType">Groupe sanguin</label>
                    <select id="bloodType" class="form-select" formControlName="bloodType">
                      <option value="">— Non renseigné —</option>
                      @for (bt of bloodTypes; track bt) {
                        <option [value]="bt">{{ bt }}</option>
                      }
                    </select>
                  </div>
                  <div class="col-12">
                    <label class="form-label small fw-medium" for="allergies">Allergies</label>
                    <textarea id="allergies" class="form-control" rows="2"
                      formControlName="allergies"
                      placeholder="Ex : pénicilline, arachides, latex…"
                      maxlength="1000"></textarea>
                  </div>
                  <div class="col-12">
                    <label class="form-label small fw-medium" for="chronicConditions">Maladies chroniques</label>
                    <textarea id="chronicConditions" class="form-control" rows="2"
                      formControlName="chronicConditions"
                      placeholder="Ex : diabète, hypertension, asthme…"
                      maxlength="1000"></textarea>
                  </div>
                </div>

                <p class="section-label">Contact d'urgence</p>
                <div class="row g-3">
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="ecName">Nom</label>
                    <input id="ecName" type="text" class="form-control"
                      formControlName="emergencyContactName" placeholder="Nom du contact" maxlength="100" />
                  </div>
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="ecPhone">Téléphone</label>
                    <input id="ecPhone" type="tel" class="form-control"
                      formControlName="emergencyContactPhone" placeholder="+216 XX XXX XXX" maxlength="20" />
                  </div>
                </div>

                <p class="section-label">Assurance</p>
                <div class="row g-3">
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="insProvider">Prestataire</label>
                    <input id="insProvider" type="text" class="form-control"
                      formControlName="insuranceProvider" placeholder="CNAM, Bupa…" maxlength="100" />
                  </div>
                  <div class="col-sm-6">
                    <label class="form-label small fw-medium" for="insNumber">Numéro de contrat</label>
                    <input id="insNumber" type="text" class="form-control"
                      formControlName="insuranceNumber" placeholder="N° de police" maxlength="100" />
                  </div>
                </div>

                @if (error()) {
                  <div class="alert alert-danger py-2 small mt-3">{{ error() }}</div>
                }

                <div class="mt-4 d-flex gap-2">
                  <button type="submit" class="btn btn-primary"
                    [disabled]="saving() || form.pristine || form.invalid">
                    @if (saving()) {
                      <span class="spinner-border spinner-border-sm me-1"></span>
                    }
                    <i class="bi bi-floppy me-1"></i>Enregistrer
                  </button>
                  <button type="button" class="btn btn-outline-secondary"
                    (click)="reset()" [disabled]="saving()">
                    Annuler
                  </button>
                </div>

              </form>
            </div>
          </div>

        </div>
      }
    </div>
  `,
})
export class PatientProfileComponent implements OnInit {
  @ViewChild('fileInput') private _fileInput!: ElementRef<HTMLInputElement>;

  private readonly _service       = inject(PatientService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroyRef    = inject(DestroyRef);
  private readonly _fb            = inject(FormBuilder);

  readonly loading   = signal(false);
  readonly saving    = signal(false);
  readonly uploading = signal(false);
  readonly error     = signal<string | null>(null);
  readonly profile   = signal<PatientProfile | null>(null);

  readonly bloodTypes = BLOOD_TYPES;
  readonly languages  = LANGUAGES;

  readonly initials = computed(() => {
    const name = this.profile()?.fullName ?? '';
    return name.split(' ').slice(0, 2).map(w => w[0] ?? '').join('').toUpperCase();
  });

  readonly form = this._fb.group({
    bloodType:             [''],
    address:               ['', Validators.maxLength(300)],
    city:                  ['', Validators.maxLength(100)],
    allergies:             ['', Validators.maxLength(1000)],
    chronicConditions:     ['', Validators.maxLength(1000)],
    emergencyContactName:  ['', Validators.maxLength(100)],
    emergencyContactPhone: ['', Validators.maxLength(20)],
    insuranceProvider:     ['', Validators.maxLength(100)],
    insuranceNumber:       ['', Validators.maxLength(100)],
    preferredLanguage:     [0],
  });

  ngOnInit(): void {
    this.loading.set(true);
    this._service
      .getMyProfile()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (p) => { this.profile.set(p); this._patch(p); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }

  triggerUpload(): void {
    this._fileInput.nativeElement.click();
  }

  onFileSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;

    this.uploading.set(true);
    this._service
      .uploadAvatar(file)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (res) => {
          this.profile.update(p => p ? { ...p, profilePictureUrl: res.url } : p);
          this.uploading.set(false);
          this._notifications.success('Photo de profil mise à jour.');
        },
        error: (err) => {
          this.uploading.set(false);
          this._notifications.error(err.error?.message ?? 'Impossible d\'uploader la photo.');
        },
      });

    (event.target as HTMLInputElement).value = '';
  }

  bloodColor(bt: string): string {
    return BLOOD_BADGE[bt] ?? '#6b7280';
  }

  save(): void {
    if (this.form.invalid || this.form.pristine) return;
    this.saving.set(true);
    this.error.set(null);

    const v = this.form.value;
    const req: UpdatePatientProfileRequest = {
      bloodType:             v.bloodType             || undefined,
      address:               v.address               || undefined,
      city:                  v.city                  || undefined,
      allergies:             v.allergies             || undefined,
      chronicConditions:     v.chronicConditions     || undefined,
      emergencyContactName:  v.emergencyContactName  || undefined,
      emergencyContactPhone: v.emergencyContactPhone || undefined,
      insuranceProvider:     v.insuranceProvider     || undefined,
      insuranceNumber:       v.insuranceNumber       || undefined,
      preferredLanguage:     v.preferredLanguage     ?? undefined,
    };

    this._service
      .updateMyProfile(req)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (p) => {
          this.profile.set(p);
          this._patch(p);
          this.form.markAsPristine();
          this.saving.set(false);
          this._notifications.success('Profil mis à jour.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Impossible de sauvegarder le profil.');
        },
      });
  }

  reset(): void {
    const p = this.profile();
    if (p) this._patch(p);
  }

  private _patch(p: PatientProfile): void {
    this.form.patchValue({
      bloodType:             p.bloodType             ?? '',
      address:               p.address               ?? '',
      city:                  p.city                  ?? '',
      allergies:             p.allergies             ?? '',
      chronicConditions:     p.chronicConditions     ?? '',
      emergencyContactName:  p.emergencyContactName  ?? '',
      emergencyContactPhone: p.emergencyContactPhone ?? '',
      insuranceProvider:     p.insuranceProvider     ?? '',
      insuranceNumber:       p.insuranceNumber       ?? '',
      preferredLanguage:     p.preferredLanguage     ?? 0,
    });
    this.form.markAsPristine();
  }
}
