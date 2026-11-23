import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { DocumentNode } from 'graphql';

type ViewState = 'loading' | 'free-usage' | 'paywall' | 'success' | 'error';
type PlanCycle = 'monthly' | 'yearly';

interface CandidateAccessStatus {
  freeLimit: number;
  freeUsed: number;
  freeRemaining: number;
  freeAllowanceExhausted: boolean;
  paidAccessActive: boolean;
  paywallActive: boolean;
}

interface UnlockResult {
  decision: string;
  source: string | null;
  paywallCode: string | null;
  paywallMessage: string | null;
  upgradePlanCodes: string[];
  accessStatus: CandidateAccessStatus;
}

interface ViewModel {
  state: ViewState;
  status: CandidateAccessStatus | null;
  errorMessage: string | null;
  errorCode: string | null;
  submitting: boolean;
  selectedCycle: PlanCycle;
  freeUsed: number;
  freeRemaining: number;
  freeLimit: number;
  paywallCode: string | null;
  paywallMessage: string | null;
  upgradePlanCodes: string[];
}

const DEFAULT_STATUS: CandidateAccessStatus = {
  freeLimit: 5,
  freeUsed: 0,
  freeRemaining: 5,
  freeAllowanceExhausted: false,
  paidAccessActive: false,
  paywallActive: false,
};

const CANDIDATE_ACCESS_STATUS_DOC: DocumentNode = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'CandidateAccessStatus' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'ID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'candidateAccessStatus' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'freeLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeRemaining' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeAllowanceExhausted' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paidAccessActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paywallActive' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode;

const UNLOCK_CANDIDATE_PROFILE_DOC: DocumentNode = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'UnlockCandidateProfile' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: {
              kind: 'NamedType',
              name: { kind: 'Name', value: 'UnlockCandidateProfileInput' },
            },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'decision' } },
          { kind: 'Field', name: { kind: 'Name', value: 'source' } },
          { kind: 'Field', name: { kind: 'Name', value: 'paywallCode' } },
          { kind: 'Field', name: { kind: 'Name', value: 'paywallMessage' } },
          { kind: 'Field', name: { kind: 'Name', value: 'upgradePlanCodes' } },
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'accessStatus' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'freeLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeRemaining' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeAllowanceExhausted' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paidAccessActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paywallActive' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode;

