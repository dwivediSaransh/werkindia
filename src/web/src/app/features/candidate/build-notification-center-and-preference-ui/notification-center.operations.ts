import { gql } from 'apollo-angular';

export const GET_IN_APP_NOTIFICATIONS_QUERY = gql`
  query GetInAppNotifications(
    $candidateProfileId: UUID
    $organisationId: UUID
    $unreadOnly: Boolean
  ) {
    inAppNotifications(
      candidateProfileId: $candidateProfileId
      organisationId: $organisationId
      unreadOnly: $unreadOnly
    ) {
      id
      notificationPreferenceId
      title
      body
      purpose
      channel
      status
      isRead
      createdAt
      readAt
    }
  }
`;

export const MARK_NOTIFICATION_READ_MUTATION = gql`
  mutation MarkNotificationRead($input: MarkNotificationReadInput!) {
    markNotificationRead(input: $input) {
      success
      notificationId
      errorCode
      errorMessage
    }
  }
`;

export interface InAppNotificationItem {
  id: string;
  notificationPreferenceId: string;
  title: string;
  body: string;
  purpose: string;
  channel: string;
  status: string;
  isRead: boolean;
  createdAt: string;
  readAt?: string | null;
}

export interface ChannelPreferenceItem {
  purpose: string;
  channel: string;
  isOptIn: boolean;
  quietHoursStart?: string;
  quietHoursEnd?: string;
}
