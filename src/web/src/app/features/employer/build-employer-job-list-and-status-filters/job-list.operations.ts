import { gql } from 'apollo-angular';

/**
 * GraphQL operations for Employer Job List and Status Filters (IW8-112).
 * Conforms to the IndiaWorks v7 unified GraphQL contract.
 */
export const GET_EMPLOYER_JOBS_QUERY = gql`
  query GetEmployerJobs($organisationId: UUID!) {
    myJobs(organisationId: $organisationId) {
      id
      title
      status
      vacancyCount
      applicantCount
      createdAt
      updatedAt
    }
  }
`;

export interface EmployerJobRole {
  name: string;
}

export interface EmployerJobItem {
  id: string;
  title: string;
  status: 'DRAFT' | 'PUBLISHED' | 'PAUSED' | 'CLOSED';
  vacancyCount: number;
  applicantCount: number;
  planIndicator?: string | null;
  isPromoted: boolean;
  promotionLabel?: string | null;
  role?: EmployerJobRole | null;
  createdAt: string;
  updatedAt?: string | null;
}

export interface GetEmployerJobsQueryResponse {
  myJobs: EmployerJobItem[];
}

export interface GetEmployerJobsQueryVariables {
  organisationId: string;
  statuses?: string[] | null;
}
