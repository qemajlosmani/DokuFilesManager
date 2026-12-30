import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, Subject } from 'rxjs';
import { ApiHttp } from './api-http.service';
import { CategoryNode, CategoryListItem } from '../models/categories.model';

@Injectable({
  providedIn: 'root'
})
export class CategoryService {
  private readonly _categoriesChanged$ = new Subject<void>();
  readonly categoriesChanged$ = this._categoriesChanged$.asObservable();

  private readonly baseUrl = this.api.url('/categories')

  constructor(
    private http: HttpClient,
    private api: ApiHttp
  ) {}

  notifyCategoriesChanged(): void {
    this._categoriesChanged$.next();
  }

  getTree(): Observable<CategoryNode[]> {
    return this.http.get<CategoryNode[]>(`${this.baseUrl}/tree`);
  }

  getFlatList(): Observable<CategoryListItem[]> {
    return this.http.get<CategoryListItem[]>(this.baseUrl);
  }

  getById(id: number): Observable<CategoryNode> {
    return this.http.get<CategoryNode>(`${this.baseUrl}/${id}`);
  }

  create(payload: { name: string; parentId?: number | null; description?: string; sortOrder?: number }): Observable<CategoryNode> {
    return this.http.post<CategoryNode>(this.baseUrl, payload);
  }

  update(id: number, payload: { name?: string; parentId?: number | null; changeParent?: boolean; description?: string; isActive?: boolean; sortOrder?: number }): Observable<CategoryNode> {
    return this.http.put<CategoryNode>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.baseUrl}/${id}`);
  }
}
