import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs';
import { LoadingService } from '../services/loading.service';

/**
 * Increments the global loading counter for every outgoing HTTP request
 * and decrements it when the response arrives (or on error).
 *
 * The LoadingService debounces the spinner visibility to avoid flicker
 * on fast requests (< 150 ms by default).
 *
 * To skip the spinner for a specific request, add the custom header:
 *   `X-Skip-Loading: true`
 */
export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.headers.has('X-Skip-Loading')) {
    const stripped = req.clone({ headers: req.headers.delete('X-Skip-Loading') });
    return next(stripped);
  }

  const loading = inject(LoadingService);
  loading.increment();

  return next(req).pipe(
    finalize(() => loading.decrement()),
  );
};
