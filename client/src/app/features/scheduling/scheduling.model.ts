export interface Therapist {
  id: string;
  fullName: string;
  licenseNumber: string;
  identityUserId: string;
}

export interface Patient {
  id: string;
  fullName: string;
  dateOfBirth: string;
  email: string;
  phone: string | null;
  assignedTherapistId: string;
}

export type AppointmentStatus = 'Scheduled' | 'Completed' | 'Cancelled' | 'NoShow';

export interface Appointment {
  id: string;
  therapistId: string;
  patientId: string;
  startUtc: string;
  endUtc: string;
  status: AppointmentStatus;
  cancellationReason: string | null;
}

export interface ScheduleAppointmentRequest {
  therapistId: string;
  patientId: string;
  startUtc: string;
  endUtc: string;
}

export interface CancelAppointmentRequest {
  reason: string;
}
