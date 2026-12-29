import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { JobPublicationComponent } from '../job-publication/job-publication.component';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  GET_EMPLOYER_JOBS_QUERY,
  EmployerJobItem,
  GetEmployerJobsQueryResponse,
  GetEmployerJobsQueryVariables,
} from './job-list.operations';

export type FilterStatus = 'ALL' | 'DRAFT' | 'PUBLISHED' | 'PAUSED' | 'CLOSED';
export type ViewState = 'loading' | 'success' | 'error';

export interface ViewModel {
  state: ViewState;
  jobs: EmployerJobItem[];
  selectedFilter: FilterStatus;
  errorCode: string | null;
  errorMessage: string | null;
  isRefreshing: boolean;
  submittingAction: boolean;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  jobs: [],
  selectedFilter: 'ALL',
  errorCode: null,
  errorMessage: null,
  isRefreshing: false,
  submittingAction: false,
};

@Component({
  selector: 'iw-build-employer-job-list-and-status-filters',
  standalone: true,
  imports: [RouterLink, CommonModule, JobPublicationComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-job-list-and-status-filters.component.html',
  styleUrl: './build-employer-job-list-and-status-filters.component.scss',
})
export class BuildEmployerJobListAndStatusFiltersComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly selectedFilter = computed(() => this.vm().selectedFilter);
  readonly isRefreshing = computed(() => this.vm().isRefreshing);
  readonly isSubmittingAction = computed(() => this.vm().submittingAction);

  readonly searchQuery = signal('');
  readonly expandedJobId = signal<string | null>(null);
  clearFilters(): void {
    this.searchQuery.set('');
    this.setFilter('ALL');
  }

  readonly allJobs = computed(() => this.vm().jobs);

  readonly filteredJobs = computed(() => {
    const filter = this.selectedFilter();
    const jobs = this.allJobs();
    const query = this.searchQuery().trim().toLocaleLowerCase();
    return jobs.filter(
      (job) =>
        (filter === 'ALL' || job.status === filter) &&
        (!query || job.title.toLocaleLowerCase().includes(query)),
    );
  });

  readonly hasJobs = computed(() => this.filteredJobs().length > 0);
  readonly isEmpty = computed(() => this.isSuccess() && this.filteredJobs().length === 0);

  // Status counts computed from all jobs
  readonly countAll = computed(() => this.allJobs().length);
  readonly countDraft = computed(() => this.allJobs().filter((j) => j.status === 'DRAFT').length);
  readonly countPublished = computed(
    () => this.allJobs().filter((j) => j.status === 'PUBLISHED').length,
  );
  readonly countPaused = computed(() => this.allJobs().filter((j) => j.status === 'PAUSED').length);
  readonly countClosed = computed(() => this.allJobs().filter((j) => j.status === 'CLOSED').length);

  readonly errorTitle = computed(() => {
    const code = this.errorCode();
    switch (code) {
      case 'FORBIDDEN':
        return 'Access Denied:';
      case 'VALIDATION_FAILED':
        return 'Invalid Request:';
      case 'NETWORK_ERROR':
        return 'Connection Error:';
      default:
        return 'Error:';
    }
  });

  ngOnInit(): void {
    void this.loadJobs();
  }

  getOrganisationId(): string {
    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return parsed.organisationId ?? parsed.organisation_id ?? '';
      }
    } catch {
      // ignore
    }
    return '';
  }

  async loadJobs(isBackgroundRefresh = false): Promise<void> {
    if (isBackgroundRefresh) {
      this.vm.update((v) => ({ ...v, isRefreshing: true }));
    } else {
      this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));
    }

    if (!this.getOrganisationId()) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isRefreshing: false,
        errorCode: 'ORGANISATION_REQUIRED',
        errorMessage: 'Select or create your company profile before viewing jobs.',
      }));
      return;
    }
    try {
      const result = await firstValueFrom(
        this.apollo.query<GetEmployerJobsQueryResponse, GetEmployerJobsQueryVariables>({
          query: GET_EMPLOYER_JOBS_QUERY,
          variables: {
            organisationId: this.getOrganisationId(),
          },
          fetchPolicy: 'network-only',
        }),
      );

      const jobs = (result.data?.myJobs ?? []).map((job) => ({
        ...job,
        status: job.status.toUpperCase() as EmployerJobItem['status'],
      }));

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        jobs,
        isRefreshing: false,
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
          ? 'You do not have permission to view jobs for this organisation.'
          : code === 'VALIDATION_FAILED'
            ? 'The requested job filters or parameters were invalid.'
            : 'Unable to load job postings. Please try again later.';

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isRefreshing: false,
        errorCode: code,
        errorMessage: message,
      }));
    }
  }

  setFilter(filter: FilterStatus): void {
    this.vm.update((v) => ({ ...v, selectedFilter: filter }));
  }

  async refreshJobs(): Promise<void> {
    if (this.isRefreshing() || this.isLoading()) return;
    await this.loadJobs(true);
  }

  selectCompany(): void {
    void this.router.navigate(['/employer/organisation-setup']);
  }

  async onCreateJob(): Promise<void> {
    if (this.vm().submittingAction) return;
    this.vm.update((v) => ({ ...v, submittingAction: true }));
    try {
      await this.router.navigate(['/employer/create-job']);
    } finally {
      this.vm.update((v) => ({ ...v, submittingAction: false }));
    }
  }

  async onViewJob(jobId: string): Promise<void> {
    this.expandedJobId.update((current) => (current === jobId ? null : jobId));
  }

  getStatusBadgeClass(status: string): string {
    switch (status) {
      case 'DRAFT':
        return 'badge-draft';
      case 'PUBLISHED':
        return 'badge-published';
      case 'PAUSED':
        return 'badge-paused';
      case 'CLOSED':
        return 'badge-closed';
      default:
        return 'badge-draft';
    }
  }
}
