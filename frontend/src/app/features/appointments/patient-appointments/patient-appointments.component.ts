import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AppointmentService } from '../../../core/services/appointment.service';
import { AppointmentSummary } from '../../../core/models/appointment.model';
import { AppointmentStatusPipe } from '../../../shared/pipes/appointment-status.pipe';
import { CancelRescheduleModalComponent, CancelRescheduleMode } from '../../../shared/components/cancel-reschedule-modal/cancel-reschedule-modal.component';

type Tab = 'upcoming' | 'past' | 'cancelled';

@Component({
  selector: 'dc-patient-appointments',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, AppointmentStatusPipe, CancelRescheduleModalComponent],
  template: `
    <div class="container-fluid py-3 fade-in-up">
      <div class="d-flex align-items-center justify-content-between mb-4">
        <h1 class="h4 fw-bold mb-0">
          <i class="bi bi-calendar2-heart me-2 text-primary"></i>Mes rendez-vous
        </h1>
        <a class="btn btn-primary btn-sm" routerLink="/appointments/new">
          <i class="bi bi-plus-circle me-1"></i>Nouveau rendez-vous
        </a>
      </div>

      <!-- Tabs -->
      <ul class="nav nav-tabs mb-4">
        <li class="nav-item">
          <button class="nav-link" [class.active]="activeTab() === 'upcoming'" (click)="setTab('upcoming')">
            <i class="bi bi-calendar-check me-1"></i>À venir
            @if (upcoming().length) {
              <span class="badge bg-primary ms-1">{{ upcoming().length }}</span>
            }
          </button>
        </li>
        <li class="nav-item">
          <button class="nav-link" [class.active]="activeTab() === 'past'" (click)="setTab('past')">
            <i class="bi bi-clock-history me-1"></i>Passés
          </button>
        </li>
        <li class="nav-item">
          <button class="nav-link" [class.active]="activeTab() === 'cancelled'" (click)="setTab('cancelled')">
            <i class="bi bi-x-circle me-1"></i>Annulés
          </button>
        </li>
      </ul>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else {
        @if (!tabList().length) {
          <div class="text-center py-5 text-muted">
            <i class="bi bi-calendar-x fs-2 d-block mb-2"></i>
            @if (activeTab() === 'upcoming') { Aucun rendez-vous à venir. }
            @else if (activeTab() === 'past') { Aucun rendez-vous passé. }
            @else { Aucun rendez-vous annulé. }
          </div>
        } @else {
          <div class="d-flex flex-column gap-3">
            @for (appt of tabList(); track appt.id) {
              <div class="card">
                <div class="card-body">
                  <div class="d-flex align-items-start gap-3">
                    <!-- Avatar -->
                    <div class="rounded-circle bg-primary bg-opacity-10 d-flex align-items-center justify-content-center flex-shrink-0"
                         style="width:48px;height:48px">
                      <i class="bi bi-person-badge text-primary fs-5"></i>
                    </div>

                    <!-- Info -->
                    <div class="flex-grow-1 min-w-0">
                      <div class="d-flex align-items-center gap-2 flex-wrap">
                        <h6 class="mb-0 fw-semibold">Dr. {{ appt.doctor.fullName }}</h6>
                        <span class="text-muted small">·</span>
                        <span class="text-muted small">{{ appt.doctor.speciality }}</span>
                        <span class="badge rounded-pill ms-auto" [class]="appt.status | appointmentStatus:'cssClass'">
                          {{ appt.status | appointmentStatus }}
                        </span>
                      </div>
                      <div class="text-muted small mt-1">
                        <i class="bi bi-calendar3 me-1"></i>
                        {{ appt.scheduledAt | date:'EEEE dd MMMM yyyy':'':'fr' }}
                        à {{ appt.scheduledAt | date:'HH:mm' }}
                        @if (appt.isVirtual) {
                          <span class="ms-2 badge bg-info text-dark">
                            <i class="bi bi-camera-video me-1"></i>En ligne
                          </span>
                        }
                      </div>
                      @if (appt.reason) {
                        <p class="mb-0 small mt-1 text-truncate" style="max-width:420px">
                          <i class="bi bi-chat-text me-1 text-muted"></i>{{ appt.reason }}
                        </p>
                      }
                    </div>

                    <!-- Actions -->
                    <div class="d-flex gap-2 flex-shrink-0">
                      <a class="btn btn-sm btn-outline-secondary" [routerLink]="['/appointments', appt.id]">
                        <i class="bi bi-eye me-1"></i>Voir
                      </a>
                      @if (canReschedule(appt)) {
                        <button class="btn btn-sm btn-outline-primary" (click)="openModal(appt, 'reschedule')">
                          <i class="bi bi-calendar-check me-1"></i>Replanifier
                        </button>
                      }
                      @if (canCancel(appt)) {
                        <button class="btn btn-sm btn-outline-danger" (click)="openModal(appt, 'cancel')">
                          <i class="bi bi-x-circle me-1"></i>Annuler
                        </button>
                      }
                    </div>
                  </div>
                </div>
              </div>
            }
          </div>
        }
      }
    </div>

    <!-- Cancel / Reschedule modal -->
    @if (modalTarget()) {
      <dc-cancel-reschedule-modal
        [appointmentId]="modalTarget()!.appt.id"
        [doctorId]="modalTarget()!.appt.doctor.id"
        [mode]="modalTarget()!.mode"
        (closed)="modalTarget.set(null)"
        (success)="onModalSuccess()">
      </dc-cancel-reschedule-modal>
    }
  `,
})
export class PatientAppointmentsComponent implements OnInit {
  private readonly _apptSvc    = inject(AppointmentService);
  private readonly _destroyRef = inject(DestroyRef);

