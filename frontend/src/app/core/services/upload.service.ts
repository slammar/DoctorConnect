import { HttpClient, HttpEventType, HttpRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { UploadResult } from '../models/upload.model';

@Injectable({ providedIn: 'root' })
export class UploadService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/uploads`;

  /**
   * Uploads an avatar and reports upload progress.
   * Emits numbers (0-100) as progress, then an `UploadResult` on completion.
   */
  uploadAvatar(file: File): Observable<number | UploadResult> {
    const form = new FormData();
    form.append('file', file, file.name);

    const req = new HttpRequest('POST', `${this._baseUrl}/avatar`, form, {
      reportProgress: true,
    });

    return this._http.request<ApiResponse<UploadResult>>(req).pipe(
      map((event) => {
        switch (event.type) {
          case HttpEventType.UploadProgress: {
            const total = event.total ?? event.loaded;
            return Math.round((event.loaded / total) * 100);
          }
          case HttpEventType.Response: {
            const body = event.body;
            if (!body?.success || !body.data)
              throw new Error(body?.message ?? 'Upload failed');
            return body.data;
          }
          default:
            return 0;
        }
      }),
    );
  }

  /** Removes the authenticated user's avatar. */
  deleteAvatar(): Observable<ApiResponse<null>> {
    return this._http.delete<ApiResponse<null>>(`${this._baseUrl}/avatar`);
  }

  /**
   * Client-side pre-validation before the file is sent to the server.
   * Mirrors the server-side rules for immediate user feedback.
   */
  validateFile(file: File): string | null {
    const maxBytes = 5 * 1024 * 1024;
    const allowed  = ['image/jpeg', 'image/png', 'image/webp'];

    if (!allowed.includes(file.type))
      return 'Seuls les formats JPEG, PNG et WebP sont acceptés.';

    if (file.size === 0)
      return 'Le fichier est vide.';

    if (file.size > maxBytes)
      return `Le fichier dépasse la taille maximale de 5 Mo (${(file.size / 1024 / 1024).toFixed(1)} Mo reçus).`;

    return null;
  }
}
