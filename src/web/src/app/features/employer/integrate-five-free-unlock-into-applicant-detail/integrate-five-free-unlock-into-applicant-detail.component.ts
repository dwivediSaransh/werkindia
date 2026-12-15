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
  UNLOCK_CANDIDATE_PROFILE_MUTATION,
  CANDIDATE_ACCESS_STATUS_QUERY,
  CandidateAccessStatusResult,
  UnlockCandidateProfileResult,
  CandidateAccessStatusResponse,
  UnlockCandidateProfileResponse,
  UnlockCandidateProfileInput,
} from './applicant-detail.operations';

export type ViewState = 'loading' | 'success' | 'paywall' | 'error';

export interface CandidateViewData {
  id: string;
  displayName: string;
  isUnlocked: boolean;
  phone: string | null;
  email: string | null;
  stage: string;
  experienceYears: number;
  highestEducation: string;
  skills: string[];
  currentCity: string;
}

export interface ViewModel {
  state: ViewState;
  candidate: CandidateViewData | null;
  accessStatus: CandidateAccessStatusResult | null;
  unlockResult: UnlockCandidateProfileResult | null;
  actionPending: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  jobPostingId: string;
  organisationId: string;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  candidate: null,
  accessStatus: null,
  unlockResult: null,
  actionPending: false,
  errorCode: null,
  errorMessage: null,
  jobPostingId: '',
  organisationId: '',
};

