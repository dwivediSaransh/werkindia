import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { DocumentNode } from 'graphql';
import { DatePipe, Location } from '@angular/common';
import { PaidPlanAllowancesComponent } from './paid-plan-allowances.component';
import { BuildInvoiceHistorySectionOnEmployerBillingPageComponent } from '../build-invoice-history-section-on-employer-billing-page/build-invoice-history-section-on-employer-billing-page.component';

import {
  GetPlansDocument,
  GetPlansQuery,
  GetPlansQueryVariables,
  GetSubscriptionDocument,
  GetSubscriptionQuery,
  GetSubscriptionQueryVariables,
  GetUsageDocument,
  GetUsageQuery,
  GetUsageQueryVariables,
  CreateCheckoutSessionDocument,
  CreateCheckoutSessionMutation,
  CreateCheckoutSessionMutationVariables,
  ChangePlanDocument,
  ChangePlanMutation,
  ChangePlanMutationVariables,
  CancelSubscriptionDocument,
  CancelSubscriptionMutation,
  CancelSubscriptionMutationVariables,
} from '../../../core/graphql/generated/graphql';

type ViewState = 'loading' | 'success' | 'error';
type PlanCycle = 'monthly' | 'yearly';
type CheckoutState = 'checking' | 'confirmed' | 'pending' | 'error' | 'cancelling' | 'cancelled';

interface Plan {
  id: string;
  code: string;
  name: string;
  description: string | null;
  isActive: boolean;
  createdAt: string;
  monthlyAmount?: number | null;
  yearlyAmount?: number | null;
  currency?: string;
  freeTrialDays?: number | null;
}

interface Subscription {
  id: string;
  planId: string;
  planCode: string;
  planName: string;
  status: string; // In a real app, we'd use an enum, but for simplicity we'll use string.
  currentPeriodStart: string;
  currentPeriodEnd: string;
  cancelAtPeriodEnd: boolean;
  createdAt: string;
}

interface Usage {
  freeCandidateUnlockLimit: number;
  freeCandidateUnlockUsed: number;
  freeCandidateUnlockRemaining: number;
}

interface ViewModel {
  state: ViewState;
  plans: Plan[];
  subscription: Subscription | null;
  usage: Usage | null;
  errorMessage: string | null;
  selectedCycle: PlanCycle;
  loadingAction: boolean;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  plans: [],
  subscription: null,
  usage: null,
  errorMessage: null,
  selectedCycle: 'monthly',
  loadingAction: false,
};

@Component({
  selector: 'iw-build-employer-billing-and-subscription-page',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    BuildInvoiceHistorySectionOnEmployerBillingPageComponent,
    PaidPlanAllowancesComponent,
  ],
  templateUrl: './build-employer-billing-and-subscription-page.component.html',
  styleUrl: './build-employer-billing-and-subscription-page.component.scss',
})
export class BuildEmployerBillingAndSubscriptionPageComponent {
  private readonly apollo = inject(Apollo);
  private readonly session = inject(AuthSessionStore);
  readonly pendingCheckout = signal<string | null>(null);
  readonly checkoutState = signal<CheckoutState | null>(null);
  readonly organisationId = signal('');
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Template-bound derived signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly plans = computed(() => this.vm().plans);
  readonly subscription = computed(() => this.vm().subscription);
  readonly usage = computed(() => this.vm().usage);
  readonly selectedCycle = computed(() => this.vm().selectedCycle);

  readonly isActionLoading = computed(() => this.vm().loadingAction);

  ngOnInit(): void {
    const returnedCheckout = this.readCheckoutReturn();
    const organisation = this.getOrganisationId();
    if (organisation && returnedCheckout && typeof sessionStorage !== 'undefined') {
      const storageKey = 'indiaworks_pending_checkout:' + organisation;
      const existing = sessionStorage.getItem(storageKey);
      if (!existing || this.normalizeCheckoutId(existing) === returnedCheckout) {
        sessionStorage.setItem(storageKey, returnedCheckout);
        this.pendingCheckout.set(returnedCheckout);
        void this.confirmPayment();
        return;
      }
    }
    void this.loadData();
  }

