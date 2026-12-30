import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  UserProfile,
  UpdateProfileRequest,
  ChangePasswordRequest,
  GeneralResponse,
  MfaSetupResponse,
  EnableMfaRequest,
  DisableMfaRequest
} from '../models/profile.models';
import { ApiHttp } from '../../../core/services/api-http.service';

@Injectable({ providedIn: 'root' })
export class ProfileService {

  private readonly base = this.api.url('/profile');

  constructor(private http: HttpClient, private api: ApiHttp) {}

  getMyProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(this.base);
  }

  updateProfile(request: UpdateProfileRequest): Observable<UserProfile> {
    return this.http.patch<UserProfile>(this.base, request);
  }

  changePassword(request: ChangePasswordRequest): Observable<GeneralResponse> {
    return this.http.post<GeneralResponse>(`${this.base}/change-password`, request);
  }

  // ── MFA ───────────────────────────────────────────────────────────────────

  /** Returns (or generates) the MFA secret and QR code URI for the current user. */
  setupMfa(): Observable<MfaSetupResponse> {
    return this.http.get<MfaSetupResponse>(`${this.base}/mfa/setup`);
  }

  /** Verifies the TOTP code and activates MFA for the current user. */
  enableMfa(request: EnableMfaRequest): Observable<GeneralResponse> {
    return this.http.post<GeneralResponse>(`${this.base}/mfa/enable`, request);
  }

  /** Verifies the current password and deactivates MFA for the current user. */
  disableMfa(request: DisableMfaRequest): Observable<GeneralResponse> {
    return this.http.post<GeneralResponse>(`${this.base}/mfa/disable`, request);
  }
}
