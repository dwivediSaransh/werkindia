import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import {
  AdminPlanAndEntitlementConfigurationComponent,
  CONFIGURE_PLAN_VERSION,
  PlanVersion,
} from './admin-plan-and-entitlement-configuration.component';

declare const vi: any;

describe('AdminPlanAndEntitlementConfigurationComponent', () => {
  let component: AdminPlanAndEntitlementConfigurationComponent;
  let fixture: ComponentFixture<AdminPlanAndEntitlementConfigurationComponent>;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      mutate: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AdminPlanAndEntitlementConfigurationComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminPlanAndEntitlementConfigurationComponent);
    component = fixture.componentInstance;
  });

  it('should initialize and load default plan versions', () => {
    fixture.detectChanges();
    expect(component.vm().loading).toBe(false);
    expect(component.vm().plans.length).toBeGreaterThanOrEqual(3);
    expect(component.vm().selectedPlan).not.toBe(null);
    expect(component.vm().selectedPlan?.planCode).toBe('STARTER');
  });

  it('should select another plan and clone it for safe editing', () => {
    fixture.detectChanges();
    const growthPlan = component.vm().plans.find((p) => p.planCode === 'GROWTH' && p.isSold);
    expect(growthPlan).toBeDefined();

    component.onSelectPlan(growthPlan!);

    expect(component.vm().selectedPlan?.id).toBe(growthPlan!.id);
    expect(component.vm().selectedPlan?.versionNumber).toBe(1);
    expect(component.vm().selectedPlan?.isSold).toBe(true);
  });

  it('should reject modification of sold plan versions with VERSION_IMMUTABLE', async () => {
    fixture.detectChanges();
    const soldPlan = component.vm().plans.find((p) => p.isSold)!;

    await component.onSavePlanVersion(soldPlan);

    expect(component.vm().errorCode).toBe('VERSION_IMMUTABLE');
    expect(component.vm().error).toContain('Sold plan versions are immutable');
    expect(mockApollo.mutate).not.toHaveBeenCalled();
  });

  it('should create a configurable draft for the next version without altering the sold version', () => {
    fixture.detectChanges();
    const growthV1 = component
      .vm()
      .plans.find((p) => p.planCode === 'GROWTH' && p.versionNumber === 1)!;

    component.onDraftNextVersion(growthV1);

    const activeDraft = component.vm().selectedPlan;
    expect(activeDraft?.versionNumber).toBe(2);
    expect(activeDraft?.isSold).toBe(false);
    expect(activeDraft?.id).toContain('draft-growth-v2');
    expect(component.vm().isEditingDraft).toBe(true);
    expect(growthV1.isSold).toBe(true);
    expect(growthV1.versionNumber).toBe(1);
  });

  it('should validate plan name and non-negative pricing/limits before saving', async () => {
    fixture.detectChanges();
    const draftPlan: PlanVersion = {
      id: 'draft-test-v2',
      planCode: 'TEST',
      planName: '',
      versionNumber: 2,
      priceInRupees: -100,
      isSold: false,
      effectiveDate: '2026-11-01T00:00:00Z',
      entitlements: [
        {
          featureKey: 'candidate_unlocks',
          displayName: 'Unlocks',
          limit: -5,
          resetFrequency: 'Monthly',
          enforcementMode: 'HardStop',
        },
      ],
    };

    await component.onSavePlanVersion(draftPlan);
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(mockApollo.mutate).not.toHaveBeenCalled();

    draftPlan.planName = 'Valid Name';
    await component.onSavePlanVersion(draftPlan);
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().error).toContain('price cannot be negative');

    draftPlan.priceInRupees = 1000;
    await component.onSavePlanVersion(draftPlan);
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().error).toContain('cannot be negative');
  });

  it('should successfully save configured draft plan via GraphQL mutation', async () => {
    mockApollo.mutate.mockReturnValue(
      of({
        data: {
          configurePlanVersion: {
            isSuccess: true,
            planId: 'draft-growth-v2',
            versionNumber: 2,
            errorCode: null,
            errorMessage: null,
          },
        },
      }),
    );

    fixture.detectChanges();
    const draftPlan: PlanVersion = {
      id: 'draft-growth-v2',
      planCode: 'GROWTH',
      planName: 'Growth Monthly v2 (Approved)',
      versionNumber: 2,
      priceInRupees: 5999,
      isSold: false,
      effectiveDate: '2026-11-01T00:00:00Z',
      entitlements: [
        {
          featureKey: 'candidate_unlocks',
          displayName: 'Candidate Unlocks',
          limit: 75,
          resetFrequency: 'Monthly',
          enforcementMode: 'HardStop',
        },
      ],
    };

    component.vm.update((s) => ({ ...s, plans: [...s.plans, draftPlan], selectedPlan: draftPlan }));

    await component.onSavePlanVersion(draftPlan);

    expect(mockApollo.mutate).toHaveBeenCalled();
    expect(component.vm().saving).toBe(false);
    expect(component.vm().errorCode).toBe(null);
    expect(component.vm().successMessage).toContain('v2 configuration saved successfully');
  });

  it('should handle GraphQL mutation error with stable code and message', async () => {
    const errorResponse = {
      graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
      message: 'Admin authorization required to modify billing plans.',
    };
    mockApollo.mutate.mockReturnValue(throwError(() => errorResponse));

    fixture.detectChanges();
    const draftPlan: PlanVersion = {
      id: 'draft-test-v1',
      planCode: 'TEST',
      planName: 'Test Draft',
      versionNumber: 1,
      priceInRupees: 100,
      isSold: false,
      effectiveDate: '2026-11-01T00:00:00Z',
      entitlements: [],
    };

    await component.onSavePlanVersion(draftPlan);

    expect(component.vm().saving).toBe(false);
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().error).toContain('Admin authorization required');
  });
});