  readonly loading     = signal(true);
  readonly allAppts    = signal<AppointmentSummary[]>([]);
  readonly activeTab   = signal<Tab>('upcoming');
  readonly modalTarget = signal<{ appt: AppointmentSummary; mode: CancelRescheduleMode } | null>(null);

  readonly upcoming = computed(() => {
    const now = Date.now();
    return this.allAppts().filter(a =>
      (a.status === 'Pending' || a.status === 'Confirmed' || a.status === 'Rescheduled') &&
      new Date(a.scheduledAt).getTime() >= now
    );
  });

  readonly past = computed(() => {
    const now = Date.now();
    return this.allAppts().filter(a =>
      (a.status === 'Completed' || a.status === 'NoShow') ||
      ((a.status === 'Pending' || a.status === 'Confirmed' || a.status === 'Rescheduled') &&
       new Date(a.scheduledAt).getTime() < now)
    );
  });

  readonly cancelled = computed(() =>
    this.allAppts().filter(a => a.status === 'Cancelled')
  );

  readonly tabList = computed(() => {
    switch (this.activeTab()) {
      case 'upcoming':  return this.upcoming();
      case 'past':      return this.past();
      case 'cancelled': return this.cancelled();
    }
  });

  ngOnInit(): void {
    this._load();
  }

  setTab(tab: Tab): void {
    this.activeTab.set(tab);
  }

  canCancel(appt: AppointmentSummary): boolean {
    return (appt.status === 'Pending' || appt.status === 'Confirmed') &&
      new Date(appt.scheduledAt).getTime() - Date.now() > 2 * 60 * 60 * 1000;
  }

  canReschedule(appt: AppointmentSummary): boolean {
    return (appt.status === 'Pending' || appt.status === 'Confirmed') &&
      new Date(appt.scheduledAt).getTime() - Date.now() > 2 * 60 * 60 * 1000;
  }

  openModal(appt: AppointmentSummary, mode: CancelRescheduleMode): void {
    this.modalTarget.set({ appt, mode });
  }

  onModalSuccess(): void {
    this.modalTarget.set(null);
    this._load();
  }

  private _load(): void {
    this.loading.set(true);
    this._apptSvc.getMyAppointments({ pageSize: 100 })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: ({ result }) => { this.allAppts.set(result.items); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }
}
