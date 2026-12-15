import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildInvoiceHistorySectionOnEmployerBillingPageComponent } from './build-invoice-history-section-on-employer-billing-page.component';
import { Apollo } from 'apollo-angular';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { GET_INVOICES_QUERY } from './build-invoice-history-section-on-employer-billing-page.operations';
import { vi } from 'vitest';

describe('BuildInvoiceHistorySectionOnEmployerBillingPageComponent', () => {
  let component: BuildInvoiceHistorySectionOnEmployerBillingPageComponent;
  let fixture: ComponentFixture<BuildInvoiceHistorySectionOnEmployerBillingPageComponent>;
  let apolloSpy: any;
  let activatedRouteSpy: any;

  const mockInvoices = [
    {
      id: 1,
      totalAmount: 100.5,
      currency: 'USD',
      status: 'paid',
      transactionCount: 2,
      startDate: '2026-01-01',
      endDate: '2026-01-31',
    },
    {
      id: 2,
      totalAmount: 200.75,
      currency: 'USD',
      status: 'pending',
      transactionCount: 1,
      startDate: '2026-02-01',
      endDate: '2026-02-28',
    },
  ];

  beforeEach(async () => {
    apolloSpy = {
      watchQuery: vi.fn(),
    };
    activatedRouteSpy = {
      snapshot: {
        parent: {
          params: {
            organisationId: 'org1',
          },
        },
      },
    };

    await TestBed.configureTestingModule({
      imports: [BuildInvoiceHistorySectionOnEmployerBillingPageComponent],
      providers: [
        { provide: Apollo, useValue: apolloSpy },
        { provide: ActivatedRoute, useValue: activatedRouteSpy },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildInvoiceHistorySectionOnEmployerBillingPageComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display loading state when query is loading', () => {
    // Setup
    apolloSpy.watchQuery.mockReturnValueOnce({
      valueChanges: of({
        loading: true,
        error: null,
        data: { getInvoices: [] },
      }),
    });

    // Trigger ngOnInit
    fixture.detectChanges();

    // Assert
    const loadingElement = fixture.nativeElement.querySelector('.loading-message');
    expect(loadingElement).toBeTruthy();
  });

  it('should display error message when query fails', () => {
    // Setup
    const error = new Error('Failed to fetch');
    apolloSpy.watchQuery.mockReturnValueOnce({
      valueChanges: of({
        loading: false,
        error,
        data: { getInvoices: [] },
      }),
    });

    // Trigger ngOnInit
    fixture.detectChanges();

    // Assert
    const errorElement = fixture.nativeElement.querySelector('.error-message');
    expect(errorElement).toBeTruthy();
    expect(errorElement.textContent).toContain('Failed to fetch');
  });

  it('should display empty state when no invoices', () => {
    // Setup
    apolloSpy.watchQuery.mockReturnValueOnce({
      valueChanges: of({
        loading: false,
        error: null,
        data: { getInvoices: [] },
      }),
    });

    // Trigger ngOnInit
    fixture.detectChanges();

    // Assert
    const emptyElement = fixture.nativeElement.querySelector('.empty-state');
    expect(emptyElement).toBeTruthy();
    expect(emptyElement.textContent).toContain('No invoices found.');
  });

  it('should display invoices with correct data', () => {
    // Setup
    apolloSpy.watchQuery.mockReturnValueOnce({
      valueChanges: of({
        loading: false,
        error: null,
        data: { getInvoices: mockInvoices },
      }),
    });

    // Trigger ngOnInit
    fixture.detectChanges();

    // Assert
    const rows = fixture.nativeElement.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);

    // First row (paid invoice)
    const firstRowCells = rows[0].querySelectorAll('td');
    expect(firstRowCells[0].textContent).toBe('1'); // ID
    expect(firstRowCells[1].textContent).toContain('Jan 1, 2026'); // startDate
    expect(firstRowCells[1].textContent).toContain('Jan 31, 2026'); // endDate
    expect(firstRowCells[2].textContent).toBe('100.5 USD');
    expect(firstRowCells[3].querySelector('.status-paid')).toBeTruthy();
    expect(firstRowCells[4].querySelector('.receipt-link')).toBeTruthy();

    // Second row (pending invoice)
    const secondRowCells = rows[1].querySelectorAll('td');
    expect(secondRowCells[0].textContent).toBe('2'); // ID
    expect(secondRowCells[1].textContent).toContain('Feb 1, 2026'); // startDate
    expect(secondRowCells[1].textContent).toContain('Feb 28, 2026'); // endDate
    expect(secondRowCells[2].textContent).toBe('200.75 USD');
    expect(secondRowCells[3].querySelector('.status-pending')).toBeTruthy();
    expect(secondRowCells[4].querySelector('span')).toBeTruthy(); // N/A span
    expect(secondRowCells[4].querySelector('.receipt-link')).toBeNull(); // No link for pending
  });
});
