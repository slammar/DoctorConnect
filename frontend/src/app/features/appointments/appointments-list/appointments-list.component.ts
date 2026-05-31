import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AppointmentSummary, AppointmentStatus, GetAppointmentsQuery } from '../../../core/models/appointment.model';
import { AppointmentStatusPipe } from '../../../shared/pipes/appointment-status.pipe';
import { PagedResult } from '../../../core/models/api-response.model';

@Component({
  selector: 'dc-appointments-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, FormsModule, AppointmentStatusPipe],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h1 class="h4 fw-bold mb-0">Mes rendez-vous</h1>
      <a class="btn btn-primary btn-sm" routerLink="/doctors">
        <i class="bi bi-plus-lg me-1"></i>Nouveau rendez-vous
      </a>
    </div>

    <!-- Filters -->
    <div class="card mb-4">
      <div class="card-body py-2">
        <div class="d-flex flex-wrap gap-2">
          @for (s of statuses; track s.value) {
            <button
              class="btn btn-sm"
              [class.btn-primary]="selectedStatus() === s.value"
              [class.btn-outline-secondary]="selectedStatus() !== s.value"
              (click)="filterByStatus(s.value)">
              {{ s.label }}
            </button>
          }
        </div>
      </div>
    </div>

    <!-- List -->
    @if (loading()) {
      <div class="text-center py-5">
        <div class="spinner-border text-primary"></div>
      </div>
    } @else if (!appointments().length) {
      <div class="text-center py-5 text-muted">
        <i class="bi bi-calendar-x display-4"></i>
        <p class="mt-3">Aucun rendez-vous trouvé.</p>
        <a class="btn btn-outline-primary" routerLink="/doctors">
          Prendre un rendez-vous
        </a>
      </div>
    } @else {
      <div class="row g-3">
        @for (apt of appointments(); track apt.id) {
          <div class="col-12">
            <div class="card fade-in-up">
              <div class="card-body">
                <div class="d-flex justify-content-between align-items-start">
                  <div>
                    <h6 class="mb-1 fw-semibold">{{ apt.doctor.fullName }}</h6>
                    <small class="text-muted">{{ apt.doctor.speciality }}</small>
                  </div>
                  <span
                    class="badge rounded-pill px-3 py-2"
                    [class]="apt.status | appointmentStatus:'cssClass'">
                    <i class="bi me-1" [class]="apt.status | appointmentStatus:'icon'"></i>
                    {{ apt.status | appointmentStatus }}
                  </span>
                </div>

                <div class="row mt-3 text-muted small">
                  <div class="col-auto">
                    <i class="bi bi-calendar3 me-1"></i>
                    {{ apt.scheduledAt | date:'dd MMMM yyyy':'':'fr' }}
                  </div>
                  <div class="col-auto">
                    <i class="bi bi-clock me-1"></i>
                    {{ apt.scheduledAt | date:'HH:mm' }}
                  </div>
                  @if (apt.isVirtual) {
                    <div class="col-auto">
                      <span class="badge bg-info text-dark">
                        <i class="bi bi-camera-video me-1"></i>Virtuel
                      </span>
                    </div>
                  }
                </div>

                @if (apt.reason) {
                  <p class="small text-muted mt-2 mb-0 text-truncate-2">{{ apt.reason }}</p>
                }

                <a
                  class="btn btn-outline-primary btn-sm mt-3"
                  [routerLink]="['/appointments', apt.id]">
                  Voir les détails
                </a>
              </div>
            </div>
          </div>
        }
      </div>

      <!-- Pagination -->
      @if (pagedResult()?.totalPages && pagedResult()!.totalPages > 1) {
        <nav class="mt-4" aria-label="Pagination">
          <ul class="pagination justify-content-center">
            <li class="page-item" [class.disabled]="!pagedResult()?.hasPreviousPage">
              <button class="page-link" (click)="goToPage(currentPage() - 1)">
                <i class="bi bi-chevron-left"></i>
              </button>
            </li>
            <li class="page-item disabled">
              <span class="page-link">
                Page {{ currentPage() }} / {{ pagedResult()?.totalPages }}
              </span>
            </li>
            <li class="page-item" [class.disabled]="!pagedResult()?.hasNextPage">
              <button class="page-link" (click)="goToPage(currentPage() + 1)">
                <i class="bi bi-chevron-right"></i>
              </button>
            </li>
          </ul>
        </nav>
      }
    }
  `,
})
export class AppointmentsListComponent implements OnInit {
  private readonly _appointmentService = inject(AppointmentService);
  private readonly _notifications      = inject(NotificationService);

  readonly loading        = signal(false);
  readonly appointments   = signal<AppointmentSummary[]>([]);
  readonly pagedResult    = signal<PagedResult<AppointmentSummary> | null>(null);
  readonly currentPage    = signal(1);
  readonly selectedStatus = signal<AppointmentStatus | undefined>(undefined);

  readonly statuses: { value: AppointmentStatus | undefined; label: string }[] = [
    { value: undefined,      label: 'Tous' },
    { value: 'Pending',      label: 'En attente' },
    { value: 'Confirmed',    label: 'Confirmés' },
    { value: 'Completed',    label: 'Terminés' },
    { value: 'Cancelled',    label: 'Annulés' },
    { value: 'Rescheduled',  label: 'Reprogrammés' },
  ];

  ngOnInit(): void {
    this.loadAppointments();
  }

  filterByStatus(status: AppointmentStatus | undefined): void {
    this.selectedStatus.set(status);
    this.currentPage.set(1);
    this.loadAppointments();
  }

  goToPage(page: number): void {
    this.currentPage.set(page);
    this.loadAppointments();
  }

  private loadAppointments(): void {
    this.loading.set(true);

    const query: GetAppointmentsQuery = {
      page:     this.currentPage(),
      pageSize: 10,
      status:   this.selectedStatus(),
    };

    this._appointmentService.getMyAppointments(query).subscribe({
      next: ({ result }) => {
        this.appointments.set(result.items);
        this.pagedResult.set(result);
        this.loading.set(false);
      },
      error: () => {
        this._notifications.error('Impossible de charger les rendez-vous.');
        this.loading.set(false);
      },
    });
  }
}
