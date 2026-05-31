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
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AppointmentSummary, AppointmentStatus } from '../../../core/models/appointment.model';
import { AppointmentStatusPipe } from '../../../shared/pipes/appointment-status.pipe';
import { CancelRescheduleModalComponent } from '../../../shared/components/cancel-reschedule-modal/cancel-reschedule-modal.component';

type DateFilter = 'today' | 'week' | 'month' | 'all';

@Component({
  selector: 'dc-doctor-appointments',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, RouterModule, AppointmentStatusPipe, CancelRescheduleModalComponent],
  template: `
    <div class="container-fluid py-3 fade-in-up">
      <h1 class="h4 fw-bold mb-4">
        <i class="bi bi-calendar2-week me-2 text-primary"></i>Rendez-vous patients
      </h1>

      <!-- Stats cards -->
      <div class="row g-3 mb-4">
        <div class="col-6 col-md-3">
          <div class="card text-center py-3">
            <div class="fs-3 fw-bold text-primary">{{ statToday() }}</div>
            <div class="small text-muted">Aujourd'hui</div>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="card text-center py-3">
            <div class="fs-3 fw-bold text-info">{{ statWeek() }}</div>
            <div class="small text-muted">Cette semaine</div>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="card text-center py-3">
            <div class="fs-3 fw-bold text-success">{{ statConfirmed() }}</div>
            <div class="small text-muted">Confirmés</div>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="card text-center py-3">
            <div class="fs-3 fw-bold text-warning">{{ statPending() }}</div>
            <div class="small text-muted">En attente</div>
          </div>
        </div>
      </div>

      <!-- Filters -->
      <div class="d-flex flex-wrap gap-2 align-items-center mb-3">
        <div class="btn-group btn-group-sm">
          @for (f of dateFilters; track f.value) {
            <button class="btn"
              [class.btn-primary]="dateFilter() === f.value"
              [class.btn-outline-secondary]="dateFilter() !== f.value"
              (click)="dateFilter.set(f.value)">
              {{ f.label }}
            </button>
          }
        </div>
        <select class="form-select form-select-sm" style="width:auto"
                [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
          <option value="">Tous les statuts</option>
          <option value="Pending">En attente</option>
          <option value="Confirmed">Confirmés</option>
          <option value="Completed">Terminés</option>
          <option value="Cancelled">Annulés</option>
          <option value="NoShow">Non présentés</option>
        </select>
        <span class="ms-auto text-muted small">{{ filtered().length }} rendez-vous</span>
      </div>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else if (!filtered().length) {
        <div class="text-center py-5 text-muted">
          <i class="bi bi-calendar-x fs-2 d-block mb-2"></i>
          Aucun rendez-vous pour cette période.
        </div>
      } @else {
        <div class="d-flex flex-column gap-3">
          @for (appt of filtered(); track appt.id) {
            <div class="card">
              <div class="card-body">
                <div class="d-flex align-items-start gap-3">
                  <!-- Avatar -->
                  <div class="rounded-circle bg-secondary bg-opacity-10 d-flex align-items-center justify-content-center flex-shrink-0"
                       style="width:48px;height:48px">
                    <i class="bi bi-person fs-5 text-secondary"></i>
                  </div>

                  <!-- Info -->
                  <div class="flex-grow-1 min-w-0">
                    <div class="d-flex align-items-center gap-2 flex-wrap">
                      <h6 class="mb-0 fw-semibold">Patient</h6>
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
                  <div class="d-flex gap-2 flex-shrink-0flex-wrap">
                    <a class="btn btn-sm btn-outline-secondary" [routerLink]="['/appointments', appt.id]">
                      <i class="bi bi-eye me-1"></i>Détails
                    </a>
                    @if (appt.status === 'Pending') {
                      <button class="btn btn-sm btn-success" [disabled]="actionLoading() === appt.id"
                              (click)="confirmAppt(appt)">
                        @if (actionLoading() === appt.id) { <span class="spinner-border spinner-border-sm"></span> }
                        @else { <i class="bi bi-check-circle me-1"></i>Confirmer }
                      </button>
                    }
                    @if (appt.status === 'Confirmed') {
                      <button class="btn btn-sm btn-primary" [disabled]="actionLoading() === appt.id"
                              (click)="completeAppt(appt)">
                        @if (actionLoading() === appt.id) { <span class="spinner-border spinner-border-sm"></span> }
                        @else { <i class="bi bi-check2-all me-1"></i>Terminer }
                      </button>
                    }
                    @if (appt.status === 'Pending' || appt.status === 'Confirmed') {
                      <button class="btn btn-sm btn-outline-danger" (click)="openCancelModal(appt)">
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
    </div>

    <!-- Cancel modal -->
    @if (cancelTarget()) {
      <dc-cancel-reschedule-modal
        [appointmentId]="cancelTarget()!.id"
        [doctorId]="cancelTarget()!.doctor.id"
        mode="cancel"
        (closed)="cancelTarget.set(null)"
        (success)="onCancelSuccess()">
      </dc-cancel-reschedule-modal>
    }
  `,
})
export class DoctorAppointmentsComponent implements OnInit {
  private readonly _apptSvc    = inject(AppointmentService);
  private readonly _notif      = inject(NotificationService);
  private readonly _destroyRef = inject(DestroyRef);

