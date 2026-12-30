import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AgentStatus, ScannerDevice, ScanOnlyRequest, ScanOnlyResult, ConfirmScanRequest, ScanResult, ScanRequest } from '../../features/scanner/models/scanner.models';
import { ConfigService } from './config.service';
import { SettingKeys } from '../../features/settings/models/appsettings.model';

@Injectable({
  providedIn: 'root'
})
export class ScannerAgentService {

  private get agentBaseUrl(): string {
    const base = this.config.getString(SettingKeys.SCANNER_SERVICE_URL, 'http://localhost:5200');
    return `${base.replace(/\/+$/, '')}/api/scanner`;
  }

  constructor(private http: HttpClient, private config: ConfigService) {}

  isAgentRunning(): Observable<boolean> {

    return this.http.get<AgentStatus>(`${this.agentBaseUrl}/status`).pipe(
      map(response => response.running === true),
      catchError(() => of(false))
    );
  }

  getDevices(): Observable<ScannerDevice[]> {
    return this.http.get<ScannerDevice[]>(`${this.agentBaseUrl}/devices`);
  }

  // Step 1 — scan only, returns preview + tempFileId, no upload yet
  scanOnly(request: ScanOnlyRequest): Observable<ScanOnlyResult> {
    return this.http.post<ScanOnlyResult>(`${this.agentBaseUrl}/scan-only`, request);
  }

  // Step 2 — upload the temp file to the main API
  confirmScan(request: ConfirmScanRequest): Observable<ScanResult> {
    return this.http.post<ScanResult>(`${this.agentBaseUrl}/confirm`, request);
  }

  // Keep for backwards compatibility if needed
  scan(request: ScanRequest): Observable<ScanResult> {
    return this.http.post<ScanResult>(`${this.agentBaseUrl}/scan`, request);
  }
}
