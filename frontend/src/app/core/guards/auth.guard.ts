import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

/**
 * Protects routes that require an authenticated user.
 *
 * Waits for the initial session-restore attempt to complete before
 * evaluating auth state. This prevents a race condition where the guard
 * runs synchronously before `_restoreSession()` has finished exchanging
 * the stored refresh token for a new access token.
 *
 * On failure: redirects to `/auth/login` with a `returnUrl` query param.
 */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  return auth.sessionReady$.pipe(
    map(() => {
      if (auth.isAuthenticated()) return true;

      return router.createUrlTree(['/auth/login'], {
        queryParams: { returnUrl: state.url },
      });
    }),
  );
};
