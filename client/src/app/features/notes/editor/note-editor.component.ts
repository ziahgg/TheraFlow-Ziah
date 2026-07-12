import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { ClinicalNote } from '../notes.model';
import { NotesService } from '../notes.service';
import { SignConfirmationDialogComponent } from '../dialogs/sign-confirmation-dialog.component';
import { AddAmendmentDialogComponent } from '../dialogs/add-amendment-dialog.component';

@Component({
  selector: 'app-note-editor',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    SignConfirmationDialogComponent,
    AddAmendmentDialogComponent,
  ],
  templateUrl: './note-editor.component.html',
  styleUrl: './note-editor.component.scss',
})
export class NoteEditorComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notesService = inject(NotesService);
  private readonly fb = inject(FormBuilder);

  readonly note = signal<ClinicalNote | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly saveError = signal<string | null>(null);
  readonly signDialogOpen = signal(false);
  readonly amendmentDialogOpen = signal(false);

  readonly draftForm = this.fb.nonNullable.group({
    content: ['', Validators.required],
  });

  ngOnInit(): void {
    const noteId = this.route.snapshot.paramMap.get('id');
    if (!noteId) {
      this.router.navigateByUrl('/app/notes');
      return;
    }

    this.notesService.get(noteId).subscribe((note) => {
      this.note.set(note);
      this.draftForm.setValue({ content: note.content });
      this.loading.set(false);
    });
  }

  protected saveDraft(): void {
    const note = this.note();
    if (!note || this.draftForm.invalid || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);

    this.notesService.update(note.id, this.draftForm.getRawValue()).subscribe({
      next: (updated) => {
        this.saving.set(false);
        this.note.set(updated);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.saving.set(false);
        this.saveError.set(err.error?.detail ?? 'Could not save this draft.');
      },
    });
  }

  protected openSignDialog(): void {
    this.signDialogOpen.set(true);
  }

  protected onSignDialogClosed(): void {
    this.signDialogOpen.set(false);
  }

  protected onSigned(note: ClinicalNote): void {
    this.signDialogOpen.set(false);
    this.note.set(note);
  }

  protected openAmendmentDialog(): void {
    this.amendmentDialogOpen.set(true);
  }

  protected onAmendmentDialogClosed(): void {
    this.amendmentDialogOpen.set(false);
  }

  protected onAmendmentAdded(): void {
    this.amendmentDialogOpen.set(false);
    const note = this.note();
    if (note) {
      this.notesService.get(note.id).subscribe((updated) => this.note.set(updated));
    }
  }
}
