import { Injectable, signal } from '@angular/core';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface Toast {
  id: number;
  type: ToastType;
  message: string;
  /** Auto-dismiss after this many ms. 0 = manual dismiss only. */
  duration: number;
}

const DEFAULT_DURATIONS: Record<ToastType, number> = {
  success: 3_500,
  info:    4_000,
  warning: 5_000,
  error:   0,         // errors must be dismissed manually
};

let _nextId = 1;

/**
 * Application-wide toast notification service.
 * Backed by Angular signals — the ToastComponent reads `toasts` as a reactive list.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly _toasts = signal<Toast[]>([]);
  readonly toasts = this._toasts.asReadonly();

  success(message: string, duration = DEFAULT_DURATIONS.success): void {
    this._add('success', message, duration);
  }

  error(message: string, duration = DEFAULT_DURATIONS.error): void {
    this._add('error', message, duration);
  }

  warning(message: string, duration = DEFAULT_DURATIONS.warning): void {
    this._add('warning', message, duration);
  }

  info(message: string, duration = DEFAULT_DURATIONS.info): void {
    this._add('info', message, duration);
  }

  dismiss(id: number): void {
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }

  dismissAll(): void {
    this._toasts.set([]);
  }

  private _add(type: ToastType, message: string, duration: number): void {
    const toast: Toast = { id: _nextId++, type, message, duration };
    this._toasts.update((list) => [...list, toast]);

    if (duration > 0) {
      setTimeout(() => this.dismiss(toast.id), duration);
    }
  }
}
