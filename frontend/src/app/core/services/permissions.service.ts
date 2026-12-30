import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { ApiHttp } from './api-http.service';

export interface PermissionTask {
  resourceCode: string;
  canCreate: boolean;
  canRead: boolean;
  canUpdate: boolean;
  canDelete: boolean;
}

export interface MyPermissionsResponse {
  tasks: PermissionTask[];
  timestamp: string;
}

@Injectable({
  providedIn: 'root'
})
export class PermissionsService {

  private permissionsMap = new Map<string, PermissionTask>();
  private readySubject = new BehaviorSubject<boolean>(false);
  private loadingSubject = new BehaviorSubject<boolean>(false);

  constructor(private http: HttpClient, private api: ApiHttp) {}

  loadMyPermissions(): Observable<MyPermissionsResponse> {
    this.loadingSubject.next(true);
    return this.http.get<MyPermissionsResponse>(this.api.url('/permissions/get-my-permissions')
    ).pipe(
      map(response => {
        this.permissionsMap.clear();
        response.tasks.forEach(task => {
          this.permissionsMap.set(task.resourceCode.toLowerCase(), task);
        });

        this.readySubject.next(true);
        this.loadingSubject.next(false);
        return response;
      }),
      catchError(err => {
        this.loadingSubject.next(false);
        return throwError(() => err);
      })
    );
  }


  clearPermissions(): void {
    this.permissionsMap.clear();
    this.readySubject.next(false);
    this.loadingSubject.next(false);
  }

  policy(policy: string): boolean {
    if (!policy || !policy.includes('.')) {
      return false;
    }

    // The resource itself may contain dots: "categories.sync.Update"
    const normalized = policy.toLowerCase();
    const split = normalized.lastIndexOf('.');
    const resource = normalized.slice(0, split);
    const action = normalized.slice(split + 1);
    const task = this.permissionsMap.get(resource);

    if (!task) {
      return false;
    }

    switch (action) {
      case 'create':
        return task.canCreate;
      case 'read':
        return task.canRead;
      case 'update':
        return task.canUpdate;
      case 'delete':
        return task.canDelete;
      default:
        console.warn('Unknown action in policy:', policy);
        return false;
    }
  }

  isReady(): Observable<boolean> {
    return this.readySubject.asObservable();
  }

  isLoading(): Observable<boolean> {
    return this.loadingSubject.asObservable();
  }

  getAllPermissions(): PermissionTask[] {
    return Array.from(this.permissionsMap.values());
  }

  hasAny(...policies: string[]): boolean {
    return policies.some(p => this.policy(p));
  }

  hasAll(...policies: string[]): boolean {
    return policies.every(p => this.policy(p));
  }
}
