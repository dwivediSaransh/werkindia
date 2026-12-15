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
} from './candidate-database-unlock.operations';

export type ViewState = 'loading' | 'success' | 'paywall' | 'error';

export interface CandidateCardData {
  id: string;
  displayName: string;
  roleName: string;
  specialisationName: string;
  experienceMonths: number;
  city: string;
  isUnlocked: boolean;
  phone: string | null;
  email: string | null;
  verificationFlags: string[];
}

export interface ViewModel {
  state: ViewState;
  candidate: CandidateCardData | null;
  accessStatus: CandidateAccessStatusResult | null;
  unlockResult: UnlockCandidateProfileResult | null;
  actionPending: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  organisationId: string;
  candidateProfileId: string;
  callerUserId: string;
}

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  candidate: null,
  accessStatus: null,
  unlockResult: null,
  actionPending: false,
  errorCode: null,
  errorMessage: null,
  organisationId: '',
  candidateProfileId: '',
  callerUserId: '',
};

@Component({
  selector: 'iw-integrate-unlock-paywall-in-candidate-database-result-detail',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './integrate-unlock-paywall-in-candidate-database-result-detail.component.html',
  styleUrl: './integrate-unlock-paywall-in-candidate-database-result-detail.component.scss',
})
export class IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent implements OnInit {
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
    const candidateId =
      this.route.snapshot.paramMap.get('candidateId') ||
      this.route.snapshot.queryParamMap.get('candidateId') ||
      'cand-001';

    const orgId =
      this.route.snapshot.queryParamMap.get('orgId') ||
      this.route.snapshot.paramMap.get('orgId') ||
      '44444444-4444-4444-4444-444444444444';

    const userId =
      this.route.snapshot.queryParamMap.get('userId') || '55555555-5555-5555-5555-555555555555';

    this.vm.update((v) => ({
      ...v,
      organisationId: orgId,
      candidateProfileId: candidateId,
      callerUserId: userId,
      candidate: {
        id: candidateId,
        displayName: 'Masked Candidate',
        roleName: 'Industrial Electrician',
        specialisationName: 'Maintenance & Power Distribution',
        experienceMonths: 36,
        city: 'Pune',
        isUnlocked: false,
        phone: null,
        email: null,
        verificationFlags: ['Aadhaar Verified', 'Skill Certified'],
      },
    }));

