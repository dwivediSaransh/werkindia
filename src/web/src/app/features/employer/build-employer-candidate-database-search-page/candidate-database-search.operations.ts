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
  roleName: string | null;
  specialisationName: string | null;
  experienceMonths: number;
  city: string | null;
  state: string | null;
  verificationFlags: string[];
  isSearchable: boolean;
}

export interface CandidateSearchEdgeDto {
  cursor: string;
  node: MaskedCandidateCardDto;
}

export interface PageInfoDto {
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  startCursor: string | null;
  endCursor: string | null;
}

export interface CandidateSearchConnectionDto {
  totalCount: number;
  pageInfo: PageInfoDto;
  edges: CandidateSearchEdgeDto[];
}

export interface CandidateSearchInputDto {
  callerUserAccountId?: string | null;
  roleIds?: number[];
  specialisationIds?: number[];
  workModes?: string[];
  engagementModes?: string[];
  city?: string | null;
  state?: string | null;
  geographyId?: number | null;
  minExperienceMonths?: number | null;
  maxNoticePeriodDays?: number | null;
  verifiedOnly?: boolean | null;
  languageCodes?: string[];
  skillIds?: number[];
  credentialTypeIds?: number[];
  sort?: string;
}

export interface GetCandidateSearchResponse {
  candidateSearch: CandidateSearchConnectionDto;
}

export interface GetCandidateSearchVariables {
  organisationId: string;
  input: CandidateSearchInputDto;
  first?: number;
  after?: string | null;
}

export const CANDIDATE_SEARCH_QUERY = gql`
  query CandidateSearch(
    $organisationId: UUID!
    $input: CandidateSearchInput!
    $first: Int
    $after: String
  ) {
    candidateSearch(organisationId: $organisationId, input: $input, first: $first, after: $after) {
      totalCount
      pageInfo {
        hasNextPage
        hasPreviousPage
        startCursor
        endCursor
      }
      edges {
        cursor
        node {
          id
          displayName
          roleName
          specialisationName
          experienceMonths
          city
          state
          verificationFlags
          isSearchable
        }
      }
    }
  }
`;

export interface GetCandidateAccessStatusResponse {
  candidateAccessStatus: CandidateAccessStatusDto;
}

export interface GetCandidateAccessStatusVariables {
  organisationId: string;
  candidateProfileId: string;
}

export const GET_CANDIDATE_ACCESS_STATUS_QUERY = gql`
  query GetCandidateAccessStatus($organisationId: UUID!, $candidateProfileId: UUID!) {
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
