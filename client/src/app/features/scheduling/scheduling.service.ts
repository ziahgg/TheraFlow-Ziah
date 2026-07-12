import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Appointment,
  CancelAppointmentRequest,
  Patient,
  ScheduleAppointmentRequest,
  Therapist,
} from './scheduling.model';

@Injectable({ providedIn: 'root' })
export class SchedulingService {
  private readonly baseUrl = `${environment.apiBaseUrl}/scheduling`;

  constructor(private readonly http: HttpClient) {}

  /** For a Therapist caller, the Api scopes this to exactly their own profile. */
  listTherapists(): Observable<Therapist[]> {
    return this.http.get<Therapist[]>(`${this.baseUrl}/therapists`);
  }

  listPatients(): Observable<Patient[]> {
    return this.http.get<Patient[]>(`${this.baseUrl}/patients`);
  }

  listAppointments(): Observable<Appointment[]> {
    return this.http.get<Appointment[]>(`${this.baseUrl}/appointments`);
  }

  scheduleAppointment(request: ScheduleAppointmentRequest): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.baseUrl}/appointments`, request);
  }

  cancelAppointment(appointmentId: string, request: CancelAppointmentRequest): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.baseUrl}/appointments/${appointmentId}/cancel`, request);
  }
}
