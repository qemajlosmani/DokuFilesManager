import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { tap } from 'rxjs/operators';
import { ConfigService } from '../../../core/services/config.service';
import { ApiHttp } from '../../../core/services/api-http.service';
import { AppSettingResponse, UpdateAppSettingRequest, BulkUpdateSettingsResponse } from '../models/appsettings.model';

/** Lists of paths, one entry per file. */
export interface StorageSyncResult {
  filesImported:     string[];
  orphanedDbRecords: string[];
  errors:            string[];
}

@Injectable({ providedIn: 'root' })
export class AdminSettingsService {

  private readonly base = this.api.url('/appsettings');

  constructor(
    private http: HttpClient,
    private config: ConfigService,
    private api: ApiHttp
  ) {}

  getAll(): Observable<AppSettingResponse[]> {
    return this.http.get<AppSettingResponse[]>(this.base);
  }

  update(key: string, value: string | null): Observable<{ message: string }> {
    const body: UpdateAppSettingRequest = { key, value };
    return this.http.patch<{ message: string }>(`${this.base}/${key}`, body);
  }

  bulkUpdate(requests: UpdateAppSettingRequest[]): Observable<BulkUpdateSettingsResponse> {
    return this.http
      .put<BulkUpdateSettingsResponse>(`${this.base}/bulk`, requests)
      .pipe(
        tap(() => {
          this.config.load();
        })
      );
  }

  syncStorage(): Observable<StorageSyncResult> {
    return this.http.post<StorageSyncResult>(this.api.url('/categories/sync'), {});
  }
}
