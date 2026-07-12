import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { formatTime } from '../../../shared/date-utils';
import { Appointment } from '../../scheduling/scheduling.model';
import { ClinicalNote } from '../notes.model';
import { NotesService } from '../notes.service';

@Component({
  selector: 'app-new-note-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ModalComponent, ButtonComponent],
  templateUrl: './new-note-dialog.component.html',
})
export class NewNoteDialogComponent {
  readonly open = input(false);
  readonly appointments = input<Appointment[]>([]);

  readonly closed = output<void>();
  readonly created = output<ClinicalNote>();

  private readonly fb = inject(FormBuilder);
  private readonly notesService = inject(NotesService);

  readonly form = this.fb.nonNullable.group({
    appointmentId: ['', Validators.required],
    content: ['', Validators.required],
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  constructor() {
    effect(
      () => {
        if (this.open()) {
          this.form.reset({ appointmentId: '', content: '' });
          this.errorMessage.set(null);
        }
      },
      { allowSignalWrites: true },
    );
  }

  protected formatTime = formatTime;

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.notesService.create(this.form.getRawValue()).subscribe({
      next: (note) => {
        this.submitting.set(false);
        this.created.emit(note);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Could not create this note.');
      },
    });
  }

  close(): void {
    this.closed.emit();
  }
}
