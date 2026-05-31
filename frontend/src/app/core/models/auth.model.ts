// ── Auth request / response models ───────────────────────────────────────────

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  confirmPassword: string;
  phoneNumber?: string | null;
  role: UserRole;
}

export interface RegisterPatientRequest {
  firstName: string;
  lastName: string;
  email?: string | null;
  phoneNumber?: string | null;
  password: string;
  confirmPassword: string;
  gender?: string;
  dateOfBirth?: string | null;
}

export interface RegisterDoctorRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  confirmPassword: string;
  phoneNumber?: string | null;
  gender?: string;
  licenseNumber: string;
  specialtyId: string;
  clinicName: string;
  city: string;
  biography?: string | null;
}

export interface ForgotPasswordRequest {
  phoneNumber: string;
}

export interface ResetPasswordRequest {
  phoneNumber: string;
  otp: string;
  newPassword: string;
  confirmPassword: string;
}

export interface VerifyPhoneRequest {
  otp: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;        // ISO 8601 UTC
  user: UserInfo;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

// ── User / identity ───────────────────────────────────────────────────────────

export type UserRole = 'Patient' | 'Doctor' | 'Admin' | 'Staff';

/** Decoded from the JWT access token — includes only claims present in the token. */
export interface UserInfo {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  isEmailVerified: boolean;
}

/** Decoded JWT payload shape (jwt-decode result). */
export interface JwtPayload {
  sub: string;
  email: string;
  given_name: string;
  family_name: string;
  role: UserRole;
  is_active: string;
  is_email_verified: string;
  exp: number;
  iat: number;
  iss: string;
  aud: string;
}
