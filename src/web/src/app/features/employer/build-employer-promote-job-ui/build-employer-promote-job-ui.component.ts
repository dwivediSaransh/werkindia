import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  GET_PROMOTION_PRODUCTS_QUERY,
  GET_JOB_FOR_PROMOTION_QUERY,
  PROMOTE_JOB_MUTATION,
  PromotionProductItem,
  JobForPromotion,
  ActiveCampaignInfo,
  GetPromotionProductsQueryResponse,
  GetJobForPromotionQueryResponse,
  PromoteJobMutationResponse,
} from './promote-job.operations';

export type ViewState = 'loading' | 'success' | 'error';

export interface ViewModel {
  state: ViewState;
  job: JobForPromotion | null;
  products: PromotionProductItem[];
  selectedProductId: string | null;
  activeCampaign: ActiveCampaignInfo | null;
  errorCode: string | null;
  errorMessage: string | null;
  successMessage: string | null;
  actionPending: boolean;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  job: null,
  products: [],
  selectedProductId: null,
  activeCampaign: null,
  errorCode: null,
  errorMessage: null,
  successMessage: null,
  actionPending: false,
};

@Component({
  selector: 'iw-build-employer-promote-job-ui',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-promote-job-ui.component.html',
  styleUrl: './build-employer-promote-job-ui.component.scss',
})
export class BuildEmployerPromoteJobUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error' || Boolean(this.vm().errorCode));
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly successMessage = computed(() => this.vm().successMessage);
  readonly isActionPending = computed(() => this.vm().actionPending);
  readonly job = computed(() => this.vm().job);
  readonly products = computed(() => this.vm().products);
  readonly selectedProductId = computed(() => this.vm().selectedProductId);
  readonly activeCampaign = computed(() => this.vm().activeCampaign);

  readonly selectedProduct = computed(() => {
    const id = this.selectedProductId();
    if (!id) return null;
    return this.products().find((p) => p.id === id) ?? null;
  });

  readonly hasActiveCampaign = computed(() => {
    const job = this.job();
    const campaign = this.activeCampaign();
    return Boolean(job?.isPromoted || (campaign && campaign.status === 'Active'));
  });

  readonly canPromote = computed(() => {
    const job = this.job();
    const product = this.selectedProduct();
    return Boolean(job && job.status === 'PUBLISHED' && product && !this.isActionPending());
  });

  readonly errorTitle = computed(() => {
    const code = this.errorCode();
    switch (code) {
      case 'FORBIDDEN':
        return 'Access Denied:';
      case 'VALIDATION_FAILED':
        return 'Invalid Request:';
      case 'PROMOTION_CREDIT_EXHAUSTED':
      case 'INSUFFICIENT_CREDITS':
        return 'Insufficient Credits:';
      case 'JOB_NOT_PROMOTABLE':
        return 'Job Not Eligible:';
      default:
        return 'Error:';
    }
  });

  ngOnInit(): void {
    void this.loadPromotionData();
  }

  getOrganisationId(): string {
    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return parsed.organisationId ?? parsed.organisation_id ?? 'demo-org';
      }
    } catch {
      // ignore
    }
    return 'demo-org';
  }

  getCallerUserAccountId(): string {
    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return parsed.userAccountId ?? parsed.userId ?? '00000000-0000-0000-0000-000000000001';
      }
    } catch {
      // ignore
    }
    return '00000000-0000-0000-0000-000000000001';
  }

  getJobId(): string {
    return this.route.snapshot.paramMap.get('id') ?? 'job-default';
  }

  async loadPromotionData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const orgId = this.getOrganisationId();
      const jobId = this.getJobId();

      const [productsResult, jobResult] = await Promise.all([
        firstValueFrom(
          this.apollo.query<GetPromotionProductsQueryResponse>({
            query: GET_PROMOTION_PRODUCTS_QUERY,
            variables: { organisationId: orgId },
            fetchPolicy: 'network-only',
          }),
        ),
        firstValueFrom(
          this.apollo.query<GetJobForPromotionQueryResponse>({
            query: GET_JOB_FOR_PROMOTION_QUERY,
            variables: { organisationId: orgId, jobId },
            fetchPolicy: 'network-only',
          }),
        ),
      ]);

      const products = productsResult.data?.promotionProducts ?? [];
      const job = jobResult.data?.job ?? null;
      const initialSelectedId = products.length > 0 ? products[0].id : null;

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        job,
        products,
        selectedProductId: v.selectedProductId ?? initialSelectedId,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err: any) {
      const graphQLError = err.graphQLErrors?.[0];
      const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? '';
      const rawMessage = graphQLError?.message ?? err.message ?? '';

      let code = 'NETWORK_ERROR';
      if (
        rawCode === 'FORBIDDEN' ||
        rawMessage.includes('FORBIDDEN') ||
        rawMessage.includes('Forbidden')
      ) {
        code = 'FORBIDDEN';
      } else if (
        rawCode === 'VALIDATION_FAILED' ||
        rawMessage.includes('VALIDATION_FAILED') ||
        rawMessage.includes('Validation failed')
      ) {
        code = 'VALIDATION_FAILED';
      }

      const message =
        code === 'FORBIDDEN'
          ? 'You do not have permission to promote this job posting.'
          : code === 'VALIDATION_FAILED'
            ? 'The job ID or organisation parameters were invalid.'
            : 'Unable to load promotion products and job details. Please try again later.';

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: message,
      }));
    }
  }

  selectProduct(productId: string): void {
    if (this.vm().actionPending) return;
    this.vm.update((v) => ({
      ...v,
      selectedProductId: productId,
    }));
  }

  async onPromoteJob(): Promise<void> {
    if (this.vm().actionPending) return;

    const selectedProduct = this.selectedProduct();
    const job = this.job();

    if (!selectedProduct) {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a promotion product and duration before continuing.',
      }));
      return;
    }

    if (!job || job.status !== 'PUBLISHED') {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'JOB_NOT_PROMOTABLE',
        errorMessage: 'Job must be published before activating a promotion.',
      }));
      return;
    }

    this.vm.update((v) => ({
      ...v,
      actionPending: true,
      errorCode: null,
      errorMessage: null,
      successMessage: null,
    }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<PromoteJobMutationResponse>({
          mutation: PROMOTE_JOB_MUTATION,
          variables: {
            input: {
              organisationId: this.getOrganisationId(),
              jobPostingId: this.getJobId(),
              promotionProductId: selectedProduct.id,
              callerUserId: this.getCallerUserAccountId(),
            },
          },
          fetchPolicy: 'network-only',
        }),
      );

      if ((result as any).errors && (result as any).errors.length > 0) {
        const firstErr: any = (result as any).errors[0];
        const rawCode = firstErr.extensions?.code ?? firstErr.code ?? '';
        const rawMessage = firstErr.message ?? '';
        this.mapAndApplyError(rawCode, rawMessage);
        return;
      }

      const campaign = result.data?.promoteJob ?? null;

      this.vm.update((v) => ({
        ...v,
        actionPending: false,
        activeCampaign: campaign,
        job: v.job
          ? {
              ...v.job,
              isPromoted: true,
              promotionLabel: selectedProduct.name || `${selectedProduct.placementType} Promotion`,
            }
          : null,
        successMessage: `Job promotion activated successfully! Your job is now promoted for ${selectedProduct.duration} days.`,
      }));
    } catch (err: any) {
      const graphQLError =
        err.graphQLErrors?.[0] ?? err.errors?.[0] ?? err.networkError?.result?.errors?.[0];
      const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? '';
      const rawMessage = graphQLError?.message ?? err.message ?? '';
      this.mapAndApplyError(rawCode, rawMessage);
    }
  }

  private mapAndApplyError(rawCode: string, rawMessage: string): void {
    let code = 'PROMOTION_FAILED';
    let message = 'Failed to activate job promotion. Please try again.';

    if (
      rawCode === 'FORBIDDEN' ||
      rawMessage.includes('FORBIDDEN') ||
      rawMessage.includes('Forbidden')
    ) {
      code = 'FORBIDDEN';
      message = 'You do not have permission to promote this job posting.';
    } else if (
      rawCode === 'PROMOTION_CREDIT_EXHAUSTED' ||
      rawCode === 'INSUFFICIENT_CREDITS' ||
      rawMessage.includes('PROMOTION_CREDIT_EXHAUSTED') ||
      rawMessage.includes('insufficient') ||
      rawMessage.includes('credits')
    ) {
      code = 'PROMOTION_CREDIT_EXHAUSTED';
      message = 'Your organisation has insufficient credits to purchase this promotion.';
    } else if (rawCode === 'JOB_NOT_PROMOTABLE' || rawMessage.includes('JOB_NOT_PROMOTABLE')) {
      code = 'JOB_NOT_PROMOTABLE';
      message = 'Job is not in a promotable state (must be published and active).';
    } else if (
      rawCode === 'VALIDATION_FAILED' ||
      rawMessage.includes('VALIDATION_FAILED') ||
      rawMessage.includes('Invalid')
    ) {
      code = 'VALIDATION_FAILED';
      message = 'Invalid promotion parameters submitted.';
    }

    this.vm.update((v) => ({
      ...v,
      actionPending: false,
      errorCode: code,
      errorMessage: message,
    }));
  }

  async onBack(): Promise<void> {
    await this.router.navigate(['/employer/jobs', this.getJobId()]);
  }
}
