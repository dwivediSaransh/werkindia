import { gql } from 'apollo-angular';

export interface RevealEntitlementInput {
  organisationId: string;
  candidateProfileId: string;
}

export interface AuditedReveal {
  id: string;
  revealedAt: string; // ISO timestamp
  revealedBy: string; // userId or name
  success: boolean;
  errorCode: string | null;
}

export interface RevealEntitlementResult {
  revealLimit: number;
  revealUsed: number;
  revealRemaining: number;
  auditedReveals: AuditedReveal[];
}

export interface RevealEntitlementResponse {
  revealEntitlement: RevealEntitlementResult;
}

export interface RevealCandidateContactInput {
  organisationId: string;
  candidateProfileId: string;
  callerUserId?: string | null;
}

export interface RevealCandidateContactResult {
  success: boolean;
  phone: string | null;
  email: string | null;
  errorCode: string | null;
  errorMessage: string | null;
}

export interface RevealCandidateContactResponse {
  revealCandidateContact: RevealCandidateContactResult;
}

export const GET_REVEAL_ENTITLEMENT = gql`
  query GetRevealEntitlement($organisationId: UUID!, $candidateProfileId: UUID!) {
    revealEntitlement(organisationId: $organisationId, candidateProfileId: $candidateProfileId) {
      revealLimit
      revealUsed
      revealRemaining
      auditedReveals {
        id
        revealedAt
        revealedBy
        success
        errorCode
      }
    }
  }
`;

export const REVEAL_CANDIDATE_CONTACT_MUTATION = gql`
  mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
    revealCandidateContact(input: $input) {
      success
      phone
      email
      errorCode
      errorMessage
    }
  }
`;
