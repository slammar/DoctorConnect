import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { TokenService } from '../services/token.service';
import { AuthService } from '../services/auth.service';
import { TokenRefreshService, addBearer } from '../services/token-refresh.service';

/**
 * API path segments that must never receive an Authorization header.
 * Matched as substrings against `req.url`.
 */
const PUBLIC_PATHS = [
  '/auth/login',
  '/auth/register',        // covers /register, /register/doctor, /register/patient
  '/auth/refresh-token',
  '/auth/forgot-password',
  '/auth/reset-password',
  '/specialties',
];

/**
 * Attaches the Bearer token to authenticated API requests.
 * On 401, delegates to `TokenRefreshService` which either:
 *   - Starts a silent refresh cycle and retries the original request, or
 *   - Queues the caller behind an already-in-progress refresh.
 *
 * On second 401 (refresh failed) → navigates to /auth/login.
 *
 * State (isRefreshing, newToken$) lives in `TokenRefreshService` — a proper
 * Angular singleton — instead of module-level variables for testability.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const tokenService   = inject(TokenService);
  const authService    = inject(AuthService);
  const refreshService = inject(TokenRefreshService);

  const token = tokenService.getAccessToken();

  // Skip auth header for public paths or when no token is present
  if (!token || isPublicPath(req)) {
    return next(req);
  }

  return next(addBearer(req, token)).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401) {
        return throwError(() => error);
      }

      return refreshService.handleUnauthorized(req, next, authService);
    }),
  );
};

function isPublicPath(req: { url: string }): boolean {
  return PUBLIC_PATHS.some((path) => req.url.includes(path));
}
