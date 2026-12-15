import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  CANDIDATE_SEARCH_QUERY,
  GET_CANDIDATE_ACCESS_STATUS_QUERY,
  CandidateSearchEdgeDto,
  PageInfoDto,
  CandidateAccessStatusDto,
  GetCandidateSearchResponse,
  GetCandidateSearchVariables,
  GetCandidateAccessStatusResponse,
  GetCandidateAccessStatusVariables,
  CandidateSearchInputDto,
} from './candidate-database-search.operations';

export type ViewState = 'loading' | 'success' | 'empty' | 'error';

export interface SearchFilterState {
  city: string;
  workMode: string;
  minExperienceMonths: number | null;
  maxNoticePeriodDays: number | null;
  verifiedOnly: boolean;
  sort: string;
}

export interface ViewModel {
  state: ViewState;
  edges: CandidateSearchEdgeDto[];
  totalCount: number;
  pageInfo: PageInfoDto | null;
  accessStatus: CandidateAccessStatusDto | null;
  filters: SearchFilterState;
  errorCode: string | null;
  errorMessage: string | null;
  actionPending: boolean;
  organisationId: string;
  callerUserId: string;
  cursorHistory: string[];
  currentPage: number;
}

const DEFAULT_FILTERS: SearchFilterState = {
  city: '',
  workMode: 'ALL',
  minExperienceMonths: null,
  maxNoticePeriodDays: null,
  verifiedOnly: false,
  sort: 'Experience',
};

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  edges: [],
  totalCount: 0,
  pageInfo: null,
  accessStatus: null,
  filters: DEFAULT_FILTERS,
  errorCode: null,
  errorMessage: null,
  actionPending: false,
  organisationId: '',
  callerUserId: '',
  cursorHistory: [],
  currentPage: 1,
};

export const WORK_MODE_OPTIONS = [
  { label: 'All Work Modes', value: 'ALL' },
  { label: 'In Person', value: 'InPerson' },
  { label: 'Hybrid', value: 'Hybrid' },
  { label: 'Remote', value: 'Remote' },
];

export const SORT_OPTIONS = [
  { label: 'Most Experienced', value: 'Experience' },
  { label: 'Recently Active', value: 'Relevance' },
];

