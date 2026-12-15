import { gql } from 'apollo-angular';

/**
 * GraphQL operations for Employer Job Detail and Lifecycle Actions (IW8-113).
 * Reuses the IW8-111 backend mutations (PublishJob, PauseJob, ResumeJob, CloseJob)
 * and the v7 unified query contract.
 */
export const GET_EMPLOYER_JOB_DETAIL_QUERY = gql`
  query GetEmployerJobDetail($organisationId: ID!, $jobId: ID!) {
    job(organisationId: $organisationId, id: $jobId) {
      id
      title
      description
      status
      engagementMode
      vacancyCount
      urgency
      applicantCount
      planIndicator
      isPromoted
      promotionLabel
      role {
        id
        name
      }
      specialisation {
        id
        name
      }
      workContext {
        id
        name
      }
      locations {
        city
        state
        pincode
      }
      compensation {
        minSalary
        maxSalary
        payFrequency
        currency
      }
      createdAt
      updatedAt
      expiresAt
    }
  }
`;

export const PUBLISH_JOB_MUTATION = gql`
  mutation PublishJob($input: JobLifecycleInput!) {
    publishJob(input: $input) {
      isSuccess
      jobPostingId
      status
      eventType
      organisationId
      errorCode
      errorMessage
    }
  }
`;

export const PAUSE_JOB_MUTATION = gql`
  mutation PauseJob($input: JobLifecycleInput!) {
    pauseJob(input: $input) {
      isSuccess
      jobPostingId
      status
      eventType
      organisationId
      errorCode
      errorMessage
    }
  }
`;

export const RESUME_JOB_MUTATION = gql`
  mutation ResumeJob($input: JobLifecycleInput!) {
    resumeJob(input: $input) {
      isSuccess
      jobPostingId
      status
      eventType
      organisationId
      errorCode
      errorMessage
    }
  }
`;

export const CLOSE_JOB_MUTATION = gql`
  mutation CloseJob($input: JobLifecycleInput!) {
    closeJob(input: $input) {
      isSuccess
      jobPostingId
      status
      eventType
      organisationId
      errorCode
      errorMessage
    }
  }
`;

export interface JobLifecycleInput {
  jobPostingId: string;
  organisationId: string;
  callerUserAccountId: string;
}

export interface JobLifecyclePayload {
  isSuccess: boolean;
  jobPostingId?: string | null;
  status?: string | null;
  eventType?: string | null;
  organisationId?: string | null;
  errorCode?: string | null;
  errorMessage?: string | null;
}

export interface StructuredJobLocation {
  city: string;
  state: string;
  pincode?: string | null;
}

export interface StructuredJobCompensation {
  minSalary?: number | null;
  maxSalary?: number | null;
  payFrequency?: string | null;
  currency?: string | null;
}

export interface StructuredJobDetail {
  id: string;
  title: string;
  description: string;
  status: 'DRAFT' | 'PUBLISHED' | 'PAUSED' | 'CLOSED';
  engagementMode: string;
  vacancyCount: number;
  urgency: string;
  applicantCount: number;
  planIndicator?: string | null;
  isPromoted: boolean;
  promotionLabel?: string | null;
  role?: { id: number; name: string } | null;
  specialisation?: { id: number; name: string } | null;
  workContext?: { id: number; name: string } | null;
  locations: StructuredJobLocation[];
  compensation?: StructuredJobCompensation | null;
  createdAt: string;
  updatedAt?: string | null;
  expiresAt?: string | null;
}

export interface GetEmployerJobDetailQueryResponse {
  job: StructuredJobDetail;
}

export interface GetEmployerJobDetailQueryVariables {
  organisationId: string;
  jobId: string;
}
