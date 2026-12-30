import { Injectable, NgZone } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

/**
 * One switch between the desktop layout (sidebar) and the mobile layout (bottom
 * menu). Keep the width in step with $mobile-max in assets/scss/_mobile-vars.scss.
 */
export const MOBILE_QUERY = '(max-width: 1199.98px)';

@Injectable({ providedIn: 'root' })
export class LayoutService {
  private readonly query = window.matchMedia(MOBILE_QUERY);
  private readonly mobile = new BehaviorSubject<boolean>(this.query.matches);

  readonly isMobile$ = this.mobile.asObservable();

  constructor(zone: NgZone) {
    this.query.addEventListener('change', e => zone.run(() => this.mobile.next(e.matches)));
  }

  get isMobile(): boolean {
    return this.mobile.value;
  }
}
