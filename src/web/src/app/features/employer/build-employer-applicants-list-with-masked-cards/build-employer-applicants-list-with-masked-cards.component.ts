import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  GET_JOB_APPLICANTS_QUERY,
  JobApplicantEdgeDto,
  PageInfoDto,
  CandidateAccessStatusDto,
  GetJobApplicantsResponse,
  GetJobApplicantsVariables,
} from './applicants-list.operations';

export type ViewState = 'loading' | 'success' | 'empty' | 'error';

export interface ViewModel {
  state: ViewState;
  edges: JobApplicantEdgeDto[];
  totalCount: number;
  pageInfo: PageInfoDto | null;
  accessStatus: CandidateAccessStatusDto | null;
  selectedStatus: string;
  selectedStage: string;
  errorCode: string | null;
  errorMessage: string | null;
  actionPending: boolean;
  jobPostingId: string;
  organisationId: string;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  edges: [],
  totalCount: 0,
  pageInfo: null,
  accessStatus: null,
  selectedStatus: 'ALL',
  selectedStage: 'ALL',
  errorCode: null,
  errorMessage: null,
  actionPending: false,
  jobPostingId: '',
  organisationId: '',
};

export const APPLICATION_STATUS_OPTIONS = [
  { label: 'All Statuses', value: 'ALL' },
  { label: 'Applied', value: 'Applied' },
  { label: 'Under Review', value: 'UnderReview' },
  { label: 'Shortlisted', value: 'Shortlisted' },
  { label: 'Rejected', value: 'Rejected' },
  { label: 'Hired', value: 'Hired' },
];

export const CRM_STAGE_OPTIONS = [
  { label: 'All Stages', value: 'ALL' },
  { label: 'New', value: 'NEW' },
  { label: 'Contacted', value: 'CONTACTED' },
  { label: 'Screening', value: 'SCREENING' },
  { label: 'Interviewing', value: 'INTERVIEWING' },
  { label: 'Offered', value: 'OFFERED' },
  { label: 'Hired', value: 'HIRED' },
  { label: 'Rejected', value: 'REJECTED' },
  { label: 'Archived', value: 'ARCHIVED' },
];

