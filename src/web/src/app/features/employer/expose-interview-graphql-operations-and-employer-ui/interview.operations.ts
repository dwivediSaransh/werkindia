import { gql } from 'apollo-angular';

export interface Interview {
  id: string;
  applicationId: string;
  organisationId: string;
  interviewType: string;
  scheduledStartAt: string;
  scheduledEndAt: string | null;
  timezone: string | null;
  locationText: string | null;
  status: 'SCHEDULED' | 'RESCHEDULED' | 'COMPLETED' | 'CANCELLED' | 'NO_SHOW';
  outcome: string | null;
  notes: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface ScheduleInterviewInput {
  organisationId: string;
  applicationId: string;
  interviewType: string;
  startAt: string;
  endAt?: string | null;
  timezone?: string | null;
  locationText?: string | null;
  notes?: string | null;
}

export interface RescheduleInterviewInput {
  organisationId: string;
  interviewId: string;
  startAt: string;
  endAt?: string | null;
  timezone?: string | null;
  locationText?: string | null;
  notes?: string | null;
}

export interface CancelInterviewInput {
  organisationId: string;
  interviewId: string;
  reason?: string | null;
}

export interface CompleteInterviewInput {
  organisationId: string;
  interviewId: string;
  outcome?: string | null;
  notes?: string | null;
}

export const GET_INTERVIEWS_QUERY = gql`
  query GetInterviews($organisationId: ID!, $applicationId: ID!) {
    interviews(organisationId: $organisationId, applicationId: $applicationId) {
      id
      applicationId
      organisationId
      interviewType
      scheduledStartAt
      scheduledEndAt
      timezone
      locationText
      status
      outcome
      notes
      createdAt
      updatedAt
    }
  }
`;

export const SCHEDULE_INTERVIEW_MUTATION = gql`
  mutation ScheduleInterview($input: ScheduleInterviewInput!) {
    scheduleInterview(input: $input) {
      id
      applicationId
      organisationId
      interviewType
      scheduledStartAt
      scheduledEndAt
      timezone
      locationText
      status
      outcome
      notes
      createdAt
      updatedAt
    }
  }
`;

export const RESCHEDULE_INTERVIEW_MUTATION = gql`
  mutation RescheduleInterview($input: RescheduleInterviewInput!) {
    rescheduleInterview(input: $input) {
      id
      applicationId
      organisationId
      interviewType
      scheduledStartAt
      scheduledEndAt
      timezone
      locationText
      status
      outcome
      notes
      createdAt
      updatedAt
    }
  }
`;

export const CANCEL_INTERVIEW_MUTATION = gql`
  mutation CancelInterview($input: CancelInterviewInput!) {
    cancelInterview(input: $input) {
      id
      applicationId
      organisationId
      interviewType
      scheduledStartAt
      scheduledEndAt
      timezone
      locationText
      status
      outcome
      notes
      createdAt
      updatedAt
    }
  }
`;

export const COMPLETE_INTERVIEW_MUTATION = gql`
  mutation CompleteInterview($input: CompleteInterviewInput!) {
    completeInterview(input: $input) {
      id
      applicationId
      organisationId
      interviewType
      scheduledStartAt
      scheduledEndAt
      timezone
      locationText
      status
      outcome
      notes
      createdAt
      updatedAt
    }
  }
`;
