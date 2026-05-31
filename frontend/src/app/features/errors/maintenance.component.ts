import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'dc-maintenance',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="text-center py-5 fade-in-up">
      <i class="bi bi-tools display-1 text-warning"></i>
      <h1 class="h2 fw-bold mt-3">Maintenance en cours</h1>
      <p class="text-muted">
        DoctorConnect est temporairement indisponible pour une maintenance planifiée.<br />
        Veuillez réessayer dans quelques minutes.
      </p>
    </div>
  `,
})
export class MaintenanceComponent {}
