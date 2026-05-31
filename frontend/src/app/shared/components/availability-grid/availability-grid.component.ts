import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Input,
  OnChanges,
  OnInit,
  Output,
  EventEmitter,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DoctorService } from '../../../core/services/doctor.service';
import { TimeSlot } from '../../../core/models/doctor.model';

@Component({
  selector: 'dc-availability-grid',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  template: `
    <!-- Date tab picker -->
    <div class="d-flex gap-1 flex-wrap mb-3">
      @for (day of days; track day.iso) {
        <button class="btn btn-sm"
          [class.btn-primary]="selectedDate() === day.iso"
          [class.btn-outline-secondary]="selectedDate() !== day.iso"
          (click)="selectDate(day.iso)">
          <span class="d-block fw-semibold">{{ day.shortLabel }}</span>
          <small>{{ day.dateLabel }}</small>
        </button>
      }
    </div>

    <!-- Slot grid -->
    @if (loading()) {
      <div class="text-center py-3">
        <div class="spinner-border spinner-border-sm text-primary"></div>
      </div>
    } @else if (!slots().length) {
      <p class="text-muted small text-center py-2">Aucun créneau disponible ce jour.</p>
    } @else {
      <div class="d-flex flex-wrap gap-2">
        @for (slot of slots(); track slot.startTime) {
          <button class="btn btn-sm"
            [class.btn-primary]="selectedSlot() === slot.startTime && slot.isAvailable"
            [class.btn-outline-primary]="slot.isAvailable && selectedSlot() !== slot.startTime"
            [class.btn-outline-secondary]="!slot.isAvailable"
            [class.opacity-50]="slot.isPast || slot.isBooked || slot.isBlocked"
            [disabled]="!slot.isAvailable"
            (click)="selectSlot(slot)">
            {{ slot.startTime }}
            @if (slot.isBooked) { <i class="bi bi-x-circle ms-1 small"></i> }
            @if (slot.isBlocked) { <i class="bi bi-lock ms-1 small"></i> }
          </button>
        }
      </div>
    }
  `,
})
export class AvailabilityGridComponent implements OnInit, OnChanges {
  @Input({ required: true }) doctorId!: string;
  @Input() daysAhead = 7;

  @Output() slotSelected = new EventEmitter<{ date: string; slot: TimeSlot }>();

  private readonly _svc        = inject(DoctorService);
  private readonly _destroyRef = inject(DestroyRef);

  readonly loading      = signal(false);
  readonly slots        = signal<TimeSlot[]>([]);
  readonly selectedDate = signal('');
  readonly selectedSlot = signal<string | null>(null);

  days: { iso: string; shortLabel: string; dateLabel: string }[] = [];

  ngOnInit(): void {
    this._buildDays();
    if (this.days.length) this.selectDate(this.days[0].iso);
  }

  ngOnChanges(): void {
    this._buildDays();
    if (this.days.length && !this.selectedDate()) this.selectDate(this.days[0].iso);
  }

  selectDate(iso: string): void {
    this.selectedDate.set(iso);
    this.selectedSlot.set(null);
    this.loading.set(true);

    this._svc.getAvailableSlots(this.doctorId, iso)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next:  (s) => { this.slots.set(s); this.loading.set(false); },
        error: ()  => { this.slots.set([]); this.loading.set(false); },
      });
  }

  selectSlot(slot: TimeSlot): void {
    if (!slot.isAvailable) return;
    this.selectedSlot.set(slot.startTime);
    this.slotSelected.emit({ date: this.selectedDate(), slot });
  }

  private _buildDays(): void {
    const today = new Date();
    const shortDays = ['Dim', 'Lun', 'Mar', 'Mer', 'Jeu', 'Ven', 'Sam'];
    this.days = Array.from({ length: this.daysAhead }, (_, i) => {
      const d = new Date(today);
      d.setDate(today.getDate() + i);
      const iso = d.toISOString().split('T')[0];
      return {
        iso,
        shortLabel: shortDays[d.getDay()],
        dateLabel:  `${d.getDate()}/${d.getMonth() + 1}`,
      };
    });
  }
}
