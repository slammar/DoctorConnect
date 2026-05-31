import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Input,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AuthService } from '../../../core/services/auth.service';
import { AppointmentDetail } from '../../../core/models/appointment.model';
import { AppointmentStatusPipe } from '../../../shared/pipes/appointment-status.pipe';
import { CancelRescheduleModalComponent, CancelRescheduleMode } from '../../../shared/components/cancel-reschedule-modal/cancel-reschedule-modal.component';

@Component({
  selector: 'dc-appointment-detail',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, AppointmentStatusPipe, CancelRescheduleModalComponent],
  template: `
    @if (loading()) {
      <div class="text-center py-5">
        <div class="spinner-border text-primary"></div>
      </div>
    } @else if (appointment()) {
      <div class="fade-in-up">
        <div class="d-flex align-items-center gap-3 mb-4">
          <a class="btn btn-sm btn-outline-secondary" routerLink="/appointments">
            <i class="bi bi-arrow-left me-1"></i>Retour
          </a>
          <h1 class="h4 fw-bold mb-0">Détail du rendez-vous</h1>
          <span
            class="badge rounded-pill ms-auto px-3 py-2"
            [class]="appointment()!.status | appointmentStatus:'cssClass'">
            {{ appointment()!.status | appointmentStatus }}
          </span>
        </div>

        <div class="row g-4">
          <!-- Left card: patient info for Doctor, doctor info for Patient -->
          <div class="col-md-5">
            <div class="card h-100">
              @if (auth.userRole() === 'Doctor') {
                <div class="card-header"><i class="bi bi-person-fill me-2"></i>Patient</div>
                <div class="card-body">
                  <div class="d-flex align-items-center gap-3 mb-3">
                    <div class="rounded-circle d-flex align-items-center justify-content-center flex-shrink-0"
                         style="width:48px;height:48px;background:rgba(var(--dc-primary-rgb),.12)">
                      <i class="bi bi-person fs-5" style="color:var(--dc-primary)"></i>
                    </div>
                    <div>
                      <h5 class="fw-semibold mb-0">{{ appointment()!.patient.fullName }}</h5>
                      <p class="text-muted small mb-0">
                        @if (appointment()!.patient.gender !== null) {
                          {{ appointment()!.patient.gender === 0 ? 'Homme' : 'Femme' }}
                        }
                        @if (appointment()!.patient.dateOfBirth) {
                          @if (appointment()!.patient.gender !== null) { · }
                          {{ getAge(appointment()!.patient.dateOfBirth!) }} ans
                        }
                      </p>
                    </div>
                  </div>

                  @if (appointment()!.patient.phoneNumber) {
                    <p class="small mb-1">
                      <i class="bi bi-telephone me-2 text-muted"></i>{{ appointment()!.patient.phoneNumber }}
                    </p>
                  }
                  @if (appointment()!.patient.email) {
                    <p class="small mb-2">
                      <i class="bi bi-envelope me-2 text-muted"></i>{{ appointment()!.patient.email }}
                    </p>
                  }

                  @if (appointment()!.patient.bloodType || appointment()!.patient.allergies || appointment()!.patient.chronicConditions) {
                    <hr class="my-3">
                    <p class="small fw-semibold text-muted text-uppercase mb-2" style="letter-spacing:.05em;font-size:.7rem">
                      Informations médicales
                    </p>
                    @if (appointment()!.patient.bloodType) {
                      <p class="small mb-1">
                        <i class="bi bi-droplet-fill text-danger me-2"></i>
                        <strong>Groupe sanguin :</strong> {{ appointment()!.patient.bloodType }}
                      </p>
                    }
                    @if (appointment()!.patient.allergies) {
                      <p class="small mb-1">
                        <i class="bi bi-exclamation-triangle-fill text-warning me-2"></i>
                        <strong>Allergies :</strong> {{ appointment()!.patient.allergies }}
                      </p>
                    }
                    @if (appointment()!.patient.chronicConditions) {
                      <p class="small mb-0">
                        <i class="bi bi-heart-pulse me-2 text-danger"></i>
                        <strong>Maladies chroniques :</strong> {{ appointment()!.patient.chronicConditions }}
                      </p>
                    }
                  } @else {
                    <p class="small text-muted mb-0 mt-2">
                      <i class="bi bi-info-circle me-1"></i>Aucune information médicale renseignée.
                    </p>
                  }

                  @if (appointment()!.isFirstVisit) {
                    <div class="mt-3">
                      <span class="badge" style="background:var(--dc-warning-light);color:var(--dc-warning-text)">
                        <i class="bi bi-star me-1"></i>Première consultation
                      </span>
                    </div>
                  }
                </div>
              } @else {
                <div class="card-header">Médecin</div>
                <div class="card-body">
                  <h5 class="fw-semibold">{{ appointment()!.doctor.fullName }}</h5>
                  <p class="text-muted mb-1">{{ appointment()!.doctor.speciality }}</p>
                  @if (appointment()!.doctor.clinicName) {
                    <p class="small text-muted mb-1">
                      <i class="bi bi-hospital me-1"></i>{{ appointment()!.doctor.clinicName }}
                    </p>
                  }
                  @if (appointment()!.doctor.city) {
                    <p class="small text-muted mb-0">
                      <i class="bi bi-geo-alt me-1"></i>{{ appointment()!.doctor.city }}
                    </p>
                  }
                </div>
              }
            </div>
          </div>

          <!-- Appointment info -->
          <div class="col-md-7">
            <div class="card">
              <div class="card-header">Informations</div>
              <div class="card-body">
                <dl class="row mb-0">
                  <dt class="col-sm-5">Date &amp; Heure</dt>
                  <dd class="col-sm-7">
                    {{ appointment()!.scheduledAt | date:'EEEE dd MMMM yyyy':'':'fr' }}
                    à {{ appointment()!.scheduledAt | date:'HH:mm' }}
                  </dd>

                  <dt class="col-sm-5">Type</dt>
                  <dd class="col-sm-7">
                    @if (appointment()!.isVirtual) {
                      <span class="badge bg-info text-dark">
                        <i class="bi bi-camera-video me-1"></i>Virtuel
                      </span>
                    } @else {
                      <span class="badge bg-secondary">
                        <i class="bi bi-building me-1"></i>En personne
                      </span>
                    }
                  </dd>

                  @if (appointment()!.reason) {
                    <dt class="col-sm-5">Motif</dt>
                    <dd class="col-sm-7">{{ appointment()!.reason }}</dd>
                  }

                  @if (appointment()!.fee) {
                    <dt class="col-sm-5">Honoraires</dt>
                    <dd class="col-sm-7">{{ appointment()!.fee | number:'1.3-3' }} TND</dd>
                  }

                  @if (appointment()!.meetingLink) {
                    <dt class="col-sm-5">Lien vidéo</dt>
                    <dd class="col-sm-7">
                      <a [href]="appointment()!.meetingLink" target="_blank" rel="noopener">
                        <i class="bi bi-camera-video me-1"></i>Rejoindre
                      </a>
                    </dd>
                  }

                  @if (appointment()!.cancellationReason) {
                    <dt class="col-sm-5">Motif d'annulation</dt>
                    <dd class="col-sm-7 text-danger">{{ appointment()!.cancellationReason }}</dd>
                  }

                  @if (auth.userRole() === 'Patient') {
                    <dt class="col-sm-5 mt-2">Patient</dt>
                    <dd class="col-sm-7 mt-2">{{ appointment()!.patient.fullName }}</dd>
                  }

                  @if (appointment()!.notes) {
                    <dt class="col-sm-5 mt-2">Notes du médecin</dt>
                    <dd class="col-sm-7 mt-2">{{ appointment()!.notes }}</dd>
                  }
                </dl>
              </div>
            </div>
          </div>
        </div>

        <!-- Actions -->
        <div class="mt-4 d-flex flex-wrap gap-2">
          <!-- Doctor actions -->
          @if (auth.userRole() === 'Doctor') {
            @if (appointment()!.status === 'Pending') {
              <button class="btn btn-success" [disabled]="actionLoading()" (click)="confirmAppointment()">
                @if (actionLoading() === 'confirm') {
                  <span class="spinner-border spinner-border-sm me-1"></span>
                }
                <i class="bi bi-check-circle me-1"></i>Confirmer
              </button>
            }
            @if (appointment()!.status === 'Confirmed') {
              <button class="btn btn-primary" [disabled]="actionLoading()" (click)="completeAppointment()">
                @if (actionLoading() === 'complete') {
                  <span class="spinner-border spinner-border-sm me-1"></span>
                }
                <i class="bi bi-check2-all me-1"></i>Marquer terminé
              </button>
            }
          }

          <!-- Patient actions -->
          @if (auth.userRole() === 'Patient' && canReschedule()) {
            <button class="btn btn-outline-primary" (click)="openModal('reschedule')">
              <i class="bi bi-calendar-check me-1"></i>Replanifier
            </button>
          }

          <!-- Shared cancel -->
          @if (canCancel()) {
            <button class="btn btn-outline-danger" (click)="openModal('cancel')">
              <i class="bi bi-x-circle me-1"></i>Annuler ce rendez-vous
            </button>
          }
        </div>
      </div>
    }

    <!-- Cancel / Reschedule modal -->
    @if (modalMode()) {
      <dc-cancel-reschedule-modal
        [appointmentId]="id"
        [doctorId]="appointment()!.doctor.id"
        [mode]="modalMode()!"
        (closed)="modalMode.set(null)"
        (success)="onModalSuccess()">
      </dc-cancel-reschedule-modal>
    }
  `,
})
export class AppointmentDetailComponent implements OnInit {
  @Input() id!: string;

