// ─────────────────────────────────────────────────────────────────────────────
// src/app/services/files.service.ts
// ─────────────────────────────────────────────────────────────────────────────

import { Injectable } from '@angular/core';
import { HttpClient, HttpEvent, HttpParams } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import {
  FileListItemResponse,
  FileFilterRequest,
  FileSearchRequest,
  CursorPagedResult,
  FileResponse,
} from '../models/file.models';
import { ApiHttp } from '../../../core/services/api-http.service';

export interface UploadOptions {
  description?: string;
  tags?: string[];
  /** Lists the file under "Scanned" in the menu. */
  fromScanner?: boolean;
}

@Injectable({ providedIn: 'root' })
export class FilesService {

  private readonly base = this.api.url('/files');

  constructor(private readonly http: HttpClient, private api: ApiHttp) {}

  // GET /api/files/category/:id
  getByCategory(
    categoryId: number,
    filter: FileFilterRequest
  ): Observable<CursorPagedResult<FileListItemResponse>> {
    const params = this.buildParams(filter);
    return this.http.get<CursorPagedResult<FileListItemResponse>>(
      `${this.base}/category/${categoryId}`,
      { params }
    );
  }

  // GET /api/files/search
  search(
    request: FileSearchRequest
  ): Observable<CursorPagedResult<FileListItemResponse>> {
    const params = this.buildSearchParams(request);
    return this.http.get<CursorPagedResult<FileListItemResponse>>(
      `${this.base}/search`,
      { params }
    );
  }

  // GET /api/files/:id
  getById(fileId: number): Observable<FileResponse> {
    return this.http.get<FileResponse>(`${this.base}/${fileId}`);
  }

  // PATCH /api/files/:id/rename
  rename(fileId: number, newName: string): Observable<FileResponse> {
    return this.http.patch<FileResponse>(`${this.base}/${fileId}/rename`, { newName });
  }

  // PATCH /api/files/:id/move
  move(fileId: number, targetCategoryId: number): Observable<FileResponse> {
    return this.http.patch<FileResponse>(`${this.base}/${fileId}/move`, { targetCategoryId });
  }

  // PATCH /api/files/:id/metadata
  updateMetadata(fileId: number, payload: { description?: string; tags?: string[] }): Observable<FileResponse> {
    return this.http.patch<FileResponse>(`${this.base}/${fileId}/metadata`, payload);
  }

  // DELETE /api/files/:id
  delete(fileId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${fileId}`);
  }


  // POST /api/files/:id/retry-extraction
retryExtraction(fileId: number): Observable<{ message: string }> {
  return this.http.post<{ message: string }>(
    `${this.base}/${fileId}/retry-extraction`,
    {}
  );
}


  // GET /api/files/:id/download  → Blob
  download(fileId: number): Observable<Blob> {
    return this.http.get(`${this.base}/${fileId}/download`, {
      responseType: 'blob',
    });
  }

  upload(categoryId: number, file: File, options: UploadOptions = {}): Observable<HttpEvent<FileResponse>> {
    const form = new FormData();
    form.append('file', file);
    form.append('categoryId', categoryId.toString());
    if (options.description) form.append('description', options.description);
    if (options.fromScanner) form.append('fromScanner', 'true');
    options.tags?.forEach(t => form.append('tags', t));

    return this.http.post<FileResponse>(this.base, form, {
      reportProgress: true,
      observe: 'events'
    });
  }

  downloadZip(fileIds: number[]): Observable<Blob> {
    return this.http.post(`${this.base}/zip`, { fileIds }, {
      responseType: 'blob',
    });
  }


  sendByEmail(fileId: number, payload: {
  to: string[];
  cc?: string[];
  bcc?: string[];
  subject: string;
  message?: string;
}): Observable<{ message: string }> {
  return this.http.post<{ message: string }>(
    `${this.base}/${fileId}/send-email`,
    payload
  );
}


  setStarred(fileId: number, starred: boolean): Observable<FileResponse> {
  return this.http.patch<FileResponse>(
    `${this.base}/${fileId}/star`,
    { starred }
  );
}

  getPreviewUrl(fileId: number): string {
    return this.api.url(`/files/${fileId}/preview`);
  }


  getPreviewBlob(fileId: number): Observable<string> {
    return this.http
      .get(`${this.base}/${fileId}/preview`, { responseType: 'blob' })
      .pipe(map((blob) => URL.createObjectURL(blob)));
  }

  getPreviewText(fileId: number): Observable<string> {
    return this.http.get(`${this.base}/${fileId}/preview`, { responseType: 'text' });
  }

  // ── Helpers ────────────────────────────────────────────────────────────────

private buildParams(filter: FileFilterRequest): HttpParams {
    let params = new HttpParams();
    if (filter.search)      params = params.set('search',      filter.search);
    if (filter.extension)   params = params.set('extension',   filter.extension);
    if (filter.sortBy)      params = params.set('sortBy',      filter.sortBy);
    if (filter.dateFilter)  params = params.set('dateFilter',  filter.dateFilter);
    if (filter.pageSize)    params = params.set('pageSize',    filter.pageSize.toString());
    if (filter.cursor)      params = params.set('cursor',      filter.cursor);
    if (filter.direction)   params = params.set('direction',   filter.direction);
    if (filter.preset && filter.preset !== 'None')
                            params = params.set('preset',      filter.preset);
    filter.tags?.forEach(t => (params = params.append('tags', t)));
    return params;
}

  private buildSearchParams(request: FileSearchRequest): HttpParams {
    let params = this.buildParams(request);
    if (request.categoryId != null)
      params = params.set('categoryId', request.categoryId.toString());
    return params;
  }
}