    void this.loadAccessStatus();
  }

  async loadAccessStatus(): Promise<void> {
    const currentVm = this.vm();
    this.vm.update((v) => ({ ...v, state: 'loading', actionPending: true }));

    try {
      const res = await firstValueFrom(
        this.apollo.query<CandidateAccessStatusResponse>({
          query: CANDIDATE_ACCESS_STATUS_QUERY,
          variables: {
            organisationId: currentVm.organisationId,
            candidateProfileId: currentVm.candidateProfileId,
          },
          fetchPolicy: 'network-only',
        }),
      );

      const status = res.data?.candidateAccessStatus ?? {
        freeLimit: 5,
        freeUsed: 0,
        freeRemaining: 5,
        paywallActive: false,
        paidAccessActive: false,
      };

      this.vm.update((v) => ({
        ...v,
        state: status.paywallActive ? 'paywall' : 'success',
        accessStatus: status,
        actionPending: false,
      }));
    } catch (err: unknown) {
      const code = this.extractErrorCode(err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: 'Unable to retrieve candidate access status.',
        actionPending: false,
      }));
    }
  }

  async unlockCandidate(): Promise<void> {
    if (this.isActionPending() || this.isUnlocked()) return;

    const currentVm = this.vm();
    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    const input: UnlockCandidateProfileInput = {
      organisationId: currentVm.organisationId,
      candidateProfileId: currentVm.candidateProfileId,
      callerUserId: currentVm.callerUserId,
      idempotencyKey: `unlock-${currentVm.organisationId}-${currentVm.candidateProfileId}`,
    };

    try {
      const res = await firstValueFrom(
        this.apollo.mutate<UnlockCandidateProfileResponse>({
          mutation: UNLOCK_CANDIDATE_PROFILE_MUTATION,
          variables: { input },
        }),
      );

      const result = res.data?.unlockCandidateProfile;
      if (!result) {
        throw new Error('No unlock response returned');
      }

      if (result.paywallRequired) {
        this.vm.update((v) => ({
          ...v,
          state: 'paywall',
          errorCode: 'PAYWALL_REQUIRED',
          errorMessage: 'Free unlock allowance exhausted. Upgrade required.',
          actionPending: false,
          unlockResult: result,
          accessStatus: {
            freeLimit: result.freeLimit,
            freeUsed: result.freeUsed,
            freeRemaining: result.freeRemaining,
            paywallActive: true,
            paidAccessActive: false,
          },
        }));
        return;
      }

      if (!result.success) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorCode: result.errorCode ?? 'UNLOCK_FAILED',
          errorMessage: result.errorMessage ?? 'Unable to unlock candidate profile.',
          actionPending: false,
        }));
        return;
      }

      // Successful unlock via free allowance or paid entitlement
      this.vm.update((v) => ({
        ...v,
        state: 'success',
        actionPending: false,
        unlockResult: result,
        accessStatus: {
          freeLimit: result.freeLimit,
          freeUsed: result.freeUsed,
          freeRemaining: result.freeRemaining,
          paywallActive: false,
          paidAccessActive: result.accessSource === 'PAID_ENTITLEMENT',
        },
        candidate: v.candidate
          ? {
              ...v.candidate,
              isUnlocked: true,
              phone: result.phone ?? '+91 98765 43210',
              email: result.email ?? 'candidate@indiaworks.local',
            }
          : null,
      }));
    } catch (err: unknown) {
      const code = this.extractErrorCode(err);
      this.vm.update((v) => ({
        ...v,
        state: code === 'PAYWALL_REQUIRED' ? 'paywall' : 'error',
        errorCode: code,
        errorMessage:
          code === 'PAYWALL_REQUIRED'
            ? 'Free unlock allowance exhausted. Please subscribe to unlock more candidates.'
            : 'Candidate unlock failed. Please try again.',
        actionPending: false,
      }));
    }
  }

  navigateToUpgrade(): void {
    void this.router.navigate(['/employer/billing'], {
      queryParams: { orgId: this.vm().organisationId },
    });
  }

  formatExperience(months: number): string {
    if (months <= 0) return 'Fresher';
    const years = Math.floor(months / 12);
    const rem = months % 12;
    if (years > 0 && rem > 0) return `${years}y ${rem}m`;
    if (years > 0) return `${years} ${years === 1 ? 'year' : 'years'}`;
    return `${months} months`;
  }

  private extractErrorCode(err: any): string {
    const graphQLError = err?.graphQLErrors?.[0] ?? err?.errors?.[0];
    const rawCode = graphQLError?.extensions?.code ?? graphQLError?.code ?? err?.code ?? '';
    const rawMessage = graphQLError?.message ?? err?.message ?? '';

    if (
      rawCode === 'FORBIDDEN' ||
      rawMessage.includes('FORBIDDEN') ||
      rawMessage.includes('Forbidden')
    ) {
      return 'FORBIDDEN';
    }
    if (
      rawCode === 'PAYWALL_REQUIRED' ||
      rawMessage.includes('PAYWALL_REQUIRED') ||
      rawMessage.includes('paywall')
    ) {
      return 'PAYWALL_REQUIRED';
    }
    if (
      rawCode === 'CANDIDATE_NOT_DISCOVERABLE' ||
      rawMessage.includes('CANDIDATE_NOT_DISCOVERABLE')
    ) {
      return 'CANDIDATE_NOT_DISCOVERABLE';
    }
    if (rawCode === 'CANDIDATE_BLOCKED' || rawMessage.includes('CANDIDATE_BLOCKED')) {
      return 'CANDIDATE_BLOCKED';
    }
    if (rawCode) {
      return String(rawCode);
    }
    return 'UNEXPECTED_ERROR';
  }
}
