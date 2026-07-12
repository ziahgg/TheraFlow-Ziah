import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { Invoice, InvoiceStatus } from '../billing.model';
import { BillingService } from '../billing.service';
import { RecordPaymentDialogComponent } from '../dialogs/record-payment-dialog.component';

type StatusFilter = InvoiceStatus | 'All';

const STATUS_FILTERS: StatusFilter[] = ['All', 'Draft', 'Submitted', 'Paid', 'Overdue'];

@Component({
  selector: 'app-invoice-list',
  standalone: true,
  imports: [CommonModule, BadgeComponent, ButtonComponent, RecordPaymentDialogComponent],
  templateUrl: './invoice-list.component.html',
  styleUrl: './invoice-list.component.scss',
})
export class InvoiceListComponent implements OnInit {
  private readonly billingService = inject(BillingService);

  private readonly invoices = signal<Invoice[]>([]);

  readonly loading = signal(true);
  readonly statusFilters = STATUS_FILTERS;
  readonly activeFilter = signal<StatusFilter>('All');
  readonly paymentDialogOpen = signal(false);
  readonly selectedInvoice = signal<Invoice | null>(null);

  readonly filteredInvoices = computed(() => {
    const filter = this.activeFilter();
    const all = [...this.invoices()].sort((a, b) => b.issuedAtUtc.localeCompare(a.issuedAtUtc));
    return filter === 'All' ? all : all.filter((invoice) => invoice.status === filter);
  });

  ngOnInit(): void {
    this.reload();
  }

  protected setFilter(filter: StatusFilter): void {
    this.activeFilter.set(filter);
  }

  protected submitInvoice(invoice: Invoice): void {
    this.billingService.submit(invoice.id).subscribe(() => this.reload());
  }

  protected markOverdue(invoice: Invoice): void {
    this.billingService.markOverdue(invoice.id).subscribe(() => this.reload());
  }

  protected openPaymentDialog(invoice: Invoice): void {
    this.selectedInvoice.set(invoice);
    this.paymentDialogOpen.set(true);
  }

  protected onPaymentDialogClosed(): void {
    this.paymentDialogOpen.set(false);
    this.selectedInvoice.set(null);
  }

  protected onPaymentRecorded(): void {
    this.paymentDialogOpen.set(false);
    this.selectedInvoice.set(null);
    this.reload();
  }

  private reload(): void {
    this.loading.set(true);
    this.billingService.listInvoices().subscribe((invoices) => {
      this.invoices.set(invoices);
      this.loading.set(false);
    });
  }
}
