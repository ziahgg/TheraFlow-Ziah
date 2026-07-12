import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { Role } from '../models/user.model';

/** Route-level mirror of the Api's [Authorize(Policy = ...)] policies — this is a UX convenience
 * (don't render a page the user can't use data from), not the security boundary. The Api
 * re-checks role and, where applicable, resource ownership on every request regardless of what
 * this guard allowed through. */
export const roleGuard = (allowedRoles: Role[]): CanActivateFn => {
  return () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    if (!authService.isAuthenticated()) {
      return router.createUrlTree(['/login']);
    }

    return allowedRoles.some((role) => authService.hasRole(role))
      ? true
      : router.createUrlTree(['/forbidden']);
  };
};
