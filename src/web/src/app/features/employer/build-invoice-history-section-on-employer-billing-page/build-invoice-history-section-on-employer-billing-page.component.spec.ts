import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BuildInvoiceHistorySectionOnEmployerBillingPageComponent } from './build-invoice-history-section-on-employer-billing-page.component';
import { GET_BILLING_HISTORY_QUERY } from './build-invoice-history-section-on-employer-billing-page.operations';

describe('BuildInvoiceHistorySectionOnEmployerBillingPageComponent', () => {
  let fixture: ComponentFixture<BuildInvoiceHistorySectionOnEmployerBillingPageComponent>;
  const organisationId = '44444444-4444-4444-4444-444444444444';
  const watchQuery = vi.fn();

  beforeEach(async () => {
    watchQuery.mockReset();
    await TestBed.configureTestingModule({
      imports: [BuildInvoiceHistorySectionOnEmployerBillingPageComponent],
      providers: [{ provide: Apollo, useValue: { watchQuery } }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildInvoiceHistorySectionOnEmployerBillingPageComponent);
    fixture.componentRef.setInput('organisationId', organisationId);
  });

  it('loads both views with the selected billing organisation', () => {
    watchQuery.mockReturnValue({ valueChanges: of({ loading: true }) });
    fixture.detectChanges();

    expect(watchQuery).toHaveBeenCalledWith({
      query: GET_BILLING_HISTORY_QUERY,
      variables: { organisationId },
      fetchPolicy: 'network-only',
    });
    expect(fixture.nativeElement.textContent).toContain('Loading payments and invoices');
  });

  it('explains a failed history request without leaking raw errors', () => {
    watchQuery.mockReturnValue({ valueChanges: throwError(() => new Error('internal details')) });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Couldn’t load billing history');
    expect(fixture.nativeElement.textContent).not.toContain('internal details');
  });

  it('renders a successful unlinked payment without calling it an invoice', () => {
    watchQuery.mockReturnValue({
      valueChanges: of({
        loading: false,
        dataState: 'complete',
        data: {
          getInvoices: [],
          getPaymentTransactions: [
            {
              id: 42,
              billingInvoiceId: null,
              amount: 99,
              currency: 'INR',
              status: 'Succeeded',
              transactionType: 'Charge',
              occurredAt: '2026-12-30T06:27:07Z',
            },
          ],
        },
      }),
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('₹99.00');
    expect(fixture.nativeElement.textContent).toContain('No invoice linked');
    expect(fixture.nativeElement.textContent).toContain('No invoices in Jobleu yet.');
    expect(fixture.nativeElement.querySelector('a')).toBeNull();
  });

  it('shows actual invoice rows when the server returns them', () => {
    watchQuery.mockReturnValue({
      valueChanges: of({
        loading: false,
        dataState: 'complete',
        data: {
          getInvoices: [
            {
              id: 14,
              totalAmount: 100.5,
              currency: 'USD',
              status: 'Paid',
              endDate: '2026-01-31T12:00:00Z',
            },
          ],
          getPaymentTransactions: [],
        },
      }),
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Invoice #14');
    expect(fixture.nativeElement.textContent).toContain('$100.50');
    expect(fixture.nativeElement.textContent).not.toContain('No invoices in Jobleu yet.');
  });
});
