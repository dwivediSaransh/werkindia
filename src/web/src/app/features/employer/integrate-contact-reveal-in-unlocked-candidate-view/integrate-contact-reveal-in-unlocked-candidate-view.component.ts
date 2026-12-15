import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  Input,
  inject,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  GET_REVEAL_ENTITLEMENT,
  REVEAL_CANDIDATE_CONTACT_MUTATION,
  type AuditedReveal,
  type RevealEntitlementResult,
  type RevealEntitlementResponse,
  type RevealCandidateContactInput,
  type RevealCandidateContactResult,
  type RevealCandidateContactResponse,
} from './integrate-contact-reveal-in-unlocked-candidate-view.operations';

export type ViewState = 'loading' | 'success' | 'error';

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
  entitlement: RevealEntitlementResult | null;
  revealResult: RevealCandidateContactResult | null;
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
  entitlement: null,
  revealResult: null,
  actionPending: false,
  errorCode: null,
  errorMessage: null,
  organisationId: '',
  candidateProfileId: '',
  callerUserId: '',
};

@Component({
  selector: 'iw-integrate-contact-reveal-in-unlocked-candidate-view',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './integrate-contact-reveal-in-unlocked-candidate-view.component.html',
  styleUrl: './integrate-contact-reveal-in-unlocked-candidate-view.component.scss',
})
export class IntegrateContactRevealInUnlockedCandidateViewComponent implements OnInit {
  @Input() organisationId: string | null = null;
  @Input() candidateProfileId: string | null = null;

  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<ViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly isError = computed(() => this.vm().state === 'error');
  readonly candidate = computed(() => this.vm().candidate);
  readonly entitlement = computed(() => this.vm().entitlement);
  readonly revealResult = computed(() => this.vm().revealResult);
  readonly isActionPending = computed(() => this.vm().actionPending);

  readonly revealLimit = computed(() => this.entitlement()?.revealLimit ?? 0);
  readonly revealUsed = computed(() => this.entitlement()?.revealUsed ?? 0);
  readonly revealRemaining = computed(() => this.entitlement()?.revealRemaining ?? 0);
  readonly auditedReveals = computed(() => this.entitlement()?.auditedReveals ?? []);

  formatExperience(months: number): string {
    if (months <= 0) return 'Fresher';
    const years = Math.floor(months / 12);
    const rem = months % 12;
    if (years > 0 && rem > 0) return `${years}y ${rem}m`;
    if (years > 0) return `${years} ${years === 1 ? 'year' : 'years'}`;
    return `${months} months`;
  }

  ngOnInit(): void {
    const candidateId =
      this.candidateProfileId ||
      this.route.snapshot.paramMap.get('candidateId') ||
      this.route.snapshot.queryParamMap.get('candidateId') ||
      'cand-001';

    const orgId =
      this.organisationId ||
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
        isUnlocked: false, // Initially locked, will be updated after entitlement check?
        phone: null,
        email: null,
        verificationFlags: ['Aadhaar Verified', 'Skill Certified'],
      },
    }));

    void this.loadRevealEntitlement();
  }

  async loadRevealEntitlement(): Promise<void> {
    const currentVm = this.vm();
    this.vm.update((v) => ({ ...v, state: 'loading', actionPending: true }));

    try {
      const res = await firstValueFrom(
        this.apollo.query<RevealEntitlementResponse>({
          query: GET_REVEAL_ENTITLEMENT,
          variables: {
            organisationId: currentVm.organisationId,
            candidateProfileId: currentVm.candidateProfileId,
          },
          fetchPolicy: 'network-only',
        }),
      );

      const entitlement = res.data?.revealEntitlement ?? {
        revealLimit: 5,
        revealUsed: 0,
        revealRemaining: 5,
        auditedReveals: [],
      };

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        entitlement,
        actionPending: false,
      }));
    } catch (err: unknown) {
      const code = this.extractErrorCode(err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: code,
        errorMessage: 'Unable to retrieve reveal entitlement.',
        actionPending: false,
      }));
    }
  }

  async revealContact(): Promise<void> {
    if (this.isActionPending() || this.revealRemaining() <= 0) return;

    const currentVm = this.vm();
    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    const input: RevealCandidateContactInput = {
      organisationId: currentVm.organisationId,
      candidateProfileId: currentVm.candidateProfileId,
      callerUserId: currentVm.callerUserId,
    };

    try {
      const res = await firstValueFrom(
        this.apollo.mutate<RevealCandidateContactResponse>({
          mutation: REVEAL_CANDIDATE_CONTACT_MUTATION,
          variables: { input },
        }),
      );

      const result = res.data?.revealCandidateContact;
      if (!result) {
        throw new Error('No reveal response returned');
      }

      if (result.success) {
        // Update candidate with revealed contact info
        this.vm.update((v) => ({
          ...v,
          state: 'success',
          actionPending: false,
          revealResult: result,
          candidate: v.candidate
            ? {
                ...v.candidate,
                phone: result.phone,
                email: result.email,
              }
            : null,
          // Note: We don't update entitlement here; ideally we would refetch or mutate returns updated entitlement
          // For simplicity, we'll refetch entitlement after reveal to get updated quota and audited list
        }));

        // Refetch entitlement to get updated quota and audited reveals
        await this.loadRevealEntitlement();
      } else {
        // Reveal failed due to business rules (e.g., quota exceeded, not allowed)
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          actionPending: false,
          revealResult: result,
          errorCode: result.errorCode ?? 'REVEAL_FAILED',
          errorMessage: result.errorMessage ?? 'Unable to reveal candidate contact.',
        }));
      }
    } catch (err: unknown) {
      const code = this.extractErrorCode(err);
      this.vm.update((v) => ({
        ...v,
        state: code === 'REVEAL_QUOTA_EXCEEDED' ? 'error' : 'error', // We'll treat quota exceeded as error state for now
        errorCode: code,
        errorMessage:
          code === 'REVEAL_QUOTA_EXCEEDED'
            ? 'Reveal quota exhausted. Please wait or upgrade.'
            : 'Contact reveal failed. Please try again.',
        actionPending: false,
      }));
    }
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
      rawCode === 'CONTACT_REVEAL_NOT_ALLOWED' ||
      rawMessage.includes('CONTACT_REVEAL_NOT_ALLOWED') ||
      rawMessage.includes('contact reveal not allowed')
    ) {
      return 'CONTACT_REVEAL_NOT_ALLOWED';
    }
    if (
      rawCode === 'CONTACT_NOT_AVAILABLE' ||
      rawMessage.includes('CONTACT_NOT_AVAILABLE') ||
      rawMessage.includes('contact not available')
    ) {
      return 'CONTACT_NOT_AVAILABLE';
    }
    if (
      rawCode === 'OUTSIDE_CONTACT_WINDOW' ||
      rawMessage.includes('OUTSIDE_CONTACT_WINDOW') ||
      rawMessage.includes('outside contact window')
    ) {
      return 'OUTSIDE_CONTACT_WINDOW';
    }
    if (rawCode === 'VALIDATION_FAILED' || rawMessage.includes('VALIDATION_FAILED')) {
      return 'VALIDATION_FAILED';
    }
    if (rawCode) {
      return String(rawCode);
    }
    return 'UNEXPECTED_ERROR';
  }
}
