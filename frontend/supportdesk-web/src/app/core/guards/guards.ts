import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from '../models';
import { AuthService } from '../services/auth.service';

/** Only logged-in users with the given role. Others are sent to login or to their own home page. */
export const roleGuard = (role: UserRole): CanActivateFn => () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) return router.parseUrl('/login');
  if (auth.user()?.role !== role) return router.parseUrl(auth.homeUrl());
  return true;
};

/** Login / register pages: already logged-in users go straight to their home page. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isLoggedIn() ? inject(Router).parseUrl(auth.homeUrl()) : true;
};

/** "/" -> the right home page for the current user. */
export const homeRedirectGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return inject(Router).parseUrl(auth.isLoggedIn() ? auth.homeUrl() : '/login');
};
