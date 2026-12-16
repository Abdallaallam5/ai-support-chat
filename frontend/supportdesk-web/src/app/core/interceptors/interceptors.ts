import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ProblemDetails } from '../models';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

/** Adds "Authorization: Bearer <token>" to every API request. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token();
  if (token && req.url.startsWith(environment.apiUrl)) {
    req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  }
  return next(req);
};

/** Turns API errors (ProblemDetails) into readable toasts; logs out on an expired token. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const isAuthCall = req.url.includes('/api/auth/login') || req.url.includes('/api/auth/register');

      if (isAuthCall) {
        // Login/register forms show the error inline.
      } else if (error.status === 401) {
        auth.logout();
        toast.info('Your session has expired. Please sign in again.');
      } else {
        toast.error(readError(error));
      }
      return throwError(() => error);
    }),
  );
};

export function readError(error: HttpErrorResponse): string {
  if (error.status === 0) return 'Cannot reach the server. Make sure the API is running.';
  const body = error.error as ProblemDetails | null;
  const firstValidation = body?.errors ? Object.values(body.errors).flat()[0] : undefined;
  return firstValidation ?? body?.detail ?? body?.title ?? `Request failed (${error.status}).`;
}
