import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NotificationService, Toast } from '../../../core/services/notification.service';

/**
 * Toast notification container. Reads the signal from NotificationService
 * and renders a Bootstrap 5 toast stack in the top-right corner.
 *
 * Include once in AppComponent.
 */
@Component({
  selector: 'dc-toast',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div
      class="toast-container position-fixed top-0 end-0 p-3"
      style="z-index: 1100"
      aria-live="polite"
      aria-atomic="true">

      @for (toast of notifications.toasts(); track toast.id) {
        <div
          class="toast show align-items-center border-0 mb-2 fade-in-up"
          [class]="toastBgClass(toast)"
          role="alert">

          <div class="d-flex">
            <div class="toast-body d-flex align-items-start gap-2">
              <i [class]="'bi ' + toastIcon(toast) + ' flex-shrink-0 mt-1'"></i>
              <span>{{ toast.message }}</span>
            </div>
            <button
              type="button"
              class="btn-close btn-close-white me-2 m-auto"
              (click)="notifications.dismiss(toast.id)"
              aria-label="Fermer">
            </button>
          </div>
        </div>
      }
    </div>
  `,
})
export class ToastComponent {
  readonly notifications = inject(NotificationService);

  toastBgClass(toast: Toast): string {
    const map: Record<string, string> = {
      success: 'bg-success text-white',
      error:   'bg-danger  text-white',
      warning: 'bg-warning text-dark',
      info:    'bg-info    text-dark',
    };
    return map[toast.type] ?? '';
  }

  toastIcon(toast: Toast): string {
    const map: Record<string, string> = {
      success: 'bi-check-circle-fill',
      error:   'bi-x-octagon-fill',
      warning: 'bi-exclamation-triangle-fill',
      info:    'bi-info-circle-fill',
    };
    return map[toast.type] ?? 'bi-bell-fill';
  }
}
