import { Component, inject, input, output, signal } from '@angular/core';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { ClinicalNote } from '../notes.model';
import { NotesService } from '../notes.service';

@Component({
  selector: 'app-sign-confirmation-dialog',
  standalone: true,
  imports: [ModalComponent, ButtonComponent],
  templateUrl: './sign-confirmation-dialog.component.html',
})
export class SignConfirmationDialogComponent {
  readonly open = input(false);
  readonly noteId = input<string | null>(null);

  readonly closed = output<void>();
  readonly signed = output<ClinicalNote>();

  private readonly notesService = inject(NotesService);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  confirm(): void {
    const noteId = this.noteId();
    if (!noteId || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.notesService.sign(noteId).subscribe({
      next: (note) => {
        this.submitting.set(false);
        this.signed.emit(note);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Could not sign this note.');
      },
    });
  }

  close(): void {
    this.closed.emit();
  }
}
