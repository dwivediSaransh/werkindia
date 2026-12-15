import { gql } from 'apollo-angular';

export interface JobOffer {
  id: string;
  applicationId: string;
  organisationId: string;
  createdByUserAccountId: string;
  status: 'DRAFT' | 'SENT' | 'ACCEPTED' | 'DECLINED' | 'WITHDRAWN' | 'EXPIRED';
  offeredCompensationJson: string | null;
  proposedStartDate: string | null;
  expiresAt: string | null;
  sentAt: string | null;
  respondedAt: string | null;
  notes: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface CreateJobOfferInput {
  organisationId: string;
  applicationId: string;
  offeredCompensationJson?: string | null;
  proposedStartDate?: string | null;
  expiresAt?: string | null;
  notes?: string | null;
  status?: string;
}

export interface SendJobOfferInput {
  organisationId: string;
  offerId: string;
  expiresAt?: string | null;
}

export interface WithdrawJobOfferInput {
  organisationId: string;
  offerId: string;
  reason?: string | null;
}

export interface AcceptJobOfferInput {
  organisationId: string;
  offerId: string;
  notes?: string | null;
}

export interface DeclineJobOfferInput {
  organisationId: string;
  offerId: string;
  reason?: string | null;
}

export const GET_JOB_OFFERS_QUERY = gql`
  query GetJobOffers($organisationId: ID!, $applicationId: ID!) {
    jobOffers(organisationId: $organisationId, applicationId: $applicationId) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;

export const CREATE_JOB_OFFER_MUTATION = gql`
  mutation CreateJobOffer($input: CreateJobOfferInput!) {
    createJobOffer(input: $input) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;

export const SEND_JOB_OFFER_MUTATION = gql`
  mutation SendJobOffer($input: SendJobOfferInput!) {
    sendJobOffer(input: $input) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;

export const WITHDRAW_JOB_OFFER_MUTATION = gql`
  mutation WithdrawJobOffer($input: WithdrawJobOfferInput!) {
    withdrawJobOffer(input: $input) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;

export const ACCEPT_JOB_OFFER_MUTATION = gql`
  mutation AcceptJobOffer($input: AcceptJobOfferInput!) {
    acceptJobOffer(input: $input) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;

export const DECLINE_JOB_OFFER_MUTATION = gql`
  mutation DeclineJobOffer($input: DeclineJobOfferInput!) {
    declineJobOffer(input: $input) {
      id
      applicationId
      organisationId
      createdByUserAccountId
      status
      offeredCompensationJson
      proposedStartDate
      expiresAt
      sentAt
      respondedAt
      notes
      createdAt
      updatedAt
    }
  }
`;
