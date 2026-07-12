export type ClinicalNoteStatus = 'Draft' | 'Signed';

export interface NoteAmendment {
  id: string;
  content: string;
  createdAtUtc: string;
  createdByTherapistId: string;
  reason: string;
}

export interface ClinicalNote {
  id: string;
  appointmentId: string;
  therapistId: string;
  patientId: string;
  content: string;
  status: ClinicalNoteStatus;
  signedAtUtc: string | null;
  signedByTherapistId: string | null;
  amendments: NoteAmendment[];
}

export interface CreateClinicalNoteRequest {
  appointmentId: string;
  content: string;
}

export interface UpdateClinicalNoteRequest {
  content: string;
}

export interface AddAmendmentRequest {
  content: string;
  reason: string;
}
