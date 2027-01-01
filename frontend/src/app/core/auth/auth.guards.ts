import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from './auth.models';
import { AuthService } from './auth.service';

/** Lets only signed-in users through; others go to the login page, which brings them back to this page. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  return auth.isLoggedIn() ? true : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** Keeps signed-in users away from the login page. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isLoggedIn() ? inject(Router).createUrlTree(['/home']) : true;
};

/**
 * Lets through only signed-in users with one of the given roles, e.g. `roleGuard('Seller', 'Broker')`.
 * Guests go to the login page, users with another role go home.
 * This only hides pages; the services must still check the role in the token.
 */
export function roleGuard(...roles: UserRole[]): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    if (!auth.isLoggedIn()) {
      return router.createUrlTree(['/login']);
    }

    const role = auth.session()?.role;
    return roles.some((allowed) => allowed === role) ? true : router.createUrlTree(['/home']);
  };
}
