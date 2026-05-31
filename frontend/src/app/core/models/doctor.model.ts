import { PagedQuery } from './api-response.model';

// ── Specialty ─────────────────────────────────────────────────────────────────

export interface Specialty {
  id: string;
  code: string;
  nameFr: string;
  nameAr: string;
  iconUrl: string | null;
}

// ── Doctor summary (list view) ────────────────────────────────────────────────

export type SubscriptionTier = 'Free' | 'Basic' | 'Premium' | 'Enterprise';

export interface Doctor {
  id: string;
  fullName: string;
  speciality: string;
  specialtyId: string;
  licenseNumber: string;
  city: string | null;
  clinicName: string | null;
  consultationFee: number | null;
  rating: number;
  averageRating: number;
  isVerified: boolean;
  isAvailable: boolean;
  subscriptionTier: SubscriptionTier;
  profilePictureUrl: string | null;
  bio: string | null;
  yearsOfExperience: number;
  distanceKm: number | null;
  totalReviews: number;
}

// ── Doctor detail (profile view) ──────────────────────────────────────────────

export interface DoctorDetail extends Doctor {
  userId: string;
  phoneNumber: string | null;
  address: string | null;
  workingHours: DoctorAvailability[];
  totalReviews: number;
  consultationDurationMinutes: number;
  todayAvailableSlots: TimeSlot[];
}

export interface DoctorAvailability {
  id: string;
  dayOfWeek: number;          // 0 = Sunday … 6 = Saturday
  startTime: string;          // "HH:mm"
  endTime: string;
  slotDurationMinutes: number;
  isActive: boolean;
}

export interface TimeSlot {
  startTime: string;   // "HH:mm"
  endTime: string;
  isAvailable: boolean;
  isBooked?: boolean;
  isBlocked?: boolean;
  isPast?: boolean;
}

// ── Schedule ──────────────────────────────────────────────────────────────────

export interface Schedule {
  doctorId: string;
  consultationDurationMinutes: number;
  slots: DoctorAvailability[];
  lastUpdatedAt: string | null;   // ISO 8601
}

export interface ScheduleSlotRequest {
  dayOfWeek: number;    // 0–6
  startTime: string;    // "HH:mm"
  endTime: string;      // "HH:mm"
}

export interface SetScheduleRequest {
  slots: ScheduleSlotRequest[];
}

// ── Statistics ────────────────────────────────────────────────────────────────

export interface DoctorStatistics {
  totalAppointments: number;
  completedAppointments: number;
  upcomingAppointments: number;
  cancelledAppointments: number;
  totalRevenue: number;
  averageRating: number;
  totalReviews: number;
}

// ── Blocked times ─────────────────────────────────────────────────────────────

export interface BlockedTime {
  id: string;
  doctorId: string;
  startUtc: string;    // ISO 8601
  endUtc: string;
  reason: string | null;
  createdAt: string;
}

export interface BlockedTimeRequest {
  startUtc: string;    // ISO 8601
  endUtc: string;
  reason?: string | null;
}

// ── Update profile ────────────────────────────────────────────────────────────

export interface UpdateDoctorRequest {
  bio?: string | null;
  clinicName?: string | null;
  clinicAddress?: string | null;
  city?: string | null;
  consultationFee?: number | null;
  consultationDurationMinutes?: number | null;
  isAvailable?: boolean | null;
  yearsOfExperience?: number | null;
  latitude?: number | null;
  longitude?: number | null;
}

// ── Search / filter ───────────────────────────────────────────────────────────

export type DoctorSortBy = 'Rating' | 'Distance' | 'Fee';

export interface SearchDoctorsQuery extends PagedQuery {
  specialtyId?: string;
  specialty?: string;
  city?: string;
  name?: string;
  date?: string;           // ISO 8601 date "yyyy-MM-dd"
  minRating?: number;
  latitude?: number;
  longitude?: number;
  sortBy?: DoctorSortBy;
  limit?: number;
  isVirtual?: boolean;
}
