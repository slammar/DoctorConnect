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
import { switchMap } from 'rxjs';
import { FullCalendarModule } from '@fullcalendar/angular';
import { CalendarOptions, EventDropArg, EventInput } from '@fullcalendar/core';
import timeGridPlugin from '@fullcalendar/timegrid';
import interactionPlugin, { EventResizeDoneArg } from '@fullcalendar/interaction';
import { DoctorService } from '../../../core/services/doctor.service';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AppointmentSummary } from '../../../core/models/appointment.model';

const STATUS_COLORS: Record<string, string> = {
  Pending:     '#f59e0b',
  Confirmed:   '#10b981',
  Rescheduled: '#6366f1',
  Completed:   '#64748b',
  Cancelled:   '#ef4444',
  NoShow:      '#f87171',
};

@Component({
  selector: 'dc-weekly-calendar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FullCalendarModule],
  template: `
    <div class="container-fluid py-3">
      <div class="d-flex align-items-center justify-content-between mb-4">
        <h1 class="h4 fw-bold mb-0">
          <i class="bi bi-calendar3-week me-2 text-primary"></i>Calendrier hebdomadaire
        </h1>
      </div>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else {
        <!-- Legend -->
        <div class="d-flex flex-wrap gap-2 mb-3">
          @for (entry of legendEntries; track entry.label) {
            <span class="badge fw-normal px-2 py-1" [style.background-color]="entry.color">
              {{ entry.label }}
            </span>
          }
          <small class="text-muted align-self-center ms-1">
            <i class="bi bi-info-circle me-1"></i>
            Glissez un RDV confirmé pour le replanifier.
          </small>
        </div>

        <full-calendar [options]="calendarOptions()" />
      }

      <!-- Confirmation modal -->
      @if (pendingReschedule()) {
        <div class="modal d-block" style="background:rgba(0,0,0,.4)" (click)="cancelReschedule()">
          <div class="modal-dialog modal-dialog-centered" (click)="$event.stopPropagation()">
            <div class="modal-content">
              <div class="modal-header">
                <h5 class="modal-title">Confirmer le déplacement</h5>
                <button type="button" class="btn-close" (click)="cancelReschedule()"></button>
              </div>
              <div class="modal-body">
                <p class="mb-1">
                  <strong>{{ pendingReschedule()!.title }}</strong>
                </p>
                <p class="text-muted small mb-0">
                  Nouvelle heure :
                  <strong>{{ pendingReschedule()!.newStart | date:'EEEE dd/MM/yyyy HH:mm' : 'UTC' }}</strong>
                </p>
              </div>
              <div class="modal-footer">
                <button class="btn btn-outline-secondary" (click)="cancelReschedule()">Annuler</button>
                <button class="btn btn-primary" [disabled]="rescheduling()" (click)="confirmReschedule()">
                  @if (rescheduling()) {
                    <span class="spinner-border spinner-border-sm me-1"></span>
                  }
                  Confirmer
                </button>
              </div>
            </div>
          </div>
        </div>
      }
    </div>
  `,
})
export class WeeklyCalendarComponent implements OnInit {
  private readonly _doctorSvc = inject(DoctorService);
  private readonly _apptSvc   = inject(AppointmentService);
  private readonly _notif     = inject(NotificationService);
  private readonly _destroyRef = inject(DestroyRef);

  readonly loading     = signal(true);
  readonly rescheduling = signal(false);
  readonly pendingReschedule = signal<{
    id: string;
    title: string;
    newStart: Date;
    revertFn: () => void;
  } | null>(null);

  private readonly _events = signal<EventInput[]>([]);

  readonly legendEntries = [
    { label: 'En attente',   color: STATUS_COLORS['Pending'] },
    { label: 'Confirmé',     color: STATUS_COLORS['Confirmed'] },
    { label: 'Replanifié',   color: STATUS_COLORS['Rescheduled'] },
    { label: 'Terminé',      color: STATUS_COLORS['Completed'] },
    { label: 'Annulé',       color: STATUS_COLORS['Cancelled'] },
  ];

  readonly calendarOptions = signal<CalendarOptions>({
    plugins: [timeGridPlugin, interactionPlugin],
    initialView: 'timeGridWeek',
    locale: 'fr',
    firstDay: 1,
    slotMinTime: '07:00:00',
    slotMaxTime: '22:00:00',
    allDaySlot: false,
    editable: true,
    eventDurationEditable: false,
    headerToolbar: {
      left:   'prev,next today',
      center: 'title',
      right:  'timeGridWeek,timeGridDay',
    },
    buttonText: { today: "Auj.", week: 'Semaine', day: 'Jour' },
    events: [],
    eventDrop:   (arg: EventDropArg)       => this._onEventDrop(arg),
    eventResize: (arg: EventResizeDoneArg) => this._onEventResize(arg),
  });

  ngOnInit(): void {
    this._doctorSvc.getMyProfile()
      .pipe(
        takeUntilDestroyed(this._destroyRef),
        switchMap(() => this._apptSvc.getMyAppointments({ pageSize: 200 })),
      )
      .subscribe({
        next: ({ result }) => {
          const events = result.items.map((a) => this._toEvent(a));
          this._events.set(events);
          this.calendarOptions.update((o) => ({ ...o, events }));
          this.loading.set(false);
        },
        error: () => { this.loading.set(false); },
      });
  }

  cancelReschedule(): void {
    this.pendingReschedule()?.revertFn();
    this.pendingReschedule.set(null);
  }

  confirmReschedule(): void {
    const pending = this.pendingReschedule();
    if (!pending) return;

    this.rescheduling.set(true);
    this._apptSvc.reschedule(pending.id, pending.newStart)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (updated) => {
          this.rescheduling.set(false);
          this.pendingReschedule.set(null);
          this.calendarOptions.update((o) => ({
            ...o,
            events: (o.events as EventInput[]).map((e) =>
              e['id'] === updated.id
                ? { ...e, start: updated.scheduledAt, end: updated.endTime ?? undefined }
                : e,
            ),
          }));
          this._notif.success('Rendez-vous replanifié.');
        },
        error: (err) => {
          this.rescheduling.set(false);
          pending.revertFn();
          this.pendingReschedule.set(null);
          this._notif.error(err.error?.message ?? 'Impossible de replanifier ce rendez-vous.');
        },
      });
  }

  private _onEventDrop(arg: EventDropArg): void {
    const event = arg.event;
    if (event.extendedProps['status'] !== 'Confirmed') {
      arg.revert();
      this._notif.error('Seuls les rendez-vous confirmés peuvent être déplacés.');
      return;
    }
    this.pendingReschedule.set({
      id:       event.id,
      title:    event.title,
      newStart: event.start!,
      revertFn: () => arg.revert(),
    });
  }

  private _onEventResize(arg: EventResizeDoneArg): void {
    arg.revert();
  }

  private _toEvent(a: AppointmentSummary): EventInput {
    const isDraggable = a.status === 'Confirmed';
    return {
      id:        a.id,
      title:     a.reason ?? 'Consultation',
      start:     a.scheduledAt,
      end:       a.endTime ?? undefined,
      color:     STATUS_COLORS[a.status] ?? '#64748b',
      editable:  isDraggable,
      extendedProps: { status: a.status, isVirtual: a.isVirtual },
    };
  }
}
