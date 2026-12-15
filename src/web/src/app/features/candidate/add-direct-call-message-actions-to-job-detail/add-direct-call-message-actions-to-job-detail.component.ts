import { Component, Input, signal, inject, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';

export const CHECK_CONTACT_AVAILABILITY = gql`
  query CheckContactAvailability($input: CheckContactAvailabilityInput!) {
    checkContactAvailability(input: $input) {
      isAllowed
      requestedChannel
      allowedChannels
      requiresApplication
      hasApplication
      windowStartTime
      windowEndTime
      errorCode
      errorMessage
    }
  }
`;

export const RECORD_CONTACT_EVENT = gql`
  mutation RecordCandidateContactEvent($input: RecordCandidateContactEventInput!) {
    recordCandidateContactEvent(input: $input) {
      success
      eventId
      errorCode
      errorMessage
    }
  }
`;

export interface ContactAvailability {
  isAllowed: boolean;
  requestedChannel: string;
  allowedChannels: string[];
  requiresApplication: boolean;
  hasApplication: boolean;
  windowStartTime: string | null;
  windowEndTime: string | null;
  errorCode: string | null;
  errorMessage: string | null;
}

@Component({
  selector: 'iw-add-direct-call-message-actions-to-job-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './add-direct-call-message-actions-to-job-detail.component.html',
  styleUrl: './add-direct-call-message-actions-to-job-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AddDirectCallMessageActionsToJobDetailComponent implements OnInit {
  private apollo = inject(Apollo);

  @Input() jobId: string = '';
  @Input() candidateProfileId: string = '00000000-0000-0000-0000-000000000001';

  readonly availability = signal<ContactAvailability | null>(null);
  readonly loading = signal<boolean>(false);
  readonly actionInProgress = signal<boolean>(false);
  readonly actionFeedback = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    if (this.jobId) {
      this.checkAvailability();
    }
  }

  checkAvailability(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.apollo
      .query<{ checkContactAvailability: ContactAvailability }>({
        query: CHECK_CONTACT_AVAILABILITY,
        variables: {
          input: {
            candidateProfileId: this.candidateProfileId,
            jobPostingId: this.jobId,
            channel: 'CALL',
          },
        },
      })
      .pipe(
        catchError((err) => {
          this.errorMessage.set(err.message || 'Unable to check contact availability');
          this.loading.set(false);
          return of(null);
        }),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result?.data?.checkContactAvailability) {
          this.availability.set(result.data.checkContactAvailability);
        }
      });
  }

  isChannelAvailable(channel: string): boolean {
    const avail = this.availability();
    if (!avail) return false;
    return avail.isAllowed && (avail.allowedChannels || []).includes(channel);
  }

  getChannelUnavailableReason(channel: string): string {
    const avail = this.availability();
    if (!avail) return 'Checking availability...';

    if (avail.requiresApplication && !avail.hasApplication) {
      return 'Submit application first to enable employer contact';
    }

    if (avail.windowStartTime && avail.windowEndTime) {
      return `Available between ${avail.windowStartTime} and ${avail.windowEndTime}`;
    }

    if (avail.errorMessage) {
      return avail.errorMessage;
    }

    return 'Contact channel currently inactive';
  }

  initiateContact(channel: 'CALL' | 'WHATSAPP' | 'CHAT'): void {
    if (!this.isChannelAvailable(channel) || this.actionInProgress()) {
      return;
    }

    this.actionInProgress.set(true);
    this.actionFeedback.set(null);

    this.apollo
      .mutate<{ recordCandidateContactEvent: { success: boolean; eventId: string | null } }>({
        mutation: RECORD_CONTACT_EVENT,
        variables: {
          input: {
            candidateProfileId: this.candidateProfileId,
            jobPostingId: this.jobId,
            channel,
            candidateApplicationId: null,
            outcome: 'INITIATED',
          },
        },
      })
      .pipe(
        catchError((err) => {
          this.actionInProgress.set(false);
          this.errorMessage.set(err.message || 'Could not initiate contact');
          return of(null);
        }),
      )
      .subscribe((result) => {
        this.actionInProgress.set(false);
        if (result?.data?.recordCandidateContactEvent?.success) {
          this.actionFeedback.set(`${channel} contact initiated successfully.`);
        }
      });
  }
}
