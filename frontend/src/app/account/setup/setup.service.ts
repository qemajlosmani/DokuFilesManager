import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { ApiHttp } from '../../core/services/api-http.service';

export interface SetupStatus {
  isSetupRequired: boolean;
}

export interface SetupRequest {
  email: string;
  displayName: string;
  password: string;
  confirmPassword: string;
}

@Injectable({ providedIn: 'root' })
export class SetupService {

  private statusCache$ = new BehaviorSubject<boolean | null>(null);

  constructor(private http: HttpClient, private api: ApiHttp) {}

  checkStatus(): Observable<SetupStatus> {
    return this.http.get<SetupStatus>(this.api.url('/setup/status')).pipe(
      tap(status => this.statusCache$.next(status.isSetupRequired))
    );
  }

  getCachedStatus(): boolean | null {
    return this.statusCache$.value;
  }

  setCachedStatus(isRequired: boolean): void {
    this.statusCache$.next(isRequired);
  }

  initialize(request: SetupRequest): Observable<any> {
    return this.http.post(this.api.url('/setup/initialize'), request);
  }
}
