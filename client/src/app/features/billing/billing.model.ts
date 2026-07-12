export type InvoiceStatus = 'Draft' | 'Submitted' | 'Paid' | 'Overdue';
export type PaymentMethod = 'Card' | 'Cash' | 'Insurance';

export interface PaymentRecord {
  id: string;
  amount: number;
  method: PaymentMethod;
  paidAtUtc: string;
}

export interface Invoice {
  id: string;
  appointmentId: string;
  patientId: string;
  amount: number;
  status: InvoiceStatus;
  issuedAtUtc: string;
  paidAtUtc: string | null;
  payments: PaymentRecord[];
}

export interface RecordPaymentRequest {
  amount: number;
  method: PaymentMethod;
}
