import { gql } from 'apollo-angular';

export interface JobDraftLocationInput {
  geographyId: string;
  candidateRadiusKm: number | null;
}

/**
 * GraphQL documents for the job description/preview/save-draft step (IW8-106).
 *
 * The draft documents are owned by the IW8-098 wizard shell; this step reuses the
 * backend `createJobDraft` / `updateJobDraft` mutations
 * (src/backend/IndiaWorks.Api/GraphQL/E05/ExposeMutations.cs) to persist its slice
 * through the same public contract rather than adding a parallel save operation.
 *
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
  locations?: JobDraftLocationInput[] | null;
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
  locations?: JobDraftLocationInput[] | null;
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
