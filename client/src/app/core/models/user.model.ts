export const ROLES = {
  Therapist: 'Therapist',
  Admin: 'Admin',
  BillingStaff: 'BillingStaff',
} as const;

export type Role = (typeof ROLES)[keyof typeof ROLES];

export interface CurrentUser {
  userId: string;
  email: string;
  displayName: string;
  roles: Role[];
}
