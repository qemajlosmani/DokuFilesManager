import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpErrorResponse, HttpHandler, HttpRequest, HttpEvent } from '@angular/common/http';
import { Observable, from, throwError } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';
import { ApiError } from '../models/error-response';

const DEFAULT_MESSAGE = 'An unexpected error occurred. Please try again.';

/**
 * Turns every failed request into an ApiError, so components can read the text
 * to show from `err.error.message` (or `err.userMessage`) whatever the API sent.
 */
@Injectable()
export class ErrorInterceptor implements HttpInterceptor {

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    return next.handle(req).pipe(
      catchError((err: HttpErrorResponse) => {
        // Downloads ask for a Blob, so their error body arrives as a Blob too.
        if (err.error instanceof Blob) {
          return from(err.error.text().catch(() => '')).pipe(
            switchMap(text => throwError(() => this.toApiError(err, text)))
          );
        }
        return throwError(() => this.toApiError(err, err.error));
      })
    );
  }

  private toApiError(err: HttpErrorResponse, rawBody: unknown): ApiError {
    if (err.status === 0) {
      return this.build(err, 'Network error. Please check your connection.', 'Network Error', 0);
    }

    let body: any = rawBody ?? null;
    if (typeof body === 'string') {
      try { body = JSON.parse(body); } catch { /* plain text, handled below */ }
    }

    if (body && typeof body === 'object') {
      const message =
        body.message ??
        body.Message ??
        this.firstValidationMessage(body) ??
        body.title ??
        DEFAULT_MESSAGE;
      return this.build(err, message, body.title ?? body.Title, body.errorCode ?? body.ErrorCode);
    }

    // An HTML error page (nginx 413/502, ...) is not something to show.
    const isPlainText = typeof body === 'string' && body.trim() !== '' && !body.trim().startsWith('<');
    return this.build(err, isPlainText ? (body as string) : this.messageForStatus(err.status));
  }

  /** FluentValidation: [{ errorMessage }] — ASP.NET: { errors: { field: [messages] } } */
  private firstValidationMessage(body: any): string | undefined {
    if (Array.isArray(body)) return body[0]?.errorMessage ?? body[0]?.ErrorMessage;
    if (body.errors && typeof body.errors === 'object') {
      const first = Object.values(body.errors)[0];
      return Array.isArray(first) ? String(first[0]) : undefined;
    }
    return undefined;
  }

  private messageForStatus(status: number): string {
    switch (status) {
      case 401: return 'Your session has expired. Please log in again.';
      case 403: return 'You do not have permission to do this.';
      case 404: return 'The requested item was not found.';
      case 413: return 'The file is too large.';
      case 429: return 'Too many attempts. Please wait a moment and try again.';
      case 502:
      case 503:
      case 504: return 'The server is not reachable right now. Please try again.';
      default:  return DEFAULT_MESSAGE;
    }
  }

  private build(raw: HttpErrorResponse, message: string, title = 'Error', errorCode = raw.status): ApiError {
    const apiErr = new Error(message) as ApiError;
    apiErr.userMessage = message;
    apiErr.status = raw.status;
    apiErr.title = title;
    apiErr.errorCode = errorCode;
    apiErr.error = { title, message, errorCode };
    apiErr.raw = raw;
    return apiErr;
  }
}
