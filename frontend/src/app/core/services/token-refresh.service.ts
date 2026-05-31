import { Injectable, inject } from '@angular/core';
import { HttpEvent, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { Router } from '@angular/router';
import {
  BehaviorSubject,
  Observable,
  catchError,
  filter,
  switchMap,
  take,
  throwError,
} from 'rxjs';
import { TokenService } from './token.service';
import { AuthService } from './auth.service';

/**
 * Manages the in-flight token-refresh state shared across concurrent HTTP requests.
 *
 * **Why a service instead of module-level variables?**
 * Module-level `let isRefreshing = false` in a functional interceptor is shared
 * across all requests in the same JS module — it works in production but:
 *   - Leaks between test cases (hard to reset between specs).
 *   - Cannot be injected / mocked.
 *   - Breaks under SSR where the same module may serve multiple users.
 *
 * Moving state here gives proper Angular DI scope (singleton per injector) and
 * makes the interceptor a pure function of its injected dependencies.
 */
@Injectable({ providedIn: 'root' })
export class TokenRefreshService {
  private readonly _token  = inject(TokenService);
  private readonly _router = inject(Router);

  private _isRefreshing = false;

  /**
   * Broadcasts the new access token to all requests that queued while a
   * refresh was in progress. `null` = refresh in progress (requests wait).
   *
   * Not readonly: recreated after a failed refresh so that stale subscribers
   * (who received an error via .error()) don't block the next refresh cycle.
   */
  private _newToken$ = new BehaviorSubject<string | null>(null);

  /**
   * Called by the auth interceptor on a 401.
   * Either starts a new refresh cycle or queues the caller behind an
   * in-progress one. Returns an Observable of the retried request.
   */
  handleUnauthorized(
    failedReq: HttpRequest<unknown>,
    next: HttpHandlerFn,
    authService: AuthService,
  ): Observable<HttpEvent<unknown>> {
    if (this._isRefreshing) {
      // Another request is already refreshing — wait for the new token
      return this._newToken$.pipe(
        filter((token): token is string => token !== null),
        take(1),
        switchMap((token) => next(addBearer(failedReq, token))),
      );
    }

    const storedRefreshToken = this._token.getRefreshToken();
    if (!storedRefreshToken) {
      this._navigateToLogin();
      return throwError(() => new Error('No refresh token available.'));
    }

    this._isRefreshing = true;
    this._newToken$.next(null);

    return authService.refreshToken().pipe( // Attempt to refresh the token
      switchMap((response) => {
        this._isRefreshing = false;
        const newAccessToken = response.data!.accessToken;
        this._newToken$.next(newAccessToken);
        return next(addBearer(failedReq, newAccessToken));
      }),
      catchError((err) => {   //
        this._isRefreshing = false;
        this._token.clearTokens();
        // Propagate the error to every request that queued on _newToken$,
        // then replace the subject so the next refresh cycle starts clean.
        this._newToken$.error(err);
        this._newToken$ = new BehaviorSubject<string | null>(null);
        this._navigateToLogin();
        return throwError(() => err);
      }),
    );
  }

  private _navigateToLogin(): void {
    this._router.navigate(['/auth/login'], {
      queryParams: { reason: 'session_expired' },
    });
  }
}

export function addBearer<T>(req: HttpRequest<T>, token: string): HttpRequest<T> {
  return req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}
