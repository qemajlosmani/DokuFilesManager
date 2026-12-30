import { Injectable } from '@angular/core';
import {
  ActivatedRouteSnapshot,
  CanActivate,
  Router,
  RouterStateSnapshot,
  UrlTree
} from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, filter, first, map, switchMap } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  canActivate(
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
  ): Observable<boolean | UrlTree> {
    return this.authService.waitUntilReady().pipe(
      filter(ready => ready === true),
      first(),
      switchMap(() => {
        // Check if user has a token
        const token = this.authService.getAccessToken();

        if (!token) {
          // No token at all - redirect to login
          return of(this.router.createUrlTree(['/account/login'], {
            queryParams: { returnUrl: state.url }
          }));
        }

        // Check if token is authenticated (not expired)
        if (this.authService.isAuthenticated()) {
          return of(true);
        }

        // Token exists but is expired or near expiry - try to refresh
        return this.authService.refreshOnce().pipe(
          map(success => {
            if (success && this.authService.isAuthenticated()) {
              return true;
            }

            // Refresh failed - redirect to login
            return this.router.createUrlTree(['/account/login'], {
              queryParams: { returnUrl: state.url }
            });
          }),
          catchError(err => {
            return of(this.router.createUrlTree(['/account/login'], {
              queryParams: { returnUrl: state.url }
            }));
          })
        );
      }),
      catchError(err => {
        return of(this.router.createUrlTree(['/account/login'], {
          queryParams: { returnUrl: state.url }
        }));
      })
    );
  }
}
