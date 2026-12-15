import {
  Component,
  ChangeDetectionStrategy,
  inject,
  OnInit,
  OnDestroy,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';

// ---------------------------------------------------------------------------
// Domain models — read-only view models shaped from the IW8-251 backend
// GraphQL contract (src/backend/IndiaWorks.Application/Features/E13/Verification;
// GraphQL types in src/backend/IndiaWorks.Api/GraphQL/E13/Types).
// ---------------------------------------------------------------------------

/** One verification evidence item (identifiers) — never exposes raw values. */
export interface OrganisationIdentifierEvidence {
  id: string;
  identifierType: string;
  maskedDisplay: string | null;
  verificationStatus: string;
  verificationSource: string | null;
  verifiedAt: string | null;
  createdAt: string;
}

/** Commercial identity fingerprint status from the IW8-251 contract. */
export interface CommercialFingerprintStatus {
  hasFingerprint: boolean;
  fingerprintHex: string | null;
  verifiedIdentifierCount: number;
}

/** Organisation verification evidence payload (IW8-251 query). */
export interface OrganisationVerificationEvidence {
  organisationId: string;
  legalName: string;
  tradeName: string | null;
  verificationStatus: string;
  commercialFingerprint: CommercialFingerprintStatus;
  identifiers: OrganisationIdentifierEvidence[];
}

/** Decision payload (IW8-251 mutations). */
export interface OrganisationVerificationDecisionPayload {
  success: boolean;
  organisationId: string;
  status: string | null;
  reason: string | null;
  commercialFingerprint: CommercialFingerprintStatus | null;
  errorCode: string | null;
  errorMessage: string | null;
}

/** Component view model. */
export interface OrganisationVerificationViewModel {
  loading: boolean;
  error: string | null;
  errorCode: string | null;
  organisation: OrganisationVerificationEvidence | null;
  submitting: boolean;
  submitError: string | null;
  submitErrorCode: string | null;
  successMessage: string | null;
}

/** Stable machine-readable error code -> actionable UI copy. */
export interface ErrorMapping {
  code: string;
  message: string;
}

/** IW8-251 error codes -> user-facing copy. No English-only branching. */
export const ORGANISATION_VERIFICATION_ERROR_MAP: Record<string, ErrorMapping> = {
  FORBIDDEN: {
    code: 'FORBIDDEN',
    message: 'Authorization required: an Admin actor is required for this organisation.',
  },
  ROLE_NOT_ALLOWED: {
    code: 'ROLE_NOT_ALLOWED',
    message: 'Action not allowed for your role on this organisation.',
  },
  ORGANISATION_NOT_FOUND: {
    code: 'ORGANISATION_NOT_FOUND',
    message: 'The organisation could not be found.',
  },
  MEMBERSHIP_REQUIRED: {
    code: 'MEMBERSHIP_REQUIRED',
    message: 'Admin membership is required to verify an organisation.',
  },
  VALIDATION_FAILED: {
    code: 'VALIDATION_FAILED',
    message: 'Validation failed: check the inputs and try again.',
  },
  REASON_REQUIRED: {
    code: 'REASON_REQUIRED',
    message: 'An audit reason is required for this decision.',
  },
};

// ---------------------------------------------------------------------------
// GraphQL operations — inline documents mirroring the IW8-251 backend
// contract (src/backend/IndiaWorks.Api/GraphQL/E13/ExposeQueries.cs and
// ImplementMutations.cs). These are the only exchange the UI owns. Generated
// client files are never hand-edited.
// ---------------------------------------------------------------------------

export const ORGANISATION_VERIFICATION_EVIDENCE = gql`
  query OrganisationVerificationEvidenceQuery($organisationId: UUID!) {
    organisationVerificationEvidence(organisationId: $organisationId) {
      organisationId
      legalName
      tradeName
      verificationStatus
      commercialFingerprint {
        hasFingerprint
        fingerprintHex
        verifiedIdentifierCount
      }
      identifiers {
        id
        identifierType
        maskedDisplay
        verificationStatus
        verificationSource
        verifiedAt
        createdAt
      }
    }
  }
`;

export const APPROVE_ORGANISATION_VERIFICATION = gql`
  mutation ApproveOrganisationVerificationMutation($input: ApproveOrganisationVerificationInput!) {
    approveOrganisationVerification(input: $input) {
      success
      organisationId
      status
      reason
      commercialFingerprint {
        hasFingerprint
        fingerprintHex
        verifiedIdentifierCount
      }
      errorCode
      errorMessage
    }
  }
`;

export const REJECT_ORGANISATION_VERIFICATION = gql`
  mutation RejectOrganisationVerificationMutation($input: RejectOrganisationVerificationInput!) {
    rejectOrganisationVerification(input: $input) {
      success
      organisationId
      status
      reason
      commercialFingerprint {
        hasFingerprint
        fingerprintHex
        verifiedIdentifierCount
      }
      errorCode
      errorMessage
    }
  }
`;

// ---------------------------------------------------------------------------
// Mapping helpers (no sensitive data is emitted by these helpers).
// ---------------------------------------------------------------------------

/** Map a verification status string to an actionable display label. */
export function organisationVerificationStatusLabel(status: string | null): string {
  const labels: Record<string, string> = {
    Pending: 'Pending review',
    Approved: 'Approved',
    Rejected: 'Rejected',
    Verified: 'Verified',
  };
  return status ? (labels[status] ?? status) : 'Unknown';
}

/**
 * Extract a stable code + actionable message from an Apollo error payload.
 * Never reveals raw server messages to the user.
 */
export function mapOrganisationVerificationError(err: unknown): ErrorMapping {
  if (err != null && typeof err === 'object' && 'errors' in err) {
    const response = err as { errors?: { extensions?: { code?: string } }[] };
    const errors = response.errors;
    if (Array.isArray(errors) && errors.length > 0) {
      const code = errors[0].extensions?.code;
      if (code != null) {
        return (
          ORGANISATION_VERIFICATION_ERROR_MAP[code] ?? {
            code,
            message: 'Request failed.',
          }
        );
      }
    }
  }
  if (err != null && typeof err === 'object' && 'message' in err) {
    const message = (err as { message: string }).message ?? '';
    const code = Object.keys(ORGANISATION_VERIFICATION_ERROR_MAP).find((key) =>
      message.startsWith(key),
    );
    if (code) {
      return {
        code,
        message: ORGANISATION_VERIFICATION_ERROR_MAP[code].message,
      };
    }
  }
  return { code: 'VALIDATION_FAILED', message: 'Request failed.' };
}

// ---------------------------------------------------------------------------
// Component
// ---------------------------------------------------------------------------

@Component({
  selector: 'app-build-admin-organisation-verification-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-admin-organisation-verification-ui.component.html',
  styleUrl: './build-admin-organisation-verification-ui.component.scss',
})
export class BuildAdminOrganisationVerificationUiComponent implements OnInit, OnDestroy {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);
  private readonly authSessionStore = inject(AuthSessionStore);
  private readonly destroy$ = new Subject<void>();

  readonly vm = signal<OrganisationVerificationViewModel>({
    loading: true,
    error: null,
    errorCode: null,
    organisation: null,
    submitting: false,
    submitError: null,
    submitErrorCode: null,
    successMessage: null,
  });

  organisationId = '';
  decision: 'Approve' | 'Reject' = 'Approve';
  decisionReason = '';

  private readonly mutationFor: Record<string, typeof APPROVE_ORGANISATION_VERIFICATION> = {
    Approve: APPROVE_ORGANISATION_VERIFICATION,
    Reject: REJECT_ORGANISATION_VERIFICATION,
  };

  ngOnInit(): void {
    this.organisationId = this.route.snapshot.paramMap.get('organisationId') ?? '';
    this.loadEvidence();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /** Template-accessible status label helper. */
  organisationVerificationStatusLabel(status: string | null): string {
    return organisationVerificationStatusLabel(status);
  }

  /** Whether the primary decision actions may be submitted. */
  canSubmit(): boolean {
    if (this.vm().submitting) {
      return false;
    }
    if (this.decision !== 'Reject') {
      return true;
    }
    return this.decisionReason.trim().length > 0;
  }

  private callerUserId(): string | null {
    return this.authSessionStore.userId();
  }

  private loadEvidence(): void {
    if (!this.organisationId) {
      this.vm.update((s) => ({
        ...s,
        loading: false,
        error: 'Organisation ID is required.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    this.vm.update((s) => ({
      ...s,
      loading: true,
      error: null,
      errorCode: null,
      successMessage: null,
      submitError: null,
      submitErrorCode: null,
    }));

    const variables: Record<string, string | null> = {
      organisationId: this.organisationId,
    };
    const callerUserId = this.callerUserId();
    if (callerUserId) {
      variables['callerUserAccountId'] = callerUserId;
    }

    this.apollo
      .query<{ organisationVerificationEvidence: OrganisationVerificationEvidence }>({
        query: ORGANISATION_VERIFICATION_EVIDENCE,
        variables,
        fetchPolicy: 'network-only',
      })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          this.vm.update((s) => ({
            ...s,
            loading: false,
            organisation: result.data?.organisationVerificationEvidence ?? null,
          }));
        },
        error: (err) => {
          const { code, message } = mapOrganisationVerificationError(err);
          this.vm.update((s) => ({
            ...s,
            loading: false,
            error: message,
            errorCode: code,
          }));
        },
      });
  }

  onCancelDecision(): void {
    this.decisionReason = '';
    this.vm.update((s) => ({
      ...s,
      submitting: false,
      submitError: null,
      submitErrorCode: null,
    }));
  }

  private takeDecision(decision: 'Approve' | 'Reject'): void {
    const organisation = this.vm().organisation;
    if (!organisation || this.vm().submitting) {
      return;
    }

    const input = {
      organisationId: organisation.organisationId,
      reason: this.decisionReason.trim() || null,
      callerUserAccountId: this.callerUserId(),
      correlationId: null,
    };

    this.vm.update((s) => ({
      ...s,
      submitting: true,
      submitError: null,
      submitErrorCode: null,
    }));

    const mutationType =
      decision === 'Approve'
        ? 'ApproveOrganisationVerificationMutation'
        : 'RejectOrganisationVerificationMutation';

    this.apollo
      .mutate<{
        approveOrganisationVerification?: OrganisationVerificationDecisionPayload;
        rejectOrganisationVerification?: OrganisationVerificationDecisionPayload;
      }>({
        mutation: this.mutationFor[decision] as any,
        variables: { input },
      })
      .subscribe({
        next: (mutationResult) => this.handleDecisionResult(mutationResult, decision),
        error: (err: unknown) => {
          const { code, message } = mapOrganisationVerificationError(err);
          this.vm.update((s) => ({
            ...s,
            submitting: false,
            submitError: message,
            submitErrorCode: code,
          }));
        },
      });
  }

  private handleDecisionResult(mutationResult: unknown, decision: 'Approve' | 'Reject'): void {
    if (!mutationResult) {
      this.vm.update((s) => ({
        ...s,
        submitting: false,
        submitError: 'Decision application failed.',
        submitErrorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    if ((mutationResult as { errors?: unknown }).errors) {
      const { code, message } = mapOrganisationVerificationError(mutationResult);
      this.vm.update((s) => ({
        ...s,
        submitting: false,
        submitError: message,
        submitErrorCode: code,
      }));
      return;
    }

    const result =
      decision === 'Approve'
        ? (
            mutationResult as {
              data?: {
                approveOrganisationVerification?: OrganisationVerificationDecisionPayload;
                rejectOrganisationVerification?: OrganisationVerificationDecisionPayload;
              };
            }
          ).data?.approveOrganisationVerification
        : (
            mutationResult as {
              data?: {
                approveOrganisationVerification?: OrganisationVerificationDecisionPayload;
                rejectOrganisationVerification?: OrganisationVerificationDecisionPayload;
              };
            }
          ).data?.rejectOrganisationVerification;

    if (!result) {
      this.vm.update((s) => ({
        ...s,
        submitting: false,
        submitError: 'Decision application failed.',
        submitErrorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    if (result.success) {
      this.decisionReason = '';
      this.vm.update((s) => ({
        ...s,
        submitting: false,
        submitError: null,
        submitErrorCode: null,
        successMessage: `Organisation verification ${result.status ?? decision.toLowerCase()}.`,
        organisation: s.organisation
          ? {
              ...s.organisation,
              verificationStatus:
                result.status ?? (decision === 'Approve' ? 'Verified' : 'Rejected'),
            }
          : s.organisation,
      }));
      return;
    }

    if (result.errorCode) {
      const { message } = mapOrganisationVerificationError({
        errors: [{ extensions: { code: result.errorCode } }],
      });
      this.vm.update((s) => ({
        ...s,
        submitting: false,
        submitError: message,
        submitErrorCode: result.errorCode,
      }));
      return;
    }

    this.vm.update((s) => ({
      ...s,
      submitting: false,
      submitError: result.errorMessage ?? 'Decision application failed.',
      submitErrorCode: result.errorCode ?? 'VALIDATION_FAILED',
    }));
  }

  onTakeApprove(): void {
    this.takeDecision('Approve');
  }

  onTakeReject(): void {
    this.takeDecision('Reject');
  }
}
