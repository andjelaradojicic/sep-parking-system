import { inject } from '@angular/core';
import { CanActivateChildFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { paymentReturnUrl } from './payment-return';

export const requireAuth: CanActivateChildFn = (_, state) =>
  inject(AuthService).accessToken() ? true : inject(Router).createUrlTree(['/login'], {
    queryParams: { returnUrl: paymentReturnUrl(state.url) }
  });
