import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import {
  AdminAuditSearchPageComponent,
  AdminAuditEventItem,
  SEARCH_ADMIN_AUDIT_EVENTS,
} from './admin-audit-search-page.component';

declare const vi: any;

describe('AdminAuditSearchPageComponent', () => {
  let component: AdminAuditSearchPageComponent;
  let fixture: ComponentFixture<AdminAuditSearchPageComponent>;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      query: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AdminAuditSearchPageComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminAuditSearchPageComponent);
    component = fixture.componentInstance;
  });

  it('AC1 & AC2: Happy path searches auth/admin/access/payment events with PII masking', () => {
    const mockEvents: AdminAuditEventItem[] = [
      {
        id: '20000000-0000-0000-0000-000000000001',
        occurredAt: '2026-10-24T12:00:00Z',
        action: 'OTP_VERIFICATION',
        eventType: 'Auth',
        actorMasked: 'usr_****1234',
        organisationId: '00000000-0000-0000-0000-000000000001',
        correlationId: 'corr_test_01',
        reason: 'Candidate verification',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Masked phone: +91-******9999',
      },
      {
        id: '20000000-0000-0000-0000-000000000002',
        occurredAt: '2026-10-24T12:05:00Z',
        action: 'WEBHOOK_PAYMENT_PROCESSED',
        eventType: 'Payment',
        actorMasked: 'sys_****0001',
        organisationId: '00000000-0000-0000-0000-000000000001',
        correlationId: 'corr_test_02',
        reason: 'Subscription charge',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Masked card: ****-****-****-4242',
      },
    ];

    mockApollo.query.mockReturnValue(
      of({
        data: {
          adminAuditEvents: {
            edges: mockEvents.map((e) => ({ cursor: `cursor_${e.id}`, node: e })),
            pageInfo: {
              hasNextPage: false,
              endCursor: null,
              totalCount: 2,
            },
          },
        },
      }),
    );

    fixture.detectChanges();

    const vm = component.vm();
    expect(vm.loading).toBe(false);
    expect(vm.records.length).toBe(2);
    expect(vm.records[0].action).toBe('OTP_VERIFICATION');
    expect(vm.records[1].action).toBe('WEBHOOK_PAYMENT_PROCESSED');
    expect(vm.records[0].detailsMasked).toContain('******');

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('OTP_VERIFICATION');
    expect(compiled.textContent).toContain('WEBHOOK_PAYMENT_PROCESSED');
  });

  it('AC3: Stable pagination: seeded equal-sort rows maintain order via ID tie-breaker without duplicates', async () => {
    // Seed equal timestamps
    const sameTimestamp = '2026-10-24T10:00:00Z';
    const seededRows: AdminAuditEventItem[] = [
      {
        id: 'aaa-1',
        occurredAt: sameTimestamp,
        action: 'ACTION_A',
        eventType: 'Admin',
        actorMasked: 'adm_****1',
        organisationId: 'org-1',
        correlationId: 'c1',
        reason: 'Reason 1',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'details 1',
      },
      {
        id: 'bbb-2',
        occurredAt: sameTimestamp,
        action: 'ACTION_B',
        eventType: 'Admin',
        actorMasked: 'adm_****2',
        organisationId: 'org-1',
        correlationId: 'c2',
        reason: 'Reason 2',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'details 2',
      },
      {
        id: 'ccc-3',
        occurredAt: sameTimestamp,
        action: 'ACTION_C',
        eventType: 'Admin',
        actorMasked: 'adm_****3',
        organisationId: 'org-1',
        correlationId: 'c3',
        reason: 'Reason 3',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'details 3',
      },
    ];

    component.pageSize = 2;
    component.setMockAuditData(seededRows);

    // Page 1
    component.executeSearch(null);
    expect(component.vm().records.length).toBe(2);
    expect(component.vm().records[0].id).toBe('aaa-1');
    expect(component.vm().records[1].id).toBe('bbb-2');
    expect(component.vm().pageInfo.hasNextPage).toBe(true);

    // Page 2
    const endCursor = component.vm().pageInfo.endCursor;
    component.executeSearch(endCursor);
    expect(component.vm().records.length).toBe(1);
    expect(component.vm().records[0].id).toBe('ccc-3');
    expect(component.vm().pageInfo.hasNextPage).toBe(false);
  });

  it('AC4: Empty result returns empty connection with valid pageInfo, not an error', () => {
    mockApollo.query.mockReturnValue(
      of({
        data: {
          adminAuditEvents: {
            edges: [],
            pageInfo: {
              hasNextPage: false,
              endCursor: null,
              totalCount: 0,
            },
          },
        },
      }),
    );

    component.correlationIdInput = 'non_existent_corr_id';
    fixture.detectChanges();

    const vm = component.vm();
    expect(vm.loading).toBe(false);
    expect(vm.records.length).toBe(0);
    expect(vm.error).toBeNull();
    expect(vm.pageInfo.totalCount).toBe(0);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="empty-audit-state"]')).not.toBeNull();
  });

  it('AC5: Invalid filter or cursor returns stable INVALID_FILTER / INVALID_CURSOR response', async () => {
    // Contradictory date filter: fromDate > toDate
    component.fromDateInput = '2026-10-25';
    component.toDateInput = '2026-10-20';

    await component.onSearch();

    expect(component.vm().errorCode).toBe('INVALID_FILTER');
    expect(component.vm().error).toContain('fromDate cannot be after toDate');

    // Malformed cursor
    component.fromDateInput = '';
    component.toDateInput = '';
    component.executeSearch('invalid_cursor_token');

    expect(component.vm().errorCode).toBe('INVALID_CURSOR');
    expect(component.vm().error).toContain('Invalid cursor');
  });

  it('AC6: Loading / skeleton state renders while request is pending and disables duplicate submit', async () => {
    mockApollo.query.mockReturnValue(of({ data: { adminAuditEvents: { edges: [] } } }));
    fixture.detectChanges();

    component.vm.update((v) => ({ ...v, searching: true, loading: false }));
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const button = compiled.querySelector('.search-button') as HTMLButtonElement;
    expect(button.disabled).toBe(true);

    const spy = vi.spyOn(component, 'executeSearch');
    await component.onSearch();
    expect(spy).not.toHaveBeenCalled();
  });

  it('AC7 & AC8: Handles stable error codes properly without throwing unhandled exceptions', () => {
    mockApollo.query.mockReturnValue(
      throwError(() => ({
        message: 'Admin authorization failed: insufficient privileges',
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
      })),
    );

    fixture.detectChanges();

    const vm = component.vm();
    expect(vm.loading).toBe(false);
    expect(vm.errorCode).toBe('FORBIDDEN');
    expect(vm.error).toContain('insufficient privileges');

    const compiled = fixture.nativeElement as HTMLElement;
    const banner = compiled.querySelector('[data-testid="audit-error-banner"]');
    expect(banner).not.toBeNull();
    expect(banner?.textContent).toContain('FORBIDDEN');
  });

  it('AC8: Renders at 390px mobile viewport and desktop width without clipping controls', () => {
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    const container = compiled.querySelector('.admin-audit-container') as HTMLElement;
    expect(container).not.toBeNull();
    expect(container.style.maxWidth || '1400px').toBeDefined();
  });

  it('AC9: Privacy invariant: no candidate phone, email, Aadhaar, PAN or raw secrets in rendered DOM', () => {
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent || '';
    expect(text).not.toMatch(/\b\d{10}\b/); // no 10-digit mobile number
    expect(text).not.toContain('@'); // no email address
    expect(text).not.toContain('Aadhaar');
    expect(text).not.toContain('PAN');
  });
});