  private readonly _service       = inject(AppointmentService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroyRef    = inject(DestroyRef);
  readonly auth                   = inject(AuthService);

  readonly loading      = signal(false);
  readonly actionLoading = signal<string | null>(null);
  readonly appointment  = signal<AppointmentDetail | null>(null);
  readonly modalMode    = signal<CancelRescheduleMode | null>(null);

  ngOnInit(): void {
    this._load();
  }

  getAge(dateOfBirth: string): number {
    const dob = new Date(dateOfBirth);
    const today = new Date();
    let age = today.getFullYear() - dob.getFullYear();
    const m = today.getMonth() - dob.getMonth();
    if (m < 0 || (m === 0 && today.getDate() < dob.getDate())) age--;
    return age;
  }

  canCancel(): boolean {
    const apt = this.appointment();
    return !!(
      apt &&
      (apt.status === 'Pending' || apt.status === 'Confirmed') &&
      new Date(apt.scheduledAt).getTime() - Date.now() > 2 * 60 * 60 * 1000
    );
  }

  canReschedule(): boolean {
    const apt = this.appointment();
    return !!(
      apt &&
      (apt.status === 'Pending' || apt.status === 'Confirmed') &&
      new Date(apt.scheduledAt).getTime() - Date.now() > 2 * 60 * 60 * 1000
    );
  }

  openModal(mode: CancelRescheduleMode): void {
    this.modalMode.set(mode);
  }

  onModalSuccess(): void {
    this.modalMode.set(null);
    this._load();
  }

  confirmAppointment(): void {
    this.actionLoading.set('confirm');
    this._service.confirm(this.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (apt) => { this.appointment.set(apt); this.actionLoading.set(null); this._notifications.success('Rendez-vous confirmé.'); },
        error: () => { this.actionLoading.set(null); this._notifications.error('Impossible de confirmer ce rendez-vous.'); },
      });
  }

  completeAppointment(): void {
    this.actionLoading.set('complete');
    this._service.complete(this.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (apt) => { this.appointment.set(apt); this.actionLoading.set(null); this._notifications.success('Rendez-vous marqué terminé.'); },
        error: () => { this.actionLoading.set(null); this._notifications.error('Impossible de terminer ce rendez-vous.'); },
      });
  }

  private _load(): void {
    this.loading.set(true);
    this._service.getById(this.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next:  (apt) => { this.appointment.set(apt); this.loading.set(false); },
        error: () => { this._notifications.error('Rendez-vous introuvable.'); this.loading.set(false); },
      });
  }
}
