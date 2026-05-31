import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LoadingService } from '../../../core/services/loading.service';

/**
 * Full-viewport loading overlay driven by LoadingService.
 * Include once in AppComponent — it subscribes to the global loading signal.
 *
 * ```html
 * <!-- app.component.html -->
 * <dc-loading-spinner />
 * <router-outlet />
 * ```
 */
@Component({
  selector: 'dc-loading-spinner',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (loading.isLoading()) {
      <div class="loading-overlay" role="status" aria-label="Chargement en cours…">
        <div class="spinner-border text-primary loading-overlay__spinner" role="status">
          <span class="visually-hidden">Chargement…</span>
        </div>
      </div>
    }
  `,
})
export class LoadingSpinnerComponent {
  readonly loading = inject(LoadingService);
}
