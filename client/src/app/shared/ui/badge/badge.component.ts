import { Component, computed, input } from '@angular/core';

type BadgeVariant = 'neutral' | 'info' | 'success' | 'warning' | 'danger';

/** Every status string used anywhere in TheraFlow's UI, mapped once so a new feature can't
 * introduce an inconsistent color for e.g. "Signed" vs "Paid" (both mean "final, good state"). */
const STATUS_VARIANTS: Record<string, BadgeVariant> = {
  // Appointments (TheraFlow.Scheduling.Domain.AppointmentStatus)
  Scheduled: 'info',
  Completed: 'success',
  Cancelled: 'neutral',
  NoShow: 'warning',
  // Clinical notes (TheraFlow.ClinicalNotes.Domain.ClinicalNoteStatus)
  Draft: 'neutral',
  Signed: 'success',
  // Invoices (TheraFlow.Billing.Domain.InvoiceStatus)
  Submitted: 'info',
  Paid: 'success',
  Overdue: 'danger',
};

@Component({
  selector: 'app-badge',
  standalone: true,
  template: `<span class="badge" [class]="'badge--' + variant()">{{ status() }}</span>`,
  styleUrl: './badge.component.scss',
})
export class BadgeComponent {
  readonly status = input.required<string>();

  protected readonly variant = computed<BadgeVariant>(() => STATUS_VARIANTS[this.status()] ?? 'neutral');
}
