import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { ProblemDetails } from '../../../core/http/problem-details.model';
import { Invoice, PaymentMethod } from '../billing.model';
import { BillingService } from '../billing.service';

@Component({
  selector: 'app-record-payment-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ModalComponent, ButtonComponent],
  templateUrl: './record-payment-dialog.component.html',
})
export class RecordPaymentDialogComponent {
  readonly open = input(false);
  readonly invoice = input<Invoice | null>(null);

  readonly closed = output<void>();
  readonly recorded = output<Invoice>();

  private readonly fb = inject(FormBuilder);
  private readonly billingService = inject(BillingService);

  readonly form = this.fb.nonNullable.group({
    amount: [0, [Validators.required, Validators.min(0.01)]],
    method: this.fb.nonNullable.control<PaymentMethod>('Card', Validators.required),
  });

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  constructor() {
    effect(
      () => {
        const invoice = this.invoice();
        if (this.open() && invoice) {
          const alreadyPaid = invoice.payments.reduce((sum, p) => sum + p.amount, 0);
          this.form.reset({ amount: Math.max(invoice.amount - alreadyPaid, 0), method: 'Card' });
          this.errorMessage.set(null);
        }
      },
      { allowSignalWrites: true },
    );
  }

  submit(): void {
    const invoice = this.invoice();
    if (this.form.invalid || this.submitting() || !invoice) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.billingService.recordPayment(invoice.id, this.form.getRawValue()).subscribe({
      next: (updated) => {
        this.submitting.set(false);
        this.recorded.emit(updated);
      },
      error: (err: { error?: ProblemDetails }) => {
        this.submitting.set(false);
        this.errorMessage.set(err.error?.detail ?? 'Could not record this payment.');
      },
    });
  }

  close(): void {
    this.closed.emit();
  }
}
