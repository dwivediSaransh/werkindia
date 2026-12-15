import { gql } from 'apollo-angular';

export interface CandidateAccessStatusDto {
  freeLimit: number;
  freeUsed: number;
  freeRemaining: number;
  paywallActive: boolean;
  paidAccessActive: boolean;
}

export interface MaskedCandidateCardDto {
  id: string;
  displayName: string;
  alreadyUnlocked: boolean;
  contactPhone: string | null;
  contactEmail: string | null;
  relationshipStage: string;
  notesCount: number;
  tags: string[];
}

export interface ScreeningAnswerSummaryDto {
  requirementKey: string;
  answerJson: string | null;
  evaluationStatus: string;
}

export interface JobApplicantEdgeDto {
  cursor: string;
  applicationId: string;
  appliedAt: string;
  status: string;
  candidate: MaskedCandidateCardDto;
  requirementAnswers: ScreeningAnswerSummaryDto[];
}

export interface PageInfoDto {
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  startCursor: string | null;
  endCursor: string | null;
}

export interface JobApplicantConnectionDto {
  edges: JobApplicantEdgeDto[];
  pageInfo: PageInfoDto;
  totalCount: number;
  accessStatus: CandidateAccessStatusDto;
}

export interface GetJobApplicantsResponse {
  jobApplicantsV7: JobApplicantConnectionDto;
}

export interface GetJobApplicantsVariables {
  organisationId: string;
  jobPostingId: string;
  first?: number;
  after?: string | null;
  status?: string | null;
  stage?: string | null;
}

export const GET_JOB_APPLICANTS_QUERY = gql`
  query GetJobApplicants(
    $organisationId: UUID!
    $jobPostingId: UUID!
    $first: Int
    $after: String
    $status: String
    $stage: String
  ) {
    jobApplicantsV7(
      organisationId: $organisationId
      jobPostingId: $jobPostingId
      first: $first
      after: $after
      status: $status
      stage: $stage
    ) {
      totalCount
      pageInfo {
        hasNextPage
        hasPreviousPage
        startCursor
        endCursor
      }
      accessStatus {
        freeLimit
        freeUsed
        freeRemaining
        paywallActive
        paidAccessActive
      }
      edges {
        cursor
        applicationId
        appliedAt
        status
        candidate {
          id
          displayName
          alreadyUnlocked
          contactPhone
          contactEmail
          relationshipStage
          notesCount
          tags
        }
        requirementAnswers {
          requirementKey
          answerJson
          evaluationStatus
        }
      }
    }
  }
`;
