import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, shareReplay, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedApiResult, PagedResult } from '../models/api-response.model';
import { unwrap, buildParams } from '../utils/api.utils';
import {
  BlockedTime,
  BlockedTimeRequest,
  Doctor,
  DoctorAvailability,
  DoctorDetail,
  DoctorStatistics,
  Schedule,
  ScheduleSlotRequest,
  SearchDoctorsQuery,
  SetScheduleRequest,
  Specialty,
  TimeSlot,
  UpdateDoctorRequest,
} from '../models/doctor.model';

@Injectable({ providedIn: 'root' })
export class DoctorService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/doctors`;

  // Cached once per app session — specialties are rarely created/deleted
  private readonly _specialties$ = this._http
    .get<ApiResponse<Specialty[]>>(`${environment.apiBaseUrl}/specialties`)
    .pipe(map(unwrap), shareReplay(1));

  // Shared observable for the authenticated doctor's own profile.
  // Both AppShellComponent and DashboardComponent call getMyProfile() during
  // the same navigation; this ensures only one network request is made.
  // Invalidated whenever the profile is mutated via updateProfile().
  private _myProfile$: Observable<DoctorDetail> | null = null;

  // ── Public ────────────────────────────────────────────────────────────────

  search(query: SearchDoctorsQuery = {}): Observable<PagedApiResult<Doctor>> {
    const params = buildParams(query);

    return this._http
      .get<ApiResponse<PagedResult<Doctor>>>(this._baseUrl, {
        params,
        observe: 'response',
      })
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

  getById(id: string): Observable<DoctorDetail> {
    return this._http
      .get<ApiResponse<DoctorDetail>>(`${this._baseUrl}/${id}`)
      .pipe(map(unwrap));
  }

  /** Returns the authenticated doctor's own full profile (requires Doctor role). */
  getMyProfile(skipLoading = false): Observable<DoctorDetail> {
    if (!this._myProfile$) {
      const options = skipLoading ? { headers: { 'X-Skip-Loading': 'true' } } : {};
      this._myProfile$ = this._http
        .get<ApiResponse<DoctorDetail>>(`${this._baseUrl}/me`, options)
        .pipe(map(unwrap), shareReplay(1));
    }
    return this._myProfile$;
  }

  /** Clears the cached own-profile so the next getMyProfile() call hits the network. */
  invalidateMyProfile(): void {
    this._myProfile$ = null;
  }

  getSpecialties(): Observable<Specialty[]> {
    return this._specialties$;
  }

  // ── Doctor-only ───────────────────────────────────────────────────────────

  updateProfile(id: string, request: UpdateDoctorRequest): Observable<DoctorDetail> {
    return this._http
      .put<ApiResponse<DoctorDetail>>(`${this._baseUrl}/${id}`, request)
      .pipe(map(unwrap), tap(() => this.invalidateMyProfile()));
  }

  getStatistics(id: string, skipLoading = false): Observable<DoctorStatistics> {
    const options = skipLoading ? { headers: { 'X-Skip-Loading': 'true' } } : {};
    return this._http
      .get<ApiResponse<DoctorStatistics>>(`${this._baseUrl}/${id}/statistics`, options)
      .pipe(map(unwrap));
  }

  getBlockedTimes(id: string): Observable<BlockedTime[]> {
    return this._http
      .get<ApiResponse<BlockedTime[]>>(`${this._baseUrl}/${id}/blocked-times`)
      .pipe(map(unwrap));
  }

  addBlockedTime(id: string, request: BlockedTimeRequest): Observable<BlockedTime> {
    return this._http
      .post<ApiResponse<BlockedTime>>(`${this._baseUrl}/${id}/blocked-times`, request)
      .pipe(map(unwrap));
  }

  deleteBlockedTime(doctorId: string, blockedTimeId: string): Observable<void> {
    return this._http
      .delete<ApiResponse<null>>(`${this._baseUrl}/${doctorId}/blocked-times/${blockedTimeId}`)
      .pipe(map(() => void 0));
  }

  // ── Schedule ──────────────────────────────────────────────────────────────

  getSchedule(doctorId: string): Observable<Schedule> {
    return this._http
      .get<ApiResponse<Schedule>>(`${this._baseUrl}/${doctorId}/schedule`)
      .pipe(map(unwrap));
  }

  setSchedule(doctorId: string, request: SetScheduleRequest): Observable<Schedule> {
    return this._http
      .put<ApiResponse<Schedule>>(`${this._baseUrl}/${doctorId}/schedule`, request)
      .pipe(map(unwrap));
  }

  addSlot(doctorId: string, request: ScheduleSlotRequest): Observable<DoctorAvailability> {
    return this._http
      .post<ApiResponse<DoctorAvailability>>(`${this._baseUrl}/${doctorId}/schedule/slots`, request)
      .pipe(map(unwrap));
  }

  updateSlot(doctorId: string, slotId: string, request: ScheduleSlotRequest): Observable<DoctorAvailability> {
    return this._http
      .put<ApiResponse<DoctorAvailability>>(`${this._baseUrl}/${doctorId}/schedule/slots/${slotId}`, request)
      .pipe(map(unwrap));
  }

  deleteSlot(doctorId: string, slotId: string): Observable<void> {
    return this._http
      .delete<ApiResponse<null>>(`${this._baseUrl}/${doctorId}/schedule/slots/${slotId}`)
      .pipe(map(() => void 0));
  }

  toggleSlot(doctorId: string, slotId: string): Observable<DoctorAvailability> {
    return this._http
      .patch<ApiResponse<DoctorAvailability>>(`${this._baseUrl}/${doctorId}/schedule/slots/${slotId}/toggle`, {})
      .pipe(map(unwrap));
  }

  getAvailableSlots(doctorId: string, date: string): Observable<TimeSlot[]> {
    const params = new HttpParams().set('date', date);
    return this._http
      .get<ApiResponse<TimeSlot[]>>(`${this._baseUrl}/${doctorId}/slots`, { params })
      .pipe(map(unwrap));
  }

  getAvailableSlotsRange(doctorId: string, from: string, to: string): Observable<Record<string, TimeSlot[]>> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this._http
      .get<ApiResponse<Record<string, TimeSlot[]>>>(`${this._baseUrl}/${doctorId}/slots/range`, { params })
      .pipe(map(unwrap));
  }

  applyTemplate(doctorId: string, template: number): Observable<Schedule> {
    return this._http
      .post<ApiResponse<Schedule>>(`${this._baseUrl}/${doctorId}/schedule/template`, { template })
      .pipe(map(unwrap));
  }
}

