import {
  Component,
  ChangeDetectionStrategy,
  inject,
  OnInit,
  OnDestroy,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

// ---------------------------------------------------------------------------
// Domain models — read-only view models shaped from the IW8-249 backend
// GraphQL contract (see src/backend/IndiaWorks.Application/Features/E13/Queue).
// ---------------------------------------------------------------------------

/** One review item in the moderation queue. */
export interface JobModerationQueueNode {
  jobPostingId: string;
  jobTitle: string;
  organisationName: string | null;
  status: string;
  reason: string | null;
  createdAt: string;
  updatedAt: string;
}

/** PageInfo of the connection returned by jobModerationQueue. */
export interface JobModerationQueuePageInfo {
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  startCursor: string | null;
  endCursor: string | null;
}

/** Connection returned by jobModerationQueue. */
export interface JobModerationQueueConnection {
  edges: { node: JobModerationQueueNode }[];
  pageInfo: JobModerationQueuePageInfo;
  totalCount: number;
}

/** Result of a moderation decision mutation. */
export interface JobModerationDecisionResult {
  success: boolean;
  reviewId: string | null;
  jobPostingId: string | null;
  status: string | null;
  reason: string | null;
  errorCode: string | null;
  errorMessage: string | null;
}

/** The full GraphQL payload of a moderation decision mutation. */
export interface JobModerationDecisionMutationResponse {
  approveJobModeration?: JobModerationDecisionResult;
  rejectJobModeration?: JobModerationDecisionResult;
  suspendJobModeration?: JobModerationDecisionResult;
}

/** Shape of the component view model. */
export interface ModerationQueueViewModel {
  loading: boolean;
  saving: boolean;
  error: string | null;
  errorCode: string | null;
  successMessage: string | null;
  queue: JobModerationQueueConnection | null;
  selectedNode: JobModerationQueueNode | null;
  submitting: boolean;
  submitError: string | null;
  submitErrorCode: string | null;
}

// ---------------------------------------------------------------------------
// GraphQL operations — inline gql template literals mirroring the IW8-249
// backend contract. Kept in the component file to match the existing admin
// pattern (no hand-edited generated GraphQL client files).
// ---------------------------------------------------------------------------

export const JOB_MODERATION_QUEUE = gql`
  query JobModerationQueueQuery($first: Int = 20, $after: String) {
    jobModerationQueue(first: $first, after: $after) {
      edges {
        node {
          jobPostingId
          jobTitle
          organisationName
          status
          reason
          createdAt
          updatedAt
        }
      }
      pageInfo {
        hasNextPage
        hasPreviousPage
        startCursor
        endCursor
      }
      totalCount
    }
  }
`;

export const APPROVE_JOB_MODERATION = gql`
  mutation ApproveJobModerationMutation($input: JobModerationDecisionInput!) {
    approveJobModeration(input: $input) {
      success
      reviewId
      jobPostingId
      status
      reason
      errorCode
      errorMessage
    }
  }
`;

export const REJECT_JOB_MODERATION = gql`
  mutation RejectJobModerationMutation($input: JobModerationDecisionInput!) {
    rejectJobModeration(input: $input) {
      success
      reviewId
      jobPostingId
      status
      reason
      errorCode
      errorMessage
    }
  }
`;

export const SUSPEND_JOB_MODERATION = gql`
  mutation SuspendJobModerationMutation($input: JobModerationDecisionInput!) {
    suspendJobModeration(input: $input) {
      success
      reviewId
      jobPostingId
      status
      reason
      errorCode
      errorMessage
    }
  }
`;

// ---------------------------------------------------------------------------
// Read-only mapping helpers (no sensitive data is emitted by these helpers).
// ---------------------------------------------------------------------------

const STATUS_LABELS: Record<string, string> = {
  Pending: 'Pending review',
  Approved: 'Approved',
  Rejected: 'Rejected',
  Suspended: 'Suspended',
};

/** Map a moderation status string to an actionable display label. */
export function moderationStatusLabel(status: string | null): string {
  return status ? (STATUS_LABELS[status] ?? status) : 'Unknown';
}

export interface ErrorMapping {
  code: string;
  message: string;
}

/** Stable machine-readable codes -> actionable UI copy. */
export const DECISION_ERROR_MAP: Record<string, ErrorMapping> = {
  FORBIDDEN: {
    code: 'FORBIDDEN',
    message: 'Authorization required: an Admin actor is required.',
  },
  ROLE_NOT_ALLOWED: {
    code: 'ROLE_NOT_ALLOWED',
    message: 'Action not allowed for your role.',
  },
  SELF_MODERATION_NOT_ALLOWED: {
    code: 'SELF_MODERATION_NOT_ALLOWED',
    message: 'You cannot moderate your own job posting.',
  },
  REASON_REQUIRED: {
    code: 'REASON_REQUIRED',
    message: 'A reason is required to take this action.',
  },
  JOB_POSTING_NOT_FOUND: {
    code: 'JOB_POSTING_NOT_FOUND',
    message: 'The target job posting could not be found.',
  },
  MEMBERSHIP_REQUIRED: {
    code: 'MEMBERSHIP_REQUIRED',
    message: 'Admin membership is required to take this action.',
  },
  VALIDATION_FAILED: {
    code: 'VALIDATION_FAILED',
    message: 'Validation failed: check the inputs and try again.',
  },
};

// Minimal type shapes for the Apollo GraphQL error payload (no complex
// nested generics, which the TypeScript compiler rejects on this host).

/** Map an unknown Apollo error to a stable code/message pair. */
export function mapDecisionError(err: unknown): ErrorMapping {
  if (err != null && typeof err === 'object' && 'errors' in err) {
    const response = err as { errors?: { extensions?: { code?: string } }[] };
    const errors = response.errors;
    if (Array.isArray(errors) && errors.length > 0) {
      const code = errors[0].extensions?.code;
      if (code != null) {
        return DECISION_ERROR_MAP[code] ?? { code, message: 'Decision application failed.' };
      }
    }
  }
  if (err != null && typeof err === 'object' && 'message' in err) {
    const message = (err as { message: string }).message ?? '';
    const code = Object.keys(DECISION_ERROR_MAP).find((key) => message.startsWith(key));
    if (code) {
      // Plain transport error: show the stable code together with the generic
      // decision-failure message (specific messages below are for structured
      // GraphQL error payloads).
      return { code, message: 'Decision application failed.' };
    }
  }
  return { code: 'VALIDATION_FAILED', message: 'Decision application failed.' };
}

// ---------------------------------------------------------------------------
// Component
// ---------------------------------------------------------------------------

const DECISION_MUTATIONS = {
  Approve: APPROVE_JOB_MODERATION,
  Reject: REJECT_JOB_MODERATION,
  Suspend: SUSPEND_JOB_MODERATION,
} as const;

@Component({
  selector: 'app-admin-job-moderation-queue',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-admin-job-moderation-queue-ui.component.html',
  styleUrl: './build-admin-job-moderation-queue-ui.component.scss',
})
export class AdminJobModerationQueueComponent implements OnInit, OnDestroy {
  private readonly apollo = inject(Apollo);
  private readonly destroy$ = new Subject<void>();

  readonly vm = signal<ModerationQueueViewModel>({
    loading: true,
    saving: false,
    error: null,
    errorCode: null,
    successMessage: null,
    queue: null,
    selectedNode: null,
    submitting: false,
    submitError: null,
    submitErrorCode: null,
  });

  // Bound to the decision form within the decision panel.
  selectedDecision: 'Approve' | 'Reject' | 'Suspend' = 'Approve';
  decisionReason = '';

  ngOnInit(): void {
    this.loadQueue();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /** Template-accessible status label helper. */
  moderationStatusLabel(status: string | null): string {
    return moderationStatusLabel(status);
  }

  private loadQueue(): void {
    this.vm.update((s) => ({
      ...s,
      loading: true,
      error: null,
      errorCode: null,
      // Keep transient success feedback (e.g. post-decision) across a queue
      // refresh so the success state stays visible while the queue refetches.
      successMessage: s.successMessage,
      submitError: null,
      submitErrorCode: null,
    }));

    this.apollo
      .query<{ jobModerationQueue: JobModerationQueueConnection }>({
        query: JOB_MODERATION_QUEUE,
        fetchPolicy: 'network-only',
      })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          this.vm.update((s) => ({
            ...s,
            loading: false,
            queue: result.data?.jobModerationQueue ?? null,
          }));
        },
        error: (err) => {
          const { code, message } = mapDecisionError(err);
          this.vm.update((s) => ({
            ...s,
            loading: false,
            error: message,
            errorCode: code,
          }));
        },
      });
  }

  onSelectNode(node: JobModerationQueueNode): void {
    this.vm.update((s) => ({
      ...s,
      selectedNode: s.selectedNode?.jobPostingId === node.jobPostingId ? null : node,
      submitError: null,
      submitErrorCode: null,
    }));
  }

  onCancelDecision(): void {
    this.vm.update((s) => ({
      ...s,
      selectedNode: null,
      submitError: null,
      submitErrorCode: null,
    }));
  }

  private mutationFor(
    decision: 'Approve' | 'Reject' | 'Suspend',
  ): (typeof DECISION_MUTATIONS)[keyof typeof DECISION_MUTATIONS] {
    return DECISION_MUTATIONS[decision];
  }

  private async takeDecision(decision: 'Approve' | 'Reject' | 'Suspend'): Promise<void> {
    const node = this.vm().selectedNode;
    if (!node || this.vm().submitting) {
      return;
    }

    const reason = this.decisionReason.trim() || null;

    this.vm.update((s: ModerationQueueViewModel) => ({
      ...s,
      submitting: true,
      submitError: null,
      submitErrorCode: null,
    }));

    try {
      const mutationResult = await this.apollo
        .mutate<JobModerationDecisionMutationResponse>({
          mutation: this.mutationFor(decision),
          variables: {
            input: {
              jobPostingId: node.jobPostingId,
              decision,
              reason,
              callerUserAccountId: null,
              organisationId: null,
              correlationId: null,
            },
          },
        })
        .toPromise();

      if (!mutationResult) {
        this.vm.update((s: ModerationQueueViewModel) => ({
          ...s,
          submitting: false,
          submitError: 'Decision application failed.',
          submitErrorCode: 'VALIDATION_FAILED',
        }));
        return;
      }

      if ((mutationResult as { errors?: unknown }).errors) {
        const { code, message } = mapDecisionError(mutationResult);
        this.vm.update((s: ModerationQueueViewModel) => ({
          ...s,
          submitting: false,
          submitError: message,
          submitErrorCode: code,
        }));
        return;
      }

      const success =
        mutationResult.data?.approveJobModeration?.success ||
        mutationResult.data?.rejectJobModeration?.success ||
        mutationResult.data?.suspendJobModeration?.success;

      if (success) {
        console.log('DBG_SUCCESS', JSON.stringify(node), decision, JSON.stringify(mutationResult));
        const decisionResult =
          mutationResult.data?.approveJobModeration ??
          mutationResult.data?.rejectJobModeration ??
          mutationResult.data?.suspendJobModeration;
        this.vm.update((s: ModerationQueueViewModel) => ({
          ...s,
          submitting: false,
          successMessage: `Review for "${node.jobTitle}" ${decisionResult?.status ?? decision}.`,
        }));
        this.onCancelDecision();
        this.loadQueue();
        return;
      }

      const failure =
        mutationResult.data?.approveJobModeration ??
        mutationResult.data?.rejectJobModeration ??
        mutationResult.data?.suspendJobModeration;

      this.vm.update((s: ModerationQueueViewModel) => ({
        ...s,
        submitting: false,
        submitError: failure?.errorMessage ?? 'Decision application failed.',
        submitErrorCode: failure?.errorCode ?? 'VALIDATION_FAILED',
      }));
    } catch (err: unknown) {
      const { code, message } = mapDecisionError(err);
      this.vm.update((s: ModerationQueueViewModel) => ({
        ...s,
        submitting: false,
        submitError: message,
        submitErrorCode: code,
      }));
    }
  }

  onTakeApprove(): void {
    this.takeDecision('Approve');
  }

  onTakeReject(): void {
    this.takeDecision('Reject');
  }

  onTakeSuspend(): void {
    this.takeDecision('Suspend');
  }
}