@Component({
  selector: 'iw-build-employer-candidate-database-search-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-candidate-database-search-page.component.html',
  styleUrl: './build-employer-candidate-database-search-page.component.scss',
})
export class BuildEmployerCandidateDatabaseSearchPageComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  readonly workModeOptions = WORK_MODE_OPTIONS;
  readonly sortOptions = SORT_OPTIONS;

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly isEmpty = computed(() => this.vm().state === 'empty');
  readonly isError = computed(() => this.vm().state === 'error');
  readonly candidates = computed(() => this.vm().edges);
  readonly totalCount = computed(() => this.vm().totalCount);
  readonly hasNextPage = computed(() => this.vm().pageInfo?.hasNextPage ?? false);
  readonly hasPreviousPage = computed(() => this.vm().currentPage > 1);
  readonly actionPending = computed(() => this.vm().actionPending);

  // Access status computed
  readonly freeLimit = computed(() => this.vm().accessStatus?.freeLimit ?? 5);
  readonly freeUsed = computed(() => this.vm().accessStatus?.freeUsed ?? 0);
  readonly freeRemaining = computed(() => this.vm().accessStatus?.freeRemaining ?? 5);
  readonly isPaywallActive = computed(() => this.vm().accessStatus?.paywallActive ?? false);

  readonly errorTitle = computed(() => {
    switch (this.vm().errorCode) {
      case 'FORBIDDEN':
        return 'Access Denied';
      case 'CANDIDATE_SEARCH_NOT_ENTITLED':
        return 'Subscription Upgrade Required';
      case 'INVALID_FILTER':
      case 'VALIDATION_FAILED':
        return 'Invalid Search Filters';
      case 'INVALID_CURSOR':
        return 'Pagination Error';
      default:
        return 'Unable to Load Candidates';
    }
  });

  ngOnInit(): void {
    const orgId =
      this.route.snapshot.queryParamMap.get('orgId') ||
      this.route.snapshot.paramMap.get('orgId') ||
      '44444444-4444-4444-4444-444444444444';

    const userId =
      this.route.snapshot.queryParamMap.get('userId') || '55555555-5555-5555-5555-555555555555';

    this.vm.update((state) => ({
      ...state,
      organisationId: orgId,
      callerUserId: userId,
    }));

    void this.loadCandidates();
  }

  async loadCandidates(afterCursor?: string | null): Promise<void> {
    if (this.vm().actionPending) return;

    this.vm.update((s) => ({
      ...s,
      state: 'loading',
      actionPending: true,
      errorCode: null,
      errorMessage: null,
    }));

    const currentVm = this.vm();
    const filterInput: CandidateSearchInputDto = {
      callerUserAccountId: currentVm.callerUserId,
      city: currentVm.filters.city.trim() || undefined,
      workModes: currentVm.filters.workMode !== 'ALL' ? [currentVm.filters.workMode] : undefined,
      minExperienceMonths:
        currentVm.filters.minExperienceMonths && currentVm.filters.minExperienceMonths > 0
          ? currentVm.filters.minExperienceMonths
          : undefined,
      maxNoticePeriodDays:
        currentVm.filters.maxNoticePeriodDays && currentVm.filters.maxNoticePeriodDays > 0
          ? currentVm.filters.maxNoticePeriodDays
          : undefined,
      verifiedOnly: currentVm.filters.verifiedOnly || undefined,
      sort: currentVm.filters.sort,
    };

    const variables: GetCandidateSearchVariables = {
      organisationId: currentVm.organisationId,
      input: filterInput,
      first: 10,
      after: afterCursor ?? null,
    };

    try {
      const response = await firstValueFrom(
        this.apollo.query<GetCandidateSearchResponse>({
          query: CANDIDATE_SEARCH_QUERY,
          variables,
          fetchPolicy: 'network-only',
        }),
      );

      const connection = response.data?.candidateSearch;
      if (!connection) {
        this.vm.update((s) => ({
          ...s,
          state: 'empty',
          edges: [],
          totalCount: 0,
          pageInfo: null,
          actionPending: false,
        }));
        return;
      }

      const edges = connection.edges ?? [];
      const totalCount = connection.totalCount ?? 0;
      const pageInfo = connection.pageInfo ?? null;

      this.vm.update((s) => ({
        ...s,
        state: edges.length === 0 ? 'empty' : 'success',
        edges,
        totalCount,
        pageInfo,
        actionPending: false,
      }));

      if (edges.length > 0) {
        void this.loadAccessStatus(edges[0].node.id);
      }
    } catch (err: unknown) {
      const parsed = this.parseGraphQLError(err);
      this.vm.update((s) => ({
        ...s,
        state: 'error',
        errorCode: parsed.code,
        errorMessage: parsed.message,
        actionPending: false,
      }));
    }
  }

  async loadAccessStatus(candidateProfileId: string): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.apollo.query<GetCandidateAccessStatusResponse>({
          query: GET_CANDIDATE_ACCESS_STATUS_QUERY,
          variables: {
            organisationId: this.vm().organisationId,
            candidateProfileId,
          },
          fetchPolicy: 'network-only',
        }),
      );
      const data = res.data;
      if (data != null) {
        this.vm.update((s) => ({ ...s, accessStatus: data.candidateAccessStatus }));
      }
    } catch {
      // keep existing access status
    }
  }

  onFilterChange(patch: Partial<SearchFilterState>): void {
    this.vm.update((s) => ({
      ...s,
      filters: { ...s.filters, ...patch },
      cursorHistory: [],
      currentPage: 1,
    }));
    void this.loadCandidates();
  }

  onSearchSubmit(): void {
    this.vm.update((s) => ({
      ...s,
      cursorHistory: [],
      currentPage: 1,
    }));
    void this.loadCandidates();
  }

  onNextPage(): void {
    const endCursor = this.vm().pageInfo?.endCursor;
    if (!endCursor || !this.hasNextPage() || this.actionPending()) return;

    const currentHistory = [...this.vm().cursorHistory, endCursor];
    this.vm.update((s) => ({
      ...s,
      cursorHistory: currentHistory,
      currentPage: s.currentPage + 1,
    }));

    void this.loadCandidates(endCursor);
  }

  onPreviousPage(): void {
    if (this.vm().currentPage <= 1 || this.actionPending()) return;

    const history = [...this.vm().cursorHistory];
    history.pop(); // remove current page cursor
    const previousCursor = history.length > 0 ? history[history.length - 1] : null;

    this.vm.update((s) => ({
      ...s,
      cursorHistory: history,
      currentPage: Math.max(1, s.currentPage - 1),
    }));

    void this.loadCandidates(previousCursor);
  }

  onViewCandidate(candidateId: string): void {
    void this.router.navigate(['/employer/candidates', candidateId], {
      queryParams: { orgId: this.vm().organisationId },
    });
  }

  onUpgradePlan(): void {
    void this.router.navigate(['/employer/billing'], {
      queryParams: { orgId: this.vm().organisationId },
    });
  }

  onRetry(): void {
    void this.loadCandidates(
      this.vm().cursorHistory.length > 0
        ? this.vm().cursorHistory[this.vm().cursorHistory.length - 1]
        : null,
    );
  }

  formatExperience(months: number): string {
    if (!months || months <= 0) return 'Fresher';
    const years = Math.floor(months / 12);
    const remMonths = months % 12;
    if (years > 0 && remMonths > 0) return `${years}y ${remMonths}m`;
    if (years > 0) return `${years} ${years === 1 ? 'year' : 'years'}`;
    return `${remMonths} ${remMonths === 1 ? 'month' : 'months'}`;
  }

  private parseGraphQLError(err: any): { code: string; message: string } {
    const graphQLError = err?.graphQLErrors?.[0] ?? err?.errors?.[0];
    const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? err?.code ?? '';
    const rawMessage = graphQLError?.message ?? err?.message ?? 'Failed to execute search.';

    let code = 'SEARCH_FAILED';
    if (
      rawCode === 'FORBIDDEN' ||
      rawMessage.includes('FORBIDDEN') ||
      rawMessage.includes('Forbidden')
    ) {
      code = 'FORBIDDEN';
    } else if (
      rawCode === 'CANDIDATE_SEARCH_NOT_ENTITLED' ||
      rawMessage.includes('CANDIDATE_SEARCH_NOT_ENTITLED') ||
      rawMessage.includes('not entitled')
    ) {
      code = 'CANDIDATE_SEARCH_NOT_ENTITLED';
    } else if (rawCode === 'INVALID_FILTER' || rawMessage.includes('INVALID_FILTER')) {
      code = 'INVALID_FILTER';
    } else if (rawCode === 'INVALID_CURSOR' || rawMessage.includes('INVALID_CURSOR')) {
      code = 'INVALID_CURSOR';
    } else if (rawCode === 'VALIDATION_FAILED' || rawMessage.includes('VALIDATION_FAILED')) {
      code = 'VALIDATION_FAILED';
    } else if (rawCode) {
      code = String(rawCode);
    }

    return { code, message: rawMessage };
  }
}
