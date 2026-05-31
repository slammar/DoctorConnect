import { inject } from '@angular/core';
import { CanActivateFn, Router, RouterStateSnapshot } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

/**
 * Restricts a route to authenticated users with the **Doctor** role.
 *
 * Use in combination with `authGuard` when you want a single guard
 * that covers both authentication and role in one place.
 *
 * - Unauthenticated → `/auth/login?returnUrl=...`
 * - Authenticated but not a Doctor → `/forbidden`
 *
 * Usage:
 * ```ts
 * { path: 'my-schedule', canActivate: [doctorGuard], ... }
 * ```
 */
export const doctorGuard: CanActivateFn = (_route, state: RouterStateSnapshot) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  return auth.sessionReady$.pipe(
    map(() => {
      const role = auth.currentUser()?.role;

      if (!role) {
        return router.createUrlTree(['/auth/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      if (role === 'Doctor') return true;

      return router.createUrlTree(['/forbidden']);
    }),
  );
};
