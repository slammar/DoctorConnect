import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedApiResult, PagedResult } from '../models/api-response.model';
import { unwrap, buildParams } from '../utils/api.utils';
import { PendingDoctor, VerifyDoctorRequest } from '../models/admin.model';
import { ReviewDto } from './review.service';

// ── Review moderation ─────────────────────────────────────────────────────────

export interface GetPendingReviewsQuery {
  page?:         number;
  pageSize?:     number;
  reportedOnly?: boolean;
}

export interface ModerateReviewRequest {
  approve: boolean;
  note?:   string;
}

// ── Dashboard stats ───────────────────────────────────────────────────────────

export interface StatCard {
  value:         number;
  change:        number;
  changePercent: number;
}

export interface DataPoint {
  label: string;
  value: number;
}

export interface SpecialtyStatDto {
  specialtyName:    string;
  appointmentCount: number;
  averageFee:       number;
}

export interface DoctorRankDto {
  doctorId:         string;
  fullName:         string;
  specialty:        string;
  averageRating:    number;
  appointmentCount: number;
  revenue:          number;
}

export interface AdminDashboardStats {
  totalDoctors:          StatCard;
  verifiedDoctors:       StatCard;
  pendingDoctors:        StatCard;
  totalPatients:         StatCard;
  totalAppointments:     StatCard;
  appointmentsThisMonth: StatCard;
  revenueThisMonth:      StatCard;
  confirmationRate:      number;
  noShowRate:            number;
  cancellationRate:      number;
  appointmentsOverTime:  DataPoint[];
  revenueOverTime:       DataPoint[];
  topSpecialties:        SpecialtyStatDto[];
  topDoctors:            DoctorRankDto[];
}

// ── User management ───────────────────────────────────────────────────────────

export interface AdminUserDto {
  id:               string;
  fullName:         string;
  email:            string | null;
  phoneNumber:      string | null;
  role:             string;
  isActive:         boolean;
  isEmailVerified:  boolean;
  createdAt:        string;
  updatedAt:        string | null;
  appointmentCount: number;
}

export interface UserSearchQuery {
  search?:   string;
  role?:     string;
  isActive?: boolean;
  page?:     number;
  pageSize?: number;
}

export interface DeactivateUserRequest {
  reason: string;
}

// ── System settings ───────────────────────────────────────────────────────────

export interface SystemSettingDto {
  key:         string;
  value:       string | null;
  category:    string;
  dataType:    string;
  description: string | null;
  updatedAt:   string;
}

export interface BulkSettingUpdate {
  key:   string;
  value: string | null;
}

// ── Audit logs ────────────────────────────────────────────────────────────────

export interface AuditLogDto {
  id:            string;
  timestamp:     string;
  userId:        string | null;
  userEmail:     string | null;
  userRole:      string | null;
  action:        string;
  entityType:    string;
  entityId:      string | null;
  oldValue:      string | null;
  newValue:      string | null;
  ipAddress:     string | null;
  correlationId: string | null;
  isSuccess:     boolean;
  errorMessage:  string | null;
}

export interface AuditLogQuery {
  userId?:     string;
  entityType?: string;
  action?:     string;
  from?:       string;
  to?:         string;
  page?:       number;
  pageSize?:   number;
}

