export interface PendingDoctor {
  doctorId: string;
  userId: string;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  licenseNumber: string;
  specialtyFr: string;
  clinicName: string;
  city: string | null;
  biography: string | null;
  registeredAt: string;
}

export interface VerifyDoctorRequest {
  approve: boolean;
  note?: string | null;
}
