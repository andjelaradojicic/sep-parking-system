import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const session = auth.session();

  if (!session || !req.url.startsWith(environment.apiUrl) || req.url.endsWith('/login')) return next(req);

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${session.token}` } })).pipe(
    catchError((e: HttpErrorResponse) => {
      if (e.status === 401) auth.logout();
      return throwError(() => e);
    })
  );
};
