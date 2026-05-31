import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  EventEmitter,
  Input,
  OnInit,
  Output,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AvailabilityGridComponent } from '../availability-grid/availability-grid.component';
import { TimeSlot } from '../../../core/models/doctor.model';

export type CancelRescheduleMode = 'cancel' | 'reschedule';

@Component({
  selector: 'dc-cancel-reschedule-modal',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, AvailabilityGridComponent],
  template: `
    <div class="modal d-block" style="background:rgba(0,0,0,.45)" (click)="onBackdropClick($event)">
      <div class="modal-dialog modal-dialog-centered" (click)="$event.stopPropagation()">
        <div class="modal-content">

          <div class="modal-header">
            <h5 class="modal-title">
              @if (mode === 'cancel') {
                <i class="bi bi-x-circle text-danger me-2"></i>Annuler le rendez-vous
              } @else {
                <i class="bi bi-calendar-check text-primary me-2"></i>Replanifier le rendez-vous
              }
            </h5>
            <button type="button" class="btn-close" (click)="close()"></button>
          </div>

          <div class="modal-body">
            @if (mode === 'cancel') {
              <div class="mb-3">
                <label class="form-label fw-semibold">Motif d'annulation <span class="text-danger">*</span></label>
                <textarea
                  class="form-control"
                  rows="3"
                  [(ngModel)]="cancelReason"
                  placeholder="Décrivez brièvement le motif (min. 10 caractères)..."
                  maxlength="500">
                </textarea>
                @if (showReasonError()) {
                  <div class="form-text text-danger">
                    <i class="bi bi-exclamation-circle me-1"></i>Le motif doit contenir au moins 10 caractères.
                  </div>
                }
              </div>
            } @else {
              <p class="text-muted small mb-3">
                <i class="bi bi-info-circle me-1"></i>
                Sélectionnez une nouvelle date et un nouveau créneau.
              </p>
              <dc-availability-grid
                [doctorId]="doctorId"
                (slotSelected)="onSlotSelected($event)">
              </dc-availability-grid>
              @if (selectedSlot()) {
                <div class="alert alert-info mt-3 mb-0 py-2">
                  <i class="bi bi-check-circle me-1"></i>
                  Nouveau créneau : <strong>{{ selectedSlot()!.date | date:'dd/MM/yyyy' }}</strong>
                  à <strong>{{ selectedSlot()!.slot.startTime }}</strong>
                </div>
              }
            }
          </div>

          <div class="modal-footer">
            <button type="button" class="btn btn-outline-secondary" (click)="close()" [disabled]="submitting()">
              Annuler
            </button>
            <button
              type="button"
              class="btn"
              [class.btn-danger]="mode === 'cancel'"
              [class.btn-primary]="mode === 'reschedule'"
              [disabled]="submitting() || !canSubmit()"
              (click)="submit()">
              @if (submitting()) {
                <span class="spinner-border spinner-border-sm me-1"></span>
              }
              @if (mode === 'cancel') { Confirmer l'annulation }
              @else { Confirmer le replanification }
            </button>
          </div>

        </div>
      </div>
    </div>
  `,
})
export class CancelRescheduleModalComponent implements OnInit {
  @Input({ required: true }) appointmentId!: string;
  @Input({ required: true }) doctorId!: string;
  @Input() mode: CancelRescheduleMode = 'cancel';

  @Output() closed  = new EventEmitter<void>();
  @Output() success = new EventEmitter<void>();

  private readonly _apptSvc    = inject(AppointmentService);
  private readonly _notif      = inject(NotificationService);
  private readonly _destroyRef = inject(DestroyRef);

  cancelReason = '';
  readonly submitting      = signal(false);
  readonly showReasonError = signal(false);
  readonly selectedSlot    = signal<{ date: string; slot: TimeSlot } | null>(null);

  ngOnInit(): void {
    document.body.classList.add('modal-open');
  }

  close(): void {
    document.body.classList.remove('modal-open');
    this.closed.emit();
  }

  onBackdropClick(event: MouseEvent): void {
    if ((event.target as HTMLElement).classList.contains('modal')) {
      this.close();
    }
  }

  onSlotSelected(payload: { date: string; slot: TimeSlot }): void {
    this.selectedSlot.set(payload);
  }

  canSubmit(): boolean {
    if (this.mode === 'cancel') return this.cancelReason.trim().length >= 10;
    return this.selectedSlot() !== null;
  }

  submit(): void {
    if (this.mode === 'cancel') {
      if (this.cancelReason.trim().length < 10) {
        this.showReasonError.set(true);
        return;
      }
      this.showReasonError.set(false);
      this._doCancel();
    } else {
      this._doReschedule();
    }
  }

  private _doCancel(): void {
    this.submitting.set(true);
    this._apptSvc
      .cancel(this.appointmentId, { reason: this.cancelReason.trim() })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this._notif.success('Rendez-vous annulé avec succès.');
          document.body.classList.remove('modal-open');
          this.success.emit();
        },
        error: (err) => {
          this.submitting.set(false);
          this._notif.error(err.error?.message ?? 'Impossible d\'annuler ce rendez-vous.');
        },
      });
  }

  private _doReschedule(): void {
    const slot = this.selectedSlot();
    if (!slot) return;

    const scheduledAt = new Date(`${slot.date}T${slot.slot.startTime}:00`);
    this.submitting.set(true);

    this._apptSvc
      .reschedule(this.appointmentId, scheduledAt)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this._notif.success('Rendez-vous replanifié avec succès.');
          document.body.classList.remove('modal-open');
          this.success.emit();
        },
        error: (err) => {
          this.submitting.set(false);
          this._notif.error(err.error?.message ?? 'Impossible de replanifier ce rendez-vous.');
        },
      });
  }
}
