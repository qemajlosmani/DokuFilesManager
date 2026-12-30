import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { AppSettingResponse } from '../../features/settings/models/appsettings.model';
import { ApiHttp } from './api-http.service';

@Injectable({ providedIn: 'root' })
export class ConfigService {

  private readonly publicEndpoint = this.api.url('/appsettings/public')

  private settings = new Map<string, string>();
  private loaded = false;

  constructor(private http: HttpClient, private api: ApiHttp) {}

  async load(): Promise<void> {
    try {
      const data = await firstValueFrom(
        this.http.get<AppSettingResponse[]>(this.publicEndpoint)
      );

      this.settings.clear();
      for (const item of data) {
        if (item.value !== null && item.value !== undefined) {
          this.settings.set(item.key, item.value);
        }
      }

      this.loaded = true;
    } catch (err) {
      this.loaded = true;
    }
  }

  get(key: string): string | null {
    return this.settings.get(key) ?? null;
  }

  getString(key: string, defaultValue = ''): string {
    return this.settings.get(key) ?? defaultValue;
  }

  getBool(key: string, defaultValue = false): boolean {
    const raw = this.settings.get(key);
    if (raw === undefined) return defaultValue;
    return raw.toLowerCase() === 'true';
  }


  getNumber(key: string, defaultValue = 0): number {
    const raw = this.settings.get(key);
    if (raw === undefined) return defaultValue;
    const n = parseInt(raw, 10);
    return isNaN(n) ? defaultValue : n;
  }

  getList(key: string): string[] {
    const raw = this.settings.get(key);
    if (!raw) return [];
    return raw.split(',').map(s => s.trim()).filter(Boolean);
  }


  get isLoaded(): boolean {
    return this.loaded;
  }
}
