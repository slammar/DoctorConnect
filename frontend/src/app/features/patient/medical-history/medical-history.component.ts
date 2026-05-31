import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormArray, FormGroup, Validators } from '@angular/forms';
import { PatientService, MedicalHistory, MedicationDto, SurgeryDto } from '../../../core/services/patient.service';
import { NotificationService } from '../../../core/services/notification.service';

@Component({
  selector: 'dc-medical-history',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="fade-in-up">
      <h1 class="h4 fw-bold mb-4">
        <i class="bi bi-clipboard2-pulse me-2 text-primary"></i>Historique médical
      </h1>
      <p class="text-muted small mb-4">
        <i class="bi bi-lock-fill text-success me-1"></i>
        Ces informations sont chiffrées (AES-256) et uniquement accessibles par votre médecin traitant.
      </p>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else {
        <form [formGroup]="form" (ngSubmit)="save()">

          <!-- ── Chronic conditions ───────────────────────────────────────── -->
          <div class="card shadow-sm mb-3">
            <div class="card-header fw-semibold">
              <i class="bi bi-activity me-1"></i>Maladies chroniques
            </div>
            <div class="card-body">
              <div class="d-flex flex-wrap gap-2 mb-2">
                @for (tag of conditions; track $index) {
                  <span class="badge bg-primary bg-opacity-15 d-flex align-items-center gap-1">
                    {{ tag }}
                    <button type="button" class="btn-close btn-close-white" style="font-size:0.5rem"
                      (click)="removeTag(conditions, $index)"></button>
                  </span>
                }
              </div>
              <div class="d-flex gap-2">
                <input type="text" class="form-control form-control-sm"
                  placeholder="Ajouter une condition …"
                  [(ngModel)]="newCondition" [ngModelOptions]="{standalone:true}"
                  (keydown.enter)="$event.preventDefault(); addTag(conditions, newConditionSignal, 'newCondition')" />
                <button type="button" class="btn btn-outline-primary btn-sm"
                  (click)="addTag(conditions, newConditionSignal, 'newCondition')">
                  <i class="bi bi-plus-lg"></i>
                </button>
              </div>
            </div>
          </div>

          <!-- ── Allergies ───────────────────────────────────────────────── -->
          <div class="card shadow-sm mb-3">
            <div class="card-header fw-semibold">
              <i class="bi bi-exclamation-triangle me-1"></i>Allergies
            </div>
            <div class="card-body">
              <div class="d-flex flex-wrap gap-2 mb-2">
                @for (tag of allergies; track $index) {
                  <span class="badge bg-danger bg-opacity-15  d-flex align-items-center gap-1">
                    {{ tag }}
                    <button type="button" class="btn-close" style="font-size:0.5rem"
                      (click)="removeTag(allergies, $index)"></button>
                  </span>
                }
              </div>
              <div class="d-flex gap-2">
                <input type="text" class="form-control form-control-sm"
                  placeholder="Ajouter une allergie…"
                  [(ngModel)]="newAllergy" [ngModelOptions]="{standalone:true}"
                  (keydown.enter)="$event.preventDefault(); addTag(allergies, newAllergySignal, 'newAllergy')" />
                <button type="button" class="btn btn-outline-danger btn-sm"
                  (click)="addTag(allergies, newAllergySignal, 'newAllergy')">
                  <i class="bi bi-plus-lg"></i>
                </button>
              </div>
            </div>
          </div>

          <!-- ── Current medications ─────────────────────────────────────── -->
          <div class="card shadow-sm mb-3">
            <div class="card-header fw-semibold">
              <i class="bi bi-capsule me-1"></i>Médicaments actuels
            </div>
            <div class="card-body">
              @for (med of medicationsArray.controls; track $index) {
                <div [formGroup]="asGroup(med)" class="row g-2 mb-2 align-items-center">
                  <div class="col-sm-4">
                    <input type="text" class="form-control form-control-sm"
                      formControlName="name" placeholder="Médicament *" />
                  </div>
                  <div class="col-sm-3">
                    <input type="text" class="form-control form-control-sm"
                      formControlName="dose" placeholder="Dose" />
                  </div>
                  <div class="col-sm-4">
                    <input type="text" class="form-control form-control-sm"
                      formControlName="frequency" placeholder="Fréquence" />
                  </div>
                  <div class="col-sm-1">
                    <button type="button" class="btn btn-outline-danger btn-sm"
                      (click)="medicationsArray.removeAt($index)">
                      <i class="bi bi-trash3"></i>
                    </button>
                  </div>
                </div>
              }
              <button type="button" class="btn btn-outline-primary btn-sm"
                (click)="addMedication()">
                <i class="bi bi-plus-lg me-1"></i>Ajouter un médicament
              </button>
            </div>
          </div>

          <!-- ── Past surgeries ──────────────────────────────────────────── -->
          <div class="card shadow-sm mb-3">
            <div class="card-header fw-semibold">
              <i class="bi bi-scissors me-1"></i>Interventions chirurgicales passées
            </div>
            <div class="card-body">
              @for (surg of surgeriesArray.controls; track $index) {
                <div [formGroup]="asGroup(surg)" class="row g-2 mb-2 align-items-center">
                  <div class="col-sm-4">
                    <input type="text" class="form-control form-control-sm"
                      formControlName="name" placeholder="Opération *" />
                  </div>
                  <div class="col-sm-2">
                    <input type="number" class="form-control form-control-sm"
                      formControlName="year" placeholder="Année" min="1900" [max]="currentYear" />
                  </div>
                  <div class="col-sm-5">
                    <input type="text" class="form-control form-control-sm"
                      formControlName="notes" placeholder="Notes" />
                  </div>
                  <div class="col-sm-1">
                    <button type="button" class="btn btn-outline-danger btn-sm"
                      (click)="surgeriesArray.removeAt($index)">
                      <i class="bi bi-trash3"></i>
                    </button>
                  </div>
                </div>
              }
              <button type="button" class="btn btn-outline-primary btn-sm"
                (click)="addSurgery()">
                <i class="bi bi-plus-lg me-1"></i>Ajouter une intervention
              </button>
            </div>
          </div>

          <!-- ── Family history & notes ──────────────────────────────────── -->
          <div class="card shadow-sm mb-3">
            <div class="card-header fw-semibold">
              <i class="bi bi-people me-1"></i>Antécédents familiaux & notes
            </div>
            <div class="card-body row g-3">
              <div class="col-12">
                <label class="form-label small fw-medium">Antécédents familiaux</label>
                <textarea class="form-control" formControlName="familyHistory"
                  rows="3" maxlength="2000"
                  placeholder="Maladies héréditaires, antécédents familiaux significatifs…"></textarea>
              </div>
              <div class="col-12">
                <label class="form-label small fw-medium">Notes supplémentaires</label>
                <textarea class="form-control" formControlName="notes"
                  rows="3" maxlength="2000"
                  placeholder="Informations complémentaires pour le médecin…"></textarea>
              </div>
            </div>
          </div>

          @if (error()) {
            <div class="alert alert-danger py-2 small">{{ error() }}</div>
          }

          <button type="submit" class="btn btn-primary"
            [disabled]="saving() || form.pristine">
            @if (saving()) {
              <span class="spinner-border spinner-border-sm me-1"></span>
            }
            <i class="bi bi-floppy me-1"></i>Enregistrer l'historique médical
          </button>
        </form>
      }
    </div>
  `,
})
export class MedicalHistoryComponent implements OnInit {
  private readonly _service       = inject(PatientService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroyRef    = inject(DestroyRef);
  private readonly _fb            = inject(FormBuilder);

  readonly loading = signal(false);
  readonly saving  = signal(false);
  readonly error   = signal<string | null>(null);

  readonly currentYear = new Date().getFullYear();

  conditions: string[] = [];
  allergies:  string[] = [];

  newCondition = '';
  newAllergy   = '';
  readonly newConditionSignal = signal('');
  readonly newAllergySignal   = signal('');

  readonly form = this._fb.group({
    familyHistory: ['', Validators.maxLength(2000)],
    notes:         ['', Validators.maxLength(2000)],
    medications:   this._fb.array([]),
    surgeries:     this._fb.array([]),
  });

  get medicationsArray(): FormArray { return this.form.get('medications') as FormArray; }
  get surgeriesArray():   FormArray { return this.form.get('surgeries')   as FormArray; }

  asGroup(c: any): FormGroup { return c as FormGroup; }

  ngOnInit(): void {
    this.loading.set(true);
    this._service
      .getMedicalHistory()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (h) => {
          this._patch(h);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  addTag(arr: string[], sig: ReturnType<typeof signal<string>>, prop: 'newCondition' | 'newAllergy'): void {
    const val = (this[prop] as string).trim();
    if (val && !arr.includes(val)) {
      arr.push(val);
      (this as any)[prop] = '';
      sig.set('');
      this.form.markAsDirty();
    }
  }

  removeTag(arr: string[], index: number): void {
    arr.splice(index, 1);
    this.form.markAsDirty();
  }

  addMedication(): void {
    this.medicationsArray.push(this._fb.group({
      name:      ['', Validators.required],
      dose:      [''],
      frequency: [''],
    }));
  }

  addSurgery(): void {
    this.surgeriesArray.push(this._fb.group({
      name:  ['', Validators.required],
      year:  [null, [Validators.min(1900), Validators.max(this.currentYear)]],
      notes: [''],
    }));
  }

  save(): void {
    if (this.saving()) return;
    this.saving.set(true);
    this.error.set(null);

    const v = this.form.value;
    const payload: MedicalHistory = {
      chronicConditions:  [...this.conditions],
      allergies:          [...this.allergies],
      currentMedications: (v.medications ?? []).map((m: any): MedicationDto => ({
        name:      m.name,
        dose:      m.dose || undefined,
        frequency: m.frequency || undefined,
      })),
      pastSurgeries: (v.surgeries ?? []).map((s: any): SurgeryDto => ({
        name:  s.name,
        year:  s.year || undefined,
        notes: s.notes || undefined,
      })),
      familyHistory: v.familyHistory || undefined,
      notes:         v.notes || undefined,
    };

    this._service
      .updateMedicalHistory(payload)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.form.markAsPristine();
          this.saving.set(false);
          this._notifications.success('Historique médical enregistré.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Impossible de sauvegarder l\'historique.');
        },
      });
  }

  private _patch(h: MedicalHistory): void {
    this.conditions = [...(h.chronicConditions ?? [])];
    this.allergies  = [...(h.allergies ?? [])];

    this.medicationsArray.clear();
    (h.currentMedications ?? []).forEach((m) => {
      this.medicationsArray.push(this._fb.group({
        name:      [m.name, Validators.required],
        dose:      [m.dose ?? ''],
        frequency: [m.frequency ?? ''],
      }));
    });

    this.surgeriesArray.clear();
    (h.pastSurgeries ?? []).forEach((s) => {
      this.surgeriesArray.push(this._fb.group({
        name:  [s.name, Validators.required],
        year:  [s.year ?? null, [Validators.min(1900), Validators.max(this.currentYear)]],
        notes: [s.notes ?? ''],
      }));
    });

    this.form.patchValue({
      familyHistory: h.familyHistory ?? '',
      notes:         h.notes ?? '',
    });
    this.form.markAsPristine();
  }
}
