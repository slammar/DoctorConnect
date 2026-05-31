import { Pipe, PipeTransform } from '@angular/core';
import { environment } from '../../../environments/environment';

const API_ROOT = environment.apiBaseUrl.replace(/\/api\/v1$/, '');

/**
 * Converts a relative storage URL (e.g. `/uploads/avatars/...`) returned by the
 * backend into a full URL pointing at the API server.
 * Absolute URLs (http/https) are passed through unchanged.
 * Null/undefined returns null so `@if (url | apiUrl)` guards work correctly.
 *
 * Usage:
 * ```html
 * <img [src]="doctor.profilePictureUrl | apiUrl" />
 * ```
 */
@Pipe({ name: 'apiUrl', standalone: true, pure: true })
export class ApiUrlPipe implements PipeTransform {
  transform(url: string | null | undefined): string | null {
    if (!url) return null;
    if (url.startsWith('http://') || url.startsWith('https://') || url.startsWith('blob:')) return url;
    return `${API_ROOT}${url.startsWith('/') ? url : '/' + url}`;
  }
}
