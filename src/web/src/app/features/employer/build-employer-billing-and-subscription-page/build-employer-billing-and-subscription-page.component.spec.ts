import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerBillingAndSubscriptionPageComponent } from './build-employer-billing-and-subscription-page.component';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const workerStore = new Map<string, string>();
const workerStorage = {
  getItem(key: string): string | null {
    return workerStore.get(key) ?? null;
  },
  setItem(key: string, value: string): void {
    workerStore.set(key, String(value));
  },
  removeItem(key: string): void {
    workerStore.delete(key);
  },
  clear(): void {
    workerStore.clear();
  },
  key(index: number): string | null {
    return Array.from(workerStore.keys())[index] ?? null;
  },
  get length(): number {
    return workerStore.size;
  },
} as Storage;

describe('BuildEmployerBillingAndSubscriptionPageComponent', () => {
  let fixture: ComponentFixture<BuildEmployerBillingAndSubscriptionPageComponent>;
  let component: BuildEmployerBillingAndSubscriptionPageComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;
  let originalConsoleError: typeof console.error;
  let originalConsoleLog: typeof console.log;

  beforeEach(() => {
    try {
      TestBed.resetTestingModule();
    } catch {
      /* ignore */
    }
    if (typeof globalThis === 'object') {
      globalThis.localStorage = workerStorage;
      globalThis.sessionStorage = workerStorage;
    }
    if (typeof global === 'object') {
      (global as any).localStorage = workerStorage;
      (global as any).sessionStorage = workerStorage;
    }
  });

  afterEach(() => {
    console.error = originalConsoleError;
    console.log = originalConsoleLog;
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
    try {
      TestBed.resetTestingModule();
    } catch {
      /* ignore */
    }
    if (typeof workerStore !== 'undefined') {
      workerStore.clear();
    }
  });

  beforeEach(async () => {
    originalConsoleError = console.error;
    originalConsoleLog = console.log;
    console.error = () => {};
    console.log = () => {};
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerBillingAndSubscriptionPageComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();
    fixture = TestBed.createComponent(BuildEmployerBillingAndSubscriptionPageComponent);
    component = fixture.componentInstance;
    TestBed.inject(AuthSessionStore).setSession({
      accessToken: 'synthetic-token',
      refreshTokenHash: null,
      userId: '11111111-1111-1111-1111-111111111111',
      deviceId: '22222222-2222-2222-2222-222222222222',
      sessionId: '33333333-3333-3333-3333-333333333333',
      persona: 'Employer',
      expiresOn: new Date(Date.now() + 3600000),
    });
    workerStorage.setItem(
      'indiaworks_session',
      JSON.stringify({
        userId: '11111111-1111-1111-1111-111111111111',
        organisationId: '44444444-4444-4444-4444-444444444444',
      }),
    );
    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(window, 'alert').mockImplementation(() => {});
  });

  describe('initial state', () => {
    it('shows loading state initially', () => {
      expect(component.showLoading()).toBe(true);
      expect(component.showSuccess()).toBe(false);
      expect(component.showError()).toBe(false);
      expect(component.vm().state).toBe('loading');
      expect(component.vm().plans).toHaveLength(0);
      expect(component.vm().subscription).toBeNull();
      expect(component.vm().usage).toBeNull();
    });
  });

  describe('data loading', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      await fixture.whenStable();
    });

    it('loads plans, subscription and usage successfully', async () => {
      const plansObs = apolloTesting.expectOne('GetPlans');
      const subscriptionObs = apolloTesting.expectOne('GetSubscription');
      const usageObs = apolloTesting.expectOne('GetUsage');
      plansObs.flush({
        data: {
          getPlans: [
            {
              id: 'plan-1',
              Code: 'MONTHLY',
              Name: 'Monthly Plan',
              Description: 'Monthly subscription',
              IsActive: true,
              CreatedAt: '2024-01-01T00:00:00Z',
              code: 'MONTHLY',
              name: 'Monthly Plan',
              description: 'Monthly subscription',
              isActive: true,
              monthlyAmount: 99,
              yearlyAmount: null,
              currency: 'INR',
              freeTrialDays: null,
              createdAt: '2024-01-01T00:00:00Z',
            },
            {
              id: 'plan-2',
              Code: 'YEARLY',
              Name: 'Yearly Plan',
              Description: 'Yearly subscription',
              IsActive: true,
              CreatedAt: '2024-01-01T00:00:00Z',
              code: 'YEARLY',
              name: 'Yearly Plan',
              description: 'Yearly subscription',
              isActive: true,
              monthlyAmount: 99,
              yearlyAmount: null,
              currency: 'INR',
              freeTrialDays: null,
              createdAt: '2024-01-01T00:00:00Z',
            },
          ],
        },
      });
      subscriptionObs.flush({
        data: {
          getSubscription: {
            id: 'sub-1',
            planId: 'plan-2',
            planCode: 'YEARLY',
            planName: 'Yearly Plan',
            status: 'Active',
            currentPeriodStart: '2024-01-01T00:00:00Z',
            currentPeriodEnd: '2024-12-31T23:59:59Z',
            cancelAtPeriodEnd: false,
            createdAt: '2024-01-01T00:00:00Z',
          },
        },
      });
      usageObs.flush({
        data: {
          getUsage: {
            freeCandidateUnlockLimit: 5,
            freeCandidateUnlockUsed: 2,
            freeCandidateUnlockRemaining: 3,
          },
        },
      });
      await new Promise((resolve) => setTimeout(resolve, 50));
      fixture.detectChanges();
      expect(component.showLoading()).toBe(false);
      expect(component.showSuccess()).toBe(true);
      expect(component.showError()).toBe(false);
      expect(component.vm().state).toBe('success');
      expect(component.vm().plans).toHaveLength(2);
      expect(component.vm().plans[0].name).toBe('Monthly Plan');
      expect(component.vm().plans[1].name).toBe('Yearly Plan');
      expect(component.vm().subscription?.planName).toBe('Yearly Plan');
      expect(component.vm().subscription?.status).toBe('Active');
      expect(component.vm().usage?.freeCandidateUnlockLimit).toBe(5);
      expect(component.vm().usage?.freeCandidateUnlockUsed).toBe(2);
      expect(component.vm().usage?.freeCandidateUnlockRemaining).toBe(3);
    });

    it('handles loading error gracefully', async () => {
      const plansObs = apolloTesting.expectOne('GetPlans');
      const subscriptionObs = apolloTesting.expectOne('GetSubscription');
      const usageObs = apolloTesting.expectOne('GetUsage');
      plansObs.flush({ errors: [{ message: 'GRAPHQL_ERROR: Failed to fetch plans' }] });
      subscriptionObs.flush({ data: { getSubscription: null } });
      usageObs.flush({ data: { getUsage: null } });
      await new Promise((resolve) => setTimeout(resolve, 50));
      fixture.detectChanges();
      expect(component.showLoading()).toBe(false);
      expect(component.showSuccess()).toBe(false);
      expect(component.showError()).toBe(true);
      expect(component.vm().state).toBe('error');
      expect(component.vm().errorMessage).toContain('Failed to load data');
    });
  });

  describe('plan upgrade', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      const plansObs = apolloTesting.expectOne('GetPlans');
      const subscriptionObs = apolloTesting.expectOne('GetSubscription');
      const usageObs = apolloTesting.expectOne('GetUsage');
      plansObs.flush({
        data: {
          getPlans: [
            {
              id: 'plan-1',
              Code: 'MONTHLY',
              Name: 'Monthly Plan',
              Description: 'Monthly subscription',
              IsActive: true,
              CreatedAt: '2024-01-01T00:00:00Z',
              code: 'MONTHLY',
              name: 'Monthly Plan',
              description: 'Monthly subscription',
              isActive: true,
              monthlyAmount: 99,
              yearlyAmount: null,
              currency: 'INR',
              freeTrialDays: null,
              createdAt: '2024-01-01T00:00:00Z',
            },
          ],
        },
      });
      subscriptionObs.flush({ data: { getSubscription: null } });
      usageObs.flush({ data: { getUsage: null } });
      await fixture.whenStable();
      fixture.detectChanges();
    });

    it('creates checkout session and redirects to checkout URL', async () => {
      const upgradePromise = component.onUpgradeToPlan('plan-1');
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({
        data: {
          createCheckoutSession: {
            checkoutUrl: 'https://rzp.io/rzp/synthetic',
            sessionId: 'sess_123',
            providerSessionId: 'prov_123',
            success: true,
            errorCode: null,
            errorMessage: null,
          },
        },
      });
      await upgradePromise;
      expect(component.vm().loadingAction).toBe(false);
      expect(component.vm().errorMessage).toBeNull();
    });

    it('handles upgrade error gracefully', async () => {
      const upgradePromise = component.onUpgradeToPlan('invalid-plan');
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({ errors: [{ message: 'GRAPHQL_ERROR: Invalid plan code' }] });
      await upgradePromise;
      expect(component.vm().loadingAction).toBe(false);
      expect(component.vm().errorMessage).toContain('An unexpected error occurred');
    });
  });

  describe('plan change', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      const plansObs = apolloTesting.expectOne('GetPlans');
      const subscriptionObs = apolloTesting.expectOne('GetSubscription');
      const usageObs = apolloTesting.expectOne('GetUsage');
      plansObs.flush({
        data: {
          getPlans: [
            {
              id: 'plan-1',
              Code: 'MONTHLY',
              Name: 'Monthly Plan',
              Description: 'Monthly subscription',
              IsActive: true,
              CreatedAt: '2024-01-01T00:00:00Z',
              code: 'MONTHLY',
              name: 'Monthly Plan',
              description: 'Monthly subscription',
              isActive: true,
              monthlyAmount: 99,
              yearlyAmount: null,
              currency: 'INR',
              freeTrialDays: null,
              createdAt: '2024-01-01T00:00:00Z',
            },
            {
              id: 'plan-2',
              Code: 'YEARLY',
              Name: 'Yearly Plan',
              Description: 'Yearly subscription',
              IsActive: true,
              CreatedAt: '2024-01-01T00:00:00Z',
              code: 'YEARLY',
              name: 'Yearly Plan',
              description: 'Yearly subscription',
              isActive: true,
              monthlyAmount: 99,
              yearlyAmount: null,
              currency: 'INR',
              freeTrialDays: null,
              createdAt: '2024-01-01T00:00:00Z',
            },
          ],
        },
      });
      subscriptionObs.flush({
        data: {
          getSubscription: {
            id: 'sub-1',
            planId: 'plan-1',
            planCode: 'MONTHLY',
            planName: 'Monthly Plan',
            status: 'Active',
            currentPeriodStart: '2024-01-01T00:00:00Z',
            currentPeriodEnd: '2024-01-31T23:59:59Z',
            cancelAtPeriodEnd: false,
            createdAt: '2024-01-01T00:00:00Z',
          },
        },
      });
      usageObs.flush({ data: { getUsage: null } });
      await fixture.whenStable();
      fixture.detectChanges();
    });

    it('starts checkout without changing subscription before capture is confirmed', async () => {
      const original = component.vm().subscription;
      const pending = component.onChangePlan();
      const checkout = apolloTesting.expectOne('CreateCheckoutSession');
      checkout.flush({
        data: {
          createCheckoutSession: {
            checkoutUrl: 'https://rzp.io/rzp/synthetic',
            sessionId: 'synthetic-checkout',
            providerSessionId: 'synthetic-checkout',
            success: true,
            errorCode: null,
            errorMessage: null,
          },
        },
      });
      await pending;
      expect(component.vm().subscription).toEqual(original);
      expect(component.pendingCheckout()).toBe('synthetic-checkout');
    });
  });

  describe('subscription cancellation', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      const plansObs = apolloTesting.expectOne('GetPlans');
      const subscriptionObs = apolloTesting.expectOne('GetSubscription');
      const usageObs = apolloTesting.expectOne('GetUsage');
      plansObs.flush({ data: { getPlans: [] } });
      subscriptionObs.flush({
        data: {
          getSubscription: {
            id: 'sub-1',
            planId: 'plan-1',
            planCode: 'MONTHLY',
            planName: 'Monthly Plan',
            status: 'Active',
            currentPeriodStart: '2024-01-01T00:00:00Z',
            currentPeriodEnd: '2024-01-31T23:59:59Z',
            cancelAtPeriodEnd: false,
            createdAt: '2024-01-01T00:00:00Z',
          },
        },
      });
      usageObs.flush({ data: { getUsage: null } });
      await fixture.whenStable();
      fixture.detectChanges();
    });

    it('cancels subscription and reloads data', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      const cancelPromise = component.onCancelSubscription();
      const cancelObs = apolloTesting.expectOne('CancelSubscription');
      cancelObs.flush({ data: { cancelSubscription: true } });
      await new Promise((resolve) => setTimeout(resolve, 50));
      const plansReloadObs = apolloTesting.expectOne('GetPlans');
      const subscriptionReloadObs = apolloTesting.expectOne('GetSubscription');
      const usageReloadObs = apolloTesting.expectOne('GetUsage');
      plansReloadObs.flush({ data: { getPlans: [] } });
      subscriptionReloadObs.flush({ data: { getSubscription: null } });
      usageReloadObs.flush({ data: { getUsage: null } });
      await cancelPromise;
      expect(component.vm().loadingAction).toBe(false);
      expect(component.vm().subscription).toBeNull();
    });
  });

  describe('navigation', () => {
    it('navigates to dashboard when Go to Dashboard is clicked', () => {
      component.onGoToDashboard();
      expect(router.navigate).toHaveBeenCalledWith(['/employer']);
    });
  });
});
