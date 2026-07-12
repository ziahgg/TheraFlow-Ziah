import { CommonModule } from '@angular/common';
import { Component, computed, OnInit, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { addDays, formatDayHeader, formatTime, formatWeekRange, isSameDay, startOfWeek } from '../../../shared/date-utils';
import { CreateAppointmentDialogComponent } from '../dialogs/create-appointment-dialog.component';
import { CancelAppointmentDialogComponent } from '../dialogs/cancel-appointment-dialog.component';
import { Appointment, Patient, Therapist } from '../scheduling.model';
import { SchedulingService } from '../scheduling.service';

@Component({
  selector: 'app-calendar',
  standalone: true,
  imports: [CommonModule, BadgeComponent, ButtonComponent, CreateAppointmentDialogComponent, CancelAppointmentDialogComponent],
  templateUrl: './calendar.component.html',
  styleUrl: './calendar.component.scss',
})
export class CalendarComponent implements OnInit {
  private readonly weekStartSignal = signal(startOfWeek(new Date()));
  private readonly appointments = signal<Appointment[]>([]);
  private readonly patients = signal<Patient[]>([]);
  private readonly therapist = signal<Therapist | null>(null);
  private readonly loading = signal(true);

  readonly createDialogOpen = signal(false);
  readonly cancelDialogOpen = signal(false);
  readonly cancellingAppointmentId = signal<string | null>(null);

  readonly weekRangeLabel = computed(() => formatWeekRange(this.weekStartSignal()));
  readonly days = computed(() => Array.from({ length: 7 }, (_, i) => addDays(this.weekStartSignal(), i)));
  readonly patientsById = computed(() => new Map(this.patients().map((p) => [p.id, p])));
  readonly isLoading = this.loading.asReadonly();
  readonly therapistId = computed(() => this.therapist()?.id ?? '');
  readonly patientList = this.patients.asReadonly();

  constructor(private readonly schedulingService: SchedulingService) {}

  ngOnInit(): void {
    this.loadAll();
  }

  protected dayHeader(day: Date): string {
    return formatDayHeader(day);
  }

  protected appointmentsForDay(day: Date): Appointment[] {
    return this.appointments()
      .filter((a) => isSameDay(new Date(a.startUtc), day))
      .sort((a, b) => a.startUtc.localeCompare(b.startUtc));
  }

  protected timeRange(appointment: Appointment): string {
    return `${formatTime(appointment.startUtc)} – ${formatTime(appointment.endUtc)}`;
  }

  protected patientName(appointment: Appointment): string {
    return this.patientsById().get(appointment.patientId)?.fullName ?? 'Unknown patient';
  }

  protected isToday(day: Date): boolean {
    return isSameDay(day, new Date());
  }

  protected previousWeek(): void {
    this.weekStartSignal.update((start) => addDays(start, -7));
  }

  protected nextWeek(): void {
    this.weekStartSignal.update((start) => addDays(start, 7));
  }

  protected openCreateDialog(): void {
    this.createDialogOpen.set(true);
  }

  protected onCreateDialogClosed(): void {
    this.createDialogOpen.set(false);
  }

  protected onAppointmentScheduled(): void {
    this.createDialogOpen.set(false);
    this.loadAppointments();
  }

  protected openCancelDialog(appointment: Appointment): void {
    this.cancellingAppointmentId.set(appointment.id);
    this.cancelDialogOpen.set(true);
  }

  protected onCancelDialogClosed(): void {
    this.cancelDialogOpen.set(false);
    this.cancellingAppointmentId.set(null);
  }

  protected onAppointmentCancelled(): void {
    this.cancelDialogOpen.set(false);
    this.cancellingAppointmentId.set(null);
    this.loadAppointments();
  }

  private loadAll(): void {
    this.loading.set(true);
    forkJoin({
      therapists: this.schedulingService.listTherapists(),
      patients: this.schedulingService.listPatients(),
      appointments: this.schedulingService.listAppointments(),
    }).subscribe(({ therapists, patients, appointments }) => {
      this.therapist.set(therapists[0] ?? null);
      this.patients.set(patients);
      this.appointments.set(appointments);
      this.loading.set(false);
    });
  }

  private loadAppointments(): void {
    this.schedulingService.listAppointments().subscribe((appointments) => this.appointments.set(appointments));
  }
}
