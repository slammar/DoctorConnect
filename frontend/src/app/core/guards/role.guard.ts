import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router, RouterStateSnapshot } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../models/auth.model';

/**
 * Restricts a route to users with one of the allowed roles.
 * Must be configured via `data: { roles: [...] }` on the route.
 *
 * Always waits for session restore before evaluating.
 * - Unauthenticated users → `/auth/login` (not `/forbidden`)
 * - Authenticated but wrong role → `/forbidden`
 *
 * Usage:
 * ```ts
 * {
 *   path: 'admin',
 *   canActivate: [authGuard, roleGuard],
 *   data: { roles: ['Admin'] satisfies UserRole[] },
 * }
 * ```
 */
export const roleGuard: CanActivateFn = (
  route: ActivatedRouteSnapshot,
  state: RouterStateSnapshot,
) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  return auth.sessionReady$.pipe(
    map(() => {
      const allowedRoles = route.data['roles'] as UserRole[] | undefined;

      // No restriction defined on this route — pass through
      if (!allowedRoles?.length) return true;

      const userRole = auth.currentUser()?.role;

      // Not authenticated — send to login (not forbidden)
      if (!userRole) {
        return router.createUrlTree(['/auth/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      if (allowedRoles.includes(userRole)) return true;

      return router.createUrlTree(['/forbidden']);
    }),
  );
};
