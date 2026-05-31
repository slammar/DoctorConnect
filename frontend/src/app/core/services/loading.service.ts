import { Injectable, computed, signal } from '@angular/core';
import { environment } from '../../../environments/environment';

/**
 * Global loading state driven by the loadingInterceptor.
 * Uses a request counter (not a boolean) so concurrent requests
 * don't prematurely hide the spinner when the first one completes.
 */
@Injectable({ providedIn: 'root' })
export class LoadingService {
  private readonly _activeRequests = signal(0);
  private _debounceTimer: ReturnType<typeof setTimeout> | null = null;
  private readonly _visible = signal(false);

  /** True when at least one HTTP request is in flight (debounced). */
  readonly isLoading = this._visible.asReadonly();

  increment(): void {
    this._activeRequests.update((n) => n + 1);
    this._scheduleShow();
  }

  decrement(): void {
    this._activeRequests.update((n) => Math.max(0, n - 1));

    if (this._activeRequests() === 0) {
      if (this._debounceTimer) {
        clearTimeout(this._debounceTimer);
        this._debounceTimer = null;
      }
      this._visible.set(false);
    }
  }

  /** Immediately hides the spinner (e.g. on navigation cancel). */
  reset(): void {
    this._activeRequests.set(0);
    if (this._debounceTimer) clearTimeout(this._debounceTimer);
    this._visible.set(false);
  }

  private _scheduleShow(): void {
    if (this._visible() || this._debounceTimer) return;

    this._debounceTimer = setTimeout(() => {
      this._debounceTimer = null;
      if (this._activeRequests() > 0) {
        this._visible.set(true);
      }
    }, environment.loadingDebounceMs);
  }
}
