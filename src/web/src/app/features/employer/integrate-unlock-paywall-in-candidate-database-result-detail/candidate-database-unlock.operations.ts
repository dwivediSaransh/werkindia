import { gql } from 'apollo-angular';

export interface UnlockCandidateProfileInput {
  organisationId: string;
  candidateProfileId: string;
  callerUserId?: string;
  idempotencyKey?: string | null;
}

export interface UnlockCandidateProfileResult {
  success: boolean;
  accessSource: string; // 'FREE_ALLOWANCE' | 'PAID_ENTITLEMENT' | 'ADD_ON'
  freeLimit: number;
  freeUsed: number;
  freeRemaining: number;
  paywallRequired: boolean;
  phone: string | null;
  email: string | null;
  errorCode: string | null;
  errorMessage: string | null;
}

export interface CandidateAccessStatusResult {
  freeLimit: number;
  freeUsed: number;
  freeRemaining: number;
  paywallActive: boolean;
  paidAccessActive: boolean;
}

export interface UnlockCandidateProfileResponse {
  unlockCandidateProfile: UnlockCandidateProfileResult;
}

export interface CandidateAccessStatusResponse {
  candidateAccessStatus: CandidateAccessStatusResult;
}

export const UNLOCK_CANDIDATE_PROFILE_MUTATION = gql`
  mutation UnlockCandidateProfile($input: UnlockCandidateProfileInput!) {
    unlockCandidateProfile(input: $input) {
      success
      accessSource
      freeLimit
      freeUsed
      freeRemaining
      paywallRequired
      phone
      email
      errorCode
      errorMessage
    }
  }
`;

export const CANDIDATE_ACCESS_STATUS_QUERY = gql`
  query CandidateAccessStatus($organisationId: UUID!, $candidateProfileId: UUID!) {
    candidateAccessStatus(
      organisationId: $organisationId
      candidateProfileId: $candidateProfileId
    ) {
      freeLimit
      freeUsed
      freeRemaining
      paywallActive
      paidAccessActive
    }
  }
`;
