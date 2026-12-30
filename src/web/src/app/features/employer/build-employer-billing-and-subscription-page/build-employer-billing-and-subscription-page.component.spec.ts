import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { Location } from '@angular/common';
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

  describe('Razorpay return', () => {
    const checkoutId = '55555555-5555-5555-5555-555555555555';

    function startReturn() {
      const reference = checkoutId.replaceAll('-', '');
      const query = {
        razorpay_payment_link_reference_id: reference,
        razorpay_payment_link_status: 'paid',
        razorpay_signature: 'test-only',
      };
      vi.spyOn(TestBed.inject(ActivatedRoute).snapshot, 'queryParamMap', 'get').mockReturnValue(
        convertToParamMap(query),
      );
      const previousUrl = window.location.href;
      window.history.replaceState(
        {},
        '',
        '/employer/billing?view=history&' + new URLSearchParams(query),
      );
      const replaceState = vi
        .spyOn(TestBed.inject(Location), 'replaceState')
        .mockImplementation(() => {});
      try {
        fixture.detectChanges();
      } finally {
        window.history.replaceState({}, '', previousUrl);
      }
      expect(replaceState.mock.calls[0]?.slice(0, 2)).toEqual([
        '/employer/billing?view=history',
        '',
      ]);
      return apolloTesting.expectOne('ConfirmCheckout');
    }

    it('normalizes the callback reference and confirms with the owning organisation before showing success', async () => {
      const reload = vi.spyOn(component, 'loadData').mockResolvedValue();
      const request = startReturn();
      expect(request.operation.variables).toEqual({
        checkoutId,
        organisationId: '44444444-4444-4444-4444-444444444444',
      });
      expect(component.checkoutState()).toBe('checking');
      request.flush({ data: { confirmCheckout: { success: true } } });
      await vi.waitFor(() => expect(component.checkoutState()).toBe('confirmed'));
      expect(component.pendingCheckout()).toBeNull();
      expect(reload).toHaveBeenCalledTimes(1);
    });

    it('does not treat the gateway paid flag as confirmation when the server still awaits capture', async () => {
      vi.spyOn(component, 'loadData').mockResolvedValue();
      const request = startReturn();
      request.flush({
        data: { confirmCheckout: { success: false, errorCode: 'PAYMENT_NOT_CAPTURED' } },
      });
      await vi.waitFor(() => expect(component.checkoutState()).toBe('pending'));
      expect(component.pendingCheckout()).toBe(checkoutId);
    });
  });

  describe('pending checkout cancellation', () => {
    const organisationId = '44444444-4444-4444-4444-444444444444';
    const checkoutId = '55555555-5555-5555-5555-555555555555';
    const checkoutKey = 'indiaworks_pending_checkout:' + organisationId;
    const otherOrganisationKey = 'indiaworks_pending_checkout:66666666-6666-6666-6666-666666666666';

    function cancelButton(): HTMLButtonElement {
      const root = fixture.nativeElement as HTMLElement;
      const button = Array.from(
        root.querySelectorAll<HTMLButtonElement>('.checkout-status button'),
      ).find((option) => option.textContent?.trim() === 'Cancel checkout');
      expect(button).toBeDefined();
      return button!;
    }

    beforeEach(async () => {
      workerStorage.setItem(checkoutKey, checkoutId);
      workerStorage.setItem(otherOrganisationKey, '77777777-7777-7777-7777-777777777777');
      fixture.detectChanges();
      apolloTesting.expectOne('GetPlans').flush({ data: { getPlans: [] } });
      apolloTesting.expectOne('GetSubscription').flush({
        data: {
          getSubscription: {
            id: 'sub-1',
            planId: 'plan-1',
            planCode: 'STARTER',
            planName: 'Starter',
            status: 'ACTIVE',
            currentPeriodStart: '2026-12-01T00:00:00Z',
            currentPeriodEnd: '2027-01-01T00:00:00Z',
            cancelAtPeriodEnd: false,
            createdAt: '2026-12-01T00:00:00Z',
          },
        },
      });
      apolloTesting.expectOne('GetUsage').flush({ data: { getUsage: null } });
      await fixture.whenStable();
      fixture.detectChanges();
    });

    it('cancels only the current checkout and disables repeat clicks while waiting', async () => {
      const subscription = component.subscription();
      expect(subscription?.planCode).toBe('STARTER');
      const button = cancelButton();
      button.click();
      const request = apolloTesting.expectOne('CancelCheckout');
      expect(request.operation.variables).toEqual({ organisationId, checkoutId });
      fixture.detectChanges();
      expect(button.disabled).toBe(true);
      button.click();
      apolloTesting.expectNone('CancelCheckout');

      request.flush({ data: { cancelCheckout: { success: true } } });
      await vi.waitFor(() => expect(component.checkoutState()).toBe('cancelled'));
      fixture.detectChanges();
      expect(component.pendingCheckout()).toBeNull();
      expect(workerStorage.getItem(checkoutKey)).toBeNull();
      expect(workerStorage.getItem(otherOrganisationKey)).toBe(
        '77777777-7777-7777-7777-777777777777',
      );
      expect(component.subscription()).toEqual(subscription);
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('Checkout cancelled');
    });

    it('keeps the checkout when payment is pending or cancellation is inconclusive and allows retry', async () => {
      cancelButton().click();
      apolloTesting.expectOne('CancelCheckout').flush({
        data: { cancelCheckout: { success: false, errorCode: 'CHECKOUT_PAYMENT_PENDING' } },
      });
      await vi.waitFor(() => expect(component.isActionLoading()).toBe(false));
      fixture.detectChanges();
      expect(component.checkoutState()).toBe('pending');
      expect(workerStorage.getItem(checkoutKey)).toBe(checkoutId);
      expect(component.errorMessage()).toContain('Check payment status');

      cancelButton().click();
      apolloTesting.expectOne('CancelCheckout').flush({
        data: {
          cancelCheckout: { success: false, errorCode: 'CHECKOUT_CANCELLATION_UNCONFIRMED' },
        },
      });
      await vi.waitFor(() => expect(component.isActionLoading()).toBe(false));
      fixture.detectChanges();
      expect(workerStorage.getItem(checkoutKey)).toBe(checkoutId);
      expect(component.pendingCheckout()).toBe(checkoutId);
      expect(cancelButton().disabled).toBe(false);

      cancelButton().click();
      apolloTesting
        .expectOne('CancelCheckout')
        .flush({ data: { cancelCheckout: { success: true } } });
      await vi.waitFor(() => expect(component.checkoutState()).toBe('cancelled'));
      expect(workerStorage.getItem(checkoutKey)).toBeNull();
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
