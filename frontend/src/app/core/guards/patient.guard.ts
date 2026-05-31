import { inject } from '@angular/core';
import { CanActivateFn, Router, RouterStateSnapshot } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

/**
 * Restricts a route to authenticated users with the **Patient** role.
 *
 * - Unauthenticated → `/auth/login?returnUrl=...`
 * - Authenticated but not a Patient → `/forbidden`
 *
 * Usage:
 * ```ts
 * { path: 'book', canActivate: [patientGuard], ... }
 * ```
 */
export const patientGuard: CanActivateFn = (_route, state: RouterStateSnapshot) => {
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

      if (role === 'Patient') return true;

      return router.createUrlTree(['/forbidden']);
    }),
  );
};