  loadData(): Promise<void> {
    const organisation = this.getOrganisationId();
    this.organisationId.set(organisation);
    if (!organisation) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorMessage: 'Choose your employer organisation before opening billing.',
      }));
      return Promise.resolve();
    }
    if (typeof sessionStorage !== 'undefined')
      this.pendingCheckout.set(
        sessionStorage.getItem('indiaworks_pending_checkout:' + organisation),
      );
    this.vm.update((v) => ({ ...v, state: 'loading', errorMessage: null }));

    // Load plans, subscription, and usage in parallel
    const plansObs = this.apollo.query<GetPlansQuery, GetPlansQueryVariables>({
      query: GetPlansDocument,
      fetchPolicy: 'network-only',
    });

    const subscriptionObs = this.apollo.query<GetSubscriptionQuery, GetSubscriptionQueryVariables>({
      query: GetSubscriptionDocument,
      variables: { organisationId: this.getOrganisationId() },
      fetchPolicy: 'network-only',
    });

    const usageObs = this.apollo.query<GetUsageQuery, GetUsageQueryVariables>({
      query: GetUsageDocument,
      variables: { organisationId: this.getOrganisationId() },
      fetchPolicy: 'network-only',
    });

    // We'll use Promise.all to wait for all three
    return Promise.all([
      firstValueFrom(plansObs),
      firstValueFrom(subscriptionObs),
      firstValueFrom(usageObs),
    ])
      .then(([plansResult, subscriptionResult, usageResult]) => {
        const plans = (plansResult.data?.getPlans ?? []).map((p: any) => ({
          monthlyAmount: p.monthlyAmount == null ? null : Number(p.monthlyAmount),
          yearlyAmount: p.yearlyAmount == null ? null : Number(p.yearlyAmount),
          currency: p.currency ?? 'INR',
          freeTrialDays: p.freeTrialDays,
          id: p.id,
          code: p.code ?? p.Code,
          name: p.name ?? p.Name,
          description: p.description ?? p.Description ?? null,
          isActive: p.isActive ?? p.IsActive,
          createdAt: String(p.createdAt ?? p.CreatedAt),
        }));

        const sub = subscriptionResult.data?.getSubscription;
        const subscription = sub
          ? {
              id: sub.id,
              planId: sub.planId,
              planCode: sub.planCode,
              planName: sub.planName,
              status: sub.status,
              currentPeriodStart: String(sub.currentPeriodStart),
              currentPeriodEnd: String(sub.currentPeriodEnd),
              cancelAtPeriodEnd: sub.cancelAtPeriodEnd,
              createdAt: String(sub.createdAt),
            }
          : null;

        const usage = usageResult.data?.getUsage
          ? {
              freeCandidateUnlockLimit: usageResult.data.getUsage.freeCandidateUnlockLimit,
              freeCandidateUnlockUsed: usageResult.data.getUsage.freeCandidateUnlockUsed,
              freeCandidateUnlockRemaining: usageResult.data.getUsage.freeCandidateUnlockRemaining,
            }
          : null;

        this.vm.update((v) => ({
          ...v,
          state: 'success',
          plans,
          subscription,
          usage,
        }));
      })
      .catch((err) => {
        console.error('Error loading billing data:', err);
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorMessage: 'Failed to load data. Please try again.',
        }));
      });
  }

  private getOrganisationId(): string {
    if (typeof localStorage === 'undefined') return '';
    try {
      const saved = JSON.parse(localStorage.getItem('indiaworks_session') ?? '{}');
      if (saved.userId !== this.session.userId() || !saved.organisationId) return '';
      return saved.organisationId;
    } catch {
      return '';
    }
  }

  private readCheckoutReturn(): string | null {
    const query = this.route.snapshot.queryParamMap;
    const gatewayKeys = query.keys.filter((key) => key.startsWith('razorpay_'));
    if (typeof window === 'undefined' || !gatewayKeys.length) return null;

    const url = new URL(window.location.href);
    for (const key of gatewayKeys) url.searchParams.delete(key);
    this.location.replaceState(url.pathname + url.search + url.hash, '', this.location.getState());
    return this.normalizeCheckoutId(query.get('razorpay_payment_link_reference_id') ?? '');
  }

  private normalizeCheckoutId(value: string): string | null {
    if (!/^(?:[\da-f]{32}|[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12})$/i.test(value)) return null;
    const hex = value.replaceAll('-', '').toLowerCase();
    return [
      hex.slice(0, 8),
      hex.slice(8, 12),
      hex.slice(12, 16),
      hex.slice(16, 20),
      hex.slice(20),
    ].join('-');
  }

  async onUpgradeToPlan(planId: string): Promise<void> {
    if (this.vm().loadingAction) return;

    this.checkoutState.set(null);
    this.vm.update((v) => ({ ...v, loadingAction: true, errorMessage: null }));

    try {
      const { data, error } = await firstValueFrom(
        this.apollo.mutate<CreateCheckoutSessionMutation, CreateCheckoutSessionMutationVariables>({
          mutation: CreateCheckoutSessionDocument,
          variables: {
            input: {
              organisationId: this.getOrganisationId(),
              planCode: this.getPlanCodeById(planId),
              successUrl: window.location.origin + '/employer/billing/success',
              cancelUrl: window.location.origin + '/employer/billing/cancel',
            },
          },
          fetchPolicy: 'network-only',
        }),
      );

      if (error) {
        throw error;
      }

      const result = data?.createCheckoutSession;
      if (!result || !result.success) {
        throw new Error(result?.errorMessage ?? 'Failed to create checkout session');
      }

      this.vm.update((v) => ({ ...v, loadingAction: false }));
      const url = new URL(result.checkoutUrl);
      if (url.protocol !== 'https:' || url.hostname !== 'rzp.io')
        throw new Error('Unexpected checkout destination.');
      const checkoutId = result.sessionId;
      this.pendingCheckout.set(checkoutId);
      sessionStorage.setItem('indiaworks_pending_checkout:' + this.getOrganisationId(), checkoutId);
      window.location.href = url.href;
    } catch (err: any) {
      console.error('Error upgrading plan:', err);
      this.vm.update((v) => ({
        ...v,
        loadingAction: false,
        errorMessage: 'An unexpected error occurred. ' + (err.message || 'Please try again.'),
      }));
    }
  }

  async onChangePlan(): Promise<void> {
    const plan = this.plans().find((p) => p.monthlyAmount != null && p.monthlyAmount > 0);
    if (!plan) {
      this.vm.update((v) => ({ ...v, errorMessage: 'No paid plan is currently available.' }));
      return;
    }
    await this.onUpgradeToPlan(plan.id);
  }
  formatPrice(amount?: number | null): string {
    return amount == null
      ? 'Not currently available'
      : new Intl.NumberFormat('en-IN', {
          style: 'currency',
          currency: 'INR',
          maximumFractionDigits: 2,
        }).format(amount);
  }
  async confirmPayment(): Promise<void> {
    const checkoutId = this.pendingCheckout();
    const organisationId = this.getOrganisationId();
    if (!checkoutId || !organisationId || this.isActionLoading()) return;
    this.checkoutState.set('checking');
    this.vm.update((v) => ({ ...v, loadingAction: true, errorMessage: null }));
    try {
      const result = await firstValueFrom(
        this.apollo.mutate<{
          confirmCheckout: { success: boolean; message?: string; errorCode?: string };
        }>({
          mutation: gql`
            mutation ConfirmCheckout($organisationId: UUID!, $checkoutId: UUID!) {
              confirmCheckout(organisationId: $organisationId, checkoutId: $checkoutId) {
                success
                message
                errorCode
              }
            }
          `,
          variables: {
            organisationId,
            checkoutId,
          },
        }),
      );
      const confirmation = result.data?.confirmCheckout;
      const code = confirmation?.errorCode;
      if (confirmation?.success || code === 'FORBIDDEN' || code === 'CHECKOUT_UNAVAILABLE') {
        sessionStorage.removeItem('indiaworks_pending_checkout:' + organisationId);
        this.pendingCheckout.set(null);
      }
      if (confirmation?.success) {
        this.checkoutState.set('confirmed');
      } else if (code === 'PAYMENT_NOT_CAPTURED' || code === 'PAYMENT_ACTIVATION_FAILED') {
        this.checkoutState.set('pending');
      } else {
        this.checkoutState.set('error');
      }
    } catch {
      this.checkoutState.set('error');
    } finally {
      await this.loadData();
      this.vm.update((v) => ({ ...v, loadingAction: false }));
    }
  }

  async cancelPendingCheckout(): Promise<void> {
    const checkoutId = this.pendingCheckout();
    const organisationId = this.getOrganisationId();
    if (
      !checkoutId ||
      !organisationId ||
      this.isActionLoading() ||
      typeof sessionStorage === 'undefined'
    ) {
      return;
    }

    const storageKey = 'indiaworks_pending_checkout:' + organisationId;
    if (sessionStorage.getItem(storageKey) !== checkoutId) return;

    const previousState = this.checkoutState();
    const retryMessage = 'Cancellation could not be confirmed. Check payment status or try again.';
    this.checkoutState.set('cancelling');
    this.vm.update((v) => ({ ...v, loadingAction: true, errorMessage: null }));

    try {
      const { data, error } = await firstValueFrom(
        this.apollo.mutate<{ cancelCheckout: { success: boolean; errorCode?: string } }>({
          mutation: gql`
            mutation CancelCheckout($organisationId: UUID!, $checkoutId: UUID!) {
              cancelCheckout(organisationId: $organisationId, checkoutId: $checkoutId) {
                success
                errorCode
              }
            }
          `,
          variables: { organisationId, checkoutId },
        }),
      );
      const cancellation = data?.cancelCheckout;
      if (!error && cancellation?.success) {
        if (sessionStorage.getItem(storageKey) === checkoutId) {
          sessionStorage.removeItem(storageKey);
        }
        this.pendingCheckout.set(null);
        this.checkoutState.set('cancelled');
        return;
      }

      const code = cancellation?.errorCode;
      const paymentNeedsReview =
        code === 'CHECKOUT_PAYMENT_PENDING' || code === 'PAYMENT_ALREADY_CAPTURED';
      this.checkoutState.set(paymentNeedsReview ? 'pending' : previousState);
      const errorMessage = paymentNeedsReview
        ? 'A payment is linked to this checkout. Check payment status to continue.'
        : retryMessage;
      this.vm.update((v) => ({ ...v, errorMessage }));
    } catch {
      this.checkoutState.set(previousState);
      this.vm.update((v) => ({ ...v, errorMessage: retryMessage }));
    } finally {
      this.vm.update((v) => ({ ...v, loadingAction: false }));
    }
  }

  async onCancelSubscription(): Promise<void> {
    if (this.vm().loadingAction) return;

    if (
      !window.confirm(
        'Are you sure you want to cancel your subscription? It will remain active until the end of the current billing period.',
      )
    ) {
      return;
    }

    this.vm.update((v) => ({ ...v, loadingAction: true, errorMessage: null }));

    try {
      const { data, error } = await firstValueFrom(
        this.apollo.mutate<CancelSubscriptionMutation, CancelSubscriptionMutationVariables>({
          mutation: CancelSubscriptionDocument,
          variables: {
            organisationId: this.getOrganisationId(),
          },
          fetchPolicy: 'network-only',
        }),
      );

      if (error) {
        throw error;
      }

      const result = data?.cancelSubscription;
      if (!result) {
        throw new Error('Unexpected response from server');
      }

      // Reload data to reflect the change
      await this.loadData();
      this.vm.update((v) => ({ ...v, loadingAction: false }));

      // Show a success message
      alert(
        'Subscription cancelled successfully. It will remain active until the end of the current billing period.',
      );
    } catch (err: any) {
      console.error('Error cancelling subscription:', err);
      this.vm.update((v) => ({
        ...v,
        loadingAction: false,
        errorMessage: err.message || 'An unexpected error occurred. Please try again.',
      }));
    }
  }

  private getPlanCodeById(planId: string): string {
    const plan = this.vm().plans.find((p) => p.id === planId);
    return plan ? plan.code : '';
  }

  private getAlternativePlanId(): string {
    const plans = this.vm().plans;
    const subscription = this.vm().subscription;
    if (!plans.length) {
      return '';
    }
    if (!subscription) {
      // No subscription, return the first plan
      return plans[0].id;
    }
    // Find a plan that is not the current one
    for (const plan of plans) {
      if (plan.id !== subscription.planId) {
        return plan.id;
      }
    }
    // All plans are the current one, return the first
    return plans[0].id;
  }

  public getStatusBadgeClass(status: string): string {
    switch (status.toLowerCase()) {
      case 'active':
        return 'success';
      case 'past_due':
        return 'warning';
      case 'canceled':
        return 'danger';
      case 'incomplete':
        return 'warning';
      case 'trialing':
        return 'info';
      default:
        return 'secondary';
    }
  }

  // Navigation methods
  onGoToDashboard(): void {
    this.router.navigate(['/employer']);
  }
}
