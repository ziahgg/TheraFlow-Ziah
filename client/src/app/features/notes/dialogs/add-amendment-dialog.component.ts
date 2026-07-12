import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { NoteAmendment } from '../notes.model';
import { NotesService } from '../notes.service';

@Component({
  selector: 'app-add-amendment-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ModalComponent, ButtonComponent],
  templateUrl: './add-amendment-dialog.component.html',
})
export class AddAmendmentDialogComponent {
  readonly open = input(false);
  readonly noteId = input<string | null>(null);

  readonly closed = output<void>();
  readonly added = output<NoteAmendment>();

  private readonly fb = inject(FormBuilder);
  private readonly notesService = inject(NotesService);

  readonly form = this.fb.nonNullable.group({
    content: ['', Validators.required],
    reason: ['', Validators.required],
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  constructor() {
    effect(
      () => {
        if (this.open()) {
          this.form.reset({ content: '', reason: '' });
          this.errorMessage.set(null);
        }
      },
      { allowSignalWrites: true },
    );
  }

  submit(): void {
    const noteId = this.noteId();
    if (this.form.invalid || this.submitting() || !noteId) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.notesService.addAmendment(noteId, this.form.getRawValue()).subscribe({
      next: (amendment) => {
        this.submitting.set(false);
        this.added.emit(amendment);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Could not add this amendment.');
      },
    });
  }

  close(): void {
    this.closed.emit();
  }
}
