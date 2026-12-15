import { Component, signal, inject, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';

export const SAVED_JOB_SEARCHES = gql`
  query SavedJobSearches($candidateProfileId: UUID!) {
    savedJobSearches(candidateProfileId: $candidateProfileId) {
      id
      candidateProfileId
      name
      filterJson
      sortCode
      isDefault
      filterSchemaVersion
      createdAt
      updatedAt
    }
  }
`;

export const MY_JOB_ALERTS = gql`
  query MyJobAlerts($candidateProfileId: UUID!) {
    myJobAlerts(candidateProfileId: $candidateProfileId) {
      id
      candidateProfileId
      savedJobSearchId
      name
      filterJson
      channel
      frequency
      active
      timezone
      quietHoursStart
      quietHoursEnd
      lastEvaluatedAt
      lastDeliveredAt
      consecutiveFailureCount
      createdAt
      updatedAt
    }
  }
`;

export const CREATE_JOB_ALERT_V2 = gql`
  mutation CreateJobAlertV2($input: CreateJobAlertV2Input!) {
    createJobAlertV2(input: $input) {
      success
      alert {
        id
        name
        channel
        frequency
        active
        timezone
        quietHoursStart
        quietHoursEnd
      }
      errorCode
      errorMessage
    }
  }
`;

export const PAUSE_JOB_ALERT = gql`
  mutation PauseJobAlert($id: UUID!, $candidateProfileId: UUID!) {
    pauseJobAlert(id: $id, candidateProfileId: $candidateProfileId) {
      success
      alert {
        id
        active
      }
      errorCode
      errorMessage
    }
  }
`;

export const RESUME_JOB_ALERT = gql`
  mutation ResumeJobAlert($id: UUID!, $candidateProfileId: UUID!) {
    resumeJobAlert(id: $id, candidateProfileId: $candidateProfileId) {
      success
      alert {
        id
        active
      }
      errorCode
      errorMessage
    }
  }
`;

export const DELETE_JOB_ALERT = gql`
  mutation DeleteJobAlert($id: UUID!, $candidateProfileId: UUID!) {
    deleteJobAlert(id: $id, candidateProfileId: $candidateProfileId)
  }
`;

export const DELETE_SAVED_SEARCH = gql`
  mutation DeleteSavedJobSearch($id: UUID!, $candidateProfileId: UUID!) {
    deleteSavedJobSearch(id: $id, candidateProfileId: $candidateProfileId)
  }
`;

export interface SavedSearchItem {
  id: string;
  name: string | null;
  filterJson: string;
  sortCode: string | null;
  isDefault: boolean;
  createdAt: string;
}

export interface JobAlertItem {
  id: string;
  savedJobSearchId?: string | null;
  name: string | null;
  channel: string;
  frequency: string;
  active: boolean;
  timezone: string;
  quietHoursStart?: string | null;
  quietHoursEnd?: string | null;
  lastDeliveredAt?: string | null;
}

export interface CreateJobAlertPayload {
  success: boolean;
  alert?: JobAlertItem;
  errorCode?: string;
  errorMessage?: string;
}

@Component({
  selector: 'app-build-candidate-saved-search-and-alert-preference-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-candidate-saved-search-and-alert-preference-ui.component.html',
  styleUrls: ['./build-candidate-saved-search-and-alert-preference-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BuildCandidateSavedSearchAndAlertPreferenceUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);

  readonly candidateProfileId = signal<string>('00000000-0000-0000-0000-000000000001');
  readonly loading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly savedSearches = signal<SavedSearchItem[]>([]);
  readonly jobAlerts = signal<JobAlertItem[]>([]);

  // Modal / Form state for creating a new alert
  readonly isCreateModalOpen = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);

  newAlertName = '';
  newAlertKeywords = '';
  newAlertCity = '';
  newAlertChannel = 'WHATSAPP';
  newAlertFrequency = 'INSTANT';
  newAlertTimezone = 'Asia/Kolkata';
  enableQuietHours = false;
  quietHoursStart = '22:00';
  quietHoursEnd = '08:00';
  explicitChannelOptIn = false;

  readonly channels = ['WHATSAPP', 'SMS', 'EMAIL', 'PUSH'];
  readonly frequencies = ['INSTANT', 'DAILY', 'WEEKLY'];

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    const profileId = this.candidateProfileId();

    this.apollo
      .query<{ savedJobSearches: SavedSearchItem[] }>({
        query: SAVED_JOB_SEARCHES,
        variables: { candidateProfileId: profileId },
        fetchPolicy: 'network-only',
      })
      .pipe(catchError(() => of({ data: { savedJobSearches: [] } })))
      .subscribe((res) => {
        this.savedSearches.set(res.data?.savedJobSearches ?? []);
      });

    this.apollo
      .query<{ myJobAlerts: JobAlertItem[] }>({
        query: MY_JOB_ALERTS,
        variables: { candidateProfileId: profileId },
        fetchPolicy: 'network-only',
      })
      .pipe(catchError(() => of({ data: { myJobAlerts: [] } })))
      .subscribe((res) => {
        this.jobAlerts.set(res.data?.myJobAlerts ?? []);
        this.loading.set(false);
      });
  }

  openCreateModal(): void {
    this.newAlertName = '';
    this.newAlertKeywords = '';
    this.newAlertCity = '';
    this.newAlertChannel = 'WHATSAPP';
    this.newAlertFrequency = 'INSTANT';
    this.enableQuietHours = false;
    this.quietHoursStart = '22:00';
    this.quietHoursEnd = '08:00';
    this.explicitChannelOptIn = false;
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isCreateModalOpen.set(true);
  }

  closeCreateModal(): void {
    this.isCreateModalOpen.set(false);
  }

  createAlert(): void {
    if (!this.explicitChannelOptIn) {
      this.errorMessage.set(
        'Explicit consent is required to receive notifications on this channel.',
      );
      return;
    }

    if (this.isSubmitting()) return;
    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const filterObj: Record<string, unknown> = {};
    if (this.newAlertKeywords.trim()) filterObj['keywords'] = this.newAlertKeywords.trim();
    if (this.newAlertCity.trim()) filterObj['cities'] = [this.newAlertCity.trim()];
    const filterJson = JSON.stringify(filterObj);

    const input = {
      candidateProfileId: this.candidateProfileId(),
      name: this.newAlertName.trim() || 'Custom Job Alert',
      filterJson,
      channel: this.newAlertChannel,
      frequency: this.newAlertFrequency,
      timezone: this.newAlertTimezone,
      quietHoursStart: this.enableQuietHours ? this.quietHoursStart : null,
      quietHoursEnd: this.enableQuietHours ? this.quietHoursEnd : null,
      explicitChannelOptIn: this.explicitChannelOptIn,
    };

    this.apollo
      .mutate<{ createJobAlertV2: CreateJobAlertPayload }>({
        mutation: CREATE_JOB_ALERT_V2,
        variables: { input },
      })
      .pipe(
        catchError((err) =>
          of({
            data: {
              createJobAlertV2: {
                success: false,
                errorMessage: err.message || 'Creation failed',
              } as CreateJobAlertPayload,
            },
          }),
        ),
      )
      .subscribe((res) => {
        this.isSubmitting.set(false);
        const payload = res.data?.createJobAlertV2;
        if (payload?.success && payload.alert) {
          this.jobAlerts.update((list) => [payload.alert!, ...list]);
          this.successMessage.set('Job alert created successfully!');
          this.closeCreateModal();
        } else {
          this.errorMessage.set(
            payload?.errorMessage || payload?.errorCode || 'Failed to create job alert.',
          );
        }
      });
  }

  toggleAlert(alert: JobAlertItem): void {
    const profileId = this.candidateProfileId();
    const mutation = alert.active ? PAUSE_JOB_ALERT : RESUME_JOB_ALERT;

    this.apollo
      .mutate<{ [key: string]: { success: boolean; alert?: { active: boolean } } }>({
        mutation,
        variables: { id: alert.id, candidateProfileId: profileId },
      })
      .pipe(catchError(() => of({ data: {} })))
      .subscribe(() => {
        this.jobAlerts.update((list) =>
          list.map((a) => (a.id === alert.id ? { ...a, active: !a.active } : a)),
        );
      });
  }

  deleteAlert(alertId: string): void {
    const profileId = this.candidateProfileId();

    this.apollo
      .mutate<{ deleteJobAlert: boolean }>({
        mutation: DELETE_JOB_ALERT,
        variables: { id: alertId, candidateProfileId: profileId },
      })
      .pipe(catchError(() => of({ data: { deleteJobAlert: false } })))
      .subscribe((res) => {
        if (res.data?.deleteJobAlert) {
          this.jobAlerts.update((list) => list.filter((a) => a.id !== alertId));
        }
      });
  }

  deleteSavedSearch(searchId: string): void {
    const profileId = this.candidateProfileId();

    this.apollo
      .mutate<{ deleteSavedJobSearch: boolean }>({
        mutation: DELETE_SAVED_SEARCH,
        variables: { id: searchId, candidateProfileId: profileId },
      })
      .pipe(catchError(() => of({ data: { deleteSavedJobSearch: false } })))
      .subscribe((res) => {
        if (res.data?.deleteSavedJobSearch) {
          this.savedSearches.update((list) => list.filter((s) => s.id !== searchId));
        }
      });
  }
}
