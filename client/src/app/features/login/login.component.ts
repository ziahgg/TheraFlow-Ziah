import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ROLES } from '../../core/models/user.model';
import { ProblemDetails } from '../../core/http/problem-details.model';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.authService.login(this.form.getRawValue()).subscribe({
      next: (user) => {
        this.submitting.set(false);
        const landing = user.roles.includes(ROLES.BillingStaff) && !user.roles.includes(ROLES.Therapist)
          ? '/app/billing'
          : '/app/calendar';
        this.router.navigateByUrl(landing);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Unable to sign in. Check your email and password.');
      },
    });
  }
}
