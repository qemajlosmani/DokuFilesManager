import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiHttp } from '../../core/services/api-http.service';


export interface DashboardStats {
  totalFiles: number;
  totalCategories: number;
  ocrIndexedFiles: number;
  totalFileSizeBytes: number;
  filesThisMonth: number;
}

export interface RecentFile {
  fileId: number;
  originalFileName: string;
  extension: string;
  mimeType: string;
  fileSizeBytes: number;
  categoryName: string | null;
  uploadedAt: string;
}

export interface FileHealth {
  duplicateCount: number;
  duplicateSizeBytes: number;
  uncategorizedCount: number;
  pendingOcrCount: number;
  failedOcrCount: number;
  trashCount: number;
  trashSizeBytes: number;
}

export interface TopCategory {
  categoryId: number;
  name: string;
  fileCount: number;
  percentage: number;
}

export interface DashboardResponse {
  stats: DashboardStats;
  recentFiles: RecentFile[];
  fileHealth: FileHealth;
  topCategories: TopCategory[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {

  private readonly base = this.api.url('/dashboard');


  constructor(private readonly http: HttpClient, private api: ApiHttp) {}

  get(): Observable<DashboardResponse> {
    return this.http.get<DashboardResponse>(this.base);
  }
}
