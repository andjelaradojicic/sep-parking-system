import { inject } from '@angular/core';
import { CanActivateChildFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const requireAuth: CanActivateChildFn = () =>
  inject(AuthService).accessToken() ? true : inject(Router).createUrlTree(['/login']);
