import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

/**
 * Blocks authenticated users from reaching public-only pages
 * (login, register, forgot-password, reset-password).
 *
 * Waits for session restore before evaluating so a user with a valid
 * refresh token is correctly identified as authenticated.
 *
 * On failure (user is already logged in): redirects to `/appointments`.
 */
export const guestGuard: CanActivateFn = () => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  return auth.sessionReady$.pipe(
    map(() => {
      if (!auth.isAuthenticated()) return true;

      return router.createUrlTree(['/appointments']);
    }),
  );
};