@Component({
  selector: 'iw-build-angular-five-candidate-paywall-modal',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './paywall-modal.component.html',
  styleUrl: './paywall-modal.component.scss',
})
export class BuildAngularFiveCandidatePaywallModalComponent {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);

  readonly vm = signal<ViewModel>({
    state: 'loading',
    status: null,
    errorMessage: null,
    errorCode: null,
    submitting: false,
    selectedCycle: 'monthly',
    freeUsed: 0,
    freeRemaining: 5,
    freeLimit: 5,
    paywallCode: null,
    paywallMessage: null,
    upgradePlanCodes: [],
  });

  // Template-bound derived signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showFreeUsage = computed(() => this.vm().state === 'free-usage');
  readonly showPaywall = computed(() => this.vm().state === 'paywall');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');

  readonly freeUsed = computed(() => this.vm().freeUsed);
  readonly freeRemaining = computed(() => this.vm().freeRemaining);
  readonly freeLimit = computed(() => this.vm().freeLimit);
  readonly freeUsagePct = computed(() => {
    const v = this.vm();
    if (v.freeLimit === 0) return 0;
    return Math.round((v.freeUsed / v.freeLimit) * 100);
  });

  readonly selectedCycle = computed(() => this.vm().selectedCycle);
  readonly paywallCode = computed(() => this.vm().paywallCode);
  readonly paywallMessage = computed(() => this.vm().paywallMessage);
  readonly upgradePlanCodes = computed(() => this.vm().upgradePlanCodes);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);

  readonly monthlyPrice = computed(() =>
    this.selectedCycle() === 'monthly' ? '₹499/mo' : '₹4,790/yr',
  );
  readonly yearlySavings = computed(() => (this.selectedCycle() === 'yearly' ? 'Save 20%' : null));

  readonly isSubmitDisabled = computed(() => this.vm().submitting || this.vm().state === 'loading');

  ngOnInit(): void {
    this.loadAccessStatus();
  }

  // ── Load candidate access status ───────────────────────────────────

  private loadAccessStatus(): void {
    const orgId = this.resolveOrganisationId();
    if (!orgId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        message: 'Unable to determine organisation.',
        errorCode: 'NO_ORGANISATION',
      }));
      return;
    }

    this.apollo
      .watchQuery({
        query: CANDIDATE_ACCESS_STATUS_DOC as DocumentNode,
        variables: { organisationId: orgId },
        fetchPolicy: 'network-only',
      })
      .valueChanges.subscribe({
        next: ({ data, error }) => {
          if (error) {
            this.vm.update((v) => ({
              ...v,
              state: 'error',
              message: this.mapError(error),
              errorCode: this.extractErrorCode(error),
            }));
            return;
          }
          const status = (data as any)?.candidateAccessStatus ?? DEFAULT_STATUS;
          this.vm.update((v) => ({
            ...v,
            state: 'free-usage',
            status,
            freeUsed: status.freeUsed,
            freeRemaining: status.freeRemaining,
            freeLimit: status.freeLimit,
            paywallActive: status.paywallActive,
          }));
        },
        error: () => {
          this.vm.update((v) => ({
            ...v,
            state: 'error',
            message: 'Unable to load access status.',
            errorCode: 'GRAPHQL_ERROR',
          }));
        },
      });
  }

  // ── Plan cycle toggle ──────────────────────────────────────────────

  onSelectCycle(cycle: PlanCycle): void {
    this.vm.update((v) => ({ ...v, selectedCycle: cycle }));
  }

  // ── Unlock action ──────────────────────────────────────────────────

  async onUnlockClick(): Promise<void> {
    if (this.vm().submitting) return;

    const orgId = this.resolveOrganisationId();
    const candidateId = this.resolveCandidateId();
    if (!orgId || !candidateId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        message: 'Missing organisation or candidate context.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, submitting: true, errorMessage: null }));

    const input = {
      organisationId: orgId,
      candidateProfileId: candidateId,
      idempotencyKey: `${orgId}:${candidateId}`,
    };

    try {
      const { data, error } = await firstValueFrom(
        this.apollo.mutate({
          mutation: UNLOCK_CANDIDATE_PROFILE_DOC as DocumentNode,
          variables: { input },
          fetchPolicy: 'network-only',
        }),
      );

      this.vm.update((v) => ({ ...v, submitting: false }));

      if (error) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          message: this.mapError(error),
          errorCode: this.extractErrorCode(error),
        }));
        return;
      }

      const result = (data as any)?.unlockCandidateProfile;
      if (!result) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          message: 'Unexpected response from server.',
          errorCode: 'UNEXPECTED_RESPONSE',
        }));
        return;
      }

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        freeUsed: result.accessStatus.freeUsed,
        freeRemaining: result.accessStatus.freeRemaining,
        paywallCode: result.paywallCode,
        paywallMessage: result.paywallMessage,
        upgradePlanCodes: result.upgradePlanCodes,
        errorCode: null,
        errorMessage: null,
      }));
    } catch {
      this.vm.update((v) => ({
        ...v,
        submitting: false,
        state: 'error',
        message: 'Network error. Please try again.',
        errorCode: 'NETWORK_ERROR',
      }));
    }
  }

  // ── Retry ──────────────────────────────────────────────────────────

  onRetry(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'loading',
      errorMessage: null,
      errorCode: null,
    }));
    this.loadAccessStatus();
  }

  // ── Navigation ─────────────────────────────────────────────────────

  onGoToCheckout(): void {
    this.router.navigate(['/employer/checkout']);
  }

  onDismissSuccess(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'free-usage',
      paywallCode: null,
      paywallMessage: null,
    }));
  }

  // ── Private helpers ────────────────────────────────────────────────

  private resolveOrganisationId(): string | null {
    try {
      const raw = localStorage.getItem('indiaworks_session');
      if (raw) {
        const session = JSON.parse(raw);
        return session.organisationId ?? session.organisation_id ?? null;
      }
    } catch {
      // ignore
    }
    return 'demo-org';
  }

  private resolveCandidateId(): string | null {
    try {
      const raw = localStorage.getItem('indiaworks_session');
      if (raw) {
        const session = JSON.parse(raw);
        return session.candidateProfileId ?? session.candidate_profile_id ?? null;
      }
    } catch {
      // ignore
    }
    return 'demo-candidate';
  }

  private mapError(error: unknown): string {
    const code = this.extractErrorCode(error);
    const messages: Record<string, string> = {
      VALIDATION_FAILED: 'Please check your input and try again.',
      FORBIDDEN: 'You do not have permission for this action.',
      PAYWALL_REQUIRED: 'Your free candidate unlocks are exhausted.',
      CANDIDATE_NOT_DISCOVERABLE: 'This candidate is not discoverable.',
      CANDIDATE_BLOCKED: 'This candidate is blocked.',
      ENTITLEMENT_EXHAUSTED: 'Your entitlement has been exhausted.',
      NETWORK_ERROR: 'Unable to connect. Please check your connection.',
      GRAPHQL_ERROR: 'An error occurred. Please try again.',
      NO_ORGANISATION: 'No organisation selected.',
      UNEXPECTED_RESPONSE: 'Unexpected response from server.',
    };
    return messages[code ?? ''] ?? 'An unexpected error occurred.';
  }

  private extractErrorCode(error: unknown): string | null {
    if (error && typeof error === 'object' && 'graphQLErrors' in error) {
      const gqlErrors = (error as { graphQLErrors?: Array<{ extensions?: { code?: string } }> })
        .graphQLErrors;
      if (gqlErrors && gqlErrors.length > 0) {
        return gqlErrors[0].extensions?.code ?? 'GRAPHQL_ERROR';
      }
    }
    if (error && typeof error === 'object' && 'error' in error) {
      const errObj = error as { error?: { Code?: string; code?: string } };
      return errObj.error?.Code ?? errObj.error?.code ?? 'UNKNOWN';
    }
    return null;
  }
}
