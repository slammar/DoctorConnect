import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  forwardRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { NG_VALUE_ACCESSOR, ControlValueAccessor, FormsModule } from '@angular/forms';
import { DoctorService } from '../../../core/services/doctor.service';
import { Specialty } from '../../../core/models/doctor.model';

@Component({
  selector: 'dc-specialty-select',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SpecialtySelectComponent),
      multi: true,
    },
  ],
  template: `
    <select class="form-select form-select-sm"
      [ngModel]="value()"
      (ngModelChange)="onSelect($event)"
      [disabled]="disabled()">
      <option [value]="undefined">Toutes</option>
      @for (s of specialties(); track s.id) {
        <option [value]="s.id">{{ s.nameFr }}</option>
      }
    </select>
  `,
})
export class SpecialtySelectComponent implements OnInit, ControlValueAccessor {
  private readonly _svc        = inject(DoctorService);
  private readonly _destroyRef = inject(DestroyRef);

  readonly specialties = signal<Specialty[]>([]);
  readonly value       = signal<string | undefined>(undefined);
  readonly disabled    = signal(false);

  private _onChange: (v: string | undefined) => void = () => {};
  private _onTouched: () => void = () => {};

  ngOnInit(): void {
    this._svc.getSpecialties()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({ next: (list) => this.specialties.set(list) });
  }

  onSelect(v: string | undefined): void {
    this.value.set(v);
    this._onChange(v);
    this._onTouched();
  }

  // ControlValueAccessor
  writeValue(v: string | undefined): void { this.value.set(v); }
  registerOnChange(fn: (v: string | undefined) => void): void { this._onChange = fn; }
  registerOnTouched(fn: () => void): void { this._onTouched = fn; }
  setDisabledState(d: boolean): void { this.disabled.set(d); }
}
