import { Pipe, PipeTransform } from '@angular/core';
import { AppointmentStatus } from '../../../app/core/models/appointment.model';

interface StatusConfig {
  label: string;
  cssClass: string;
  icon: string;
}

const STATUS_MAP: Record<AppointmentStatus, StatusConfig> = {
  Pending:     { label: 'En attente',   cssClass: 'status-pending',     icon: 'bi-clock'            },
  Confirmed:   { label: 'Confirmé',     cssClass: 'status-confirmed',   icon: 'bi-check-circle'     },
  Cancelled:   { label: 'Annulé',       cssClass: 'status-cancelled',   icon: 'bi-x-circle'         },
  Completed:   { label: 'Terminé',      cssClass: 'status-completed',   icon: 'bi-check2-all'       },
  NoShow:      { label: 'Non présenté', cssClass: 'status-noshow',      icon: 'bi-person-x'         },
  Rescheduled: { label: 'Reprogrammé',  cssClass: 'status-rescheduled', icon: 'bi-arrow-clockwise'  },
};

/**
 * Transforms an AppointmentStatus value into a display configuration.
 *
 * Usage:
 * ```html
 * <span [class]="status | appointmentStatus:'cssClass'">
 *   {{ status | appointmentStatus:'label' }}
 * </span>
 * ```
 */
@Pipe({ name: 'appointmentStatus', standalone: true, pure: true })
export class AppointmentStatusPipe implements PipeTransform {
  transform(
    status: AppointmentStatus | null | undefined,
    field: keyof StatusConfig = 'label',
  ): string {
    if (!status) return '';
    return STATUS_MAP[status]?.[field] ?? status;
  }
}
