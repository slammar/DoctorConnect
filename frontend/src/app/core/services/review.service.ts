import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedApiResult, PagedResult } from '../models/api-response.model';
import { unwrap, buildParams } from '../utils/api.utils';

export interface ReviewDto {
  id: string;
  doctorId: string;
  patientId: string;
  appointmentId: string;
  rating: number;
  comment?: string;
  isVerified: boolean;
  isReported: boolean;
  patientName: string;
  createdAt: string;
}

export interface CreateReviewRequest {
  appointmentId: string;
  rating: number;
  comment?: string;
}

export interface UpdateReviewRequest {
  rating?: number;
  comment?: string;
}

export interface GetDoctorReviewsQuery {
  page?: number;
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class ReviewService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/reviews`;

  /** POST /api/v1/reviews — Patient only */
  createReview(request: CreateReviewRequest): Observable<ReviewDto> {
    return this._http
      .post<ApiResponse<ReviewDto>>(this._baseUrl, request)
      .pipe(map(unwrap));
  }

  /** GET /api/v1/reviews/doctor/{doctorId} — Public */
  getDoctorReviews(
    doctorId: string,
    query: GetDoctorReviewsQuery = {},
  ): Observable<PagedApiResult<ReviewDto>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<ReviewDto>>>(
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

  /** PUT /api/v1/reviews/{id} — Patient only */
  updateReview(id: string, request: UpdateReviewRequest): Observable<ReviewDto> {
    return this._http
      .put<ApiResponse<ReviewDto>>(`${this._baseUrl}/${id}`, request)
      .pipe(map(unwrap));
  }

  /** DELETE /api/v1/reviews/{id} — Patient or Admin */
  deleteReview(id: string): Observable<void> {
    return this._http
      .delete<ApiResponse<null>>(`${this._baseUrl}/${id}`)
      .pipe(map(() => void 0));
  }

  /** GET /api/v1/reviews/my-pending — Doctor: reviews pending on their profile */
  getPendingForDoctor(query: { page?: number; pageSize?: number } = {}): Observable<PagedApiResult<ReviewDto>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<ReviewDto>>>(
        `${this._baseUrl}/my-pending`,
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

  /** POST /api/v1/reviews/{id}/doctor-moderate — Doctor accepts or removes a review */
  doctorModerate(id: string, approve: boolean): Observable<void> {
    return this._http
      .post<ApiResponse<null>>(`${this._baseUrl}/${id}/doctor-moderate`, { approve })
      .pipe(map(() => void 0));
  }
}

