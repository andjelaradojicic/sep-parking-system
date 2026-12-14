import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';
import { paymentReturnUrl } from './payment-return';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const api = `${environment.apiUrl}/api/`;
  if (!request.url.startsWith(api) ||
      request.url === `${api}auth/login` || request.url === `${api}auth/register`) {
    return next(request);
  }

  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.accessToken();
  const protectedParkingRequest = request.url.startsWith(`${api}parking/`);
  const outgoing = token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

  return next(outgoing).pipe(
    tap({
      error: (error: unknown) => {
        const currentToken = auth.session()?.accessToken;
        const expiredLocally = !token && !currentToken && protectedParkingRequest;
        const rejectedCurrentToken = !!token && currentToken === token;
        if (error instanceof HttpErrorResponse && error.status === 401 && (expiredLocally || rejectedCurrentToken)) {
          auth.clearSession();
          void router.navigate(['/login'], { queryParams: { returnUrl: paymentReturnUrl(router.url) } });
        }
      }
    })
  );
};
