import { Component, ChangeDetectionStrategy, OnInit, inject, signal, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  JobOffer,
  GET_JOB_OFFERS_QUERY,
  CREATE_JOB_OFFER_MUTATION,
  SEND_JOB_OFFER_MUTATION,
  WITHDRAW_JOB_OFFER_MUTATION,
  ACCEPT_JOB_OFFER_MUTATION,
  DECLINE_JOB_OFFER_MUTATION,
  CreateJobOfferInput,
  SendJobOfferInput,
  WithdrawJobOfferInput,
  AcceptJobOfferInput,
  DeclineJobOfferInput,
} from './offer.operations';

export type OfferActionModalType = 'none' | 'create' | 'send' | 'withdraw' | 'view';

export interface OfferWorkspaceVm {
  state: 'loading' | 'ready' | 'error';
  applicationId: string;
  organisationId: string;
  offers: JobOffer[];
  activeAction: OfferActionModalType;
  selectedOffer: JobOffer | null;
  isSubmitting: boolean;
  errorCode: string | null;
  errorMessage: string | null;
}

export interface CreateOfferFormData {
  baseSalary: number | null;
  bonus: number | null;
  currency: string;
  equity: string;
  proposedStartDate: string;
  expiresAt: string;
  notes: string;
  sendImmediately: boolean;
}

