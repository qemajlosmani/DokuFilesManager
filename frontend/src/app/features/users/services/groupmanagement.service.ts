import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  CursorPagedResult,
  PermissionGroup,
  CreateGroupRequest,
  UpdateGroupRequest,
  GroupPermissionsResponse,
  SetPermissionsRequest,
  CategoryAccessItem,
  SetCategoryPermissionsRequest
} from '../models/groupmanagement.model';
import { ApiHttp } from '../../../core/services/api-http.service';

@Injectable({ providedIn: 'root' })
export class GroupsManagementService {

  private readonly base = this.api.url('/permissions');

  constructor(private http: HttpClient, private api: ApiHttp) {}

  // ── Groups CRUD ───────────────────────────────────────────────────────────

  getGroups(params: {
    pageSize?: number;
    cursor?: string;
    direction?: string;
  } = {}): Observable<CursorPagedResult<PermissionGroup>> {
    let p = new HttpParams();
    if (params.pageSize)  p = p.set('pageSize',  params.pageSize);
    if (params.cursor)    p = p.set('cursor',     params.cursor);
    if (params.direction) p = p.set('direction',  params.direction);
    return this.http.get<CursorPagedResult<PermissionGroup>>(`${this.base}/get-groups`, { params: p });
  }

  createGroup(request: CreateGroupRequest): Observable<any> {
    return this.http.post(`${this.base}/create-group`, request);
  }

  updateGroup(id: number, request: UpdateGroupRequest): Observable<any> {
    const p = new HttpParams().set('groupId', id);
    return this.http.put(`${this.base}/update-group`, request, { params: p });
  }

  deleteGroup(id: number): Observable<any> {
    return this.http.delete(`${this.base}/delete-group/${id}`);
  }

  // ── Resource permissions ──────────────────────────────────────────────────

  getGroupPermissions(id: number): Observable<GroupPermissionsResponse> {
    return this.http.get<GroupPermissionsResponse>(`${this.base}/get-group-permissions/${id}`);
  }

  setGroupPermissions(id: number, request: SetPermissionsRequest): Observable<any> {
    return this.http.put(`${this.base}/set-group-permissions/${id}`, request);
  }

  // ── Category-level access ─────────────────────────────────────────────────

  getCategoryPermissions(groupId: number): Observable<CategoryAccessItem[]> {
    return this.http.get<CategoryAccessItem[]>(`${this.base}/get-category-permissions/${groupId}`);
  }

  setCategoryPermissions(groupId: number, request: SetCategoryPermissionsRequest): Observable<any> {
    return this.http.put(`${this.base}/set-category-permissions/${groupId}`, request);
  }
}
