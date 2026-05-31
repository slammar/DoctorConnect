import { HttpInterceptorFn } from '@angular/common/http';

/**
 * Attaches a unique X-Correlation-ID header to every outgoing request.
 * The backend echoes this back, making it possible to correlate a frontend
 * error (logged to the console or Sentry) with its backend log line.
 */
export const correlationIdInterceptor: HttpInterceptorFn = (req, next) => {
  const correlationId = generateCorrelationId();

  const cloned = req.clone({
    setHeaders: { 'X-Correlation-ID': correlationId },
  });

  return next(cloned);
};

/** Generates a 16-char hex correlation ID matching the backend format. */
function generateCorrelationId(): string {
  const array = new Uint8Array(8);
  crypto.getRandomValues(array);
  return Array.from(array)
    .map((b) => b.toString(16).padStart(2, '0'))
    .join('');
}