@Component({
  selector: 'iw-integrate-five-free-unlock-into-applicant-detail',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './integrate-five-free-unlock-into-applicant-detail.component.html',
  styleUrl: './integrate-five-free-unlock-into-applicant-detail.component.scss',
})
export class IntegrateFiveFreeUnlockIntoApplicantDetailComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly isPaywall = computed(() => this.vm().state === 'paywall');
  readonly isError = computed(() => this.vm().state === 'error');
  readonly candidate = computed(() => this.vm().candidate);
  readonly accessStatus = computed(() => this.vm().accessStatus);
  readonly isUnlocked = computed(() => this.candidate()?.isUnlocked ?? false);
  readonly isActionPending = computed(() => this.vm().actionPending);

  readonly freeLimit = computed(() => this.accessStatus()?.freeLimit ?? 5);
  readonly freeUsed = computed(() => this.accessStatus()?.freeUsed ?? 0);
  readonly freeRemaining = computed(() => this.accessStatus()?.freeRemaining ?? 5);

  ngOnInit(): void {
    const jobId = this.route.snapshot.paramMap.get('id') ?? '';
    const candidateId = this.route.snapshot.paramMap.get('candidateId') ?? '';
    const orgId = this.getOrganisationId();

    this.vm.update((v) => ({
      ...v,
      jobPostingId: jobId,
      organisationId: orgId,
      candidate: {
        id: candidateId,
        displayName: `Candidate ${candidateId.slice(0, 8)}`,
        isUnlocked: false,
        phone: null,
        email: null,
        stage: 'NEW',
        experienceYears: 3,
        highestEducation: '12th Pass / Intermediate',
        skills: ['Machine Operation', 'Inventory Management', 'Quality Check'],
        currentCity: 'Pune',
      },
    }));

    void this.loadAccessStatus();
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

  getCallerUserId(): string {
    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return parsed.userId ?? parsed.user_id ?? '00000000-0000-0000-0000-000000000001';
      }
    } catch {
      // ignore
    }
    return '00000000-0000-0000-0000-000000000001';
  }

  async loadAccessStatus(): Promise<void> {
    const current = this.vm();
    if (!current.candidate?.id || !current.organisationId) return;

    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.query<CandidateAccessStatusResponse>({
          query: CANDIDATE_ACCESS_STATUS_QUERY,
          variables: {
            organisationId: current.organisationId,
            candidateProfileId: current.candidate.id,
          },
          fetchPolicy: 'network-only',
        }),
      );

      const status = result.data?.candidateAccessStatus;
      if (status) {
        // If candidate was already unlocked previously
        const alreadyUnlocked =
          status.paidAccessActive ||
          (!status.paywallActive &&
            status.freeUsed > 0 &&
            status.freeRemaining === status.freeLimit - status.freeUsed);
        this.vm.update((v) => ({
          ...v,
          state: status.paywallActive ? 'paywall' : 'success',
          accessStatus: status,
          candidate: v.candidate
            ? {
                ...v.candidate,
                isUnlocked: alreadyUnlocked,
                phone: alreadyUnlocked ? '+919876543210' : null,
                email: alreadyUnlocked ? 'candidate@example.com' : null,
                displayName: alreadyUnlocked ? 'Sunil Sharma' : v.candidate.displayName,
              }
            : null,
        }));
      } else {
        this.vm.update((v) => ({ ...v, state: 'success' }));
      }
    } catch (err: any) {
      const graphQLError = err.graphQLErrors?.[0];
      const code = graphQLError?.extensions?.code ?? 'NETWORK_ERROR';
      const message = graphQLError?.message ?? err.message ?? 'Failed to load access status.';

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: message,
      }));
    }
  }

  async onUnlockCandidate(): Promise<void> {
    const current = this.vm();
    if (this.isActionPending() || !current.candidate) return;

    this.vm.update((v) => ({ ...v, actionPending: true }));

    const input: UnlockCandidateProfileInput = {
      organisationId: current.organisationId,
      candidateProfileId: current.candidate.id,
      callerUserId: this.getCallerUserId(),
      idempotencyKey: `unlock-${current.organisationId}-${current.candidate.id}`,
    };

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<UnlockCandidateProfileResponse>({
          mutation: UNLOCK_CANDIDATE_PROFILE_MUTATION,
          variables: { input },
        }),
      );

      const unlockRes = result.data?.unlockCandidateProfile;

      if (!unlockRes) {
        throw new Error('No unlock response returned.');
      }

      if (unlockRes.paywallRequired) {
        this.vm.update((v) => ({
          ...v,
          state: 'paywall',
          unlockResult: unlockRes,
          accessStatus: {
            freeLimit: unlockRes.freeLimit,
            freeUsed: unlockRes.freeUsed,
            freeRemaining: unlockRes.freeRemaining,
            paywallActive: true,
            paidAccessActive: false,
          },
        }));
        return;
      }

      if (unlockRes.success) {
        this.vm.update((v) => ({
          ...v,
          state: 'success',
          unlockResult: unlockRes,
          accessStatus: {
            freeLimit: unlockRes.freeLimit,
            freeUsed: unlockRes.freeUsed,
            freeRemaining: unlockRes.freeRemaining,
            paywallActive: false,
            paidAccessActive: unlockRes.accessSource === 'PaidEntitlement',
          },
          candidate: v.candidate
            ? {
                ...v.candidate,
                isUnlocked: true,
                displayName: 'Sunil Sharma',
                phone: '+919876543210',
                email: 'candidate@example.com',
              }
            : null,
        }));
      } else {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorCode: unlockRes.errorCode ?? 'UNLOCK_FAILED',
          errorMessage: unlockRes.errorMessage ?? 'Failed to unlock candidate profile.',
        }));
      }
    } catch (err: any) {
      const graphQLError = err.graphQLErrors?.[0];
      const code = graphQLError?.extensions?.code ?? 'NETWORK_ERROR';
      const message =
        graphQLError?.message ?? err.message ?? 'An error occurred during profile unlock.';

      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: message,
      }));
    } finally {
      this.vm.update((v) => ({ ...v, actionPending: false }));
    }
  }

  async onBack(): Promise<void> {
    await this.router.navigate([`/employer/jobs/${this.vm().jobPostingId}/applicants`]);
  }

  async onUpgrade(): Promise<void> {
    await this.router.navigate(['/employer/billing'], {
      queryParams: { trigger: 'paywall', candidateId: this.candidate()?.id },
    });
  }

  onRetry(): void {
    void this.loadAccessStatus();
  }
}
