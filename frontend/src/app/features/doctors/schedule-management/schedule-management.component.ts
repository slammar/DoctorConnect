import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { switchMap } from 'rxjs';
import { DoctorService } from '../../../core/services/doctor.service';
import { NotificationService } from '../../../core/services/notification.service';
import {
  DoctorAvailability,
  Schedule,
  ScheduleSlotRequest,
} from '../../../core/models/doctor.model';

const DAY_NAMES = ['Dimanche', 'Lundi', 'Mardi', 'Mercredi', 'Jeudi', 'Vendredi', 'Samedi'];

const TEMPLATES = [
  { value: 0, label: 'Semaine standard (Lun–Ven 08–17)' },
  { value: 1, label: 'Horaire scindé (Lun–Ven 08–12 / 14–18)' },
  { value: 2, label: 'Clinique du week-end (Sam–Dim 09–13)' },
  { value: 3, label: 'Matinées uniquement (Lun–Sam 08–12)' },
  { value: 4, label: 'Soirées uniquement (Lun–Ven 17–21)' },
];

@Component({
  selector: 'dc-schedule-management',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="container-fluid py-3">
      <div class="d-flex align-items-center justify-content-between mb-4">
        <h1 class="h4 fw-bold mb-0">
          <i class="bi bi-calendar-week me-2 text-primary"></i>Gestion des horaires
        </h1>
      </div>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else {
        <div class="row g-4">

          <!-- ── Left: Add / Edit slot ──────────────────────────────────── -->
          <div class="col-lg-4">

            <!-- Apply template card -->
            <div class="card mb-3">
              <div class="card-header fw-semibold">
                <i class="bi bi-magic me-1"></i>Appliquer un modèle
              </div>
              <div class="card-body">
                <p class="small text-muted mb-3">
                  Remplace tous vos créneaux par un planning prédéfini.
                </p>
                <select class="form-select form-select-sm mb-3"
                  [value]="selectedTemplate()"
                  (change)="selectedTemplate.set(+$any($event.target).value)">
                  @for (t of templates; track t.value) {
                    <option [value]="t.value">{{ t.label }}</option>
                  }
                </select>
                <button class="btn btn-outline-primary btn-sm w-100"
                  [disabled]="applyingTemplate()"
                  (click)="applyTemplate()">
                  @if (applyingTemplate()) {
                    <span class="spinner-border spinner-border-sm me-1"></span>
                  } @else {
                    <i class="bi bi-lightning me-1"></i>
                  }
                  Appliquer
                </button>
              </div>
            </div>

            <!-- Add / Edit slot card -->
            <div class="card">
              <div class="card-header fw-semibold">
                @if (editingSlotId()) {
                  <i class="bi bi-pencil me-1"></i>Modifier le créneau
                } @else {
                  <i class="bi bi-plus-circle me-1"></i>Ajouter un créneau
                }
              </div>
              <div class="card-body">
                <form [formGroup]="slotForm" (ngSubmit)="submitSlot()">
                  <div class="mb-2">
                    <label class="form-label small fw-medium">Jour</label>
                    <select class="form-select form-select-sm" formControlName="dayOfWeek">
                      @for (day of dayNames; track $index) {
                        <option [value]="$index">{{ day }}</option>
                      }
                    </select>
                  </div>
                  <div class="mb-2">
                    <label class="form-label small fw-medium">Début</label>
                    <input type="time" class="form-control form-control-sm"
                      [class.is-invalid]="isInvalid('startTime')"
                      formControlName="startTime" />
                    @if (isInvalid('startTime')) {
                      <div class="invalid-feedback">Requis</div>
                    }
                  </div>
                  <div class="mb-3">
                    <label class="form-label small fw-medium">Fin</label>
                    <input type="time" class="form-control form-control-sm"
                      [class.is-invalid]="isInvalid('endTime')"
                      formControlName="endTime" />
                    @if (isInvalid('endTime')) {
                      <div class="invalid-feedback">Requis</div>
                    }
                  </div>
                  @if (slotError()) {
                    <div class="alert alert-danger py-2 small">{{ slotError() }}</div>
                  }
                  <div class="d-flex gap-2">
                    <button type="submit" class="btn btn-primary btn-sm flex-grow-1"
                      [disabled]="savingSlot()">
                      @if (savingSlot()) {
                        <span class="spinner-border spinner-border-sm"></span>
                      } @else if (editingSlotId()) {
                        <i class="bi bi-floppy me-1"></i>Enregistrer
                      } @else {
                        <i class="bi bi-plus-lg me-1"></i>Ajouter
                      }
                    </button>
                    @if (editingSlotId()) {
                      <button type="button" class="btn btn-outline-secondary btn-sm"
                        (click)="cancelEdit()">
                        <i class="bi bi-x-lg"></i>
                      </button>
                    }
                  </div>
                </form>
              </div>
            </div>
          </div>

          <!-- ── Right: Schedule by day ─────────────────────────────────── -->
          <div class="col-lg-8">
            <div class="card">
              <div class="card-header fw-semibold">
                <i class="bi bi-calendar3 me-1"></i>Planning hebdomadaire
              </div>
              <div class="card-body">
                @if (loadingSchedule()) {
                  <div class="text-center py-3">
                    <div class="spinner-border spinner-border-sm text-primary"></div>
                  </div>
                } @else if (!schedule()?.slots?.length) {
                  <div class="text-center text-muted py-4">
                    <i class="bi bi-calendar-x display-6"></i>
                    <p class="mt-2 small">Aucun créneau défini. Ajoutez votre premier horaire.</p>
                  </div>
                } @else {
                  @for (day of scheduledDays(); track day.dow) {
                    <div class="mb-3">
                      <div class="small fw-semibold text-muted text-uppercase mb-1 ps-1">
                        {{ dayNames[day.dow] }}
                      </div>
                      <ul class="list-group list-group-flush border rounded">
                        @for (slot of day.slots; track slot.id) {
                          <li class="list-group-item d-flex justify-content-between align-items-center py-2 px-3"
                            [class.text-muted]="!slot.isActive"
                            [class.bg-light]="!slot.isActive">
                            <span class="small">
                              <i class="bi bi-clock me-1 text-primary" [class.text-muted]="!slot.isActive"></i>
                              {{ slot.startTime }} – {{ slot.endTime }}
                              @if (!slot.isActive) {
                                <span class="badge bg-secondary ms-2 fw-normal">inactif</span>
                              }
                            </span>
                            <div class="d-flex gap-1">
                              <button class="btn btn-outline-secondary btn-sm py-0 px-2"
                                title="Modifier" (click)="startEdit(slot)">
                                <i class="bi bi-pencil small"></i>
                              </button>
                              <button class="btn btn-sm py-0 px-2"
                                [class.btn-outline-warning]="slot.isActive"
                                [class.btn-outline-success]="!slot.isActive"
                                [title]="slot.isActive ? 'Désactiver' : 'Activer'"
                                [disabled]="togglingSlotId() === slot.id"
                                (click)="toggleSlot(slot.id)">
                                @if (togglingSlotId() === slot.id) {
                                  <span class="spinner-border spinner-border-sm" style="width:.75rem;height:.75rem"></span>
                                } @else if (slot.isActive) {
                                  <i class="bi bi-pause-circle small"></i>
                                } @else {
                                  <i class="bi bi-play-circle small"></i>
                                }
                              </button>
                              <button class="btn btn-outline-danger btn-sm py-0 px-2"
                                title="Supprimer"
                                [disabled]="deletingSlotId() === slot.id"
                                (click)="deleteSlot(slot.id)">
                                @if (deletingSlotId() === slot.id) {
                                  <span class="spinner-border spinner-border-sm" style="width:.75rem;height:.75rem"></span>
                                } @else {
                                  <i class="bi bi-trash3 small"></i>
                                }
                              </button>
                            </div>
                          </li>
                        }
                      </ul>
                    </div>
                  }
                }
              </div>
            </div>
          </div>

        </div>
      }
    </div>
  `,
})
export class ScheduleManagementComponent implements OnInit {
  private readonly _svc         = inject(DoctorService);
  private readonly _notif       = inject(NotificationService);
  private readonly _fb          = inject(FormBuilder);
  private readonly _destroyRef  = inject(DestroyRef);

  readonly loading          = signal(true);
  readonly loadingSchedule  = signal(false);
  readonly savingSlot       = signal(false);
  readonly deletingSlotId   = signal<string | null>(null);
  readonly togglingSlotId   = signal<string | null>(null);
  readonly editingSlotId    = signal<string | null>(null);
  readonly applyingTemplate = signal(false);
  readonly selectedTemplate = signal(0);
  readonly slotError        = signal<string | null>(null);

  readonly schedule     = signal<Schedule | null>(null);
  private _doctorId     = '';

  readonly dayNames  = DAY_NAMES;
  readonly templates = TEMPLATES;

  readonly slotForm = this._fb.group({
    dayOfWeek: [1 as number, Validators.required],
    startTime: ['08:00', Validators.required],
    endTime:   ['17:00', Validators.required],
  });

  readonly scheduledDays = computed(() => {
    const slots = this.schedule()?.slots ?? [];
    const map = new Map<number, DoctorAvailability[]>();
    for (const s of slots) {
      const arr = map.get(s.dayOfWeek) ?? [];
      arr.push(s);
      map.set(s.dayOfWeek, arr);
    }
    return Array.from(map.entries())
      .sort(([a], [b]) => a - b)
      .map(([dow, daySlots]) => ({
        dow,
        slots: [...daySlots].sort((a, b) => a.startTime.localeCompare(b.startTime)),
      }));
  });

  ngOnInit(): void {
    this._svc.getMyProfile()
      .pipe(
        takeUntilDestroyed(this._destroyRef),
        switchMap((profile) => {
          this._doctorId = profile.id;
          this.loading.set(false);
          this.loadingSchedule.set(true);
          return this._svc.getSchedule(profile.id);
        }),
      )
      .subscribe({
        next:  (s) => { this.schedule.set(s); this.loadingSchedule.set(false); },
        error: ()  => { this.loading.set(false); this.loadingSchedule.set(false); },
      });
  }

  isInvalid(field: string): boolean {
    const c = this.slotForm.get(field);
    return !!(c?.invalid && c.touched);
  }

  startEdit(slot: DoctorAvailability): void {
    this.editingSlotId.set(slot.id);
    this.slotError.set(null);
    this.slotForm.setValue({ dayOfWeek: slot.dayOfWeek, startTime: slot.startTime, endTime: slot.endTime });
  }

  cancelEdit(): void {
    this.editingSlotId.set(null);
    this.slotError.set(null);
    this.slotForm.reset({ dayOfWeek: 1, startTime: '08:00', endTime: '17:00' });
  }

  submitSlot(): void {
    if (this.slotForm.invalid) { this.slotForm.markAllAsTouched(); return; }

    const v   = this.slotForm.value;
    const req: ScheduleSlotRequest = { dayOfWeek: v.dayOfWeek!, startTime: v.startTime!, endTime: v.endTime! };
    const editId = this.editingSlotId();

    this.savingSlot.set(true);
    this.slotError.set(null);

    const obs = editId
      ? this._svc.updateSlot(this._doctorId, editId, req)
      : this._svc.addSlot(this._doctorId, req);

    obs.pipe(takeUntilDestroyed(this._destroyRef)).subscribe({
      next: (slot) => {
        this.schedule.update((s) => {
          if (!s) return s;
          const slots = editId
            ? s.slots.map((x) => (x.id === editId ? slot : x))
            : [...s.slots, slot];
          return { ...s, slots };
        });
        this.savingSlot.set(false);
        this.cancelEdit();
        this._notif.success(editId ? 'Créneau modifié.' : 'Créneau ajouté.');
      },
      error: (err) => {
        this.savingSlot.set(false);
        this.slotError.set(err.error?.message ?? 'Impossible de sauvegarder le créneau.');
      },
    });
  }

  toggleSlot(slotId: string): void {
    this.togglingSlotId.set(slotId);
    this._svc.toggleSlot(this._doctorId, slotId)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (updated) => {
          this.schedule.update((s) =>
            s ? { ...s, slots: s.slots.map((x) => (x.id === slotId ? updated : x)) } : s,
          );
          this.togglingSlotId.set(null);
        },
        error: (err) => {
          this.togglingSlotId.set(null);
          this._notif.error(err.error?.message ?? 'Impossible de modifier le créneau.');
        },
      });
  }

  deleteSlot(slotId: string): void {
    this.deletingSlotId.set(slotId);
    this._svc.deleteSlot(this._doctorId, slotId)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.schedule.update((s) =>
            s ? { ...s, slots: s.slots.filter((x) => x.id !== slotId) } : s,
          );
          this.deletingSlotId.set(null);
          this._notif.success('Créneau supprimé.');
        },
        error: (err) => {
          this.deletingSlotId.set(null);
          this._notif.error(err.error?.message ?? 'Impossible de supprimer le créneau.');
        },
      });
  }

  applyTemplate(): void {
    this.applyingTemplate.set(true);
    this._svc.applyTemplate(this._doctorId, this.selectedTemplate())
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (s) => {
          this.schedule.set(s);
          this.applyingTemplate.set(false);
          this._notif.success('Modèle de planning appliqué.');
        },
        error: (err) => {
          this.applyingTemplate.set(false);
          this._notif.error(err.error?.message ?? 'Impossible d\'appliquer le modèle.');
        },
      });
  }
}
