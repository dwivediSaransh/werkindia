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
  GET_EMPLOYER_JOB_DETAIL_QUERY,
  PUBLISH_JOB_MUTATION,
  PAUSE_JOB_MUTATION,
  RESUME_JOB_MUTATION,
  CLOSE_JOB_MUTATION,
  StructuredJobDetail,
  GetEmployerJobDetailQueryResponse,
  GetEmployerJobDetailQueryVariables,
  JobLifecyclePayload,
} from './job-detail.operations';

export type ViewState = 'loading' | 'success' | 'error';

export interface ViewModel {
  state: ViewState;
  job: StructuredJobDetail | null;
  errorCode: string | null;
  errorMessage: string | null;
  successMessage: string | null;
  actionPending: boolean;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  job: null,
  errorCode: null,
  errorMessage: null,
  successMessage: null,
  actionPending: false,
};

@Component({
  selector: 'iw-build-employer-job-detail-and-lifecycle-actions',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-job-detail-and-lifecycle-actions.component.html',
  styleUrl: './build-employer-job-detail-and-lifecycle-actions.component.scss',
})
export class BuildEmployerJobDetailAndLifecycleActionsComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly successMessage = computed(() => this.vm().successMessage);
  readonly isActionPending = computed(() => this.vm().actionPending);
  readonly job = computed(() => this.vm().job);

  // Lifecycle action permissions
  readonly canPublish = computed(() => this.job()?.status === 'DRAFT');
  readonly canPause = computed(() => this.job()?.status === 'PUBLISHED');
  readonly canResume = computed(() => this.job()?.status === 'PAUSED');
  readonly canClose = computed(
    () => this.job()?.status === 'PUBLISHED' || this.job()?.status === 'PAUSED',
  );
  readonly canEdit = computed(() => this.job()?.status === 'DRAFT');
  readonly canPromote = computed(() => this.job()?.status === 'PUBLISHED');

  readonly errorTitle = computed(() => {
    const code = this.errorCode();
    switch (code) {
      case 'FORBIDDEN':
        return 'Access Denied:';
      case 'VALIDATION_FAILED':
        return 'Invalid Request:';
      default:
        return 'Error:';
    }
  });

  ngOnInit(): void {
    void this.loadJobDetail();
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

  async loadJobDetail(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.query<GetEmployerJobDetailQueryResponse, GetEmployerJobDetailQueryVariables>({
          query: GET_EMPLOYER_JOB_DETAIL_QUERY,
          variables: {
            organisationId: this.getOrganisationId(),
            jobId: this.getJobId(),
          },
          fetchPolicy: 'network-only',
        }),
      );

      const job = result.data?.job ?? null;

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        job,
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
          ? 'You do not have permission to view this job posting.'
          : code === 'VALIDATION_FAILED'
            ? 'The job ID or parameters were invalid.'
            : 'Unable to load job details. Please try again later.';

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: message,
      }));
    }
  }

  async onPublish(): Promise<void> {
    await this.executeLifecycleAction(
      PUBLISH_JOB_MUTATION,
      'publishJob',
      'Job published successfully.',
    );
  }

  async onPause(): Promise<void> {
    await this.executeLifecycleAction(PAUSE_JOB_MUTATION, 'pauseJob', 'Job paused successfully.');
  }

  async onResume(): Promise<void> {
    await this.executeLifecycleAction(
      RESUME_JOB_MUTATION,
      'resumeJob',
      'Job resumed successfully.',
    );
  }

  async onClose(): Promise<void> {
    await this.executeLifecycleAction(CLOSE_JOB_MUTATION, 'closeJob', 'Job closed successfully.');
  }

  private async executeLifecycleAction(
    mutationDoc: any,
    fieldName: string,
    successMsg: string,
  ): Promise<void> {
    if (this.vm().actionPending) return;

    this.vm.update((v) => ({
      ...v,
      actionPending: true,
      errorCode: null,
      errorMessage: null,
      successMessage: null,
    }));

    try {
      const result: any = await firstValueFrom(
        this.apollo.mutate({
          mutation: mutationDoc,
          variables: {
            input: {
              jobPostingId: this.getJobId(),
              organisationId: this.getOrganisationId(),
              callerUserAccountId: this.getCallerUserAccountId(),
            },
          },
          fetchPolicy: 'network-only',
        }),
      );

      const payload: JobLifecyclePayload = result.data?.[fieldName];

      if (payload && !payload.isSuccess) {
        throw new Error(payload.errorMessage ?? payload.errorCode ?? 'Action failed');
      }

      const updatedStatus = payload?.status as any;
      if (updatedStatus && this.vm().job) {
        this.vm.update((v) => ({
          ...v,
          job: v.job ? { ...v.job, status: updatedStatus } : null,
          actionPending: false,
          successMessage: successMsg,
        }));
      } else {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          successMessage: successMsg,
        }));
      }
    } catch (err: any) {
      const graphQLError = err.graphQLErrors?.[0];
      const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? '';
      const rawMessage = graphQLError?.message ?? err.message ?? '';

      let code = 'LIFECYCLE_ERROR';
      if (
        rawCode === 'FORBIDDEN' ||
        rawMessage.includes('FORBIDDEN') ||
        rawMessage.includes('Forbidden')
      ) {
        code = 'FORBIDDEN';
      } else if (rawCode === 'VALIDATION_FAILED' || rawMessage.includes('VALIDATION_FAILED')) {
        code = 'VALIDATION_FAILED';
      }

      this.vm.update((v) => ({
        ...v,
        actionPending: false,
        errorCode: code,
        errorMessage: rawMessage || 'Failed to update job status.',
      }));
    }
  }

  async onPromote(): Promise<void> {
    await this.router.navigate(['/employer/jobs', this.getJobId(), 'promote']);
  }

  async onEditDraft(): Promise<void> {
    await this.router.navigate(['/employer/create-job'], {
      queryParams: { draftId: this.getJobId() },
    });
  }

  async onBack(): Promise<void> {
    await this.router.navigate(['/employer/jobs']);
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