// ── Service ───────────────────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/admin`;

  // ── Doctor verification ───────────────────────────────────────────────────

  getPendingDoctors(page = 1, pageSize = 20): Observable<PagedResult<PendingDoctor>> {
    return this._http
      .get<ApiResponse<PagedResult<PendingDoctor>>>(
        `${this._baseUrl}/doctors/pending`,
        { params: { page, pageSize } },
      )
      .pipe(map(unwrap));
  }

  verifyDoctor(doctorId: string, request: VerifyDoctorRequest): Observable<void> {
    return this._http
      .patch<ApiResponse<null>>(
        `${this._baseUrl}/doctors/${doctorId}/verify`,
        request,
      )
      .pipe(map(() => void 0));
  }

  // ── Review moderation ─────────────────────────────────────────────────────

  getPendingReviews(query: GetPendingReviewsQuery = {}): Observable<PagedApiResult<ReviewDto>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<ReviewDto>>>(
        `${this._baseUrl}/reviews/pending`,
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

  moderateReview(reviewId: string, request: ModerateReviewRequest): Observable<ReviewDto> {
    return this._http
      .patch<ApiResponse<ReviewDto>>(
        `${this._baseUrl}/reviews/${reviewId}/moderate`,
        request,
      )
      .pipe(map(unwrap));
  }

  // ── Dashboard stats ───────────────────────────────────────────────────────

  getDashboardStats(): Observable<AdminDashboardStats> {
    return this._http
      .get<ApiResponse<AdminDashboardStats>>(`${this._baseUrl}/stats`)
      .pipe(map(unwrap));
  }

  getAppointmentsOverTime(from?: string, to?: string, groupBy = 'day'): Observable<DataPoint[]> {
    let params = new HttpParams().set('groupBy', groupBy);
    if (from) params = params.set('from', from);
    if (to)   params = params.set('to', to);
    return this._http
      .get<ApiResponse<DataPoint[]>>(`${this._baseUrl}/stats/appointments`, { params })
      .pipe(map(unwrap));
  }

  getRevenueOverTime(from?: string, to?: string): Observable<DataPoint[]> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to)   params = params.set('to', to);
    return this._http
      .get<ApiResponse<DataPoint[]>>(`${this._baseUrl}/stats/revenue`, { params })
      .pipe(map(unwrap));
  }

  // ── User management ───────────────────────────────────────────────────────

  searchUsers(query: UserSearchQuery = {}): Observable<PagedApiResult<AdminUserDto>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<AdminUserDto>>>(
        `${this._baseUrl}/users`,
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

  getUser(id: string): Observable<AdminUserDto> {
    return this._http
      .get<ApiResponse<AdminUserDto>>(`${this._baseUrl}/users/${id}`)
      .pipe(map(unwrap));
  }

  activateUser(id: string): Observable<AdminUserDto> {
    return this._http
      .patch<ApiResponse<AdminUserDto>>(`${this._baseUrl}/users/${id}/activate`, {})
      .pipe(map(unwrap));
  }

  deactivateUser(id: string, request: DeactivateUserRequest): Observable<AdminUserDto> {
    return this._http
      .patch<ApiResponse<AdminUserDto>>(`${this._baseUrl}/users/${id}/deactivate`, request)
      .pipe(map(unwrap));
  }

  deleteUser(id: string): Observable<void> {
    return this._http
      .delete<ApiResponse<null>>(`${this._baseUrl}/users/${id}`)
      .pipe(map(() => void 0));
  }

  resetUserPassword(id: string): Observable<{ temporaryPassword: string }> {
    return this._http
      .post<ApiResponse<{ temporaryPassword: string }>>(`${this._baseUrl}/users/${id}/reset-password`, {})
      .pipe(map(unwrap));
  }

  // ── Reports / CSV export ──────────────────────────────────────────────────

  exportAppointmentsCsv(from?: string, to?: string): Observable<void> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to)   params = params.set('to', to);

    return this._http
      .get(`${this._baseUrl}/reports/appointments/csv`, { params, responseType: 'blob' })
      .pipe(
        map((blob) => {
          const url = URL.createObjectURL(blob);
          const a   = document.createElement('a');
          a.href     = url;
          a.download = `appointments_${new Date().toISOString().slice(0, 10)}.csv`;
          a.click();
          URL.revokeObjectURL(url);
        }),
      );
  }

  exportUsersCsv(role?: string): void {
    let url = `${this._baseUrl}/reports/users/csv`;
    if (role) url += `?role=${encodeURIComponent(role)}`;
    window.open(url, '_blank');
  }

  // ── System settings ───────────────────────────────────────────────────────

  getSettings(): Observable<Record<string, SystemSettingDto[]>> {
    return this._http
      .get<ApiResponse<Record<string, SystemSettingDto[]>>>(`${this._baseUrl}/config`)
      .pipe(map(unwrap));
  }

  bulkUpdateSettings(updates: BulkSettingUpdate[]): Observable<void> {
    return this._http
      .put<ApiResponse<null>>(`${this._baseUrl}/config`, updates)
      .pipe(map(() => void 0));
  }

  // ── Audit logs ────────────────────────────────────────────────────────────

  searchAuditLogs(query: AuditLogQuery = {}): Observable<PagedApiResult<AuditLogDto>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<AuditLogDto>>>(
        `${this._baseUrl}/audit-logs`,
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

  getAuditLog(id: string): Observable<AuditLogDto> {
    return this._http
      .get<ApiResponse<AuditLogDto>>(`${this._baseUrl}/audit-logs/${id}`)
      .pipe(map(unwrap));
  }
}

