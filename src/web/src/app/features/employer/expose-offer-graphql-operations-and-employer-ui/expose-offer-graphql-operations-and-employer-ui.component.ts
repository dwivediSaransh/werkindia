import { A11yModule } from '@angular/cdk/a11y';
import { CommonModule, DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { CombinedGraphQLErrors } from '@apollo/client/errors';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  AcceptJobOfferDocument,
  CreateJobOfferDocument,
  GetJobOffersDocument,
  JobOfferWorkspaceFieldsFragment,
  SendJobOfferDocument,
  WithdrawJobOfferDocument,
} from '../../../core/graphql/generated/graphql';

type JobOffer = JobOfferWorkspaceFieldsFragment;
type OfferAction = 'none' | 'create' | 'send' | 'withdraw';

interface OfferWorkspaceVm {
  state: 'loading' | 'ready' | 'error';
  applicationId: string;
  organisationId: string;
  offers: JobOffer[];
  activeAction: OfferAction;
  selectedOffer: JobOffer | null;
  isSubmitting: boolean;
  errorCode: string | null;
  errorMessage: string | null;
}

function emptyOfferForm() {
  return {
    baseSalary: null as number | null,
    bonus: null as number | null,
    equity: '',
    proposedStartDate: '',
    expiresAt: '',
    notes: '',
    sendImmediately: false,
  };
}

function endOfUtcDate(value: string): string | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return null;
  const instant = new Date(`${value}T23:59:59.999Z`);
  if (!Number.isFinite(instant.valueOf())) return null;
  const iso = instant.toISOString();
  return iso.slice(0, 10) === value ? iso : null;
}

