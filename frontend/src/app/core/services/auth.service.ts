import { Injectable } from '@angular/core';
import {
  BehaviorSubject,
  Observable,
  catchError,
  finalize,
  firstValueFrom,
  from,
  map,
  of,
  shareReplay,
  switchMap,
  throwError
} from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

import { ApiHttp } from './api-http.service';
import { PermissionsService } from './permissions.service';
import { LoginResponse, RefreshResponse } from '../models/auth.models';
import { RequestPasswordResetRequest, ResetPasswordRequest } from '../models/resetpassword.model';
import { CryptoStorageService } from './crypto-storage.service';
import { ActivateUserRequest, ActivateUserResponse, UserListResponse } from '../models/usersmodel.model';
import { GeneralResponse } from '../models/generalresponse.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly accessKey = 'dokuToken';
  private readonly expiresAtKey = 'dokuTokenExpiry';
  private readonly userDetailsKey = 'dokuUserDetails';

  private accessToken$ = new BehaviorSubject<string | null>(null);
  private expiresAt$ = new BehaviorSubject<Date | null>(null);
  private userDetails$ = new BehaviorSubject<UserListResponse | null>(null);
  private ready$ = new BehaviorSubject<boolean>(false);
  private inFlightRefresh$?: Observable<boolean>;

  constructor(
    private http: HttpClient,
    private api: ApiHttp,
    private router: Router,
    private cryptoStorage: CryptoStorageService,
    private perms: PermissionsService
  ) {
    this.bootstrapFromStorage();
  }

  getAccessToken(): string | null {
    return this.accessToken$.value;
  }

  getToken(): string | null {
    return this.getAccessToken();
  }

  isAuthenticated(): boolean {
    const token = this.accessToken$.value;
    const expires = this.expiresAt$.value;

    if (!token || !expires) return false;

    // Add 5 second buffer
    return expires.getTime() > Date.now() + 5000;
  }

  waitUntilReady(): Observable<boolean> {
    return this.ready$.asObservable();
  }

  get userDetails(): UserListResponse | null {
    return this.userDetails$.value;
  }


  getUserDetails(): Observable<UserListResponse | null> {
    return this.userDetails$.asObservable();
  }


  // ========================================================================
  // AUTHENTICATION METHODS
  // ========================================================================

  /**
   * Login with email and password
   * Supports MFA - if MFA is enabled, first call returns requiresMfa: true
   * Second call should include mfaCode
   */
  login(email: string, password: string, mfaCode?: string): Observable<LoginResponse> {
    const body: any = {
      email: email.trim().toLowerCase(),
      password
    };

    if (mfaCode) {
      body.mfaCode = mfaCode.trim();
    }

    return this.http.post<LoginResponse>(
      this.api.url('/authentication/login'),
      body,
      { withCredentials: true }
    ).pipe(
      switchMap(res => {
        if (res.requiresMfa) {
          this.clearTokens();
          return of(res);
        }
        // Emit only once the token is stored, so the caller can navigate safely.
        return from(this.startSession(res)).pipe(map(() => res));
      })
    );
  }

  private async startSession(res: LoginResponse): Promise<void> {
    await this.setAccessToken(res.accessToken!, res.expiresAt!);
    await this.updateUserDetails({
      userId: res.userId ?? 0,
      email: res.email ?? '',
      displayName: res.displayName ?? '',
      status: 1,
    });
    await this.loadPermissions();
  }

  /** Also called after the user edits their profile, so the menu shows the new name. */
  async updateUserDetails(details: UserListResponse): Promise<void> {
    await this.cryptoStorage.setEncrypted(this.userDetailsKey, JSON.stringify(details));
    this.userDetails$.next(details);
  }

  private async loadPermissions(): Promise<void> {
    try {
      await firstValueFrom(this.perms.loadMyPermissions());
    } catch {
      // The API enforces the rights anyway; without them the UI just hides actions.
    }
  }

  private refreshToken(): Observable<boolean> {
  return this.http.post<RefreshResponse>(
    this.api.url('/authentication/refresh'),
    {},
    { withCredentials: true }
  ).pipe(
    // IMPORTANT: setAccessToken() is async (it awaits encrypted storage writes).
    // switchMap + from() ensures the observable only emits AFTER the new token
    // and expiry are actually committed to accessToken$/expiresAt$. Previously
    // this used tap() and fired-and-forgot the promise, so callers that check
    // isAuthenticated()/getAccessToken() immediately after this observable
    // resolves (e.g. the 401 interceptor) could still see the OLD/expired
    // token and treat a successful refresh as a failure, forcing a logout.
    switchMap(res => from(this.setAccessToken(res.accessToken!, res.expiresAt!))),
    map(() => true),
    catchError(err => {
      // Only wipe local state on an actual auth failure (e.g. 401 = refresh
      // token invalid/expired/revoked). A transient network/server error
      // (status 0, 5xx, timeouts on a home NAS deployment) should NOT nuke
      // a still-valid session — let the caller retry later instead of
      // forcing the user to log in again.
      if (err?.status === 401) {
        this.clearTokens();
      }
      return throwError(() => err);
    })
  );
}



  logout(): void {
    this.clearTokens();
    this.perms.clearPermissions();

    this.http.post(
      this.api.url('/authentication/logout'),
      {},
      { withCredentials: true }
    ).subscribe({
      error: () => { /* the local session is gone either way */ }
    });

    this.router.navigateByUrl('/account/login');
  }

  /** The refresh token was rejected: drop the session and ask for a new login once. */
  sessionExpired(): void {
    this.clearTokens();
    this.perms.clearPermissions();

    if (!this.router.url.startsWith('/account')) {
      this.router.navigate(['/account/login'], { queryParams: { returnUrl: this.router.url } });
    }
  }


  requestPasswordReset(email: string): Observable<GeneralResponse> {
    const body: RequestPasswordResetRequest = {
      Email: email.trim().toLowerCase()
    };
    return this.http.post<GeneralResponse>(
      this.api.url('/authentication/forgot-password'),
      body
    );
  }

  /**
   * Reset password with token
   */
  resetPassword(email: string, token: string, newPassword: string): Observable<GeneralResponse> {
    const body: ResetPasswordRequest = {
      Email: email.trim().toLowerCase(),
      Token: token,
      NewPassword: newPassword
    };
    return this.http.post<GeneralResponse>(
      this.api.url('/authentication/reset-password'),
      body
    );
  }

  /** First login of an invited user: sets the name and password with the token from the email */
  activateAccount(request: ActivateUserRequest): Observable<ActivateUserResponse> {
    return this.http.post<ActivateUserResponse>(this.api.url('/users/activate'), request);
  }

  // ========================================================================
  // TOKEN MANAGEMENT (Used by Interceptor)
  // ========================================================================

  /**
   * Set access token and expiry (synchronous)
   * Used by interceptor after refresh
   */
