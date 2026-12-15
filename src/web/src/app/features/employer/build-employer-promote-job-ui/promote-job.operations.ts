import { gql } from 'apollo-angular';

/**
 * GraphQL operations for Employer Promote-Job UI (IW8-233 / PROMO-007).
 * Consumes IW8-232 promotionProducts query and promoteJob mutation.
 */
export const GET_PROMOTION_PRODUCTS_QUERY = gql`
  query GetPromotionProducts($organisationId: ID) {
    promotionProducts(organisationId: $organisationId) {
      id
      placementType
      duration
      creditCost
      boundedMaxBoost
      startDate
      endDate
      status
      code
      name
      defaultDurationHours
      maxBoost
    }
  }
`;

export const GET_JOB_FOR_PROMOTION_QUERY = gql`
  query GetJobForPromotion($organisationId: ID!, $jobId: ID!) {
    job(organisationId: $organisationId, id: $jobId) {
      id
      title
      status
      isPromoted
      promotionLabel
      planIndicator
      createdAt
      expiresAt
    }
  }
`;

export const PROMOTE_JOB_MUTATION = gql`
  mutation PromoteJob($input: PromotionPurchaseActivationInput!) {
    promoteJob(input: $input) {
      id
      jobPostingId
      promotionProductId
      startDate
      endDate
      status
      startsAt
      endsAt
    }
  }
`;

export interface PromotionProductItem {
  id: string;
  placementType: string;
  duration: number; // in days
  creditCost: number;
  boundedMaxBoost: number;
  startDate?: string | null;
  endDate?: string | null;
  status: string;
  code: string;
  name: string;
  defaultDurationHours: number;
  maxBoost: number;
}

export interface JobForPromotion {
  id: string;
  title: string;
  status: string;
  isPromoted: boolean;
  promotionLabel?: string | null;
  planIndicator?: string | null;
  createdAt?: string | null;
  expiresAt?: string | null;
}

export interface ActiveCampaignInfo {
  id: string;
  jobPostingId: string;
  promotionProductId: string;
  startDate: string;
  endDate: string;
  status: string;
  startsAt: string;
  endsAt: string;
}

export interface PromotionPurchaseActivationInput {
  organisationId: string;
  jobPostingId: string;
  promotionProductId: string;
  callerUserId?: string | null;
  startDateUtc?: string | null;
  startsAt?: string | null;
}

export interface GetPromotionProductsQueryResponse {
  promotionProducts: PromotionProductItem[];
}

export interface GetJobForPromotionQueryResponse {
  job: JobForPromotion;
}

export interface PromoteJobMutationResponse {
  promoteJob: ActiveCampaignInfo;
}
