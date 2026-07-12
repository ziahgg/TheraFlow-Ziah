import { Role } from './user.model';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  userId: string;
  email: string;
  roles: Role[];
}

export interface MeResponse {
  userId: string;
  email: string;
  displayName: string;
  roles: Role[];
}
