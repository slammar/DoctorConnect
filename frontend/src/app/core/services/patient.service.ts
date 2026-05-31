import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedApiResult, PagedResult } from '../models/api-response.model';
import { unwrap, buildParams } from '../utils/api.utils';
import { AppointmentSummary, GetAppointmentsQuery } from '../models/appointment.model';

const API_ORIGIN = environment.apiBaseUrl.replace(/\/api\/v1$/, '');

export interface PatientProfile {
  id: string;
  userId: string;
  fullName: string;
  email?: string;
  phoneNumber?: string;
  gender: number;
  dateOfBirth?: string;
  address?: string;
  city?: string;
  bloodType?: string;
  allergies?: string;
  chronicConditions?: string;
  emergencyContactName?: string;
  emergencyContactPhone?: string;
  insuranceProvider?: string;
  insuranceNumber?: string;
  preferredLanguage: number;
  profilePictureUrl?: string;
}

export interface UpdatePatientProfileRequest {
  address?: string;
  city?: string;
  bloodType?: string;
  allergies?: string;
  chronicConditions?: string;
  emergencyContactName?: string;
  emergencyContactPhone?: string;
  insuranceProvider?: string;
  insuranceNumber?: string;
  preferredLanguage?: number;
}

export interface PatientDocument {
  id: string;
  documentType: number;
  typeLabel: string;
  fileName: string;
  fileUrl: string;
  description?: string;
  createdAt: string;
}

export interface MedicationDto {
  name:      string;
  dose?:     string;
  frequency?: string;
}

export interface SurgeryDto {
  name:       string;
  year?:      number;
  notes?:     string;
}

export interface MedicalHistory {
  chronicConditions:  string[];
  allergies:          string[];
  currentMedications: MedicationDto[];
  pastSurgeries:      SurgeryDto[];
  familyHistory?:     string;
  notes?:             string;
}

@Injectable({ providedIn: 'root' })
export class PatientService {
  private readonly _http    = inject(HttpClient);
  private readonly _baseUrl = `${environment.apiBaseUrl}/patients`;

  /** GET /api/v1/patients/me — authenticated patient's own profile */
  getMyProfile(): Observable<PatientProfile> {
    return this._http
      .get<ApiResponse<PatientProfile>>(`${this._baseUrl}/me`)
      .pipe(map(unwrap));
  }

  /** GET /api/v1/patients/{id} */
  getPatientProfile(id: string): Observable<PatientProfile> {
    return this._http
      .get<ApiResponse<PatientProfile>>(`${this._baseUrl}/${id}`)
      .pipe(map(unwrap));
  }

  /** PUT /api/v1/patients/{id} */
  updatePatientProfile(id: string, request: UpdatePatientProfileRequest): Observable<PatientProfile> {
    return this._http
      .put<ApiResponse<PatientProfile>>(`${this._baseUrl}/${id}`, request)
      .pipe(map(unwrap));
  }

  /** PUT /api/v1/patients/me — convenience alias */
  updateMyProfile(request: UpdatePatientProfileRequest): Observable<PatientProfile> {
    return this._http
      .put<ApiResponse<PatientProfile>>(`${this._baseUrl}/me`, request)
      .pipe(map(unwrap));
  }

  /** POST /api/v1/uploads/avatar — upload profile picture (JPEG/PNG/WebP, max 5 MB) */
  uploadAvatar(file: File): Observable<{ url: string }> {
    const form = new FormData();
    form.append('file', file);
    return this._http
      .post<ApiResponse<{ url: string }>>(`${API_ORIGIN}/api/v1/uploads/avatar`, form)
      .pipe(map(unwrap));
  }

  /** Constructs the full URL for a profile picture path returned by the API */
  static avatarSrc(profilePictureUrl: string | undefined): string | null {
    if (!profilePictureUrl) return null;
    return profilePictureUrl.startsWith('http')
      ? profilePictureUrl
      : `${API_ORIGIN}${profilePictureUrl}`;
  }

  /** GET /api/v1/patients/{id}/appointments */
  getPatientAppointments(
    id: string,
    query: GetAppointmentsQuery = {},
  ): Observable<PagedApiResult<AppointmentSummary>> {
    const params = buildParams(query);
    return this._http
      .get<ApiResponse<PagedResult<AppointmentSummary>>>(
        `${this._baseUrl}/${id}/appointments`,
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

  /** GET /api/v1/patients/{id}/documents */
  getPatientDocuments(id: string): Observable<PatientDocument[]> {
    return this._http
      .get<ApiResponse<PatientDocument[]>>(`${this._baseUrl}/${id}/documents`)
      .pipe(map(unwrap), map(docs => docs.map(d => this._absoluteDoc(d))));
  }

  /** POST /api/v1/patients/{id}/documents — multipart form */
  uploadDocument(id: string, formData: FormData): Observable<PatientDocument> {
    return this._http
      .post<ApiResponse<PatientDocument>>(`${this._baseUrl}/${id}/documents`, formData)
      .pipe(map(unwrap), map(d => this._absoluteDoc(d)));
  }

  private _absoluteDoc(doc: PatientDocument): PatientDocument {
    if (doc.fileUrl && !doc.fileUrl.startsWith('http')) {
      return { ...doc, fileUrl: `${API_ORIGIN}${doc.fileUrl}` };
    }
    return doc;
  }

  /** DELETE /api/v1/patients/{id}/documents/{docId} */
  deleteDocument(patientId: string, docId: string): Observable<void> {
    return this._http
      .delete<ApiResponse<null>>(`${this._baseUrl}/${patientId}/documents/${docId}`)
      .pipe(map(() => void 0));
  }

  /** GET /api/v1/patients/me/medical-history */
  getMedicalHistory(): Observable<MedicalHistory> {
    return this._http
      .get<ApiResponse<MedicalHistory>>(`${this._baseUrl}/me/medical-history`)
      .pipe(map(unwrap));
  }

  /** PUT /api/v1/patients/me/medical-history */
  updateMedicalHistory(request: MedicalHistory): Observable<MedicalHistory> {
    return this._http
      .put<ApiResponse<MedicalHistory>>(`${this._baseUrl}/me/medical-history`, request)
      .pipe(map(unwrap));
  }
}