@Component({
  selector: 'app-expose-offer-graphql-operations-and-employer-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './expose-offer-graphql-operations-and-employer-ui.component.html',
  styleUrls: ['./expose-offer-graphql-operations-and-employer-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExposeOfferGraphqlOperationsAndEmployerUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);

  // Optional route/input binding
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

  createFormData: CreateOfferFormData = {
    baseSalary: 500000,
    bonus: 50000,
    currency: 'INR',
    equity: '',
    proposedStartDate: '',
    expiresAt: '',
    notes: '',
    sendImmediately: false,
  };

  sendFormData = {
    expiresAt: '',
  };

  withdrawFormData = {
    reason: '',
  };

  ngOnInit(): void {
    const orgId =
      this.route.snapshot.queryParamMap.get('orgId') ||
      this.route.snapshot.paramMap.get('orgId') ||
      '00000000-0000-0000-0000-000000000001';

    const appId =
      this.routeApplicationId() ||
      this.route.snapshot.paramMap.get('applicationId') ||
      this.route.snapshot.queryParamMap.get('applicationId') ||
      '00000000-0000-0000-0000-000000000002';

    this.vm.update((v) => ({
      ...v,
      applicationId: appId,
      organisationId: orgId,
    }));

    this.loadOffers();
  }

  async loadOffers(): Promise<void> {
    const current = this.vm();
    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.query<{ jobOffers: JobOffer[] }>({
          query: GET_JOB_OFFERS_QUERY,
          variables: {
            organisationId: current.organisationId,
            applicationId: current.applicationId,
          },
          fetchPolicy: 'network-only',
        }),
      );

      const offers = response.data?.jobOffers ?? [];
      this.vm.update((v) => ({
        ...v,
        state: 'ready',
        offers,
        selectedOffer: offers.length > 0 ? offers[0] : null,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err: unknown) {
      const mapped = this.extractGraphQLError(err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  openCreateModal(): void {
    this.createFormData = {
      baseSalary: 600000,
      bonus: 50000,
      currency: 'INR',
      equity: '',
      proposedStartDate: '',
      expiresAt: '',
      notes: '',
      sendImmediately: false,
    };
    this.vm.update((v) => ({ ...v, activeAction: 'create', errorCode: null, errorMessage: null }));
  }

  openSendModal(offer: JobOffer): void {
    this.sendFormData = {
      expiresAt: offer.expiresAt ? offer.expiresAt.substring(0, 10) : '',
    };
    this.vm.update((v) => ({
      ...v,
      selectedOffer: offer,
      activeAction: 'send',
      errorCode: null,
      errorMessage: null,
    }));
  }

  openWithdrawModal(offer: JobOffer): void {
    this.withdrawFormData = { reason: '' };
    this.vm.update((v) => ({
      ...v,
      selectedOffer: offer,
      activeAction: 'withdraw',
      errorCode: null,
      errorMessage: null,
    }));
  }

  viewOffer(offer: JobOffer): void {
    this.vm.update((v) => ({ ...v, selectedOffer: offer, activeAction: 'view' }));
  }

  closeModal(): void {
    this.vm.update((v) => ({ ...v, activeAction: 'none', isSubmitting: false }));
  }

  async submitCreateOffer(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const compensationObj: Record<string, unknown> = {
      base: this.createFormData.baseSalary,
      currency: this.createFormData.currency,
    };
    if (this.createFormData.bonus) {
      compensationObj['bonus'] = this.createFormData.bonus;
    }
    if (this.createFormData.equity) {
      compensationObj['equity'] = this.createFormData.equity;
    }

    const input: CreateJobOfferInput = {
      organisationId: this.vm().organisationId,
      applicationId: this.vm().applicationId,
      offeredCompensationJson: JSON.stringify(compensationObj),
      proposedStartDate: this.createFormData.proposedStartDate || null,
      expiresAt: this.createFormData.expiresAt
        ? new Date(this.createFormData.expiresAt).toISOString()
        : null,
      notes: this.createFormData.notes || null,
      status: this.createFormData.sendImmediately ? 'SENT' : 'DRAFT',
    };

    this.vm.update((v) => ({ ...v, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.mutate<{ createJobOffer: JobOffer }>({
          mutation: CREATE_JOB_OFFER_MUTATION,
          variables: { input },
        }),
      );

      const created = response.data?.createJobOffer;
      if (created) {
        this.vm.update((v) => ({
          ...v,
          offers: [created, ...v.offers],
          selectedOffer: created,
          activeAction: 'none',
          isSubmitting: false,
        }));
      } else {
        this.closeModal();
      }
    } catch (err: unknown) {
      const mapped = this.extractGraphQLError(err);
      this.vm.update((v) => ({
        ...v,
        isSubmitting: false,
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  async submitSendOffer(): Promise<void> {
    const selected = this.vm().selectedOffer;
    if (!selected || this.vm().isSubmitting) return;

    const input: SendJobOfferInput = {
      organisationId: this.vm().organisationId,
      offerId: selected.id,
      expiresAt: this.sendFormData.expiresAt
        ? new Date(this.sendFormData.expiresAt).toISOString()
        : null,
    };

    this.vm.update((v) => ({ ...v, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.mutate<{ sendJobOffer: JobOffer }>({
          mutation: SEND_JOB_OFFER_MUTATION,
          variables: { input },
        }),
      );

      const updated = response.data?.sendJobOffer;
      if (updated) {
        this.vm.update((v) => ({
          ...v,
          offers: v.offers.map((o) => (o.id === updated.id ? updated : o)),
          selectedOffer: updated,
          activeAction: 'none',
          isSubmitting: false,
        }));
      } else {
        this.closeModal();
      }
    } catch (err: unknown) {
      const mapped = this.extractGraphQLError(err);
      this.vm.update((v) => ({
        ...v,
        isSubmitting: false,
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  async submitWithdrawOffer(): Promise<void> {
    const selected = this.vm().selectedOffer;
    if (!selected || this.vm().isSubmitting) return;

    const input: WithdrawJobOfferInput = {
      organisationId: this.vm().organisationId,
      offerId: selected.id,
      reason: this.withdrawFormData.reason || null,
    };

    this.vm.update((v) => ({ ...v, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.mutate<{ withdrawJobOffer: JobOffer }>({
          mutation: WITHDRAW_JOB_OFFER_MUTATION,
          variables: { input },
        }),
      );

      const updated = response.data?.withdrawJobOffer;
      if (updated) {
        this.vm.update((v) => ({
          ...v,
          offers: v.offers.map((o) => (o.id === updated.id ? updated : o)),
          selectedOffer: updated,
          activeAction: 'none',
          isSubmitting: false,
        }));
      } else {
        this.closeModal();
      }
    } catch (err: unknown) {
      const mapped = this.extractGraphQLError(err);
      this.vm.update((v) => ({
        ...v,
        isSubmitting: false,
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  async markAccepted(offer: JobOffer): Promise<void> {
    if (this.vm().isSubmitting) return;

    const input: AcceptJobOfferInput = {
      organisationId: this.vm().organisationId,
      offerId: offer.id,
      notes: 'Accepted by candidate',
    };

    this.vm.update((v) => ({ ...v, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.mutate<{ acceptJobOffer: JobOffer }>({
          mutation: ACCEPT_JOB_OFFER_MUTATION,
          variables: { input },
        }),
      );

      const updated = response.data?.acceptJobOffer;
      if (updated) {
        this.vm.update((v) => ({
          ...v,
          offers: v.offers.map((o) => (o.id === updated.id ? updated : o)),
          selectedOffer: updated,
          isSubmitting: false,
        }));
      }
    } catch (err: unknown) {
      const mapped = this.extractGraphQLError(err);
      this.vm.update((v) => ({
        ...v,
        isSubmitting: false,
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  formatCompensation(json: string | null): string {
    if (!json) return 'Not specified';
    try {
      const parsed = JSON.parse(json);
      const parts: string[] = [];
      if (parsed.base) parts.push(`Base: ₹${Number(parsed.base).toLocaleString('en-IN')}`);
      if (parsed.bonus) parts.push(`Bonus: ₹${Number(parsed.bonus).toLocaleString('en-IN')}`);
      if (parsed.equity) parts.push(`Equity: ${parsed.equity}`);
      return parts.length > 0 ? parts.join(' | ') : json;
    } catch {
      return json;
    }
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'DRAFT':
        return 'status-draft';
      case 'SENT':
        return 'status-sent';
      case 'ACCEPTED':
        return 'status-accepted';
      case 'DECLINED':
        return 'status-declined';
      case 'WITHDRAWN':
        return 'status-withdrawn';
      case 'EXPIRED':
        return 'status-expired';
      default:
        return 'status-default';
    }
  }

  private extractGraphQLError(err: unknown): { code: string; message: string } {
    const errorAny = err as {
      graphQLErrors?: Array<{ message?: string; extensions?: { code?: string } }>;
      message?: string;
    };

    let code = 'UNEXPECTED_ERROR';
    let message =
      errorAny?.message || 'An unexpected error occurred while communicating with the server.';

    if (errorAny?.graphQLErrors && errorAny.graphQLErrors.length > 0) {
      const first = errorAny.graphQLErrors[0];
      if (first.extensions?.code) code = first.extensions.code;
      if (first.message) message = first.message;
    }

    if (message.includes('FORBIDDEN')) code = 'FORBIDDEN';
    else if (message.includes('VALIDATION_FAILED')) code = 'VALIDATION_FAILED';
    else if (message.includes('CONFLICT')) code = 'CONFLICT';
    else if (message.includes('NOT_FOUND')) code = 'NOT_FOUND';

    return { code, message };
  }
}
