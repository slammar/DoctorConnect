import { PagedQuery } from './api-response.model';

// ── Enums ─────────────────────────────────────────────────────────────────────

/** Mirrors backend AppointmentStatus enum (values must match server serialisation). */
export type AppointmentStatus =
  | 'Pending'
  | 'Confirmed'
  | 'Cancelled'
  | 'Completed'
  | 'NoShow'
  | 'Rescheduled';

// ── Embedded summaries ────────────────────────────────────────────────────────

export interface DoctorSummary {
  id: string;
  fullName: string;
  speciality: string;
  clinicName: string | null;
  city: string | null;
  profilePictureUrl: string | null;
  averageRating: number;
}

export interface PatientSummary {
  id: string;
  fullName: string;
  phoneNumber: string | null;
  email: string | null;
  gender: 0 | 1 | null;       // 0 = Male, 1 = Female
  dateOfBirth: string | null;  // ISO 8601
  bloodType: string | null;
  allergies: string | null;
  chronicConditions: string | null;
}

// ── Response DTOs ─────────────────────────────────────────────────────────────

export interface AppointmentSummary {
  id: string;
  scheduledAt: string;      // ISO 8601 UTC
  endTime: string | null;
  status: AppointmentStatus;
  statusLabel: string;
  isVirtual: boolean;
  reason: string | null;
  fee: number | null;
  doctor: DoctorSummary;
}

export interface AppointmentDetail extends AppointmentSummary {
  notes: string | null;
  cancellationReason: string | null;
  isPaid: boolean;
  isFirstVisit: boolean;
  meetingLink: string | null;
  confirmedAt: string | null;
  cancelledAt: string | null;
  patient: PatientSummary;
}

// ── Request DTOs ──────────────────────────────────────────────────────────────

export interface CreateAppointmentRequest {
  doctorId: string;
  scheduledAt: string;      // ISO 8601 UTC
  reason?: string | null;
  isFirstVisit: boolean;
  isVirtual: boolean;
}

export interface UpdateAppointmentRequest {
  scheduledAt?: string | null;
  reason?: string | null;
  notes?: string | null;
  isVirtual?: boolean | null;
}

export interface CancelAppointmentRequest {
  reason: string;           // min 10 chars
}

export interface GetAppointmentsQuery extends PagedQuery {
  status?: AppointmentStatus;
}
