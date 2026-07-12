import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { toIsoUtc } from '../../../shared/date-utils';
import { Patient } from '../scheduling.model';
import { SchedulingService } from '../scheduling.service';

@Component({
  selector: 'app-create-appointment-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ModalComponent, ButtonComponent],
  templateUrl: './create-appointment-dialog.component.html',
  styleUrl: './create-appointment-dialog.component.scss',
})
export class CreateAppointmentDialogComponent {
  readonly open = input(false);
  readonly therapistId = input.required<string>();
  readonly patients = input<Patient[]>([]);
  readonly defaultDate = input<string>('');

  readonly closed = output<void>();
  readonly scheduled = output<void>();

  private readonly fb = inject(FormBuilder);
  private readonly schedulingService = inject(SchedulingService);

  readonly form = this.fb.nonNullable.group({
    patientId: ['', Validators.required],
    date: ['', Validators.required],
    startTime: ['', Validators.required],
    endTime: ['', Validators.required],
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  constructor() {
    effect(
      () => {
        if (this.open()) {
          this.form.reset({ patientId: '', date: this.defaultDate(), startTime: '', endTime: '' });
          this.errorMessage.set(null);
        }
      },
      { allowSignalWrites: true },
    );
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      return;
    }

    const { patientId, date, startTime, endTime } = this.form.getRawValue();
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.schedulingService
      .scheduleAppointment({
        therapistId: this.therapistId(),
        patientId,
        startUtc: toIsoUtc(date, startTime),
        endUtc: toIsoUtc(date, endTime),
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.scheduled.emit();
        },
        error: (err: { error?: ProblemDetails }) => {
          this.submitting.set(false);
          // Conflict (double-booking) and validation (outside availability) both surface here,
          // verbatim from the Api's problem+json body — see ExceptionHandlingMiddleware.
          this.errorMessage.set(err.error?.detail ?? 'Could not schedule this appointment.');
        },
      });
  }

  cancel(): void {
    this.closed.emit();
  }
}