@Component({
  selector: 'iw-build-employer-applicants-list-with-masked-cards',
  standalone: true,
  imports: [CommonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-applicants-list-with-masked-cards.component.html',
  styleUrl: './build-employer-applicants-list-with-masked-cards.component.scss',
})
export class BuildEmployerApplicantsListWithMaskedCardsComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Status & Stage options
  readonly statusOptions = APPLICATION_STATUS_OPTIONS;
  readonly stageOptions = CRM_STAGE_OPTIONS;

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly isEmpty = computed(() => this.vm().state === 'empty');
  readonly isError = computed(() => this.vm().state === 'error');
  readonly applicants = computed(() => this.vm().edges);
  readonly totalCount = computed(() => this.vm().totalCount);
  readonly accessStatus = computed(() => this.vm().accessStatus);
  readonly isActionPending = computed(() => this.vm().actionPending);

  readonly freeRemaining = computed(() => this.accessStatus()?.freeRemaining ?? 0);
  readonly freeLimit = computed(() => this.accessStatus()?.freeLimit ?? 5);
  readonly isPaywallActive = computed(() => this.accessStatus()?.paywallActive ?? false);

  readonly errorTitle = computed(() => {
    const code = this.vm().errorCode;
    switch (code) {
      case 'FORBIDDEN':
        return 'Access Denied:';
      case 'JOB_NOT_FOUND':
        return 'Job Not Found:';
      case 'VALIDATION_FAILED':
        return 'Invalid Request:';
      case 'NETWORK_ERROR':
        return 'Connection Error:';
      default:
        return 'Error:';
    }
  });

  ngOnInit(): void {
    const jobId = this.route.snapshot.paramMap.get('id') ?? '';
    const orgId = this.getOrganisationId();

    this.vm.update((v) => ({
      ...v,
      jobPostingId: jobId,
      organisationId: orgId,
    }));

    void this.loadApplicants();
  }

  getOrganisationId(): string {
    const queryOrg = this.route.snapshot.queryParamMap.get('orgId');
    if (queryOrg) return queryOrg;

    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return (
          parsed.organisationId ?? parsed.organisation_id ?? '11111111-1111-1111-1111-111111111111'
        );
      }
    } catch {
      // ignore
    }
    return '11111111-1111-1111-1111-111111111111';
  }

  async loadApplicants(): Promise<void> {
    const current = this.vm();
    if (!current.jobPostingId || !current.organisationId) {
      return;
    }

    this.vm.update((v) => ({
      ...v,
      state: 'loading',
      errorCode: null,
      errorMessage: null,
    }));

    const variables: GetJobApplicantsVariables = {
      organisationId: current.organisationId,
      jobPostingId: current.jobPostingId,
      first: 50,
      status: current.selectedStatus !== 'ALL' ? current.selectedStatus : null,
      stage: current.selectedStage !== 'ALL' ? current.selectedStage : null,
    };

    try {
      const result = await firstValueFrom(
        this.apollo.query<GetJobApplicantsResponse, GetJobApplicantsVariables>({
          query: GET_JOB_APPLICANTS_QUERY,
          variables,
          fetchPolicy: 'network-only',
        }),
      );

      const connection = result.data?.jobApplicantsV7;
      const edges = connection?.edges ?? [];
      const totalCount = connection?.totalCount ?? edges.length;
      const accessStatus = connection?.accessStatus ?? null;
      const pageInfo = connection?.pageInfo ?? null;

      this.vm.update((v) => ({
        ...v,
        state: edges.length === 0 ? 'empty' : 'success',
        edges,
        totalCount,
        accessStatus,
        pageInfo,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err: any) {
      const graphQLError = err.graphQLErrors?.[0];
      const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? '';
      const rawMessage = graphQLError?.message ?? err.message ?? 'Failed to load applicants.';

      let code = 'NETWORK_ERROR';
      if (
        rawCode === 'FORBIDDEN' ||
        rawMessage.includes('FORBIDDEN') ||
        rawMessage.includes('Forbidden')
      ) {
        code = 'FORBIDDEN';
      } else if (
        rawCode === 'JOB_NOT_FOUND' ||
        rawMessage.includes('JOB_NOT_FOUND') ||
        rawMessage.includes('Job Not Found') ||
        rawMessage.includes('not found')
      ) {
        code = 'JOB_NOT_FOUND';
      } else if (
        rawCode === 'VALIDATION_FAILED' ||
        rawMessage.includes('VALIDATION_FAILED') ||
        rawMessage.includes('Validation')
      ) {
        code = 'VALIDATION_FAILED';
      }

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: rawMessage,
      }));
    }
  }

  async onStatusFilterChange(newStatus: string): Promise<void> {
    if (this.vm().selectedStatus === newStatus || this.isLoading()) return;
    this.vm.update((v) => ({ ...v, selectedStatus: newStatus }));
    await this.loadApplicants();
  }

  async onStageFilterChange(newStage: string): Promise<void> {
    if (this.vm().selectedStage === newStage || this.isLoading()) return;
    this.vm.update((v) => ({ ...v, selectedStage: newStage }));
    await this.loadApplicants();
  }

  async onUnlockCandidate(candidateId: string): Promise<void> {
    if (this.isActionPending()) return;
    this.vm.update((v) => ({ ...v, actionPending: true }));

    try {
      if (this.isPaywallActive() || this.freeRemaining() <= 0) {
        await this.router.navigate(['/employer/billing'], {
          queryParams: { trigger: 'paywall', candidateId },
        });
      } else {
        await this.router.navigate([
          `/employer/jobs/${this.vm().jobPostingId}/applicants/${candidateId}`,
        ]);
      }
    } finally {
      this.vm.update((v) => ({ ...v, actionPending: false }));
    }
  }

  async onViewApplication(applicationId: string): Promise<void> {
    if (this.isActionPending()) return;
    this.vm.update((v) => ({ ...v, actionPending: true }));

    try {
      await this.router.navigate([
        `/employer/jobs/${this.vm().jobPostingId}/applications/${applicationId}`,
      ]);
    } finally {
      this.vm.update((v) => ({ ...v, actionPending: false }));
    }
  }

  onRetry(): void {
    void this.loadApplicants();
  }

  formatDate(dateStr: string): string {
    if (!dateStr) return '';
    try {
      const d = new Date(dateStr);
      return d.toLocaleDateString('en-IN', {
        day: 'numeric',
        month: 'short',
        year: 'numeric',
      });
    } catch {
      return dateStr;
    }
  }

  getStatusBadgeClass(status: string): string {
    switch (status.toLowerCase()) {
      case 'applied':
        return 'badge-applied';
      case 'underreview':
        return 'badge-review';
      case 'shortlisted':
        return 'badge-shortlisted';
      case 'rejected':
        return 'badge-rejected';
      case 'hired':
        return 'badge-hired';
      default:
        return 'badge-default';
    }
  }

  getStageBadgeClass(stage: string): string {
    switch (stage.toUpperCase()) {
      case 'NEW':
        return 'stage-new';
      case 'CONTACTED':
        return 'stage-contacted';
      case 'SCREENING':
        return 'stage-screening';
      case 'INTERVIEWING':
        return 'stage-interviewing';
      case 'OFFERED':
        return 'stage-offered';
      case 'HIRED':
        return 'stage-hired';
      case 'REJECTED':
        return 'stage-rejected';
      case 'ARCHIVED':
        return 'stage-archived';
      default:
        return 'stage-default';
    }
  }
}
