import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { SchedulingService } from '../../scheduling/scheduling.service';
import { Appointment, Patient } from '../../scheduling/scheduling.model';
import { ClinicalNote } from '../notes.model';
import { NotesService } from '../notes.service';
import { NewNoteDialogComponent } from '../dialogs/new-note-dialog.component';

@Component({
  selector: 'app-notes-list',
  standalone: true,
  imports: [CommonModule, BadgeComponent, ButtonComponent, NewNoteDialogComponent],
  templateUrl: './notes-list.component.html',
  styleUrl: './notes-list.component.scss',
})
export class NotesListComponent implements OnInit {
  private readonly notesService = inject(NotesService);
  private readonly schedulingService = inject(SchedulingService);
  private readonly router = inject(Router);

  private readonly notes = signal<ClinicalNote[]>([]);
  private readonly patients = signal<Patient[]>([]);
  private readonly appointments = signal<Appointment[]>([]);

  readonly loading = signal(true);
  readonly newNoteDialogOpen = signal(false);

  readonly patientsById = computed(() => new Map(this.patients().map((p) => [p.id, p])));
  readonly appointmentsById = computed(() => new Map(this.appointments().map((a) => [a.id, a])));
  readonly noteList = computed(() =>
    [...this.notes()].sort((a, b) => (this.appointmentDate(b.appointmentId) ?? '').localeCompare(this.appointmentDate(a.appointmentId) ?? '')),
  );
  readonly appointmentList = this.appointments.asReadonly();

  /** Appointments that don't have a note yet — the only ones offered when creating a new note. */
  readonly notableAppointments = computed(() => {
    const notedAppointmentIds = new Set(this.notes().map((n) => n.appointmentId));
    return this.appointments().filter((a) => !notedAppointmentIds.has(a.id));
  });

  ngOnInit(): void {
    this.reload();
  }

  protected patientName(note: ClinicalNote): string {
    return this.patientsById().get(note.patientId)?.fullName ?? 'Unknown patient';
  }

  protected appointmentDate(appointmentId: string): string | null {
    return this.appointmentsById().get(appointmentId)?.startUtc ?? null;
  }

  protected openNote(note: ClinicalNote): void {
    this.router.navigate(['/app/notes', note.id]);
  }

  protected openNewNoteDialog(): void {
    this.newNoteDialogOpen.set(true);
  }

  protected onNewNoteDialogClosed(): void {
    this.newNoteDialogOpen.set(false);
  }

  protected onNoteCreated(note: ClinicalNote): void {
    this.newNoteDialogOpen.set(false);
    this.router.navigate(['/app/notes', note.id]);
  }

  private reload(): void {
    this.loading.set(true);
    forkJoin({
      notes: this.notesService.list(),
      patients: this.schedulingService.listPatients(),
      appointments: this.schedulingService.listAppointments(),
    }).subscribe(({ notes, patients, appointments }) => {
      this.notes.set(notes);
      this.patients.set(patients);
      this.appointments.set(appointments);
      this.loading.set(false);
    });
  }
}
