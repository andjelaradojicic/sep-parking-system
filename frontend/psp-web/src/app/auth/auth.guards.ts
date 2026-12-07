import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

export const adminGuard: CanActivateFn = () => {
  const session = inject(AuthService).session();
  return session?.role === 'SuperAdmin' || inject(Router).parseUrl('/admin/login');
};

/** Merchant pages; while the password must be changed only the change-password page is allowed. */
export const merchantGuard: CanActivateFn = route => {
  const router = inject(Router);
  const session = inject(AuthService).session();
  if (session?.role !== 'Merchant') return router.parseUrl('/merchant/login');

  const onChangePassword = route.routeConfig?.path === 'merchant/change-password';
  if (session.mustChangePassword && !onChangePassword) return router.parseUrl('/merchant/change-password');
  if (!session.mustChangePassword && onChangePassword) return router.parseUrl('/merchant');
  return true;
};
