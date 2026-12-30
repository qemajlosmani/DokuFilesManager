import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpHandler, HttpRequest, HttpEvent } from '@angular/common/http';
import { Observable, catchError, switchMap, throwError } from 'rxjs';
import { ApiHttp } from '../services/api-http.service';
import { AuthService } from '../services/auth.service';

/** Endpoints that work without a session. A 401 from them is an answer, not an expired token. */
const PUBLIC_ENDPOINTS = [
  '/authentication/login',
  '/authentication/refresh',
  '/authentication/logout',
  '/authentication/forgot-password',
  '/authentication/reset-password',
  '/users/activate',
  '/users/resend-activation',
  '/setup/status',
  '/setup/initialize',
  '/appsettings/public',
];

@Injectable()
export class AuthInterceptor implements HttpInterceptor {

  constructor(private authService: AuthService, private api: ApiHttp) {}

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    if (!this.api.isApiUrl(req.url) || this.isPublic(req.url)) {
      return next.handle(req);
    }

    return next.handle(this.withToken(req)).pipe(
      catchError(error => error?.status === 401
        ? this.refreshAndRetry(req, next)
        : throwError(() => error))
    );
  }

  /** All requests that fail together wait for the same refresh, then each is sent once more. */
  private refreshAndRetry(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    return this.authService.refreshOnce().pipe(
      catchError(error => {
        // Only a rejected refresh token ends the session. After a network
        // problem or a restarting server the next action simply tries again.
        if (error?.status === 401) this.authService.sessionExpired();
        return throwError(() => error);
      }),
      switchMap(() => next.handle(this.withToken(req)))
    );
  }

  private withToken(req: HttpRequest<any>): HttpRequest<any> {
    const token = this.authService.getAccessToken();
    return token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
  }

  private isPublic(url: string): boolean {
    const path = new URL(url, window.location.origin).pathname.toLowerCase().replace(/\/+$/, '');
    return PUBLIC_ENDPOINTS.some(endpoint => path === this.api.url(endpoint).toLowerCase());
  }
}
