import { gql } from 'apollo-angular';

/**
 * GraphQL documents for the job description/preview/save-draft step (IW8-106).
 *
 * The draft documents are owned by the IW8-098 wizard shell; this step reuses the
 * backend `createJobDraft` / `updateJobDraft` mutations
 * (src/backend/IndiaWorks.Api/GraphQL/E05/ExposeMutations.cs) to persist its slice
 * through the same public contract rather than adding a parallel save operation.
 *
 * NOTE(ponytail): the documents live here as inline `gql` literals instead of a
 * `.graphql` file because `src/web/schema.graphql` is stale (it has no job-draft
 * types), so `npm run codegen` cannot emit typed documents for the job wizard yet.
 * Upgrade path: once the runtime schema is regenerated from the Hot Chocolate
 * code-first API, move these two documents into `operations.graphql` and switch to
 * the generated `CreateJobDraftDocument` / `UpdateJobDraftDocument` types.
 */
export const CREATE_JOB_DRAFT_MUTATION = gql`
  mutation CreateJobDraft($input: CreateJobDraftInput!) {
    createJobDraft(input: $input) {
      isSuccess
      jobPostingId
      title
      status
      organisationId
      errorCode
      errorMessage
    }
  }
`;

export const UPDATE_JOB_DRAFT_MUTATION = gql`
  mutation UpdateJobDraft($input: UpdateJobDraftInput!) {
    updateJobDraft(input: $input) {
      isSuccess
      jobPostingId
      title
      status
      organisationId
      errorCode
      errorMessage
    }
  }
`;

/** Input accepted by the `createJobDraft` mutation. */
export interface CreateJobDraftInput {
  organisationId: string;
  callerUserAccountId: string;
  title: string;
  description: string;
  engagementMode: string;
  roleId: number;
  specialisationId?: number | null;
  workContextId?: number | null;
  vacancyCount?: number | null;
  urgency?: string | null;
  expiresAt?: string | null;
}

/** Input accepted by the `updateJobDraft` mutation (patch semantics). */
export interface UpdateJobDraftInput {
  jobPostingId: string;
  organisationId: string;
  callerUserAccountId: string;
  title?: string | null;
  description?: string | null;
  engagementMode?: string | null;
  roleId?: number | null;
  specialisationId?: number | null;
  workContextId?: number | null;
  vacancyCount?: number | null;
  urgency?: string | null;
  expiresAt?: string | null;
}

/** Payload returned by both draft mutations. */
export interface JobDraftPayload {
  isSuccess: boolean;
  jobPostingId?: string | null;
  title?: string | null;
  status?: string | null;
  organisationId?: string | null;
  errorCode?: string | null;
  errorMessage?: string | null;
}

export interface CreateJobDraftMutationResult {
  createJobDraft: JobDraftPayload;
}

export interface UpdateJobDraftMutationResult {
  updateJobDraft: JobDraftPayload;
}
