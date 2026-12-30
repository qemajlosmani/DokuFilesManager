import { Injectable } from '@angular/core';
import {
  CanActivate,
  Router,
  UrlTree
} from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { SetupService } from '../../account/setup/setup.service';
@Injectable({ providedIn: 'root' })
export class SetupGuard implements CanActivate {

  constructor(
    private setup: SetupService,
    private router: Router
  ) {}

  canActivate(): Observable<boolean | UrlTree> {
    const cached = this.setup.getCachedStatus();

    if (cached === false) return of(true);

    if (cached === true) return of(this.router.createUrlTree(['/account/setup']));

    return this.setup.checkStatus().pipe(
      map(status => {
        if (status.isSetupRequired) {
          return this.router.createUrlTree(['/account/setup']);
        }
        return true;
      }),
      catchError(() => {
        return of(true as boolean | UrlTree);
      })
    );
  }
}
