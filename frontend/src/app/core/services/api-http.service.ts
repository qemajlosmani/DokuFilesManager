import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { globalvariables } from '../../../globalvariables';

const baseUrl = `${globalvariables.apiUrl}`;


@Injectable({ providedIn: 'root' })
export class ApiHttp {
  readonly base = baseUrl;
  constructor(public http: HttpClient) {}

  /** True for requests to this app's own API, false for assets and the local scanner agent. */
  isApiUrl(url: string): boolean {
    const origin = window.location.origin;
    const api = new URL(this.base, origin);
    const target = new URL(url, origin);
    return target.origin === api.origin && target.pathname.startsWith(`${api.pathname.replace(/\/+$/, '')}/`);
  }

  url(path: string) { return `${this.base}${path.startsWith('/') ? '' : '/'}${path}`; }
}
