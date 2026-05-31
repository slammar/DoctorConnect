import { HttpClient, HttpHeaders, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApiResponse,
  PagedApiResult,
  PagedResult,
} from '../models/api-response.model';
import { unwrap, buildParams } from '../utils/api.utils';
import {
  AppointmentDetail,
  AppointmentSummary,
  CancelAppointmentRequest,
  CreateAppointmentRequest,
  GetAppointmentsQuery,
  UpdateAppointmentRequest,
} from '../models/appointment.model';

@Injectable({ providedIn: 'root' })
export class AppointmentService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/appointments`;

  // ── Queries ───────────────────────────────────────────────────────────────

  getById(id: string): Observable<AppointmentDetail> {
    return this._http
      .get<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}`)
      .pipe(map(unwrap));
  }

  /**
   * Returns the authenticated patient's appointments with pagination metadata
   * extracted from the X-Total-Count / X-Total-Pages response headers.
   */
  getMyAppointments(query: GetAppointmentsQuery = {}): Observable<PagedApiResult<AppointmentSummary>> {
    const params = buildParams(query);

    return this._http
      .get<ApiResponse<PagedResult<AppointmentSummary>>>(`${this._baseUrl}/my`, {
        params,
        observe: 'response',
      })
      .pipe(
        map((res: HttpResponse<ApiResponse<PagedResult<AppointmentSummary>>>) => ({
          result: unwrap(res.body!),
          meta: {
            totalCount: parseInt(res.headers.get('X-Total-Count') ?? '0', 10),
            totalPages:  parseInt(res.headers.get('X-Total-Pages')  ?? '0', 10),
          },
        })),
      );
  }

  getDoctorSchedule(doctorId: string, date?: Date): Observable<AppointmentDetail[]> {
    let params = new HttpParams();
    if (date) params = params.set('date', date.toISOString());

    return this._http
      .get<ApiResponse<AppointmentDetail[]>>(
        `${this._baseUrl}/doctor/${doctorId}/schedule`,
        { params },
      )
      .pipe(map(unwrap));
  }

  // ── Commands ──────────────────────────────────────────────────────────────

  create(request: CreateAppointmentRequest): Observable<AppointmentDetail> {
    return this._http
      .post<ApiResponse<AppointmentDetail>>(this._baseUrl, request)
      .pipe(map(unwrap));
  }

  update(id: string, request: UpdateAppointmentRequest): Observable<AppointmentDetail> {
    return this._http
      .put<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}`, request)
      .pipe(map(unwrap));
  }

  confirm(id: string): Observable<AppointmentDetail> {
    return this._http
      .patch<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}/confirm`, {})
      .pipe(map(unwrap));
  }

  cancel(id: string, request: CancelAppointmentRequest): Observable<AppointmentDetail> {
    return this._http
      .patch<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}/cancel`, request)
      .pipe(map(unwrap));
  }

  complete(id: string, notes?: string): Observable<AppointmentDetail> {
    return this._http
      .patch<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}/complete`, notes ?? null)
      .pipe(map(unwrap));
  }

  /** POST /api/v1/appointments/{id}/reschedule */
  reschedule(id: string, newScheduledAt: Date, reason?: string): Observable<AppointmentDetail> {
    return this._http
      .post<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}/reschedule`, {
        newScheduledAt: newScheduledAt.toISOString(),
        reason,
      })
      .pipe(map(unwrap));
  }

  /** DELETE /api/v1/appointments/{id} — spec-compliant cancel */
  cancelDelete(id: string, reason: string): Observable<AppointmentDetail> {
    return this._http
      .delete<ApiResponse<AppointmentDetail>>(`${this._baseUrl}/${id}`, {
        body: { reason },
      })
      .pipe(map(unwrap));
  }

  /** GET /api/v1/appointments/patient/{patientId} */
  getPatientAppointments(
    patientId: string,
    query: GetAppointmentsQuery = {},
  ): Observable<PagedApiResult<AppointmentSummary>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<AppointmentSummary>>>(
        `${this._baseUrl}/patient/${patientId}`,
        { params, observe: 'response' },
      )
      .pipe(
        map((res) => ({
          result: unwrap(res.body!),
          meta: {
            totalCount: parseInt(res.headers.get('X-Total-Count') ?? '0', 10),
            totalPages:  parseInt(res.headers.get('X-Total-Pages')  ?? '0', 10),
          },
        })),
      );
  }

  /** GET /api/v1/appointments/doctor/{doctorId} */
  getDoctorAppointmentsById(
    doctorId: string,
    query: GetAppointmentsQuery = {},
  ): Observable<PagedApiResult<AppointmentSummary>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<AppointmentSummary>>>(
        `${this._baseUrl}/doctor/${doctorId}`,
        { params, observe: 'response' },
      )
      .pipe(
        map((res) => ({
          result: unwrap(res.body!),
          meta: {
            totalCount: parseInt(res.headers.get('X-Total-Count') ?? '0', 10),
            totalPages:  parseInt(res.headers.get('X-Total-Pages')  ?? '0', 10),
          },
        })),
      );
  }
}

