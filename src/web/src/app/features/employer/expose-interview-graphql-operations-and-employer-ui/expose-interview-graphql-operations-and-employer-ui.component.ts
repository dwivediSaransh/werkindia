import { Component, ChangeDetectionStrategy, OnInit, inject, signal, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { CombinedGraphQLErrors } from '@apollo/client/errors';
import { firstValueFrom } from 'rxjs';
import { GetInterviewsDocument } from '../../../core/graphql/generated/graphql';
import {
  Interview,
  SCHEDULE_INTERVIEW_MUTATION,
  RESCHEDULE_INTERVIEW_MUTATION,
  CANCEL_INTERVIEW_MUTATION,
  COMPLETE_INTERVIEW_MUTATION,
  ScheduleInterviewInput,
  RescheduleInterviewInput,
  CancelInterviewInput,
  CompleteInterviewInput,
} from './interview.operations';
import { interviewFormTime, interviewUtcTime, storedInterviewTimeZone } from './interview-time';

export type ActionModalType = 'none' | 'schedule' | 'reschedule' | 'cancel' | 'complete';

export interface InterviewWorkspaceVm {
  state: 'loading' | 'ready' | 'error';
  applicationId: string;
  organisationId: string;
  interviews: Interview[];
  activeAction: ActionModalType;
  selectedInterview: Interview | null;
  isSubmitting: boolean;
  errorCode: string | null;
  errorMessage: string | null;
}

export const INTERVIEW_TYPES = [
  { value: 'PHONE', label: 'Phone Call' },
  { value: 'VIDEO', label: 'Video Call' },
  { value: 'IN_PERSON', label: 'In-Person' },
  { value: 'WALK_IN', label: 'Walk-In' },
  { value: 'SCHEDULED', label: 'General Scheduled' },
];

export const OUTCOME_OPTIONS = [
  { value: 'PASSED', label: 'Passed / Next Round' },
  { value: 'OFFER_RECOMMENDED', label: 'Offer Recommended' },
  { value: 'FAILED', label: 'Not Selected' },
  { value: 'ON_HOLD', label: 'On Hold' },
];

@Component({
  selector: 'app-expose-interview-graphql-operations-and-employer-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './expose-interview-graphql-operations-and-employer-ui.component.html',
  styleUrls: ['./expose-interview-graphql-operations-and-employer-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExposeInterviewGraphqlOperationsAndEmployerUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);

  readonly routeApplicationId = input<string>('');
  readonly routeOrganisationId = input<string>('');

  readonly vm = signal<InterviewWorkspaceVm>({
    state: 'loading',
    applicationId: '',
    organisationId: '',
    interviews: [],
    activeAction: 'none',
    selectedInterview: null,
    isSubmitting: false,
    errorCode: null,
    errorMessage: null,
  });

  // Schedule form state
  scheduleType = 'VIDEO';
  scheduleStartAt = '';
  scheduleEndAt = '';
  scheduleTimezone = 'Asia/Kolkata';
  scheduleLocationText = '';
  scheduleNotes = '';

  // Reschedule form state
  rescheduleStartAt = '';
  rescheduleEndAt = '';
  rescheduleTimezone = 'Asia/Kolkata';
  rescheduleLocationText = '';
  rescheduleNotes = '';

  // Cancel form state
  cancelReason = '';

  // Complete form state
  completeOutcome = 'PASSED';
  completeNotes = '';

  readonly interviewTypes = INTERVIEW_TYPES;
  readonly outcomeOptions = OUTCOME_OPTIONS;

  async ngOnInit(): Promise<void> {
    const appId =
      this.routeApplicationId() ||
      this.route.snapshot.paramMap.get('applicationId') ||
      this.route.snapshot.queryParamMap.get('applicationId') ||
      '';

    const orgId = this.routeOrganisationId() || this.getOrganisationId();

    this.vm.update((s) => ({
      ...s,
      applicationId: appId,
      organisationId: orgId,
    }));

    if (appId && orgId) {
      await this.loadInterviews();
    } else {
      this.vm.update((s) => ({
        ...s,
        state: 'error',
        errorCode: 'CONTEXT_REQUIRED',
        errorMessage: 'Open interviews from an application in your organisation.',
      }));
    }
  }

  async loadInterviews(): Promise<void> {
    const { applicationId, organisationId } = this.vm();
    if (!applicationId || !organisationId) return;

    this.vm.update((s) => ({ ...s, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.query({
          query: GetInterviewsDocument,
          variables: { organisationId, applicationId },
          fetchPolicy: 'network-only',
        }),
      );

      const interviews = response.data?.interviews;
      if (response.error) throw response.error;
      if (!interviews) throw new Error();
      this.vm.update((s) => ({ ...s, state: 'ready', interviews }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to load interviews.', true);
    }
  }

  openScheduleModal(): void {
    if (this.vm().state !== 'ready' || this.vm().isSubmitting) return;
    this.scheduleType = 'VIDEO';
    this.scheduleStartAt = '';
    this.scheduleEndAt = '';
    this.scheduleTimezone = 'Asia/Kolkata';
    this.scheduleLocationText = '';
    this.scheduleNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'schedule',
      selectedInterview: null,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openRescheduleModal(interview: Interview): void {
    this.rescheduleTimezone = storedInterviewTimeZone(interview.timezone);
    this.rescheduleStartAt = interviewFormTime(interview.scheduledStartAt, this.rescheduleTimezone);
    this.rescheduleEndAt = interview.scheduledEndAt
      ? interviewFormTime(interview.scheduledEndAt, this.rescheduleTimezone)
      : '';
    this.rescheduleLocationText = interview.locationText || '';
    this.rescheduleNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'reschedule',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openCancelModal(interview: Interview): void {
    this.cancelReason = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'cancel',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openCompleteModal(interview: Interview): void {
    this.completeOutcome = 'PASSED';
    this.completeNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'complete',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  closeActionModal(): void {
    if (this.vm().isSubmitting) return;
    this.vm.update((s) => ({ ...s, activeAction: 'none', selectedInterview: null }));
  }

  interviewZone(interview: Interview): string {
    return storedInterviewTimeZone(interview.timezone);
  }

  displayTime(value: string, interview: Interview): string {
    return interviewFormTime(value, this.interviewZone(interview)).replace('T', ' ');
  }

  async submitSchedule(): Promise<void> {
    if (this.vm().isSubmitting) return;

    if (!this.scheduleStartAt) {
      this.vm.update((s) => ({
        ...s,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Start time is required for scheduling an interview.',
      }));
      return;
    }

    const { organisationId, applicationId } = this.vm();
    if (!organisationId || !applicationId) return;
    const range = this.readTimeRange(
      this.scheduleStartAt,
      this.scheduleEndAt,
      this.scheduleTimezone,
    );
    if (!range) return;
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: ScheduleInterviewInput = {
        organisationId,
        applicationId,
        interviewType: this.scheduleType,
        ...range,
        timezone: this.scheduleTimezone || null,
        locationText: this.scheduleLocationText.trim() || null,
        notes: this.scheduleNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ scheduleInterview: Interview }>({
          mutation: SCHEDULE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const created = result.data?.scheduleInterview;
      if (result.error) throw result.error;
      if (!created) throw new Error();
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        interviews: [...s.interviews, created],
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to schedule interview.');
    }
  }

  async submitReschedule(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    if (!this.rescheduleStartAt) {
      this.vm.update((s) => ({
        ...s,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'New start time is required to reschedule.',
      }));
      return;
    }

    const { organisationId } = this.vm();
    const range = this.readTimeRange(
      this.rescheduleStartAt,
      this.rescheduleEndAt,
      this.rescheduleTimezone,
    );
    if (!range) return;
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: RescheduleInterviewInput = {
        organisationId,
        interviewId: interview.id,
        ...range,
        timezone: this.rescheduleTimezone || null,
        locationText: this.rescheduleLocationText.trim() || null,
        notes: this.rescheduleNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ rescheduleInterview: Interview }>({
          mutation: RESCHEDULE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.rescheduleInterview;
      if (result.error) throw result.error;
      if (!updated) throw new Error();
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: s.interviews.map((i) => (i.id === updated.id ? updated : i)),
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to reschedule interview.');
    }
  }

  async submitCancel(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    const { organisationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: CancelInterviewInput = {
        organisationId,
        interviewId: interview.id,
        reason: this.cancelReason.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ cancelInterview: Interview }>({
          mutation: CANCEL_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.cancelInterview;
      if (result.error) throw result.error;
      if (!updated) throw new Error();
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: s.interviews.map((i) => (i.id === updated.id ? updated : i)),
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to cancel interview.');
    }
  }

  async submitComplete(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    const { organisationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: CompleteInterviewInput = {
        organisationId,
        interviewId: interview.id,
        outcome: this.completeOutcome,
        notes: this.completeNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ completeInterview: Interview }>({
          mutation: COMPLETE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.completeInterview;
      if (result.error) throw result.error;
      if (!updated) throw new Error();
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: s.interviews.map((i) => (i.id === updated.id ? updated : i)),
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to complete interview.');
    }
  }

  private readTimeRange(start: string, end: string, zone: string) {
    const startAt = interviewUtcTime(start, zone);
    const endAt = end ? interviewUtcTime(end, zone) : null;
    if (!startAt || (end && !endAt)) {
      this.showTimeError(`Choose an unambiguous interview time in ${zone}.`);
      return null;
    }
    if (endAt && endAt < startAt) {
      this.showTimeError('End time cannot be earlier than start time.');
      return null;
    }
    return { startAt, endAt };
  }

  private showTimeError(errorMessage: string): void {
    this.vm.update((s) => ({ ...s, errorCode: 'VALIDATION_FAILED', errorMessage }));
  }

  private handleError(err: unknown, fallbackMessage: string, loadFailed = false): void {
    const code = CombinedGraphQLErrors.is(err) ? err.errors[0]?.extensions?.['code'] : null;
    this.vm.update((s) => ({
      ...s,
      isSubmitting: false,
      state: loadFailed ? 'error' : s.state,
      errorCode: typeof code === 'string' ? code : 'OPERATION_FAILED',
      errorMessage:
        code === 'FORBIDDEN' || code === 'UNAUTHENTICATED'
          ? 'You don’t have access to interviews for this application.'
          : fallbackMessage,
    }));
  }

  getOrganisationId(): string {
    const queryOrg =
      this.route.snapshot.queryParamMap.get('organisationId') ??
      this.route.snapshot.queryParamMap.get('orgId');
    if (queryOrg) return queryOrg;

    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return parsed.organisationId ?? parsed.organisation_id ?? '';
      }
    } catch {
      // fallback
    }
    return '';
  }
}
