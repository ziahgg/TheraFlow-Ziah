import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { SchedulingService } from '../scheduling.service';

@Component({
  selector: 'app-cancel-appointment-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ModalComponent, ButtonComponent],
  templateUrl: './cancel-appointment-dialog.component.html',
})
export class CancelAppointmentDialogComponent {
  readonly open = input(false);
  readonly appointmentId = input<string | null>(null);

  readonly closed = output<void>();
  readonly cancelledAppointment = output<void>();

  private readonly fb = inject(FormBuilder);
  private readonly schedulingService = inject(SchedulingService);

  readonly form = this.fb.nonNullable.group({
    reason: ['', Validators.required],
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  constructor() {
    effect(
      () => {
        if (this.open()) {
          this.form.reset({ reason: '' });
          this.errorMessage.set(null);
        }
      },
      { allowSignalWrites: true },
    );
  }

  submit(): void {
    const appointmentId = this.appointmentId();
    if (this.form.invalid || this.submitting() || !appointmentId) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.schedulingService.cancelAppointment(appointmentId, this.form.getRawValue()).subscribe({
      next: () => {
        this.submitting.set(false);
        this.cancelledAppointment.emit();
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Could not cancel this appointment.');
      },
    });
  }

  close(): void {
    this.closed.emit();
  }
}
