import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AddAmendmentRequest, ClinicalNote, CreateClinicalNoteRequest, NoteAmendment, UpdateClinicalNoteRequest } from './notes.model';

@Injectable({ providedIn: 'root' })
export class NotesService {
  private readonly baseUrl = `${environment.apiBaseUrl}/clinical-notes`;

  constructor(private readonly http: HttpClient) {}

  list(): Observable<ClinicalNote[]> {
    return this.http.get<ClinicalNote[]>(this.baseUrl);
  }

  get(noteId: string): Observable<ClinicalNote> {
    return this.http.get<ClinicalNote>(`${this.baseUrl}/${noteId}`);
  }

  create(request: CreateClinicalNoteRequest): Observable<ClinicalNote> {
    return this.http.post<ClinicalNote>(this.baseUrl, request);
  }

  update(noteId: string, request: UpdateClinicalNoteRequest): Observable<ClinicalNote> {
    return this.http.put<ClinicalNote>(`${this.baseUrl}/${noteId}`, request);
  }

  sign(noteId: string): Observable<ClinicalNote> {
    return this.http.post<ClinicalNote>(`${this.baseUrl}/${noteId}/sign`, {});
  }

  addAmendment(noteId: string, request: AddAmendmentRequest): Observable<NoteAmendment> {
    return this.http.post<NoteAmendment>(`${this.baseUrl}/${noteId}/amendments`, request);
  }
}