@Component({
  selector: 'app-expose-offer-graphql-operations-and-employer-ui',
  standalone: true,
  imports: [A11yModule, CommonModule, FormsModule],
  templateUrl: './expose-offer-graphql-operations-and-employer-ui.component.html',
  styleUrls: ['./expose-offer-graphql-operations-and-employer-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExposeOfferGraphqlOperationsAndEmployerUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);
  private readonly document = inject(DOCUMENT);

  readonly routeApplicationId = input<string | undefined>(undefined, { alias: 'applicationId' });
  readonly vm = signal<OfferWorkspaceVm>({
    state: 'loading',
    applicationId: '',
    organisationId: '',
    offers: [],
    activeAction: 'none',
    selectedOffer: null,
    isSubmitting: false,
    errorCode: null,
    errorMessage: null,
  });

  createFormData = emptyOfferForm();
  sendFormData = { expiresAt: '' };
  withdrawFormData = { reason: '' };

  ngOnInit(): void {
    const route = this.route.snapshot;
    const organisationId =
      route.queryParamMap.get('organisationId') ||
      route.queryParamMap.get('orgId') ||
      route.paramMap.get('orgId') ||
      this.sessionOrganisation();
    const applicationId =
      this.routeApplicationId() ||
      route.paramMap.get('applicationId') ||
      route.queryParamMap.get('applicationId') ||
      '';
    this.vm.update((v) => ({ ...v, applicationId, organisationId }));

    if (!organisationId || !applicationId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'CONTEXT_REQUIRED',
        errorMessage: 'Open offers from an application in your organisation.',
      }));
      return;
    }

    void this.loadOffers();
  }

  async loadOffers(): Promise<void> {
    const { applicationId, organisationId } = this.vm();
    if (!applicationId || !organisationId) return;
    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.query({
          query: GetJobOffersDocument,
          variables: { organisationId, applicationId },
          fetchPolicy: 'network-only',
        }),
      );
      if (response.error) throw response.error;
      if (!response.data?.jobOffers) throw new Error('Missing offer list');
      const offers = response.data.jobOffers;
      this.vm.update((v) => ({ ...v, state: 'ready', offers }));
    } catch (error: unknown) {
      this.vm.update((v) => ({ ...v, state: 'error' }));
      this.showError(error, 'We couldn’t load the offers. Please try again.');
    }
  }

  openCreateModal(): void {
    if (!this.canAct()) return;
    this.createFormData = emptyOfferForm();
    this.openAction('create', null);
  }

  openSendModal(offer: JobOffer): void {
    if (!this.canAct() || offer.status !== 'DRAFT') return;
    this.sendFormData = { expiresAt: offer.expiresAt?.slice(0, 10) ?? '' };
    this.openAction('send', offer);
  }

  openWithdrawModal(offer: JobOffer): void {
    if (!this.canAct() || !['DRAFT', 'SENT'].includes(offer.status)) return;
    this.withdrawFormData = { reason: '' };
    this.openAction('withdraw', offer);
  }

  closeModal(): void {
    if (this.vm().isSubmitting) return;
    this.openAction('none', null);
  }

  async submitCreateOffer(): Promise<void> {
    if (!this.canAct() || this.vm().activeAction !== 'create') return;
    const { baseSalary, bonus, equity, proposedStartDate, expiresAt, notes, sendImmediately } =
      this.createFormData;
    if (
      baseSalary === null ||
      !Number.isFinite(baseSalary) ||
      baseSalary <= 0 ||
      (bonus !== null && (!Number.isFinite(bonus) || bonus < 0))
    ) {
      this.validationError('Enter a positive base amount and a non-negative bonus, if applicable.');
      return;
    }
    const expiry = endOfUtcDate(expiresAt);
    if (expiresAt && !expiry) {
      this.validationError('Enter a valid offer expiry date.');
      return;
    }

    const { organisationId, applicationId } = this.vm();
    const compensation = {
      base: baseSalary,
      currency: 'INR',
      ...(bonus !== null && { bonus }),
      ...(equity.trim() && { equity: equity.trim() }),
    };
    const input = {
      organisationId,
      applicationId,
      offeredCompensationJson: JSON.stringify(compensation),
      proposedStartDate: proposedStartDate || null,
      expiresAt: expiry,
      notes: notes.trim() || null,
      status: sendImmediately ? 'SENT' : 'DRAFT',
    };
    await this.saveOffer(async () => {
      const result = await firstValueFrom(
        this.apollo.mutate({ mutation: CreateJobOfferDocument, variables: { input } }),
      );
      if (result.error) throw result.error;
      return result.data?.createJobOffer;
    }, 'We couldn’t create the offer. Please try again.');
  }

  async submitSendOffer(): Promise<void> {
    const { selectedOffer, organisationId, activeAction } = this.vm();
    if (!this.canAct() || activeAction !== 'send' || selectedOffer?.status !== 'DRAFT') return;
    const date = this.sendFormData.expiresAt;
    const expiry = endOfUtcDate(date);
    if (date && !expiry) {
      this.validationError('Enter a valid offer expiry date.');
      return;
    }
    const input = {
      organisationId,
      offerId: selectedOffer.id,
      // A blank or unchanged date keeps the deadline already stored on the draft.
      expiresAt: date === selectedOffer.expiresAt?.slice(0, 10) ? null : expiry,
    };
    await this.saveOffer(async () => {
      const result = await firstValueFrom(
        this.apollo.mutate({ mutation: SendJobOfferDocument, variables: { input } }),
      );
      if (result.error) throw result.error;
      return result.data?.sendJobOffer;
    }, 'We couldn’t send the offer. Please try again.');
  }

  async submitWithdrawOffer(): Promise<void> {
    const { selectedOffer, organisationId, activeAction } = this.vm();
    if (!this.canAct() || activeAction !== 'withdraw' || !selectedOffer) return;
    const input = {
      organisationId,
      offerId: selectedOffer.id,
      reason: this.withdrawFormData.reason.trim() || null,
    };
    await this.saveOffer(async () => {
      const result = await firstValueFrom(
        this.apollo.mutate({ mutation: WithdrawJobOfferDocument, variables: { input } }),
      );
      if (result.error) throw result.error;
      return result.data?.withdrawJobOffer;
    }, 'We couldn’t withdraw the offer. Please try again.');
  }

  async markAccepted(offer: JobOffer): Promise<void> {
    if (!this.canAct() || offer.status !== 'SENT') return;
    const input = {
      organisationId: this.vm().organisationId,
      offerId: offer.id,
      notes: 'Accepted by candidate',
    };
    await this.saveOffer(async () => {
      const result = await firstValueFrom(
        this.apollo.mutate({ mutation: AcceptJobOfferDocument, variables: { input } }),
      );
      if (result.error) throw result.error;
      return result.data?.acceptJobOffer;
    }, 'We couldn’t record acceptance. Please try again.');
  }

  formatCompensation(json: string | null): string {
    if (!json) return 'Not specified';
    try {
      const parsed: { base?: unknown; bonus?: unknown; currency?: unknown; equity?: unknown } =
        JSON.parse(json);
      const currency = typeof parsed.currency === 'string' ? parsed.currency : 'INR';
      const formatter = new Intl.NumberFormat('en-IN', {
        style: 'currency',
        currency,
        minimumFractionDigits: 0,
        maximumFractionDigits: 2,
      });
      const parts: string[] = [];
      if (typeof parsed.base === 'number' && Number.isFinite(parsed.base))
        parts.push(`Base: ${formatter.format(parsed.base)}`);
      if (typeof parsed.bonus === 'number' && Number.isFinite(parsed.bonus))
        parts.push(`Bonus: ${formatter.format(parsed.bonus)}`);
      if (typeof parsed.equity === 'string' && parsed.equity.trim())
        parts.push(`Equity: ${parsed.equity.trim()}`);
      return parts.join(' | ') || 'Not specified';
    } catch {
      return 'Not specified';
    }
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'DRAFT':
      case 'SENT':
      case 'ACCEPTED':
      case 'DECLINED':
      case 'WITHDRAWN':
      case 'EXPIRED':
        return `status-${status.toLowerCase()}`;
      default:
        return 'status-default';
    }
  }

  private canAct(): boolean {
    const { state, isSubmitting } = this.vm();
    return state === 'ready' && !isSubmitting;
  }

  private openAction(activeAction: OfferAction, selectedOffer: JobOffer | null): void {
    this.vm.update((v) => ({
      ...v,
      activeAction,
      selectedOffer,
      errorCode: null,
      errorMessage: null,
    }));
  }

  private async saveOffer(
    operation: () => Promise<JobOffer | null | undefined>,
    failureMessage: string,
  ): Promise<void> {
    this.vm.update((v) => ({ ...v, isSubmitting: true, errorCode: null, errorMessage: null }));
    try {
      const saved = await operation();
      if (!saved) throw new Error('Missing offer response');
      this.vm.update((v) => ({
        ...v,
        offers: v.offers.some((offer) => offer.id === saved.id)
          ? v.offers.map((offer) => (offer.id === saved.id ? saved : offer))
          : [saved, ...v.offers],
        activeAction: 'none',
        selectedOffer: null,
      }));
    } catch (error: unknown) {
      this.showError(error, failureMessage);
    } finally {
      this.vm.update((v) => ({ ...v, isSubmitting: false }));
    }
  }

  private validationError(errorMessage: string): void {
    this.vm.update((v) => ({ ...v, errorCode: 'VALIDATION_FAILED', errorMessage }));
  }

  private showError(error: unknown, fallback: string): void {
    const code = CombinedGraphQLErrors.is(error) ? error.errors[0]?.extensions?.['code'] : null;
    const message =
      code === 'FORBIDDEN' || code === 'UNAUTHENTICATED'
        ? 'You don’t have access to offers for this application.'
        : code === 'CONFLICT'
          ? 'The offer status has changed. Close this form and reload the offers.'
          : fallback;
    this.vm.update((v) => ({
      ...v,
      errorCode: typeof code === 'string' ? code : 'OPERATION_FAILED',
      errorMessage: message,
    }));
  }

  private sessionOrganisation(): string {
    try {
      const session = this.document.defaultView?.localStorage.getItem('indiaworks_session');
      if (!session) return '';
      const parsed = JSON.parse(session);
      const organisation = parsed.organisationId ?? parsed.organisation_id;
      return typeof organisation === 'string' ? organisation : '';
    } catch {
      return '';
    }
  }
}
