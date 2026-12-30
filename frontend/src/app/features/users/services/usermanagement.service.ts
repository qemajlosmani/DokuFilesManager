import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { UserListItem, InviteUserRequest, UpdateUserRequest, LockUserRequest } from '../models/usermanagement.model';
import { ApiHttp } from '../../../core/services/api-http.service';
import { CursorPagedResult } from '../models/groupmanagement.model';


@Injectable({ providedIn: 'root' })
export class UserManagementService {

  private readonly usersBase = this.api.url('/users');

  constructor(private http: HttpClient, private api: ApiHttp) {}

  // ── Read ──────────────────────────────────────────────────────────────────

  getUsers(params: {
    pageSize?: number;
    cursor?: string;
    direction?: string;
    search?: string;
    status?: string;
  } = {}): Observable<CursorPagedResult<UserListItem>> {
    let p = new HttpParams();
    if (params.pageSize)   p = p.set('pageSize',   params.pageSize);
    if (params.cursor)     p = p.set('cursor',      params.cursor);
    if (params.direction)  p = p.set('direction',   params.direction);
    if (params.search)     p = p.set('search',      params.search);
    if (params.status)     p = p.set('status',      params.status);
    return this.http.get<CursorPagedResult<UserListItem>>(this.usersBase, { params: p });
  }

  // ── Write ─────────────────────────────────────────────────────────────────

  /** Invite a new user — triggers activation email */
  inviteUser(request: InviteUserRequest): Observable<any> {
    return this.http.post(this.usersBase, request);
  }

  /** Update display name, status (Active/Suspended), or permission group */
  updateUser(id: number, request: UpdateUserRequest): Observable<any> {
    return this.http.patch(`${this.usersBase}/${id}`, request);
  }

  /** Admin manual lock — pass lockUntil=null for permanent lock */
  lockUser(id: number, request: LockUserRequest): Observable<any> {
    return this.http.post(`${this.usersBase}/${id}/lock`, request);
  }

  /** Clear the lock so the user can log in again */
  unlockUser(id: number): Observable<any> {
    return this.http.post(`${this.usersBase}/${id}/unlock`, {});
  }

  /** Soft-delete: Status=Deleted + revoke all refresh tokens */
  deleteUser(id: number): Observable<any> {
    return this.http.delete(`${this.usersBase}/${id}`);
  }

  /** Re-send the activation / invite email */
  resendActivation(id: number): Observable<any> {
    return this.http.post(`${this.usersBase}/${id}/resend-activation`, {});
  }

  /** Admin force-disable MFA — no password required. Used for account recovery. */
  adminDisableMfa(id: number): Observable<any> {
    return this.http.post(`${this.usersBase}/${id}/disable-mfa`, {});
  }
}