  readonly loading      = signal(true);
  readonly allAppts     = signal<AppointmentSummary[]>([]);
  readonly actionLoading = signal<string | null>(null);
  readonly cancelTarget  = signal<AppointmentSummary | null>(null);

  readonly dateFilter   = signal<DateFilter>('week');
  readonly statusFilter = signal<AppointmentStatus | ''>('');

  readonly dateFilters = [
    { value: 'today' as DateFilter, label: "Aujourd'hui" },
    { value: 'week'  as DateFilter, label: 'Cette semaine' },
    { value: 'month' as DateFilter, label: 'Ce mois' },
    { value: 'all'   as DateFilter, label: 'Tout' },
  ];

  readonly filtered = computed(() => {
    const now  = new Date();
    const appts = this.allAppts();
    const df   = this.dateFilter();
    const sf   = this.statusFilter();

    return appts.filter(a => {
      const d = new Date(a.scheduledAt);
      let matchDate = true;

      if (df === 'today') {
        matchDate = d.toDateString() === now.toDateString();
      } else if (df === 'week') {
        const startOfWeek = new Date(now);
        startOfWeek.setDate(now.getDate() - now.getDay() + 1);
        startOfWeek.setHours(0, 0, 0, 0);
        const endOfWeek = new Date(startOfWeek);
        endOfWeek.setDate(startOfWeek.getDate() + 6);
        endOfWeek.setHours(23, 59, 59, 999);
        matchDate = d >= startOfWeek && d <= endOfWeek;
      } else if (df === 'month') {
        matchDate = d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth();
      }

      const matchStatus = !sf || a.status === sf;
      return matchDate && matchStatus;
    });
  });

  readonly statToday = computed(() => {
    const today = new Date().toDateString();
    return this.allAppts().filter(a => new Date(a.scheduledAt).toDateString() === today).length;
  });

  readonly statWeek = computed(() => {
    const now = new Date();
    const startOfWeek = new Date(now);
    startOfWeek.setDate(now.getDate() - now.getDay() + 1);
    startOfWeek.setHours(0, 0, 0, 0);
    const endOfWeek = new Date(startOfWeek);
    endOfWeek.setDate(startOfWeek.getDate() + 6);
    return this.allAppts().filter(a => {
      const d = new Date(a.scheduledAt);
      return d >= startOfWeek && d <= endOfWeek;
    }).length;
  });

  readonly statConfirmed = computed(() =>
    this.allAppts().filter(a => a.status === 'Confirmed').length
  );

  readonly statPending = computed(() =>
    this.allAppts().filter(a => a.status === 'Pending').length
  );

  ngOnInit(): void {
    this._load();
  }

  confirmAppt(appt: AppointmentSummary): void {
    this.actionLoading.set(appt.id);
    this._apptSvc.confirm(appt.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this._notif.success('Rendez-vous confirmé.');
          this._patchStatus(appt.id, 'Confirmed');
          this.actionLoading.set(null);
        },
        error: () => {
          this._notif.error('Impossible de confirmer ce rendez-vous.');
          this.actionLoading.set(null);
        },
      });
  }

  completeAppt(appt: AppointmentSummary): void {
    this.actionLoading.set(appt.id);
    this._apptSvc.complete(appt.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this._notif.success('Rendez-vous marqué terminé.');
          this._patchStatus(appt.id, 'Completed');
          this.actionLoading.set(null);
        },
        error: () => {
          this._notif.error('Impossible de terminer ce rendez-vous.');
          this.actionLoading.set(null);
        },
      });
  }

  openCancelModal(appt: AppointmentSummary): void {
    this.cancelTarget.set(appt);
  }

  onCancelSuccess(): void {
    const id = this.cancelTarget()?.id ?? '';
    this.cancelTarget.set(null);
    if (id) this._patchStatus(id, 'Cancelled');
  }

  private _load(): void {
    this.loading.set(true);
    this._apptSvc.getMyAppointments({ pageSize: 200 })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: ({ result }) => { this.allAppts.set(result.items); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }

  private _patchStatus(id: string, status: AppointmentStatus): void {
    this.allAppts.update(list =>
      list.map(a => a.id === id ? { ...a, status } : a)
    );
  }
}