async setAccessToken(token: string, expiresAt: Date | string): Promise<void> {
    const expiryDate = typeof expiresAt === 'string'
      ? new Date(expiresAt)
      : expiresAt;

    await this.cryptoStorage.setEncrypted(this.accessKey, token);
    await this.cryptoStorage.setEncrypted(this.expiresAtKey, expiryDate.toISOString());

    this.accessToken$.next(token);
    this.expiresAt$.next(expiryDate);
}

  /**
   * Refresh the session, sharing one request between all callers. The refresh
   * token changes with every use, so two parallel refreshes would end the session.
   */
  refreshOnce(): Observable<boolean> {
    this.inFlightRefresh$ ??= this.refreshToken().pipe(
      finalize(() => { this.inFlightRefresh$ = undefined; }),
      shareReplay(1)
    );
    return this.inFlightRefresh$;
  }

  // ========================================================================
  // PRIVATE METHODS
  // ========================================================================

  /**
   * Clear all tokens and user data
   */
  private clearTokens(): void {
    this.cryptoStorage.remove(this.accessKey);
    this.cryptoStorage.remove(this.expiresAtKey);
    this.cryptoStorage.remove(this.userDetailsKey);
    this.accessToken$.next(null);
    this.expiresAt$.next(null);
    this.userDetails$.next(null);
  }

  /**
   * Bootstrap service from storage on app init
   */
  private async bootstrapFromStorage(): Promise<void> {
    try {
      const access = await this.cryptoStorage.getDecrypted(this.accessKey);
      if (access) {
        this.accessToken$.next(access);
      }

      const expiryStr = await this.cryptoStorage.getDecrypted(this.expiresAtKey);
      if (expiryStr) {
        try {
          const expiryDate = new Date(expiryStr);
          this.expiresAt$.next(expiryDate);
        } catch {
          this.cryptoStorage.remove(this.expiresAtKey);
        }
      }

      const detailsJson = await this.cryptoStorage.getDecrypted(this.userDetailsKey);
      if (detailsJson) {
        try {
          this.userDetails$.next(JSON.parse(detailsJson));
        } catch {
          this.cryptoStorage.remove(this.userDetailsKey);
        }
      }

      // Try to refresh token if we have one but it's expired or expiring soon
      if (this.accessToken$.value) {
        if (!this.isAuthenticated()) {
          // Tokens are cleared inside when the refresh token itself is rejected;
          // with a mere network problem the session is kept for a later retry.
          await firstValueFrom(this.refreshOnce());
        }
        await this.loadPermissions();
      }

    } catch {
      // Nothing usable in storage, or the server is away: the guard decides.
    } finally {
      this.ready$.next(true);
    }
  }


}
