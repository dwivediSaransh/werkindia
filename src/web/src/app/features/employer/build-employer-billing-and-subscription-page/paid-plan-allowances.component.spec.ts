import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingController, ApolloTestingModule } from 'apollo-angular/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { PaidPlanAllowancesComponent } from './paid-plan-allowances.component';

describe('PaidPlanAllowancesComponent', () => {
  const organisationId = '44444444-4444-4444-4444-444444444444';
  const otherOrganisationId = '55555555-5555-5555-5555-555555555555';
  let fixture: ComponentFixture<PaidPlanAllowancesComponent>;
  let apolloTesting: ApolloTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApolloTestingModule, PaidPlanAllowancesComponent],
    }).compileComponents();
    fixture = TestBed.createComponent(PaidPlanAllowancesComponent);
    apolloTesting = TestBed.inject(ApolloTestingController);
    fixture.componentRef.setInput('organisationId', organisationId);
    fixture.detectChanges();
  });

  afterEach(() => apolloTesting.verify());

  function host(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  it('renders a numerical allowance, zero remaining and an unspecified limit from the scoped read', async () => {
    const request = apolloTesting.expectOne('GetEntitlementBalances');
    expect(request.operation.variables).toEqual({ organisationId });
    expect(host().querySelector('[role="status"]')?.textContent).toContain(
      'Loading paid plan allowances',
    );

    request.flush({
      data: {
        getEntitlementBalances: [
          {
            entitlementDefinitionCode: 'JOB_SLOTS',
            unit: 'COUNT',
            cadence: 'BILLING_PERIOD',
            allowance: 10,
            consumption: 10,
            available: 0,
          },
          {
            entitlementDefinitionCode: 'CONTACT_REVEALS',
            unit: 'CREDIT',
            cadence: 'MONTHLY',
            allowance: null,
            consumption: 1.25,
            available: null,
          },
        ],
      },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().textContent).toContain('Currently published');
    });
    const [slots, reveals] = Array.from(host().querySelectorAll('li'));
    expect(slots?.textContent).toContain('Job Slots');
    expect(slots?.textContent).toContain('Available');
    expect(
      Array.from(slots?.querySelectorAll('dd') ?? []).map((item) => item.textContent?.trim()),
    ).toEqual(['10', '10', '0']);
    expect(reveals?.textContent).toContain('Allowance not specified.');
    expect(reveals?.textContent).toContain('1.25 credits');
    expect(reveals?.textContent).not.toContain('Available');
  });

  it('offers a retry after a query failure and distinguishes an empty result', async () => {
    apolloTesting
      .expectOne('GetEntitlementBalances')
      .networkError(new Error('Fixture unavailable'));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().querySelector('[role="alert"]')?.textContent).toContain(
        'Paid plan allowances are unavailable',
      );
    });

    host().querySelector('button')?.click();
    fixture.detectChanges();
    const retry = apolloTesting.expectOne('GetEntitlementBalances');
    expect(retry.operation.variables).toEqual({ organisationId });
    retry.flush({ data: { getEntitlementBalances: [] } });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().textContent).toContain('No paid plan allowances available.');
    });
    expect(host().querySelector('[role="alert"]')).toBeNull();
  });

  it('discards the prior request when the organisation changes', async () => {
    const old = apolloTesting.expectOne('GetEntitlementBalances');
    fixture.componentRef.setInput('organisationId', otherOrganisationId);
    fixture.detectChanges();
    const current = apolloTesting.expectOne('GetEntitlementBalances');
    expect(current.operation.variables).toEqual({ organisationId: otherOrganisationId });
    current.flush({ data: { getEntitlementBalances: [] } });

    old.flush({
      data: {
        getEntitlementBalances: [
          {
            entitlementDefinitionCode: 'JOB_SLOTS',
            unit: 'COUNT',
            cadence: 'BILLING_PERIOD',
            allowance: 10,
            consumption: 3,
            available: 7,
          },
        ],
      },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().textContent).toContain('No paid plan allowances available.');
      expect(host().textContent).not.toContain('Job Slots');
    });
  });
});
